using System;

namespace SpaceDragon.Dogfight
{
    /// <summary>Every recorded cue in the Dogfight combat set (SD-187). One file each in
    /// Resources/DogfightCombat, named by <see cref="CombatSoundRules.FileName"/>.</summary>
    public enum CombatCue
    {
        LaserLeft, LaserRight, LaserImpact, ShieldImpact,
        ShieldUp, ShieldHum, ShieldHit, ShieldDown,
        Countermeasure, RepairClick, RepairWrong, RepairDone,
        MissileWarning, FlyerThrust, FlyerDash, SwarmTick,
        CabinTone, HyperspaceSpool, HyperspaceJump,
        LaserOverheat, RepulsorBlast, MissileLock,
        // Cockpit warnings and lock tones, played on DogfightAudio's alarm voice in place of its chimes.
        CockpitCaution, CockpitCritical, CockpitIncoming, CockpitHull, LockTone, LockConfirmed,
        // One arrival per enemy role, in place of the reused flight recordings.
        ArriveFighter, ArriveRacer, ArriveGrappler, ArriveGunship,
        Count
    }

    /// <summary>
    /// The engine-free half of the combat set: the cue file format, which cues loop, and the
    /// numbers that turn game state into a level or a repeat rate. Kept apart from
    /// <see cref="DogfightCombatSound"/> so the rules run in the managed state tests.
    /// </summary>
    public static class CombatSoundRules
    {
        /// <summary>"SDC1": 16-bit little-endian PCM after a 12-byte header (magic, rate, channels, reserved).</summary>
        public const int Magic = 0x31434453;
        public const int HeaderBytes = 12;
        public const int Rate = 48000;
        /// <summary>Prepared cues peak at or below this, like the flight recordings (prepare.py PEAK_LIMIT).</summary>
        public const float PreparedPeak = .5f;

        public static string FileName(CombatCue cue)
        {
            switch (cue)
            {
                case CombatCue.LaserLeft: return "laser-left";
                case CombatCue.LaserRight: return "laser-right";
                case CombatCue.LaserImpact: return "laser-impact";
                case CombatCue.ShieldImpact: return "shield-impact";
                case CombatCue.ShieldUp: return "shield-up";
                case CombatCue.ShieldHum: return "shield-hum-loop";
                case CombatCue.ShieldHit: return "shield-hit";
                case CombatCue.ShieldDown: return "shield-down";
                case CombatCue.Countermeasure: return "countermeasure";
                case CombatCue.RepairClick: return "repair-click";
                case CombatCue.RepairWrong: return "repair-wrong";
                case CombatCue.RepairDone: return "repair-done";
                case CombatCue.MissileWarning: return "missile-warning";
                case CombatCue.FlyerThrust: return "flyer-thrust-loop";
                case CombatCue.FlyerDash: return "flyer-dash";
                case CombatCue.SwarmTick: return "swarm-tick";
                case CombatCue.CabinTone: return "cabin-tone-loop";
                case CombatCue.HyperspaceSpool: return "hyperspace-spool";
                case CombatCue.HyperspaceJump: return "hyperspace-jump";
                case CombatCue.LaserOverheat: return "laser-overheat";
                case CombatCue.RepulsorBlast: return "repulsor-blast";
                case CombatCue.MissileLock: return "missile-lock";
                case CombatCue.CockpitCaution: return "cockpit-caution";
                case CombatCue.CockpitCritical: return "cockpit-critical";
                case CombatCue.CockpitIncoming: return "cockpit-incoming";
                case CombatCue.CockpitHull: return "cockpit-hull";
                case CombatCue.LockTone: return "lock-tone";
                case CombatCue.LockConfirmed: return "lock-confirmed";
                case CombatCue.ArriveFighter: return "arrive-fighter";
                case CombatCue.ArriveRacer: return "arrive-racer";
                case CombatCue.ArriveGrappler: return "arrive-grappler";
                case CombatCue.ArriveGunship: return "arrive-gunship";
                default: throw new ArgumentOutOfRangeException(nameof(cue));
            }
        }

        /// <summary>The cockpit warning cue for an alarm, or Count for none. Each must end before its repeat
        /// (<see cref="DogfightAudio.AlarmInterval"/>): incoming 0.48 s, hull 0.78 s, critical 2.4 s.</summary>
        public static CombatCue AlarmCue(DogfightAlarm alarm) =>
            alarm == DogfightAlarm.Caution ? CombatCue.CockpitCaution : alarm == DogfightAlarm.Critical ? CombatCue.CockpitCritical
            : alarm == DogfightAlarm.Incoming ? CombatCue.CockpitIncoming : alarm == DogfightAlarm.HullEmergency ? CombatCue.CockpitHull
            : CombatCue.Count;

