using System;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// SD-185 (Paul, December 28: "Add rumble"). Controller rumble for a PlayStation pad over USB, as two motor
    /// speeds: low (the heavy motor) and high (the light, buzzy one). Short pulses for events, a steady level for
    /// things that last (boost, the breath beam, a missile alarm), a strength setting (full, half, off), and silence
    /// whenever the game is paused or the pad isn't the controller in use. Pure rules; the encounter sends the result
    /// to the pad only when it changes, and always stops the motors when it pauses, loses focus or unloads.
    /// </summary>
    public sealed class RumbleState
    {
        public enum Strength { Full, Half, Off }
        public enum Cue { LaserShot, MissileLaunch, Roll, PerfectRoll, HitTaken, Collision, NearExplosion, Kill, Deploy, Aboard, Disabled, TetherCatch }

        /// <summary>Low motor, high motor, seconds. Laser shots are a tick you feel in the fingers, not the palms.</summary>
        public static (float low, float high, float seconds) Shape(Cue cue)
        {
            switch (cue)
            {
                case Cue.LaserShot: return (0f, .28f, .05f);
                case Cue.MissileLaunch: return (.30f, .20f, .14f);
                case Cue.Roll: return (.12f, .10f, .10f);
                case Cue.PerfectRoll: return (.45f, .35f, .16f);
                case Cue.HitTaken: return (.55f, .35f, .18f);
                case Cue.Collision: return (.85f, .60f, .32f);
                case Cue.NearExplosion: return (.40f, .25f, .22f);
                case Cue.Kill: return (.35f, .30f, .20f);
                case Cue.TetherCatch: return (.7f, .39f, .18f);
                case Cue.Deploy: return (.35f, .15f, .25f);
                case Cue.Aboard: return (.25f, .25f, .15f);
                case Cue.Disabled: return (1f, 1f, .60f);
                default: return (0, 0, 0);
            }
        }

        const int Slots = 8;
        readonly float[] low = new float[Slots], high = new float[Slots], left = new float[Slots], total = new float[Slots];
        float holdLow, holdHigh, alarmClock;
        bool alarm;

        public Strength Setting { get; set; } = Strength.Full;
        public float Low { get; private set; }
        public float High { get; private set; }
        public bool Silent => Low <= 0 && High <= 0;

        public void Pulse(Cue cue, float scale = 1)
        {
            var (l, h, s) = Shape(cue);
            if (!(scale > 0) || s <= 0) return;
            scale = Math.Min(1, scale);
            int slot = 0; float least = float.MaxValue;
            for (int i = 0; i < Slots; i++) { if (left[i] <= 0) { slot = i; break; } if (left[i] < least) { least = left[i]; slot = i; } }
            low[slot] = l * scale; high[slot] = h * scale; left[slot] = total[slot] = s;
        }

        /// <summary>Steady levels this frame: boost, the breath beam. Zero when nothing lasts.</summary>
        public void Hold(float lowLevel, float highLevel) { holdLow = Clamp(lowLevel); holdHigh = Clamp(highLevel); }

        /// <summary>A missile locked on: a double tap every 0.6 s until it clears.</summary>
        public void Alarm(bool on) { if (on && !alarm) alarmClock = 0; alarm = on; }

        /// <summary>Advance and return the motor speeds. Paused or not using the pad: everything stops and is forgotten.</summary>
        public void Tick(float dt, bool silent)
        {
            if (!(dt >= 0) || float.IsInfinity(dt)) dt = 0;
            if (silent || Setting == Strength.Off) { Clear(); return; }
            float l = holdLow, h = holdHigh;
            for (int i = 0; i < Slots; i++)
            {
                if (left[i] <= 0) continue;
                // Full for the first 60%, then a straight fade, so pulses end cleanly instead of stopping dead.
                float t = left[i] / total[i], envelope = t > .4f ? 1 : t / .4f;
                l = Math.Max(l, low[i] * envelope); h = Math.Max(h, high[i] * envelope);
                left[i] -= dt;
            }
            if (alarm)
            {
                float phase = alarmClock % .6f;
                if (phase < .06f || (phase >= .12f && phase < .18f)) h = Math.Max(h, .35f);
                alarmClock += dt;
            }
            float scale = Setting == Strength.Half ? .5f : 1;
            Low = Clamp(l) * scale; High = Clamp(h) * scale;
        }

        public void Clear()
        {
            Array.Clear(left, 0, Slots); holdLow = holdHigh = 0; alarm = false; alarmClock = 0; Low = High = 0;
        }

        public static Strength Next(Strength s) => s == Strength.Full ? Strength.Half : s == Strength.Half ? Strength.Off : Strength.Full;
        static float Clamp(float v) => float.IsNaN(v) ? 0 : Math.Max(0, Math.Min(1, v));
    }
}
