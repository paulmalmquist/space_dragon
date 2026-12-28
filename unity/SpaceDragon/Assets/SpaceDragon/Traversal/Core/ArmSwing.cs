using System;

namespace SpaceDragon.Traversal
{
    /// <summary>One arm, measured against the chest. Degrees.</summary>
    public struct ArmAngles
    {
        /// <summary>Upper arm ahead of the chest's down line. Behind is negative.</summary>
        public double forward;
        /// <summary>Upper arm out to the side, away from the body.</summary>
        public double outward;
        /// <summary>Elbow bend: 0 is a straight arm.</summary>
        public double elbow;
    }

    /// <summary>
    /// The hero's arms while he walks and runs, worked out from his own legs so they can't drift
    /// out of step: each arm swings opposite the leg on its side, by more the faster he goes, with
    /// the elbow bending more as the arm comes forward. A light pendulum on top carries the arms
    /// on when he stops short or lands, then lets them settle.
    ///
    /// The four baked loops are adult motion capture. The run and sprint loops hold both upper
    /// arms behind the chest and out to the side (see ArmSwingTests), which reads as stiff,
    /// flapping arms at the Playground's speeds. Presentation only: nothing here reads or writes
    /// game state.
    /// </summary>
    public sealed class ArmSwing
    {
        /// <summary>Loop speeds the numbers below belong to, as in PersonMotionData: idle, walk, run, sprint.</summary>
        private static readonly double[] Speeds = { 0.0, 0.799, 2.275, 4.613 };
        /// <summary>Resting angle of the upper arm. A little behind the chest, as people carry their arms.</summary>
        private static readonly double[] Bias = { -6, -5, -8, -9 };
        /// <summary>Arm swing per degree of leg swing.</summary>
        private static readonly double[] Gain = { 0, 0.75, 0.86, 0.9 };
        private static readonly double[] Outward = { 9, 8, 10, 11 };
        private static readonly double[] Elbow = { 23, 20, 78, 88 };
        /// <summary>Extra elbow bend per degree the arm is ahead of its resting angle.</summary>
        private static readonly double[] ElbowFollow = { 0, 0.3, 0.4, 0.42 };

        /// <summary>The pendulum: about 1.4 swings a second, losing most of its swing in under a second.</summary>
        public const double PendulumRate = 2 * Math.PI * 1.4, PendulumDamping = 0.34;
        /// <summary>Degrees a second of forward swing for each m/s² he slows down, and for a full landing.</summary>
        public const double StopKick = 32, LandKick = 70, MaxCarry = 22;
        /// <summary>How quickly the arm's character follows a change of speed.</summary>
        public const double SpeedRate = 6;
        private const double MaxStep = 1.0 / 240;

        private double speed, carry, carrySpeed;
        private bool begun;

        public ArmAngles Left, Right;
        /// <summary>Degrees the pendulum adds to both arms' forward angle right now.</summary>
        public double Carry => carry;
        /// <summary>The smoothed ground speed the arms are following.</summary>
        public double Speed => speed;

        public void Reset() { begun = false; carry = carrySpeed = 0; speed = 0; }

        /// <summary>
        /// One frame. Thigh angles are each thigh's forward angle against the chest, in degrees, as
        /// the loops posed it this frame; ground speed is in m/s; landing is 0 to 1.
        /// </summary>
        public void Step(double thighLeft, double thighRight, double groundSpeed, double seconds, double landing = 0)
        {
            double dt = Finite(seconds) ? Math.Max(0, seconds) : 0;
            double target = Finite(groundSpeed) ? Math.Max(0, groundSpeed) : 0;
            if (!begun) { speed = target; begun = true; }
            double was = speed;
            speed = PersonMotion.Damp(speed, target, SpeedRate, dt);
            // Slowing down throws the arms forward; speeding up leaves them behind.
            double push = dt > 1e-9 ? -(speed - was) / dt * StopKick : 0;
            if (landing > 0) carrySpeed += Math.Min(1, landing) * LandKick;
            for (double left = dt; left > 1e-12;)
            {
                double step = Math.Min(MaxStep, left);
                carrySpeed += (push - PendulumRate * PendulumRate * carry - 2 * PendulumDamping * PendulumRate * carrySpeed) * step;
                carry += carrySpeed * step;
                left -= step;
            }
            if (Math.Abs(carry) > MaxCarry) { carry = Math.Sign(carry) * MaxCarry; carrySpeed = 0; }

            double thighs = Finite(thighLeft) && Finite(thighRight) ? (thighRight - thighLeft) * 0.5 : 0;
            double gain = Curve(Gain), bias = Curve(Bias), outward = Curve(Outward), elbow = Curve(Elbow), follow = Curve(ElbowFollow);
            Left = Arm(bias + gain * thighs, outward, elbow, follow, bias);
            Right = Arm(bias - gain * thighs, outward, elbow, follow, bias);
        }

        private ArmAngles Arm(double swing, double outward, double elbow, double follow, double bias)
        {
            double forward = swing + carry;
            return new ArmAngles
            {
                forward = forward,
                // The hand comes in toward the middle on the way forward.
                outward = Math.Max(3, outward - 0.12 * Math.Max(0, forward - bias)),
                elbow = Math.Max(5, Math.Min(125, elbow + follow * (swing - bias) + 0.25 * Math.Max(0, carry))),
            };
        }

        /// <summary>Linear between the loop speeds; past the sprint loop the sprint numbers hold.</summary>
        private double Curve(double[] values)
        {
            if (speed <= Speeds[0]) return values[0];
            for (int i = 0; i < Speeds.Length - 1; i++)
                if (speed < Speeds[i + 1]) return values[i] + (values[i + 1] - values[i]) * (speed - Speeds[i]) / (Speeds[i + 1] - Speeds[i]);
            return values[values.Length - 1];
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
