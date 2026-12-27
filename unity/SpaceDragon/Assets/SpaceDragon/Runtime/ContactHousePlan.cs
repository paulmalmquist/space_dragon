using System;

namespace SpaceDragon.FirstContact
{
    // First Contact's generated room has its own .08 m finished floor. Horizontal
    // extents match the new browser rooms. The driveway and garage step down
    // together and the native walk ends at the hedge rather than the wider town.
    internal static class ContactHousePlan
    {
        internal const float Floor = .08f, Paving = -.035f, Lintel = 2.35f, Top = 2.59f;

        internal enum Kind { Wall, Floor, Drive, Prop, Hedge, Ceiling }

        internal readonly struct Prism
        {
            public readonly string Name;
            public readonly Kind Surface;
            public readonly float X0, X1, Z0, Z1, Y0, Y1;

            public Prism(string name, Kind kind, float x0, float x1, float z0, float z1, float y0 = -.16f, float y1 = Top)
            {
                Name = name; Surface = kind;
                X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; Y0 = y0; Y1 = y1;
            }
        }

        // Each wall and its lintel drives both the mesh and the camera/body collider.
        // Props are collision envelopes for the separately batched furniture.
        internal static readonly Prism[] Parts =
        {
            new Prism("Indoor slab", Kind.Floor, -17.5f, -7.5f, -3.1f, 3.1f, -.2f, Floor),
            new Prism("Garage slab", Kind.Drive, -17.5f, -10.3f, 3.1f, 9.1f, -.2f, Paving),
            new Prism("Front walk", Kind.Drive, -22.1f, -17.5f, -3.1f, 9.1f, -.2f, Paving),
            new Prism("South wall", Kind.Wall, -17.5f, -7.5f, -3.1f, -2.9f),
            new Prism("TV partition", Kind.Wall, -7.6f, -7.4f, -2.9f, .84f),
            new Prism("Pantry return", Kind.Wall, -7.6f, -7.4f, 2.62f, 2.9f),
            new Prism("TV lintel", Kind.Wall, -7.6f, -7.4f, .84f, 2.62f, Lintel),
            new Prism("Console", Kind.Prop, -7.4f, -7.08f, -1.15f, .47f, Floor, .8f),
            new Prism("Dining group", Kind.Prop, -11.8f, -9.08f, -2.61f, -.27f, Floor, 1.04f),
            new Prism("Cabinets", Kind.Prop, -12.15f, -7.6f, 2.07f, 2.9f, Floor, 2.26f),
            new Prism("Kitchen return", Kind.Prop, -8.9f, -8.02f, 1.84f, 2.07f, Floor, .991f),
            new Prism("Fridge", Kind.Prop, -13.36f, -12.15f, 1.89f, 2.9f, Floor, 2.20f),
            new Prism("Hall partition", Kind.Wall, -13.5f, -13.3f, -2.9f, .1f),
            new Prism("Hall nib", Kind.Wall, -13.5f, -13.3f, 1.8f, 2.9f),
            new Prism("Hall lintel", Kind.Wall, -13.5f, -13.3f, .1f, 1.8f, Lintel),
            new Prism("Bench", Kind.Prop, -16.8f, -14, -2.9f, -2.45f, Floor, .58f),
            new Prism("Open front door", Kind.Prop, -17.36f, -15.98f, -.16f, -.07f, Floor, 2.31f),
            new Prism("Porch wall", Kind.Wall, -17.5f, -17.3f, -2.9f, -.1f),
            new Prism("Porch return", Kind.Wall, -17.5f, -17.3f, 1.5f, 3.75f),
            new Prism("Front lintel", Kind.Wall, -17.5f, -17.3f, -.1f, 1.5f, Lintel),
            new Prism("Kitchen wall", Kind.Wall, -14.5f, -7.5f, 2.9f, 3.1f),
            new Prism("Mudroom return", Kind.Wall, -17.3f, -16.2f, 2.9f, 3.1f),
            new Prism("Garage side lintel", Kind.Wall, -16.2f, -14.5f, 2.9f, 3.1f, Lintel),
            new Prism("Garage north", Kind.Wall, -17.5f, -10.3f, 8.9f, 9.1f),
            new Prism("Garage front pier", Kind.Wall, -17.5f, -17.3f, 7.9f, 8.9f),
            new Prism("Sectional lintel", Kind.Wall, -17.5f, -17.3f, 3.75f, 7.9f, Lintel),
            new Prism("Garage east", Kind.Wall, -10.5f, -10.3f, 3.1f, 8.9f),
            new Prism("Shelving", Kind.Prop, -11.25f, -10.5f, 3.1f, 8.9f, Paving, 2.28f),
            new Prism("Bikes", Kind.Prop, -14.8f, -11.35f, 8, 8.9f, Paving, 1.27f),
            new Prism("Road border", Kind.Hedge, -22.31f, -22, -3.38f, 9.38f, -.14f, .59f),
            new Prism("South border", Kind.Hedge, -22, -17.4f, -3.38f, -3, -.14f, .91f),
            new Prism("North border", Kind.Hedge, -22, -17.4f, 9, 9.38f, -.14f, .91f),
            new Prism("Room ceiling", Kind.Ceiling, -17.5f, -7.5f, -3.1f, 3.1f, Top, Top + .1f),
            new Prism("Garage ceiling", Kind.Ceiling, -17.5f, -10.3f, 3.1f, 9.1f, Top, Top + .1f),
            new Prism("Raised sectional", Kind.Prop, -17.28f, -14.87f, 3.75f, 7.9f, 2.36f, 2.44f),
            new Prism("Hoop pole", Kind.Prop, 7.54f, 8.1f, 4.36f, 5, -.1f, 2.49f),
            new Prism("Patio furniture", Kind.Prop, -.18f, 1.86f, 2.37f, 2.99f, -.10f, .91f),
            new Prism("Lanai post north", Kind.Prop, 1.84f, 1.96f, 3.59f, 3.72f, -.1f, 2.63f),
            new Prism("Lanai post south", Kind.Prop, 1.84f, 1.96f, -2.57f, -2.44f, -.1f, 2.63f)
        };

        internal static bool Indoors(float x, float z) =>
            x > -17.4f && x < -.5f && (Math.Abs(z) < 3 || x < -10.4f && z >= 3 && z < 9);

        internal static bool Paved(float x, float z) => Indoors(x,z) ||
            x > -22.1f && x <= -17.4f && z > -3.1f && z < 9.1f ||
            x >= -.5f && x < 2.7f && (Math.Abs(z) < 1.5f || x < 2.35f && z >= 1.5f && z < 3.8f ||
                x < 1.385f && z > -2.6f && z <= -1.5f);

        // A location hint has no effect on story flags. It only points back
        // to the authored route when a player wanders off to explore.
        internal static string ReturnHint(float x, float z)
        {
            if (x <= -17.4f) return "Driveway   /   Return by the front door";
            if (x < -10.4f && z >= 3) return "Garage   /   Side door to the hall";
            if (x <= -13.4f) return "Entry hall   /   Past the fridge";
            if (x <= -7.5f) return z > .1f ? "Kitchen   /   Past the cabinets" : "Dining room   /   Past the cabinets";
            return "";
        }
    }
}
