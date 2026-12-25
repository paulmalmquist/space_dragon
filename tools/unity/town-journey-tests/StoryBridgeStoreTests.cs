using System;
using System.IO;
using NUnit.Framework;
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
