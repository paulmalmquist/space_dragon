using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// Measures how the family walks, turns and moves from one thing to the next, in all of chapter one, for the
    /// standing goal: no feet sliding, no pops between movements, and turns that start and end gently.
    ///
    /// Smooth movement shrinks with the length of a frame: at 240 frames a second a joint's path bends a sixteenth as
    /// much from one frame to the next as at 60. A snap stays the same size. So snaps are looked for at 240, where
    /// nothing else is that big, and sliding at 60, which is what people see.
    ///
    /// The limits sit a little above what was measured on December 27, 2026. Lower them when the walking gets better.
    /// </summary>
    public sealed class WalkTests
    {
        private const int Title = 0, WalkOut = 2, Fly = 8, Goodnight = 10;
        private static readonly Dictionary<string, Walk> played = new Dictionary<string, Walk>();

        /// <summary>Each stretch is played once, however many tests look at it.</summary>
        private static Walk Play(string old, int first, int last, int rate)
        {
            string key = $"{old ?? "new"} {first}-{last} at {(rate == 0 ? "uneven" : rate.ToString())}";
            if (!played.TryGetValue(key, out var walk)) played[key] = walk = new Walk(old, first, last, rate == 0 ? Rates.Uneven : Rates.Even(rate));
            TestContext.WriteLine($"{key}: {walk.Report(0).Last()}");
            return walk;
        }

        // ---- the whole chapter, as people see it ------------------------------------------------

        [Test, Category("whole")]
        public void FeetStayWhereTheyArePut()
        {
            var walk = Play(null, Title, Goodnight, 60);
            Assert.That(walk.Slid, Is.LessThan(1f), "metres that weight-bearing feet slid in the whole chapter, five people together");
            Assert.That(walk.Slide.size, Is.LessThan(2f), $"centimetres one foot slid while it was down: {walk.Slide}");
            Assert.That(walk.Held, Is.GreaterThan(.9f), "part of all planted feet that moved under two centimetres before they were lifted; the goal is all of them");
        }

        [Test, Category("whole")]
        public void SomebodyWhoWalksHasAFootOnTheGround() =>
            Assert.That(Play(null, Title, Goodnight, 60).Adrift, Is.LessThan(.05f), "part of all walking with no foot standing still");

        [Test, Category("whole")]
        public void NobodyStutters()
        {
            var walk = Play(null, Title, Goodnight, 60);
            Assert.That(walk.Steps, Is.GreaterThan(50), "steps somebody took while walking"); Assert.That(walk.Stutters, Is.LessThanOrEqualTo(3), "steps that went forward only a little and back again");
        }

        [Test, Category("whole")]
        public void FeetDontSinkIntoTheFloor()
        {
            var walk = Play(null, Title, Goodnight, 60);
            Assert.That(walk.Under.size, Is.GreaterThan(-3.5f), $"centimetres: {walk.Under}");
        }

        /// <summary>
        /// Hips stay up while somebody walks on level ground. A leg that is left behind comes up on its toes. Before December 28 the whole body
        /// sank to let it reach the floor: Maria by 16 centimetres in the doorway, and somebody by more than 3 for ten seconds of the chapter.
        /// </summary>
        [Test, Category("whole")]
        public void HipsDontSinkToReachAFoot()
        {
            var walk = Play(null, Title, Goodnight, 60);
            Assert.That(walk.Sink.size, Is.LessThan(10f), $"centimetres for a grown-up's size, on level ground: {walk.Sink}");
            Assert.That(walk.Sunk, Is.LessThan(1.5f), "seconds with somebody's hips more than three centimetres down");
        }

        [Test, Category("whole")]
        public void ShouldersStayOnTheBody()
        {
            var walk = Play(null, Title, Goodnight, 60);
            Assert.That(walk.Shoulder.size, Is.LessThan(4f), $"centimetres from where the collarbone belongs: {walk.Shoulder}");
        }

        /// <summary>
        /// A hand that reaches, points, holds or carries goes no faster than a person's: two metres a second for a grown-up, less for a child.
        /// Before December 28 each reach took a fifth of a second however far it went, and hands flew out at up to five metres a second.
        /// </summary>
        [Test, Category("whole")]
        public void HandsDontFlingOut()
        {
            var walk = Play(null, Title, Goodnight, 60);
            Assert.That(walk.Hand.size, Is.LessThan(2.4f), $"metres a second for a grown-up's size, seen from the chest: {walk.Hand}");
        }

        // ---- nothing snaps -----------------------------------------------------------------------

        /// <summary>In four parts, only so that they can run side by side.</summary>
        [TestCase(0, 3, Category = "snaps1"), TestCase(4, 7, Category = "snaps2"), TestCase(Fly, Fly, Category = "snaps3"), TestCase(9, 10, Category = "snaps1")]
        public void NothingSnaps(int first, int last)
        {
            var walk = Play(null, first, last, 240);
            Assert.That(walk.Pop.size, Is.LessThan(2f), $"centimetres a joint jumped in one frame: {walk.Pop}");
            Assert.That(walk.Turn.size, Is.LessThan(60f), $"degrees a second a turn started or stopped by in one frame: {walk.Turn}");
            Assert.That(walk.Slide.size, Is.LessThan(2f), $"centimetres one foot slid while it was down: {walk.Slide}");
        }

        // ---- the same on every computer ------------------------------------------------------------

        /// <summary>The goal is no slide of two centimetres. At 144, and at other rates in between, one to four steps in the chapter still go a little over.</summary>
        [TestCase(30, 2.1f, Category = "rates1"), TestCase(0, 2.1f, Category = "rates2"), TestCase(144, 2.5f, Category = "rates3")]
        public void OtherFrameRatesLookTheSame(int rate, float slide)
        {
            var walk = Play(null, Title, Goodnight, rate); var even = Play(null, Title, Goodnight, 60);
            Assert.That(walk.Slid, Is.LessThan(1.2f), "metres that weight-bearing feet slid in the whole chapter");
            Assert.That(walk.Slide.size, Is.LessThan(slide), $"centimetres one foot slid while it was down: {walk.Slide}"); Assert.That(walk.Held, Is.GreaterThan(.98f), "part of all planted feet that moved under two centimetres");
            Assert.That(walk.Under.size, Is.GreaterThan(-6f), $"centimetres under the floor: {walk.Under}");
            Assert.That(walk.Sink.size, Is.LessThan(13f), $"centimetres the hips sank for a foot: {walk.Sink}"); Assert.That(walk.Sunk, Is.LessThan(2f), "seconds with somebody's hips more than three centimetres down");
            Assert.That(walk.Stutters, Is.LessThanOrEqualTo(4), "steps that briefly reverse");
            Assert.That(walk.parts.Select(p => p.name), Is.EqualTo(even.parts.Select(p => p.name)), "the scenes");
            foreach (var (a, b) in walk.parts.Zip(even.parts, (a, b) => (a, b)))
            {
                Assert.That(a.to - a.from, Is.EqualTo(b.to - b.from).Within(.5), $"seconds {a.name} takes");
                for (int i = 0; i < 5; i++)
                {
                    Assert.That((a.place[i] - b.place[i]).magnitude * 100, Is.LessThan(3f), $"centimetres from where {a.who[i].Name} ends {a.name} at 60 frames a second");
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(a.facing[i], b.facing[i])), Is.LessThan(3f), $"degrees from the way {a.who[i].Name} faces at the end of {a.name} at 60 frames a second");
                }
            }
        }

        /// <summary>The recorded film presses its own buttons at set moments, so a change in timing could break it.</summary>
        [TestCase(null), TestCase("all")]
        public void TheRecordedFilmStillReachesTheEnd(string old)
        {
            StoryMoves.Old(old);
            try
            {
                var film = new Chapter(0, true);
                int frames = 0;
                while (!OfflineFilm.Done && OfflineFilm.Trouble == null && frames < 60 * 240) { film.Frame(1 / 60f); frames++; }
                TestContext.WriteLine($"{old ?? "new"} motion: {frames / 60f:F1} seconds, {OfflineFilm.Marks} marks");
                Assert.That(OfflineFilm.Trouble, Is.Null, $"stopped at {frames / 60f:F1} seconds");
                Assert.That(OfflineFilm.Done, Is.True, "it has to end within four minutes");
            }
            finally { OfflineFilm.Taking = false; StoryMoves.Old(null); }
        }

        // ---- the meter sees what it is for -----------------------------------------------------------

        [Test, Category("whole")]
        public void SettlingBeforeContactReducesSlideWithoutLosingSupport()
        {
            var previous = Play("landings", Title, Goodnight, 60);
            var current = Play(null, Title, Goodnight, 60);
            Assert.That(current.Slid, Is.LessThan(previous.Slid * .75f));
            Assert.That(current.Slide.size, Is.LessThan(previous.Slide.size * .70f));
            Assert.That(current.Under.size, Is.GreaterThan(previous.Under.size + .8f));
            Assert.That(current.Adrift, Is.LessThanOrEqualTo(previous.Adrift));
            Assert.That(current.Stutters, Is.LessThanOrEqualTo(previous.Stutters));
        }

        [Test, Category("old")]
        public void TheOldFeetSlid()
        {
            var walk = Play("feet", WalkOut, WalkOut, 240);
            Assert.That(walk.Slid, Is.GreaterThan(5 * Play(null, WalkOut, WalkOut, 240).Slid), "the meter must catch the old sliding, or it proves nothing");
            Assert.That(walk.Slide.size, Is.GreaterThan(30f)); Assert.That(walk.Under.size, Is.LessThan(-8f));
            Assert.That(walk.Held, Is.LessThan(.5f), "part of all planted feet that moved under two centimetres");
        }

        /// <summary>The same steps, with hips that go down for every foot that is left behind.</summary>
        [Test, Category("whole")]
        public void TheOldHipsSank()
        {
            var old = Play("heels", Title, Goodnight, 60); var now = Play(null, Title, Goodnight, 60);
            Assert.That(old.Sink.size, Is.GreaterThan(14f), "the meter must catch the old hips, or it proves nothing"); Assert.That(old.Sunk, Is.GreaterThan(5 * now.Sunk));
            Assert.That(now.Slid, Is.LessThan(.85f * old.Slid), "feet that can lift their heels also slide less");
        }

        [Test, Category("old")]
        public void TheOldTurnsStartedAndStoppedDead() =>
            Assert.That(Play("turns", WalkOut, WalkOut, 240).Turn.size, Is.GreaterThan(200f), "the meter must catch the old turns, or it proves nothing");

        /// <summary>With feet held in place, steps that fit the speed help a little.</summary>
        [Test, Category("whole")]
        public void TheOldWalksDidntRunIntoEachOther()
        {
            var old = Play("steps", Title, Goodnight, 60); var now = Play(null, Title, Goodnight, 60);
            Assert.That(old.Adrift, Is.GreaterThan(1.15f * now.Adrift), "part of all walking with no foot standing still");
            // Both cadences now land above the old low point. Replay both with
            // the original landings to keep checking that exact regression.
            var before = Play("steps,landings", Title, Goodnight, 60);
            var after = Play("landings", Title, Goodnight, 60);
            Assert.That(before.Adrift, Is.GreaterThan(1.15f * after.Adrift), "part of all walking with no foot standing still");
            Assert.That(before.Under.size, Is.LessThan(after.Under.size - .8f), "centimetres under the floor");
            Assert.That(old.Under.size, Is.GreaterThan(before.Under.size + .8f), "landings also help the old cadence");
        }

        [Test, Category("old")]
        public void TheOldHandsJumped() =>
            Assert.That(Play("changes", Fly, Fly, 60).Pop.size, Is.GreaterThan(40f), "the meter must catch the old hands, or it proves nothing");

        [Test, Category("old")]
        public void TheOldHandsFlewOut() =>
            Assert.That(Play("hands", 1, 1, 60).Hand.size, Is.GreaterThan(3f), "the meter must catch the old reaches, or it proves nothing");

        [Test, Category("old")]
        public void TheOldShouldersWandered() =>
            Assert.That(Play("shoulders", WalkOut, WalkOut, 240).Shoulder.size, Is.GreaterThan(10f), "the meter must catch the old shoulders, or it proves nothing");

        // ---- the switches ------------------------------------------------------------------------------

        [Test]
        public void EverythingIsOnUnlessAskedOtherwise()
        {
            StoryMoves.Old(null);
            Assert.That(StoryMoves.HeldFeet && StoryMoves.EasyTurns && StoryMoves.EvenSteps && StoryMoves.SoftChanges && StoryMoves.SteadyShoulders && StoryMoves.SoftLandings && StoryMoves.CalmHands && StoryMoves.HeldThings && StoryMoves.RollingHeels);
        }

        [Test]
        public void EachPartGoesBackOnItsOwn()
        {
            string Now() => string.Concat(new[] { StoryMoves.HeldFeet, StoryMoves.EasyTurns, StoryMoves.EvenSteps, StoryMoves.SoftChanges, StoryMoves.SteadyShoulders, StoryMoves.SoftLandings, StoryMoves.CalmHands, StoryMoves.HeldThings, StoryMoves.RollingHeels }.Select(on => on ? "1" : "0"));
            try
            {
                foreach (var (parts, left) in new[] { ("all", "000000000"), ("feet", "011111111"), ("turns", "101111111"), ("steps", "110111111"), ("changes", "111011111"), ("shoulders", "111101111"), ("landings", "111110111"), ("hands", "111111011"), ("touch", "111111101"), ("heels", "111111110"), ("feet,turns", "001111111") })
                {
                    StoryMoves.Old(parts); Assert.That(Now(), Is.EqualTo(left), "-storyOldMotion " + parts);
                }
            }
            finally { StoryMoves.Old(null); }
        }
    }
}
