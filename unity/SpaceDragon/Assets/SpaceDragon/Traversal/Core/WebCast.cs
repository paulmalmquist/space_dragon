using System;

namespace SpaceDragon.Traversal
{
    // Presentation clock. The simulation still owns the impulse, rope length and release.
    public sealed class WebCast
    {
        public double Reach { get; private set; }
        public double Slack { get; private set; }
        public bool Holding { get; private set; }
        public bool Visible => Reach > 0 || Holding;
        double travel, age, releaseLength, looseness;

        public void Reset()
        {
            Holding = false;
            Reach = Slack = travel = age = releaseLength = looseness = 0;
        }

        public void Step(bool held, double seconds, double distance, double spare)
        {
            double dt = Math.Max(0, seconds);
            if (held != Holding)
            {
                age = 0;
                releaseLength = Reach;
                travel = held ? Math.Max(.08, Math.Min(.16, distance / 76)) :
                    Math.Max(.105, Math.Min(.2, distance * Reach / 64));
                if (held) { Reach = 0; looseness = 0; }
                Holding = held;
            }
            if (!held && Reach == 0) return;
            age += dt;
            double t = Math.Min(1, age / travel);
            if (held)
            {
                Reach = t * (1.32 - .32 * t);
                // Sag of a shallow parabola given the extra arc length. A small
                // travelling loop straightens as soon as the hook takes weight.
                double sag = Math.Sqrt(.375 * distance * Math.Max(0, spare));
                looseness += (Math.Min(.68, sag) - looseness) * (1 - Math.Exp(-dt * 19));
                Slack = looseness + .28 * Math.Sin(Math.PI * t) +
                    .09 * Math.Exp(-Math.Max(0, age - travel) * 21);
            }
            else
            {
                Reach = releaseLength * (1 - t * t * (3 - 2 * t));
                Slack = (looseness + .36 * Math.Sin(Math.PI * t)) * (1 - t);
            }
        }
    }
}
