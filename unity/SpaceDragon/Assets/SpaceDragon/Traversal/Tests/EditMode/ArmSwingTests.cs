using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    /// <summary>
    /// The arm meter. It plays the hero's own baked legs (ArmSwingReference, measured from the
    /// Playground stand-in) and judges the arms the way an eye would: each arm swings opposite its
    /// leg, by more as he speeds up, comes in front of the chest at a run, stays close to the body,
    /// bends at the elbow by the right amount, never snaps, and carries on a little when he stops
    /// or lands before it settles. It has to fail the old baked arms as well as pass the new ones.
    /// Outside Unity it measures angles only; how the arms look still takes a Windows film.
    /// </summary>
    public sealed class ArmSwingTests
    {
        private const int Thigh = 0, Forward = 1, Outward = 2, Elbow = 3, Right = 4;

        /// <summary>Limits for one gait. Degrees.</summary>
        private struct Band
        {
            public double swingLow, swingHigh, frontAtLeast, backAtMost, outwardHigh, elbowLow, elbowHigh;
        }

        private static readonly Dictionary<string, Band> Bands = new Dictionary<string, Band>
        {
            ["walk"] = new Band { swingLow = 18, swingHigh = 40, frontAtLeast = 2, backAtMost = -30, outwardHigh = 14, elbowLow = 10, elbowHigh = 40 },
            ["run"] = new Band { swingLow = 40, swingHigh = 70, frontAtLeast = 10, backAtMost = -50, outwardHigh = 15, elbowLow = 55, elbowHigh = 105 },
            ["sprint"] = new Band { swingLow = 55, swingHigh = 90, frontAtLeast = 15, backAtMost = -58, outwardHigh = 16, elbowLow = 60, elbowHigh = 115 },
        };

        private static double[] Column(double[] samples, int column)
        {
            int rows = samples.Length / 8;
            var values = new double[rows];
            for (int i = 0; i < rows; i++) values[i] = samples[i * 8 + column];
            return values;
        }

        private static int Clip(string id) => Array.IndexOf(ArmSwingReference.Ids, id);

        /// <summary>One loop's thigh angle at a phase, read round the loop between samples.</summary>
        private static double ThighAt(double[] samples, int side, double phase)
        {
            int rows = samples.Length / 8;
            double at = (phase - Math.Floor(phase)) * rows;
            int a = (int)at % rows, b = (a + 1) % rows;
            double f = at - Math.Floor(at);
            return samples[a * 8 + side + Thigh] * (1 - f) + samples[b * 8 + side + Thigh] * f;
        }

        private static double Correlation(IList<double> a, IList<double> b)
        {
            double ma = 0, mb = 0;
            for (int i = 0; i < a.Count; i++) { ma += a[i]; mb += b[i]; }
            ma /= a.Count; mb /= b.Count;
            double ab = 0, aa = 0, bb = 0;
            for (int i = 0; i < a.Count; i++) { ab += (a[i] - ma) * (b[i] - mb); aa += (a[i] - ma) * (a[i] - ma); bb += (b[i] - mb) * (b[i] - mb); }
            return aa < 1e-9 || bb < 1e-9 ? 0 : ab / Math.Sqrt(aa * bb);
        }

        private static double Span(IList<double> values)
        {
            double low = double.MaxValue, high = double.MinValue;
            foreach (double v in values) { low = Math.Min(low, v); high = Math.Max(high, v); }
            return high - low;
        }

        /// <summary>What an eye would catch in one gait's arms, or nothing.</summary>
        private static List<string> Judge(string gait, IList<double> thighL, IList<double> thighR,
            IList<double> forwardL, IList<double> forwardR, IList<double> outwardL, IList<double> outwardR, IList<double> elbowL, IList<double> elbowR)
        {
            var band = Bands[gait];
            var faults = new List<string>();
            void Side(string side, IList<double> thigh, IList<double> forward, IList<double> outward, IList<double> elbow)
            {
                double together = Correlation(forward, thigh);
                if (together > -0.85) faults.Add($"{gait} {side} arm is not opposite its leg (correlation {together:F2})");
                double swing = Span(forward);
                if (swing < band.swingLow || swing > band.swingHigh) faults.Add($"{gait} {side} arm swings {swing:F0}°, wanted {band.swingLow}° to {band.swingHigh}°");
                double front = double.MinValue, back = double.MaxValue, wide = double.MinValue, bentLow = double.MaxValue, bentHigh = double.MinValue;
                for (int i = 0; i < forward.Count; i++)
                {
                    front = Math.Max(front, forward[i]); back = Math.Min(back, forward[i]); wide = Math.Max(wide, outward[i]);
                    bentLow = Math.Min(bentLow, elbow[i]); bentHigh = Math.Max(bentHigh, elbow[i]);
                }
                if (front < band.frontAtLeast) faults.Add($"{gait} {side} arm never comes in front of the chest (at most {front:F0}°)");
                if (back < band.backAtMost) faults.Add($"{gait} {side} arm flings {-back:F0}° behind");
                if (wide > band.outwardHigh) faults.Add($"{gait} {side} arm flaps {wide:F0}° out to the side");
                if (bentLow < band.elbowLow || bentHigh > band.elbowHigh) faults.Add($"{gait} {side} elbow bends {bentLow:F0}° to {bentHigh:F0}°, wanted {band.elbowLow}° to {band.elbowHigh}°");
            }
            Side("left", thighL, forwardL, outwardL, elbowL);
            Side("right", thighR, forwardR, outwardR, elbowR);
            return faults;
        }

        private struct Played
        {
            public List<double> thighL, thighR, forwardL, forwardR, outwardL, outwardR, elbowL, elbowR;
            public double fastest, biggestStep;
        }

        /// <summary>Plays one loop at its own speed for six cycles at a frame rate and keeps the last two.</summary>
        private static Played Play(string gait, Func<int, double> frame, double speedScale = 1)
        {
            int clip = Clip(gait);
            double[] samples = ArmSwingReference.Samples[clip];
            double loop = ArmSwingReference.Seconds[clip] / speedScale, speed = PersonMotionData.ClipSpeeds[clip] * speedScale;
            var arms = new ArmSwing();
            var played = new Played
            {
                thighL = new List<double>(), thighR = new List<double>(), forwardL = new List<double>(), forwardR = new List<double>(),
                outwardL = new List<double>(), outwardR = new List<double>(), elbowL = new List<double>(), elbowR = new List<double>(),
            };
            double time = 0, lastL = double.NaN;
            for (int i = 0; time < loop * 6; i++)
            {
                double dt = frame(i);
                time += dt;
                double phase = time / loop, left = ThighAt(samples, 0, phase), right = ThighAt(samples, Right, phase);
                arms.Step(left, right, speed, dt);
                if (time < loop * 4) { lastL = arms.Left.forward; continue; }
                played.thighL.Add(left); played.thighR.Add(right);
                played.forwardL.Add(arms.Left.forward); played.forwardR.Add(arms.Right.forward);
                played.outwardL.Add(arms.Left.outward); played.outwardR.Add(arms.Right.outward);
                played.elbowL.Add(arms.Left.elbow); played.elbowR.Add(arms.Right.elbow);
                if (!double.IsNaN(lastL))
                {
                    played.fastest = Math.Max(played.fastest, Math.Abs(arms.Left.forward - lastL) / dt);
                    played.biggestStep = Math.Max(played.biggestStep, Math.Abs(arms.Left.forward - lastL));
                }
                lastL = arms.Left.forward;
            }
            return played;
        }

        private static readonly (string name, Func<int, double> frame)[] Rates =
        {
            ("30", _ => 1 / 30.0), ("60", _ => 1 / 60.0), ("144", _ => 1 / 144.0), ("240", _ => 1 / 240.0),
            ("uneven", i => i % 2 == 0 ? 1 / 40.0 : 1 / 160.0),
        };

        [TestCase("run")]
        [TestCase("sprint")]
        public void TheMeterCatchesTheOldBakedArms(string gait)
        {
            double[] samples = ArmSwingReference.Samples[Clip(gait)];
            var faults = Judge(gait, Column(samples, Thigh), Column(samples, Right + Thigh),
                Column(samples, Forward), Column(samples, Right + Forward), Column(samples, Outward), Column(samples, Right + Outward),
                Column(samples, Elbow), Column(samples, Right + Elbow));
            TestContext.WriteLine($"old {gait}: " + string.Join("; ", faults));
            Assert.That(faults, Is.Not.Empty, "The meter has to see what was wrong with the old " + gait + " arms.");
        }

        [Test]
        public void TheNewArmsSwingNaturallyAtEveryGaitAndFrameRate()
        {
            var faults = new List<string>();
            var swing = new Dictionary<string, double>();
            foreach (string gait in new[] { "walk", "run", "sprint" })
                foreach (var (name, frame) in Rates)
                {
                    var played = Play(gait, frame);
                    foreach (string fault in Judge(gait, played.thighL, played.thighR, played.forwardL, played.forwardR,
                        played.outwardL, played.outwardR, played.elbowL, played.elbowR)) faults.Add(name + " Hz: " + fault);
                    double left = Span(played.forwardL), right = Span(played.forwardR);
                    if (Math.Abs(left - right) > 0.25 * Math.Max(left, right)) faults.Add($"{name} Hz {gait}: arms swing {left:F0}° and {right:F0}°, not as a pair");
                    if (name == "60") swing[gait] = left;
                    TestContext.WriteLine($"{gait} at {name}: swing {left:F1}° / {right:F1}°, fastest {played.fastest:F0}°/s");
                }
            if (!(swing["walk"] < swing["run"] && swing["run"] < swing["sprint"]))
                faults.Add($"swing doesn't grow with speed: {swing["walk"]:F0}°, {swing["run"]:F0}°, {swing["sprint"]:F0}°");
            Assert.That(faults, Is.Empty, string.Join("\n", faults));
        }

        [Test]
        public void TheArmsNeverSnapEvenAtTheFastestSprint()
        {
            // The Playground's sprint plays the sprint loop at up to 1.8 times its own speed.
            foreach (var (name, frame) in Rates)
            {
                var played = Play("sprint", frame, PersonMotionData.MaxStrideRate);
                TestContext.WriteLine($"fast sprint at {name}: fastest {played.fastest:F0}°/s, biggest step {played.biggestStep:F2}°");
                Assert.That(played.fastest, Is.LessThan(900), name + " Hz: the arm moves faster than a sprinting child's");
                if (name == "240") Assert.That(played.biggestStep, Is.LessThan(4), "240 Hz: a frame-to-frame step that big is a snap");
            }
        }

        /// <summary>Sprints, then stops dead the way the hero's brakes do, legs settling with the loop blend.</summary>
        private static List<double> Stop(Func<int, double> frame)
        {
            int clip = Clip("sprint");
            double[] sprint = ArmSwingReference.Samples[clip], idle = ArmSwingReference.Samples[Clip("idle")];
            var arms = new ArmSwing();
            var after = new List<double>();
            double time = 0, loop = ArmSwingReference.Seconds[clip], stopAt = loop * 4, legs = 1;
            for (int i = 0; time < stopAt + 3; i++)
            {
                double dt = frame(i);
                time += dt;
                bool stopped = time >= stopAt;
                // Legs blend from the sprint to standing at PersonMotionData.BlendRate, as PersonAvatar's loop weights do.
                legs = stopped ? PersonMotion.Damp(legs, 0, PersonMotionData.BlendRate, dt) : 1;
                double phase = time / loop;
                double left = legs * ThighAt(sprint, 0, phase) + (1 - legs) * ThighAt(idle, 0, 0);
                double right = legs * ThighAt(sprint, Right, phase) + (1 - legs) * ThighAt(idle, Right, 0);
                arms.Step(left, right, stopped ? 0 : PersonMotionData.ClipSpeeds[clip], dt);
                if (!stopped) continue;
                after.Add(arms.Carry);
            }
            return after;
        }

        [Test]
        public void StoppingShortCarriesTheArmsOnAndThenSettles()
        {
            foreach (var (name, frame) in Rates)
            {
                var after = Stop(frame);
                double ahead = 0, back = 0, dtSum = 0;
                int settled = -1;
                for (int i = 0; i < after.Count; i++)
                {
                    ahead = Math.Max(ahead, after[i]); back = Math.Min(back, after[i]);
                    bool calm = true;
                    for (int k = i; k < after.Count; k++) if (Math.Abs(after[k]) > 1.5) { calm = false; break; }
                    if (calm && settled < 0) settled = i;
                }
                // Count the time to settle on the frame clock actually used.
                for (int i = 0; i < Math.Max(0, settled); i++) dtSum += frame(i);
                TestContext.WriteLine($"stop at {name}: carries {ahead:F1}° forward, swings back {-back:F1}°, settles in {dtSum:F2} s");
                Assert.That(ahead, Is.InRange(5.0, ArmSwing.MaxCarry), name + " Hz: the arms should carry on forward when he stops short");
                Assert.That(back, Is.InRange(-6.0, -0.2), name + " Hz: the arms should swing back a little, not stop dead or flail");
                Assert.That(settled, Is.GreaterThanOrEqualTo(0), name + " Hz: the arms never settle");
                Assert.That(dtSum, Is.LessThan(1.2), name + " Hz: the arms take too long to settle");
            }
        }

        [Test]
        public void ALandingThrowsTheArmsForwardAndTheySettle()
        {
            var arms = new ArmSwing();
            for (int i = 0; i < 60; i++) arms.Step(2, 10, 0, 1 / 60.0);
            arms.Step(2, 10, 0, 1 / 60.0, landing: 1);
            double peak = 0;
            for (int i = 0; i < 120; i++) { arms.Step(2, 10, 0, 1 / 60.0); peak = Math.Max(peak, arms.Carry); }
            Assert.That(peak, Is.InRange(3.0, ArmSwing.MaxCarry));
            Assert.That(Math.Abs(arms.Carry), Is.LessThan(1.0), "two seconds after landing the arms are back at rest");
        }

        [Test]
        public void EveryFrameRateEndsTheStopInTheSamePlace()
        {
            var reference = Stop(Rates[1].frame);
            double end = reference[reference.Count - 1];
            foreach (var (name, frame) in Rates)
            {
                var after = Stop(frame);
                Assert.That(after[after.Count - 1], Is.EqualTo(end).Within(0.5), name + " Hz ends somewhere else");
            }
        }

        [Test]
        public void StandingStillMatchesTheIdleLoop()
        {
            double[] idle = ArmSwingReference.Samples[Clip("idle")];
            var arms = new ArmSwing();
            for (int i = 0; i < 120; i++) arms.Step(idle[Thigh], idle[Right + Thigh], 0, 1 / 60.0);
            Assert.That(arms.Left.forward, Is.EqualTo(idle[Forward]).Within(4));
            Assert.That(arms.Left.outward, Is.EqualTo(idle[Outward]).Within(3));
            Assert.That(arms.Left.elbow, Is.EqualTo(idle[Elbow]).Within(4));
        }

        [Test]
        public void BadInputLeavesTheArmsAtRest()
        {
            var arms = new ArmSwing();
            arms.Step(double.NaN, double.PositiveInfinity, double.NaN, double.NaN);
            Assert.That(double.IsNaN(arms.Left.forward) || double.IsNaN(arms.Right.elbow) || double.IsNaN(arms.Carry), Is.False);
        }
    }
}
