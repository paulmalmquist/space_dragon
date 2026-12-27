using System;
using System.IO;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.FirstContact.Tests
{
    public class HumCampaignTests
    {
        sealed class Slot : IContactPreferenceStore
        {
            public string Data;
            public bool Full;
            public bool HasKey(string key) => Data != null;
            public string Read(string key) => Data;
            public void Write(string key, string value)
            {
                if (Full) throw new IOException();
                Data = value;
            }
            public void Flush() { }
        }

        static FirstContactProgress Reload(FirstContactProgress night, Slot slot)
        {
            var storage = new FirstContactStorage(slot);
            storage.Load();
            Assert.That(storage.Save(night.CreateCheckpoint()), Is.True);
            return FirstContactProgress.Restore(new FirstContactStorage(slot).Load());
        }

        [Test]
        public void OnlyGoodnightCanAdvanceTheTitleAndTheFirstSunriseIsDurable()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var slot = new Slot();
            try
            {
                var title = new FrontDoorCampaign(root);
                title.Begin();
                var night = new FirstContactProgress();
                for (int b = 1; b <= FirstContactProgress.Goodnight; b++)
                {
                    Assert.That(night.StartHumBeat(b), Is.True);
                    if (b == FirstContactProgress.Unfold)
                    {
                        Assert.That(night.OpenHumPod(), Is.True);
                        night = Reload(night, slot);
                        Assert.That(night.OpenHumPod(), Is.False);
                        Assert.That(title.Record(FrontDoorRoute.Opening, FrontDoorMilestone.Pod));
                        Assert.That(night.StoreHumScan(), Is.True);
                        night = Reload(night, slot);
                        Assert.That(night.RevealHumMap(), Is.True);
                    }
                    night = Reload(night, slot);
                    Assert.That(night.ResumeHum(), Is.EqualTo(b));
                    Assert.That(night.OpeningComplete, Is.False);
                    Assert.That(new FrontDoorCampaign(root).Title.Next, Is.EqualTo(FrontDoorRoute.Opening));
                }
                Assert.That(night.FinishHum());
                var storage = new FirstContactStorage(slot);
                storage.Load();
                slot.Full = true;
                Assert.That(storage.Save(night.CreateCheckpoint()), Is.False);
                Assert.That(storage.Blocked, Is.False, "A transient fault can retry in this scene.");
                Assert.That(FirstContactProgress.Restore(new FirstContactStorage(slot).Load()).OpeningComplete, Is.False);
                slot.Full = false;
                Assert.That(storage.RetryPending(), Is.True);
                var saved = FirstContactProgress.Restore(new FirstContactStorage(slot).Load());
                Assert.That(saved.OpeningComplete && saved.ScanStored && saved.MapOnline);
                Assert.That(saved.Stage, Is.EqualTo(BlocksStage.Map));
                Assert.That(saved.PodRewardCount, Is.EqualTo(1));
                Assert.That(saved.FinishHum(), Is.False);
                title = new FrontDoorCampaign(root);
                Assert.That(title.Record(FrontDoorRoute.Opening, FrontDoorMilestone.Map));
                Assert.That(title.Record(FrontDoorRoute.Opening, FrontDoorMilestone.Map), Is.False);
                title = new FrontDoorCampaign(root);
                Assert.That(title.Title.Day, Is.EqualTo(2));
                Assert.That(title.Title.DayCard, Is.True);
                Assert.That(title.Title.Notes, Is.EqualTo(1));
                Assert.That(title.Title.Pieces, Is.EqualTo(1));
                Assert.That(title.Title.Next, Is.EqualTo(FrontDoorRoute.Blocks));
                title.AcknowledgeDay();
                Assert.That(new FrontDoorCampaign(root).Title.DayCard, Is.False);
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public void DayTwoInstallRetriesFromLiveStateAndAdvancesExactlyOnce()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            var slot = new Slot();
            try
            {
                var title = new FrontDoorCampaign(root);
                title.Begin();
                title.Record(FrontDoorRoute.Opening, FrontDoorMilestone.Map);
                title.AcknowledgeDay();
                title.Record(FrontDoorRoute.Blocks, FrontDoorMilestone.Assembly);
                var storage = new FirstContactStorage(slot);
                storage.Load();
                var live = FirstContactProgress.Restore(new FirstContactCheckpoint
                {
                    podOpened = true, podRewardCount = 1, scanStored = true, mapOnline = true,
                    humBeat = FirstContactProgress.Finished, blocksStage = (int)BlocksStage.Install,
                    fittedShapes = FirstContactProgress.AllShapes
                });
                Assert.That(storage.Save(live.CreateCheckpoint()), Is.True);
                live.SkipReveal();
                Assert.That(live.TryMissionAction(BlocksStage.Install, true), Is.True);
                slot.Full = true;
                Assert.That(storage.Save(live.CreateCheckpoint()), Is.False);
                Assert.That(storage.Blocked, Is.False);
                Assert.That(new FirstContactStorage(slot).Load().blocksStage, Is.EqualTo((int)BlocksStage.Install));
                Assert.That(new FrontDoorCampaign(root).Title.Day, Is.EqualTo(2));
                slot.Full = false;
                Assert.That(storage.Save(live.CreateCheckpoint()), Is.True);
                var saved = FirstContactProgress.Restore(new FirstContactStorage(slot).Load());
                Assert.That(saved.InstallCount, Is.EqualTo(1));
                Assert.That(title.Record(FrontDoorRoute.Blocks, FrontDoorMilestone.Installed), Is.True);
                title = new FrontDoorCampaign(root);
                Assert.That(title.Record(FrontDoorRoute.Blocks, FrontDoorMilestone.Installed), Is.False);
                Assert.That(title.Title.Next, Is.EqualTo(FrontDoorRoute.Drive));
                Assert.That(title.Title.Day, Is.EqualTo(3));
                Assert.That(title.Title.Notes, Is.EqualTo(2));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public void FailedOrOutOfOrderEventsCannotGiveRewards()
        {
            var night = new FirstContactProgress();
            Assert.That(night.OpenHumPod() || night.StartHumBeat(7) || night.FinishHum(), Is.False);
            for (int b = 1; b <= 7; b++) Assert.That(night.StartHumBeat(b));
            Assert.That(night.StoreHumScan() || night.RevealHumMap() || night.StartHumBeat(8), Is.False);
            night.SetPaused(true);
            Assert.That(night.OpenHumPod(), Is.False);
            night.SetPaused(false);
            Assert.That(night.OpenHumPod() && night.StoreHumScan() && night.RevealHumMap());
            Assert.That(night.FinishHum() || night.OpeningComplete, Is.False);
        }

        [Test]
        public void StandaloneControlsCannotSkipTheHostedPodOrStartSchoolDuringTheFlight()
        {
            var night = new FirstContactProgress();
            night.SkipReveal();
            for (int beat = 1; beat <= FirstContactProgress.Unfold; beat++)
            {
                Assert.That(night.StartHumBeat(beat), Is.True);
                Assert.That(night.TryOpenPod(true), Is.EqualTo(PodInteractionResult.Unavailable));
            }
            Assert.That(night.OpenHumPod(), Is.True);
            Assert.That(night.TryStoreScan(true, 1), Is.False);
            Assert.That(night.StoreHumScan(), Is.True);
            Assert.That(night.TryLinkMap(true), Is.False);
            Assert.That(night.RevealHumMap(), Is.True);
            for (int beat = FirstContactProgress.Unfold; beat <= FirstContactProgress.Goodnight; beat++)
            {
                if (beat > FirstContactProgress.Unfold) Assert.That(night.StartHumBeat(beat), Is.True);
                Assert.That(night.TryMissionAction(BlocksStage.Map, true), Is.False);
                Assert.That(FirstContactProgress.IsValidCheckpoint(night.CreateCheckpoint()), Is.True);
            }
            Assert.That(night.FinishHum(), Is.True);
            Assert.That(night.TryMissionAction(BlocksStage.Map, true), Is.True);
        }

        [Test]
        public void RestoreLegacyOpeningWithoutReplayingACompletedMap()
        {
            var old = new FirstContactProgress();
            old.SkipReveal();
            old.TryOpenPod(true);
            var partial = FirstContactProgress.Restore(old.CreateCheckpoint());
            Assert.That(partial.StartHumBeat(1), Is.False);
            Assert.That(partial.ResumeHum(), Is.EqualTo(FirstContactProgress.Unfold));
            Assert.That(partial.OpenHumPod(), Is.False);
            old.TryStoreScan(true, 1);
            old.TryLinkMap(true);
            Assert.That(FirstContactProgress.Restore(old.CreateCheckpoint()).OpeningComplete);
        }

        [TestCase(-1)]
        [TestCase(8)]
        [TestCase(11)]
        [TestCase(12)]
        public void CorruptBeatCannotSkipTheMap(int beat) =>
            Assert.That(FirstContactProgress.IsValidCheckpoint(new FirstContactCheckpoint { humBeat = beat }), Is.False);
    }
}
