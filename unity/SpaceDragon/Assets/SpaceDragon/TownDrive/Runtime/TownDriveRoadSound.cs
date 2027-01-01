using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Bind the existing sound events and controls to the selected film or player output.
using AudioSource = SpaceDragon.FilmVoice;
using AudioClip = SpaceDragon.FilmSample;
#endif

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Road mix driven by displayed vehicle positions. No second traffic
    /// simulation or audio-thread callbacks. The clip and source counts are fixed.</summary>
    internal sealed class TownDriveRoadSound : IDisposable
    {
        private const int Rate = 22050, Passers = 4;
        private const float Range = 48;
        private enum Layer { Motor, Tires, Air, Passing }
        private static readonly string[] RecordedLoops = { "motor-loop", "tires-loop", "air-loop", "passing-loop" };
        private readonly AudioClip[] clips = new AudioClip[4];
        private readonly AudioSource[] sources = new AudioSource[3 + Passers];
        private readonly Transform listener;
        private readonly Candidate[] nearest = new Candidate[Passers];
        private readonly string[] bound = new string[Passers];
        private readonly float[] distance = new float[Passers];
#if !UNITY_WEBGL
        private readonly AudioLowPassFilter[] filters = new AudioLowPassFilter[Passers];
#endif
        private bool paused, disposed, onRoad, resetPending;
        private float previousSpeed, load, enclosure;
        private struct Candidate
        {
            public DriveTrafficSnapshot vehicle;
            public float gain, rank, range;
        }

        public TownDriveRoadSound(Transform host, Transform listener)
        {
            this.listener = listener;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (OfflineFilm.GameMix) OfflineFilm.Ear = listener;
#endif
            try
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    // A recorded loop from Resources/TownDriveSound when there is one (SD-187).
                    var recorded = TownDriveRecordings.Load(RecordedLoops[i]);
                    var samples = recorded ?? Bake((Layer)i);
                    var clip = clips[i] = AudioClip.Create("Road." + (Layer)i, samples.Length, 1, recorded != null ? TownDriveRecordings.Rate : Rate, false);
                    if (clip == null || !clip.SetData(samples, 0)) throw new NotSupportedException("PCM unavailable");
                }
                for (int i = 0; i < sources.Length; i++)
                {
                    bool moving = i >= 3;
                    var node = new GameObject(moving ? "Road · passing vehicle " + (i - 2) : "Road · " + (Layer)i);
                    node.transform.SetParent(moving ? host : listener, false);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    var source = sources[i] = new FilmVoice(node);
#else
                    var source = sources[i] = node.AddComponent<AudioSource>();
#endif
                    source.playOnAwake = false;
                    source.clip = clips[moving ? (int)Layer.Passing : i];
                    source.loop = true;
                    source.volume = 0;
                    source.dopplerLevel = 0;
                    if (!moving) continue;
                    source.spatialBlend = 1;
                    source.spread = 38;
                    // The rolloff below is shared with voice selection. Do not
                    // attenuate a second time inside the audible radius.
                    source.rolloffMode = AudioRolloffMode.Linear;
                    source.minDistance = Range;
                    source.maxDistance = Range + 2;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    if (!OfflineFilm.GameMix) filters[i - 3] = node.AddComponent<AudioLowPassFilter>();
#elif !UNITY_WEBGL
                    filters[i - 3] = node.AddComponent<AudioLowPassFilter>();
#endif
                }
            }
            catch (Exception e) when (e is UnityException || e is NotSupportedException)
            {
                Dispose();
                Debug.LogWarning("Road audio unavailable. " + e.Message);
            }
            catch { Dispose(); throw; }
        }

        private static float[] Bake(Layer kind)
        {
            // Generate a little extra noise. Crossfade the end into the
            // beginning of the loop so the tyres never pulse at a seam.
            const int overlap = Rate / 8;
            int length = Rate * (kind == Layer.Motor ? 2 : 4);
            var pcm = new float[length];
            var random = new System.Random(431 + 137 * (int)kind);
            double slow = 0, low = 0, mid = 0, edge = 0;
            for (int i = 0; i < length + overlap; i++)
            {
                double t = i / (double)Rate, a = Math.PI * 2 * t;
                double white = random.NextDouble() * 2 - 1;
                slow += .012 * (white - slow);
                low += .053 * (white - low);
                mid += .21 * (white - mid);
                edge += .65 * (white - edge);
                double sample;
                switch (kind)
                {
                    case Layer.Motor:
                        // At idle the crank turns 12 times per second and the
                        // six cylinders give three firing pulses per turn.
                        double phase = 36 * a + .09 * Math.Sin(a * 1.5);
                        sample = .115 * Math.Sin(phase) + .126 * Math.Sin(2 * phase)
                            + .063 * Math.Sin(3 * phase) + .027 * Math.Sin(phase * 4.5)
                            + .18 * (low - slow);
                        break;
                    case Layer.Tires:
                        sample = (low - slow + .36 * (mid - low) + .072 * (edge - mid))
                            * (.89 + .07 * Math.Sin(2.75 * a) + .035 * Math.Sin(8 * a));
                        break;
                    case Layer.Air:
                        sample = (.94 * (low - slow) + .18 * (mid - low))
                            * (.86 + .12 * Math.Sin(.5 * a) + .05 * Math.Sin(1.25 * a));
                        break;
                    default:
                        sample = .53 * (low - slow) + .47 * (mid - low) + .19 * (edge - mid)
                            + .036 * Math.Sin(a * 94) + .019 * Math.Sin(a * 141);
                        break;
                }
                if (i < length) pcm[i] = (float)sample;
                else
                {
                    int j = i - length;
                    double mix = j / (double)overlap;
                    pcm[j] = (float)(sample * (1 - mix) + pcm[j] * mix);
                }
            }
            return pcm;
        }

        private void Motor(DriveDeparture walk, float speed, bool cabin, float dt, bool reset)
        {
            bool running = walk == null || !walk.OnFoot || walk.SeatTime >= 2.45;
            if (!running)
            {
                for (int i = 0; i < 3; i++)
                    if (sources[i].isPlaying) { sources[i].Stop(); sources[i].volume = 0; }
                load = previousSpeed = 0;
                return;
            }
            float v = Mathf.Abs(speed);
            float demand = reset ? 0 : Mathf.Clamp((v - previousSpeed) / (dt * 3), -1, 1);
            previousSpeed = v;
            load = reset ? 0 : Mathf.Lerp(load, demand, 1 - Mathf.Exp(-dt * 5));
            float power = Mathf.Max(0, load), braking = Mathf.Max(0, -load);
            float wheel = Mathf.Clamp01(v / 24);
            // Downward note on an upshift. The hiss of the tyres continues
            // at road speed, independent of the engine note.
            float ratio = speed < 0 ? 122 : v < 6 ? 146 : v < 12 ? 89 : v < 19 ? 63 : v < 26 ? 46 : 35;
            float rpm = 720 + v * ratio + 310 * power;
            float smoothing = 1 - Mathf.Exp(-dt * 8);
            Mix(sources[0], (.064f + .072f * power + .035f * wheel) * (cabin ? .82f : 1),
                Mathf.Min(2.95f, rpm / 720), smoothing);
            Mix(sources[1], Mathf.Pow(wheel, .78f) * (.23f + braking * .065f) * (cabin ? .58f : 1),
                .68f + wheel * .64f, smoothing);
            Mix(sources[2], wheel * wheel * (cabin ? .112f : .23f), .83f + wheel * .35f, smoothing);
        }

        private static void Mix(AudioSource voice, float gain, float pitch, float smoothing)
        {
            if (gain <= 0 && voice.volume < .0005f)
            {
                if (voice.isPlaying) voice.Stop();
                voice.volume = 0;
                return;
            }
            if (!voice.isPlaying) { voice.pitch = pitch; voice.Play(); }
            voice.pitch = Mathf.Lerp(voice.pitch, pitch, smoothing);
            voice.volume = Mathf.Lerp(voice.volume, gain, smoothing);
        }

        private void Select(IReadOnlyList<DriveTrafficSnapshot> traffic)
        {
            Array.Clear(nearest, 0, nearest.Length);
            Vector3 ear = listener.position;
            for (int i = 0; i < traffic.Count; i++)
            {
                var car = traffic[i];
                if (car.speed < .45 || string.IsNullOrEmpty(car.id)) continue;
                float dx = (float)car.x - ear.x, dz = (float)car.z - ear.z;
                float square = dx * dx + dz * dz;
                if (!(square < Range * Range)) continue;
                float roll = Mathf.Clamp01((float)car.speed / 15);
                float fade = 1 - square / (Range * Range);
                float gain = (.028f + .186f * roll) * fade * fade / (1 + square / 144);
                // Favour existing voices when two cars are almost equally audible.
                float rank = Array.IndexOf(bound, car.id) >= 0 ? gain * 1.22f : gain;
                int at = Passers;
                while (at > 0 && nearest[at - 1].rank < rank) at--;
                if (at == Passers) continue;
                for (int n = Passers - 1; n > at; n--) nearest[n] = nearest[n - 1];
                nearest[at] = new Candidate { vehicle = car, rank = rank, gain = gain, range = Mathf.Sqrt(square) };
            }
        }

        private void Passing(float dt, bool reset)
        {
            // A car keeps its speaker through the pass, even if it changes rank.
            // Fade departing voices before reusing them at another world position.
            for (int k = 0; k < Passers; k++)
            {
                if (bound[k] == null) continue;
                int n = 0;
                while (n < Passers && nearest[n].vehicle.id != bound[k]) n++;
                if (n < Passers) continue;
                var old = sources[3 + k];
                old.volume *= Mathf.Exp(-27 * dt);
                if (old.volume > .001f) continue;
                old.volume = 0; old.Stop(); bound[k] = null;
            }
            for (int n = 0; n < Passers && nearest[n].rank > 0; n++)
            {
                var candidate = nearest[n];
                var car = candidate.vehicle;
                int k = Array.IndexOf(bound, car.id);
                bool fresh = k < 0;
                if (fresh) k = Array.IndexOf(bound, null);
                if (k < 0) continue;
                bound[k] = car.id;
                var voice = sources[k + 3];
                voice.transform.position = new Vector3((float)car.x, .53f, (float)car.z);
                // Use relative range, not rigidbody velocity. This also tracks
                // the ear while walking and ignores camera cuts.
                float radial = reset || fresh ? 0 : Mathf.Clamp((candidate.range - distance[k]) / dt, -34, 34);
                distance[k] = candidate.range;
                float tone = car.kind == "van" ? .83f : car.kind == "suv" ? .92f : 1;
                float pitch = tone * (.82f + Mathf.Min(.46f, (float)car.speed * .024f)) * 343 / (343 + radial);
                float level = candidate.gain * (1 - .63f * enclosure);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (OfflineFilm.GameMix) voice.LowPass = Mathf.Lerp(7400, 1100, enclosure);
                else filters[k].cutoffFrequency = Mathf.Lerp(7400, 1100, enclosure);
#elif !UNITY_WEBGL
                filters[k].cutoffFrequency = Mathf.Lerp(7400, 1100, enclosure);
#endif
                Mix(voice, level, pitch, 1 - Mathf.Exp(-17 * dt));
            }
        }

        public void Tick(IReadOnlyList<DriveTrafficSnapshot> traffic, DriveDeparture walk, double speed,
            bool cabin, bool stop, bool inStore, float dt, bool snap = false)
        {
            if (disposed) return;
            if (inStore)
            {
                if (onRoad)
                {
                    foreach (var source in sources) { source.Stop(); source.volume = 0; }
                    Array.Clear(bound, 0, Passers);
                    onRoad = paused = false;
                }
                return;
            }
            if (paused != stop)
            {
                foreach (var source in sources) { if (stop) source.Pause(); else source.UnPause(); }
                paused = stop;
            }
            // Camera and checkpoint changes are often rendered with dt = 0.
            // Drop the pre-cut velocity on the next actual simulation frame.
            resetPending |= snap || stop;
            if (stop || dt <= 0) return;
            dt = Mathf.Clamp(dt, .001f, .1f);
            bool reset = resetPending || !onRoad;
            resetPending = false;
            onRoad = true;
            float closed = cabin ? 1 - (float)(walk?.DriverDoor ?? 0) : 0;
            if (walk != null && walk.Distance < DriveDeparture.Threshold)
                closed = 1 - .68f * (float)walk.Door;
            enclosure = reset ? closed : Mathf.Lerp(enclosure, closed, 1 - Mathf.Exp(-dt * 8));
            Motor(walk, (float)speed, cabin, dt, reset);
            Select(traffic);
            Passing(dt, reset);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var voice in sources) if (voice != null) Object.Destroy(voice.gameObject);
            foreach (var clip in clips) if (clip != null) Object.Destroy(clip);
        }
    }
}
