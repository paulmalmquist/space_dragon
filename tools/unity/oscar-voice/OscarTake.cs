#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
// Review-only assembly. Observe the live player, exercise the actual offline recognizer
// with synthetic audio, and steer via a virtual keyboard. No calls to the action router.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;

namespace SpaceDragon.Dogfight
{
    [DefaultExecutionOrder(-31800)]
    public sealed class OscarTake : MonoBehaviour
    {
        [DllImport("kernel32.dll", EntryPoint="CreateFileW", ExactSpelling=true, CharSet=CharSet.Unicode, SetLastError=true)]
        static extern IntPtr Open(string path, uint access, uint share, IntPtr sa, uint create, uint flags, IntPtr template);
        [DllImport("kernel32.dll", EntryPoint="WriteFile", ExactSpelling=true, SetLastError=true)]
        static extern bool Write(IntPtr file, byte[] data, int count, out int wrote, IntPtr offset);
        [DllImport("kernel32.dll", EntryPoint="CloseHandle", ExactSpelling=true)]
        static extern bool Close(IntPtr file);

        readonly string[] phrases = {
            "Oscar are you scared", "Oscar do a barrel roll", "Oscar take us to Market Moon",
            "Oscar take us home", "Cancel that"
        };
        readonly float[] sound = new float[1600];
        readonly byte[] bytes = new byte[6400], header = new byte[16];
        readonly int[] packet = new int[4];
        readonly List<Frame> measurements = new List<Frame>(5600);
        readonly List<string> marks = new List<string>(60);
        DogfightEncounter game;
        OscarVoice voice;
        Keyboard keys;
        Texture2D image;
        FileStream mix;
        IntPtr pipe;
        string folder, initial;
        bool film, baseline, active, steering, reached, recognizing;
        int frame, prompt=-1, heard, correct, replies, accepted, previous, step, lastKey=-1, manual=-1;
        double start, prior;
        long initialHeap, initialUnity;
        float[] waveform;
        double sourceIndex, sourceStep;

        struct Frame
        {
            public int number, accepted, completed;
            public bool focus, paused, cockpit, busy, key, speech;
            public double elapsed, delta;
            public string state, location, action;
            public float speed, roll;
            public Vector3 pos;
            public Quaternion rotation, camera;
            public string Row() => FormattableString.Invariant(
                $"{number},{elapsed:F5},{delta:F4},{focus},{paused},{cockpit},{key},{speech},{state},{location},{action},{busy},{accepted},{completed},{speed:R},{roll:R},{pos.x:R},{pos.y:R},{pos.z:R},{rotation.x:R},{rotation.y:R},{rotation.z:R},{rotation.w:R},{camera.x:R},{camera.y:R},{camera.z:R},{camera.w:R}");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Load()
        {
            string path = Environment.GetEnvironmentVariable("OSCAR_PROOF");
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path) || !Path.IsPathRooted(path) ||
                Directory.GetFileSystemEntries(path).Length != 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-oscarCockpit") < 0) return;
            var h = new GameObject("Oscar review").AddComponent<OscarTake>();
            DontDestroyOnLoad(h.gameObject);
            h.folder = path;
            string mode = Environment.GetEnvironmentVariable("OSCAR_MODE");
            h.film = mode == "film";
            h.baseline = mode == "baseline";
            Application.runInBackground = true;
            if (h.film)
            {
                Time.captureFramerate = 60;
                OfflineFilm.StartProbeMix();
            }
            Application.logMessageReceived += (m,s,t) => { if (t == LogType.Exception) Application.Quit(5); };
        }

        void Mark(string what, float[] audio = null, int rate = 0)
        {
            double startMs = 0, endMs = 0;
            if (audio != null && rate > 0)
            {
                int head = 0, tail = audio.Length;
                while (head < tail && Mathf.Abs(audio[head]) < .01f) ++head;
                while (tail > head && Mathf.Abs(audio[tail-1]) < .01f) --tail;
                startMs = 1000.0 * head / rate;
                endMs = 1000.0 * tail / rate;
            }
            marks.Add(FormattableString.Invariant($"{frame},{Time.realtimeSinceStartupAsDouble-start:F5},{prompt},{what},{startMs:F3},{endMs:F3}"));
        }

