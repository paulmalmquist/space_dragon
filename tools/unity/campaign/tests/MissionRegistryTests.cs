using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.Campaign.Tests
{
    [TestFixture]
    public sealed class MissionRegistryTests
    {
        [Test]
        public void RouteKeepsChapterNumbersSeparateFromWorldSlots()
        {
            var route = MissionRegistry.All;
            Assert.That(route.Count, Is.EqualTo(40));
            Assert.That(route.Select(m => m.Id), Is.Unique);
            Assert.That(route.Take(15).Select(m => m.Chapter), Is.EqualTo(Enumerable.Range(1, 15)));
            Assert.That(route.Take(9).Select(m => m.World), Is.All.EqualTo("earth"));
            Assert.That(route[9].Id, Is.EqualTo("crossing.1"));
            Assert.That(route[10].Id, Is.EqualTo("market.1"));
            Assert.That(route[34].Id, Is.EqualTo("viera.5"));
            Assert.That(route[35].Id, Is.EqualTo("secret.1"));
            foreach (var mission in route)
                Assert.That(MissionRegistry.Get(mission.Id), Is.SameAs(mission));
            Assert.Throws<NotSupportedException>(() => ((IList<Mission>)route).Clear());
        }

        [TestCase("market", "P1")]
        [TestCase("hatchery", "P2")]
        [TestCase("spires", "P3")]
        [TestCase("forge", "P4")]
        [TestCase("viera", "V1")]
        [TestCase("secret", "E2")]
        public void PlanningNumbersMapToDistinctSaveKeys(string world, string prefix)
        {
            for (int n = 1; n <= 5; n++)
            {
                var slot = MissionRegistry.Get(world + "." + n);
                Assert.That(slot.World, Is.EqualTo(world));
                Assert.That(slot.Number, Is.EqualTo(n));
                Assert.That(slot.PlanningId, Is.EqualTo(prefix + "-M" + n));
            }
        }

        [TestCase("earth.2", "maria", "luke", "luna")]
        [TestCase("earth.3", "luna", "lyla", "maria")]
        [TestCase("earth.4", "luke", "maria", "lyla")]
        [TestCase("earth.5", "paul", "luna", "luke")]
        [TestCase("earth.6", "lyla", "paul", null)]
        [TestCase("earth.7", "luke", "paul", null)]
        [TestCase("earth.8", "luna", "maria", "lyla")]
        [TestCase("market.1", "paul", "lyla", "luna")]
        [TestCase("market.2", "maria", "luke", null)]
        [TestCase("market.3", "lyla", "luna", "maria")]
        [TestCase("market.4", "luke", "maria", "lyla")]
        [TestCase("market.5", "luna", "paul", "luke")]
        public void DraftPartyMatchesStorybook(string id, string leader, string sidekick, string support)
        {
            var mission = MissionRegistry.Get(id);
            Assert.That(mission.IsWholeFamily, Is.False);
            Assert.That(mission.Party.Leader, Is.EqualTo(leader));
            Assert.That(mission.Party.Sidekick, Is.EqualTo(sidekick));
            Assert.That(mission.Party.Support, Is.EqualTo(support));
        }

        [Test]
        public void UnassignedSlotsStayDistinctFromFamilyScenes()
        {
            var family = MissionRegistry.All.Where(m => m.IsWholeFamily);
            Assert.That(family.Select(m => m.Id), Is.EqualTo(new[] { "earth.1", "earth.9", "crossing.1" }));
            foreach (var mission in MissionRegistry.All.Skip(15))
            {
                Assert.That(mission.Chapter, Is.Null);
                Assert.That(mission.Party, Is.Null);
                Assert.That(mission.IsWholeFamily, Is.False);
            }
        }

        [TestCase(null, "paul", null)]
        [TestCase("paul", null, null)]
        [TestCase("luke", "Paul", null)]
        [TestCase("luke", "maria", "")]
        [TestCase("luke", "maria", " luna")]
        [TestCase("paul", "maria", "lyla")]
        [TestCase("luke", "lyla", "luna")]
        [TestCase("luke", "luke", "maria")]
        [TestCase("luke", "paul", "luke")]
        [TestCase("paul", "luke", "luke")]
        public void InvalidRoleAssignmentsAreRejected(string leader, string sidekick, string support)
        {
            Assert.Throws<ArgumentException>(() => new Party(leader, sidekick, support));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Earth.2")]
        [TestCase("earth.02")]
        [TestCase("crossing.2")]
        [TestCase("market.6")]
        [TestCase("P1-M1")]
        [TestCase("secret.0")]
        public void UnknownOrNoncanonicalKeysAreRejected(string id)
        {
            Assert.Throws<ArgumentException>(() => MissionRegistry.Get(id));
        }
    }
}
