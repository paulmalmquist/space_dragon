using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;
using static SpaceDragon.Campaign.Core.FrontDoorMilestone;
using static SpaceDragon.Campaign.Core.FrontDoorRoute;

namespace SpaceDragon.Campaign.Tests
{
    public sealed class FrontDoorCampaignTests
    {
        private string sandbox;
        private string Root => Path.Combine(sandbox, "story");
        private DateTimeOffset now;
        private FrontDoorCampaign Open() => new FrontDoorCampaign(Root, () => now);

        [SetUp]
        public void Setup()
        {
            sandbox = Directory.CreateTempSubdirectory("dragon-door-").FullName;
            now = new DateTimeOffset(2026, 12, 24, 16, 0, 0, TimeSpan.Zero);
        }

        [TearDown]
        public void Cleanup() => Directory.Delete(sandbox, true);

        [Test]
        public void AColdTitleAndPracticeDoNotCreateASave()
        {
            var door = Open();
            Assert.That(door.Title.Started || door.Title.DayCard || door.NeedsRecovery, Is.False);
            Assert.That(door.Title.Day, Is.EqualTo(1));
            Assert.That(door.Title.Next, Is.EqualTo(Opening));
            Assert.That(door.State, Is.Null);
            Assert.That(door.Record(Opening, Map), Is.False);
            Assert.That(door.Record(Relay, Returned), Is.False);
            door.AcknowledgeDay();
            Assert.That(Directory.Exists(Root), Is.False);
            door.Begin();
            var created = door.State;
            door.Begin();
            Assert.That(door.State, Is.SameAs(created));
            Assert.That(Open().Title.Started);
            Assert.That(Open().State.Checkpoint, Is.EqualTo("arrival"));
        }

        [Test]
        public void RetryingTheFirstStartCanUseAnInterruptedFirstWrite()
        {
            var door = Open();
            var saved = new CampaignStore(Root, () => now).Create();
            File.Delete(Directory.GetFiles(Root, "*.save").First());
            now = now.AddDays(1);
            door.Begin();
            Assert.That(door.State.Recovered);
            Assert.That(door.State.StartedUtc, Is.EqualTo(saved.StartedUtc));
            Assert.That(door.State.Generation, Is.EqualTo(saved.Generation));
            Assert.That(door.Title.Next, Is.EqualTo(Opening));
        }

        // Each bit omits an earlier callback. Terminal scene proof must still restore
        // everything on the next launch, even if the process died at the handoff.
        [Test]
        public void EveryPickupAndHandoffResumesExactlyOnce([Range(0, 7)] int omitted)
        {
            var routes = new[] { Opening, Blocks, Drive, Home };
            var pickup = new[] { Pod, Assembly, Pickup };
            var handoff = new[] { Map, Installed, Returned };
            var ids = new[] { "door.core", "door.assembly", "door.garden" };
            Open().Begin();

            for (int i = 0; i < 3; i++)
            {
                var door = Open();
                Assert.That(door.Title.Day, Is.EqualTo(i + 1));
                Assert.That(door.Title.Next, Is.EqualTo(routes[i]));
                Assert.That(door.Title.DayCard, Is.False);
                Assert.That(door.Title.Pieces, Is.EqualTo(i));
                Assert.That(door.Title.Notes, Is.EqualTo(i));
                Assert.That(door.Record(routes[i], handoff[(i + 1) % 3]), Is.False);
                Assert.That(door.Record(routes[i + 1], handoff[(i + 1) % 3]), Is.False);
                if ((omitted & (1 << i)) == 0)
                {
                    Assert.That(door.Record(routes[i], pickup[i]));
                    door = Open();
                    long saved = door.State.Generation;
                    Assert.That(door.Title.Next, Is.EqualTo(routes[i]));
                    Assert.That(door.State.Checkpoint, Is.EqualTo(ids[i] + ".carrying"));
                    Assert.That(door.Title.Recovered, Is.EqualTo(i + 1));
                    Assert.That(door.Title.Pieces, Is.EqualTo(i));
                    Assert.That(door.Title.Notes, Is.EqualTo(i));
                    Assert.That(door.Record(routes[i], pickup[i]), Is.False);
                    Assert.That(Open().State.Generation, Is.EqualTo(saved));
                }

                Assert.That(door.Record(routes[i], handoff[i]));
                now = now.AddDays(1);
                door = Open();
                Assert.That(door.Title.Day, Is.EqualTo(i + 2));
                Assert.That(door.Title.DayCard);
                Assert.That(door.Title.Next, Is.EqualTo(routes[i + 1]));
                Assert.That(door.State.Checkpoint, Is.EqualTo(ids[i] + ".home"));
                Assert.That(door.Title.Recovered, Is.EqualTo(i + 1));
                Assert.That(door.Title.Pieces, Is.EqualTo(i + 1));
                Assert.That(door.Title.Notes, Is.EqualTo(i + 1));
                Assert.That(door.State.Inventory.Installed(ids[i]));
                Assert.That(door.State.Cards.InOrder, Is.EqualTo(ids.Take(i + 1)));
                Assert.That(door.Record(routes[i], handoff[i]), Is.False);
                Assert.That(door.Record(routes[i], pickup[i]), Is.False);
                long before = door.State.Generation;
                door.AcknowledgeDay();
                Open().AcknowledgeDay();
                Assert.That(Open().State.Generation, Is.EqualTo(before + 1));
            }

            var home = Open();
            Assert.That(home.Title.Next, Is.EqualTo(Home));
            Assert.That(home.Title.DayCard, Is.False);
            Assert.That(home.State.Completed("earth.2"), Is.False);
            for (int i = 0; i < 3; i++)
                Assert.That(home.Record(routes[i], handoff[i]), Is.False);
            Assert.That(Open().State.Generation, Is.EqualTo(home.State.Generation));
        }

