using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>The combat set's file format and mixing numbers (SD-187). Hearing them is a Windows check.</summary>
    public sealed class CombatSoundRulesTests
    {
        static byte[] File(int rate, short channels, params short[] samples)
        {
            var data = new byte[CombatSoundRules.HeaderBytes + 2 * samples.Length];
            BitConverter.GetBytes(CombatSoundRules.Magic).CopyTo(data, 0);
            BitConverter.GetBytes(rate).CopyTo(data, 4);
            BitConverter.GetBytes(channels).CopyTo(data, 8);
            for (int i = 0; i < samples.Length; i++) BitConverter.GetBytes(samples[i]).CopyTo(data, CombatSoundRules.HeaderBytes + 2 * i);
            return data;
        }

        [Test] public void EveryCueHasItsOwnFileName()
        {
            var names = new HashSet<string>();
            for (int i = 0; i < (int)CombatCue.Count; i++)
            {
                string name = CombatSoundRules.FileName((CombatCue)i);
                Assert.That(names.Add(name), Is.True, name);
                Assert.That(name, Does.Match("^[a-z-]+$"));
                Assert.That(name.EndsWith("-loop"), Is.EqualTo(CombatSoundRules.Loops((CombatCue)i)), name);
            }
        }

        [Test] public void EveryWarningAndEnemyRoleHasItsOwnCue()
        {
            var cues = new HashSet<CombatCue>();
            foreach (DogfightAlarm alarm in Enum.GetValues(typeof(DogfightAlarm)))
            {
                var cue = CombatSoundRules.AlarmCue(alarm);
                if (alarm == DogfightAlarm.None) { Assert.That(cue, Is.EqualTo(CombatCue.Count)); continue; }
                Assert.That(cues.Add(cue), Is.True, alarm.ToString());
            }
            foreach (EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
                Assert.That(cues.Add(CombatSoundRules.ArrivalCue(role)), Is.True, role.ToString());
            Assert.That(cues.Count, Is.EqualTo(8));
        }

        [Test] public void ACueFileDecodesAndAnythingElseIsRefused()
        {
            float[] mono = CombatSoundRules.Decode(File(48000, 1, 0, 16384, -32768), out int channels, out int rate);
            Assert.That(channels, Is.EqualTo(1)); Assert.That(rate, Is.EqualTo(48000));
            Assert.That(mono, Is.EqualTo(new[] { 0f, .5f, -1f }));
            CombatSoundRules.Decode(File(48000, 2, 1, -1), out channels, out _);
            Assert.That(channels, Is.EqualTo(2));
            Assert.Throws<ArgumentException>(() => CombatSoundRules.Decode(File(44100, 1, 100), out _, out _));
            Assert.Throws<ArgumentException>(() => CombatSoundRules.Decode(File(48000, 2, 100), out _, out _), "half a frame");
            Assert.Throws<ArgumentException>(() => CombatSoundRules.Decode(File(48000, 1, 0, 0), out _, out _), "silent");
            Assert.Throws<ArgumentException>(() => CombatSoundRules.Decode(new byte[] { 1, 2, 3 }, out _, out _));
            Assert.Throws<ArgumentException>(() => CombatSoundRules.Decode(null, out _, out _));
        }

        [Test] public void RapidFireAlternatesSidesAndNeverRepeatsAPairExactly()
        {
            for (int shot = 0; shot < 64; shot++)
            {
                Assert.That(CombatSoundRules.LaserTake(shot), Is.Not.EqualTo(CombatSoundRules.LaserTake(shot + 1)));
                float pitch = CombatSoundRules.LaserPitch(shot);
                Assert.That(pitch, Is.InRange(.96f, 1.04f));
                if (shot % 2 == 0) Assert.That(CombatSoundRules.LaserPitch(shot + 2), Is.Not.EqualTo(pitch), "next pair differs");
            }
        }

        [Test] public void WarningsQuickenAsDangerGrows()
        {
            float last = float.MaxValue, lastTick = float.MaxValue;
            for (int i = 0; i <= 20; i++)
            {
                float warning = CombatSoundRules.MissileWarningInterval(i / 20f), tick = CombatSoundRules.SwarmTickInterval(i / 20f);
                Assert.That(warning, Is.LessThanOrEqualTo(last)); Assert.That(tick, Is.LessThan(lastTick));
                Assert.That(warning, Is.GreaterThanOrEqualTo(.15f), "never a solid tone");
                last = warning; lastTick = tick;
            }
            Assert.That(CombatSoundRules.MissileWarningInterval(float.NaN), Is.EqualTo(CombatSoundRules.MissileWarningInterval(0)));
        }

        [Test] public void TheShieldHumFollowsStrengthAndStopsWhenDown()
        {
            Assert.That(CombatSoundRules.ShieldHumLevel(0), Is.Zero);
            Assert.That(CombatSoundRules.ShieldHumLevel(-1), Is.Zero);
            Assert.That(CombatSoundRules.ShieldHumLevel(.01f), Is.GreaterThan(.15f), "a weak shield is still heard");
            Assert.That(CombatSoundRules.ShieldHumLevel(1), Is.GreaterThan(CombatSoundRules.ShieldHumLevel(.5f)));
            Assert.That(CombatSoundRules.ShieldHumPitch(1), Is.GreaterThan(CombatSoundRules.ShieldHumPitch(0)));
            Assert.That(CombatSoundRules.FlyerThrustLevel(1), Is.GreaterThan(CombatSoundRules.FlyerThrustLevel(0)));
        }

        [Test] public void TheWholeSetStaysUnderItsShareOfTheOutput()
        {
            foreach (bool warning in new[] { false, true })
                for (float sum = 0; sum <= 12; sum += .25f)
                {
                    float bus = CombatSoundRules.BusScale(sum, warning);
                    Assert.That(sum * bus * CombatSoundRules.PreparedPeak, Is.LessThanOrEqualTo(CombatSoundRules.BusPeak + 1e-5f));
                    Assert.That(bus, Is.GreaterThan(0));
                }
            Assert.That(CombatSoundRules.BusScale(1, true), Is.LessThan(CombatSoundRules.BusScale(1, false)), "a warning ducks the set");
        }
    }
}
