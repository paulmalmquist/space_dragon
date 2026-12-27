#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using UnityEngine;

namespace SpaceDragon
{
    /// <summary>The exact clips the two sound engines use. Preserve native clips
    /// for regular playback. The film path keeps the game's baked sample buffers.</summary>
    public sealed class FilmSample
    {
        internal readonly AudioClip Native;
        internal float[] Data;
        public readonly int samples, channels, frequency;
        public readonly string name;

        FilmSample(string name, int samples, int channels, int frequency, AudioClip native)
        {
            this.name = name;
            this.samples = samples;
            this.channels = channels;
            this.frequency = frequency;
            Native = native;
        }

        public static FilmSample Create(string name, int samples, int channels, int frequency, bool stream)
        {
            var clip = OfflineFilm.GameMix ? null : AudioClip.Create(name, samples, channels, frequency, stream);
            if (!OfflineFilm.GameMix && clip == null) return null;
            return new FilmSample(name, samples, channels, frequency, clip);
        }

        public static implicit operator FilmSample(AudioClip clip)
        {
            if (clip == null) return null;
            var sample = new FilmSample(clip.name, clip.samples, clip.channels, clip.frequency, clip);
            if (!OfflineFilm.GameMix) return sample;
            if (OfflineFilm.LoopData.TryGetValue(clip, out var loop)) sample.Data = loop;
            else
            {
                sample.Data = new float[checked(clip.samples * clip.channels)];
                if (!clip.GetData(sample.Data, 0))
                    throw new InvalidOperationException("Cannot read recorded game sound");
            }
            return sample;
        }

        // Destruction of generated clips still releases the ordinary player asset.
        public static implicit operator UnityEngine.Object(FilmSample sample) => sample?.Native;

        public bool SetData(float[] data, int offset)
        {
            if (!OfflineFilm.GameMix) return Native.SetData(data, offset);
            if (offset != 0 || data.Length != samples * channels) throw new ArgumentException("Invalid baked game sound");
            Data = data;
            return true;
        }

        public bool GetData(float[] data, int offset)
        {
            if (!OfflineFilm.GameMix) return Native.GetData(data, offset);
            Array.Copy(Data, offset * channels, data, 0, data.Length);
            return true;
        }
    }

    /// <summary>Only a requested offline game mix owns track cursors. Ordinary
    /// Windows playback forwards to the original AudioSource on the same object.</summary>
    public sealed class FilmVoice
    {
        readonly AudioSource live;
        readonly FilmChannel channel;
        FilmSample sample;
        bool repeat;
        float gain = 1, speed = 1, blend, width, near = 1, far = 500;
        int start;
        public readonly GameObject gameObject;
        public Transform transform => gameObject.transform;
        public bool Audible => channel != null && channel.Audible;
        public float LowPass;

        public FilmVoice(GameObject node)
        {
            gameObject = node;
            if (!OfflineFilm.GameMix) live = node.AddComponent<AudioSource>();
            else
            {
                channel = new FilmChannel();
                OfflineFilm.RenderVoices += Mix;
            }
        }

        public FilmSample clip
        {
            get => sample;
            set { sample = value; if (live != null) live.clip = value?.Native; }
        }
        public bool playOnAwake { set { if (live != null) live.playOnAwake = value; } }
        public int priority { set { if (live != null) live.priority = value; } }
        public float dopplerLevel { set { if (live != null) live.dopplerLevel = value; } }
        public AudioRolloffMode rolloffMode { set { if (live != null) live.rolloffMode = value; } }
        public bool loop { set { if (live != null) live.loop = value; else repeat = value; } }
        public int timeSamples { set { if (live != null) live.timeSamples = value; else start = value; } }
        public float spatialBlend { set { if (live != null) live.spatialBlend = value; else blend = value; } }
        public float spread { set { if (live != null) live.spread = value; else width = value; } }
        public float minDistance { set { if (live != null) live.minDistance = value; else near = value; } }
        public float maxDistance { set { if (live != null) live.maxDistance = value; else far = value; } }
        public float volume
        {
            get => live != null ? live.volume : gain;
            set { if (live != null) live.volume = value; else gain = Mathf.Clamp01(value); }
        }
        public float pitch
        {
            get => live != null ? live.pitch : speed;
            set { if (live != null) live.pitch = value; else speed = value; }
        }
        public bool isPlaying => channel == null ? live != null && live.isPlaying : channel.Playing;

        public void Play()
        {
            if (live != null) { live.Play(); return; }
            channel.Start(new FilmTrack(sample.Data, sample.channels, sample.frequency, repeat, start));
            start = 0;
        }

        public void PlayOneShot(FilmSample cue, float scale)
        {
            if (live != null) { live.PlayOneShot(cue.Native, scale); return; }
            channel.Start(new FilmTrack(cue.Data, cue.channels, cue.frequency, false, 0, scale), true);
        }

        public void Stop()
        {
            if (channel == null) { if (live != null) live.Stop(); return; }
            channel.Stop();
            start = 0;
        }
        public void Pause() { if (live != null) live.Pause(); else channel.Paused = true; }
        public void UnPause() { if (live != null) live.UnPause(); else channel.Paused = false; }

        void Mix(float[] output)
        {
            if (gameObject == null) { OfflineFilm.RenderVoices -= Mix; return; }
            if (!isPlaying || !gameObject.activeInHierarchy) return;
            float level = gain, pan = 0;
            if (blend > 0)
            {
                var ear = OfflineFilm.Ear;
                var delta = transform.position - ear.position;
                // The three Town Drive sound classes all use linear rolloff and
                // supply their own relative-speed pitch. Spread softens the pan.
                level *= 1 - blend * Mathf.InverseLerp(near, far, delta.magnitude);
                pan = Vector3.Dot(ear.right, delta.normalized) * blend * (1 - width / 180);
            }
            channel.Mix(output, speed, level, pan, LowPass);
        }
    }
}
#endif
