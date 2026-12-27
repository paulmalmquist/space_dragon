using System;
using System.IO;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;
using SpaceDragon.FirstContact;
using SpaceDragon.TownDrive;
using SpaceDragon.TownDrive.Runtime;
using SpaceDragon.TownDrive.UnityRuntime;

namespace SpaceDragon.FrontDoor.Tests
{
    public sealed class StoryBridgeStoreTests
    {
        private string directory;
        private StoryBridgeStore Open(string family = "initial") =>
            new StoryBridgeStore(Path.Combine(directory, family));

        [SetUp] public void Create() =>
            directory = Path.Combine(Path.GetTempPath(), "story-" + Guid.NewGuid().ToString("N"));

        [TearDown] public void Clean()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [TestCase("{}")]
        [TestCase("{\"humBeat\":6}")]
        [TestCase("{\"schemaVersion\":99}")]
        [TestCase("{\"schemaVersion\":1,\"humBeat\":10}")]
        [TestCase("{\"schemaVersion\":1,\"humBeat\":1,\"podOpened\":true,\"podRewardCount\":1}")]
        [TestCase("{\"schemaVersion\":1,")]
        [TestCase("oversized")]
        public void ProtectedSceneCannotStartOrOverwriteAndARepairedSlotCanReopen(string data)
        {
            var scene = Open();
            if (data == "oversized") data = new string(' ', 65537);
            scene.Write(FirstContactStorage.SaveKey, data);
            Assert.That(FirstContactStorage.CanResumeStory(scene, false), Is.False);
            Assert.That(FirstContactStorage.CanResumeStory(scene, true), Is.False);
            var old = new FirstContactStorage(scene);
            var state = old.Load();
            Assert.That(old.Blocked, Is.True);
            Assert.That(old.Save(state) || old.RetryPending(), Is.False);
            Assert.That(File.ReadAllText(Path.Combine(directory, "initial", FirstContactStorage.SaveKey)), Is.EqualTo(data));

            // Simulate an external restore of the original pre-Hum v1 file.
            scene.Write(FirstContactStorage.SaveKey, "{\"schemaVersion\":1,\"podOpened\":true,\"podRewardCount\":1}");
            Assert.That(FirstContactStorage.CanResumeStory(Open(), false), Is.True);
            Assert.That(FirstContactStorage.CanResumeStory(Open(), true), Is.False);
            Assert.That(old.Save(state), Is.False);
            Assert.That(new FirstContactStorage(Open()).Load().podRewardCount, Is.EqualTo(1));
        }

        [Test]
        public void DirectoryAtTheSavePathIsNotAnEmptyChapter()
        {
            string reserved = Path.Combine(directory, "initial", FirstContactStorage.SaveKey);
            Directory.CreateDirectory(reserved);
            Assert.That(FirstContactStorage.CanResumeStory(Open(), false), Is.False);
            Assert.That(Directory.Exists(reserved), Is.True);
        }

