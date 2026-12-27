using System;
using NUnit.Framework;


namespace SpaceDragon.Dogfight.Tests
{
    public sealed class FlightSoundMixTests
    {
        [Test] public void TheAirNeverSagsWhereTheTwoLoopsHandOver()
        {
            for (int i = 0; i <= 200; i++)
            {
                float speed = i / 200f;
                FlightSoundMix.Targets(speed, false, false, out float slow, out float fast, out _, out _, out _, out _);
                float air = FlightSoundMix.AirLevel(speed, false);
                Assert.That(Math.Sqrt(slow * slow + fast * fast), Is.EqualTo(air).Within(1e-5), "equal power at " + speed);
            }
            FlightSoundMix.Targets(0, false, false, out float slowOnly, out float fastNone, out _, out _, out _, out _);
            Assert.That(fastNone, Is.Zero.Within(1e-6)); Assert.That(slowOnly, Is.GreaterThan(0));
            FlightSoundMix.Targets(1, false, false, out float slowNone, out float fastOnly, out _, out _, out _, out _);
            Assert.That(slowNone, Is.Zero.Within(1e-6)); Assert.That(fastOnly, Is.GreaterThan(slowOnly));
        }

        [Test] public void TheEngineRisesWithTheSameSpeedAsTheFlames()
        {
            float lastGain = -1, lastPitch = -1;
            for (int i = 0; i <= 50; i++)
            {
                FlightSoundMix.Targets(i / 50f, false, false, out _, out _, out float gain, out _, out _, out float pitch);
                Assert.That(gain, Is.GreaterThan(lastGain)); Assert.That(pitch, Is.GreaterThan(lastPitch));
                lastGain = gain; lastPitch = pitch;
            }
            FlightSoundMix.Targets(.5f, true, false, out _, out _, out float boosted, out _, out _, out float boostedPitch);
            FlightSoundMix.Targets(.5f, false, true, out _, out _, out float braked, out _, out _, out float brakedPitch);
            FlightSoundMix.Targets(.5f, false, false, out _, out _, out float cruise, out _, out _, out float cruisePitch);
            Assert.That(boosted, Is.GreaterThan(cruise)); Assert.That(boostedPitch, Is.GreaterThan(cruisePitch));
            Assert.That(braked, Is.LessThan(cruise)); Assert.That(brakedPitch, Is.LessThan(cruisePitch));
        }

        [Test] public void TheSameSweepAtAnyFrameRate()
        {
            // Fly from slow to boost for two seconds at four frame rates; every rate ends in the same place.
            float[] rates = { 30, 60, 144, 240 }; float? engine = null, fast = null;
            foreach (float rate in rates)
            {
                var mix = new FlightSoundMix(); mix.Tick(1 / rate, 0, false, false);
                int frames = (int)Math.Round(2 * rate);
                for (int f = 0; f < frames; f++) mix.Tick(1 / rate, 1, true, false);
                engine ??= mix.EngineGain; fast ??= mix.FastAirGain;
                Assert.That(mix.EngineGain, Is.EqualTo(engine.Value).Within(1e-3), rate + " Hz");
                Assert.That(mix.FastAirGain, Is.EqualTo(fast.Value).Within(1e-3), rate + " Hz");
            }
        }

        [Test] public void NoFrameJumpsTheLevelEvenOnALongFrame()
        {
            var mix = new FlightSoundMix(); mix.Tick(1 / 60f, 0, false, false);
            float before = mix.EngineGain;
            mix.Tick(.25f, 1, true, false); // a hitch: a quarter second in one frame
            FlightSoundMix.Targets(1, true, false, out _, out _, out float target, out _, out _, out _);
            Assert.That(mix.EngineGain, Is.LessThan(before + (target - before) * .6f), "a long frame eases, it doesn't snap to the target");
            mix.Tick(float.NaN, 1, true, false); mix.Tick(-1, 1, true, false);
            Assert.That(float.IsNaN(mix.EngineGain), Is.False);
        }

        [Test] public void FirstFrameStartsAtTheTargetNotSilence()
        {
            var mix = new FlightSoundMix(); mix.Tick(1 / 60f, .4f, false, false);
            FlightSoundMix.Targets(.4f, false, false, out float slow, out _, out float engine, out _, out _, out _);
            Assert.That(mix.SlowAirGain, Is.EqualTo(slow)); Assert.That(mix.EngineGain, Is.EqualTo(engine));
            mix.Reset(); Assert.That(mix.EngineGain, Is.Zero);
            Assert.That(FlightSoundMix.StartOffset(0), Is.Not.EqualTo(FlightSoundMix.StartOffset(1)));
            Assert.That(FlightSoundMix.StartOffset(1), Is.Not.EqualTo(FlightSoundMix.StartOffset(2)));
        }
    }
}
