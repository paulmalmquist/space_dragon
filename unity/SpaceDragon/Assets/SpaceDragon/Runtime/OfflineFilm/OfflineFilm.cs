using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace SpaceDragon
{
    /// <summary>Opt-in Windows capture. Record exactly one completed render per game step.</summary>
    public sealed class OfflineFilm : MonoBehaviour
    {
        const int Rate = 60;
        const float Step = 1f / Rate;
        static OfflineFilm film;
        static string scene;
        public static int Frame { get; private set; }
        public static bool Requested(string key) => scene != null && key == scene;

        [Serializable] sealed class Moment { public string name; public int frame; }
        [Serializable] sealed class Run
        {
            public string scene, unityVersion, platform, source;
            public int width, height, frames, rate, channels;
            public List<Moment> markers = new List<Moment>();
        }

        readonly Run run = new Run();
        readonly WaitForEndOfFrame end = new WaitForEndOfFrame();
        string folder;
        Texture2D screen;
        Stream audio;
        bool rolling, complete, finished, rendering, heardListener;
        int previous = -1;
        float[] pcm;
        byte[] bytes;

        // The chapter can render its own decoded takes, including on a machine
        // without a sound device. Other scenes default to Unity's listener mix.
        public static Action<float[]> MixStory;

        // Select before the sound engines create their first source. Never swap
        // clocks or fill missing samples in the middle of a take.
        public static bool GameMix { get; private set; }
        public static event Action<float[]> RenderVoices;
        // Phase Zero can record a short, 60 Hz flight independently of a chapter.
        // Select the same game mixer before any voices are created.
        public static void StartProbeMix() => GameMix = true;
        public static void MixGameFrame(float[] output)
        {
            Array.Clear(output, 0, output.Length);
            RenderVoices?.Invoke(output);
        }
        public static Transform Ear;
        internal static readonly Dictionary<AudioClip, (float[] data, int channels)> Recordings =
            new Dictionary<AudioClip, (float[] data, int channels)>();
        bool heardGame;

        public static void RegisterRecording(AudioClip clip, byte[] wav, int channels)
        {
            if (clip == null) throw new InvalidDataException("Missing recorded flight sound");
            Recordings.Add(clip, (FilmTrack.DecodeRecording(wav, channels), channels));
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void StartClock()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-offlineFilm");
            if (i < 0) return;
            int dest = Array.IndexOf(args, "-filmOutput");
            if (i + 1 >= args.Length || dest < 0 || dest + 1 >= args.Length ||
                Array.IndexOf(new[] { "first-contact", "town-drive", "dogfight" }, args[i + 1]) < 0)
            {
                Application.Quit(2);
                return;
            }
            scene = args[i + 1];
            GameMix = scene != "first-contact" && Array.IndexOf(args, "-filmGameMix") >= 0;
            Time.timeScale = 1;
            Time.captureDeltaTime = Time.fixedDeltaTime = Step;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            film = new GameObject("Offline film").AddComponent<OfflineFilm>();
            DontDestroyOnLoad(film.gameObject);
            film.folder = Path.GetFullPath(args[dest + 1]);
            Directory.CreateDirectory(Path.Combine(film.folder, "frames"));
            Application.logMessageReceived += film.Observe;
            film.StartCoroutine(film.Record());
        }
#endif

        void Observe(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert)
                Fail("Player exception or assertion");
        }

        public static void Begin()
        {
            if (film.screen == null) film.Open();
            Resume();
        }

        void Open()
        {
            run.scene = scene;
            run.unityVersion = Application.unityVersion;
            run.platform = Application.platform.ToString();
            run.width = Screen.width; run.height = Screen.height;
            screen = new Texture2D(run.width, run.height, TextureFormat.RGB24, false);
            audio = File.Open(Path.Combine(folder, "mix.f32le"), FileMode.CreateNew, FileAccess.Write);
            if (scene == "first-contact" || GameMix)
            {
                run.source = GameMix ? "Unity GameVoices" : "Unity StoryVoice";
                run.rate = 48000;
                run.channels = 2;
                Allocate(2 * (run.rate / Rate));
                return;
            }
            run.source = "Unity AudioRenderer";
            run.rate = AudioSettings.outputSampleRate;
            run.channels = AudioSettings.speakerMode == AudioSpeakerMode.Stereo ? 2 :
                AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 0;
            if (run.channels == 0 || run.rate <= 0 || !(rendering = AudioRenderer.Start()))
                Fail("Game mix unavailable");
        }

        public static void Pause() => film.rolling = false;
        public static void Resume() => film.rolling = true;
        public static void Mark(string name)
        {
            film.run.markers.Add(new Moment { name = name, frame = Frame });
            Debug.Log($"Film {Frame} {name}");
        }
        public static void Complete() => film.complete = true;
        public static void Fail(string reason)
        {
            if (film == null || film.finished) return;
            film.Close();
            Debug.LogError("Film stopped at " + Frame + " " + reason);
            Application.Quit(3);
        }

        IEnumerator Record()
        {
            while (!finished)
            {
                yield return end;
                if (finished || screen == null) continue;
                if (Time.captureDeltaTime != Step || Mathf.Abs(Time.deltaTime - Step) > .000001f ||
                    (previous >= 0 && Time.frameCount != previous + 1) ||
                    Screen.width != run.width || Screen.height != run.height)
                {
                    Fail("Lost a step or changed resolution");
                    yield break;
                }
                if (GameMix)
                {
                    MixGameFrame(pcm);
                    foreach (float value in pcm)
                    {
                        if (float.IsNaN(value) || float.IsInfinity(value))
                        {
                            Fail("Invalid game sample");
                            yield break;
                        }
                        heardGame |= Mathf.Abs(value) > 1e-6f;
                    }
                    if (Frame >= Rate * 5 && !heardGame)
                    {
                        Fail("Missing game voices");
                        yield break;
                    }
                }
                previous = Time.frameCount;
                if (rendering)
                {
                    ReadListener(); // Advance the mix even on omitted stretches of road.
                    // Both routes have sound within the first ten seconds. A
                    // headless listener can start successfully and deliver zeroes.
                    if (!heardListener)
                    {
                        foreach (var sample in pcm)
                            if (Mathf.Abs(sample) > .00001f) { heardListener = true; break; }
                        if (!heardListener && Frame >= Rate * 10)
                        {
                            Fail("No game audio in the first ten seconds");
                            yield break;
                        }
                    }
                }
                if (!rolling)
                {
                    // A cut can last more than five wall-clock minutes under WARP.
                    // Distinguish the live simulation from a stalled player.
                    if (previous % 120 == 0)
                        File.WriteAllText(Path.Combine(folder, "step.txt"), previous.ToString());
                    continue;
                }
                if (run.source == "Unity StoryVoice")
                {
                    Array.Clear(pcm, 0, pcm.Length);
                    MixStory?.Invoke(pcm);
                }
                Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
                audio.Write(bytes, 0, bytes.Length);
                screen.ReadPixels(new Rect(0, 0, run.width, run.height), 0, 0, false);
                string path = Path.Combine(folder, "frames", Frame.ToString("D6") + ".jpg");
                File.WriteAllBytes(path, screen.EncodeToJPG(95));
                ++Frame;
                // Capture all of The Hum for frame-accurate cuts at real chapter
                // events. Only the raw take can exceed three minutes.
                int limit = scene == "first-contact" ? 420 : 180;
                if (Frame >= Rate * limit && !complete) Fail("Scene exceeded capture limit");
                if (!complete) continue;
                if (Frame < Rate * 120) { Fail("Scene shorter than two minutes"); yield break; }
                run.frames = Frame;
                Close();
                File.WriteAllText(Path.Combine(folder, "take.json"), JsonUtility.ToJson(run, true));
                Application.Quit(0);
            }
        }

        void Allocate(int count)
        {
            pcm = new float[count];
            bytes = new byte[count * sizeof(float)];
        }

        void ReadListener()
        {
            int count = AudioRenderer.GetSampleCountForCaptureFrame() * run.channels;
            if (count <= 0) throw new InvalidOperationException("Missing audio step");
            if (pcm == null || count != pcm.Length) Allocate(count);
            using (var data = new NativeArray<float>(count, Allocator.Temp, NativeArrayOptions.UninitializedMemory))
            {
                if (!AudioRenderer.Render(data)) throw new InvalidOperationException("Cannot render game audio");
                data.CopyTo(pcm);
            }
        }

        void Close()
        {
            finished = true;
            Application.logMessageReceived -= Observe;
            if (rendering) AudioRenderer.Stop();
            RenderVoices = null;
            Ear = null;
            Recordings.Clear();
            audio?.Dispose();
        }
    }
}
