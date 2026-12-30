using System;
using System.Collections.Generic;

namespace SpaceDragon.Dogfight
{
    /// <summary>Catalog identity. A known ID alone never grants discovery or permission to fly.</summary>
    public sealed class OscarWorld
    {
        public readonly string Id, Name, Summary;
        public readonly int Index;

        internal OscarWorld(int index, string id, string name, string summary)
        {
            Index = index;
            Id = id;
            Name = name;
            Summary = summary;
        }
    }

    // CAMPAIGN_STRUCTURE.md owns route order. SPACE_DRAGON_FRONT_TO_BACK.md supplies
    // the exterior features. P1-P4 are the story's working names. No future plot
    // information or mission outcomes belong in the navigation descriptions.
    public static class OscarWorlds
    {
        public const string Earth = "earth", Market = "market-moon", Hatchery = "hatchery",
            Spires = "climbing-spires", Forge = "forge-ring", Viera = "viera";

        public static readonly OscarWorld[] All =
        {
            new OscarWorld(0, Earth, "Earth", "Blue water, white clouds. I know the way back."),
            new OscarWorld(1, Market, "Market Moon", "A floating bazaar, laced with canals. You can see the gold from orbit."),
            new OscarWorld(2, Hatchery, "Hatchery", "A world of nests, wrapped in a cloud of light."),
            new OscarWorld(3, Spires, "Climbing Spires", "Stone towers rise above the clouds. The wind plays them like pipes."),
            new OscarWorld(4, Forge, "Forge Ring", "A ring of shipyards around a little sun."),
            new OscarWorld(5, Viera, "Viera", "The lanes meet here. Look for the great mooring ring overhead.")
        };

        // This lookup is for typed actions and persisted IDs. Speech aliases are
        // deliberately confined to the local parser.
        public static OscarWorld Find(string id)
        {
            foreach (var world in All)
                if (string.Equals(world.Id, id, StringComparison.Ordinal)) return world;
            return null;
        }

        // Closed, whole-phrase aliases. No partial matches against a longer sentence
        // and no automatic "closest" destination for an unknown world.
        static readonly Dictionary<string, string> Names = BuildNames();

        static Dictionary<string, string> BuildNames()
        {
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            void Add(string id, params string[] variants)
            {
                foreach (var name in variants) names.Add(name, id);
            }
            Add(Earth, "earth", "planet earth", "terra", "earth orbit");
            Add(Market, "market moon", "market", "marketmoon", "markets moon", "mark it moon",
                "mark et moon", "markett moon", "market moone", "market noon", "marker moon",
                "markit moon", "markitmoon", "market mun", "mkt moon", "m m", "mm");
            Add(Hatchery, "hatchery", "hatch", "hatchery nebula", "hatch ery", "hatch erie", "hatchary");
            Add(Spires, "climbing spires", "spires", "climbing spire", "climbing spies", "climbing inspires",
                "climing spires", "climbing spyres");
            Add(Forge, "forge ring", "forge", "forgering", "fourge ring", "forge rink", "forging ring");
            Add(Viera, "viera", "vie ra", "vee era", "vierra", "vera", "veera", "vieira", "vi era");
            return names;
        }

        internal static string SpokenId(string normalized)
        {
            if (normalized.StartsWith("the ", StringComparison.Ordinal)) normalized = normalized.Substring(4);
            return Names.TryGetValue(normalized, out var id) ? id : null;
        }
    }
}
