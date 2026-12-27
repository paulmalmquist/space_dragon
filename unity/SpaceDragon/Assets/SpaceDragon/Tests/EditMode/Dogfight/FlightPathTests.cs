using System;
using System.Linq;
using NUnit.Framework;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>The fixed flight behind each build's before-and-after clip.</summary>
    public sealed class FlightPathTests
    {
        [Test] public void FilmRequiresAnActualMultiWaveWinAndRestart()
        {
            var tuning = UnityEngine.ScriptableObject.CreateInstance<DogfightTuning>();
            try
            {
                var waves = new WaveState(tuning);
                var events = new System.Collections.Generic.List<string>();
                var progress = new FlightFilmProgress(events.Add);
                progress.Observe(waves, 1, 0, 0, false);
                progress.Observe(waves, 1, 0, 0, true);
                waves.Reset();
                progress.Restarted(waves, 100);
                Assert.That(events, Is.EqualTo(new[] { "first-shot", "loss" }));

                for (int i = 0; i < waves.Count; i++)
                {
                    progress.Observe(waves, 3, 1, 1, false);
                    waves.Tick(3, true);
                }
                Assert.That(waves.Won, Is.True);
                progress.Observe(waves, 3, 1, 1, false);
                progress.Restarted(waves, 8000); // Still on the victory screen.
                Assert.That(progress.CanFinish(10600), Is.False);
                waves.Reset();
                progress.Restarted(waves, 8100);
                Assert.That(events, Is.EqualTo(new[] { "first-shot", "loss", "first-hit", "first-roll",
                    "wave-two", "final-wave", "victory", "restart" }));
                Assert.That(progress.CanFinish(8220), Is.False, "The complete loop alone cannot certify the audio.");
                progress.Once("recorded-loops");
                progress.Once("recorded-roll");
                Assert.That(progress.CanFinish(8220), Is.False, "Missing the air brake.");
                progress.Once("recorded-brake");
                Assert.That(progress.CanFinish(8101), Is.False);
                Assert.That(progress.CanFinish(8220), Is.True);
                Assert.That(progress.CanFinish(60 * 170), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(tuning); }
        }

        [Test] public void SingleWaveAndMissingRollCannotPassAnOfflineFlight()
        {
            var tuning = UnityEngine.ScriptableObject.CreateInstance<DogfightTuning>();
            try
            {
                tuning.EnableEnemyRoles = false;
                var waves = new WaveState(tuning);
                var progress = new FlightFilmProgress(_ => { });
                waves.Tick(1, true);
                progress.Observe(waves, 1, 1, 0, false);
                waves.Reset();
                progress.Restarted(waves, 300);
                Assert.That(progress.CanFinish(10500), Is.False);
                tuning.EnableEnemyRoles = true;
                waves.Reset();
                for (int i = 0; i < waves.Count; i++)
                {
                    progress.Observe(waves, 4, 2, 0, false);
                    waves.Tick(3, true);
                }
                Assert.That(waves.Won, Is.True);
                progress.Observe(waves, 4, 2, 0, false);
                waves.Reset();
                progress.Restarted(waves, 5000);
                Assert.That(progress.CanFinish(5120), Is.False);
                Assert.That(progress.CanFinish(10500), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(tuning); }
        }

        [Test] public void ChoreographyIsThirtySecondsAtThirtyFrames()
        {
            var path = FlightPath.Choreography();
            Assert.That(path.Length, Is.EqualTo(900));
            Assert.That(path.Seconds, Is.EqualTo(30).Within(1e-9));
        }

        [Test] public void ChoreographyIsTheSameEveryTime()
        {
            Assert.That(FlightPath.Choreography().Serialize(), Is.EqualTo(FlightPath.Choreography().Serialize()));
            Assert.That(FlightPath.Choreography().Fingerprint(), Is.EqualTo(FlightPath.Choreography().Fingerprint()));
        }

        [Test] public void FirstHalfSecondHoldsNothingSoCombatArms()
        {
            var path = FlightPath.Choreography();
            for (int i = 0; i < 15; i++) Assert.That(path.At(i).Idle, "frame " + i);
            Assert.That(path.At(15).Idle, Is.False);
        }

        [Test] public void EveryMoveTheClipShouldShowHappens()
        {
            var frames = Enumerable.Range(0, 900).Select(FlightPath.Choreography().At).ToArray();
            Assert.That(frames.Any(f => f.Turn > 0) && frames.Any(f => f.Turn < 0), "banks both ways");
            Assert.That(frames.Any(f => f.Pitch > 0) && frames.Any(f => f.Pitch < 0), "climbs and dives");
            Assert.That(frames.Count(f => f.Roll > 0), Is.EqualTo(1), "one right roll press");
            Assert.That(frames.Count(f => f.Roll < 0), Is.EqualTo(1), "one left roll press");
            Assert.That(frames.Count(f => f.Breath), Is.EqualTo(1));
            Assert.That(frames.Count(f => f.Missile), Is.EqualTo(1));
            Assert.That(frames.Count(f => f.Wingman), Is.EqualTo(1));
            Assert.That(frames.Count(f => f.Boost), Is.GreaterThan(150));
            Assert.That(frames.Count(f => f.Brake), Is.GreaterThan(120));
            Assert.That(frames.Count(f => f.Fire), Is.GreaterThan(300));
            Assert.That(frames.All(f => Math.Abs((int)f.AimX) <= 1000 && Math.Abs((int)f.AimY) <= 1000));
        }

        [Test] public void PressesAreSingleFramesSoTheyReadAsNewPresses()
        {
            var path = FlightPath.Choreography();
            for (int i = 1; i < path.Length; i++)
            {
                var a = path.At(i - 1); var b = path.At(i);
                Assert.That(a.Roll != 0 && b.Roll != 0, Is.False, "roll held at " + i);
                Assert.That(a.Breath && b.Breath, Is.False);
                Assert.That(a.Missile && b.Missile, Is.False);
                Assert.That(a.Wingman && b.Wingman, Is.False);
            }
        }

        [Test] public void SerializeAndParseRoundTrip()
        {
            var path = FlightPath.Choreography();
            var copy = FlightPath.Parse(path.Serialize());
            Assert.That(copy.Length, Is.EqualTo(path.Length));
            for (int i = 0; i < path.Length; i++) Assert.That(copy.At(i), Is.EqualTo(path.At(i)), "frame " + i);
            Assert.That(copy.Fingerprint(), Is.EqualTo(path.Fingerprint()));
        }

        [Test] public void ParseAcceptsWindowsLineEndingsAndComments()
        {
            var path = FlightPath.Parse("# note\r\n0,0,0,0,0,0,0,0,0,0,0\r\n1,-1,1,1,0,1,0,0,0,-250,120\r\n");
            Assert.That(path.Length, Is.EqualTo(2));
            Assert.That(path.At(1).Turn, Is.EqualTo(1));
            Assert.That(path.At(1).AimX, Is.EqualTo(-250));
        }

        [TestCase("2,0,0,0,0,0,0,0,0,0,0")]
        [TestCase("0,0,0,0,0,0,0,0,0,0")]
        [TestCase("0,0,0,0,0,0,0,0,0,1001,0")]
        [TestCase("0,0,0,yes,0,0,0,0,0,0,0")]
        public void ParseRejectsBadRows(string row)
        {
            Assert.Throws<FormatException>(() => FlightPath.Parse(row));
        }

        [Test] public void PastTheEndLetsGo()
        {
            var path = FlightPath.Choreography();
            Assert.That(path.At(900).Idle);
            Assert.That(path.At(-1).Idle);
        }

        [Test] public void FingerprintChangesWhenTheFlightChanges()
        {
            Assert.That(FlightPath.Choreography(31).Fingerprint(), Is.Not.EqualTo(FlightPath.Choreography().Fingerprint()));
        }
    }
}
