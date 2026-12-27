using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// The family's first close look at the pod, before Dad lifts the fence: three looks, the lines that set up
    /// the story, and how long it takes. The standards are HUM-13 on the master list (docs/plans/MASTER_LIST.md).
    /// A line with no recording yet counts as 1.4 seconds, the same as the chapter waits for it.
    /// </summary>
    public sealed class UpCloseTests
    {
        private const int WalkOut = 2, Lift = 3;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        /// <summary>What the player learns, in order. Lyla's "Why?" is her line from the living room, again.</summary>
        private static readonly string[] Beat = { "l15", "p14", "y01", "m12", "u11", "m13", "l16", "p15", "p16", "m14", "l17", "p17", "p18", "m15" };

        private sealed class Heard
        {
            public readonly List<(string id, double at)> lines = new List<(string, double)>();
            public readonly List<double> cuts = new List<double>();
            public double liftAt = -1;
        }

        private static Heard Play(bool idle)
        {
            var chapter = new Chapter(WalkOut);
            var stage = chapter.Stage;
            var type = typeof(StoryStage);
            var speaking = (IList)type.GetField("speaking", Hidden).GetValue(stage);
            var shot = type.GetField("shot", Hidden);
            var seen = new HashSet<object>(); var heard = new Heard(); object lastShot = shot.GetValue(stage);
            for (int frame = 0; frame < 30 * 150 && heard.liftAt < 0; frame++)
            {
                // The title takes one press, as it does for anybody. After that an idle player touches nothing.
                if (idle && chapter.Beat == WalkOut) type.GetField("auto", Hidden).SetValue(stage, false);
                chapter.Frame(1 / 30f);
                foreach (var spoken in speaking)
                    if (seen.Add(spoken)) heard.lines.Add(((string)spoken.GetType().GetField("id").GetValue(spoken), chapter.Clock));
                var now = shot.GetValue(stage);
                if (now != lastShot) { heard.cuts.Add(chapter.Clock); lastShot = now; }
                if (chapter.Beat == Lift) heard.liftAt = chapter.Clock;
            }
            TestContext.WriteLine($"played to beat {chapter.Beat} at {chapter.Clock:F1} s, {(idle ? "idle" : "auto")}: {string.Join(' ', heard.lines.Select(l => l.id))}");
            return heard;
        }

        private static Heard auto, idle;
        private static Heard Auto => auto ??= Play(false);
        private static Heard Idle => idle ??= Play(true);

        private static (double from, double to) Span(Heard h)
        {
            double from = h.lines.First(l => l.id == "m04").at, to = h.liftAt;
            TestContext.WriteLine($"up close: {to - from:F1} s, {h.lines.Count(l => l.at >= from && l.at < to)} lines, {h.cuts.Count(c => c >= from && c < to)} views");
            return (from, to);
        }

        [Test]
        public void EveryLineComesInOrderBeforeDadLiftsTheFence()
        {
            var h = Auto; Assert.That(h.liftAt, Is.GreaterThan(0), "never reached the fence");
            var (from, to) = Span(h);
            var said = h.lines.Where(l => l.at > from && l.at < to).Select(l => l.id).Where(id => id[0] != 'h').ToArray();
            Assert.That(said, Is.EqualTo(Beat));
            Assert.That(h.lines.First(l => l.at >= to).id, Is.EqualTo("p03"), "the fence comes next");
        }

        [Test]
        public void ItTakesHalfAMinuteToTwoThirdsOfOne()
        {
            var (from, to) = Span(Auto);
            Assert.That(to - from, Is.InRange(30.0, 50.0));
        }

        [Test]
        public void NobodyIsQuietForLong()
        {
            var h = Auto; var (from, to) = Span(h);
            var times = h.lines.Where(l => l.at >= from && l.at < to).Select(l => l.at).Append(to).ToArray();
            double longest = times.Zip(times.Skip(1), (a, b) => b - a).Max();
            TestContext.WriteLine($"longest gap between lines: {longest:F1} s");
            Assert.That(longest, Is.LessThanOrEqualTo(8.0));
        }

        [Test]
        public void EachLookHasItsOwnView()
        {
            var h = Auto; var (from, to) = Span(h);
            Assert.That(h.cuts.Count(c => c > from && c < to), Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void AChildWhoOnlyWatchesStillGetsThere()
        {
            var h = Idle; Assert.That(h.liftAt, Is.GreaterThan(0), "an idle player never reached the fence");
            var (from, to) = Span(h);
            Assert.That(to - from, Is.LessThan(70.0));
            Assert.That(h.lines.Any(l => l.id == "h07"), "Mom says to take a closer look");
        }
    }
}
