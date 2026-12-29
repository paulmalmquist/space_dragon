using NUnit.Framework;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class RumbleStateTests
    {
        const float Step = 1f / 60;

        [Test] public void ALaserShotIsAShortLightTickThatEnds()
        {
            var r = new RumbleState(); r.Pulse(RumbleState.Cue.LaserShot); r.Tick(Step, false);
            Assert.AreEqual(0, r.Low); Assert.Greater(r.High, .2f);
            for (int i = 0; i < 6; i++) r.Tick(Step, false);
            Assert.True(r.Silent);
        }

        [Test] public void AHitIsHeavierThanAShotAndTheStrongestPulseWins()
        {
            var r = new RumbleState(); r.Pulse(RumbleState.Cue.LaserShot); r.Pulse(RumbleState.Cue.HitTaken); r.Tick(Step, false);
            Assert.That(r.Low, Is.EqualTo(.55f).Within(.001f)); Assert.That(r.High, Is.EqualTo(.35f).Within(.001f));
        }

        [Test] public void PulsesFadeOutInsteadOfStoppingDead()
        {
            var r = new RumbleState(); r.Pulse(RumbleState.Cue.Collision);
            float last = 2; int fading = 0;
            for (int i = 0; i < 30; i++) { r.Tick(Step, false); if (r.Low < last && r.Low > 0) fading++; last = r.Low; }
            Assert.GreaterOrEqual(fading, 4); Assert.True(r.Silent);
        }

        [Test] public void HalfHalvesAndOffIsSilent()
        {
            var r = new RumbleState { Setting = RumbleState.Strength.Half }; r.Pulse(RumbleState.Cue.Disabled); r.Tick(Step, false);
            Assert.That(r.Low, Is.EqualTo(.5f).Within(.001f));
            r.Setting = RumbleState.Strength.Off; r.Pulse(RumbleState.Cue.Disabled); r.Hold(1, 1); r.Tick(Step, false);
            Assert.True(r.Silent);
            Assert.AreEqual(RumbleState.Strength.Full, RumbleState.Next(RumbleState.Strength.Off));
        }

        [Test] public void PauseOrPuttingThePadDownStopsEverythingAndForgetsIt()
        {
            var r = new RumbleState(); r.Pulse(RumbleState.Cue.Collision); r.Hold(.12f, .3f); r.Alarm(true);
            r.Tick(Step, true); Assert.True(r.Silent);
            r.Tick(Step, false); Assert.True(r.Silent, "Nothing from before the pause comes back afterwards.");
        }

        [Test] public void AMissileAlarmIsADoubleTapEveryPointSixSeconds()
        {
            var r = new RumbleState(); r.Alarm(true);
            int onsets = 0; bool was = false;
            for (int i = 0; i < 72; i++) { r.Tick(Step, false); bool on = r.High > 0; if (on && !was) onsets++; was = on; }
            Assert.AreEqual(4, onsets); // two cycles of two taps in 1.2 s
            r.Alarm(false); r.Tick(Step, false); Assert.True(r.Silent);
        }

        [Test] public void BadNumbersNeverReachTheMotors()
        {
            var r = new RumbleState(); r.Hold(float.NaN, 7); r.Pulse(RumbleState.Cue.HitTaken, float.NaN); r.Tick(float.NaN, false);
            Assert.That(r.Low, Is.InRange(0f, 1f)); Assert.That(r.High, Is.InRange(0f, 1f));
        }
    }
}