        [Test]
        public void InterruptedChapterRestoresTheRealSceneFileBeforeTheTitleHandsOffToBlocks()
        {
            var title = new FrontDoorCampaign(directory);
            StoryBridgeStore Scene() => Open(Path.Combine("scenes", title.SlotId));
            Assert.That(FirstContactStorage.CanResumeStory(Scene(), false), Is.True);
            Assert.That(FirstContactStorage.CanResumeStory(Scene(), true), Is.False);
            title.Begin();
            var storage = new FirstContactStorage(Scene());
            var night = FirstContactProgress.Restore(storage.Load());
            for (int beat = 1; beat <= FirstContactProgress.Goodnight; beat++)
            {
                Assert.That(night.StartHumBeat(beat), Is.True);
                if (beat == FirstContactProgress.Unfold)
                {
                    Assert.That(night.OpenHumPod() && storage.Save(night.CreateCheckpoint()), Is.True);
                    Assert.That(title.Record(FrontDoorRoute.Opening, FrontDoorMilestone.Pod), Is.True);
                    Assert.That(night.StoreHumScan() && night.RevealHumMap(), Is.True);
                }
                Assert.That(storage.Save(night.CreateCheckpoint()), Is.True);
                title = new FrontDoorCampaign(directory);
                Assert.That(title.Title.Day, Is.EqualTo(1));
                Assert.That(FirstContactStorage.CanResumeStory(Scene(), true), Is.False);
                storage = new FirstContactStorage(Scene());
                night = FirstContactProgress.Restore(storage.Load());
                Assert.That(night.ResumeHum(), Is.EqualTo(beat));
                Assert.That(night.OpeningComplete, Is.False);
            }
            Assert.That(night.FinishHum() && storage.Save(night.CreateCheckpoint()), Is.True);

            // The process exits between the verified scene and the campaign transaction.
            title = new FrontDoorCampaign(directory);
            Assert.That(title.Title.Next, Is.EqualTo(FrontDoorRoute.Opening));
            Assert.That(FirstContactStorage.CanResumeStory(Scene(), true), Is.True);
            Assert.That(title.Record(FrontDoorRoute.Opening, FrontDoorMilestone.Map), Is.True);
            Assert.That(title.Record(FrontDoorRoute.Opening, FrontDoorMilestone.Map), Is.False);
            title = new FrontDoorCampaign(directory);
            Assert.That(title.Title.DayCard, Is.True);
            Assert.That(title.Title.Day, Is.EqualTo(2));
            Assert.That(title.Title.Next, Is.EqualTo(FrontDoorRoute.Blocks));
            Assert.That(title.Title.Notes, Is.EqualTo(1));
            title.AcknowledgeDay();
            var blocks = new FirstContactStorage(Scene());
            var tomorrow = FirstContactProgress.Restore(blocks.Load());
            tomorrow.SkipReveal();
            Assert.That(tomorrow.TryMissionAction(BlocksStage.Map, true), Is.True);
            Assert.That(blocks.Save(tomorrow.CreateCheckpoint()), Is.True);
            Assert.That(storage.Save(night.CreateCheckpoint()), Is.False);
            Assert.That(storage.Blocked, Is.True);
            Assert.That(new FirstContactStorage(Scene()).Load().blocksStage, Is.EqualTo((int)BlocksStage.Arrive));
            title.StartOver();
            Assert.That(FirstContactStorage.CanResumeStory(Scene(), false), Is.True);
            Assert.That(FirstContactStorage.CanResumeStory(Scene(), true), Is.False);
        }

        [Test] public void ContinueUsesTheScenesRealMapAndProtectsANewerSchoolSave()
        {
            var opening = new FirstContactStorage(Open());
            var story = FirstContactProgress.Restore(opening.Load());
            Assert.That(story.PodOpened, Is.False);
            story.SkipReveal();
            Assert.That(story.TryOpenPod(true), Is.EqualTo(PodInteractionResult.Opened));
            Assert.That(opening.Save(story.CreateCheckpoint()), Is.True);
            Assert.That(story.TryStoreScan(true, 1), Is.True);
            Assert.That(opening.Save(story.CreateCheckpoint()), Is.True);
            Assert.That(story.TryLinkMap(true), Is.True);
            Assert.That(opening.Save(story.CreateCheckpoint()), Is.True);

            var blocks = new FirstContactStorage(Open());
            var tomorrow = FirstContactProgress.Restore(blocks.Load());
            Assert.That(tomorrow.PodRewardCount, Is.EqualTo(1));
            Assert.That(tomorrow.MapOnline, Is.True);
            tomorrow.SkipReveal();
            Assert.That(tomorrow.TryMissionAction(BlocksStage.Map, true), Is.True);
            Assert.That(blocks.Save(tomorrow.CreateCheckpoint()), Is.True);
            Assert.That(opening.Save(story.CreateCheckpoint()), Is.False);
            Assert.That(FirstContactProgress.Restore(new FirstContactStorage(Open()).Load()).Stage,
                Is.EqualTo(BlocksStage.Arrive));
            Assert.That(new FirstContactStorage(Open("new")).Load().podOpened, Is.False);
        }

