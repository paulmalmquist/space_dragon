using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Voices, music and every other sound, from one packed file. Spoken lines
    /// carry the mouth shapes that go with them.
    /// </summary>
    internal sealed class StoryVoice
    {
        public static readonly string[] Shapes = { "PP", "FF", "TH", "DD", "KK", "CH", "SS", "NN", "RR", "aa", "E", "I", "O", "U" };

        public sealed class Take
        {
            public string name;
            public int rate, channels, samples, at, mouthAt, mouths;
            public AudioClip clip;
            public float[] decoded;
            public float Seconds => samples / (float)rate;
        }

        private sealed class Layer { public Track track; public AudioSource source; public float goal, now, speed, level; public string name; }

        private readonly byte[] pack;
        private readonly Dictionary<string, Take> takes = new Dictionary<string, Take>();
        private readonly List<AudioSource> pool = new List<AudioSource>();
        private readonly Dictionary<string, Layer> layers = new Dictionary<string, Layer>();
        private readonly GameObject home;
        public float Duck = 1;
        public bool Mute; // Offline capture skips playback entirely.
        private bool silenced;

        public void ToggleSound()
        {
            // Keep every clip in sync, including dialogue already under way.
            silenced = !silenced;
            foreach (var source in pool) source.mute = silenced;
            foreach (var layer in layers.Values) if (layer.source != null) layer.source.mute = silenced;
        }

        private double clock;
        public StreamWriter Log;           // for filming: what sounded, and when

        public void Release()
        {
            Log?.Dispose();
            foreach (var take in takes.Values)
                if (take.clip != null) UnityEngine.Object.Destroy(take.clip);
        }

        private static readonly int[] Steps = { 7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,66,73,80,88,97,107,118,130,143,157,173,190,209,230,253,279,307,337,371,408,449,494,544,598,658,724,796,876,963,1060,1166,1282,1411,1552,1707,1878,2066,2272,2499,2749,3024,3327,3660,4026,4428,4871,5358,5894,6484,7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,18500,20350,22385,24623,27086,29794,32767 };
        private static readonly int[] Moves = { -1, -1, -1, -1, 2, 4, 6, 8 };

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        private static bool Recording => OfflineFilm.Requested("first-contact");
#else
        private static bool Recording => false;
#endif

        public StoryVoice(Transform stage)
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            if (Recording) OfflineFilm.MixStory = Mix;
#endif
            home = new GameObject("Story.sound");
            home.transform.SetParent(stage, false);
            pack = StoryFiles.Bytes("sounds.snd");
            int at = 4;
            int Int() { int v = BitConverter.ToInt32(pack, at); at += 4; return v; }
            int count = Int();
            for (int i = 0; i < count; i++)
            {
                int length = pack[at++];
                var take = new Take { name = System.Text.Encoding.ASCII.GetString(pack, at, length) };
                at += length;
                take.rate = Int(); take.channels = pack[at++]; take.samples = Int(); take.at = at;
                at += (take.samples + 1) / 2 * take.channels;
                take.mouths = Int(); take.mouthAt = at; at += take.mouths * Shapes.Length;
                takes[take.name] = take;
            }
        }

        public Take this[string name] => takes.TryGetValue(name, out var take) ? take : null;
        public float Length(string name) => takes.TryGetValue(name, out var take) ? take.Seconds : 1.4f;

        // Pure ADPCM expansion. AudioClip creation and upload stay on the main thread.
        private float[] Decode(Take take)
        {
            var sound = new float[take.samples * take.channels];
            for (int c = 0; c < take.channels; c++)
            {
                int from = take.at + (take.samples + 1) / 2 * c, value = 0, k = 0;
                for (int i = 0; i < take.samples; i++)
                {
                    int code = (i & 1) == 0 ? pack[from + (i >> 1)] & 15 : pack[from + (i >> 1)] >> 4;
                    int step = Steps[k], move = step >> 3;
                    if ((code & 4) != 0) move += step;
                    if ((code & 2) != 0) move += step >> 1;
                    if ((code & 1) != 0) move += step >> 2;
                    value = Mathf.Clamp(value + ((code & 8) != 0 ? -move : move), -32768, 32767);
                    k = Mathf.Clamp(k + Moves[code & 7], 0, 88);
                    sound[i * take.channels + c] = value / 32768f;
                }
            }
            return sound;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Long loops can take several frames to decode. Work on one at a time
        // while the title is loading, keeping just one extra PCM buffer alive.
        public System.Collections.IEnumerator PrepareLongTakes()
        {
            foreach (var take in takes.Values)
            {
                if (take.Seconds < 4 || take.clip != null || take.decoded != null) continue;
                var job = System.Threading.Tasks.Task.Run(() => Decode(take));
                while (!job.IsCompleted) yield return null;
                Upload(take, job.GetAwaiter().GetResult());
                yield return null;
            }
        }
#endif

        private AudioClip Clip(Take take)
        {
            if (take.clip != null || take.decoded != null) return take.clip;
            return Upload(take, Decode(take));
        }

        private static AudioClip Upload(Take take, float[] sound)
        {
            if (Recording) { take.decoded = sound; return null; }
            take.clip = AudioClip.Create(take.name, take.samples, take.channels, take.rate, false);
            if (take.clip != null) take.clip.SetData(sound, 0);
            return take.clip;
        }

        /// <summary>Decode ahead of time, so nothing hitches when it's needed.</summary>
        public void Ready(string name) { var take = this[name]; if (take != null) Clip(take); }
        public IEnumerable<string> Names => takes.Keys;

        public void Play(string name, float volume = 1, float pitch = 1, float pan = 0)
        {
            var take = this[name];
            if (take == null) { Debug.LogWarning("No sound called " + name); return; }
            Log?.WriteLine(FormattableString.Invariant($"{clock:F3} play {name} {volume:F3} {pitch:F3} {pan:F2}"));
            if (Mute) return;
            if (Recording)
            {
                Clip(take);
                tracks.Add(new Track { take = take, gain = volume, pitch = pitch, pan = pan });
                return;
            }
            AudioSource free = null;
            foreach (var source in pool) if (!source.isPlaying) { free = source; break; }
            if (free == null)
            {
                free = home.AddComponent<AudioSource>();
                free.playOnAwake = false; free.spatialBlend = 0;
                pool.Add(free);
            }
            free.clip = Clip(take); free.volume = volume; free.pitch = pitch; free.panStereo = pan; free.loop = false;
            free.mute = silenced;
            free.Play();
        }

        /// <summary>A sound that keeps going, such as music or crickets, and slides to a new level.</summary>
        public void Hold(string name, float volume, float seconds = 1.5f, float pitch = 1, bool loop = true)
        {
            if (this[name] == null) { Debug.LogWarning("No sound called " + name); return; }
            if (!layers.TryGetValue(name, out var layer))
            {
                if (volume <= 0) return;
                layer = new Layer { name = name };
                if (Recording)
                {
                    Clip(this[name]);
                    layer.track = new Track { take = this[name], loop = loop };
                    tracks.Add(layer.track);
                }
                else
                {
                    layer.source = home.AddComponent<AudioSource>();
                    layer.source.playOnAwake = false; layer.source.spatialBlend = 0; layer.source.volume = 0;
                    layer.source.clip = Clip(this[name]); layer.source.loop = loop; layer.source.pitch = pitch;
                    layer.source.mute = silenced;
                    if (!Mute) layer.source.Play();
                }
                layers[name] = layer;
            }
            Log?.WriteLine(FormattableString.Invariant($"{clock:F3} hold {name} {volume:F3} {seconds:F3} {pitch:F3} {(loop ? 1 : 0)}"));
            layer.goal = volume; layer.speed = Mathf.Abs(volume - layer.now) / Mathf.Max(seconds, .01f);
            if (layer.track != null) layer.track.pitch = pitch;
            else layer.source.pitch = pitch;
        }

        public void Hush(float seconds = 1) { foreach (string name in new List<string>(layers.Keys)) Hold(name, 0, seconds); }

        public void Tick(float seconds)
        {
            clock += seconds;
            List<string> done = null;
            foreach (var pair in layers)
            {
                var layer = pair.Value;
                layer.now = Mathf.MoveTowards(layer.now, layer.goal, layer.speed * seconds);
                bool music = pair.Key.StartsWith("m_");
                float gain = layer.now * (music ? Duck : 1);
                if (layer.track != null) layer.track.gain = gain;
                else if (layer.source != null) layer.source.volume = gain;
                if (layer.now <= 0 && layer.goal <= 0) (done = done ?? new List<string>()).Add(pair.Key);
            }
            if (done != null) foreach (string name in done)
            {
                if (layers[name].track != null) tracks.Remove(layers[name].track);
                else UnityEngine.Object.Destroy(layers[name].source);
                layers.Remove(name);
            }
        }

        // The same takes, cues, pitch, fades and dialogue ducking as the live
        // sources. Render 800 stereo sample pairs per step, independent of the
        // audio device clock (hosted runners can have no output device at all).
        private sealed class Track
        {
            public Take take;
            public bool loop;
            public double cursor;
            public float pitch, gain, pan;
        }
        private readonly List<Track> tracks = new List<Track>();
        private void Mix(float[] buffer)
        {
            for (int n = tracks.Count - 1; n >= 0; --n)
            {
                Track t = tracks[n];
                Take sample = t.take;
                double increment = sample.rate * (double)t.pitch / 48000;
                float left = t.gain * Mathf.Clamp01(1 - t.pan), right = t.gain * Mathf.Clamp01(1 + t.pan);
                for (int i = 0; i < buffer.Length; i += 2)
                {
                    if (t.cursor >= sample.samples)
                    {
                        if (!t.loop) { tracks.RemoveAt(n); break; }
                        t.cursor -= sample.samples;
                    }
                    int index = (int)t.cursor;
                    float f = (float)(t.cursor - index);
                    int a = index * sample.channels;
                    int b = index + 1 < sample.samples ? a + sample.channels : t.loop ? 0 : a;
                    buffer[i] += left * Mathf.Lerp(sample.decoded[a], sample.decoded[b], f);
                    if (sample.channels > 1) { a++; b++; }
                    buffer[i + 1] += right * Mathf.Lerp(sample.decoded[a], sample.decoded[b], f);
                    t.cursor += increment;
                }
            }
        }

        public void Pause(bool on) { AudioListener.pause = on; }

        private readonly float[] lips = new float[14];
        public float[] Mouth(string name, float time)
        {
            var take = this[name];
            if (take == null || take.mouths == 0) return null;
            float f = Mathf.Max(0, time * 60);
            int a = (int)f, b = a + 1;
            if (a >= take.mouths) return null;
            b = Mathf.Min(b, take.mouths - 1);
            for (int i = 0; i < 14; i++)
                lips[i] = Mathf.Lerp(pack[take.mouthAt + a * 14 + i], pack[take.mouthAt + b * 14 + i], f - a) / 255f;
            return lips;
        }
    }
}
