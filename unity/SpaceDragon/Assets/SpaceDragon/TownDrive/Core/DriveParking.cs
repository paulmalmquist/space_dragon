using System;

namespace SpaceDragon.TownDrive
{
    /// <summary>Local metres relative to the garden gate. The parking manoeuvre
    /// and step out of the open driver door share one pauseable clock.</summary>
    public readonly struct DriveParking
    {
        public const double Duration = 4.6, RollSeconds = 2.15, VanX = 3.45, ParkedZ = -16.42;
        public const double SeatX = -.46, SeatY = 1.42, SeatZ = .42;
        private const double Run = 4.58;
        public readonly double VanZ, Speed, Door, EyeX, EyeY, EyeZ, Turn;

        public DriveParking(double elapsed, bool stationary = false)
        {
            double t = DriveMath.Clean(elapsed, 0, Duration);
            double roll = stationary ? 0 : Math.Max(0, 1 - t / RollSeconds);
            VanZ = ParkedZ - Run * roll * roll;
            Speed = 2 * Run / RollSeconds * roll;
            Door = Ease(2.04, 2.64, t) * (1 - Ease(3.68, 4.19, t));
            Turn = Ease(2.16, 2.88, t) * (1 - Ease(3.39, 4.53, t));
            double duck = Ease(2.58, 3.04, t), clear = Ease(3, 3.54, t), walk = Ease(3.47, Duration, t);
            EyeX = Mix(VanX + Mix(Mix(SeatX, -1.20, duck), -1.92, clear), 0, walk);
            EyeY = Mix(Mix(SeatY, 1.34, duck), 1.62, clear);
            EyeZ = Mix(VanZ + Mix(Mix(SeatZ, .38, duck), -.34, clear), DriveGarden.StartZ, walk);
        }

        private static double Mix(double a, double b, double t) => a + (b - a) * t;
        private static double Ease(double start, double end, double t)
        {
            double u = DriveMath.Clamp((t - start) / (end - start), 0, 1);
            return u * u * (3 - 2 * u);
        }
    }
}
