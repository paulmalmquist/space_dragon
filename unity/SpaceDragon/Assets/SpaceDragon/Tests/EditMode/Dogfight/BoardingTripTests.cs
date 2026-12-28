using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Run = SpaceDragon.Dogfight.Tests.BoardingStateTests.Run;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>
    /// Boarding trips from every side. The other meters fly one easy trip: a fighter ahead and to the right, flying
    /// the dragon's way. In the Lenovo's boarding films the suit flew past the hatch and drifted back, so the dragon
    /// swept across the picture and hid it for half a second. That happened on every trip, and the view also whipped
    /// round when the suit had to turn back at the enemy. This flies out to fighters at three distances, all round
    /// the dragon, above and below, flying three ways, and brings the suit home after the work or halfway there.
    /// </summary>
    public sealed class BoardingTripTests
    {
        const float Halfway = 1.6f, Never = 99;
        static float At60(int _) => 1 / 60f;
        static float Uneven(int i) => i % 2 == 0 ? 1 / 40f : 1 / 160f;

        readonly struct Way
        {
            public readonly float Distance, Around, Above, Heading;
            public Way(float distance, float around, float above, float heading) { Distance = distance; Around = around; Above = above; Heading = heading; }
            public override string ToString() => $"{Distance} m at {Around}°, {Above}° up, flying {Heading}°";
        }

        /// <summary>What went worst over a set of trips, and on which one.</summary>
        sealed class Worst
        {
            public float Value; public Way Way; readonly bool least;
            public Worst(bool least = false) { this.least = least; Value = least ? 999 : 0; }
            public void Add(float value, Way way) { if (least ? value < Value : value > Value) { Value = value; Way = way; } }
            public override string ToString() => $"{Value:0.0} ({Way})";
        }

        sealed class Meter
        {
            public int Trips, Docked, Home, OffScreen;
            /// <summary>Metres past the hatch, metres from the latch while working, and the speed on arriving there.</summary>
            public readonly Worst PastHatch = new Worst(), OffLatch = new Worst(), DockSpeed = new Worst();
            /// <summary>The view's turn, deg/s, while turning back at the enemy and while handing over to the dragon.</summary>
            public readonly Worst TurnBack = new Worst(), HandOver = new Worst();
            /// <summary>The nearest the camera came to the dragon on the way home, metres.</summary>
            public readonly Worst NearDragon = new Worst(least: true);
        }

        static List<Way> Ways(int step)
        {
            var ways = new List<Way>();
            foreach (float distance in new[] { 40f, 90f, 140f }) for (int around = 0; around < 360; around += step)
                foreach (float above in new[] { -15f, 20f }) foreach (float heading in new[] { 0f, 120f, 240f })
                    ways.Add(new Way(distance, around, above, heading));
            return ways;
        }

        static Meter Fly(IEnumerable<Way> ways, Func<int, float> frame, bool calm, float recall = Never, float weave = 0)
        {
            var all = new Meter();
            foreach (var way in ways) Trip(all, way, frame, calm, recall, weave);
            return all;
        }

        static void Trip(Meter all, Way way, Func<int, float> frame, bool calm, float recall, float weave)
        {
            var run = new Run(new BoardingTuning { BrakeEarly = calm });
            run.Camera.CalmSwing = calm;
            run.EnemyPosition = run.Dragon.Position + run.Dragon.Rotation * (Quaternion.Euler(-way.Above, way.Around, 0) * Vector3.forward) * way.Distance;
            run.EnemyVelocity = run.Dragon.Rotation * (Quaternion.Euler(0, way.Heading, 0) * Vector3.forward) * 45;
            run.Deploy();
            run.Camera.Tick(0, run.Chase, run.Boarding, false, false, Shown(run));
            Quaternion view = run.Camera.Rotation;
            Vector3 inward = Vector3.zero;
            float past = 0, off = 0, arrive = 0, turnBack = 0, handOver = 0, near = 999, home = -1;
            bool docked = false;
            for (int i = 0; run.Time < 28 && (home < 0 || run.Time - home < 2.5f); i++)
            {
                float dt = frame(i); var before = run.Boarding.Phase;
                run.Dragon.Tick(dt, new FlightInput(Vector2.zero));
                if (weave > 0) run.EnemyVelocity = Quaternion.Euler(0, weave * Mathf.Sin(run.Time * 1.7f) * dt, 0) * run.EnemyVelocity;
                run.EnemyPosition += run.EnemyVelocity * dt;
                run.Boarding.Tick(dt, BoardingDragon.From(run.Dragon), run.Target, new BoardingInput(Vector2.zero, work: true, recall: run.Time > recall));
                run.Chase.Tick(dt, run.Dragon);
                run.Camera.Tick(dt, run.Chase, run.Boarding, false, false, Shown(run));
                run.Time += dt;

                var phase = run.Boarding.Phase;
                float turn = Quaternion.Angle(view, run.Camera.Rotation) / dt;
                view = run.Camera.Rotation;
                if (phase == BoardingPhase.Dismantling)
                {
                    if (before != phase) { docked = true; arrive = (run.Boarding.Velocity - run.EnemyVelocity).magnitude; }
                    off = Math.Max(off, (run.Boarding.Position - run.EnemyPosition - Quaternion.LookRotation(run.EnemyVelocity) * run.Boarding.Tuning.LatchOffset).magnitude);
                }
                if (phase == BoardingPhase.Boarding && before != phase) inward = (run.Boarding.Velocity - run.Dragon.Velocity).normalized;
                if (phase == BoardingPhase.Boarding) past = Math.Max(past, Vector3.Dot(run.Boarding.Position - Hatch(run), inward));
                if (phase == BoardingPhase.Returning) turnBack = Math.Max(turnBack, turn);
                if (phase == BoardingPhase.Boarding || home >= 0 || before != phase && phase == BoardingPhase.Aboard) handOver = Math.Max(handOver, turn);
                if (phase >= BoardingPhase.Returning || home >= 0) near = Math.Min(near, (run.Camera.Position - run.Dragon.Position).magnitude);
                if (home < 0 && phase == BoardingPhase.Aboard) home = run.Time;
                if (run.Boarding.Outside && !InPicture(run)) all.OffScreen++;
            }
            all.Trips++; if (docked) all.Docked++; if (home >= 0) all.Home++;
            all.PastHatch.Add(past, way); all.OffLatch.Add(off, way); all.DockSpeed.Add(arrive, way);
            all.TurnBack.Add(turnBack, way); all.HandOver.Add(handOver, way); all.NearDragon.Add(near, way);
        }

        static Vector3 Hatch(Run run) => run.Dragon.Position + run.Dragon.Rotation * run.Boarding.Tuning.HatchOffset;
        static Vector3 Shown(Run run) => run.Boarding.Outside ? run.Boarding.Position : Hatch(run);

        static bool InPicture(Run run)
        {
            Vector3 local = Quaternion.Inverse(run.Camera.Rotation) * (Shown(run) - run.Camera.Position);
            float half = Mathf.Tan(run.Camera.FieldOfView * .5f * Mathf.Deg2Rad);
            return local.z > 1e-3f && Math.Abs(local.y / local.z) <= half && Math.Abs(local.x / local.z) <= half * 16 / 9;
        }

        static void Write(string name, Meter m) => TestContext.WriteLine($"{name}: {m.Trips} trips, {m.Docked} docked, {m.Home} home, suit off screen {m.OffScreen} frames; " +
            $"past the hatch {m.PastHatch} m; off the latch {m.OffLatch} m; docks at {m.DockSpeed} m/s; turning back {m.TurnBack} deg/s; handing over {m.HandOver} deg/s; camera to dragon {m.NearDragon} m");

        [Test]
        public void EveryTripStopsAtTheLatchAndAtTheHatch()
        {
            Meter calm = Fly(Ways(30), At60, true), old = Fly(Ways(90), At60, false);
            Write("Braking early", calm); Write("Old approach", old);
            Assert.That(calm.Docked, Is.EqualTo(calm.Trips)); Assert.That(calm.Home, Is.EqualTo(calm.Trips));
            Assert.That(calm.PastHatch.Value, Is.LessThan(.3f), "metres past the hatch");
            Assert.That(calm.OffLatch.Value, Is.LessThan(.7f), "metres from the latch while working");
            Assert.That(calm.DockSpeed.Value, Is.LessThan(4f), "arriving at the latch, m/s");
            Assert.That(old.PastHatch.Value, Is.GreaterThan(5f), "the old approach flew past, or the meter is blind");
            Assert.That(old.DockSpeed.Value, Is.GreaterThan(30f), "and hit the latch at full speed");
        }

        [Test]
        public void TheViewTurnsCalmlyOnEveryTrip()
        {
            foreach (float recall in new[] { Never, Halfway })
            {
                Meter calm = Fly(Ways(30), At60, true, recall), old = Fly(Ways(90), At60, false, recall);
                Write((recall < Never ? "Recalled halfway" : "After the work") + ", limited swing", calm); Write("Old seat", old);
                Assert.That(calm.TurnBack.Value, Is.LessThan(130f), "turning back at the enemy, deg/s");
                Assert.That(calm.HandOver.Value, Is.LessThan(200f), "handing over to the dragon, deg/s");
                Assert.That(calm.NearDragon.Value, Is.GreaterThan(7f), "camera to dragon, metres");
                Assert.That(calm.OffScreen, Is.EqualTo(0), "frames with the suit's centre off screen");
                Assert.That(old.TurnBack.Value, Is.GreaterThan(300f), "the old seat whipped round, or the meter is blind");
            }
        }

        [Test]
        public void AWeavingFighterIsStillBoarded()
        {
            Meter calm = Fly(Ways(45), At60, true, weave: 50), old = Fly(Ways(45), At60, false, weave: 50);
            Write("Weaving fighter, braking early", calm); Write("Weaving fighter, old approach", old);
            Assert.That(calm.Docked, Is.EqualTo(calm.Trips)); Assert.That(calm.Home, Is.EqualTo(calm.Trips));
            Assert.That(calm.OffLatch.Value, Is.LessThan(1.2f), "metres from the latch while working");
            Assert.That(calm.TurnBack.Value, Is.LessThan(130f), "turning back at the enemy, deg/s");
            Assert.That(old.Docked, Is.LessThan(old.Trips), "the old approach missed fighters that weave");
        }

        [TestCase(30)]
        [TestCase(240)]
        [TestCase(0)]
        public void TheTripIsTheSameAtOtherFrameRates(int rate)
        {
            Func<int, float> frame = rate > 0 ? _ => 1f / rate : (Func<int, float>)Uneven;
            foreach (float recall in new[] { Never, Halfway })
            {
                Meter m = Fly(Ways(90), frame, true, recall);
                Write((rate > 0 ? rate + " fps" : "Uneven frames") + (recall < Never ? ", recalled halfway" : ""), m);
                Assert.That(m.Home, Is.EqualTo(m.Trips));
                Assert.That(m.PastHatch.Value, Is.LessThan(.3f), "metres past the hatch");
                Assert.That(m.OffLatch.Value, Is.LessThan(.7f), "metres from the latch while working");
                Assert.That(m.TurnBack.Value, Is.LessThan(130f), "turning back at the enemy, deg/s");
                Assert.That(m.NearDragon.Value, Is.GreaterThan(7f), "camera to dragon, metres");
                Assert.That(m.OffScreen, Is.EqualTo(0), "frames with the suit's centre off screen");
            }
        }

        [Test]
        public void TheDrawnSuitEasesOntoTheHullAndOffAgain()
        {
            var fast = new Dictionary<bool, List<string>> { [true] = new List<string>(), [false] = new List<string>() };
            foreach (bool calm in new[] { false, true }) foreach (float rate in new[] { 30f, 60f, 240f })
            {
                float slide = 0, spin = 0, settled = 0;
                foreach (var way in Ways(90)) Settle(way, 1 / rate, calm, ref slide, ref spin, ref settled);
                fast[calm].Add($"{rate} fps: {slide:0.0} m/s, {spin:0} deg/s, {settled * 1000:0} mm off after a second");
                Assert.That(settled, Is.LessThan(.02f), "metres off the latch once settled");
                if (calm) Assert.That(slide, Is.LessThan(6f), "sliding over the hull as it docks, m/s at " + rate);
                if (calm) Assert.That(spin, Is.LessThan(380f), "turning as it docks and leaves, deg/s at " + rate);
                if (!calm && rate > 200) Assert.That(spin, Is.GreaterThan(3000f), "the old way snapped round, or the meter is blind");
            }
            TestContext.WriteLine("Drawn suit, old way: " + string.Join("; ", fast[false]));
            TestContext.WriteLine("Drawn suit, eased: " + string.Join("; ", fast[true]));
        }

        /// <summary>The drawn suit against the fighter's hull, from half a second before docking to a second after leaving.</summary>
        static void Settle(Way way, float dt, bool calm, ref float slide, ref float spin, ref float settled)
        {
            var run = new Run(new BoardingTuning { BrakeEarly = calm });
            run.EnemyPosition = run.Dragon.Position + run.Dragon.Rotation * (Quaternion.Euler(-way.Above, way.Around, 0) * Vector3.forward) * way.Distance;
            run.EnemyVelocity = run.Dragon.Rotation * (Quaternion.Euler(0, way.Heading, 0) * Vector3.forward) * 45;
            run.Deploy();
            var place = new BoardingSuitPlace();
            Vector3 last = Vector3.zero; Quaternion was = Quaternion.identity; float docked = -1, left = -1;
            while (run.Time < 14 && (left < 0 || run.Time - left < 1))
            {
                if (docked >= 0) run.EnemyVelocity = Quaternion.Euler(0, 20 * dt, 0) * run.EnemyVelocity; // It banks while they work.
                run.Step(dt, new BoardingInput(Vector2.zero, work: true));
                bool on = run.Boarding.Phase == BoardingPhase.Dismantling;
                Quaternion hull = Quaternion.LookRotation(run.EnemyVelocity);
                Vector3 latch = run.EnemyPosition + hull * run.Boarding.Tuning.LatchOffset;
                Vector3? held = null; if (on) held = latch;
                place.Tick(dt, run.Boarding, Hatch(run), held, hull);
                Vector3 seen = Quaternion.Inverse(hull) * (place.Position - latch);
                bool docking = on && docked < 0; if (docking) docked = run.Time;
                if (docked >= 0 && !on && left < 0) left = run.Time;
                // Sliding counts while it docks; leaving is meant to be fast.
                if (on) slide = Math.Max(slide, (seen - last).magnitude / dt);
                if (docked >= 0) spin = Math.Max(spin, Quaternion.Angle(was, place.Rotation) / dt);
                if (on && run.Time - docked > 1) settled = Math.Max(settled, seen.magnitude);
                last = seen; was = place.Rotation;
            }
            Assert.That(left, Is.GreaterThan(0), "docked and left: " + way);
        }
    }
}
