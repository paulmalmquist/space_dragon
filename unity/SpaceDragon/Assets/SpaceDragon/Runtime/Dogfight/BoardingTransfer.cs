using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // The bay owns the last metre. Until the cradle catches, use free flight with a
    // moving intercept below the belly. Once on the rails, travel in ship space.
    public sealed partial class BoardingState
    {
        public bool UseHatch { get; set; }
        public static readonly Vector3 ChestPort = new Vector3(0, -1.55f, .59f);
        public float Door { get; private set; }
        public float Extension { get; private set; }
        public float Cradle { get; private set; }
        public float Reception { get; private set; }
        public bool Captured { get; private set; }
        public bool InBay => UseHatch && Outside && (Captured || launch < LowerTime);
        public bool Visible => Outside && (!InBay || Door > .93f);
        const float LowerTime = .76f, LiftTime = .86f;
        float launch, lift, restDepth = 1.28f;
        Vector3 caughtAt, catchVelocity;
        BoardingDragon carrier;
        bool rescuing;
        Vector3 rescueOffset, rescueVelocity;

        // The dragon has to receive the flyer before the firing window closes.
        // Shed excess speed on a large-craft run without changing stored throttle.
        internal float PickupLimit(FlightState carrier) =>
            UseHatch && Outside && LargeCraftState.IsBoardingId(TargetId) && carrier.CruiseSpeed > carrier.Tuning.CruiseSpeed
                ? carrier.Tuning.CruiseSpeed / carrier.CruiseSpeed : 1;

        public bool ShowTransfer => InBay || Phase == BoardingPhase.Boarding ||
            Phase == BoardingPhase.Returning && Reception > 0 ||
            Phase == BoardingPhase.Deploying && PhaseTime < .14f;

        public static Vector3 TransferSeat(float height) =>
            new Vector3(1.05f, -1.32f, -2.1f) * Mathf.Max(1, height * .92f);

        public void FitSuit(float height)
        {
            restDepth = .68f + Mathf.Clamp(height * .48f, .33f, .91f);
        }

        internal static float Ramp(float from, float to, float x) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

        // Space takes up slack, then a short, hard stroke draws the lock
        // out of the plate. No animation timer can finish work or award a hit.
        internal static float LineStroke(float progress) =>
            (.27f * Ramp(.30f, .64f, progress) + .73f * Ramp(.76f, .91f, progress))
            * (1 - Ramp(.95f, 1, progress));

        void ResetTransfer()
        {
            rescuing = false;
            Captured = false;
            launch = lift = Door = Extension = Cradle = Reception = 0;
        }

        // Only the opt-in swarm can take control of a return. Keep the current position,
        // velocity and saved work even if the member was already on the way home.
        internal void BeginRescue()
        {
            rescueOffset = Position - carrier.Hatch(Tuning);
            rescueVelocity = Velocity - carrier.Velocity;
            plateReleased = false;
            rescuing = true;
            Enter(BoardingPhase.Returning);
        }

        // Tick the carrier first, then sample this path with the swarm clock. A Hermite
        // approach matches the moving cradle's velocity before the ordinary lift retracts.
        internal void StepRescue(float dt, float left, float duration)
        {
            if (!rescuing) return;
            // Release the enemy tether even though normal flight input is suspended.
            pull = Mathf.Max(0, pull - dt / Tuning.PullEaseSeconds);
            if (left <= 0) { pull = 0; FinishTransfer(carrier); return; }
            float liftTime = UseHatch ? Mathf.Min(LiftTime, duration * .5f) : 0;
            float travel = duration - liftTime;
            float t = Mathf.Clamp01((duration - left) / travel);
            Vector3 port = UseHatch ? carrier.Rotation * Vector3.down * restDepth : Vector3.zero;
            Position = carrier.Hatch(Tuning) + Vector3.Lerp(rescueOffset, port, t * t * (3 - 2 * t))
                + rescueVelocity * (travel * t * (1 - t) * (1 - t));
            Velocity = carrier.Velocity + (port - rescueOffset) * (6 * t * (1 - t) / travel)
                + rescueVelocity * ((1 - t) * (1 - 3 * t));
            if (!Captured) Face(Velocity, dt);
            if (!UseHatch) return;
            if (left > liftTime)
            {
                // The bay can already be open at launch or during a voluntary return.
                float open = Ramp(0, 1, t);
                Door = Mathf.Max(Door, open);
                Extension = Mathf.Max(Extension, open);
                Reception = Mathf.Max(Reception, open);
                Cradle = Mathf.Max(Cradle, open);
                return;
            }
            if (!Captured)
            {
                Enter(BoardingPhase.Boarding);
                Captured = true;
                caughtAt = Vector3.down * restDepth;
                catchVelocity = Vector3.zero;
            }
            TickHatchTransfer(Mathf.Max(0, LiftTime * (1 - left / liftTime) - lift), carrier);
        }

        // Stay below the hull as the pilot closes from above. The point retreats
        // to the near side of the hull only until the flyer is below the port.
        Vector3 ReturnPoint(BoardingDragon dragon, float dt)
        {
            Vector3 hatch = dragon.Hatch(Tuning);
            if (!UseHatch) return hatch;
            Vector3 local = Quaternion.Inverse(dragon.Rotation) * (Position - hatch + dragon.Velocity * dt);
            Vector3 radial = new Vector3(local.x, 0, local.z);
            float under = Ramp(-.8f, 1, local.y);
            float near = Ramp(65, 18, local.magnitude);
            Vector3 side = radial.sqrMagnitude < .001f ? Vector3.right : radial.normalized;
            Vector3 lead = side * (8 * near * under);
            return hatch + dragon.Rotation * (lead + Vector3.down * (restDepth + 4 * near * under));
        }

        float LoweringDepth() => Mathf.Lerp(-.62f, restDepth, Ramp(.17f, .54f, launch));

        bool TickHatchTransfer(float dt, BoardingDragon dragon)
        {
            if (!UseHatch) return false;
            Vector3 hatch = dragon.Hatch(Tuning);
            Vector3 down = dragon.Rotation * Vector3.down;
            if (Phase == BoardingPhase.Deploying && launch < LowerTime)
            {
                // The pilot can aim during release. PhaseTime starts at free
                // flight so steering while dropping gets the full clearance push.
                launch = Mathf.Min(LowerTime, launch + dt);
                phaseTime = 0;
                Door = Ramp(0, .19f, launch);
                Extension = Ramp(.16f, .5f, launch);
                Cradle = 1;
                Position = hatch + down * LoweringDepth();
                Velocity = dragon.Velocity;
                acceleration = Vector3.zero;
                return true;
            }
            if (Phase == BoardingPhase.Returning && launch < LowerTime)
            {
                // A recall during the release reverses the same carriage. Never
                // send a flyer back through a closed pair of shutters.
                launch = Mathf.Max(0, launch - dt);
                Door = Ramp(0, .19f, launch);
                Extension = Ramp(.16f, .5f, launch);
                Position = hatch + down * LoweringDepth();
                Velocity = dragon.Velocity;
                if (launch <= 0) FinishTransfer(dragon);
                return true;
            }
            float distance = (hatch - Position - dragon.Velocity * dt).magnitude;
            bool receiving = Phase == BoardingPhase.Returning || Phase == BoardingPhase.Boarding;
            float outTime = Phase == BoardingPhase.Deploying ? phaseTime : 1;
            Reception = receiving ? Ramp(26, 8, distance) : 0;
            Cradle = Mathf.Max(1 - Ramp(.025f, .31f, outTime), receiving ? Ramp(5, restDepth, distance) : 0);
            float opening = Mathf.Max(1 - Ramp(.34f, .66f, outTime), Reception);
            float extend = Mathf.Max(1 - Ramp(.08f, .35f, outTime), receiving ? Ramp(8, 3, distance) : 0);
            Door = Mathf.MoveTowards(Door, opening, dt * 6);
            Extension = Mathf.MoveTowards(Extension, extend, dt * 6);
            if (!Captured) return false;

            lift = Mathf.Min(LiftTime, lift + dt);
            float settle = Ramp(0, .27f, lift);
            float retract = Ramp(.27f, .65f, lift);
            Cradle = Reception = 1;
            Extension = 1 - Ramp(.27f, .64f, lift);
            Door = 1 - Ramp(.66f, LiftTime, lift);
            // Blend the arriving momentum into the cradle, then draw the
            // passenger through the opening before closing the shutters.
            Vector3 at = Vector3.Lerp(caughtAt + catchVelocity * lift, Vector3.down * restDepth, settle);
            at = Vector3.Lerp(at, Vector3.up * .62f, retract);
            Position = hatch + dragon.Rotation * at;
            Velocity = dragon.Velocity + dragon.Rotation * (catchVelocity * (1 - settle));
            if (lift >= LiftTime) FinishTransfer(dragon);
            return true;
        }

        void Catch(BoardingDragon dragon, float dt)
        {
            Captured = true;
            caughtAt = Quaternion.Inverse(dragon.Rotation) * (Position + dragon.Velocity * dt - dragon.Hatch(Tuning));
            catchVelocity = Quaternion.Inverse(dragon.Rotation) * (Velocity - dragon.Velocity);
            acceleration = Vector3.zero;
            Position += dragon.Velocity * dt;
        }

        void FinishTransfer(BoardingDragon dragon)
        {
            Position = dragon.Hatch(Tuning);
            Velocity = dragon.Velocity;
            acceleration = Vector3.zero;
            Enter(BoardingPhase.Aboard);
            ResetTransfer();
        }
    }
}
