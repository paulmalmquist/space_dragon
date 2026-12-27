using System;
using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    /// <summary>AR-05 measures a committed ring attack and a timed dodge.
    /// Samples the interpolated roots used by ArenaGame.Present, before animation or camera work.</summary>
    public sealed class ArenaSmoothnessTests
    {
        private const string Attacker = "ring-iguana-a";

        private sealed class AxisMeter
        {
            private double position, lastSpeed, lastSeconds;
            public double Peak { get; private set; }

            public AxisMeter(double start) { position = (float)start; }

            public void Sample(double before, double now, float alpha, double seconds)
            {
                // Same float blend as ArenaGame.Present for uninterrupted movement.
                double shown = (float)(before + (now - before) * alpha);
                double speed = (shown - position) / seconds;
                if (lastSeconds > 0)
                {
                    // The two interval speeds are centred half a frame apart on each side.
                    double separation = (lastSeconds + seconds) * .5;
                    Peak = Math.Max(Peak, Math.Abs(speed - lastSpeed) / separation);
                }
                position = shown;
                lastSpeed = speed;
                lastSeconds = seconds;
            }
        }

        private static ArenaSession Ready()
        {
            var layout = LukeArenaData.Create();
            var session = new ArenaSession(layout);
            session.State.hero = HeroSimulation.Create(layout.world, -4, 8.4, 0);
            // Let the first wave actually spawn, see Luke and stop tracking him.
            double committed = layout.Profile(RobotKind.Iguana).windup * .4;
            for (int i = 0; i < 6 / TraversalTuning.Step; ++i)
            {
                session.Advance(TraversalTuning.Step, 0, 0, false, false, false, false, 0, 1);
                var robot = session.State.FindRobot(Attacker);
                if (robot.mode == RobotMode.Windup && robot.timer <= committed) return session;
            }
            throw new AssertionException("The first iguana never committed to an attack.");
        }

        private static float Uneven(int frame) => frame % 2 == 0 ? 1 / 40f : 1 / 160f;

        private static (double dodge, double lunge) Measure(int hz, bool dodge)
        {
            var session = Ready();
            double startX = session.State.hero.x;
            var lateral = new AxisMeter(startX);
            var forward = new AxisMeter(session.State.FindRobot(Attacker).z);
            // Half a second to dodge, half to stop. 32 pairs of uneven frames also last a second.
            int frames = hz == 0 ? 64 : hz;
            bool struck = false;
            for (int i = 0; i < frames; ++i)
            {
                float dt = hz == 0 ? Uneven(i) : 1f / hz;
                bool move = dodge && i < frames / 2;
                session.Advance(dt, move ? 1 : 0, 0, false, false, false, false, move ? 1 : 0, move ? 0 : 1);
                var robot = session.State.FindRobot(Attacker);
                struck |= robot.mode == RobotMode.Strike;
                float alpha = (float)session.Alpha;
                lateral.Sample(session.Previous.hero.x, session.State.hero.x, alpha, dt);
                forward.Sample(session.Previous.FindRobot(Attacker).z, robot.z, alpha, dt);
            }
            Assert.That(struck, Is.True, "the dodge must overlap a real lunge");
            Assert.That(session.State.FindRobot(Attacker).mode, Is.EqualTo(RobotMode.Recover));
            Assert.That(session.State.ringHits, Is.EqualTo(dodge ? 0 : 1), "standing in the same lane must get hit");
            if (dodge) Assert.That(session.State.hero.x - startX, Is.InRange(2.2, 2.3));
            return (lateral.Peak, forward.Peak);
        }

        [Test] public void UnevenSamplingRecoversConstantAcceleration()
        {
            var axis = new AxisMeter(0);
            double t = 0;
            for (int i = 0; i < 64; ++i)
            {
                double dt = Uneven(i);
                t += dt;
                axis.Sample(0, 5 * t * t, 1, dt);
            }
            Assert.That(axis.Peak, Is.EqualTo(10).Within(.01));
        }

        // Current measured upper bounds, rounded up to accommodate float positions.
        // These stop regressions while the separate M2 target below is still missed.
        [TestCase(30, 46.1, 202.6)]
        [TestCase(60, 46.1, 270.1)]
        [TestCase(144, 55.3, 1036.9)]
        [TestCase(240, 92.1, 2160.2)]
        [TestCase(0, 49.2, 528.1)]
        public void RingDodgeAndLungeStayWithinRecordedPeaks(int hz, double maxDodge, double maxLunge)
        {
            Measure(hz, false);
            var peak = Measure(hz, true);
            string cadence = hz == 0 ? "uneven" : $"{hz} Hz";
            TestContext.WriteLine($"AR-05 {cadence}, peak m/s²: dodge {peak.dodge:F2}, lunge {peak.lunge:F2}");
            Assert.That(peak.dodge, Is.InRange(1.0, maxDodge));
            Assert.That(peak.lunge, Is.InRange(1.0, maxLunge));
        }

        [Test, Explicit("AR-05 is below target. Select this check to judge a smoothing change.")]
        public void RingDodgeAndLungeMeetTheSmoothnessTarget()
        {
            var at60 = Measure(60, true);
            var at240 = Measure(240, true);
            // Same 60-to-240 Hz tolerance as the Dogfight smoothness meter.
            double dodgeGrowth = at240.dodge / at60.dodge;
            double lungeGrowth = at240.lunge / at60.lunge;
            Assert.That(Math.Max(dodgeGrowth, lungeGrowth), Is.LessThan(1.25),
                $"AR-05 acceleration growth at 240 Hz: dodge {dodgeGrowth:F2}x, lunge {lungeGrowth:F2}x.");
        }
    }
}
