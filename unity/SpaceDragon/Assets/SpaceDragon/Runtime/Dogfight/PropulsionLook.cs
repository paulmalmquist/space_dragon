using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public enum PropulsionMode { Cruise = 0, Boost = 1, Brake = 2 }

    /// <summary>
    /// What the wing engines show, from the same speed value that drives the flight sound (SD-155).
    /// Boost lights with a short ignition kick, lengthens and whitens the plumes and adds shock rings
    /// and heat haze. Braking dims the main plumes, fires forward retro jets and opens the air brakes.
    /// Cruise sits between. Each value rises and falls at its own rate so changes read as machinery
    /// spooling up and down, not a switch. Presentation only: no thrust, speed or rule reads it.
    /// </summary>
    public sealed class PropulsionLook
    {
        public const float BoostRise = 10f, BoostFall = 3.5f, RetroRise = 12f, RetroFall = 5f, FlapRise = 6f, FlapFall = 4f, HeatRate = 1.6f;
        const float OpposedJetCutoff = 24f;
        public PropulsionMode Mode { get; private set; }
        /// <summary>Main plume strength, 0 to about 1.3.</summary>
        public float Thrust { get; private set; } = .55f;
        /// <summary>A short swell when boost lights, 0 to 1, fading in about a third of a second.</summary>
        public float Ignition { get; private set; }
        /// <summary>How far into boost the engines are, 0 to 1: shock rings and white-hot cores.</summary>
        public float Afterburn { get; private set; }
        /// <summary>Forward retro jets, 0 to 1.</summary>
        public float Retro { get; private set; }
        /// <summary>Air brakes, 0 closed to 1 fully open.</summary>
        public float Flaps { get; private set; }
        /// <summary>Slow engine heat, 0 to 1, for haze and glowing vents.</summary>
        public float Heat { get; private set; } = .3f;
        /// <summary>Main plume opacity relative to cruise. Retros choke the rear exhaust as they spool up.</summary>
        public float MainOpacity => Mathf.Clamp01(Thrust / .45f) * (1 - .8f * Retro);
        bool wasBoosting;

        /// <summary>One forward braking plume in the local frame of its wing engine.</summary>
        public static (Vector3 position, Quaternion rotation) BrakeJetPose(bool port, bool upper)
        {
            float lateral = port ? -1f : 1f, vertical = upper ? 1f : -1f;
            // Seat the source at radius 0.14 m, just inside the tapered shell at z=0.42.
            var origin = new Vector3(lateral * .112f, vertical * .084f, .42f);
            // The shared exhaust mesh extends down -Z. Aim that axis forward and away from the intake.
            var direction = new Vector3(lateral * .49f, vertical * .21f, .85f);
            return (origin, Quaternion.FromToRotation(Vector3.back, direction));
        }

        public void Reset() { Mode = PropulsionMode.Cruise; Thrust = .55f; Ignition = Afterburn = Retro = Flaps = 0; Heat = .3f; wasBoosting = false; }

        /// <param name="speed01">Flight speed from slowest to fastest boost, 0 to 1, the flight sound's value.</param>
        public void Tick(float dt, float speed01, bool boosting, bool braking)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return;
            dt = Mathf.Min(dt, .25f);
            float speed = float.IsNaN(speed01) || float.IsInfinity(speed01) ? 0 : Mathf.Clamp01(speed01);
            Mode = braking ? PropulsionMode.Brake : boosting ? PropulsionMode.Boost : PropulsionMode.Cruise;
            if (Mode == PropulsionMode.Boost && !wasBoosting) Ignition = 1;
            wasBoosting = Mode == PropulsionMode.Boost;
            Ignition = Mode == PropulsionMode.Brake
                ? Approach(Ignition, 0, OpposedJetCutoff, dt)
                : Mathf.Max(0, Ignition - dt * 3);

            float thrustTarget = Mode == PropulsionMode.Brake ? .12f : Mode == PropulsionMode.Boost ? .85f + .35f * speed : .35f + .4f * speed;
            float rearCutoff = Mode == PropulsionMode.Brake ? OpposedJetCutoff : BoostFall;
            Thrust = Approach(Thrust, thrustTarget, thrustTarget > Thrust ? BoostRise : rearCutoff, dt);
            Afterburn = Approach(Afterburn, Mode == PropulsionMode.Boost ? 1 : 0, Mode == PropulsionMode.Boost ? BoostRise * .6f : rearCutoff, dt);
            float retroRate = Mode == PropulsionMode.Brake ? RetroRise : Mode == PropulsionMode.Boost ? OpposedJetCutoff : RetroFall;
            Retro = Approach(Retro, Mode == PropulsionMode.Brake ? 1 : 0, retroRate, dt);
            Flaps = Approach(Flaps, Mode == PropulsionMode.Brake ? 1 : 0, Mode == PropulsionMode.Brake ? FlapRise : FlapFall, dt);
            float heatTarget = Mode == PropulsionMode.Boost ? 1 : Mode == PropulsionMode.Brake ? .45f : .2f + .3f * speed;
            Heat = Approach(Heat, heatTarget, HeatRate, dt);
        }

        // Exponential approach: frame-rate independent, never overshoots.
        static float Approach(float value, float target, float rate, float dt) => target + (value - target) * Mathf.Exp(-rate * dt);
    }
}
