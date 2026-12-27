using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class FirstContactProgressTests
    {
        [Test]
        public void RevealCompletionAndSkipHaveTheSameUnrewardedHandoff()
        {
            var played = new FirstContactProgress();
            var skipped = new FirstContactProgress();
            Assert.That(played.TryOpenPod(true), Is.EqualTo(PodInteractionResult.Unavailable));
            played.AdvanceReveal(FirstContactProgress.RevealDurationSeconds);
            skipped.SkipReveal();
            Assert.That(played.Phase, Is.EqualTo(ContactPhase.Play));
            Assert.That(skipped.Phase, Is.EqualTo(played.Phase));
            Assert.That(played.PodRewardCount, Is.Zero);
            Assert.That(skipped.PodRewardCount, Is.Zero);
        }

        [Test]
        public void ProximityRewardSurvivesRepeatedInputReplayAndReloadOnce()
        {
            var progress = new FirstContactProgress();
            progress.SkipReveal();
            Assert.That(progress.TryOpenPod(false), Is.EqualTo(PodInteractionResult.OutOfReach));
            Assert.That(progress.TryOpenPod(true), Is.EqualTo(PodInteractionResult.Opened));
            Assert.That(progress.TryOpenPod(true), Is.EqualTo(PodInteractionResult.AlreadyOpened));
            progress.ReplayReveal();
            Assert.That(progress.PodRewardCount, Is.EqualTo(1));
            progress.SkipReveal();
            var reloaded = FirstContactProgress.Restore(progress.CreateCheckpoint());
            reloaded.SkipReveal();
            Assert.That(reloaded.TryOpenPod(true), Is.EqualTo(PodInteractionResult.AlreadyOpened));
            Assert.That(reloaded.PodRewardCount, Is.EqualTo(1));
        }

        [Test]
        public void PauseFreezesRevealAndDisallowsInteractionAndSkip()
        {
            var progress = new FirstContactProgress();
            progress.AdvanceReveal(1);
            progress.SetPaused(true);
            progress.AdvanceReveal(20);
            progress.SkipReveal();
            Assert.That(progress.RevealSeconds, Is.EqualTo(1));
            Assert.That(progress.Phase, Is.EqualTo(ContactPhase.Reveal));
            Assert.That(progress.TryOpenPod(true), Is.EqualTo(PodInteractionResult.Unavailable));
            progress.SetPaused(false);
            progress.AdvanceReveal(2);
            Assert.That(progress.Phase, Is.EqualTo(ContactPhase.Play));
            Assert.That(progress.TryOpenPod(true), Is.EqualTo(PodInteractionResult.Opened));
        }

        [Test]
        public void InvalidAndFutureCheckpointsCannotInventOrDuplicateRewards()
        {
            foreach (var checkpoint in new[] {
                new FirstContactCheckpoint { schemaVersion = 2 },
                new FirstContactCheckpoint { podOpened = true, podRewardCount = 0 },
                new FirstContactCheckpoint { podOpened = true, podRewardCount = 2 },
                new FirstContactCheckpoint { hasPosition = true, playerX = float.NaN },
                new FirstContactCheckpoint { hasPosition = true, playerY = -100 },
            })
            {
                Assert.That(FirstContactProgress.IsValidCheckpoint(checkpoint), Is.False);
                Assert.Throws<ArgumentException>(() => FirstContactProgress.Restore(checkpoint));
            }
        }

        internal sealed class MemoryStore : IContactPreferenceStore
        {
            public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
            public int Writes;
            public int Flushes;
            public bool FailWrites, DropWrites, FailFlush, FailReads;
            public bool HasKey(string key) => FailReads ? throw new InvalidOperationException("Synthetic read failure") : Values.ContainsKey(key);
            public string Read(string key) => Values[key];
            public void Write(string key, string value)
            {
                if (FailWrites) throw new InvalidOperationException("Synthetic storage failure");
                if (!DropWrites) Values[key] = value;
                Writes++;
            }
            public void Flush()
            {
                Flushes++;
                if (FailFlush) throw new InvalidOperationException("Synthetic flush failure");
            }
        }

        [Test]
        public void StorageUsesOnlyTheCandidateKeyAndPreservesUnknownData()
        {
            var store = new MemoryStore();
            store.Values["space-dragon.save.v2"] = "unchanged Babylon fixture";
            var storage = new FirstContactStorage(store);
            var progress = FirstContactProgress.Restore(storage.Load());
            progress.SkipReveal(); progress.TryOpenPod(true);
            Assert.That(storage.Save(progress.CreateCheckpoint()), Is.True);
            Assert.That(store.Values["space-dragon.save.v2"], Is.EqualTo("unchanged Babylon fixture"));
            Assert.That(store.Values.Count, Is.EqualTo(2));
            Assert.That(store.Flushes, Is.EqualTo(1));
            var restored = new FirstContactStorage(store).Load();
            Assert.That(restored.podRewardCount, Is.EqualTo(1));
            Assert.That(restored.podOpened, Is.True);
        }

        [Test]
        public void FutureSaveAndMalformedSaveStayUntouched()
        {
            foreach (string original in new[] { "{\"schemaVersion\":99}", "not json", "{}", "{\"humBeat\":6}" })
            {
                var store = new MemoryStore();
                store.Values[FirstContactStorage.SaveKey] = original;
                var storage = new FirstContactStorage(store);
                var checkpoint = storage.Load();
                Assert.That(storage.Blocked, Is.True);
                Assert.That(checkpoint.podRewardCount, Is.Zero);
                Assert.That(storage.Save(checkpoint), Is.False);
                Assert.That(store.Values[FirstContactStorage.SaveKey], Is.EqualTo(original));
                Assert.That(store.Writes, Is.Zero);
            }
        }

        [Test]
        public void AnUnreadableSlotMustBeReopenedBeforeItCanStartTheChapter()
        {
            var store = new MemoryStore { FailReads = true };
            Assert.That(FirstContactStorage.CanResumeStory(store, false), Is.False);
            var old = new FirstContactStorage(store);
            var initial = old.Load();
            Assert.That(old.Blocked, Is.True);
            store.FailReads = false;
            Assert.That(FirstContactStorage.CanResumeStory(store, false), Is.True);
            Assert.That(old.Save(initial), Is.False);
            Assert.That(store.Writes, Is.Zero);
        }

        [Test]
        public void AnOlderMapSessionCannotUndoAnInstallationOnQuit()
        {
            var slot = new MemoryStore();
            var storage = new FirstContactStorage(slot);
            var journey = FirstContactProgress.Restore(storage.Load());
            journey.SkipReveal();
            journey.TryOpenPod(true);
            journey.TryStoreScan(true, 1);
            journey.TryLinkMap(true);
            Assert.That(storage.Save(journey.CreateCheckpoint()), Is.True);
            var older = new FirstContactStorage(slot);
            var map = older.Load();

            for (var stage = BlocksStage.Map; stage < BlocksStage.Complete; stage++)
            {
                Assert.That(stage == BlocksStage.Sort ? journey.FinishTogether() :
                    journey.TryMissionAction(stage, true), Is.True);
                Assert.That(storage.Save(journey.CreateCheckpoint()), Is.True);
            }

            int writes = slot.Writes, flushes = slot.Flushes;
            string complete = slot.Values[FirstContactStorage.SaveKey];
            Assert.That(older.Save(map), Is.False);
            Assert.That(older.Notice, Does.Contain("session"));
            Assert.That(older.Save(map), Is.False);
            Assert.That(slot.Writes, Is.EqualTo(writes));
            Assert.That(slot.Flushes, Is.EqualTo(flushes));
            Assert.That(slot.Values[FirstContactStorage.SaveKey], Is.EqualTo(complete));
            var resumed = FirstContactProgress.Restore(new FirstContactStorage(slot).Load());
            resumed.SkipReveal();
            Assert.That(resumed.TryMissionAction(BlocksStage.Install, true), Is.False);
            Assert.That(resumed.PodRewardCount, Is.EqualTo(1));
            Assert.That(resumed.InstallCount, Is.EqualTo(1));
            Assert.That(resumed.SosNotesRestored, Is.EqualTo(1));
        }

        [TestCase("{\"schemaVersion\":99}")]
        [TestCase("invalid")]
        public void UnreadOrReplacedSlotIsNeverOverwritten(string other)
        {
            var slot = new MemoryStore();
            var session = new FirstContactStorage(slot);
            var original = session.Load();
            slot.Values[FirstContactStorage.SaveKey] = other;
            Assert.That(session.Save(original), Is.False);
            Assert.That(new FirstContactStorage(slot).Save(original), Is.False);
            Assert.That(slot.Values[FirstContactStorage.SaveKey], Is.EqualTo(other));
            Assert.That(slot.Writes, Is.Zero);
            Assert.That(slot.Flushes, Is.Zero);
        }

        [Test]
        public void RemovedCheckpointIsNotRecreatedByAnOldSession()
        {
            var slot = new MemoryStore();
            var storage = new FirstContactStorage(slot);
            var save = storage.Load();
            Assert.That(storage.Save(save), Is.True);
            slot.Values.Remove(FirstContactStorage.SaveKey);
            Assert.That(storage.Save(save), Is.False);
            Assert.That(slot.HasKey(FirstContactStorage.SaveKey), Is.False);
            Assert.That(slot.Writes, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FailedSaveCanRetryWithoutLosingThePod(bool failFlush)
        {
            var slot = new MemoryStore { DropWrites = !failFlush, FailFlush = failFlush };
            var storage = new FirstContactStorage(slot);
            var journey = FirstContactProgress.Restore(storage.Load());
            journey.SkipReveal();
            journey.TryOpenPod(true);
            var checkpoint = journey.CreateCheckpoint();
            Assert.That(storage.Save(checkpoint), Is.False);
            Assert.That(storage.Notice, Does.Contain("session"));
            slot.DropWrites = slot.FailFlush = false;
            Assert.That(storage.Save(checkpoint), Is.True);
            Assert.That(new FirstContactStorage(slot).Load().podRewardCount, Is.EqualTo(1));
            Assert.That(slot.Flushes, Is.EqualTo(2));
        }

        [TestCase("read")]
        [TestCase("write")]
        [TestCase("drop")]
        [TestCase("flush")]
        public void OnlyAnInterruptedSaveRetriesTheCapturedProgress(string fault)
        {
            var slot = new MemoryStore();
            var storage = new FirstContactStorage(slot);
            var journey = FirstContactProgress.Restore(storage.Load());
            Assert.That(storage.RetryPending(), Is.False);
            Assert.That(slot.Writes, Is.Zero);
            journey.SkipReveal();
            journey.TryOpenPod(true);
            var checkpoint = journey.CreateCheckpoint();
            slot.FailReads = fault == "read";
            slot.FailWrites = fault == "write";
            slot.DropWrites = fault == "drop";
            slot.FailFlush = fault == "flush";
            Assert.That(storage.Save(checkpoint), Is.False);
            checkpoint.podRewardCount = 0;
            slot.FailReads = slot.FailWrites = slot.DropWrites = slot.FailFlush = false;
            Assert.That(storage.RetryPending(), Is.True);
            int writes = slot.Writes, flushes = slot.Flushes;
            Assert.That(storage.RetryPending(), Is.False);
            Assert.That(slot.Writes, Is.EqualTo(writes));
            Assert.That(slot.Flushes, Is.EqualTo(flushes));
            Assert.That(new FirstContactStorage(slot).Load().podRewardCount, Is.EqualTo(1));
        }

        [Test]
        public void AFailedReadDoesNotAllowReplacingChangedProgressOnRetry()
        {
            var slot = new MemoryStore();
            var storage = new FirstContactStorage(slot);
            var checkpoint = storage.Load();
            slot.FailReads = true;
            Assert.That(storage.Save(checkpoint), Is.False);
            slot.FailReads = false;
            slot.Values[FirstContactStorage.SaveKey] = "{\"schemaVersion\":99}";
            Assert.That(storage.RetryPending(), Is.False);
            Assert.That(storage.RetryPending(), Is.False);
            Assert.That(slot.Writes, Is.Zero);
        }

        [Test]
        public void AFailedFlushCannotAuthorizeReplacingSomeoneElsesCheckpoint()
        {
            var slot = new MemoryStore { FailFlush = true };
            var storage = new FirstContactStorage(slot);
            var checkpoint = storage.Load();
            Assert.That(storage.Save(checkpoint), Is.False);
            slot.FailFlush = false;
            const string future = "{\"schemaVersion\":99}";
            slot.Values[FirstContactStorage.SaveKey] = future;
            Assert.That(storage.Save(checkpoint), Is.False);
            Assert.That(slot.Values[FirstContactStorage.SaveKey], Is.EqualTo(future));
            Assert.That(slot.Writes, Is.EqualTo(1));
        }

        [Test]
        public void FailedStorageReportsSessionOnlyWithoutChangingState()
        {
            var store = new MemoryStore { FailWrites = true };
            var storage = new FirstContactStorage(store);
            var progress = FirstContactProgress.Restore(storage.Load());
            progress.SkipReveal(); progress.TryOpenPod(true);
            Assert.That(storage.Save(progress.CreateCheckpoint()), Is.False);
            Assert.That(progress.PodRewardCount, Is.EqualTo(1));
            Assert.That(storage.Notice, Does.Contain("session"));
        }

        [Test]
        public void CheckpointPositionRoundTripsWithTheReward()
        {
            var original = new FirstContactCheckpoint { podOpened = true, podRewardCount = 1, hasPosition = true, playerX = 2.3f, playerY = 0.2f, playerZ = -1.1f };
            var loaded = JsonUtility.FromJson<FirstContactCheckpoint>(JsonUtility.ToJson(original));
            Assert.That(FirstContactProgress.IsValidCheckpoint(loaded), Is.True);
            Assert.That(loaded.playerX, Is.EqualTo(original.playerX));
            Assert.That(loaded.podRewardCount, Is.EqualTo(1));
        }
    }
}
