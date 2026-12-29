using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Run = SpaceDragon.Dogfight.Tests.BoardingStateTests.Run;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>
    /// The aim half of the boarding meter. The Lenovo's METEOR boarding film (90d79ef) kept the suit in frame on
    /// both returns, and its notes say the handoff back to the hatch is quick. The position meter in
    /// BoardingSmoothnessTests can't see that: it measures where the camera is, not where it points, and it never
    /// passes the visible suit, which is what the encounter aims at. This flies the same run the way
    /// DogfightBoarding.PresentBoarding does, with the suit (or the hatch, once aboard) as the camera's focus, and
    /// measures how fast the aim turns and whether the suit stays on screen.
    /// </summary>
    public sealed class BoardingAimTests
    {
        static readonly float[] Rates = { 30, 60, 144, 240 };
        static float Uneven(int i) => i % 2 == 0 ? 1 / 40f : 1 / 160f;
        const float Aspect = 16f / 9f;

        internal sealed class AimMeter
        {
            /// <summary>Peak turn rate of the camera's aim, relative to the chase camera, deg/s, over the whole run and on the way home.</summary>
            public float TurnPeak, ReturnTurnPeak;
            /// <summary>Peak change of that turn rate, deg/s², on the way home (Returning until the view is back on the dragon).</summary>
            public float ReturnTurnJolt;
            /// <summary>Frames the suit's centre was outside the picture while it was outside the dragon.</summary>
            public int OffScreen, OutsideFrames;
            /// <summary>Lowest the suit sat in the picture while outside, as a share of half the frame height (-1 is the bottom edge).</summary>
            public float LowestInFrame = 1;
            public float Home = -1;
        }

        static Vector3 Shown(Run run) => run.Boarding.Outside ? run.Boarding.Position
            : run.Dragon.Position + run.Dragon.Rotation * run.Boarding.Tuning.HatchOffset;

        // At 240 Hz the scalar part of a small turn can round to 1. The vector
        // still carries the turn. Read both parts as in the standalone meter,
        // taking the short arc even if the quaternion changed sign.
        static Vector3 AngularVelocity(Quaternion delta, float dt)
        {
            var v = new Vector3(delta.x, delta.y, delta.z);
            float length = v.magnitude;
            if (length == 0) return Vector3.zero;
            float angle = 2 * Mathf.Atan2(length, Mathf.Abs(delta.w)) * Mathf.Rad2Deg;
            return v * ((delta.w < 0 ? -angle : angle) / (length * dt));
        }

        [Test]
        public void TheMeterResolvesTinyTurnsAt240Hz()
        {
            var turn = Quaternion.AngleAxis(.01f, Vector3.up);
            var flipped = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);
            foreach (var delta in new[] { turn, flipped })
                Assert.That(AngularVelocity(delta, 1f / 240).y, Is.EqualTo(2.4f).Within(.001f));
            Assert.That(AngularVelocity(Quaternion.identity, 1f / 240), Is.EqualTo(Vector3.zero));
        }

        internal static AimMeter Fly(Func<int, float> frame, bool calmAim = true, bool closeFollow = false)
        {
            var run = new Run();
            run.Camera.CalmAim = calmAim;
            run.Camera.CloseFollow = closeFollow;
            var meter = new AimMeter();
            for (int i = 0; run.Time < .5f; i++) Step(run, frame(i), new BoardingInput(Vector2.zero));
            run.Deploy();
            run.Camera.Tick(0, run.Chase, run.Boarding, false, false, Shown(run));

            Quaternion lastRelative = Quaternion.Inverse(run.Chase.Rotation) * run.Camera.Rotation;
            Vector3 lastOmega = Vector3.zero;
            bool haveOmega = false, returning = false;
            float start = run.Time, lastDt = 0;
            for (int i = 0; run.Time - start < 16; i++)
            {
                float dt = frame(i);
                Step(run, dt, new BoardingInput(Vector2.zero, work: true));
                if (run.Boarding.Phase >= BoardingPhase.Returning) returning = true;
                if (!run.Boarding.Outside && meter.Home < 0) meter.Home = run.Time - start;
                bool stillComingHome = returning && (run.Boarding.Outside || run.Camera.Weight > 1e-3f);

                // The chase camera's own turning is the Dogfight's, measured elsewhere; this is only the handoff's.
                Quaternion relative = Quaternion.Inverse(run.Chase.Rotation) * run.Camera.Rotation;
                Vector3 omega = AngularVelocity(relative * Quaternion.Inverse(lastRelative), dt);
                if (!FlightState.Finite(omega.x) || !FlightState.Finite(omega.y) || !FlightState.Finite(omega.z))
                    Assert.Fail("Non-finite measured turn at frame " + i);
                meter.TurnPeak = Math.Max(meter.TurnPeak, omega.magnitude);
                if (stillComingHome)
                {
                    meter.ReturnTurnPeak = Math.Max(meter.ReturnTurnPeak, omega.magnitude);
                    if (haveOmega) meter.ReturnTurnJolt = Math.Max(meter.ReturnTurnJolt, (omega - lastOmega).magnitude / ((dt + lastDt) * .5f));
                }
                lastRelative = relative; lastOmega = omega; haveOmega = true; lastDt = dt;

                if (run.Boarding.Outside)
                {
                    meter.OutsideFrames++;
                    Vector3 local = Quaternion.Inverse(run.Camera.Rotation) * (Shown(run) - run.Camera.Position);
                    float halfV = Mathf.Tan(run.Camera.FieldOfView * .5f * Mathf.Deg2Rad), halfH = halfV * Aspect;
                    float y = local.z > 1e-3f ? local.y / local.z / halfV : -10, x = local.z > 1e-3f ? local.x / local.z / halfH : 10;
                    if (Math.Abs(y) > 1 || Math.Abs(x) > 1) meter.OffScreen++;
                    meter.LowestInFrame = Math.Min(meter.LowestInFrame, y);
                }
            }
            return meter;
        }

        static void Step(Run run, float dt, BoardingInput input)
        {
            run.Dragon.Tick(dt, new FlightInput(Vector2.zero, boost: run.Boost));
            run.EnemyPosition += run.EnemyVelocity * dt;
            run.Boarding.Tick(dt, BoardingDragon.From(run.Dragon), run.Target, input);
            run.Chase.Tick(dt, run.Dragon);
            run.Camera.Tick(dt, run.Chase, run.Boarding, false, false, Shown(run));
            run.Time += dt;
        }

        static string Report(Func<AimMeter, float> pick)
        {
            var values = new List<string>();
            foreach (float rate in Rates) values.Add(pick(Fly(_ => 1 / rate)).ToString("0.0"));
            values.Add("uneven " + pick(Fly(Uneven)).ToString("0.0"));
            return string.Join(", ", values);
        }

        [Test]
        public void CloseFollowGetsBehindTheFlyerByTheEndOfTheDropAndStaysCloseAtSpeed()
        {
            foreach (float rate in Rates)
            {
                var run = new Run();
                run.Camera.CloseFollow = true;
                run.EnemyPosition += run.Dragon.Forward * 200;
                run.Deploy();
                run.Camera.Tick(0, run.Chase, run.Boarding, memberFocus: Shown(run));
                Assert.That(run.Camera.Position, Is.EqualTo(run.Chase.Position), "no cut on deploy");
                float farthest = 0, fastest = 0;
                while (run.Time < 3)
                {
                    var steer = new Vector2(run.Time < 1.5f ? .5f : -.5f, 0);
                    Step(run, 1 / rate, BoardingInput.Piloted(steer, 1, work: false, recall: false));
                    if (run.Boarding.Phase != BoardingPhase.Flying) continue;
                    Vector3 offset = Shown(run) - run.Camera.Position;
                    farthest = Math.Max(farthest, offset.magnitude);
                    fastest = Math.Max(fastest, run.Boarding.Velocity.magnitude);
                    Assert.That(Vector3.Dot(offset.normalized, run.Boarding.Facing), Is.GreaterThan(.6f), "behind the flyer");
                    Vector3 local = Quaternion.Inverse(run.Camera.Rotation) * offset;
                    Assert.That(local.y / local.z, Is.InRange(-.23f, -.03f), "room to see the course above the suit");
                }
                Assert.That(fastest, Is.GreaterThan(120), "fast approach");
                Assert.That(farthest, Is.InRange(3f, 5f), $"camera distance at {rate} Hz");
            }
        }

        [Test]
        public void ClimbingOutOfTheDropCannotWhipTheViewRoundTheHatch()
        {
            foreach (float rate in Rates)
            foreach (float throttle in new[] { 0f, 1f })
            {
                var run = new Run();
                run.Camera.CloseFollow = true;
                run.Deploy();
                float peak = 0;
                while (run.Time < 2)
                {
                    Quaternion before = run.Camera.Rotation;
                    Step(run, 1 / rate, BoardingInput.Piloted(Vector2.up, throttle, work: false, recall: false));
                    var spin = AngularVelocity(run.Camera.Rotation * Quaternion.Inverse(before), 1 / rate);
                    peak = Math.Max(peak, spin.magnitude);
                }
                Assert.That(peak, Is.LessThan(130f), $"degrees per second at {rate} Hz and throttle {throttle}");
            }
        }

        [TestCase(2.25f)]
        [TestCase(3.5f)]
        public void RecallKeepsTheCameraCloseUntilTheHatchApproach(float seat)
        {
            var run = new Run();
            run.Camera.CloseFollow = true;
            run.Camera.CloseDistance = seat;
            run.EnemyPosition += run.Dragon.Forward * 300;
            run.Deploy();
            int samples = 0;
            for (int i = 0; i < 900 && run.Boarding.Outside; i++)
            {
                Step(run, 1 / 60f, new BoardingInput(Vector2.zero, recall: i == 180));
                if (run.Boarding.Phase != BoardingPhase.Returning ||
                    (run.Dragon.Position - Shown(run)).magnitude < 32) continue;
                samples++;
                Assert.That((run.Camera.Position - Shown(run)).magnitude, Is.EqualTo(seat).Within(.05f));
            }
            Assert.That(samples, Is.GreaterThan(30));
            Assert.That(run.Boarding.Outside, Is.False);
        }

        [Test]
        public void CloseFollowKeepsTheSuitInFrameAndEasesHomeAcrossFrameRates()
        {
            var baseline = Fly(_ => 1 / 60f, closeFollow: true);
            foreach (float rate in Rates)
            {
                var meter = Fly(_ => 1 / rate, closeFollow: true);
                Assert.That(meter.Home, Is.GreaterThan(0));
                Assert.That(meter.OffScreen, Is.Zero, $"{rate} Hz");
                Assert.That(meter.ReturnTurnJolt, Is.LessThan(baseline.ReturnTurnJolt * 1.25f), $"{rate} Hz");
            }
            var uneven = Fly(Uneven, closeFollow: true);
            Assert.That(uneven.OffScreen, Is.Zero);
            Assert.That(uneven.ReturnTurnJolt, Is.LessThan(baseline.ReturnTurnJolt * 2f));
        }

        [Test]
        public void TheSuitStaysInFrameAtEveryFrameRate()
        {
            foreach (float rate in Rates)
            {
                var m = Fly(_ => 1 / rate);
                Assert.That(m.OutsideFrames, Is.GreaterThan(0));
                Assert.That(m.OffScreen, Is.EqualTo(0), $"suit off screen in {m.OffScreen} of {m.OutsideFrames} frames at {rate} Hz");
            }
            Assert.That(Fly(Uneven).OffScreen, Is.EqualTo(0), "uneven frames");
            TestContext.WriteLine("Lowest suit in frame (-1 = bottom edge): " + Report(m => m.LowestInFrame));
        }

        [Test]
        public void TheTurnHomeDoesNotGrowWithFrameRate()
        {
            var jolts = new List<float>();
            foreach (float rate in Rates) jolts.Add(Fly(_ => 1 / rate).ReturnTurnJolt);
            string all = string.Join(", ", jolts);
            TestContext.WriteLine("Boarding return aim jolt, deg/s² at 30, 60, 144, 240 Hz: " + all + "; uneven " + Fly(Uneven).ReturnTurnJolt);
            TestContext.WriteLine("Boarding return aim turn peak, deg/s: " + Report(m => m.ReturnTurnPeak) + "; whole run " + Report(m => m.TurnPeak));
            Assert.That(jolts[3], Is.LessThan(jolts[1] * 1.25f), "240 Hz vs 60 Hz: " + all);
            Assert.That(Fly(Uneven).ReturnTurnJolt, Is.LessThan(jolts[1] * 2f), "uneven frames vs 60 Hz: " + all);
        }

        [Test]
        public void TheTurnHomeIsGentlerThanMeteorsAim()
        {
            AimMeter calm = Fly(_ => 1 / 60f), old = Fly(_ => 1 / 60f, false);
            AimMeter calm240 = Fly(_ => 1 / 240f), old240 = Fly(_ => 1 / 240f, false);
            TestContext.WriteLine($"Turn home at 60 Hz: peak {old.ReturnTurnPeak:0.0} -> {calm.ReturnTurnPeak:0.0} deg/s, jolt {old.ReturnTurnJolt:0} -> {calm.ReturnTurnJolt:0} deg/s²; " +
                $"at 240 Hz jolt {old240.ReturnTurnJolt:0} -> {calm240.ReturnTurnJolt:0}");
            Assert.That(calm.ReturnTurnPeak, Is.LessThan(old.ReturnTurnPeak * .95f), "turn home, deg/s");
            Assert.That(calm.ReturnTurnJolt, Is.LessThan(old.ReturnTurnJolt * .75f), "turn home jolt at 60 Hz, deg/s²");
            Assert.That(calm240.ReturnTurnJolt, Is.LessThan(old240.ReturnTurnJolt * .1f), "turn home jolt at 240 Hz, deg/s²");
        }

        [Test]
        public void TheMeterCatchesMeteorsAim()
        {
            // METEOR's aim jumped when the suit snapped into the hatch. If this stops failing the old aim, the meter is blind.
            float old60 = Fly(_ => 1 / 60f, false).ReturnTurnJolt, old240 = Fly(_ => 1 / 240f, false).ReturnTurnJolt;
            Assert.That(old240, Is.GreaterThan(old60 * 4), $"old aim jolt {old60} at 60 Hz, {old240} at 240 Hz");
            Assert.That(Fly(_ => 1 / 240f, false).OffScreen, Is.EqualTo(0), "the old aim kept the suit in frame too, which the Lenovo film confirmed");
        }

        [Test]
        public void TheAimLetsGoOfTheHatchOnceHome()
        {
            foreach (float rate in Rates)
            {
                var run = new Run();
                run.Deploy();
                run.Until(r => r.Boarding.Phase == BoardingPhase.Dismantling, _ => 1 / rate, _ => new BoardingInput(Vector2.zero, work: true));
                run.Step(1 / rate, new BoardingInput(Vector2.zero, recall: true));
                float t = 0;
                for (int i = 0; t < 12; i++)
                {
                    float dt = 1 / rate;
                    run.Dragon.Tick(dt, new FlightInput(Vector2.zero)); run.EnemyPosition += run.EnemyVelocity * dt;
                    run.Boarding.Tick(dt, BoardingDragon.From(run.Dragon), run.Target, new BoardingInput(Vector2.zero));
                    run.Chase.Tick(dt, run.Dragon); run.Camera.Tick(dt, run.Chase, run.Boarding, false, false, Shown(run));
                    t += dt;
                }
                Assert.That(run.Boarding.Phase, Is.EqualTo(BoardingPhase.Aboard));
                Assert.That(run.Camera.Aim, Is.LessThan(1e-3f), $"aim at {rate} Hz");
                Assert.That(Quaternion.Angle(run.Camera.Rotation, run.Chase.Rotation), Is.LessThan(.1f), $"back on the chase view at {rate} Hz");
                Assert.That((run.Camera.Position - run.Chase.Position).magnitude, Is.LessThan(.01f), $"back in the chase seat at {rate} Hz");
            }
        }
    }
}
