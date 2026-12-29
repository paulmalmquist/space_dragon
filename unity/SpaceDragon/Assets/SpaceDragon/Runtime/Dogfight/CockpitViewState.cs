using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // Presentation only. The chase spring keeps following the same flight while seated.
    public sealed class CockpitViewState
    {
        public const float Duration = .35f, SwitchGuard = .25f;
        public bool Active { get; private set; }
        public float Blend { get; private set; }
        float remaining, guard, from, slope, fromSlope;

        public void Reset(bool seated)
        {
            Active = seated;
            Blend = from = seated ? 1 : 0;
            remaining = guard = slope = fromSlope = 0;
        }

        public bool Toggle()
        {
            if (guard > .000001f) return false;
            BeginSwitch(!Active);
            return true;
        }

        void BeginSwitch(bool seated)
        {
            from = Blend;
            fromSlope = slope;
            Active = seated;
            remaining = Duration;
            guard = SwitchGuard;
        }

        public void Step(float dt, bool available, bool reducedMotion)
        {
            if (!available && Active) BeginSwitch(false);
            guard = Mathf.Max(0, guard - dt);
            remaining = Mathf.Max(0, remaining - dt);
            if (remaining < .00001f || reducedMotion)
            {
                remaining = slope = 0;
                Blend = Active ? 1 : 0;
                return;
            }
            // Closed-form critically damped response, eased to rest at the finite endpoint.
            float t = 1 - remaining / Duration, u = 1 - t, decay = Mathf.Exp(-t);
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
            Blend = from + travel * (1 - residual) + fromSlope * t * u * u;
            slope = travel * rate + fromSlope * u * (1 - 3 * t);
        }
    }
}
