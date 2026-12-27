using System;
using NUnit.Framework;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class InterruptedJourneyTests
    {
        private sealed class Slot : IContactPreferenceStore
        {
            public string Value;
            public bool HasKey(string key) => key == FirstContactStorage.SaveKey && Value != null;
            public string Read(string key) => HasKey(key) ? Value : throw new InvalidOperationException();
            public void Write(string key, string value)
            {
                if (key != FirstContactStorage.SaveKey) throw new InvalidOperationException();
                Value = value;
            }
            public void Flush() { }
        }

        // Interrupt between each pair of actions. On return, attempt every action again.
        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, false)]
        [TestCase(true, true, true)]
        public void ContinueCompletesOnlyTheRemainingSteps(bool opened, bool scanned, bool linked)
        {
            var first = new FirstContactProgress();
            first.SkipReveal();
            if (opened) Assert.That(first.TryOpenPod(true), Is.EqualTo(PodInteractionResult.Opened));
            if (scanned) Assert.That(first.TryStoreScan(true, 1), Is.True);
            if (linked) Assert.That(first.TryLinkMap(true), Is.True);
            first.SetPaused(true);
            var slot = new Slot();
            Assert.That(new FirstContactStorage(slot).Save(first.CreateCheckpoint()), Is.True);

            var resumed = FirstContactProgress.Restore(new FirstContactStorage(slot).Load());
            Assert.That(resumed.PodRewardCount, Is.EqualTo(opened ? 1 : 0));
            Assert.That(resumed.ScanStored, Is.EqualTo(scanned));
            Assert.That(resumed.MapOnline, Is.EqualTo(linked));
            Assert.That(resumed.TryStoreScan(true, 1), Is.False, "During reveal");
            Assert.That(resumed.TryLinkMap(true), Is.False, "During reveal");
            resumed.AdvanceReveal(FirstContactProgress.RevealDurationSeconds);
            Assert.That(resumed.TryOpenPod(true), Is.EqualTo(opened ? PodInteractionResult.AlreadyOpened : PodInteractionResult.Opened));
            Assert.That(resumed.TryStoreScan(true, 1), Is.EqualTo(!scanned));
            Assert.That(resumed.TryLinkMap(true), Is.EqualTo(!linked));
            resumed.ReplayReveal();
            resumed.SkipReveal();
            Assert.That(resumed.TryStoreScan(true, 1), Is.False);
            Assert.That(resumed.TryLinkMap(true), Is.False);
            Assert.That(resumed.PodRewardCount, Is.EqualTo(1));
            Assert.That(resumed.MapOnline, Is.True);
        }

        [Test]
        public void WrongPanelDistanceAndPauseDoNotConsumeTheNextAction()
        {
            var session = new FirstContactProgress();
            session.SkipReveal();
            Assert.That(session.TryStoreScan(true, 1), Is.False);
            session.TryOpenPod(true);
            foreach (int panel in new[] { -1, 0, 2, 3 })
                Assert.That(session.TryStoreScan(true, panel), Is.False);
            Assert.That(session.TryStoreScan(false, 1), Is.False);
            Assert.That(session.TryLinkMap(true), Is.False);
            session.SetPaused(true);
            Assert.That(session.TryStoreScan(true, 1), Is.False);
            session.SetPaused(false);
            Assert.That(session.TryStoreScan(true, 1), Is.True);
            Assert.That(session.TryLinkMap(false), Is.False);
            session.SetPaused(true);
            Assert.That(session.TryLinkMap(true), Is.False);
            session.SetPaused(false);
            Assert.That(session.TryLinkMap(true), Is.True);
        }

        [Test]
        public void LegacyOpenedPodCanStillBeScannedAndLinked()
        {
            var slot = new Slot { Value = "{\"schemaVersion\":1,\"podOpened\":true,\"podRewardCount\":1}" };
            var session = FirstContactProgress.Restore(new FirstContactStorage(slot).Load());
            session.SkipReveal();
            Assert.That(session.TryOpenPod(true), Is.EqualTo(PodInteractionResult.AlreadyOpened));
            Assert.That(session.TryStoreScan(true, 1), Is.True);
            Assert.That(session.TryLinkMap(true), Is.True);
            Assert.That(session.PodRewardCount, Is.EqualTo(1));
        }

        [TestCase(false, true, false)]
        [TestCase(false, true, true)]
        [TestCase(false, false, true)]
        [TestCase(true, false, true)]
        public void ImpossibleOrderIsRejectedAndTheOriginalIsPreserved(bool opened, bool scanned, bool linked)
        {
            var checkpoint = new FirstContactCheckpoint
            {
                podOpened = opened, podRewardCount = opened ? 1 : 0, scanStored = scanned, mapOnline = linked
            };
            Assert.Throws<ArgumentException>(() => FirstContactProgress.Restore(checkpoint));
            string original = UnityEngine.JsonUtility.ToJson(checkpoint);
            var slot = new Slot { Value = original };
            var storage = new FirstContactStorage(slot);
            var temporary = storage.Load();
            Assert.That(temporary.podRewardCount, Is.Zero);
            Assert.That(storage.Save(temporary), Is.False);
            Assert.That(slot.Value, Is.EqualTo(original));
        }
    }
}
