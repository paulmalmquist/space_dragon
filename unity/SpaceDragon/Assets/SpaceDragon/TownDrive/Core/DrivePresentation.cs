using System;

namespace SpaceDragon.TownDrive
{
    /// <summary>Presentation values never feed back into authoritative physics or checkpoints.</summary>
    public static class DrivePresentation
    {
        public static DrivePose Interpolate(DriveState previous, DriveState current, double alpha, bool paused = false, bool snap = false)
        {
            double elapsed = current.elapsedSeconds - previous.elapsedSeconds;
            double travel = DriveMath.Hypot(current.x - previous.x, current.z - previous.z);
            double maximumTravel = Math.Max(2, Math.Max(Math.Abs(previous.speed), Math.Abs(current.speed)) * DriveSimulation.StepSeconds * 2 + .5);
            double angle = DriveMath.AngleDelta(current.yaw, previous.yaw);
            if (paused || snap || elapsed <= 0 || elapsed > DriveSimulation.StepSeconds * 1.5 || travel > maximumTravel || Math.Abs(angle) > .5) return current.Pose();
            double amount = DriveMath.Finite(alpha) ? DriveMath.Clamp(alpha, 0, 1) : 1;
            return new DrivePose { x = previous.x + (current.x - previous.x) * amount, z = previous.z + (current.z - previous.z) * amount,
                yaw = previous.yaw + angle * amount, speed = previous.speed + (current.speed - previous.speed) * amount };
        }
        public static double SmoothSteering(double previous, double desired, double dt, bool paused = false)
        {
            if (paused) return previous;
            double elapsed = DriveMath.Finite(dt) ? DriveMath.Clamp(dt, 0, .1) : 0;
            return previous + ((DriveMath.Finite(desired) ? DriveMath.Clamp(desired, -1, 1) : 0) - previous) * (1 - Math.Exp(-elapsed * 14));
        }

        /// <summary>Quality loop switch: the shown steering eases with a critically damped spring,
        /// so its turning speed never jumps in one frame when a key goes down or the wheel reverses.
        /// Off falls back to the old one-pole filter.</summary>
        public static bool SpringSteering = true;
        /// <summary>Spring rate relative to the old filter's 14 per second; 1.7 settles in about the same time.</summary>
        public const double SteeringSpringRate = 14 * 1.7;

        /// <summary>Shown wheel angle (-1..1) with its turning speed carried between frames.
        /// Exact for any frame length, so 30 and 240 frames a second land in the same place.</summary>
        public static double SmoothSteering(double previous, ref double velocity, double desired, double dt, bool paused = false)
        {
            if (!SpringSteering)
            {
                double before = previous, next = SmoothSteering(previous, desired, dt, paused);
                double step = DriveMath.Finite(dt) ? DriveMath.Clamp(dt, 0, .1) : 0;
                velocity = step > 0 && !paused ? (next - before) / step : paused ? velocity : 0;
                return next;
            }
            if (paused) return previous;
            if (!DriveMath.Finite(velocity)) velocity = 0;
            double elapsed = DriveMath.Finite(dt) ? DriveMath.Clamp(dt, 0, .1) : 0;
            if (elapsed <= 0) return previous;
            double target = DriveMath.Finite(desired) ? DriveMath.Clamp(desired, -1, 1) : 0;
            double rate = SteeringSpringRate, offset = previous - target, decay = Math.Exp(-rate * elapsed);
            double carry = (velocity + rate * offset) * elapsed;
            velocity = (velocity - rate * carry) * decay;
            return target + (offset + carry) * decay;
        }
    }

    /// <summary>Extra framing for forward road travel only. All distances in metres.</summary>
    public struct DriveChase
    {
        private double turnAim;
        public double Rise { get; private set; }
        public double AimX { get; private set; }

        public double Shorten { get; private set; }
        public double Pullback { get; private set; }

        public static bool SpringOrbit = true;
        public const double LookLimit = 1.48, LookSpeed = 4, LookSpringRate = 14 * 1.7;

