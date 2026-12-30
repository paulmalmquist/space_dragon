using System;
using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    /// <summary>PG-03 measures Luke's drawn root in the Playground over one scripted run: a sprint,
    /// a jump, two tether swings, two releases and a landing on the shore.
    /// It samples the value PlaygroundGame.Present draws, before animation or camera work, at
    /// 30, 60, 144 and 240 frames a second and on uneven frames.</summary>
    public sealed class PlaygroundSmoothnessTests
    {
        private sealed class AxisMeter
        {
            private double position, lastSpeed, lastSeconds;
            private bool started;
            public double Peak { get; private set; }

            public void Sample(double shown, double seconds)
            {
                if (!started) { position = shown; started = true; return; }
                double speed = (shown - position) / seconds;
                if (lastSeconds > 0)
                {
                    double separation = (lastSeconds + seconds) * .5;
                    Peak = Math.Max(Peak, Math.Abs(speed - lastSpeed) / separation);
                }
                position = shown;
                lastSpeed = speed;
                lastSeconds = seconds;
            }
        }

        public struct Run
        {
            public double peak;
            public HeroEvent events;
            public int attachments, releases;
            public HeroMode endMode;
        }

        private static float Uneven(int frame) => frame % 2 == 0 ? 1 / 40f : 1 / 160f;

        /// <summary>One scripted run. Inputs change at fixed times, so every frame rate sees the same course.</summary>
        public static Run Measure(int hz)
        {
            var world = LukePlaygroundData.Create();
            var session = new PlaygroundSession(world);
            // The old slide used to brake the sprint. On the open lawn, launch
            // before the six-foot fence and swing from the near to the far
            // south palm. A later jump sends Luke into the oak trunk.
            session.Place(6, 4, 0);
            var axes = new[] { new AxisMeter(), new AxisMeter(), new AxisMeter() };
            HeroEvent seen = HeroEvent.None;
            int attachments = 0, releases = 0;
            double t = 0;
            bool jumped = false;
            for (int frame = 0; t < 3.7; frame++)
            {
                double dt = hz == 0 ? Uneven(frame) : 1.0 / hz;
                bool jump = t >= .75 && t < 1.0;
                // Release low on the second arc for a dry landing on the shore.
                bool power = t < .65 || (t >= .95 && t < 3.25);
                if (jump && !jumped) { session.PressJump(); jumped = true; }
                session.Advance(dt, 0, t < 3.6 ? -1 : 0, jump, power);
                t += dt;
                seen |= session.FrameEvents;
                if ((session.FrameEvents & HeroEvent.Attach) != 0) attachments++;
                if ((session.FrameEvents & HeroEvent.Release) != 0) releases++;
                session.Shown(out float x, out float y, out float z);
                axes[0].Sample(x, dt); axes[1].Sample(y, dt); axes[2].Sample(z, dt);
            }
            double peak = 0;
            foreach (var axis in axes) peak = Math.Max(peak, axis.Peak);
            return new Run { peak = peak, events = seen, attachments = attachments, releases = releases, endMode = session.Hero.mode };
        }

        [TestCase(30), TestCase(60), TestCase(144), TestCase(240), TestCase(0)]
        public void TheRunJumpsSwingsAndLands(int hz)
        {
            var run = Measure(hz);
            foreach (var expected in new[] { HeroEvent.Jump, HeroEvent.Attach, HeroEvent.Release, HeroEvent.Land })
                Assert.That(run.events & expected, Is.EqualTo(expected), expected.ToString());
            Assert.That(run.events & HeroEvent.Catch, Is.EqualTo(HeroEvent.None), "the run ends on the shore, not in the water");
            Assert.AreEqual(2, run.attachments);
            Assert.AreEqual(2, run.releases);
            Assert.AreEqual(HeroMode.Ground, run.endMode);
        }

        // The rules step 120 times a second. Below that a frame averages several steps, so any meter reads
        // lower at 30 and 60 Hz; above it the drawn path should be fully resolved and stop changing.
        [Test]
        public void DrawnMotionStopsGrowingAboveTheStepRate()
        {
            double at30 = Measure(30).peak, at60 = Measure(60).peak, at144 = Measure(144).peak, at240 = Measure(240).peak, uneven = Measure(0).peak;
            TestContext.WriteLine($"PG-03 peak drawn acceleration: 30 Hz {at30:F1}, 60 Hz {at60:F1}, 144 Hz {at144:F1}, 240 Hz {at240:F1}, uneven {uneven:F1} m/s²");
            Assert.That(at240 / at144, Is.LessThan(1.25), $"PG-03 growth from 144 to 240 Hz: {at240 / at144:F2}x");
            Assert.That(uneven, Is.LessThan(1.25 * at240), $"PG-03 uneven frames: {uneven:F1} against {at240:F1} m/s² at 240 Hz");
            // The jump's take-off speed arrives in one fixed step (8.4 m/s). Nothing else drawn may be sharper.
            Assert.That(at240, Is.LessThan(1.1 * 8.42 / TraversalTuning.Step), "no drawn pop sharper than the jump itself");
        }

        [Test]
        public void SwitchesOffReturnTheOldDrawnMotion()
        {
            PlaygroundSession.SmoothShown = false; PlaygroundSession.SmoothSteps = false;
            try
            {
                double at144 = Measure(144).peak, at240 = Measure(240).peak;
                TestContext.WriteLine($"PG-03 with both switches off: 144 Hz {at144:F1}, 240 Hz {at240:F1} m/s²");
                Assert.That(at240 / at144, Is.GreaterThan(1.5), "the plain blend snaps harder at higher frame rates");
            }
            finally { PlaygroundSession.SmoothShown = true; PlaygroundSession.SmoothSteps = true; }
        }

        [Test]
        public void AKerbIsGlidedAndTheRulesKeepTheirHeight()
        {
            var session = new PlaygroundSession(LukePlaygroundData.Create());
            session.Place(6, 4, 0);
            double biggest = 0;
            for (int i = 0; i < 60; i++)
            {
                session.Advance(TraversalTuning.Step, 0, -1, false, true);
                biggest = Math.Max(biggest, Math.Abs(session.StepOffset));
            }
            Assert.That(biggest, Is.GreaterThan(0.2), "the run south of the house crosses a raised edge");
            Assert.That(biggest, Is.LessThanOrEqualTo(PlaygroundSession.StepLimit));
            for (int i = 0; i < 120; i++) session.Advance(TraversalTuning.Step, 0, 0, false, false);
            Assert.That(session.StepOffset, Is.EqualTo(0).Within(1e-4), "the glide settles");
            session.Shown(out _, out float y, out _);
            Assert.That(y, Is.EqualTo((float)session.Hero.y).Within(1e-4));
        }

        [Test]
        public void StandingStillIsDrawnStill()
        {
            var session = new PlaygroundSession(LukePlaygroundData.Create());
            for (int i = 0; i < 240; i++) session.Advance(1 / 144.0, 0, 0, false, false);
            session.Shown(out float x, out float y, out float z);
            Assert.That(x, Is.EqualTo((float)session.Hero.x).Within(1e-5));
            Assert.That(z, Is.EqualTo((float)session.Hero.z).Within(1e-5));
            Assert.That(y, Is.EqualTo((float)session.Hero.y).Within(1e-5));
        }
    }
}
