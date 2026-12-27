using System;
using System.Collections.Generic;

namespace SpaceDragon
{
    /// <summary>One game sound on the 48 kHz picture clock. All positions and
    /// loop offsets count sample frames, not interleaved channel values.</summary>
    public sealed class FilmTrack
    {
        public const int Rate = 48000, Pairs = Rate / 60;
        readonly float[] pcm;
        readonly int channels, length, rate;
        readonly bool loop;
        readonly float level;
        double cursor;
        float lowLeft, lowRight;
        public bool Playing { get; private set; } = true;
        public bool Audible { get; private set; }

        public FilmTrack(float[] data, int channels, int rate, bool loop, int offset = 0, float level = 1)
        {
            if (data == null || data.Length == 0 || (channels != 1 && channels != 2) ||
                data.Length % channels != 0 || rate <= 0 || offset < 0 || offset >= data.Length / channels)
                throw new ArgumentException("Invalid game sound");
            pcm = data;
            this.channels = channels;
            this.rate = rate;
            length = data.Length / channels;
            this.loop = loop;
            this.level = level;
            cursor = offset;
        }

        // The verified AudioOpen and AudioV002 masters are canonical mono
        // and stereo PCM16. A silent driver may give a clip zero samples or
        // a padded Vorbis duration, so read length and format from the WAV.
        public static float[] DecodeRecording(byte[] wav, int channels)
        {
            if (channels != 1 && channels != 2) throw new ArgumentException("Invalid recording layout");
            int stride = channels * 2;
            if (wav == null || wav.Length <= 44 || (wav.Length - 44) % stride != 0 ||
                !BitConverter.IsLittleEndian || BitConverter.ToInt32(wav, 0) != 0x46464952 ||
                BitConverter.ToInt32(wav, 4) != wav.Length - 8 || BitConverter.ToInt32(wav, 8) != 0x45564157 ||
                BitConverter.ToInt32(wav, 12) != 0x20746d66 || BitConverter.ToInt32(wav, 16) != 16 ||
                BitConverter.ToInt16(wav, 20) != 1 || BitConverter.ToInt16(wav, 22) != channels ||
                BitConverter.ToInt32(wav, 24) != Rate || BitConverter.ToInt32(wav, 28) != Rate * stride ||
                BitConverter.ToInt16(wav, 32) != stride || BitConverter.ToInt16(wav, 34) != 16 ||
                BitConverter.ToInt32(wav, 36) != 0x61746164 || BitConverter.ToInt32(wav, 40) != wav.Length - 44)
                throw new ArgumentException("Invalid flight sound");
            var pcm = new float[(wav.Length - 44) / 2];
            bool audible = false;
            for (int i = 0; i < pcm.Length; i++)
            {
                pcm[i] = BitConverter.ToInt16(wav, 44 + 2 * i) / 32768f;
                audible |= pcm[i] != 0;
            }
            if (!audible) throw new ArgumentException("Silent flight sound");
            return pcm;
        }

        public void Mix(float[] stereo, float pitch, float volume, float pan = 0, float lowPass = 0)
        {
            if (stereo.Length != 2 * Pairs || !(pitch > 0) || float.IsInfinity(pitch))
                throw new ArgumentException("Invalid film audio step");
            Audible = false;
            if (!Playing) return;
            double step = rate * (double)pitch / Rate;
            float gain = volume * level;
            float left = gain * Math.Min(1, 1 - pan), right = gain * Math.Min(1, 1 + pan);
            float alpha = lowPass > 0 ? (float)(1 - Math.Exp(-2 * Math.PI * lowPass / Rate)) : 1;
            for (int i = 0; i < stereo.Length; i += 2)
            {
                int index = (int)cursor;
                float fraction = (float)(cursor - index);
                int a = index * channels, b = index + 1 < length ? a + channels : loop ? 0 : a;
                float l = pcm[a] + (pcm[b] - pcm[a]) * fraction;
                a += channels - 1;
                b += channels - 1;
                float r = pcm[a] + (pcm[b] - pcm[a]) * fraction;
                if (lowPass > 0)
                {
                    lowLeft += alpha * (l - lowLeft);
                    lowRight += alpha * (r - lowRight);
                    l = lowLeft;
                    r = lowRight;
                }
                l *= left;
                r *= right;
                stereo[i] += l;
                stereo[i + 1] += r;
                Audible |= Math.Abs(l) > 1e-6f || Math.Abs(r) > 1e-6f;
                cursor += step;
                if (cursor < length) continue;
                if (!loop) { Playing = false; break; }
                cursor %= length;
            }
        }
    }

    // A voice can carry overlapping footsteps. Ordinary Play and Stop replace
    // or clear the whole voice. Pausing freezes the playheads; cutting pictures
    // does not, so the road mix remains in sync after an omitted stretch.
    public sealed class FilmChannel
    {
        readonly List<FilmTrack> tracks = new List<FilmTrack>();
        public bool Paused { get; set; }
        public bool Playing => !Paused && tracks.Count != 0;
        public bool Audible { get; private set; }

        public void Start(FilmTrack track, bool overlap = false)
        {
            if (!overlap) Stop();
            tracks.Add(track);
        }

        public void Stop()
        {
            tracks.Clear();
            Paused = Audible = false;
        }

        public void Mix(float[] output, float speed, float level, float pan, float lowPass)
        {
            Audible = false;
            if (!Playing) return;
            for (int i = tracks.Count - 1; i >= 0; --i)
            {
                var track = tracks[i];
                track.Mix(output, speed, level, pan, lowPass);
                Audible |= track.Audible;
                if (!track.Playing) tracks.RemoveAt(i);
            }
        }
    }
}
