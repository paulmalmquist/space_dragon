using System;
using System.Linq;
using NUnit.Framework;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>The fixed flight behind each build's before-and-after clip.</summary>
    public sealed class FlightPathTests
    {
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
