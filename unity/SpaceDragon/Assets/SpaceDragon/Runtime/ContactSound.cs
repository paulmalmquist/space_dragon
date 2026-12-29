using System;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Opt-in mix for the opening. No clips or voices before opt-in.
    /// Gameplay owns all timing and rewards. The score never gates a transition.</summary>
    internal sealed class ContactSound : IDisposable
    {
        enum Sound { Room, Yard, Signal, Impact, Near, Open, Scan, Floor, Grass, Block, FirstNote, Count }
        const float Master = .48f;
        const float StepMetres = 2.275f * .7333f / 2; // Half of the opening run clip.
        readonly GameObject host;
        readonly AudioSource[] voices = new AudioSource[(int)Sound.Count];
        bool disposed, paused, wasNear, inside = true, havePosition, left;
        float approachCooldown, stride;
        Vector3 lastPosition;
        public bool Enabled { get; private set; }
        bool Audible => Enabled && !paused && !disposed;

        public ContactSound(GameObject owner) { host = owner; }

        public void SetEnabled(bool enabled)
        {
            if (disposed || Enabled == enabled) return;
            Enabled = enabled;
            Sync();
        }

        public void SetPaused(bool value)
        {
            if (disposed || value == paused) return;
            paused = value;
            Sync();
        }

        void Sync()
        {
            stride = 0;
            havePosition = false;
            if (!Audible)
            {
                foreach (var voice in voices) if (voice != null) voice.Stop();
                return;
            }
            try
            {
                // Build once, never synthesize on the movement or interaction path.
                for (int i = 0; i < voices.Length; i++)
                {
                    if (voices[i] != null) continue;
                    var id = (Sound)i;
                    var voice = voices[i] = host.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.spatialBlend = 0;
                    voice.dopplerLevel = 0;
                    voice.loop = id == Sound.Room || id == Sound.Yard;
                    voice.volume = voice.loop ? 0 : Master;
                    // A recording from Resources/ContactSound when there is one (SD-187); the code-made sound otherwise.
                    var recorded = Recorded(id);
                    // The recorded grass step is 6 dB above tile. Keep the fallback at its original level.
                    if (recorded != null && id == Sound.Grass) voice.volume = Master * .5f;
                    var data = recorded ?? Render(id);
                    voice.clip = AudioClip.Create("Contact." + id, data.Length, 1, recorded != null ? RecordedRate : SampleRate, false);
                    if (!voice.clip.SetData(data, 0)) throw new InvalidOperationException("PCM upload failed for " + id);
                }
                voices[(int)Sound.Room].Play();
                voices[(int)Sound.Yard].Play();
            }
            catch (Exception e)
            {
                Enabled = false;
                Release();
                Debug.LogWarning("Contact audio disabled. " + e.Message);
            }
        }

        void Play(Sound id)
        {
            if (!Audible) return;
            var voice = voices[(int)id];
            if (!voice.isPlaying) voice.Play();
        }

        public void Signal() => Play(Sound.Signal);
        public void Impact() => Play(Sound.Impact);
        public void Open() => Play(Sound.Open);
        public void Scan() => Play(Sound.Scan);

        public void FirstNote() => Play(Sound.FirstNote);

        public void Block(int shape)
        {
            if (!Audible) return;
            var voice = voices[(int)Sound.Block];
            voice.pitch = shape == 0 ? 1 : shape == 1 ? 1.125f : shape == 2 ? 1.25f : 1.5f;
            voice.Play();
        }

        public void Tick(Vector3 feet, bool moving, bool nearPod, float seconds, bool classroom = false)
        {
            bool entering = nearPod && !wasNear;
            wasNear = nearPod;
            inside = classroom || (feet.y < 2 && ContactHousePlan.Indoors(feet.x, feet.z));
            if (!Audible || !(seconds > 0)) return;
            float dt = Mathf.Min(.1f, seconds);
            float blend = 1f - Mathf.Exp(-dt / .17f);
            var room = voices[(int)Sound.Room];
            var yard = voices[(int)Sound.Yard];
            room.volume = Mathf.Lerp(room.volume, Master * (inside ? .86f : .05f), blend);
            yard.volume = Mathf.Lerp(yard.volume, Master * (inside ? .11f : .95f), blend);
            approachCooldown = Mathf.Max(0, approachCooldown - dt);
            if (entering && approachCooldown <= 0) { Play(Sound.Near); approachCooldown = 4; }

            // Travel, not stick input, drives the steps. Ignore spawn/teleport jumps.
            Vector3 delta = feet - lastPosition;
            delta.y = 0;
            lastPosition = feet;
            if (!moving || !havePosition || delta.sqrMagnitude > .64f) stride = 0;
            else stride += delta.magnitude;
            havePosition = true;
            if (stride < StepMetres) return;
            stride -= StepMetres;
            if (voices[(int)Sound.Floor].isPlaying || voices[(int)Sound.Grass].isPlaying) return;
            left = !left;
            bool paved = classroom || ContactHousePlan.Paved(feet.x, feet.z);
            var step = voices[(int)(paved ? Sound.Floor : Sound.Grass)];
            step.pitch = left ? .96f : 1.04f;
            step.panStereo = left ? -.12f : .12f;
            step.Play();
        }

        void Release()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = voices[i];
                if (voice == null) continue;
                voice.Stop();
                if (voice.clip != null) UnityEngine.Object.Destroy(voice.clip);
                UnityEngine.Object.Destroy(voice);
                voices[i] = null;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Enabled = false;
            Release();
        }

        // ---------- Recordings (SD-187) ----------
        // Small mono PCM files in Resources/ContactSound, in the Dogfight combat set's "SDC1" layout: a 12-byte
        // header (magic, rate, channels, reserved), then 16-bit PCM at 48 kHz. Sounds with no file keep the score
        // below; -contactOldSound keeps them all, to compare. The signal, pod opening, scan and first note stay
        // the score's own music.
        const int RecordedMagic = 0x31434453, RecordedHeader = 12, RecordedRate = 48000;
        static readonly string[] RecordedNames = { "room-loop", "yard-loop", null, "impact", "near", null, null, "floor", "grass", "block", null };

        static bool OldSound
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                try { return Array.IndexOf(Environment.GetCommandLineArgs(), "-contactOldSound") >= 0; }
                catch (Exception) { return false; }
