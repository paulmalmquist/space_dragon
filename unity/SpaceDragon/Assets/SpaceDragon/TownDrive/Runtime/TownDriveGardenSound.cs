using System;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Bind the existing sound events and controls to the selected film or player output.
using AudioSource = SpaceDragon.FilmVoice;
using AudioClip = SpaceDragon.FilmSample;
#endif

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Local effects for a single garden visit. The marker and the
    /// walk belong to DriveGarden. No generated clip stores gameplay state.</summary>
    internal sealed class TownDriveGardenSound : IDisposable
    {
        private enum Cue { Breeze, Fan, Gravel, Concrete, Cart, Signal, Recovery, Latch, Motor, Door, Count }
        private const int Rate = 22050;
        private const double Tau = 2 * Math.PI;
        private readonly AudioSource[] sources = new AudioSource[(int)Cue.Count];
        private readonly AudioClip[] sounds = new AudioClip[(int)Cue.Count];
        private readonly Transform listener;
        private bool active, muted, recovered, passedCart, disposed;
        private int step;
        private double lastArrival;
        private float untilPing, stillSeconds;

        public TownDriveGardenSound(Transform listener, Transform gardenOrigin = null)
        {
            this.listener = listener;
            var piece = new Vector3((float)DriveGarden.FragmentX, (float)DriveGarden.FragmentY,
                (float)DriveGarden.FragmentZ);
            try
            {
                // Wind, cabin vibration and return latch travel with the listener. All
                // directional sources stay in world space as the player looks.
                Speaker(Cue.Breeze, listener, Vector3.zero, 0);
                Speaker(Cue.Latch, listener, Vector3.zero, 0);
                Speaker(Cue.Motor, listener, Vector3.zero, 0);
                Speaker(Cue.Door, gardenOrigin, new Vector3(2.46f, 1, -16.1f), 12);
                Speaker(Cue.Fan, gardenOrigin, new Vector3(-4.5f, 4.5f, 29.5f), 26);
                Speaker(Cue.Cart, gardenOrigin, new Vector3(-2.8f, .8f, 18.4f), 12);
                Speaker(Cue.Gravel, gardenOrigin, Vector3.zero, 6);
                Speaker(Cue.Concrete, gardenOrigin, Vector3.zero, 6);
                Speaker(Cue.Signal, gardenOrigin, piece, 58);
                Speaker(Cue.Recovery, gardenOrigin, piece, 18);
            }
            catch (Exception e) when (e is UnityException || e is NotSupportedException)
            {
                // A disabled audio backend must not block the store visit.
                Dispose();
                Debug.LogWarning("Garden audio unavailable. The visual search remains active. " + e.Message);
            }
            catch { Dispose(); throw; }
        }

        private void Speaker(Cue cue, Transform parent, Vector3 offset, float range)
        {
            int index = (int)cue;
            var node = new GameObject("Garden · " + cue);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = offset;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var source = sources[index] = new FilmVoice(node);
#else
            var source = sources[index] = node.AddComponent<AudioSource>();
#endif
            source.playOnAwake = false;
            source.loop = cue == Cue.Breeze || cue == Cue.Fan || cue == Cue.Motor;
            source.dopplerLevel = 0;
            if (range > 0)
            {
                source.spatialBlend = 1;
                source.spread = cue == Cue.Fan ? 90 : 30;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2;
                source.maxDistance = range;
            }

            var samples = Bake(cue);
            var clip = sounds[index] = AudioClip.Create("Garden." + cue, samples.Length, 1, Rate, false);
            if (clip == null || !clip.SetData(samples, 0))
                throw new NotSupportedException("Could not load " + cue);
            source.clip = clip;
        }

        private static double Chime(double t, double hz)
        {
            if (t < 0) return 0;
            double phase = t * hz * Tau;
            return Math.Min(1, t * 105) * Math.Exp(-4.9 * t)
                * (Math.Sin(phase) + .21 * Math.Sin(phase * 2.01) * Math.Exp(-7 * t));
        }

        // Bake short mono buffers once per player. The leaves and ventilation
        // loops overlap their own filter warm-up to avoid a seam at the wrap.
        private static float[] Bake(Cue cue)
        {
            double seconds = cue == Cue.Breeze ? 6 : cue == Cue.Fan ? 2 : cue == Cue.Motor ? 1 : cue == Cue.Recovery ? 1.8 :
                cue == Cue.Signal ? .69 : cue == Cue.Cart ? .51 : .34;
            int length = (int)(Rate * seconds);
            int blend = cue == Cue.Breeze || cue == Cue.Fan || cue == Cue.Motor ? Rate / 8 : 0;
            var pcm = new float[length];
            var random = new System.Random(1079 + (int)cue);
            double rumble = 0, leaves = 0;
            for (int i = -blend; i < length; ++i)
            {
                double t = i / (double)Rate, a = t * Tau;
                double white = random.NextDouble() * 2 - 1;
                rumble += .024 * (white - rumble);
                leaves += .26 * (white - leaves);
                double sample;
                switch (cue)
                {
                    case Cue.Breeze:
                        sample = (1.2 * rumble + .21 * leaves) *
                            (.78 + .17 * Math.Sin(a / 3) + .13 * Math.Sin(a * 5 / 6));
                        break;
                    case Cue.Fan:
                        sample = .13 * Math.Sin(a * 60) + .088 * Math.Sin(a * 119.5)
                            + .06 * Math.Sin(a * 121) + (.58 * rumble + .11 * leaves) * (.86 + .14 * Math.Sin(a * 14));
                        break;
                    case Cue.Motor:
                        sample = .26 * Math.Sin(a * 36) + .146 * Math.Sin(a * 72)
                            + .07 * Math.Sin(a * 108) + .055 * Math.Sin(a * 54) + .19 * rumble;
                        break;
                    case Cue.Gravel:
                    case Cue.Concrete:
                        // A heel transient followed by toe flex and grit.
                        sample = (.37 * Math.Sin(a * (128 - 156 * t)) + 1.6 * rumble) * Math.Exp(-21 * t)
                            + leaves * (cue == Cue.Gravel ? .54 : .21) * Math.Exp(-26 * Math.Abs(t - .079));
                        break;
                    case Cue.Cart:
                        sample = .39 * Chime(t, 1570) + .23 * Chime(t - .067, 2125)
                            + .28 * leaves * Math.Exp(-44 * Math.Abs(t - .054));
                        break;
                    case Cue.Signal:
                        sample = .46 * Chime(t, 392) + .26 * Chime(t - .115, 588);
                        break;
                    case Cue.Recovery:
                        sample = .29 * (Chime(t, 392) + Chime(t - .115, 493.88)
                            + Chime(t - .23, 587.33) + Chime(t - .345, 784));
                        break;
                    default:
                        sample = leaves * Math.Exp(-51 * t)
                            + (.46 * Math.Sin(78 * a) + .41 * leaves) * Math.Exp(-28 * Math.Abs(t - .082));
                        break;
                }
                if (blend == 0)
                    sample *= Math.Min(1, t * 310) * Math.Min(1, (length - 1 - i) * 100.0 / Rate);
                int index = i < 0 ? length + i : i;
                if (i >= length - blend)
                    sample += (pcm[index] - sample) * (i + 1 - (length - blend)) / blend;
                pcm[index] = (float)Math.Max(-1, Math.Min(1, sample));
            }
            return pcm;
        }

        private void Play(Cue cue, float volume, float pitch = 1)
        {
            var source = sources[(int)cue];
            source.volume = volume;
            source.pitch = pitch;
            source.Play();
        }

        // Follow the same simulation clock as the moving door. A paused frame
        // never advances the latch cues, even if the audio device keeps running.
        private void Parking(double t)
        {
            if (lastArrival < 2.32)
            {
                var motor = sources[(int)Cue.Motor];
                motor.pitch = 1 + .44f * Mathf.InverseLerp(2.15f, 0, (float)t);
                motor.volume = .135f * Mathf.InverseLerp(2.32f, 2, (float)t);
                if (t >= 2.32) motor.Stop();
            }
            if (lastArrival < 2.04 && t >= 2.04) Play(Cue.Door, .23f, 1.29f);
            if (lastArrival < 4.1 && t >= 4.1) Play(Cue.Door, .43f, .94f);
            lastArrival = t;
        }

        public void Tick(double z, double distance, double stride, bool collected, bool paused, float dt,
            double arrivalSeconds = double.PositiveInfinity, bool reboarding = false)
        {
            if (disposed) return;
            if (!active)
            {
                if (paused) return;
                active = true;
                recovered = collected;
                passedCart = z >= 15;
                step = (int)stride;
                stillSeconds = 0;
                untilPing = .25f;
                sources[(int)Cue.Latch].Stop();
                lastArrival = arrivalSeconds;
                if (arrivalSeconds < 2.32) Play(Cue.Motor, 0);
                Play(Cue.Breeze, 0);
                Play(Cue.Fan, 0);
            }

            if (paused != muted)
            {
                foreach (var source in sources)
                    if (paused) source.Pause(); else source.UnPause();
                muted = paused;
            }
            if (paused) return;

            if (reboarding)
            {
                if (lastArrival > 4.19 && arrivalSeconds <= 4.19) Play(Cue.Door, .23f, 1.29f);
                if (lastArrival > 2.11 && arrivalSeconds <= 2.11) Play(Cue.Door, .43f, .94f);
                lastArrival = arrivalSeconds;
            }
            else Parking(arrivalSeconds);
            dt = Mathf.Clamp(dt, 0, .1f);
            float inside = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(15, 24, (float)z));
            float open = Mathf.InverseLerp(2.04f, 2.75f, (float)arrivalSeconds);
            var breeze = sources[(int)Cue.Breeze];
            var fan = sources[(int)Cue.Fan];
            breeze.volume = Mathf.MoveTowards(breeze.volume, .045f + .135f * open - .14f * inside, dt * .62f);
            fan.volume = Mathf.MoveTowards(fan.volume, .12f * inside, dt * .38f);
            if (!passedCart && z >= 15)
            {
                passedCart = true;
                Play(Cue.Cart, .12f);
            }

            stillSeconds += dt;
            if ((int)stride != step)
            {
                step = (int)stride;
                stillSeconds = 0;
                float side = (step & 1) == 0 ? 1 : -1;
                var cue = z < -3 ? Cue.Gravel : Cue.Concrete;
                var foot = sources[(int)cue].transform;
                foot.position = listener.position - Vector3.up * 1.52f + listener.right * (.12f * side);
                Play(cue, .24f, 1 + .046f * side);
            }

            if (collected && !recovered)
            {
                recovered = true;
                sources[(int)Cue.Signal].Stop();
                Play(Cue.Recovery, .32f);
            }
            if (recovered || arrivalSeconds < 2.75) return;
            untilPing -= dt;
            if (untilPing <= 0)
            {
                float near = (float)DriveGarden.SignalAt(distance);
                Play(Cue.Signal, .075f + .079f * near, .89f + .23f * near);
                untilPing = (2.44f - 1.6f * near) * (stillSeconds > 8 ? 2 : 1);
            }
        }

        public void Stop()
        {
            if (disposed || !active) return;
            foreach (var source in sources) source.Stop();
            if (!muted) Play(Cue.Latch, .32f);
            active = muted = false;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var source in sources)
                if (source != null) Object.Destroy(source.gameObject);
            foreach (var clip in sounds)
                if (clip != null) Object.Destroy(clip);
        }
    }
}
