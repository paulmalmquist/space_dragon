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

            public void Sample(double older, double before, double now, float alpha, double seconds)
            {
                // Same drawn value as ArenaGame.Present for uninterrupted movement.
                double shown = ArenaSession.Shown(older, before, now, alpha);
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

        private static ArenaSession Ready(bool withMaria = false)
        {
            var layout = LukeArenaData.Create();
            var session = new ArenaSession(layout, withMaria: withMaria);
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

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(240)]
        public void PartyDomeStartsOnPressAndGuardsAnActualLunge(int hz)
        {
            var session = Ready(true);
            for (int frame = 0; frame <= hz * 3 / 5; frame++)
            {
                session.Advance(1f / hz, 0, 0, false, false, false, false, 0, 1, blockBuddy: frame == 0);
                Assert.That(session.PartyDome, Is.EqualTo(frame < hz * 3 / 5), "frame " + frame);
            }
            Assert.That(session.PartySaves, Is.Positive);
            Assert.That(session.State.ringHits, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PersonalShieldProtectsOnlyItsOwner(bool luke)
        {
            var session = Ready();
            for (int i = 0; i < 36; i++)
            {
                session.Advance(1f / 60, 0, 0, false, false, false, false, 0, 1, blockLuke: luke && i == 0, blockBuddy: !luke && i == 0);
                Assert.That(session.PartyDome, Is.False);
            }
            Assert.That(session.SelfSaves > 0, Is.EqualTo(luke));
            Assert.That(session.State.ringHits, Is.EqualTo(luke ? 0 : 1));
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
                lateral.Sample(session.Older.hero.x, session.Previous.hero.x, session.State.hero.x, alpha, dt);
                forward.Sample(session.Older.FindRobot(Attacker).z, session.Previous.FindRobot(Attacker).z, robot.z, alpha, dt);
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
                double x = 5 * t * t;
                axis.Sample(x, x, x, 1, dt);
            }
            Assert.That(axis.Peak, Is.EqualTo(10).Within(.01));
        }

        // Measured upper bounds with the AR-05 smoothing on, rounded up to accommodate float positions.
        // Before it, the peaks were dodge 46 → 92 and lunge 270 → 2,160 m/s² from 60 to 240 Hz.
        [TestCase(30, 46.1, 146.0)]
        [TestCase(60, 46.1, 152.0)]
        [TestCase(144, 46.1, 153.0)]
        [TestCase(240, 46.1, 163.0)]
        [TestCase(0, 46.1, 150.5)]
        public void RingDodgeAndLungeStayWithinRecordedPeaks(int hz, double maxDodge, double maxLunge)
        {
            Measure(hz, false);
            var peak = Measure(hz, true);
            string cadence = hz == 0 ? "uneven" : $"{hz} Hz";
            TestContext.WriteLine($"AR-05 {cadence}, peak m/s²: dodge {peak.dodge:F2}, lunge {peak.lunge:F2}");
            Assert.That(peak.dodge, Is.InRange(1.0, maxDodge));
            Assert.That(peak.lunge, Is.InRange(1.0, maxLunge));
        }

        [Test]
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

        [Test]
        public void SwitchesOffReturnTheOldDrawnMotion()
        {
            ArenaSession.SmoothShown = false; ArenaSimulation.EaseLunge = false;
            try
            {
                var at240 = Measure(240, true);
                Assert.That(at240.dodge, Is.InRange(91.0, 92.1));
                Assert.That(at240.lunge, Is.InRange(2100.0, 2160.2));
            }
            finally { ArenaSession.SmoothShown = true; ArenaSimulation.EaseLunge = true; }
        }

        [TestCase(1 / 120.0), TestCase(1 / 30.0)]
        public void EasedLungeCoversItsWholeDistanceAndStops(double dt)
        {
            const double top = 9, distance = 2.4;
            double travelled = 0, last = 0, seconds = 0;
            while (travelled < distance - 1e-9)
            {
                double speed = ArenaSimulation.LungeSpeed(top, travelled, distance, dt);
                Assert.That(speed, Is.GreaterThan(0).And.LessThanOrEqualTo(top));
                Assert.That(Math.Abs(speed - last), Is.LessThanOrEqualTo(1.25 * top / ArenaSimulation.LungeRampSeconds * dt),
                    "speed changes by about one ramp step at most");
                travelled += speed * dt; last = speed; seconds += dt;
                Assert.That(seconds, Is.LessThan(1), "the lunge must end");
            }
            Assert.That(travelled, Is.EqualTo(distance).Within(1e-9));
            // A constant 9 m/s lunge takes 0.267 s; the ramps add about one ramp time.
            if (dt < .01) Assert.That(seconds, Is.InRange(.26, .34));
        }

        [Test]
        public void ShownPathSnapsOnTeleportsAndKeepsStillThingsStill()
        {
            Assert.That(ArenaSession.Shown(3, 3, 3, .37f), Is.EqualTo(3f));
            Assert.That(ArenaSession.Shown(0, 0, 10, .5f), Is.EqualTo(10f), "a respawn snaps");
            Assert.That(ArenaSession.Shown(-10, 0, 1, .5f), Is.EqualTo(.5f).Within(1e-6), "after a teleport, the plain blend");
            // Constant speed: half a step behind the linear blend.
            Assert.That(ArenaSession.Shown(0, 1, 2, .25f), Is.EqualTo(.75f).Within(1e-6));
        }
    }
}
