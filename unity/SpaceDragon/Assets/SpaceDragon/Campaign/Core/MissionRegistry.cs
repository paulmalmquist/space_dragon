using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpaceDragon.Campaign.Core
{
    /// <summary>Active roles only. Off-duty family and learner settings are independent.</summary>
    public sealed class Party
    {
        public string Leader { get; }
        public string Sidekick { get; }
        public string Support { get; }

        public Party(string leader, string sidekick, string support = null)
        {
            int adults = AdultCount(leader) + AdultCount(sidekick);
            if (support != null) adults += AdultCount(support);
            if (leader == sidekick || leader == support || sidekick == support)
                throw new ArgumentException("A party member can fill only one role.");
            if (adults != 1)
                throw new ArgumentException("One grown-up goes and one stays.");
            Leader = leader;
            Sidekick = sidekick;
            Support = support;
        }

        private static int AdultCount(string id)
        {
            switch (id)
            {
                case "paul":
                case "maria": return 1;
                case "luke":
                case "luna":
                case "lyla": return 0;
                default: throw new ArgumentException("Unknown family member.", nameof(id));
            }
        }
    }

    public sealed class Mission
    {
        public string Id { get; }
        public string World { get; }
        public int Number { get; }
        public int? Chapter { get; }
        public string PlanningId { get; }
        public Party Party { get; }

        // Whole-family scenes have no active mission roster. A later slot with
        // no party is still unassigned, not permission to field all five suits.
        public bool IsWholeFamily => Chapter.HasValue && Party == null;

        internal Mission(string world, int number, int? chapter, string planPrefix, Party party = null)
        {
            string suffix = number.ToString(CultureInfo.InvariantCulture);
            Id = world + "." + suffix;
            World = world;
            Number = number;
            Chapter = chapter;
            PlanningId = planPrefix == null ? null : planPrefix + "-M" + suffix;
            Party = party;
        }
    }

    public static class MissionRegistry
    {
        public static IReadOnlyList<Mission> All { get; } = Build();

        public static Mission Get(string id)
        {
            foreach (var mission in All)
                if (mission.Id == id) return mission;
            throw new ArgumentException("Unknown campaign mission.", nameof(id));
        }

        private static IReadOnlyList<Mission> Build()
        {
            // Storybook chapters 1–10. The Passenger is the first field mission.
            var slots = new List<Mission>
            {
                new Mission("earth", 1, 1, null),
                new Mission("earth", 2, 2, null, new Party("maria", "luke", "luna")),
                new Mission("earth", 3, 3, null, new Party("luna", "lyla", "maria")),
                new Mission("earth", 4, 4, null, new Party("luke", "maria", "lyla")),
                new Mission("earth", 5, 5, null, new Party("paul", "luna", "luke")),
                new Mission("earth", 6, 6, null, new Party("lyla", "paul")),
                new Mission("earth", 7, 7, null, new Party("luke", "paul")),
                new Mission("earth", 8, 8, null, new Party("luna", "maria", "lyla")),
                new Mission("earth", 9, 9, null),
                new Mission("crossing", 1, 10, null),

                // Draft parties from docs/story/worlds/P1_MARKET_MOON.md.
                new Mission("market", 1, 11, "P1", new Party("paul", "lyla", "luna")),
                new Mission("market", 2, 12, "P1", new Party("maria", "luke")),
                new Mission("market", 3, 13, "P1", new Party("lyla", "luna", "maria")),
                new Mission("market", 4, 14, "P1", new Party("luke", "maria", "lyla")),
                new Mission("market", 5, 15, "P1", new Party("luna", "paul", "luke"))
            };

            // CAMPAIGN_STRUCTURE.md reserves 25 off-Earth slots including Market.
            // The five extra E2 slots are provisional. The secret act count is open.
            Reserve("hatchery", "P2");
            Reserve("spires", "P3");
            Reserve("forge", "P4");
            Reserve("viera", "V1");
            Reserve("secret", "E2");
            return slots.AsReadOnly();

            void Reserve(string world, string prefix)
            {
                for (int number = 1; number <= 5; number++)
                    slots.Add(new Mission(world, number, null, prefix));
            }
        }
    }
}