        [Test] public void RoadBackupAndPickupSurviveSeparatelyFromTheTripHome()
        {
            string path = Path.Combine(UnityEngine.Application.dataPath, "SpaceDragon", "TownDrive", "Data", "town-drive-v001.json");
            var data = TownDriveJson.Parse(File.ReadAllText(path));
            var simulation = new DriveSimulation(new DriveRoute(data.route));
            var store = Open();
            var drive = new TownDriveSave(store, simulation);
            var state = simulation.CreateState();
            Assert.That(drive.Save(state), Is.True);
            state.checkpointId = data.route.checkpoints[1].id;
            state.visited = new[] { data.route.checkpoints[0].id, state.checkpointId };
            Assert.That(drive.Save(state, true), Is.True);
            Assert.That(Open().HasKey(TownDriveSave.BackupKey), Is.True);
            var resumed = new TownDriveSave(Open(), simulation);
            Assert.That(resumed.Load().checkpointId, Is.EqualTo(state.checkpointId));
            Assert.That(resumed.ResumeGardenRoute, Is.True);

            Assert.Throws<InvalidDataException>(() => store.MarkReturn());
            var find = new DriveGardenSave(store.Read, store.Write, store.Flush);
            Assert.That(find.Record(), Is.True);
            Assert.That(Open().Returned, Is.False);
            Open().MarkReturn();
            Open().MarkReturn();
            Assert.That(Open().Returned, Is.True);
            var other = Open("new");
            Assert.That(new DriveGardenSave(other.Read, other.Write, other.Flush).Saved, Is.False);
            Assert.That(other.Returned, Is.False);
            Assert.That(other.HasKey(TownDriveSave.Key), Is.False);
            Assert.That(Directory.GetFiles(directory, "*.tmp", SearchOption.AllDirectories), Is.Empty);
        }

        [Test] public void AFailedWriteRetriesWithoutReadingStandalonePreferences()
        {
            var store = Open();
            var opening = new FirstContactStorage(store);
            var checkpoint = opening.Load();
            Directory.CreateDirectory(directory);
            var blocked = Path.Combine(directory, "initial");
            File.WriteAllText(blocked, "unrelated");
            Assert.That(opening.Save(checkpoint), Is.False);
            Assert.That(opening.Blocked, Is.False);
            Assert.That(File.ReadAllText(blocked), Is.EqualTo("unrelated"));
            File.Delete(blocked);
            Assert.That(opening.RetryPending(), Is.True);
            Assert.That(Open().HasKey(FirstContactStorage.SaveKey), Is.True);
        }

        [Test] public void UnexpectedOrFutureDataNeverGrantsOrOverwritesProgress()
        {
            var store = Open();
            Assert.Throws<ArgumentException>(() => store.Write("../a.save", "unexpected"));
            const string future = "{\"schemaVersion\":10}";
            store.Write(FirstContactStorage.SaveKey, future);
            var opening = new FirstContactStorage(store);
            Assert.That(opening.Load().podOpened, Is.False);
            Assert.That(opening.Save(new FirstContactCheckpoint()), Is.False);
            Assert.That(store.Read(FirstContactStorage.SaveKey), Is.EqualTo(future));
            var find = new DriveGardenSave(store.Read, store.Write, store.Flush);
            Assert.That(find.Record(), Is.True);
            store.Write("garden-return.v1", "unknown");
            Assert.Throws<InvalidDataException>(() => store.MarkReturn());
            Assert.That(store.Returned, Is.False);
            Assert.That(store.Read("garden-return.v1"), Is.EqualTo("unknown"));
        }
    }
}