        [TestCase(Arena)]
        [TestCase(Playground)]
        [TestCase(Relay)]
        [TestCase(Dogfight)]
        [TestCase(Launch)]
        [TestCase(Home)]
        public void PracticeAndNavigationCanNeverAwardAStoryPiece(FrontDoorRoute route)
        {
            var door = Open();
            door.Begin();
            foreach (var step in new[] { (Opening, Map), (Blocks, Installed), (Drive, Returned) })
            {
                long before = door.State.Generation;
                foreach (var milestone in Enum.GetValues<FrontDoorMilestone>())
                    Assert.That(door.Record(route, milestone), Is.False);
                Assert.That(Open().State.Generation, Is.EqualTo(before));
                Assert.That(door.Record(step.Item1, step.Item2));
                door.AcknowledgeDay();
            }
        }

        [Test]
        public void ClockAndRepeatedOpensNeverMoveTheStoryOrDismissSunrise()
        {
            Open().Begin();
            now = now.AddYears(1);
            var door = Open();
            Assert.That(door.Title.Day, Is.EqualTo(1));
            Assert.That(door.Record(Opening, Map));
            DateTime? date = door.State.Cards.EarnedUtc("door.core");
            now = now.AddYears(-2);
            Assert.That(Open().State.ClockReversed);
            Assert.That(Open().Title.DayCard);
            Open().AcknowledgeDay();
            Assert.That(Open().State.Cards.EarnedUtc("door.core"), Is.EqualTo(date));
            Assert.That(Open().Title.Day, Is.EqualTo(2));
        }

        [Test]
        public void DelayedPickupCannotRewindAHandoffOrChangeAReplacementSlot()
        {
            var delayed = Open();
            delayed.Begin();
            Assert.That(Open().Record(Opening, Map));
            Assert.That(delayed.Record(Opening, Pod), Is.False);
            Assert.That(Open().State.Checkpoint, Is.EqualTo("door.core.home"));
            Open().StartOver();
            Assert.Throws<IOException>(() => delayed.Record(Blocks, Assembly));
            Assert.Throws<IOException>(() => delayed.StartOver());
            Assert.That(Open().Title.Recovered, Is.Zero);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ATornHandoffUsesTheMirrorOrReplaysTheSceneProof(int damaged)
        {
            var door = Open();
            door.Begin();
            door.Record(Opening, Pod);
            door.Record(Opening, Map);
            var newest = Directory.GetFiles(Root, "*.save")
                .Where(path => File.ReadAllText(path).Contains("piece/door.core=installed")).ToArray();
            Assert.That(newest, Has.Length.EqualTo(2));
            foreach (string file in newest.Take(damaged)) File.WriteAllText(file, "SDC/2/");
            door = Open();
            Assert.That(door.NeedsRecovery, Is.False);
            Assert.That(door.State.Recovered);
            Assert.That(door.Record(Opening, Map), Is.EqualTo(damaged == 2));
            Assert.That(Open().Title.Next, Is.EqualTo(Blocks));
            Assert.That(Open().Title.Notes, Is.EqualTo(1));
            Assert.That(Open().State.Cards.InOrder, Is.EqualTo(new[] { "door.core" }));
        }

        [Test]
        public void UnreadableSavesArePreservedEvenOnExplicitRestart()
        {
            Open().Begin();
            var copies = Directory.GetFiles(Root, "*.save");
            foreach (string file in copies) File.WriteAllText(file, "broken");
            var door = Open();
            Assert.That(door.NeedsRecovery);
            Assert.That(door.State, Is.Null);
            Assert.Throws<InvalidOperationException>(() => door.Begin());
            Assert.That(door.Record(Opening, Map), Is.False);
            string fresh = door.StartOver();
            Assert.That(Open().SlotId, Is.EqualTo(fresh));
            Assert.That(Open().NeedsRecovery, Is.False);
            Assert.That(Open().Title.Next, Is.EqualTo(Opening));
            foreach (string file in copies) Assert.That(File.ReadAllText(file), Is.EqualTo("broken"));
        }

        [Test]
        public void ConfirmedRestartsIsolateSceneKeysAndIgnoreIncompleteCreations()
        {
            var first = Open();
            first.Begin();
            first.Record(Opening, Map);
            string initial = first.SlotId;
            new CampaignStore(Path.Combine(Root, "pending-" + Guid.NewGuid().ToString("N"))).Create();
            Assert.That(Open().Title.Next, Is.EqualTo(Blocks));
            string next = first.StartOver();
            Assert.That(next, Is.Not.EqualTo(initial));
            Assert.That(Open().SlotId, Is.EqualTo(next));
            Assert.That(Open().Title.Next, Is.EqualTo(Opening));
            Assert.That(Open().Title.Pieces, Is.Zero);
            Assert.That(new CampaignStore(Root).Load().Inventory.Installed("door.core"));
            now = now.AddYears(-1);
            string latest = Open().StartOver();
            Assert.That(latest, Is.Not.EqualTo(next));
            Assert.That(Open().SlotId, Is.EqualTo(latest));
        }

        [Test]
        public void StorageErrorNeverPresentsAnUnsavedSuccess()
        {
            var door = Open();
            door.Begin();
            using (File.Open(Path.Combine(Root, "campaign.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.Throws<IOException>(() => door.Record(Opening, Map));
                Assert.That(door.Title.Next, Is.EqualTo(Opening));
                Assert.That(door.Title.Notes, Is.Zero);
            }
            Assert.That(door.Record(Opening, Map));
            Assert.That(Open().Title.Notes, Is.EqualTo(1));
        }
    }
}
