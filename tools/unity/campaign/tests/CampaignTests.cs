using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.Campaign.Tests
{
    public sealed class CampaignTests
    {
        private string root;
        private DateTimeOffset now;
        private CampaignStore store;
        private string Slot(string name) => Path.Combine(root, name + ".save");
        private CampaignStore Reopen() => new CampaignStore(root, () => now);
        private string[] Files() => Directory.GetFiles(root, "*.save");

        [SetUp]
        public void Setup()
        {
            root = Directory.CreateTempSubdirectory("campaign-check-").FullName;
            now = DateTimeOffset.Parse("2026-12-24T15:30:00Z");
            store = Reopen();
        }
        [TearDown]
        public void Cleanup() => Directory.Delete(root, true);

        [Test]
        public void NewSaveHasNoEngineAndNoPlayerFields()
        {
            var s = store.Create();
            Assert.That(typeof(CampaignState).Assembly.GetName().Name, Is.EqualTo("SpaceDragon.Campaign.Core"));
            Assert.That(typeof(CampaignState).Assembly.GetReferencedAssemblies()
                .Any(a => a.Name.StartsWith("Unity")), Is.False);
            Assert.That(s.DayCount, Is.EqualTo(1));
            Assert.That(s.Party, Is.Null);
            Assert.That(s.Cards.InOrder, Is.Empty);
            Assert.That(s.Inventory.Count("shell"), Is.Zero);
            Assert.That(s.OfferAt("crate"), Is.Null);
            Assert.That(s.StartedUtc, Is.EqualTo(now.UtcDateTime.Date));
            Assert.Throws<InvalidOperationException>(() => store.Create());
            Assert.That(Files().Length, Is.EqualTo(2));
        }

        [Test]
        public void ResumeBetweenRecoveryAndInstallationThenReplay()
        {
            store.Create();
            Assert.Throws<InvalidOperationException>(() => store.Update(e => e.Install("wing")));
            store.Update(e => {
                e.Sunrise(2);
                e.Begin("earth.2");
                e.Recover("wing");
                e.Reward("earth.2.pickup", "shell", 3);
                e.Checkpoint("home");
            });
            var r = Reopen().Load();
            Assert.That(r.Inventory.Installed("wing"), Is.False);
            Assert.That(r.Inventory.HasComponent("wing"));
            Assert.That(r.Party.Leader, Is.EqualTo("maria"));
            Assert.That(r.Party.Sidekick, Is.EqualTo("luke"));
            Assert.That(r.Party.Support, Is.EqualTo("luna"));
            Assert.That(r.Checkpoint, Is.EqualTo("home"));
            var s = Reopen().Update(e => {
                e.Sunrise(2);
                e.Begin("earth.2");
                Assert.That(e.Recover("wing"), Is.False);
                Assert.That(e.Reward("earth.2.pickup", "shell", 3), Is.False);
                e.Install("wing");
                e.Finish();
            });
            Assert.That(s.Inventory.Installed("wing"));
            Assert.That(s.DayCount, Is.EqualTo(2));
            Assert.That(s.Completed("earth.2"));
            Assert.That(s.Cards.EarnedUtc("earth.2"), Is.EqualTo(now.UtcDateTime.Date));
            now = now.AddYears(3);
            for (int i = 0; i < 12; i++)
                Reopen().Update(e => {
                    e.Begin("earth.2");
                    e.Reward("earth.2.pickup", "shell", 3);
                    e.Install("wing");
                    e.Finish();
                });
            var last = store.Load();
            Assert.That(last.Cards.InOrder, Is.EqualTo(new[] { "earth.2" }));
            Assert.That(last.Inventory.Count("shell"), Is.EqualTo(3));
            Assert.That(last.Cards.EarnedUtc("earth.2"), Is.EqualTo(s.Cards.EarnedUtc("earth.2")));
            Assert.Throws<InvalidOperationException>(() => store.Update(e => e.Reward("earth.2.pickup", "shell", 2)));
            Assert.That(store.Load().Generation, Is.EqualTo(last.Generation));
        }

        [Test]
        public void RepeatedStartWithSameRosterDoesNotMoveTheCheckpoint()
        {
            store.Create();
            var party = new Party("luke", "paul");
            store.Update(e => { e.Begin("hatchery.1", party); e.Checkpoint("egg"); });
            var r = Reopen().Update(e => e.Begin("hatchery.1", party));
            Assert.That(r.Checkpoint, Is.EqualTo("egg"));
            Assert.Throws<InvalidOperationException>(() =>
                store.Update(e => e.Begin("hatchery.1", new Party("luna", "maria"))));
            Assert.That(store.Load().Party.Leader, Is.EqualTo("luke"));
        }

        [Test]
        public void FailureInsideAnEditLeaksNeitherRewardNorCheckpoint()
        {
            var first = store.Create();
            Assert.Throws<IOException>(() => store.Update(e => {
                e.Reward("supply", "shell");
                e.Finish();
                throw new IOException("Simulated quit");
            }));
            var reloaded = Reopen().Load();
            Assert.That(reloaded.Generation, Is.EqualTo(first.Generation));
            Assert.That(reloaded.Checkpoint, Is.EqualTo("arrival"));
            Assert.That(reloaded.Rewarded("supply"), Is.False);
            Assert.That(reloaded.Cards.InOrder, Is.Empty);
        }

        [Test]
        public void ReopenAtEveryCheckpointAndRepeatAReward()
        {
            store.Create();
            foreach (var slot in MissionRegistry.All)
            {
                store.Update(e => e.Begin(slot.Id));
                foreach (string step in new[] { "recover", "return", "install", "flight" })
                {
                    Reopen().Update(e => { e.Checkpoint(step); e.Reward(slot.Id, "part"); });
                    var read = Reopen().Load();
                    Assert.That(read.MissionId, Is.EqualTo(slot.Id));
                    Assert.That(read.Checkpoint, Is.EqualTo(step));
                }
                Reopen().Update(e => e.Finish());
            }
            var last = Reopen().Load();
            Assert.That(last.Inventory.Count("part"), Is.EqualTo(MissionRegistry.All.Count));
            Assert.That(last.Cards.InOrder, Is.EqualTo(MissionRegistry.All.Select(m => m.Id)));
        }

        [Test]
        public void AlternatingWritersReadNewestAndRejectOverlap()
        {
            store.Create();
            var second = Reopen();
            store.Update(e => e.Reward("one", "bell"));
            second.Update(e => e.Reward("two", "bell"));
            Assert.That(store.Load().Inventory.Count("bell"), Is.EqualTo(2));
            using (File.Open(Path.Combine(root, "campaign.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Throws<IOException>(() => store.Update(e => e.Finish()));
            Assert.That(store.Load().Completed("earth.1"), Is.False);
        }

        [Test]
        public void UnavailableStorageAndOversizedWriteNeverClaimSuccess()
        {
            var first = store.Create();
            var blocked = new CampaignStore(Path.Combine(Slot("c"), "directory"));
            Assert.Catch<IOException>(() => blocked.Create());
            Assert.Throws<InvalidDataException>(() => store.Update(e => {
                for (int i = 0; i < 20000; i++) e.SetFlag("test." + i.ToString("D50"));
            }));
            Assert.That(store.Load().Generation, Is.EqualTo(first.Generation));
        }

        [Test]
        public void RollbackOfRealClockCannotUndoYearsOrReorderCards()
        {
            var start = store.Create();
            now = now.AddYears(4);
            store.Update(e => e.KeepCard("late"));
            now = now.AddYears(-9);
            var r = Reopen().Update(e => { e.KeepCard("second"); e.KeepCard("late"); });
            Assert.That(r.ClockReversed);
            Assert.That(r.Cards.EarnedUtc("second"), Is.EqualTo(start.StartedUtc.AddYears(4)));
            Assert.That(r.RealDays(now), Is.EqualTo(1461));
            Assert.That(r.DayCount, Is.EqualTo(1));
            Assert.That(Reopen().Load().ClockReversed);
            now = now.AddYears(10);
            Assert.That(store.Load().RealDays(now), Is.EqualTo(1826));
            Assert.That(store.Load().StartedUtc, Is.EqualTo(start.StartedUtc));
        }

        [Test]
        public void FactsOnlyAndNoOfferForDragonHelp()
        {
            store.Create();
            store.Update(e => {
                e.Begin("market.2");
                e.Show("market", "give");
                e.KeepCard("wave");
                e.Free("otter.1", "market");
                e.Free("otter.1", "market");
                e.Learn("please");
                e.BreakYes("market", 4);
                e.Stamp("market");
                e.SetFlag("clock.taken");
                e.SetFlag("dragon.named");
                e.Unlock("long.way");
                e.Decide(Helper.Gold, "gate", false);
                e.Decide(Helper.Gold, "crate", true);
                e.Decide(Helper.Gold, "lamp", true);
                e.Decide(Helper.Dragon, "assistance", true);
                e.MakePromise("wave");
                e.Finish();
            });
            Assert.That(store.Load().PromiseAt("wave"), Is.EqualTo(Promise.Made));
            var s = Reopen().Update(e => {
                e.KeepPromise("wave"); e.MakePromise("wave");
                e.RedoByHand("lamp"); e.Decide(Helper.Gold, "lamp", true);
            });
            Assert.That(s.Cards.InOrder, Is.EqualTo(new[] { "wave", "market.2" }));
            Assert.That(s.Freed.On("market"), Is.EqualTo(new[] { "otter.1" }));
            Assert.That(s.Freed.WorldOf("otter.1"), Is.EqualTo("market"));
            Assert.That(s.BrokeYes("market", 4) && s.Stamped("market") && s.Knows("please"));
            Assert.That(s.Flag("clock.taken") && s.Flag("dragon.named") && s.Unlocked("long.way"));
            Assert.That(s.Shown("market"), Is.EqualTo("give"));
            Assert.That(s.OfferAt("gate"), Is.EqualTo(Offer.Refused));
            Assert.That(s.OfferAt("crate"), Is.EqualTo(Offer.Taken));
            Assert.That(s.OfferAt("lamp"), Is.EqualTo(Offer.Redone));
            Assert.That(s.OfferAt("assistance"), Is.Null);
            Assert.That(Files().All(f => !File.ReadAllText(f).Contains("assistance")));
            Assert.That(s.PromiseAt("wave"), Is.EqualTo(Promise.Kept));
        }

        [Test]
        public void EggIdentitySurvivesFiveMissionsAndDifferentWaysOfCarrying()
        {
            store.Create();
            for (int n = 1; n <= 5; n++)
                Reopen().Update(e => {
                    e.Begin("hatchery." + n, new Party("luke", "maria"));
                    e.CarryEgg("blue", (Carry)(n % 4));
                    e.Finish();
                });
            var s = store.Load();
            Assert.That(s.Party.Leader, Is.EqualTo("luke"));
            Assert.That(s.Egg, Is.EqualTo("blue"));
            for (int n = 1; n <= 5; n++)
                Assert.That(s.CarriedIn("hatchery." + n), Is.EqualTo((Carry)(n % 4)));
            Assert.Throws<InvalidOperationException>(() => store.Update(e => e.CarryEgg("other", Carry.Sang)));
        }

        [Test]
        public void ForgeKeepsOnlyBoundedAggregates()
        {
            store.Create();
            var s = store.Update(e => {
                for (int i = 0; i < 10000; i++) e.Observe(Habit.Dodge, Direction.Left);
                e.Observe(Habit.Choose, Direction.Center);
                e.Observe(Habit.Move, Direction.Right);
                e.Observe(Habit.Move, Direction.Left);
            });
            Assert.That(s.Predict(Habit.Move), Is.Null);
            Assert.That(s.Predict(Habit.Dodge), Is.EqualTo(Direction.Left));
            Assert.That(s.Predict(Habit.Choose), Is.EqualTo(Direction.Center));
            Assert.That(s.Times(Habit.Dodge, Direction.Left), Is.InRange(1, 255));
            Assert.That(Files().All(f => new FileInfo(f).Length < 512));
            Assert.That(store.Update(e => {
                for (int i = 0; i < 300; i++) e.Observe(Habit.Dodge, Direction.Right);
            }).Predict(Habit.Dodge), Is.EqualTo(Direction.Right));
        }

        [Test]
        public void InvalidTransitionsCannotCommit()
        {
            store.Create();
            Assert.Catch<ArgumentException>(() => store.Update(e => e.Begin("earth.99")));
            Assert.Catch<ArgumentException>(() => store.Update(e => e.Sunrise(3)));
            Assert.Catch<ArgumentException>(() => store.Update(e => e.SetFlag("not an ID")));
            Assert.Catch<ArgumentException>(() => store.Update(e => e.BreakYes("market", 0)));
            Assert.Catch<ArgumentException>(() => store.Update(e => e.Reward("one", "shell", -1)));
            Assert.Catch<InvalidOperationException>(() => store.Update(e => e.RedoByHand("unknown")));
            Assert.Catch<InvalidOperationException>(() => store.Update(e => e.KeepPromise("unknown")));
            Assert.Catch<InvalidOperationException>(() => store.Update(e => e.CarryEgg("blue", Carry.Shared)));
            Assert.That(store.Load().Generation, Is.EqualTo(1));
        }
    }
}
