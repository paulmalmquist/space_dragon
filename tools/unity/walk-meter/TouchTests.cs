using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// What somebody holds is in their hand, and two hands that hold each other touch without going through each other. It's
    /// measured on the family's own skin. Skin gives way in life and not here, so a few millimetres inside is a firm hold.
    ///
    /// The Windows film of December 28, 2026 showed both faults: blocks flew up to 33 centimetres ahead of Lyla's hand, and
    /// her fingertips came out through the back of her father's. Every limit comes with a proof that the old way breaks it.
    /// </summary>
    public sealed class TouchTests
    {
        private const int Countdown = 1, WalkOut = 2, Fly = 8;

        [TearDown] public void AsShipped() { StoryMoves.Old(null); OfflineFilm.Taking = false; }

        private static float Mm(float metres) => metres * 1000;

        // ---- Lyla's blocks -------------------------------------------------------------------------------

        /// <summary>One block on its way to the tower: how far it ever was from her hand, how deep her hand was in it, and the fewest parts of her hand that were on it.</summary>
        private sealed class Ride { public int block, parts = 6; public float gap, deep; }

        private sealed class Stacking
        {
            public readonly List<Ride> rides = new List<Ride>(); public float through; public string where = "nowhere"; public readonly int built; public readonly float seconds;

            /// <summary>Plays the countdown. With `drop`, her hand never gets anywhere.</summary>
            public Stacking(string old, int rate, bool take, bool drop = false)
            {
                StoryMoves.Old(old); var chapter = new Chapter(take ? 0 : Countdown, take); var lyla = chapter.family[4];
                var blocks = Inside.Of<List<Transform>>(chapter.Stage, "cubes"); float size = (float)Inside.Find(chapter.Stage.GetType(), "Cube").GetRawConstantValue();
                Skin hand = Skin.Hand(lyla, false), body = Skin.Body(lyla);
                while (chapter.Beat < Countdown) chapter.Frame(1f / rate);
                var last = blocks.Select(b => b.position).ToArray(); int frame = 0; Ride ride = null;
                while (chapter.Beat == Countdown && built < 10 && frame++ < rate * 60)
                {
                    if (drop) Errand(chapter, lyla);
                    chapter.Frame(1f / rate); built = Inside.Of<int>(chapter.Stage, "built"); int moving = -1;
                    for (int i = 0; i < last.Length; i++) { if ((blocks[i].position - last[i]).sqrMagnitude > 1e-12f) moving = i; last[i] = blocks[i].position; }
                    if (moving >= 0)
                    {
                        if (ride?.block != moving) rides.Add(ride = new Ride { block = moving });
                        var far = hand.Read().ToBlock(blocks[moving], size); float near = far.Values.Min();
                        ride.gap = Mathf.Max(ride.gap, near); ride.deep = Mathf.Max(ride.deep, -near); ride.parts = Mathf.Min(ride.parts, far.Values.Count(f => f < .01f));
                    }
                    if (frame % (rate / 20) != 0) continue;
                    body.Read();
                    foreach (var block in blocks) foreach (var part in body.ToBlock(block, size, size)) if (-part.Value > through) { through = -part.Value; where = $"{lyla.Bones[part.Key].name} in block {blocks.IndexOf(block)} at {chapter.Clock:F2} s"; }
                }
                seconds = (float)frame / rate;
                TestContext.WriteLine($"{old ?? "new"} blocks, {(take ? "recorded take" : "played by itself")} at {rate}: gap {Mm(rides.Max(r => r.gap)):F1} mm, hand {Mm(rides.Max(r => r.deep)):F1} mm in, {rides.Min(r => r.parts)} parts of it on the block, the rest of her {Mm(through):F1} mm in ({where}), {seconds:F1} s");
            }

            private static void Errand(Chapter chapter, StoryRig who)
            {
                var errands = Inside.Of<System.Collections.IDictionary>(chapter.Stage, "errand"); if (!errands.Contains(who)) return;
                var one = errands[who]; one.GetType().GetMethod("Stop").Invoke(one, null);
            }
        }

        [TestCase(60, true, Category = "touch1"), TestCase(30, false, Category = "touch1"), TestCase(240, false, Category = "touch2")]
        public void ABlockIsInHerHandTheWholeWay(int rate, bool take)
        {
            var now = new Stacking(null, rate, take);
            Assert.That(now.rides.Select(r => r.block), Is.EqualTo(new[] { 3, 4, 5, 6, 7, 8, 9 }), "one block for each number, each moved once");
            foreach (var ride in now.rides)
            {
                Assert.That(Mm(ride.gap), Is.LessThan(2f), $"millimetres from block {ride.block} to the nearest skin of her hand");
                Assert.That(Mm(ride.deep), Is.LessThan(5f), $"millimetres her hand goes into block {ride.block}");
                Assert.That(ride.parts, Is.GreaterThanOrEqualTo(4), $"of the palm, the thumb and four fingers, how many stay on block {ride.block}");
            }
            Assert.That(Mm(now.through), Is.LessThan(12f), $"millimetres any of her goes into any block: {now.where}");
        }

        [Test, Category("touch1")]
        public void TheOldBlocksWentWithoutHer()
        {
            var old = new Stacking("touch", 60, true);
            Assert.That(old.rides.Count(r => r.gap > .10f), Is.GreaterThanOrEqualTo(6), "the check must catch blocks that fly ahead of her hand, or it proves nothing");
            Assert.That(old.rides.Min(r => r.parts), Is.Zero); Assert.That(Mm(old.through), Is.GreaterThan(25f), "and an arm that goes through the tower");
        }

        /// <summary>The countdown waits for her hand. If something ever stops it, the story still goes on.</summary>
        [Test, Category("touch2")]
        public void TheCountGoesOnWhateverHerHandDoes()
        {
            var stuck = new Stacking(null, 30, false, true);
            Assert.That(stuck.built, Is.EqualTo(10)); Assert.That(stuck.seconds, Is.LessThan(45f), "seconds for the whole tower");
        }

        // ---- hands that hold each other --------------------------------------------------------------------

        private sealed class Held
        {
            public readonly List<(string pair, float at, float gap, float deep)> looks = new List<(string pair, float at, float gap, float deep)>(); public readonly int first;
            public float Deep(float part) => looks.Select(l => l.deep).OrderBy(d => d).ElementAt((int)((looks.Count - 1) * part));
            public (string pair, float at, float gap, float deep) Widest => looks.OrderByDescending(l => l.gap).First();
            public (string pair, float at, float gap, float deep) Deepest => looks.OrderByDescending(l => l.deep).First();

            /// <summary>Looks ten times a second at every pair that has joined hands.</summary>
            public Held(string old, int beat, int rate, float until)
            {
                StoryMoves.Old(old); var chapter = new Chapter(beat); var skins = new Dictionary<(StoryRig, bool), Skin>(); double start = 0; int frame = 0;
                Skin Hand(StoryRig who, bool left) { if (!skins.TryGetValue((who, left), out var one)) skins[(who, left)] = one = Skin.Hand(who, left); return one.Read(); }
                while (chapter.Beat < beat) { chapter.Frame(1f / rate); start = chapter.Clock; }
                for (; chapter.Beat == beat && chapter.Clock - start < until; chapter.Frame(1f / rate))
                {
                    if (frame++ % (rate / 10) != 0) continue;
                    // The old way never said when hands had joined. Two seconds is plenty.
                    var pairs = Pair.Now(chapter).Where(p => old == null ? p.joined : chapter.Clock - start > 2).ToArray(); if (frame == 1) first = pairs.Length;
                    foreach (var pair in pairs)
                    {
                        Skin a = Hand(pair.big, pair.left), b = Hand(pair.small, !pair.left); var one = a.To(b); var two = b.To(a);
                        looks.Add((pair.Name, (float)(chapter.Clock - start), Mathf.Min(one.gap.Min(), two.gap.Min()), Mathf.Max(one.deep, two.deep)));
                    }
                }
                TestContext.WriteLine($"{old ?? "new"} hands in {(beat == Fly ? "the air" : "the yard")} at {rate}: {looks.Count} looks, apart by {Mm(Widest.gap):F1} mm at most, {Mm(Deep(.5f)):F1} mm in, nine in ten under {Mm(Deep(.9f)):F1}, most {Mm(Deepest.deep):F1} ({Deepest.pair} at {Deepest.at:F1} s)");
            }
        }

        /// <summary>From the back door to the pod, with the girls skipping along to keep up, and round it.</summary>
        [TestCase(60, Category = "touch3"), TestCase(30, Category = "touch4")]
        public void HandsThatWalkTogetherHoldOn(int rate)
        {
            var now = new Held(null, WalkOut, rate, 14);
            Assert.That(now.first, Is.EqualTo(3), "pairs who have each other's hand when the scene opens");
            Assert.That(now.looks.GroupBy(l => l.pair).Min(g => g.Count()), Is.GreaterThan(100), "looks at every pair");
            Assert.That(Mm(now.Widest.gap), Is.LessThan(5f), $"millimetres between {now.Widest.pair} at {now.Widest.at:F1} s");
            Assert.That(Mm(now.Deep(.5f)), Is.LessThan(7f), "millimetres one hand is in the other, most of the time");
            Assert.That(Mm(now.Deep(.9f)), Is.LessThan(11f), "millimetres, nine times in ten");
            Assert.That(Mm(now.Deepest.deep), Is.LessThan(18f), $"millimetres at the worst moment: {now.Deepest.pair} at {now.Deepest.at:F1} s");
        }

        [TestCase(60, Category = "touch3"), TestCase(240, Category = "touch4")]
        public void HandsThatFlyTogetherHoldOn(int rate)
        {
            var now = new Held(null, Fly, rate, 24);
            Assert.That(now.looks.Select(l => l.pair).Distinct().Count(), Is.EqualTo(4), "all five in a row");
            Assert.That(Mm(now.Widest.gap), Is.LessThan(5f), $"millimetres between {now.Widest.pair} at {now.Widest.at:F1} s");
            Assert.That(Mm(now.Deepest.deep), Is.LessThan(8f), $"millimetres at the worst moment: {now.Deepest.pair} at {now.Deepest.at:F1} s");
        }

        [Test, Category("touch2")]
        public void TheOldHandsWentThroughEachOther()
        {
            var old = new Held("touch", WalkOut, 60, 14);
            Assert.That(Mm(old.Deep(.5f)), Is.GreaterThan(12f), "the check must catch fingers that come out the other side, or it proves nothing");
            Assert.That(Mm(old.Widest.gap), Is.GreaterThan(40f), "and hands that come apart");
        }
    }
}
