namespace SpaceDragon.FirstContact
{
    // Independent of the save and of the player rig. These are world positions
    // and vertical fields of view (radians) from src/game/visual/home-tour.ts.
    internal sealed class ContactHouseTour
    {
        internal readonly struct View
        {
            public readonly string Id, Title;
            public readonly (float x, float y, float z) Eye, Target;
            public readonly float Fov;

            public View(string id, string title, (float, float, float) eye, (float, float, float) target, float fov)
            {
                Id = id; Title = title; Eye = eye; Target = target; Fov = fov;
            }
        }

        private static readonly View[] Views =
        {
            // BEGIN synced house views
            new View("lounge", "Living room", (-1.09f, 1.57f, 0.54f), (-5.32f, 1.29f, -0.99f), 1.01f),
            new View("dining", "Dining room", (-8.42f, 1.57f, 0.93f), (-10.65f, 1.04f, -1.71f), 1.02f),
            new View("kitchen", "Kitchen", (-10.1f, 1.63f, -0.54f), (-10.51f, 1.32f, 2.35f), 1.12f),
            new View("hall", "Entry hall", (-15.3f, 1.67f, 2.46f), (-15.53f, 1.38f, -0.58f), 1.04f),
            new View("garage", "Through the garage", (-15.25f, 1.6f, 1.42f), (-15.27f, 1.28f, 5.87f), 0.98f),
            new View("workshop", "Bikes and workshop", (-16.68f, 1.64f, 4.11f), (-12.06f, 1.07f, 7.33f), 1.01f),
            new View("porch", "Front porch", (-21.45f, 1.43f, 1.17f), (-16.73f, 1.57f, 0.58f), 1.02f),
            new View("front", "Front of the house", (-28.3f, 2.14f, 7.4f), (-17.6f, 2.03f, 2.48f), 0.82f),
            new View("street", "Neighborhood", (-25.45f, 1.79f, -18.9f), (-22.67f, 1.45f, -27.7f), 0.9f),
            new View("workstation", "Computer nook", (-5.54f, 1.53f, -1.07f), (-3.8f, 1.42f, 1.55f), 0.99f),
            new View("threshold", "Sliding doors", (-2.17f, 1.5f, -0.59f), (1.63f, 1.25f, 0.62f), 1.04f),
            new View("lanai", "Covered patio", (-0.07f, 1.51f, -1.92f), (2.33f, 1.14f, 2.63f), 1.03f),
            new View("pool", "Pool deck", (0.55f, 2.05f, -4.28f), (5.25f, 0.32f, -7.4f), 0.88f),
            new View("lakeside", "Across the lake", (16.76f, 2.13f, -1.53f), (32.5f, 1.78f, -11.63f), 0.57f),
            new View("lawn", "Looking home", (5.71f, 1.61f, -1.49f), (-0.07f, 1.32f, 0.63f), 0.87f),
            // END synced house views
        };

        public int Index { get; private set; } = -1;
        public int Count => Views.Length;
        public bool Active => Index >= 0;
        public View Current => Active ? Views[Index] : default;
        public void Open() => Index = 0;
        public void Close() => Index = -1;

        public void Step(int direction)
        {
            if (Active) Index = (Index + System.Math.Sign(direction) + Count) % Count;
        }
    }
}
