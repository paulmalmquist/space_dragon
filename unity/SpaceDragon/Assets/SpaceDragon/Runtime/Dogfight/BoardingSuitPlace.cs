using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Where the boarding suit is drawn. The rules dock it within half a metre of its latch, still facing the way it
    /// flew. Drawn just so, it hopped across that gap and snapped to the fighter's heading in one frame, and twirled
    /// half a turn on leaving, when its heading swung through straight down. At the old 43 m/s nobody could see the
    /// hop; at the calm arrival's walking pace they would. So the drawn suit eases onto the hull and off it again,
    /// turns like a body with weight, and sits exactly on the latch in between, however the fighter banks.
    /// </summary>
    public sealed class BoardingSuitPlace
    {
        /// <summary>How quickly the suit settles onto the hull and lets go of it (1/s): about two thirds of a second.</summary>
        public float Response = 7f;
        /// <summary>How firmly it turns (1/s), and the fastest it may turn (deg/s).</summary>
        public float TurnResponse = 9f, TurnLimit = 360f;

        float hold, holdVelocity;
        Vector3 offset; // from where the rules have the member to the latch
        Vector3 spin; // radians a second
        Quaternion turn = Quaternion.identity; // against the fighter while on it, otherwise against the world
        bool outside, onFighter;

        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;

        /// <param name="hatch">Where the hatch is, for while the member is aboard.</param>
        /// <param name="latch">The latch on the fighter while the member works on it, otherwise nothing.</param>
        /// <param name="fighter">That fighter's rotation.</param>
        public void Tick(float dt, BoardingState boarding, Vector3 hatch, Vector3? latch, Quaternion fighter, bool snap = false)
        {
            if (!boarding.Outside) { Position = hatch; hold = holdVelocity = 0; offset = spin = Vector3.zero; outside = onFighter = false; return; }
            bool on = latch.HasValue;
            if (on) offset = latch.Value - boarding.Position;
            Quaternion flying = Quaternion.LookRotation(boarding.Facing);
            if (!boarding.Tuning.BrakeEarly)
            {
                // The old way: on the latch at once, then a quick slide off it.
                hold = on ? 1 : snap ? 0 : hold * Mathf.Exp(-8 * dt);
                Position = boarding.Position + offset * hold;
                Rotation = on ? fighter : flying;
                return;
            }
            float goal = on ? 1 : 0;
            if (snap) { hold = goal; holdVelocity = 0; }
            else if (dt > 0) hold = Mathf.Clamp01(Spring(hold, ref holdVelocity, goal, Response, dt));
            Position = boarding.Position + offset * hold;

            // On the hull it turns with the fighter, so a banking one can't leave it behind.
            if (on != onFighter) turn = on ? Quaternion.Inverse(fighter) * Rotation : Rotation;
            Quaternion rest = on ? Quaternion.identity : flying;
            if (snap || !outside) { turn = rest; spin = Vector3.zero; }
            else if (dt > 0) turn = Turn(turn, rest, dt);
            onFighter = on; outside = true;
            Rotation = on ? fighter * turn : turn;
        }

        /// <summary>One step of a critically damped turn that never goes faster than TurnLimit.</summary>
        Quaternion Turn(Quaternion from, Quaternion to, float dt)
        {
            Quaternion gap = from * Quaternion.Inverse(to);
            if (gap.w < 0) gap = new Quaternion(-gap.x, -gap.y, -gap.z, -gap.w); // the short way round
            var axis = new Vector3(gap.x, gap.y, gap.z);
            float sine = axis.magnitude;
            Vector3 left = sine > 1e-6f ? axis * (2 * Mathf.Atan2(sine, gap.w) / sine) : Vector3.zero;
            // A spring pulled from this far runs at exactly the limit.
            left = Vector3.ClampMagnitude(left, 2 * TurnLimit * Mathf.Deg2Rad / TurnResponse);
            float x = spin.x, y = spin.y, z = spin.z;
            Vector3 step = new Vector3(Spring(left.x, ref x, 0, TurnResponse, dt), Spring(left.y, ref y, 0, TurnResponse, dt), Spring(left.z, ref z, 0, TurnResponse, dt)) - left;
            spin = new Vector3(x, y, z);
            float by = step.magnitude;
            return by > 1e-7f ? Quaternion.AngleAxis(by * Mathf.Rad2Deg, step / by) * from : from;
        }

        static float Spring(float value, ref float velocity, float target, float rate, float dt)
        {
            float offset = value - target, decay = Mathf.Exp(-rate * dt), carry = (velocity + rate * offset) * dt;
            velocity = (velocity - rate * carry) * decay;
            return target + (offset + carry) * decay;
        }
    }
}
