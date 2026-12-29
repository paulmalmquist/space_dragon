using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class LaserShotTests
    {
        const float Step = 1f / 60;

        [Test] public void OnePressIsOneShotAndHoldingNeverRepeats()
        {
            var trigger = new LaserTrigger();
            int shots = 0;
            for (int i = 0; i < 300; i++) if (trigger.Tick(Step, true)) shots++; // five seconds held
            Assert.AreEqual(1, shots);
            Assert.AreEqual(1, trigger.Presses);
        }

        [Test] public void EveryTapFiresWhenTappingAtANormalPace()
        {
            var trigger = new LaserTrigger();
            int shots = 0;
            // Four taps a second for three seconds: 8 frames down, 7 up.
            for (int i = 0; i < 180; i++) if (trigger.Tick(Step, i % 15 < 8)) shots++;
            Assert.AreEqual(12, shots);
        }

        [Test] public void AFastSecondTapIsKeptAndFiresWhenTheWingsAreReady()
        {
            var trigger = new LaserTrigger();
            Assert.True(trigger.Tick(Step, true));
            Assert.False(trigger.Tick(Step, false));
            Assert.False(trigger.Tick(Step, true)); // pressed during recovery: buffered, not lost
            int waited = 0;
            while (!trigger.Tick(Step, true)) { waited++; Assert.Less(waited, 20); }
            Assert.AreEqual(2, trigger.Shots);
        }

        [Test] public void HardTappingIsCappedByRecovery()
        {
            var trigger = new LaserTrigger();
            int shots = 0;
            // 15 taps a second for two seconds (2 frames down, 2 up).
            for (int i = 0; i < 120; i++) if (trigger.Tick(Step, i % 4 < 2)) shots++;
            Assert.LessOrEqual(shots, Mathf.CeilToInt(2 / LaserTrigger.RecoverySeconds) + 1);
            Assert.Greater(shots, 10);
        }

        [Test] public void AButtonHeldThroughAResetMustBeReleasedFirst()
        {
            var trigger = new LaserTrigger();
            trigger.Reset(heldNow: true);
            Assert.False(trigger.Tick(Step, true));
            Assert.False(trigger.Tick(Step, false));
            Assert.True(trigger.Tick(Step, true));
        }

        [Test] public void BoltTravelsAsAShortStreakAndLandsAtTheEndpoint()
        {
            var origin = Vector3.zero; var end = new Vector3(0, 0, 320);
            float travel = LaserBolt.TravelSeconds(origin, end);
            Assert.That(travel, Is.EqualTo(.2f).Within(.0001f));
            var early = LaserBolt.Sample(origin, end, .05f);
            Assert.True(early.Visible); Assert.False(early.Arrived);
            Assert.That(Vector3.Distance(early.Head, early.Tail), Is.EqualTo(LaserBolt.Length).Within(.01f));
            Assert.That(early.Head.z, Is.EqualTo(80).Within(.01f));
            var landed = LaserBolt.Sample(origin, end, travel + .01f);
            Assert.True(landed.Visible); Assert.True(landed.Arrived); Assert.AreEqual(end, landed.Head);
            Assert.Less(Vector3.Distance(landed.Head, landed.Tail), LaserBolt.Length);
            Assert.False(LaserBolt.Sample(origin, end, LaserBolt.Lifetime(origin, end) + .01f).Visible);
        }

        [Test] public void StreakIsLongerThanOneFrameOfTravelSoItNeverStrobes()
        {
            Assert.Greater(LaserBolt.Length, LaserBolt.Speed * Step);
        }

        [Test] public void BoltNeverLeavesItsStartBeforeAge0AndNeverPassesTheEndpoint()
        {
            var origin = new Vector3(1, 2, 3); var end = origin + Vector3.right * 50;
            Assert.False(LaserBolt.Sample(origin, end, -1).Visible);
            for (float t = 0; t < .2f; t += Step)
            {
                var s = LaserBolt.Sample(origin, end, t);
                Assert.LessOrEqual(Vector3.Distance(origin, s.Head), 50.0001f);
                Assert.LessOrEqual(Vector3.Distance(origin, s.Tail), Vector3.Distance(origin, s.Head) + .0001f);
            }
        }
    }
}
