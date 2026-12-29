using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Playground
{
    /// <summary>
    /// Recorded cues for Luke's Playground and Luke's Arena (SD-187), in place of the code-made beeps.
    /// Each cue is one or more small PCM files in Resources/PlaygroundSound ("land", "land-2", "land-3"),
    /// in the same "SDC1" layout as the Dogfight combat set: a 12-byte header, then 16-bit PCM.
    /// A cue with no file keeps its code-made sound; -playgroundOldSound keeps them all.
    /// Takes of one cue rotate, so a run of landings never repeats one sample.
    /// </summary>
    public sealed class PlaygroundSounds
    {
        public const string Folder = "PlaygroundSound/";
        const int Magic = 0x31434453, HeaderBytes = 12, Rate = 48000, MaxTakes = 4;
        readonly Dictionary<AudioClip, AudioClip[]> takes = new Dictionary<AudioClip, AudioClip[]>();
        readonly Dictionary<AudioClip, int> next = new Dictionary<AudioClip, int>();
        public int Loaded { get; private set; }

        public static bool TurnedOff
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                try { return Array.IndexOf(Environment.GetCommandLineArgs(), "-playgroundOldSound") >= 0; }
                catch (Exception) { return false; }
#else
                return false;
#endif
            }
        }

        /// <summary>The recorded cue named <paramref name="name"/>, or <paramref name="fallback"/> when there is none.</summary>
        public AudioClip Pick(string name, AudioClip fallback)
        {
            if (TurnedOff) return fallback;
            var found = new List<AudioClip>();
            for (int take = 1; take <= MaxTakes; take++)
            {
                var asset = Resources.Load<TextAsset>(Folder + name + (take == 1 ? "" : "-" + take));
                if (asset == null) break;
                try
                {
                    float[] data = Decode(asset.bytes, out int channels);
                    var clip = AudioClip.Create("Playground." + name + "." + take, data.Length / channels, channels, Rate, false);
                    clip.SetData(data, 0); found.Add(clip);
                }
                catch (ArgumentException error) { Debug.LogWarning("Playground sound " + name + ": " + error.Message); }
                Resources.UnloadAsset(asset);
            }
            if (found.Count == 0) return fallback;
            Loaded += found.Count;
            takes[found[0]] = found.ToArray(); next[found[0]] = 0;
            return found[0];
        }

        /// <summary>The take to play this time: the cue itself, or its next take in turn.</summary>
        public AudioClip Take(AudioClip clip)
        {
            if (clip == null || !takes.TryGetValue(clip, out var all)) return clip;
            int i = next[clip]; next[clip] = (i + 1) % all.Length; return all[i];
        }

        public static float[] Decode(byte[] data, out int channels)
        {
            if (data == null || data.Length <= HeaderBytes || BitConverter.ToInt32(data, 0) != Magic)
                throw new ArgumentException("Not a sound file");
            channels = BitConverter.ToInt16(data, 8);
            if (BitConverter.ToInt32(data, 4) != Rate || (channels != 1 && channels != 2) || (data.Length - HeaderBytes) % (2 * channels) != 0)
                throw new ArgumentException("Unexpected sound layout");
            var samples = new float[(data.Length - HeaderBytes) / 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(data, HeaderBytes + 2 * i) / 32768f;
            return samples;
        }
    }
}
