using System;

namespace SpaceDragon.TownDrive
{
    /// <summary>
    /// Sprung body motion in the van's local frame. The view samples completed
    /// road poses. Steering, tire pivots and collision shapes remain on the road.
    /// </summary>
    public sealed class DriveRide
    {
        private DrivePose previous;
        private bool seeded;
        private Spring pitch, roll, lift;

        // +Z forward. A positive X rotation lowers the nose. A positive Z
        // rotation lowers the left side, the outside of a right-hand turn.
        public double PitchDegrees => DriveMath.Clamp(pitch.Value, -.8, .8);
        public double RollDegrees => DriveMath.Clamp(roll.Value, -1, 1);
        public double LiftMetres => DriveMath.Clamp(lift.Value, -.006, .002);

        public void Update(DrivePose pose, double dt, bool paused, bool snap, bool reducedMotion)
        {
            bool valid = DriveMath.Finite(pose.x) && DriveMath.Finite(pose.z)
                && DriveMath.Finite(pose.yaw) && DriveMath.Finite(pose.speed);
            var last = previous;
            previous = pose;
            if (!valid || !seeded || reducedMotion || (snap && !paused))
            {
                pitch = roll = lift = default;
                seeded = valid;
                return;
            }
            if (paused || !DriveMath.Finite(dt) || dt <= 0) return;

            // A long frame consumes at most .1 s of the road simulation.
            // Repositioning the vehicle is never a suspension impact.
            double seconds = Math.Min(dt, .1);
            double speed = .5 * (last.speed + pose.speed);
            double turn = DriveMath.AngleDelta(pose.yaw, last.yaw);
            double travel = DriveMath.Hypot(pose.x - last.x, pose.z - last.z);
            if (travel > 2 + Math.Abs(speed) * seconds || Math.Abs(turn) > .5)
            {
                pitch = roll = lift = default;
                return;
            }

            // Coefficients are art tuning in degrees per m/s². Using signed
            // velocity keeps reverse braking and cornering physically consistent.
            double longitudinal = DriveMath.Clean((pose.speed - last.speed) / seconds, -10, 10);
            double lateral = DriveMath.Clean(speed * turn / seconds, -5.5, 5.5);
            double dive = -.072 * longitudinal;
            double lean = .17 * lateral;
            // Slight compression under load, then a single settling rebound.
            // No oscillator running when parked or cruising in a straight line.
            double heave = -.004 * dive * dive - .003 * lean * lean;
            double decay = Math.Exp(-8 * seconds);
            double c = decay * Math.Cos(6 * seconds), s = decay * Math.Sin(6 * seconds) / 6;
            pitch.Step(dive, c, s);
            roll.Step(lean, c, s);
            lift.Step(heave, c, s);
        }

        // Exact damped spring response with the sampled load held for one
        // frame. Natural frequency 10 rad/s, damping ratio .8. No substeps.
        private struct Spring
        {
            public double Value;
            private double velocity;
            public void Step(double target, double c, double s)
            {
                double offset = Value - target;
                Value = target + (c + 8 * s) * offset + s * velocity;
                velocity = (c - 8 * s) * velocity - 100 * s * offset;
                if (target == 0 && Math.Abs(Value) < 1e-8 && Math.Abs(velocity) < 1e-7)
                    Value = velocity = 0;
            }
        }
    }
}
