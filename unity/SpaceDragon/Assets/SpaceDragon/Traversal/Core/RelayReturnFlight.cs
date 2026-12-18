using System;

namespace SpaceDragon.Traversal
{
    /// <summary>A forgiving homeward glide. Mirrors fly() in src/game/relay/run.ts at 120 Hz.</summary>
    public sealed class RelayReturnFlight
    {
        public double X { get; private set; } = RelayRunData.LaunchX;
        public double Y { get; private set; } = RelayRunData.LaunchY;
        public double Z { get; private set; } = RelayRunData.LaunchZ;
        public double Vx { get; private set; }
        public double Vy { get; private set; }
        public double Speed { get; private set; } = RelayRunData.LaunchSpeed;
        public int Hits { get; private set; }
        public int Passed { get; private set; }
        public bool Finished => Z <= -7;
        private double accumulator;

        public void Advance(double seconds, double right, double climb, bool boost)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds) || Finished) return;
            accumulator += Math.Min(seconds, TraversalTuning.MaxFrameSeconds);
            const double dt = TraversalTuning.Step;
            while (accumulator >= dt && !Finished)
            {
                Vx += (-TraversalGeometry.Clamp(right, -1, 1) * 8 - Vx) * (1 - Math.Exp(-8 * dt));
                Vy += (TraversalGeometry.Clamp(climb, -1, 1) * 4 - Vy) * (1 - Math.Exp(-8 * dt));
                Speed += ((boost ? 13 : 6) - Speed) * (1 - Math.Exp(-3 * dt));
                X = TraversalGeometry.Clamp(X + Vx * dt, -6, 6);
                Y = TraversalGeometry.Clamp(Y + Vy * dt, 3.5, 7.3);
                Z -= Speed * dt;
                if (Passed < RelayRunData.Gates.Length && Z <= RelayRunData.Gates[Passed].z)
                {
                    var gate = RelayRunData.Gates[Passed++];
                    double dx = gate.x - X, dy = gate.y - Y;
                    if (dx * dx + dy * dy <= 2.8 * 2.8) Hits++;
                }
                accumulator -= dt;
            }
        }

        public static RelayReturnFlight Completed(int hits) => new RelayReturnFlight
        {
            X = 0, Y = 5, Z = -7, Hits = Math.Max(0, Math.Min(RelayRunData.Gates.Length, hits)), Passed = RelayRunData.Gates.Length,
        };
    }
}
