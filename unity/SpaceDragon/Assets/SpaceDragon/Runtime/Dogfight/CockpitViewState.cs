using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // Presentation only. The chase spring keeps following the same flight while seated.
    public sealed class CockpitViewState
    {
        readonly ViewSwitchTuning tuning = new ViewSwitchTuning();
        readonly ViewSpring seat = new ViewSpring();
        float guard;
        public bool Active => seat.Active;
        public float Blend => seat.Blend;

        public void Reset(bool seated)
        {
            seat.Reset(seated);
            guard = 0;
        }

        public bool Toggle()
        {
            if (guard > .000001f) return false;
            BeginSwitch(!Active);
            return true;
        }

        void BeginSwitch(bool seated)
        {
            seat.Begin(seated, tuning.SeatSeconds);
            guard = tuning.SwitchLock;
        }

        public void Step(float dt, bool available, bool reducedMotion)
        {
            if (!available && Active) BeginSwitch(false);
            guard = Mathf.Max(0, guard - dt);
            seat.Step(dt, reducedMotion);
        }
    }

    // A single axis of camera travel. CANOPY and the proposed cabin share the same response.
    internal sealed class ViewSpring
    {
        public bool Active { get; private set; }
        public float Blend { get; private set; }
        float duration, remaining, from, slope, fromSlope, damping;

        public void Reset(bool active)
        {
            Active = active;
            Blend = from = active ? 1 : 0;
            duration = remaining = slope = fromSlope = 0;
        }

        public void Begin(bool active, float seconds)
        {
            if (active == Active) return;
            from = Blend;
            // The rising and falling cabin springs take different times. Preserve velocity in seconds.
            fromSlope = duration > 0 ? slope * (seconds / duration) : 0;
            // A fast entry followed by a slow exit can otherwise carry the rig past
            // the end of its rail. t*(1-t)^2 peaks at 4/27. Dampen only the excess
            // tangent, preserving the velocity at t=0 and the resting end at t=1.
            float room = fromSlope > 0 ? 1 - from : from;
            if (room <= 0) fromSlope = 0;
            damping = seconds > duration && room > 0
                ? Mathf.Max(0, Mathf.Abs(fromSlope) / room - 27f / 4f) : 0;
            Active = active;
            remaining = duration = seconds;
        }

        public void Step(float dt, bool reducedMotion)
        {
            remaining = Mathf.Max(0, remaining - dt);
            if (remaining < .00001f || reducedMotion)
            {
                remaining = slope = 0;
                Blend = Active ? 1 : 0;
                return;
            }
            // Closed-form critically damped response, eased to rest at the finite endpoint.
            float t = 1 - remaining / duration, u = 1 - t, decay = Mathf.Exp(-t);
            float travel = (Active ? 1 : 0) - from;
            float residual = (1 + 3 * t) * decay * u * u;
            float rate = t * (11 - 3 * t) * decay * u;
            // Losing the seat just after a reversal can catch us already
            // travelling towards chase. Decay the remaining distance faster
            // in this case, preserving speed without crossing the endpoint.
            if (fromSlope * travel > 0)
            {
                float approach = fromSlope / travel, divisor = 1 + approach * t;
                Blend = from + travel * (1 - residual / divisor);
                slope = travel * (rate + approach * residual / divisor) / divisor;
                return;
            }
            // A reversal after the guard can catch the previous move in flight.
            // The cubic tangent preserves its exact slope in normalized time
            // and contributes neither displacement nor velocity at the finish.
            if (damping == 0)
            {
                Blend = from + travel * (1 - residual) + fromSlope * t * u * u;
                slope = travel * rate + fromSlope * u * (1 - 3 * t);
                return;
            }
            float tangent = fromSlope / (1 + damping * t);
            Blend = from + travel * (1 - residual) + tangent * t * u * u;
            slope = travel * rate + tangent * u * (u / (1 + damping * t) - 2 * t);
        }
    }
}
