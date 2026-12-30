using System;

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed partial class TownDriveLawn
    {
        // Heights use the measured street datum in metres. The sod at a
        // curved walk must fall before the concrete, including the bevel.
        internal const float WalkTop = .12f;
        internal const float CrossingTop = WalkTop - .007f;
        internal const float RoadEnd = .031f;
        internal const float PadEnd = 1.65f;
        internal const float PathBend = 2.75f;
        internal const float CrossingStart = 3.66f;
        internal const float PadHeight = .192f;
        internal const float BendHeight = .158f;
        internal const float DriveHeight = .191f;

        static float Unit(float x) => Math.Min(1,Math.Max(0,x));

        internal static float VergeHeight(float distanceFromInnerEdge) =>
            .025f + .055f * Unit((2.55f-distanceFromInnerEdge)/.55f);

        internal static float YardHeight(float x, float f, float border)
        {
            float end = Math.Min(3.40f, border-.15f);
            float ramp = Unit((end-f)/1.65f);
            float lip = border < 4.25f ? 1 : (4.25f-f)/.45f;
            float depth = Math.Min(lip,(f+.25f)/.25f);
            float taper = Unit(Math.Min(depth,(10-Math.Abs(x))/.5f));
            return -.075f + (.173f + .082f*ramp)*taper;
        }
    }
}
