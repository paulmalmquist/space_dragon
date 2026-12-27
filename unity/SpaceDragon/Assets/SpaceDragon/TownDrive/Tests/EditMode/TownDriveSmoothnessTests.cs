using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpaceDragon.TownDrive.Tests
{
    /// <summary>Measure the wheel and the Q/E orbit at fixed rates and on uneven frames.
    /// A jump in turning speed that grows with frame rate signals a snap.</summary>
    public sealed class TownDriveSmoothnessTests
    {
        static readonly double[] Rates = { 30, 60, 144, 240 };

        // Hard right, a quick flick to hard left, then straight: the key presses a child makes at a corner.
        static double Steer(double t) => t < .2 ? 0 : t < .9 ? 1 : t < 1.05 ? -1 : t < 1.9 ? -1 : 0;

        static double PeakJolt(bool spring, Func<int, double> frame, out double end)
        {
            bool before = DrivePresentation.SpringSteering;
            DrivePresentation.SpringSteering = spring;
            try
            {
                double shown = 0, velocity = 0, t = 0, peak = 0, lastVelocity = 0; bool first = true;
                for (int i = 0; t < 2.8; i++)
                {
                    double dt = frame(i);
                    shown = DrivePresentation.SmoothSteering(shown, ref velocity, Steer(t), dt);
                    t += dt;
                    if (!first) peak = Math.Max(peak, Math.Abs(velocity - lastVelocity) / dt);
                    lastVelocity = velocity; first = false;
                }
                end = shown;
                return peak;
            }
            finally { DrivePresentation.SpringSteering = before; }
        }

        [Test] public void SpringSteeringJoltDoesNotGrowWithFrameRate()
        {
            var peaks = new List<double>();
            foreach (double rate in Rates) peaks.Add(PeakJolt(true, _ => 1 / rate, out _));
            // A spring's jolt settles to a fixed ceiling as frames get shorter: rate squared times the
            // largest swing (full right to full left is 2). The old filter's keeps growing with the rate.
            double ceiling = DrivePresentation.SteeringSpringRate * DrivePresentation.SteeringSpringRate * 2;
            Assert.That(peaks[3], Is.LessThan(peaks[2] * 1.15), "240 Hz must jolt about as much as 144 Hz: " + string.Join(", ", peaks));
            Assert.That(peaks[3], Is.LessThanOrEqualTo(ceiling * 1.001), "the jolt stays under the spring's ceiling: " + string.Join(", ", peaks));
            Assert.That(peaks[3], Is.LessThan(PeakJolt(false, _ => 1 / 240.0, out _) * .2), "a key press should ease the wheel, not snap it");
        }

        [Test] public void OldSteeringFilterSnapsAndTheMeterSeesIt()
        {
            double at60 = PeakJolt(false, _ => 1 / 60.0, out _), at240 = PeakJolt(false, _ => 1 / 240.0, out _);
            Assert.That(at240, Is.GreaterThan(at60 * 2.5), "the meter must catch the old snap, or it proves nothing");
        }

        [Test] public void SpringSteeringEndsAtTheSamePlaceAtAnyFrameRateAndOnUnevenFrames()
        {
            var ends = new List<double>();
            foreach (double rate in Rates) { PeakJolt(true, _ => 1 / rate, out double end); ends.Add(end); }
            PeakJolt(true, i => i % 2 == 0 ? 1 / 40.0 : 1 / 160.0, out double uneven); ends.Add(uneven);
            foreach (double end in ends) Assert.That(end, Is.EqualTo(ends[1]).Within(.03), "ends: " + string.Join(", ", ends));
        }

        [Test] public void SpringSteeringReachesFullLockWithoutOvershootAndRecentres()
        {
            double shown = 0, velocity = 0, most = 0;
            for (int i = 0; i < 120; i++) { shown = DrivePresentation.SmoothSteering(shown, ref velocity, 1, 1 / 120.0); most = Math.Max(most, shown); }
            Assert.That(shown, Is.EqualTo(1).Within(.01));
            Assert.That(most, Is.LessThanOrEqualTo(1 + 1e-9), "no overshoot past full lock");
            double least = 1;
            for (int i = 0; i < 120; i++) { shown = DrivePresentation.SmoothSteering(shown, ref velocity, 0, 1 / 120.0); least = Math.Min(least, shown); }
            Assert.That(Math.Abs(shown), Is.LessThan(.01), "settles straight");
            Assert.That(least, Is.GreaterThan(-1e-6), "no overshoot past straight");
        }

        [Test] public void SpringSteeringSettlesAboutAsFastAsTheOldFilter()
        {
            double springShown = 0, springVelocity = 0, oldShown = 0;
            for (int i = 0; i < 30; i++)
            {
                springShown = DrivePresentation.SmoothSteering(springShown, ref springVelocity, 1, 1 / 60.0);
                oldShown = DrivePresentation.SmoothSteering(oldShown, 1, 1 / 60.0);
            }
            Assert.That(oldShown, Is.GreaterThan(.99));
            Assert.That(springShown, Is.GreaterThan(.97), "half a second after a key press the wheel is all but turned");
        }

        [Test] public void SpringSteeringHoldsOnPauseAndIgnoresBadNumbers()
        {
            double velocity = 3;
            Assert.That(DrivePresentation.SmoothSteering(.2, ref velocity, 1, .1, true), Is.EqualTo(.2));
            Assert.That(velocity, Is.EqualTo(3), "pause keeps the wheel's speed for the resume");
            velocity = double.NaN;
            double shown = DrivePresentation.SmoothSteering(.2, ref velocity, double.NaN, double.PositiveInfinity);
            Assert.That(double.IsNaN(shown) || double.IsNaN(velocity), Is.False);
            shown = DrivePresentation.SmoothSteering(0, ref velocity, 5, 1 / 60.0);
            for (int i = 0; i < 200; i++) shown = DrivePresentation.SmoothSteering(shown, ref velocity, 5, 1 / 60.0);
            Assert.That(shown, Is.EqualTo(1).Within(.001), "steering stays within full lock");
        }

        // Reverse Q/E while the camera is still turning, hold, then let go.
        // As with the steering meter, sample the carried speed in rad/s each frame.
        static double OrbitPeak(bool spring, Func<int, double> frame)
        {
            bool before = DriveChase.SpringOrbit;
            DriveChase.SpringOrbit = spring;
            try
            {
                double yaw = 0, velocity = 0, peak = 0, t = 0;
                for (int i = 0; t < 2.4; ++i)
                {
                    double dt = frame(i), last = velocity;
                    double target = t < .2 ? 0 : t < .4 ? 1.48 : t < 1.4 ? -1.48 : 0;
                    yaw = DriveChase.Look(yaw, ref velocity, target, dt);
                    peak = Math.Max(peak, Math.Abs(velocity - last) / dt);
                    t += dt;
                }
                Assert.That(yaw, Is.EqualTo(0).Within(.001));
                return peak;
            }
            finally { DriveChase.SpringOrbit = before; }
        }

        [Test] public void SpringOrbitBoundsJoltOnReversalsAtEveryFrameRate()
        {
            // The spring accelerates at rate * (guide speed - camera speed).
            // They can move in opposite directions, each at most 4 rad/s.
            double ceiling = 2 * DriveChase.LookSpeed * DriveChase.LookSpringRate;
            double Measure(string label, Func<int, double> frame)
            {
                double old = OrbitPeak(false, frame), peak = OrbitPeak(true, frame);
                TestContext.WriteLine($"Q/E {label}, peak rad/s² {old:F2} -> {peak:F2}, limit {ceiling:F2}");
                Assert.That(old, Is.GreaterThan(ceiling), label);
                Assert.That(peak, Is.LessThanOrEqualTo(ceiling), label);
                return peak;
            }
            var peaks = new List<double>();
            foreach (double hz in Rates) peaks.Add(Measure($"{hz} Hz", _ => 1 / hz));
            Measure("uneven", i => i % 2 == 0 ? 1 / 40.0 : 1 / 160.0);
            Assert.That(peaks[3], Is.LessThan(peaks[2] * 1.15));
            Assert.That(OrbitPeak(false, _ => 1 / 240.0), Is.GreaterThan(OrbitPeak(false, _ => 1 / 60.0) * 3.9));
        }

        [Test] public void SpringOrbitMatchesOnUnevenFramesThroughCruiseAndEasing()
        {
            // Half a second includes the change from capped travel to easing.
            // Check a moving angle and speed, not just the eventual resting pose.
            (double yaw, double speed) Side(int frames, Func<int, double> frame)
            {
                double angle = 0, speed = 0;
                for (int i = 0; i < frames; ++i)
                {
                    double dt = frame(i);
                    double next = DriveChase.Look(angle, ref speed, 1.48, dt);
                    Assert.That(next - angle, Is.InRange(0.0, 4 * dt + 1e-10));
                    angle = next;
                }
                return (angle, speed);
            }
            var uneven = Side(32, i => i % 2 == 0 ? 1 / 40.0 : 1 / 160.0);
            Assert.That(uneven.yaw, Is.InRange(1.46, 1.48));
            foreach (double hz in Rates)
            {
                var side = Side((int)hz / 2, _ => 1 / hz);
                Assert.That(side.yaw, Is.EqualTo(uneven.yaw).Within(1e-10));
                Assert.That(side.speed, Is.EqualTo(uneven.speed).Within(1e-10));
            }
        }

        [Test] public void SpringOrbitStartsGentlyAndRecentresWithoutOvershoot()
        {
            const double dt = 1 / 60.0;
            double yaw = 0, velocity = 0;
            yaw = DriveChase.Look(yaw, ref velocity, 1.48, dt);
            Assert.That(velocity, Is.InRange(.01, 2.0), "no jump to full orbit speed");
            for (int i = 0; i < 120; ++i)
            {
                yaw = DriveChase.Look(yaw, ref velocity, 5, dt);
                Assert.That(yaw, Is.InRange(0.0, 1.48));
            }
            Assert.That(yaw, Is.EqualTo(1.48).Within(1e-9));
            for (int i = 0; i < 120; ++i)
            {
                yaw = DriveChase.Look(yaw, ref velocity, 0, dt);
                Assert.That(yaw, Is.InRange(0.0, 1.48));
            }
            Assert.That(yaw, Is.EqualTo(0).Within(1e-9));
        }

        [Test] public void SpringOrbitHoldsAtZeroTimeAndLimitsHitches()
        {
            double speed = 3;
            Assert.That(DriveChase.Look(.2, ref speed, -1.48, 0), Is.EqualTo(.2));
            Assert.That(speed, Is.EqualTo(3));
            Assert.That(DriveChase.Look(.2, ref speed, -1.48, double.NaN), Is.EqualTo(.2));
            double other = speed;
            Assert.That(DriveChase.Look(.2, ref speed, -1.48, 1),
                Is.EqualTo(DriveChase.Look(.2, ref other, -1.48, .1)));
            Assert.That(speed, Is.EqualTo(other));
            speed = double.NaN;
            Assert.That(DriveChase.Look(0, ref speed, double.PositiveInfinity, .1), Is.Zero);
            Assert.That(speed, Is.Zero);
        }
    }
}