#else
                return false; // the web player has no command line
#endif
            }
        }

        static float[] Recorded(Sound id)
        {
            string name = RecordedNames[(int)id];
            if (name == null || OldSound) return null;
            var asset = Resources.Load<TextAsset>("ContactSound/" + name);
            if (asset == null) return null;
            try
            {
                byte[] data = asset.bytes;
                if (data.Length <= RecordedHeader || BitConverter.ToInt32(data, 0) != RecordedMagic || BitConverter.ToInt32(data, 4) != RecordedRate
                    || BitConverter.ToInt16(data, 8) != 1 || (data.Length - RecordedHeader) % 2 != 0)
                {
                    Debug.LogWarning("Contact sound " + name + ": unexpected layout");
                    return null;
                }
                var pcm = new float[(data.Length - RecordedHeader) / 2];
                for (int i = 0; i < pcm.Length; i++) pcm[i] = BitConverter.ToInt16(data, RecordedHeader + 2 * i) / 32768f;
                return pcm;
            }
            finally { Resources.UnloadAsset(asset); }
        }

        // Same provisional score as src/game/first-contact-score.ts.
        const int SampleRate = 22050;
        static int Frames(double seconds) => (int)Math.Floor(seconds * SampleRate + .5);
        static readonly double[] Lengths = { 5, 8, 3.3, 2.1, 1.2, 3.7, 1.45, .22, .22, 1.65, 2.8 };
        static float[] Render(Sound name)
        {
            int count = Frames(Lengths[(int)name]);
            int overlap = name == Sound.Room || name == Sound.Yard ? Frames(.32) : 0;
            var pcm = new float[count + overlap];
            uint seed = 2201;

            void Air(double start, double span, double gain, double low, double high, double fade)
            {
                double bass = 0, treble = 0;
                int first = Frames(start), n = Frames(span);
                for (int i = 0; i < n && first + i < pcm.Length; i++)
                {
                    seed = unchecked(seed * 1664525u + 1013904223u);
                    double noise = seed / 2147483648.0 - 1;
                    double t = i / (double)n;
                    treble += high * (noise - treble);
                    bass += low * (noise - bass);
                    double envelope = fade == 0 ? 1 : Math.Min(1, t / fade) * (1 - t) * (1 - t);
                    pcm[first + i] += (float)(gain * envelope * (treble - bass));
                }
            }

            void Note(double start, double span, double gain, double from, double to, double attack, double decay)
            {
                int first = Frames(start), n = Frames(span);
                double release = Math.Exp(-decay / n);
                double phase = 0, volume = gain;
                for (int i = 0; i < n && first + i < pcm.Length; i++)
                {
                    double rest = 1 - i / (double)n;
                    double envelope = Math.Min(1, Math.Min(i / (attack * SampleRate), rest * 12));
                    pcm[first + i] += (float)(Math.Sin(phase) * envelope * volume);
                    phase += (Math.PI * 2 / SampleRate) * (to + (from - to) * rest * rest * rest * rest);
                    volume *= release;
                }
            }

            void Glass(double at, double hz, double gain)
            {
                Note(at, 1.65, gain, hz * 1.004, hz, .006, 5);
                Note(at, .64, gain * .42, hz * 2.013, hz * 2.008, .002, 5);
                Note(at, .31, gain * .19, hz * 4.11, hz * 4.09, .001, 6);
                Note(at + .16, 1.46, gain * .21, hz * .996, hz, .09, 3);
            }

            switch (name)
            {
                case Sound.Room:
                    Air(0, 5.32, .145, .01, .092, 0);
                    Note(0, 5.32, .015, 119.7, 119.7, .4, .1);
                    Note(.02, 5.3, .008, 120.2, 120.2, .65, .1);
                    break;
                case Sound.Yard:
                    Air(0, 8.32, .086, .018, .16, 0);
                    Air(.45, 4.3, .071, .06, .52, .23);
                    Air(5, 2.9, .052, .03, .43, .37);
                    Note(.95, .13, .027, 1330, 1760, .011, 2.9);
                    Note(1.12, .2, .019, 1410, 1640, .02, 3.7);
                    Note(4.85, .18, .016, 1100, 1420, .01, 3);
                    foreach (double at in new[] { 2.28, 2.71, 6.5, 6.94, 7.35 })
                        for (int i = 0; i < 4; i++) Note(at + .036 * i, .034, .014, 3780, 3850, .006, 2);
                    break;
                case Sound.Signal:
                    Air(0, .23, .279, .16, .86, .025);
                    Air(.27, .19, .15, .045, .72, .02);
                    Air(.64, .57, .21, .07, .68, .07);
                    Note(.02, .12, .13, 428, 392, .009, 2);
                    Note(.29, .09, .1, 308, 329.63, .01, 1.4);
                    Note(.68, .22, .11, 485, 440, .022, 3);
                    Air(.04, .76, .26, .008, .046, .29);
                    Note(.07, .74, .05, 48, 79, .35, 1.3);
                    Air(1.01, .48, .19, .03, .33, .21);
                    Note(1.05, .445, .062, 762, 122, .23, 1.05);
                    Note(.08, 3.18, .119, 129.6, 129.6, .55, .86);
                    Note(.1, 2.9, .048, 259.2, 259.2, .36, 1.1);
                    break;
                case Sound.Impact:
                    Air(0, .4, .19, .06, .71, .12);
                    Note(.012, .68, .28, 174, 47, .004, 6);
                    Note(.026, .85, .21, 83, 43, .008, 4);
                    Air(.018, 1.6, .62, .005, .19, .02);
                    Air(.14, 1.91, .29, .004, .088, .065);
                    foreach (double at in new[] { .19, .27, .51, .58, .82 })
                    {
                        Air(at, .067, .115, .16, .82, .04);
                        Note(at, .16, .057, 630 + at * 880, 560 + at * 860, .003, 7);
                    }
                    break;
                case Sound.Near:
                    Air(0, .9, .14, .04, .42, .34);
                    Note(.03, .9, .112, 97, 196, .25, 2.25);
                    Note(.25, .91, .065, 580, 587.33, .08, 3);
                    break;
                case Sound.Open:
                    Air(0, 1.2, .16, .08, .54, .09);
                    Note(.04, 1.28, .132, 65, 98, .16, 3.4);
                    Air(.21, .08, .22, .08, .8, .017);
                    Note(.21, .17, .09, 540, 410, .003, 5);
                    Note(.24, 3.31, .098, 146.83, 146.83, .51, 1.82);
                    Note(.32, 3.06, .081, 220, 220, .58, 2.4);
                    Glass(.38, 392, .179);
                    Glass(.65, 329.63, .156);
                    Glass(1.04, 440, .193);
                    Glass(1.86, 587.33, .107);
                    break;
                case Sound.Scan:
                    Air(0, .38, .092, .15, .81, .26);
                    Note(.015, .3, .073, 294, 1174, .08, 2);
                    Glass(.105, 783.99, .104);
                    Glass(.24, 1174.66, .094);
                    break;
                case Sound.Block:
                    Air(0, .04, .09, .16, .78, .01);
                    Glass(.02, 523.25, .146);
                    break;
                case Sound.FirstNote:
                    Air(0, .55, .12, .055, .62, .12);
                    Glass(.38, 659.25, .24);
                    Note(.42, 2.25, .086, 659.25, 659.25, .032, 2.1);
                    break;
                case Sound.Floor:
                    Note(0, .12, .098, 190, 80, .002, 5);
                    Air(.003, .089, .15, .07, .56, .04);
                    Air(.064, .135, .092, .09, .38, .12);
                    break;
                case Sound.Grass:
                    Note(0, .12, .064, 135, 64, .004, 5);
                    Air(.002, .18, .145, .05, .36, .09);
                    Air(.074, .123, .081, .27, .78, .15);
                    break;
            }

            for (int i = 0; i < overlap; i++)
            {
                float mix = i / (float)overlap;
                pcm[i] = mix * pcm[i] + (1 - mix) * pcm[count + i];
            }
            if (overlap > 0) Array.Resize(ref pcm, count);
            else for (int i = 0; i < 256; i++) pcm[count - 1 - i] *= i / 256f;
            return pcm;
        }
    }
}