        /// <summary>The arrival cue for an enemy role.</summary>
        public static CombatCue ArrivalCue(EnemyRole role) =>
            role == EnemyRole.Racer ? CombatCue.ArriveRacer : role == EnemyRole.Grappler ? CombatCue.ArriveGrappler
            : role == EnemyRole.Gunship ? CombatCue.ArriveGunship : CombatCue.ArriveFighter;

        public static bool Loops(CombatCue cue) =>
            cue == CombatCue.ShieldHum || cue == CombatCue.FlyerThrust || cue == CombatCue.CabinTone;

        /// <summary>Reads one cue file. Returns interleaved samples in -1..1; throws on anything malformed or silent.</summary>
        public static float[] Decode(byte[] data, out int channels, out int rate)
        {
            if (data == null || data.Length <= HeaderBytes || BitConverter.ToInt32(data, 0) != Magic)
                throw new ArgumentException("Not a combat sound file");
            rate = BitConverter.ToInt32(data, 4);
            channels = BitConverter.ToInt16(data, 8);
            if (rate != Rate || (channels != 1 && channels != 2) || (data.Length - HeaderBytes) % (2 * channels) != 0)
                throw new ArgumentException("Unexpected combat sound layout");
            var samples = new float[(data.Length - HeaderBytes) / 2];
            bool audible = false;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = BitConverter.ToInt16(data, HeaderBytes + 2 * i) / 32768f;
                audible |= samples[i] != 0;
            }
            if (!audible) throw new ArgumentException("Silent combat sound");
            return samples;
        }

        /// <summary>Twin lasers: the left and right takes alternate, and each pair is nudged in pitch
        /// so rapid fire never repeats one sample exactly (no machine-gun effect).</summary>
        public static CombatCue LaserTake(int shot) => (shot & 1) == 0 ? CombatCue.LaserLeft : CombatCue.LaserRight;
        public static float LaserPitch(int shot)
        {
            // A fixed four-step walk, 0.96 to 1.04: varied but never random, so films repeat exactly.
            switch ((shot >> 1) & 3) { case 0: return 1f; case 1: return 1.035f; case 2: return .975f; default: return 1.015f; }
        }

        /// <summary>Seconds between missile warning chirps: slow when the missile is far (closeness 0), fast when close (1).</summary>
        /// <summary>The lock-building tone rises one step per stage (0, 1, 2), then the warning takes over.</summary>
        public static float MissileLockPitch(int step) => step <= 0 ? 1f : step == 1 ? 1.12f : 1.26f;

        public static float MissileWarningInterval(float closeness)
        {
            float c = Clamp01(closeness);
            return Lerp(.62f, .16f, c * c);
        }

        /// <summary>Seconds between swarm clock ticks while a family member is outside: 1 s, quickening to 0.25 s.</summary>
        public static float SwarmTickInterval(float urgency) => Lerp(1f, .25f, Clamp01(urgency));

        /// <summary>The shield hum follows shield strength, but never quite vanishes while the shield is up.</summary>
        public static float ShieldHumLevel(float strength) => strength <= 0 ? 0 : .18f + .32f * Clamp01(strength);
        public static float ShieldHumPitch(float strength) => .9f + .12f * Clamp01(strength);

        /// <summary>The flyer's suit jets: louder and higher with throttle; idle still faintly audible.</summary>
        public static float FlyerThrustLevel(float throttle) => .12f + .4f * Clamp01(throttle);
        public static float FlyerThrustPitch(float throttle) => .92f + .2f * Clamp01(throttle);

        /// <summary>Cabin room tone is heard inside the dragon and fades out in the chase and flyer views.</summary>
        public const float CabinToneLevel = .34f;

        /// <summary>The combat set's share of the output: every one of its voices at its peak, summed, stays
        /// under this, so with DogfightAudio's own bus the game has room before full scale.</summary>
        public const float BusPeak = .45f;

        /// <summary>
        /// One gain for the whole combat set. A cockpit warning ducks it by the same 0.45 as the effects
        /// bus in DogfightAudio.UpdateMix; then everything playing, summed at its peak, is held under <see cref="BusPeak"/>.
        /// </summary>
        public static float BusScale(float summedGains, bool warningPlaying, float master = .8f, float effects = .85f)
        {
            float gain = master * effects * (warningPlaying ? .45f : 1);
            float worst = summedGains * gain * PreparedPeak;
            return worst <= BusPeak ? gain : gain * BusPeak / worst;
        }

        static float Clamp01(float v) => float.IsNaN(v) ? 0 : v < 0 ? 0 : v > 1 ? 1 : v;
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
