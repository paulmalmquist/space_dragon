namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Cosmetic specification for one traffic ID. No effect on the simulation, save or collider.</summary>
    public readonly struct TownDriveFleet
    {
        public enum Fitting { Stock, SedanLip, SuvRails, SuvBoard, SuvBox, VanRails, VanBox, VanLadder }

        // First four finishes also serve as the lighter utility fleet.
        private static readonly string[] Enamels =
        {
            "#e8eae8", "#f5f2e7", "#b5c1c8", "#94a8b1", "#d6c9b6", "#78423d",
            "#72303d", "#394955", "#a06340", "#223443", "#859688", "#657077",
            "#44707c", "#b7b6b0", "#a2947b", "#1e474d", "#d7dce3", "#333639",
            "#314c74", "#527276", "#92887c", "#b74532", "#842f29"
        };
        private static readonly string[] Metals = { "#b2b9bc", "#62696f", "#93999c", "#968773", "#42474e" };

        public readonly string Paint, Alloy;
        public readonly Fitting Equipment;
        private TownDriveFleet(string paint, string alloy, Fitting equipment)
        {
            Paint = paint;
            Alloy = alloy;
            Equipment = equipment;
        }

        // NPC visual anchors in tools/night_shift/briefs.json, in metres along +Z.
        // Never derive a resource name from a player vehicle or an unknown kind.
        internal static (string slot, float forward) ReviewBody(string kind) => kind switch
        {
            "sedan" => ("traffic.sedan", .009f),
            "suv" => ("traffic.suv", 0f),
            "van" => ("traffic.van", .009f),
            _ => (null, 0f)
        };

        public static TownDriveFleet Select(DriveTrafficVehicle car)
        {
            // The source palette repeats every eight cars while direction alternates.
            // Mix the immutable ID so the two sides don't get disjoint colors.
            // Avoid process-dependent string hashes and the global random stream.
            uint key = 17;
            unchecked
            {
                foreach (char letter in car.id ?? "") key = key * 37 + letter;
                key = (key ^ (key >> 16)) * 0x9e3779b9u;
                key ^= key >> 16;
            }

            uint slot = (key >> 16) % 10;
            Fitting fitting = Fitting.Stock;
            switch (car.kind)
            {
                case "van":
                    if (slot < 3) fitting = Fitting.VanLadder;
                    else if (slot == 4) fitting = Fitting.VanBox;
                    else if (slot == 5) fitting = Fitting.VanRails;
                    break;
                case "suv":
                    if (slot == 0) fitting = Fitting.SuvBoard;
                    else if (slot == 3) fitting = Fitting.SuvBox;
                    else if (slot == 4) fitting = Fitting.SuvRails;
                    break;
                case "sedan":
                    if (slot == 2 || slot == 7) fitting = Fitting.SedanLip;
                    break;
            }

            int swatch = fitting == Fitting.VanLadder ? (int)(key >> 24) % 4
                : (int)((key + ((uint)car.colorIndex & 7u)) % Enamels.Length);
            return new TownDriveFleet(Enamels[swatch], Metals[(key >> 8) % Metals.Length], fitting);
        }
    }
}
