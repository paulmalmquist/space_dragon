using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Run = SpaceDragon.Dogfight.Tests.BoardingStateTests.Run;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>The smoothness meter for SD-164: one scripted boarding run flown at 30, 60, 144 and 240 Hz and on
    /// uneven frames. An acceleration peak that grows with the frame rate is a snap; the camera handoff must
    /// show none, out of the dragon or back into it.</summary>
    public sealed class BoardingSmoothnessTests
    {
        static readonly float[] Rates = { 30, 60, 144, 240 };
        static float Uneven(int i) => i % 2 == 0 ? 1 / 40f : 1 / 160f;

        sealed class Meter
        {
            public float MemberPeak, CameraPeak, DismantledAt = -1, Home = -1, MostWeight, LeastWeight = 1;
            public float DeployCameraJump, MaxCameraSpeed;
        }

        static Meter Fly(Func<int, float> frame, bool smoothHandoff = true)
        {
            var run = new Run();
            run.Camera.SmoothHandoff = smoothHandoff;
            var meter = new Meter();
            // Cruise a moment so the chase camera has settled, then go.
            for (int i = 0; run.Time < .5f; i++) run.Step(frame(i), new BoardingInput(Vector2.zero));
            Vector3 before = run.Camera.Position;
            run.Deploy();
            run.Camera.Tick(0, run.Chase, run.Boarding);
            meter.DeployCameraJump = (run.Camera.Position - before).magnitude;

            Vector3 lastMember = run.Boarding.Velocity, lastCameraPosition = run.Camera.Position, lastCameraVelocity = Vector3.zero;
            bool haveCamera = false;
            float start = run.Time, lastDt = 0;
            for (int i = 0; run.Time - start < 16; i++)
            {
                float dt = frame(i);
                bool wasOutside = run.Boarding.Outside;
                int dismantles = run.Boarding.Dismantles;
                run.Step(dt, new BoardingInput(Vector2.zero, work: true));
                if (run.Boarding.Dismantles > dismantles && meter.DismantledAt < 0) meter.DismantledAt = run.Time - start;
                if (wasOutside && run.Boarding.Outside)
                    meter.MemberPeak = Math.Max(meter.MemberPeak, (run.Boarding.Velocity - lastMember).magnitude / dt);
                // Average velocities over two frames sit half of each frame apart, which matters on uneven frames.
                if (!run.Boarding.Outside && meter.Home < 0) meter.Home = run.Time - start;
                lastMember = run.Boarding.Velocity;

                Vector3 cameraVelocity = (run.Camera.Position - lastCameraPosition) / dt;
                if (haveCamera) meter.CameraPeak = Math.Max(meter.CameraPeak, (cameraVelocity - lastCameraVelocity).magnitude / ((dt + lastDt) * .5f));
                meter.MaxCameraSpeed = Math.Max(meter.MaxCameraSpeed, (cameraVelocity - run.Dragon.Velocity).magnitude);
                lastCameraPosition = run.Camera.Position; lastCameraVelocity = cameraVelocity; haveCamera = true; lastDt = dt;
                meter.MostWeight = Math.Max(meter.MostWeight, run.Camera.Weight);
                if (meter.MostWeight > .99f) meter.LeastWeight = Math.Min(meter.LeastWeight, run.Camera.Weight);
            }
            return meter;
        }

        [Test]
        public void MemberAccelerationDoesNotGrowWithFrameRate()
        {
            var peaks = new List<float>();
            foreach (float rate in Rates) peaks.Add(Fly(_ => 1 / rate).MemberPeak);
            string all = string.Join(", ", peaks);
            TestContext.Progress.WriteLine("Boarding member peak acceleration, m/s² at 30, 60, 144, 240 Hz: " + all + "; uneven " + Fly(Uneven).MemberPeak);
            Assert.That(peaks[3], Is.LessThan(peaks[1] * 1.25f), "240 Hz vs 60 Hz: " + all);
            Assert.That(Fly(Uneven).MemberPeak, Is.LessThan(peaks[1] * 1.5f), "uneven frames vs 60 Hz: " + all);
        }

        [Test]
        public void CameraHandoffDoesNotGrowWithFrameRate()
        {
            var peaks = new List<float>();
            foreach (float rate in Rates) peaks.Add(Fly(_ => 1 / rate).CameraPeak);
            string all = string.Join(", ", peaks);
            TestContext.Progress.WriteLine("Boarding camera peak acceleration, m/s² at 30, 60, 144, 240 Hz: " + all + "; uneven " + Fly(Uneven).CameraPeak);
            Assert.That(peaks[3], Is.LessThan(peaks[1] * 1.25f), "240 Hz vs 60 Hz: " + all);
            Assert.That(Fly(Uneven).CameraPeak, Is.LessThan(peaks[1] * 2f), "uneven frames vs 60 Hz: " + all);
        }

        [Test]
        public void TheMeterCatchesACutHandoff()
        {
            float smooth = Fly(_ => 1 / 240f).CameraPeak, cut60 = Fly(_ => 1 / 60f, false).CameraPeak, cut240 = Fly(_ => 1 / 240f, false).CameraPeak;
            TestContext.Progress.WriteLine($"Cut handoff camera peak: {cut60} at 60 Hz, {cut240} at 240 Hz; smooth {smooth} at 240 Hz");
            Assert.That(cut240, Is.GreaterThan(cut60 * 2.5f), "a cut must jolt harder at higher frame rates, or the meter proves nothing");
            Assert.That(cut240, Is.GreaterThan(smooth * 10), $"smooth {smooth} vs cut {cut240}");
        }

        [Test]
        public void TheViewStartsOnTheDragonGoesToTheMemberAndComesBack()
        {
            var meter = Fly(_ => 1 / 60f);
            Assert.That(meter.DeployCameraJump, Is.LessThan(1e-3f), "the first frame out is still the chase view");
            Assert.That(meter.MostWeight, Is.GreaterThan(.99f), "the camera reaches the member");
            Assert.That(meter.LeastWeight, Is.LessThan(1e-3f), "and comes back to the dragon");
            Assert.That(meter.MostWeight, Is.LessThanOrEqualTo(1f), "no overshoot");
            Assert.That(meter.Home, Is.GreaterThan(0), "the member got home");
        }

        [Test]
        public void TheRunEndsTheSameAtAnyFrameRate()
        {
            var finished = new List<float>(); var home = new List<float>();
            foreach (float rate in Rates) { var m = Fly(_ => 1 / rate); finished.Add(m.DismantledAt); home.Add(m.Home); }
            var uneven = Fly(Uneven); finished.Add(uneven.DismantledAt); home.Add(uneven.Home);
            TestContext.Progress.WriteLine("Dismantled at " + string.Join(", ", finished) + " s; home at " + string.Join(", ", home) + " s");
            foreach (float t in finished) Assert.That(t, Is.EqualTo(finished[1]).Within(.06f), "dismantled at " + string.Join(", ", finished));
            foreach (float t in home) Assert.That(t, Is.EqualTo(home[1]).Within(.08f), "home at " + string.Join(", ", home));
        }

        [Test]
        public void TheCameraNeverRacesAway()
        {
            foreach (float rate in Rates)
                Assert.That(Fly(_ => 1 / rate).MaxCameraSpeed, Is.LessThan(110f), "camera speed relative to the dragon, m/s, at " + rate);
        }
    }
}
