using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>Where the family member is in one boarding run.</summary>
    public enum BoardingPhase { Aboard, Deploying, Flying, Docking, Dismantling, Returning, Boarding }

    /// <summary>Boarding numbers. PROPOSED (SD-164); the Lenovo tunes them in play.</summary>
    [Serializable]
    public sealed class BoardingTuning
    {
        /// <summary>Hatch under the dragon's neck, in the dragon's own frame (metres).</summary>
        public Vector3 HatchOffset = new Vector3(0, -1.4f, 1.5f);
        /// <summary>How hard the hatch pushes the member clear, and for how long.</summary>
        public float DeployPush = 22f, DeploySeconds = .7f;
        /// <summary>Closing speed toward the target, on top of its own speed. Steering bends the path.</summary>
        public float FlySpeed = 60f, SteerSpeed = 18f;
        /// <summary>The suit's thrusters: a critically damped spring on velocity, so speed never jumps.</summary>
        public float Response = 5f;
        /// <summary>Within this distance the member locks on and is drawn to the latch point.</summary>
        public float DockRange = 16f, DockGain = 2.4f, LatchDistance = .6f;
        /// <summary>Where the member clings to an enemy, in that enemy's frame. Above and behind its back.</summary>
        public Vector3 LatchOffset = new Vector3(0, 1.6f, -1.2f);
        /// <summary>Seconds of holding Work to take an enemy apart.</summary>
        public float DismantleSeconds = 2.4f;
        /// <summary>After this many idle seconds on the enemy, the suit helps; the help is slower and is recorded.</summary>
        public float HelpSeconds = 5f, HelpRate = .2f;
        /// <summary>Speed back to the hatch, on top of the dragon's own, so the member always catches up.</summary>
        public float ReturnSpeed = 55f, BoardRange = 8f, BoardGain = 2.2f, AboardDistance = 1f;
        /// <summary>The member rides at the hatch this long while it closes, so they arrive at the dragon's own
        /// speed and the camera has already gone back to the chase view.</summary>
        public float BoardSeconds = 1.1f;
        /// <summary>A run left alone this long comes home by itself.</summary>
        public float MaxRunSeconds = 30f;
        /// <summary>How quickly the member turns to face where they're going (1/s).</summary>
        public float FacingResponse = 6f;
        /// <summary>On: the member starts to brake early enough for the thrusters' lag, so they stop at the latch and at the
        /// hatch. Off: the old approach, which flew about 9 m past both and drifted back.</summary>
        public bool BrakeEarly = true;
        /// <summary>With BrakeEarly: how firmly the last metres close (1/s), and how far ahead the member looks at
        /// their own speed (s). Together they arrive at walking pace, about two seconds from full speed.</summary>
        public float ArriveGain = 3f, ArriveLead = .28f;
        /// <summary>SD-182: on a large craft's part (a target with its own latch), how firmly the member closes the last
        /// half metre once they've landed (1/s), and how far ahead they look (s). Fighters keep the gentler arrival.</summary>
        public float ClingGain = 8f, ClingLead = .2f;
        /// <summary>SD-182, Paul on December 28: on an agile small craft the flyer locks on and is pulled toward it. Within
        /// PullRange the line takes up slack over PullEaseSeconds. PullBoost sets the sustained extra closing speed
        /// and the scale of a brief catch. Stiffer thrusters (PullResponse) keep up with a jinking racer.</summary>
        public float PullRange = 70f, PullBoost = 30f, PullResponse = 8f, PullEaseSeconds = .35f;

        internal void Validate()
        {
            float[] positive = { DeployPush, DeploySeconds, FlySpeed, Response, DockRange, DockGain, LatchDistance, DismantleSeconds,
                HelpSeconds, HelpRate, ReturnSpeed, BoardRange, BoardGain, AboardDistance, BoardSeconds, MaxRunSeconds, FacingResponse, ArriveGain, ArriveLead, ClingGain, ClingLead, PullRange, PullBoost, PullResponse, PullEaseSeconds };
            foreach (float value in positive)
                if (!FlightState.Finite(value) || value <= 0) throw new ArgumentException("Boarding tuning needs finite, positive values.");
            if (!FlightState.Finite(SteerSpeed) || SteerSpeed < 0 || LatchDistance >= DockRange || AboardDistance >= BoardRange)
                throw new ArgumentException("Boarding ranges are out of order.");
        }
    }

    /// <summary>The dragon this frame: where the hatch is and how fast it's going.</summary>
    public readonly struct BoardingDragon
    {
        public readonly Vector3 Position, Velocity;
        public readonly Quaternion Rotation;
        public BoardingDragon(Vector3 position, Vector3 velocity, Quaternion rotation) { Position = position; Velocity = velocity; Rotation = rotation; }
        public static BoardingDragon From(FlightState flight) => new BoardingDragon(flight.Position, flight.Velocity, flight.Rotation);
        public Vector3 Hatch(BoardingTuning tuning) => Position + Rotation * tuning.HatchOffset;
    }

    /// <summary>The enemy being boarded this frame, as the encounter sees it.</summary>
    public readonly struct BoardingTarget
    {
        public readonly string Id;
        public readonly Vector3 Position, Velocity;
        public readonly Quaternion Rotation;
        public readonly bool Alive;
        /// <summary>SD-182: a part of a large craft has its own latch, in the target's frame; a fighter uses the tuning's.</summary>
        public readonly bool HasLatch;
        public readonly Vector3 LatchOffset;
        /// <summary>SD-182: an agile small craft the flyer is pulled toward once locked on.</summary>
        public readonly bool Pull;
        public BoardingTarget(string id, Vector3 position, Vector3 velocity, Quaternion rotation, bool alive = true)
        { Id = id; Position = position; Velocity = velocity; Rotation = rotation; Alive = alive; HasLatch = false; LatchOffset = default; Pull = false; }
        BoardingTarget(BoardingTarget t, bool pull)
        { Id = t.Id; Position = t.Position; Velocity = t.Velocity; Rotation = t.Rotation; Alive = t.Alive; HasLatch = t.HasLatch; LatchOffset = t.LatchOffset; Pull = pull; }
        /// <summary>The same target, marked as an agile craft the flyer is pulled toward.</summary>
        public BoardingTarget Pulled() => new BoardingTarget(this, true);
        public BoardingTarget(string id, Vector3 position, Vector3 velocity, Quaternion rotation, bool alive, Vector3 latchOffset)
        { Id = id; Position = position; Velocity = velocity; Rotation = rotation; Alive = alive; HasLatch = true; LatchOffset = latchOffset; Pull = false; }
    }

    /// <summary>The deployed member's controls: steer on the way over, hold Work on the enemy, Recall any time.</summary>
    public readonly struct BoardingInput
    {
        public readonly Vector2 Steer;
        public readonly float Throttle;
        public readonly bool Work, Recall, Piloting;

        /// <summary>Guided interception with an optional sideways trim.</summary>
        public BoardingInput(Vector2 steer, bool work = false, bool recall = false)
        { Steer = steer; Work = work; Recall = recall; Throttle = 0; Piloting = false; }

        BoardingInput(Vector2 steer, float throttle, bool work, bool recall)
        {
            Steer = FlightState.Finite(steer.sqrMagnitude) ? Vector2.ClampMagnitude(steer, 1) : Vector2.zero;
            Throttle = FlightState.Finite(throttle) ? Mathf.Clamp(throttle, -1, 1) : 0;
            Piloting = Steer != Vector2.zero || Throttle != 0;
            Work = work; Recall = recall;
        }

        /// <summary>Turn right/up and control speed in flight. Release both controls to resume interception.</summary>
        public static BoardingInput Piloted(Vector2 steer, float throttle, bool work, bool recall) =>
            new BoardingInput(steer, throttle, work, recall);
    }

    /// <summary>
    /// SD-164, Paul on December 27: deploy a family member out of the dragon during a dogfight, dock onto an
    /// enemy, dismantle it, and fly back into the dragon on demand, with the camera following them.
    /// Rules and motion only. The encounter adapter draws the member, applies the dismantle through the enemy's
    /// own state, and switches the camera. Nobody can be hurt or lost: a lost target, a recall or a long run
    /// always ends with the member flying home, and partial work on an enemy is kept.
    /// Every phase change keeps the member's velocity continuous, so no frame rate shows a snap.
    /// </summary>
    public sealed partial class BoardingState
    {
        public readonly BoardingTuning Tuning;
        readonly Dictionary<string, float> progressByTarget = new Dictionary<string, float>();
        Vector3 acceleration, facing = Vector3.forward, dragonVelocity, targetVelocity;
        float phaseTime, runTime, idle, workScale = 1, pull;
        bool plateReleased;
        Vector3 ejectionVelocity;
        public bool ClearingPlate => plateReleased && Phase == BoardingPhase.Returning && phaseTime < .42f;
        bool targetKnown, piloting;
        float pilotYaw, pilotPitch;

        public BoardingPhase Phase { get; private set; } = BoardingPhase.Aboard;
        public string Member { get; private set; } = "";
        public string TargetId { get; private set; } = "";
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        /// <summary>The direction the member faces, smoothed; the follow camera sits behind it.</summary>
        public Vector3 Facing => facing;
        /// <summary>Work done on the current target, 0 to 1.</summary>
        public float Progress => progressByTarget.TryGetValue(TargetId, out var p) ? p : 0;
        /// <summary>True once the suit's help has moved this target's work on. Help is not mastery.</summary>
        public bool Helped { get; private set; }
        public int Dismantles { get; private set; }
        public string LastDismantledId { get; private set; } = "";
        public int Runs { get; private set; }
        public bool Outside => Phase != BoardingPhase.Aboard;
        /// <summary>Seconds in the current phase; the animation beats read it.</summary>
        public float PhaseTime => phaseTime;
        /// <summary>How firmly the tether to an agile craft holds, 0 to 1. It eases in and lets go only when the run turns home.</summary>
        public float Pull => pull;
        /// <summary>The brief tug as the line goes taut. Letting go on recall must never replay the catch.</summary>
        public float Yank
        {
            get
            {
                if (Phase != BoardingPhase.Flying || !Tethered) return 0;
                // Bell curve with zero slope at each end, on the same clock as the tether.
                float arc = 4 * pull * (1 - pull);
                return arc * arc;
            }
        }
        /// <summary>True once a tether has taken hold this run.</summary>
        public bool Tethered { get; private set; }
        /// <summary>True while the member, not the dragon, is the one the player steers and the camera follows.</summary>
        public bool FollowMember => Phase >= BoardingPhase.Deploying && Phase <= BoardingPhase.Returning ||
            (UseHatch && Phase == BoardingPhase.Boarding);

        public BoardingState(BoardingTuning tuning = null) { Tuning = tuning ?? new BoardingTuning(); Tuning.Validate(); }

        /// <summary>Send a member out of the hatch toward a target. Only from aboard, one member at a time.</summary>
        public bool Deploy(string member, string targetId, BoardingDragon dragon) => Deploy(member, targetId, dragon, 1);

        /// <summary>As Deploy, with this run's work taking <paramref name="workScale"/> times DismantleSeconds: each family
        /// member sabotages in their own way and at their own pace (SD-182, SabotageStyle).</summary>
        public bool Deploy(string member, string targetId, BoardingDragon dragon, float workScale)
        {
            if (Phase != BoardingPhase.Aboard || string.IsNullOrWhiteSpace(member) || string.IsNullOrWhiteSpace(targetId) || !Finite(dragon.Position) || !Finite(dragon.Velocity)
                || !FlightState.Finite(workScale) || workScale <= 0) return false;
            Member = member; TargetId = targetId; Helped = false; this.workScale = workScale; pull = 0; Tethered = false;
            Position = dragon.Hatch(Tuning);
            carrier = dragon;
            Velocity = dragonVelocity = dragon.Velocity; acceleration = Vector3.zero; targetKnown = false;
            facing = dragon.Rotation * Vector3.forward; piloting = false;
            ResetTransfer();
            plateReleased = false;
            Enter(BoardingPhase.Deploying); runTime = 0; idle = 0; Runs++;
            return true;
        }

        /// <summary>Bring the member home now. Work done so far stays on the enemy.</summary>
        public bool Recall()
        {
            if (Phase < BoardingPhase.Deploying || Phase > BoardingPhase.Dismantling) return false;
            Enter(BoardingPhase.Returning);
            return true;
        }

        public void Tick(float dt, BoardingDragon dragon, BoardingTarget? target, BoardingInput input)
        {
            if (Phase == BoardingPhase.Aboard || !FlightState.Finite(dt) || dt <= 0 || !Finite(dragon.Position) || !Finite(dragon.Velocity)) return;
            phaseTime += dt; runTime += dt;
            carrier = dragon;
            if (rescuing) return; // FlyerState owns the tether deadline. Never steer or earn work in transit.
            // The dragon's own acceleration, led by the thrusters' lag, so a boosting dragon is still caught.
            Vector3 dragonLead = (dragon.Velocity - dragonVelocity) / dt * (2 / Rate);
            dragonVelocity = dragon.Velocity;
            bool targetHere = target.HasValue && target.Value.Alive && target.Value.Id == TargetId && Finite(target.Value.Position) && Finite(target.Value.Velocity);
            // The same for a fighter that turns. Without it the member trails its latch by metres.
            Vector3 targetLead = Tuning.BrakeEarly && targetHere && targetKnown ? (target.Value.Velocity - targetVelocity) / dt * (2 / Rate) : Vector3.zero;
            if (targetKnown = targetHere) targetVelocity = target.Value.Velocity;
            if (input.Recall) Recall();
            if (!targetHere && Phase >= BoardingPhase.Flying && Phase <= BoardingPhase.Dismantling) Enter(BoardingPhase.Returning);
            if (runTime > Tuning.MaxRunSeconds && Phase >= BoardingPhase.Deploying && Phase <= BoardingPhase.Dismantling) Enter(BoardingPhase.Returning);

            bool active = !InBay && input.Piloting && (Phase == BoardingPhase.Deploying || Phase == BoardingPhase.Flying);
            if (active)
            {
                // Start a turn from the suit's heading. Keep the course independent of the target
                // and camera so the pilot can keep turning, even all the way around.
                if (!piloting)
                {
                    pilotYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                    pilotPitch = Mathf.Asin(Mathf.Clamp(facing.y, -1, 1)) * Mathf.Rad2Deg;
                }
                pilotYaw += input.Steer.x * 90f * dt;
                pilotPitch = Mathf.Clamp(pilotPitch + input.Steer.y * 75f * dt, -80f, 80f);
            }
            piloting = active;
            if (TickHatchTransfer(dt, dragon)) return;
            Vector3 desired = Velocity;
            switch (Phase)
            {
                case BoardingPhase.Deploying:
                    // Pushed down and clear of the hatch, still carried at the dragon's speed.
                    desired = dragon.Velocity + dragon.Rotation * Vector3.down * Tuning.DeployPush;
                    // Control starts during the drop. Even full up leaves half the push for clearance.
                    if (piloting) desired += dragon.Rotation * new Vector3(input.Steer.x * Tuning.SteerSpeed,
                        input.Steer.y * Tuning.DeployPush * .5f, input.Throttle * Tuning.SteerSpeed);
                    if (phaseTime >= Tuning.DeploySeconds) Enter(targetHere ? BoardingPhase.Flying : BoardingPhase.Returning);
                    break;
                case BoardingPhase.Flying:
                {
                    var t = target.Value; Vector3 toward = Gap(Latch(t), t.Velocity, dt);
                    float distance = toward.magnitude;
                    if (distance <= Tuning.DockRange) { Enter(BoardingPhase.Docking); goto case BoardingPhase.Docking; }
                    Vector3 direction = toward / distance, right = Vector3.Cross(Vector3.up, direction), up;
                    if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
                    right = right.normalized; up = Vector3.Cross(direction, right);
                    Vector2 steer = Vector2.ClampMagnitude(!piloting && Finite(input.Steer) ? input.Steer : Vector2.zero, 1);
                    // Only the speed brakes here. The direction stays with the player's steering.
                    // An agile craft: once it is in tether range the pull eases in and lifts the top closing speed.
                    if (t.Pull && distance <= Tuning.PullRange) Tethered = true;
                    // The line briefly reels in harder than its sustained pull. Feed the extra demand through
                    // the same velocity spring and relative stopping limit, so a close catch cannot skip braking.
                    float top = Tuning.FlySpeed + Tuning.PullBoost * (pull + 2 * Yank);
                    float closing = Vector3.Dot(Velocity - t.Velocity, direction);
                    float speed = Tuning.BrakeEarly ? Mathf.Clamp((distance - closing * ArriveLead) * Tuning.ArriveGain, 0, top) : top;
                    desired = t.Velocity + targetLead + direction * speed + (right * steer.x + up * steer.y) * Tuning.SteerSpeed;
                    if (piloting)
                    {
                        // Fly in world space, independent of the enemy's velocity. Give the existing
                        // brake and tether a smooth handoff as the remaining stopping room runs out.
                        Vector3 course = Quaternion.Euler(-pilotPitch, pilotYaw, 0) * Vector3.forward;
                        float cruise = Tuning.FlySpeed * 1.5f;
                        float pilotSpeed = cruise + input.Throttle * (input.Throttle < 0 ? cruise : Tuning.FlySpeed);
                        float room = Mathf.Max(Tuning.DockRange, closing * ArriveLead);
                        float control = Mathf.Clamp01((distance - Tuning.DockRange) / room) * (1 - pull);
                        desired = Vector3.Lerp(desired, course * pilotSpeed, control);
                        if (!Tethered && phaseTime < 1f) desired = ClearHatch(dragon, desired, dt);
                    }
                    break;
                }
                case BoardingPhase.Docking:
                case BoardingPhase.Dismantling:
                {
                    var t = target.Value; Vector3 gap = Gap(Latch(t), t.Velocity, dt);
                    desired = t.Velocity + targetLead + (Phase == BoardingPhase.Dismantling && t.HasLatch && Tuning.BrakeEarly
                        ? Vector3.ClampMagnitude((gap - (Velocity - t.Velocity) * Tuning.ClingLead) * Tuning.ClingGain, Tuning.FlySpeed)
                        : Approach(gap, t.Velocity, Tuning.FlySpeed, Tuning.DockGain));
                    if (Phase == BoardingPhase.Docking)
                    {
                        // A jink can sweep the latch past the suit while it is still sliding across the deck.
                        // Stay on the same braking spring until the suit is moving with the racer.
                        const float maxLatchSpeed = 5f; // m/s relative to the racer
                        bool settled = !Tethered || (Velocity - t.Velocity).sqrMagnitude <= maxLatchSpeed * maxLatchSpeed;
                        if (settled && gap.magnitude <= Tuning.LatchDistance) { Enter(BoardingPhase.Dismantling); idle = 0; }
                    }
                    else
                    {
                        Work(dt, input.Work);
                        // A successful pressure release pushes the suit clear
                        // before the return burn. A recall never fires this.
                        if (UseHatch && Phase == BoardingPhase.Returning && t.HasLatch &&
                            LargeCraftState.IsBoardingId(t.Id) && SabotageStyle.For(Member) == SabotageStyle.Luna)
                        {
                            plateReleased = true;
                            ejectionVelocity = t.Velocity + t.Rotation * t.LatchOffset.normalized * 3.6f;
                            desired = ejectionVelocity;
                        }
                    }
                    break;
                }
                case BoardingPhase.Returning:
                case BoardingPhase.Boarding:
                {
                    if (ClearingPlate)
                    {
                        desired = ejectionVelocity;
                        break;
                    }
                    Vector3 gap = Gap(ReturnPoint(dragon, dt), dragon.Velocity, dt); float distance = gap.magnitude;
                    float gain = Phase == BoardingPhase.Boarding ? Tuning.BoardGain : Tuning.DockGain;
                    // Never slower than the dragon, so the member always catches up, however hard it boosts.
                    desired = dragon.Velocity + dragonLead + Approach(gap, dragon.Velocity, Tuning.ReturnSpeed, gain);
                    if (Phase == BoardingPhase.Returning && distance <= Tuning.BoardRange) Enter(BoardingPhase.Boarding);
                    else if (UseHatch && Phase == BoardingPhase.Boarding && distance < .40f &&
                             Door >= .99f && Extension >= .99f && (Velocity - dragon.Velocity).sqrMagnitude < 10)
                    { Catch(dragon, dt); return; }
                    else if (!UseHatch && Phase == BoardingPhase.Boarding && distance <= Tuning.AboardDistance && phaseTime >= Tuning.BoardSeconds)
                    { Enter(BoardingPhase.Aboard); Position = dragon.Hatch(Tuning); Velocity = dragon.Velocity; acceleration = Vector3.zero; return; }
                    break;
                }
            }
            // The tether eases in while it holds and out once the member heads home, so the thrusters never change in one frame.
            bool holding = Tethered && Phase >= BoardingPhase.Flying && Phase <= BoardingPhase.Dismantling;
            pull = Mathf.Clamp01(pull + (holding ? dt : -dt) / Tuning.PullEaseSeconds);
            Move(desired, dt);
            Face(Phase == BoardingPhase.Dismantling && target.HasValue ? target.Value.Position - Position : Velocity, dt);
        }

        void Face(Vector3 heading, float dt)
        {
            if (heading.sqrMagnitude > 1f) facing = Vector3.Lerp(facing, heading.normalized, 1 - Mathf.Exp(-Tuning.FacingResponse * dt)).normalized;
        }

        // A climb held from the drop must pass around the dragon's belly. Redirect only the
        // inward thrust while underneath, releasing the climb as the suit clears the hull.
        Vector3 ClearHatch(BoardingDragon dragon, Vector3 desired, float dt)
        {
            Vector3 up = dragon.Rotation * Vector3.up;
            Vector3 offset = Position - dragon.Position + dragon.Velocity * dt;
            Vector3 relative = desired - dragon.Velocity;
            float climb = Vector3.Dot(relative, up);
            if (climb <= 0 || Vector3.Dot(offset, up) >= 0) return desired;
            Vector3 outward = Vector3.ProjectOnPlane(offset, up);
            float radius = outward.magnitude;
            if (radius >= 10f) return desired;
            outward = radius > .01f ? outward / radius : dragon.Rotation * Vector3.forward;
            float clearance = Mathf.Clamp01((10f - radius) / 6f);
            float push = Mathf.Max(0, Tuning.FlySpeed - Vector3.Dot(relative, outward));
            return desired + (outward * push - up * climb) * clearance;
        }

        void Work(float dt, bool working)
        {
            float progress = Progress;
            if (working) { progress += dt / (Tuning.DismantleSeconds * workScale); idle = 0; }
            else if ((idle += dt) >= Tuning.HelpSeconds) { progress += dt * Tuning.HelpRate; Helped = true; }
            progressByTarget[TargetId] = Mathf.Min(1, progress);
            if (progress < 1) return;
            Dismantles++; LastDismantledId = TargetId; progressByTarget.Remove(TargetId);
            Enter(BoardingPhase.Returning);
        }

        Vector3 Latch(BoardingTarget target) => target.Position + target.Rotation * (target.HasLatch ? target.LatchOffset : Tuning.LatchOffset);

        /// <summary>From the member to a place on something that has already moved this frame, as the member has not. Braking
        /// early takes that frame back out. It was a metre at 60 fps, two at 30, and flickered when frames were uneven.</summary>
        Vector3 Gap(Vector3 place, Vector3 carrier, float dt) => place - Position - (Tuning.BrakeEarly ? carrier * dt : Vector3.zero);

        /// <summary>The speed to close a gap at, on top of what the member is closing in on. Braking early aims at where
        /// the member will be once the thrusters have answered, not at where they are.</summary>
        Vector3 Approach(Vector3 gap, Vector3 carrier, float top, float oldGain) => Tuning.BrakeEarly
            ? Vector3.ClampMagnitude((gap - (Velocity - carrier) * ArriveLead) * Tuning.ArriveGain, top)
            : Vector3.ClampMagnitude(gap * oldGain, top);

        /// <summary>Critically damped velocity spring, exact for a target held through the frame, then a
        /// trapezoid step. Velocity and acceleration stay continuous across every phase change.</summary>
        void Move(Vector3 desired, float dt)
        {
            // Quicker thrusters for direct input, with the same continuous velocity and acceleration.
            float rate = piloting && !Tethered && Phase <= BoardingPhase.Flying ? Mathf.Max(Rate, 8f) : Rate;
            float decay = Mathf.Exp(-rate * dt);
            Vector3 before = Velocity, offset = Velocity - desired, carry = (acceleration + rate * offset) * dt;
            acceleration = (acceleration - rate * carry) * decay;
            Velocity = desired + (offset + carry) * decay;
            Position += (before + Velocity) * (.5f * dt);
        }

        /// <summary>The thrusters' response this frame: stiffer while a tether holds. The leads follow it, so a stiffer suit
        /// doesn't over-lead a jinking craft or brake too early.</summary>
        float Rate => Mathf.Lerp(Tuning.Response, Tuning.PullResponse, pull);
        float ArriveLead => Tuning.ArriveLead * (Tuning.Response / Rate);

        void Enter(BoardingPhase phase) { Phase = phase; phaseTime = 0; }

        static bool Finite(Vector3 v) => FlightState.Finite(v.x) && FlightState.Finite(v.y) && FlightState.Finite(v.z);
        static bool Finite(Vector2 v) => FlightState.Finite(v.x) && FlightState.Finite(v.y);
    }
}
