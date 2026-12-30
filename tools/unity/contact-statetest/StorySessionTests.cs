using NUnit.Framework;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class StorySessionTests
    {
        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(7, 7)]
        [TestCase(10, 10)]
        [TestCase(100, 10)]
        public void ResumeIncludesGoodnightAndKeepsTitle(int saved, int expected)
        {
            var session = new StorySession(new[] { "SpaceDragon" });
            Assert.That(session.CanSave, Is.True);
            Assert.That(session.Automatic, Is.False);
            Assert.That(session.StartBeat(true, saved, 11, out bool jump), Is.EqualTo(expected));
            Assert.That(jump, Is.False);
            Assert.That(session.StartBeat(false, saved, 11, out _), Is.Zero);
        }

        [TestCase("-storyAuto", "1", true, 0)]
        [TestCase("-storySnap", "2,6", true, 0)]
        [TestCase("-storyFilm", "30", true, 0)]
        [TestCase("-storyPeek", "frames", false, 7)]
        [TestCase("-storyChapter", "1", false, 0)]
        [TestCase("-storyChapter", "invalid", false, 0)]
        [TestCase("-storyBeat", "bad", false, 0)]
        [TestCase("-storyBeat", "-1", false, 0)]
        [TestCase("-storyBeat", "11", false, 0)]
        public void DiagnosticRunsProtectProgress(string flag, string value, bool automatic, int start)
        {
            var session = new StorySession(new[] { "SpaceDragon", flag, value });
            Assert.That(session.CanSave, Is.False);
            Assert.That(session.Automatic, Is.EqualTo(automatic));
            Assert.That(session.StartBeat(true, 7, 11, out bool jump), Is.EqualTo(start));
            Assert.That(jump, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FirstFlightShortcutLeavesTheCampaignAlone(bool automatic)
        {
            var args = new System.Collections.Generic.List<string> {
                "-humPreview", "-storyChapter", "1", "-storyBeat", "8",
                "-storyNewLooks", "moon,puddle,flames"
            };
            if (automatic) args.AddRange(new[] { "-storyAuto", "1" });
            var preview = new StorySession(args.ToArray());
            Assert.That(preview.Automatic, Is.EqualTo(automatic));
            Assert.That(preview.CanSave, Is.False);
            Assert.That(preview.Chapter(2), Is.EqualTo(1));
            Assert.That(preview.StartBeat(true, 3, 11, out bool jump), Is.EqualTo(8));
            Assert.That(jump, Is.True);
        }

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(10)]
        public void PreviewJumpsOnlyInTheRequestedChapter(int beat)
        {
            var session = new StorySession(new[] { "-storyChapter", "1", "-storyBeat", beat.ToString(), "-storySnap", "2" });
            Assert.That(session.CanSave, Is.False);
            Assert.That(session.Automatic, Is.True);
            Assert.That(session.Chapter(2), Is.EqualTo(1));
            Assert.That(session.StartBeat(true, 3, 11, out bool jump), Is.EqualTo(beat));
            Assert.That(jump, Is.True);
            Assert.That(session.StartBeat(false, 3, 11, out jump), Is.Zero);
            Assert.That(jump, Is.False);
        }

        [Test]
        public void ScanWithStickDriftHelpsOneTargetAtATime()
        {
            var assist = new StoryAssist();
            for (int target = 0; target < 3; ++target)
            {
                int frames = (target == 0 ? 14 : 4) * 4;
                for (int i = 1; i < frames; ++i) Assert.That(assist.Step(.25f, true, 10, 4), Is.False);
                Assert.That(assist.Idle, Is.Zero);
                Assert.That(assist.Step(.25f, true, 10, 4), Is.True);
                assist.NextTarget();
            }
        }

        [Test]
        public void IndependentFindRestoresTheFullTimeToAim()
        {
            var assist = new StoryAssist();
            Assert.That(assist.Step(14, true, 10, 4), Is.True);
            assist.NextTarget();
            Assert.That(assist.Step(3, true, 10, 4), Is.False);
            assist.NextTarget();
            Assert.That(assist.Step(12, true, 10, 4), Is.False);
        }

        [Test]
        public void IdleScanDoesNotWaitAnotherTenSecondsBetweenTargets()
        {
            var assist = new StoryAssist();
            Assert.That(assist.Step(6, false, 10, 4), Is.False);
            Assert.That(assist.Idle, Is.EqualTo(6));
            Assert.That(assist.Step(4, false, 10, 4), Is.True);
            assist.NextTarget();
            Assert.That(assist.Step(.01f, false, 10, 4), Is.True);
        }

        [Test]
        public void RepeatedShortTapsCannotStallAHold()
        {
            var assist = new StoryAssist();
            for (int i = 0; i < 47; ++i) Assert.That(assist.Step(.25f, i % 8 == 0, 9, 3), Is.False);
            Assert.That(assist.Step(.25f, false, 9, 3), Is.True);
            Assert.That(assist.Step(.25f, true, 9, 3), Is.True);
        }
    }
}
