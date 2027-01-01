using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using AudioSource = SpaceDragon.FilmVoice;
using AudioClip = SpaceDragon.FilmSample;
#endif

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed class TownDriveAfternoonAudio : IDisposable
    {
        const int Rate = 22050;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly string[] destinations = { "grocery", "garden", "girls", "boy", "return" };
        readonly AudioSource voice, foley;
        bool paused;
        string lastCue;
        int lastStop = -1, lastSkip = -1, lastClick = -1, lastBoard = -1;

        public bool Ready => clips.ContainsKey("home") && clips.ContainsKey("buckle") && clips.Count == 16;

        public TownDriveAfternoonAudio(Transform parent)
        {
            var node = new GameObject("Afternoon · guidance");
            node.transform.SetParent(parent, false);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            voice = new FilmVoice(node);
            foley = new FilmVoice(node);
#else
            voice = node.AddComponent<AudioSource>();
            foley = node.AddComponent<AudioSource>();
#endif
            voice.playOnAwake = foley.playOnAwake = false;
            voice.volume = .87f;
            foley.volume = .6f;
            for (int child = 0; child < 3; ++child)
            {
                // Two spring detents, then a different pair of notes per seat.
                float[] data = new float[Rate];
                var random = new System.Random(239);
                for (int j = 0; j < Rate; ++j)
                {
                    double t = j / (double)Rate, response = t - .17;
                    double snap = Math.Exp(-140*t) + (t < .046 ? 0 : .8*Math.Exp(-105*(t-.046)));
                    double sound = snap * (random.NextDouble()*1.3 - .65 + .32*Math.Sin(7300*t));
                    if (response > 0)
                    {
                        double note = 2*Math.PI*(440 + child*55);
                        sound += .22 * Math.Exp(-6*response) * Math.Sin(note*response);
                        response -= .13;
                        if (response > 0) sound += .23 * Math.Exp(-5*response) * Math.Sin(note*1.5*response);
                    }
                    data[j] = (float)sound;
                }
                Add("click" + child, data);
            }
            // SD-187: the narrator's voice, made in the cloud and kept in the repository, ahead of the
            // Windows speech voice that prepare-town-guide.ps1 makes on the Lenovo. -townDriveWindowsVoice compares.
            var asset = UseWindowsVoice ? null : Resources.Load<TextAsset>("TownDriveGuideVoice");
            if (!asset) asset = Resources.Load<TextAsset>("TownDriveGuide");
            if (!asset)
            {
                Debug.LogWarning("No local navigation speech. Run tools/unity/prepare-town-guide.ps1 before building Town Drive.");
                return;
            }
            using (var input = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                while (input.BaseStream.Position < input.BaseStream.Length)
                {
                    string id = input.ReadString();
                    int size = input.ReadInt32();
                    if (size < 2 || size > Rate*20 || size % 2 != 0) throw new IOException("Invalid local navigation cue.");
                    float[] samples = new float[size / 2];
                    for (int i = 0; i < samples.Length; ++i) samples[i] = input.ReadInt16() / 32768f;
                    Add(id, samples);
                }
            }
        }

        static bool UseWindowsVoice
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                try { return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-townDriveWindowsVoice") >= 0; }
                catch (System.Exception) { return false; }
#else
                return false;
#endif
            }
        }

        void Add(string key, float[] data)
        {
            var sound = AudioClip.Create("Afternoon." + key, data.Length, 1, Rate, false);
            sound.SetData(data, 0);
            clips.Add(key, sound);
        }

        void Say(string id)
        {
            if (lastCue == id || !clips.TryGetValue(id, out var sound)) return;
            voice.Stop();
            voice.clip = sound;
            voice.Play();
            lastCue = id;
        }

        public void Tick(TownDriveSession session)
        {
            if (paused != session.Paused)
            {
                paused = session.Paused;
                if (paused) { voice.Pause(); foley.Pause(); }
                else { voice.UnPause(); foley.UnPause(); }
            }
            if (paused) return;
            var path = session.Departure;
            if (path != null)
            {
                if (path.WaitingForPedals) Say("pedal");
                else if (path.AtDoor) Say("door");
                else if (path.AtVan) Say("van");
                else if (path.Phase == DeparturePhase.Driveway)
                {
                    // Releasing the pedal can take a single tick. Retry the destination on
                    // subsequent driveway ticks so it never cuts off the driving instruction.
                    if (lastCue != "pedal" || !voice.isPlaying) Say("grocery");
                }
                else if (path.Distance < 1 && session.State.elapsedSeconds > .1)
                {
                    lastStop = lastSkip = lastClick = lastBoard = -1;
                    Say("hall");
                }
                return;
            }
            var run = session.Afternoon;
            if (run.Phase == AfternoonPhase.Home) Say("home");
            else if (run.Phase == AfternoonPhase.Reaction && lastClick != run.Rider)
            {
                foley.PlayOneShot(clips["click" + run.Rider], 1);
                lastClick = run.Rider;
            }
            else if ((run.Phase == AfternoonPhase.Boarding && run.Seconds > 3.4 || run.Phase == AfternoonPhase.Buckling)
                     && run.ParkedAt != lastBoard)
            {
                lastBoard = run.ParkedAt;
                Say("buckle");
            }
            else if (run.AtCourt) Say("court");
            else if ((run.Phase == AfternoonPhase.Driving || run.Phase == AfternoonPhase.Departing) && run.Stop != lastStop)
            {
                lastStop = run.Stop;
                Say(destinations[run.Stop]);
            }
            else if (run.CanSkip(session.State.routeS) && run.Stop != lastSkip)
            {
                lastSkip = run.Stop;
                Say("jump");
            }
        }

        public void Dispose()
        {
            voice.Stop();
            foley.Stop();
            foreach (var clip in clips.Values) UnityEngine.Object.Destroy(clip);
        }
    }
}
