using System;

namespace SpaceDragon.Traversal
{
    /// <summary>
    /// One climbing limb, sampled by distance travelled along the wall.
    /// The loaded joint stays still in world space. During the return, lift
    /// clear of the face, pass the body and reach for the next hold.
    /// </summary>
    public readonly struct ClimbStroke
    {
        const double Hold = .245;
        public readonly double Offset, Clearance;
        public readonly bool Planted;

        public ClimbStroke(double cycle, double limbShift)
        {
            double phase = cycle + limbShift;
            phase -= Math.Floor(phase);
            Planted = phase <= Hold;
            double t = Math.Max(0, (phase - Hold) / (1 - Hold));
            double arc = Math.Sin(t * Math.PI);
            Clearance = arc * arc;
            // Subtract root travel. Smoothstep has zero slope at the two
            // contacts, so neither grabbing nor releasing snaps the limb.
            Offset = Hold * .5 - phase + t * t * (3 - 2 * t);
        }
    }
}
