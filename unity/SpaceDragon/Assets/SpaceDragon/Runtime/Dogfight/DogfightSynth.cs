using System;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Sample generators for the Dogfight's realistic sound layer (SD-155): a seamless flight
    /// bed, a roll whoosh and soft cockpit chimes in place of square, chip-style beeps.
    /// Plain C# with no engine types, so the shapes are tested outside Unity. Everything is
    /// mono, 48 kHz by default, deterministic for a seed, and peaks at the gain asked for.
    /// </summary>
    public static class DogfightSynth
    {
        public const int Rate = 48000;

        /// <summary>A loop of air rush, low rumble and a faint turbine, crossfaded so it repeats with no click.</summary>
        public static float[] FlightBed(float seconds = 4f, uint seed = 90127, int rate = Rate, float peak = .5f)
        {
            int length = Math.Max(1, (int)Math.Round(seconds * rate)), fade = Math.Min(length / 4, rate / 2);
            var raw = new float[length + fade];
            var noise = new Noise(seed);
            var rush = new Filter(420, .7, rate); var hiss = new Filter(3800, .6, rate);
            double brown = 0, rumble = 0, rumbleCoefficient = OnePole(85, rate), turbine = 0, shimmer = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                double t = i / (double)rate, white = noise.Next();
                brown = brown * .995 + white * .05;
                rumble += (brown - rumble) * rumbleCoefficient;
                double swell = 1 + .12 * Math.Sin(2 * Math.PI * .27 * t) + .06 * Math.Sin(2 * Math.PI * .61 * t + 1.3);
                turbine += 2 * Math.PI * (1180 + 6 * Math.Sin(2 * Math.PI * .4 * t)) / rate;
                shimmer += 2 * Math.PI * 2366.0 / rate;
                raw[i] = (float)(rumble * 2.4 + rush.BandPass(white) * .55 * swell + hiss.BandPass(white) * .08
                    + (Math.Sin(turbine) * .018 + Math.Sin(shimmer) * .007) * swell);
            }
            var loop = new float[length];
            for (int i = 0; i < length; i++) loop[i] = raw[i];
            // Equal-power crossfade of the tail into the head, so the last sample leads into the first.
            for (int i = 0; i < fade; i++)
            {
                double x = (i + .5) / fade;
                loop[i] = (float)(raw[length + i] * Math.Cos(x * Math.PI * .5) + raw[i] * Math.Sin(x * Math.PI * .5));
            }
            return Normalize(loop, peak);
        }

        /// <summary>
        /// Air tearing past the wings through one barrel roll. Loudness and brightness follow the
        /// roll's own speed, so the sound swells in the middle and fades to nothing at both ends.
        /// </summary>
        public static float[] RollWhoosh(float seconds = 1.35f, uint seed = 40433, int rate = Rate, float peak = .5f)
        {
            int length = Math.Max(1, (int)Math.Round(seconds * rate));
            var data = new float[length];
            var noise = new Noise(seed); var band = new Filter(300, .9, rate); var air = new Filter(5200, .5, rate);
            for (int i = 0; i < length; i++)
            {
                double p = i / (double)(length - 1 == 0 ? 1 : length - 1), speed = RollSpeed(p), white = noise.Next();
                band.Tune(260 + 1700 * Math.Pow(speed, 1.6), .9, rate);
                double gain = Math.Pow(speed, 1.3) * Math.Min(1, i / (.004 * rate));
                data[i] = (float)((band.BandPass(white) * .8 + air.BandPass(white) * .12 * speed) * gain);
            }
            return Normalize(data, peak);
        }

        /// <summary>
        /// A soft cockpit chime: rounded partials, a quick bloom and a short room tail. Replaces the
        /// square-gated sine beeps. pulses are evenly spaced strikes across the duration.
        /// </summary>
        public static float[] Chime(float seconds, float fromHz, float toHz, int pulses, float peak, int rate = Rate)
        {
            int length = Math.Max(1, (int)Math.Round(seconds * rate)), tail = rate / 6;
            var data = new float[length + tail];
            pulses = Math.Max(1, pulses);
            double phase = 0, overtone = 0, spacing = seconds / pulses;
            var soften = new Filter(3000, .5, rate);
            for (int i = 0; i < data.Length; i++)
            {
                double t = i / (double)rate, p = Math.Min(1, t / seconds), hz = fromHz + (toHz - fromHz) * p;
                phase += 2 * Math.PI * hz / rate; overtone += 2 * Math.PI * hz * 2.005 / rate;
                double envelope = 0;
                for (int k = 0; k < pulses; k++)
                {
                    double local = t - k * spacing;
                    if (local < 0) continue;
                    envelope += Math.Min(1, local / .006) * Math.Exp(-local / (spacing * .45));
                }
                if (t > seconds) envelope *= Math.Exp(-(t - seconds) / .04);
                double tone = (Math.Sin(phase) * .82 + Math.Sin(overtone) * .12) * envelope;
                data[i] = (float)(tone * .7 + soften.LowPass(tone) * .3);
            }
            AddRoom(data, rate);
            // Fade the last few milliseconds to exact silence.
            int edge = Math.Min(data.Length, rate / 200);
            for (int i = 0; i < edge; i++) data[data.Length - 1 - i] *= i / (float)edge;
            return Normalize(data, peak);
        }

        /// <summary>A short, muffled thump of compressed air for a weapon's body, without a pitched "pew".</summary>
        public static float[] Thump(float seconds, float fromHz, float toHz, uint seed, int rate = Rate, float peak = .5f)
        {
            int length = Math.Max(1, (int)Math.Round(seconds * rate));
            var data = new float[length];
            var noise = new Noise(seed); var body = new Filter(fromHz, 1.4, rate); var crack = new Filter(2400, .6, rate);
            for (int i = 0; i < length; i++)
            {
                double t = i / (double)rate, p = t / seconds, white = noise.Next();
                body.Tune(fromHz + (toHz - fromHz) * p, 1.4, rate);
                double attack = Math.Min(1, t / .0015), release = Math.Min(1, (seconds - t) / .03);
                data[i] = (float)((body.BandPass(white) * Math.Exp(-t * 18) * 1.6 + crack.BandPass(white) * Math.Exp(-t * 90) * .5)
                    * attack * Math.Max(0, release));
            }
            return Normalize(data, peak);
        }

        /// <summary>Normalized speed of FlightState's roll curve: 0 at both ends, steady in the middle.</summary>
        public static double RollSpeed(double progress)
        {
            const double ramp = .2;
            if (progress <= 0 || progress >= 1) return 0;
            if (progress < ramp) return .5 * (1 - Math.Cos(Math.PI * progress / ramp));
            if (progress > 1 - ramp) return RollSpeed(1 - progress);
            return 1;
        }

        static void AddRoom(float[] data, int rate)
        {
            int a = (int)(.023 * rate), b = (int)(.031 * rate), c = (int)(.041 * rate);
            var dry = (float[])data.Clone();
            for (int i = 0; i < data.Length; i++)
            {
                double wet = 0;
                if (i >= a) wet += data[i - a] * .28;
                if (i >= b) wet += data[i - b] * .22;
                if (i >= c) wet += dry[i - c] * .12;
                data[i] = (float)(dry[i] + wet * .5);
            }
        }

        static float[] Normalize(float[] data, float peak)
        {
            float max = 0;
            foreach (var sample in data) if (!float.IsNaN(sample) && !float.IsInfinity(sample)) max = Math.Max(max, Math.Abs(sample));
            float gain = max > 1e-6f ? peak / max : 0;
            for (int i = 0; i < data.Length; i++)
                data[i] = float.IsNaN(data[i]) || float.IsInfinity(data[i]) ? 0 : data[i] * gain;
            return data;
        }

        static double OnePole(double hz, int rate) => 1 - Math.Exp(-2 * Math.PI * hz / rate);

        sealed class Noise
        {
            uint state;
            public Noise(uint seed) { state = seed == 0 ? 1u : seed; }
            public double Next() { state = unchecked(state * 1664525u + 1013904223u); return state / 4294967296.0 * 2 - 1; }
        }

        /// <summary>Chamberlin state-variable filter, stable for the frequencies used here.</summary>
        sealed class Filter
        {
            double f, q, low, band;
            public Filter(double hz, double resonance, int rate) { Tune(hz, resonance, rate); }
            public void Tune(double hz, double resonance, int rate)
            {
                f = 2 * Math.Sin(Math.PI * Math.Min(hz, rate / 6.0) / rate);
                q = 1 / Math.Max(.5, resonance);
            }
            void Step(double input) { low += f * band; double high = input - low - q * band; band += f * high; }
            public double BandPass(double input) { Step(input); return band; }
            public double LowPass(double input) { Step(input); return low; }
        }
    }
}