        void PilotAudio(float[] samples, int rate)
        {
            Mark("pilot", samples, rate);
            AddVoice(samples,rate);
        }
        void ReplyAudio(float[] samples, int rate)
        {
            ++replies;
            Mark("reply", samples, rate);
            AddVoice(samples,rate);
        }
        void AddVoice(float[] samples, int rate)
        {
            if (!film) return;
            waveform = samples;
            sourceIndex = 0;
            sourceStep = rate / 48000.0;
        }
        void Decoded(string text)
        {
            if (prompt < 0 || prompt >= phrases.Length) return;
            ++heard;
            bool matches = string.Equals(text.Trim().TrimEnd('.', '?', '!').Replace(",",""), phrases[prompt], StringComparison.OrdinalIgnoreCase);
            if (matches) ++correct;
            // Never log arbitrary recognized text.
            Mark(matches ? "recognized" : "mismatch");
        }

        IEnumerator Start()
        {
            var end = new WaitForEndOfFrame();
            for (int j=0;j<1800;++j)
            {
                yield return end;
                if (!game) game = UnityEngine.Object.FindAnyObjectByType<DogfightEncounter>();
                if (game && game.Flight != null && game.OscarReady && game.OscarVoice != null && game.OscarVoice.Ready) break;
            }
            if (!game || !game.OscarReady || game.OscarVoice == null || !game.OscarVoice.Ready)
            {
                Debug.LogError("[OscarTake] Missing cockpit or local speech engine");
                Application.Quit(2);
                yield break;
            }
            voice = game.OscarVoice;
            voice.HandsFree = false;
            voice.Muted = false;
            InputSystem.RegisterLayout(@"{""name"":""OscarReviewKeys"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            keys = (Keyboard)InputSystem.AddDevice("OscarReviewKeys");
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = film ? -1 : 60;
            if (film)
            {
                image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                string channel = Environment.GetEnvironmentVariable("REEL_PIPE");
                if (string.IsNullOrEmpty(channel) || !channel.StartsWith(@"\\.\pipe\SpaceDragonWalk-", StringComparison.Ordinal))
                    throw new IOException("Missing local encoder");
                pipe = Open(channel,0x40000000,0,IntPtr.Zero,3,0,IntPtr.Zero);
                if (pipe == new IntPtr(-1)) throw new IOException("Encoder unavailable");
                mix = File.Open(Path.Combine(folder,"mix.f32le"),FileMode.CreateNew,FileAccess.Write);
            }
            for (int i=0;i<(film ? 20 : 90);i++) yield return end;
            voice.Playback += ReplyAudio;
            voice.TestPlayback += PilotAudio;
            voice.Recognized += Decoded;
            initial = game.OscarLocation;
            initialHeap = GC.GetTotalMemory(false);
            initialUnity = Profiler.GetTotalAllocatedMemoryLong();
            InputSystem.onAfterUpdate += AfterInput;
            active = true;
            prior = start = Time.realtimeSinceStartupAsDouble;
            while (true)
            {
                yield return null;
                yield return end;
                double now = Time.realtimeSinceStartupAsDouble;
                Capture(now);
                if (!baseline)
                {
                    if (!recognizing && voice.Recognizing) Mark("speech-end");
                    recognizing = voice.Recognizing;
                    Progress();
                }
                ++frame;
                prior = now;
                if (film ? (manual >= 0 && frame >= manual+202) || frame >= 5100 : now-start >= 60) break;
            }
            active = false;
            InputSystem.onAfterUpdate -= AfterInput;
            voice.Playback -= ReplyAudio;
            voice.TestPlayback -= PilotAudio;
            voice.Recognized -= Decoded;
            if (mix != null) { mix.Dispose(); Close(pipe); }
            long heap = GC.GetTotalMemory(false), allocated = Profiler.GetTotalAllocatedMemoryLong();
            using (var stream = File.CreateText(Path.Combine(folder,"flight.csv")))
            {
                stream.WriteLine("frame,elapsed,ms,focus,paused,cockpit,right,speaking,state,location,action,busy,accepted,completed,speed,roll,x,y,z,qx,qy,qz,qw,cx,cy,cz,cw");
                foreach (var sample in measurements) stream.WriteLine(sample.Row());
            }
            marks.Insert(0,"frame,wall,command,event,onsetMs,endMs");
            File.WriteAllLines(Path.Combine(folder,"events.csv"),marks);
            string summary = $"frames={frame} matched={correct} heard={heard} replies={replies} arrived={reached} manual={manual} managedInitial={initialHeap} managedFinal={heap} allocatedInitial={initialUnity} allocatedFinal={allocated}";
            File.WriteAllText(Path.Combine(folder,"result.txt"),summary);
            Debug.Log("[OscarTake] " + summary);
            Application.Quit(0);
        }

        void Ask(int index)
        {
            prompt = index;
            accepted = game.OscarAccepted;
            previous = frame;
            Mark("requested");
            voice.TestSpeech(phrases[index]);
            ++step;
        }

        void Progress()
        {
            // Use only observed game responses as cues. The second jump is interrupted
            // before departure. The final turn is ordinary right-arrow player input.
            int dt = frame - previous;
            bool idle = !game.OscarBusy && !voice.Busy;
            switch (step)
            {
                case 0: if (frame >= 58 && idle) Ask(0); break;
                case 1: if (dt > 135 && idle && heard >= 1) Ask(1); break;
                case 2: if (dt > 165 && idle && heard >= 2) Ask(2); break;
                case 3:
                    if (!string.IsNullOrEmpty(game.OscarLocation) && game.OscarLocation != initial &&
                        game.OscarLocation.IndexOf("market", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        reached = true;
                        previous = frame;
                        Mark("arrival");
                        ++step;
                    }
                    break;
                case 4: if (dt > 108 && idle) Ask(3); break;
                case 5:
                    if (game.OscarAccepted > accepted)
                    {
                        previous = frame;
                        Mark("home-start");
                        ++step;
                    }
                    break;
                case 6:
                    if (dt >= 68) Ask(4);
                    break;
                case 7:
                    if (dt > 86 && heard >= 5 && idle)
                    {
                        manual = frame;
                        Mark("manual");
                        ++step;
                    }
                    break;
            }
        }

        void AfterInput() { if (InputState.currentUpdateType == InputUpdateType.Dynamic) Apply(); }
        void Update() { Apply(); }
        void Apply()
        {
            if (!active || frame == lastKey) return;
            lastKey = frame;
            steering = manual >= 0 && frame > manual && frame <= manual+76;
            var state = new KeyboardState();
            state.Set(Key.RightArrow, steering);
            keys.MakeCurrent();
            InputState.Change(keys, state);
        }

        void Capture(double now)
        {
            var flight = game.Flight;
            measurements.Add(new Frame {
                number=frame, elapsed=now-start, delta=1000*(now-prior), focus=Application.isFocused,
                paused=game.Paused, cockpit=game.CockpitActive, key=steering, speech=voice.Speaking,
                state=game.OscarState, location=game.OscarLocation, action=game.OscarActionName, busy=game.OscarBusy,
                accepted=game.OscarAccepted, completed=game.OscarCompleted, speed=flight.Speed, roll=flight.RollAngle,
                pos=flight.Position, rotation=flight.Rotation, camera=game.GameCamera.transform.rotation
            });
            if (!film) return;
            OfflineFilm.MixGameFrame(sound);
            if (!voice.Busy) waveform = null;
            for (int i=0;i<sound.Length;i+=2)
            {
                float speech = 0;
                if (waveform != null && sourceIndex < waveform.Length-1)
                {
                    int j=(int)sourceIndex;
                    speech=Mathf.Lerp(waveform[j],waveform[j+1],(float)(sourceIndex-j))*voice.Volume;
                    sourceIndex+=sourceStep;
                }
                float bed = voice.Busy ? .42f : .74f;
                sound[i]=Mathf.Clamp(sound[i]*bed+speech,-.99f,.99f);
                sound[i+1]=Mathf.Clamp(sound[i+1]*bed+speech,-.99f,.99f);
            }
            Buffer.BlockCopy(sound,0,bytes,0,bytes.Length);
            mix.Write(bytes,0,bytes.Length);
            image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
            packet[0]=frame;
            packet[2]=image.width;
            packet[3]=image.height;
            Buffer.BlockCopy(packet,0,header,0,header.Length);
            Send(header);
            Send(image.GetRawTextureData());
        }

        void Send(byte[] data)
        {
            if (!Write(pipe,data,data.Length,out int n,IntPtr.Zero) || n != data.Length)
                throw new IOException("Encoder pipe closed");
        }
    }
}
#endif