        // Q/E road orbit, in radians. A critically damped spring is two equal
        // exponential filters in series. Cap the first filter at 4 rad/s so the
        // second one eases into the same speed limit even on a full reversal.
        public static double Look(double previous, ref double velocity, double target, double dt)
        {
            double seconds = DriveMath.Clean(dt, 0, .1);
            previous = DriveMath.Clean(previous, -LookLimit, LookLimit);
            target = DriveMath.Clean(target, -LookLimit, LookLimit);
            velocity = DriveMath.Clean(velocity, -LookSpeed, LookSpeed);
            if (seconds <= 0) return previous;
            if (!SpringOrbit)
            {
                double next = Look(previous, target, seconds);
                velocity = (next - previous) / seconds;
                return next;
            }

            // The first filter leads the shown angle by velocity / rate.
            // Integrate its constant-speed part up to the exact crossing,
            // including when that falls partway through a frame.
            const double rate = LookSpringRate;
            velocity = DriveMath.Clamp(velocity, (-LookLimit - previous) * rate, (LookLimit - previous) * rate);
            double gap = target - (previous + velocity / rate);
            double linear = DriveMath.Clamp((Math.Abs(gap) - LookSpeed / rate) / LookSpeed, 0, seconds);
            if (linear > 0)
            {
                double speed = Math.Sign(gap) * LookSpeed, start = velocity;
                velocity = speed + (start - speed) * Math.Exp(-rate * linear);
                previous += speed * linear + (start - velocity) / rate;
                seconds -= linear;
                if (seconds <= 0) return previous;
            }

            // Inside the cap both filters ease freely, just like the wheel.
            double offset = previous - target, decay = Math.Exp(-rate * seconds);
            double carry = (velocity + rate * offset) * seconds;
            velocity = (velocity - rate * carry) * decay;
            return target + (offset + carry) * decay;
        }

        // Original speed-limited orbit for comparisons and rollback.
        public static double Look(double previous, double target, double dt)
        {
            const double rate = LookSpeed, ease = 14;
            double seconds = DriveMath.Clean(dt, 0, .1);
            double error = target - previous;
            double linear = DriveMath.Clamp((Math.Abs(error) - rate / ease) / rate, 0, seconds);
            double remaining = error - Math.Sign(error) * rate * linear;
            return target - remaining * Math.Exp(-ease * (seconds - linear));
        }

        public void Update(double speed, double rollDegrees, double lookYaw, double dt, bool enabled, bool paused, bool snap, double aspect = 16.0 / 9)
        {
            if (!enabled) { this = default; return; }
            // Freeze suspension response on pause. The window can still resize
            // and releasing input can recenter the orbit without advancing time.
            if (!paused)
            {
                // The sprung body leans away from a bend. Its signed roll tells us
                // which way the van actually turned, even with steering assist.
                double amount = DriveMath.Clean((speed - 2) / 6, 0, 1);
                double rise = .85 * amount;
                double aim = DriveMath.Clean(rollDegrees * 1.8, -1.2, 1.2) * amount;
                double seconds = DriveMath.Clean(dt, 0, .1);
                // Ease elevation more slowly than the turn. Never inherit a bend on reset.
                Rise += (rise - Rise) * (snap ? 1 : 1 - Math.Exp(-4 * seconds));
                turnAim = snap ? 0 : turnAim + (aim - turnAim) * (1 - Math.Exp(-9 * seconds));
            }
            // Look yaw is already eased by the input handler. Do not lag behind
            // that orbit or the van drifts to the edge when looking out of a turn.
            AimX = turnAim * DriveMath.Clean(1 - Math.Abs(lookYaw) / .25, 0, 1);
            // Bring the aim point closer to the van during a side look at 4:3.
            double narrow = DriveMath.Clean((1.5 - aspect) * 6, 0, 1);
            Shorten = .299 * narrow * DriveMath.Clean(Math.Abs(lookYaw) / .65, 0, 1);
            Pullback = 0;
            if (aspect > 0 && aspect < 4.0 / 3)
            {
                // Aim closer to the van's centre as its flank comes into view.
                double yaw = DriveMath.Clean(Math.Abs(lookYaw), 0, 1.48);
                double t = Math.Min(1, yaw / .5);
                double centre = DriveMath.Clamp((4.0 / 3 - aspect) / .6, 0, 1);
                Shorten += (2.3 - Shorten) * centre * t * t * (3 - 2 * t);
                // Only portrait views need extra distance. Squared sine keeps
                // the arm still at zero look and eases it towards broadside.
                double portrait = DriveMath.Clamp((.875 - aspect) / .3125, 0, 1);
                double side = Math.Sin(yaw);
                Pullback = portrait * 4.2 * side * side / (.32 + side * side);
            }
        }
    }
}
