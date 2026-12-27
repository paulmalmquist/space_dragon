using System;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.Campaign.Tests
{
    /// <summary>SD-162: Maria packs the supplies before every field mission, and packing never stops anyone.</summary>
    [TestFixture]
    public sealed class MissionSuppliesTests
    {
        static readonly Supply[] Items = (Supply[])Enum.GetValues(typeof(Supply));

        [Test]
        public void EveryFieldMissionSetsOffWithAPackedBag()
        {
            var field = MissionRegistry.All.Where(m => m.Party != null).ToList();
            Assert.That(field.Count, Is.GreaterThan(0));
            foreach (var mission in field)
            {
                var bag = MissionSupplies.For(mission.Id);
                Assert.That(bag.Embark(), Is.True, mission.Id);
                Assert.That(bag.Total, Is.EqualTo(MissionSupplies.Capacity), mission.Id);
                Assert.That(bag.PackedByHelp, Is.True, "nothing was packed by hand");
            }
        }

        [Test]
        public void WholeFamilyScenesHaveNoBag()
        {
            Assert.Throws<ArgumentException>(() => MissionSupplies.For("earth.1"));
        }

        [Test]
        public void IdlePlayerGetsMariasBagAfterTenSeconds()
        {
            var bag = MissionSupplies.For("earth.2");
            for (int i = 0; i < 599; i++) bag.Tick(1 / 60.0);
            Assert.That(bag.ReadyToGo, Is.False);
            bag.Tick(1 / 60.0); bag.Tick(1 / 60.0);
            Assert.That(bag.ReadyToGo && bag.PackedByHelp, Is.True);
            Assert.That(bag.Count(Supply.Water) + bag.Count(Supply.OrangeSlice) + bag.Count(Supply.Crackers), Is.EqualTo(3), "three health packs");
        }

        [Test]
        public void PackingByHandIsTheBagThePlayerChose()
        {
            var bag = MissionSupplies.For("market.2");
            Assert.That(bag.Add(Supply.JuiceBox) && bag.Add(Supply.JuiceBox) && bag.Add(Supply.Hug), Is.True);
            for (int i = 0; i < 1200; i++) bag.Tick(1 / 60.0);
            bag.Embark();
            Assert.That(bag.PackedByHelp, Is.False);
            Assert.That(bag.Total, Is.EqualTo(3));
            Assert.That(bag.Count(Supply.JuiceBox), Is.EqualTo(2));
        }

        [Test]
        public void TheBagHasRoomForSixAndOneHug()
        {
            var bag = MissionSupplies.For("earth.3");
            Assert.That(bag.Add(Supply.Hug), Is.True);
            Assert.That(bag.Add(Supply.Hug), Is.False);
            for (int i = 0; i < 3; i++) Assert.That(bag.Add(Supply.Water), Is.True);
            Assert.That(bag.Add(Supply.Water), Is.False, "three of one at most");
            Assert.That(bag.Add(Supply.Crackers) && bag.Add(Supply.HighFive), Is.True);
            Assert.That(bag.IsFull, Is.True);
            Assert.That(bag.Add(Supply.BraveSticker), Is.False);
            Assert.That(bag.Remove(Supply.Water) && bag.Add(Supply.BraveSticker), Is.True);
        }

        [Test]
        public void EmbarkingTwiceNeverDoublesTheBag()
        {
            var bag = MissionSupplies.For("earth.4");
            bag.Embark(); int first = bag.Total;
            Assert.That(bag.Embark(), Is.True);
            Assert.That(bag.Total, Is.EqualTo(first));
            Assert.That(bag.Add(Supply.Water), Is.False, "the bag is closed once they set off");
        }

        [Test]
        public void ABonkPutsTheBagBackAsItWasAtThePhaseStart()
        {
            var bag = MissionSupplies.For("earth.5");
            bag.Embark();
            Assert.That(bag.Use(Supply.Water) && bag.Use(Supply.Hug), Is.True);
            bag.MarkPhaseStart(); int atStart = bag.Total;
            bag.Use(Supply.OrangeSlice);
            bag.RestartPhase();
            Assert.That(bag.Total, Is.EqualTo(atStart));
            Assert.That(bag.Use(Supply.Hug), Is.False, "used before the phase began");
        }

        [Test]
        public void UsingWhatIsntThereIsJustNo()
        {
            var bag = MissionSupplies.For("earth.6");
            Assert.That(bag.Use(Supply.Water), Is.False, "not set off yet");
            bag.Embark();
            Assert.That(bag.Use(Supply.HighFive), Is.False);
        }

        [Test]
        public void SaveLineSurvivesAReload()
        {
            var bag = MissionSupplies.For("market.3");
            bag.Add(Supply.JuiceBox); bag.Add(Supply.Water); bag.Embark(); bag.Use(Supply.Water);
            var line = bag.Encode();
            var back = MissionSupplies.Decode(line, MissionRegistry.Get("market.3").Party);
            Assert.That(back.Encode(), Is.EqualTo(line));
            Assert.That(back.Embarked && !back.PackedByHelp, Is.True);
            Assert.That(Items.Select(back.Count), Is.EqualTo(Items.Select(bag.Count)));
            back.RestartPhase();
            Assert.That(back.Count(Supply.Water), Is.EqualTo(1), "phase start came back too");
        }

        [TestCase("v2|earth.2|0|0|0,0,0,0,0,0,0|0,0,0,0,0,0,0")]
        [TestCase("v1|earth.2|0|0|4,0,0,0,0,0,0|0,0,0,0,0,0,0")]
        [TestCase("v1|earth.2|0|0|0,0,0,0,0,0,2|0,0,0,0,0,0,0")]
        [TestCase("v1|earth.2|0|0|3,3,1,0,0,0,0|0,0,0,0,0,0,0")]
        [TestCase("v1|earth.2|x|0|0,0,0,0,0,0,0|0,0,0,0,0,0,0")]
        [TestCase("v1|earth.2|0|0|0,0,0|0,0,0,0,0,0,0")]
        [TestCase("v1|earth.2|0|0|-1,0,0,0,0,0,0|0,0,0,0,0,0,0")]
        public void BrokenSaveLinesAreRefused(string line)
        {
            Assert.Throws<FormatException>(() => MissionSupplies.Decode(line, MissionRegistry.Get("earth.2").Party));
        }

        [Test]
        public void MariaHandsOutWhenSheGoesAndThePartyCarriesHerBagWhenSheStays()
        {
            Assert.That(MissionSupplies.For("earth.2").MariaGoes, Is.True);
            var stays = MissionSupplies.For("earth.5");
            Assert.That(stays.MariaGoes, Is.False);
            Assert.That(stays.Embark() && stays.Total > 0, Is.True, "Mama packed you snacks");
        }
    }
}
