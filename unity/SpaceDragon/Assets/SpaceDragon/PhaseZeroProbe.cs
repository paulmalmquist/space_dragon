#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Collections;
using UnityEngine;
using Clock = System.Diagnostics.Stopwatch;

namespace SpaceDragon.Review
{
    // An isolated player run is either timed or filmed. Only the latter reads back
    // pixels and takes ownership of the game mixer. Never record a desktop or device.
    [DefaultExecutionOrder(-32000)]
    public sealed class PhaseZeroProbe : MonoBehaviour
    {
        [Serializable] sealed class Run
        {
            public string guid, backend, quality, resolution, gpu;
            public bool recording, fixedStep, complete, gameMix;
            public int rate, channels, pictures, pictureFps = 30;
            public double loadMs, duration, cpuSeconds, memoryMiB;
            public List<string> events = new List<string>();
        }

        readonly Run run = new Run();
        readonly Clock watch = new Clock();
        readonly List<string> rows = new List<string>(24000);
        string folder, segment = "transition", previousSegment;
        double last, finished = -1;
        bool started, ownsAudio;
        Texture2D screen;
        FileStream audio;
        LiveMix liveMix;
        byte[] bytes;
        float[] pcm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-phase0Probe") < 0) return;
            var path = Environment.GetEnvironmentVariable("SD_PHASE0_OUTPUT");
            if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) || !Directory.Exists(path)) return;
            var host = new GameObject("Private player measurement");
            DontDestroyOnLoad(host);
            var p = host.AddComponent<PhaseZeroProbe>();
            p.folder = path;
            p.run.recording = Array.IndexOf(args, "-phase0Film") >= 0;
            // LaunchLab's native VideoPlayer runs on actual media time.
            p.run.fixedStep = p.run.recording && Array.IndexOf(args, "launch") < 0;
            int route = Array.IndexOf(args, "-phase0Route");
            if (route >= 0 && route + 1 < args.Length && (args[route + 1] == "boarding" || args[route + 1] == "sabotage"
#if DEVELOPMENT_BUILD
                || args[route + 1] == "racer"
#endif
                ))
            {
                p.run.pictureFps = 60;
                if (p.run.fixedStep)
                {
                    p.run.gameMix = true;
                    OfflineFilm.StartProbeMix();
                }
            }
            if (p.run.fixedStep) Time.captureFramerate = p.run.pictureFps;
            Application.runInBackground = true;
            Application.logMessageReceived += p.Observe;
            if (p.run.recording) p.StartCoroutine(p.Film());
        }

        double Now => watch.ElapsedTicks / (double)Clock.Frequency;
        void Observe(string s, string stack, LogType level)
        {
            if (!s.StartsWith("[P0] ") && !s.StartsWith("[Phase0")) return;
            if (s == "[P0] READY" && !started)
            {
                started = true;
                watch.Start();
                run.guid = Application.buildGUID;
                run.backend = SystemInfo.graphicsDeviceType.ToString();
                run.gpu = SystemInfo.graphicsDeviceName;
                run.quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
                run.resolution = Screen.width + "x" + Screen.height;
                run.loadMs = Time.realtimeSinceStartupAsDouble * 1000;
            }
            if (s.StartsWith("[P0] SEGMENT ")) segment = s.Substring(13).Trim();
            if (s == "[P0] DONE") finished = Now;
            double t = run.fixedStep ? run.pictures / (double)run.pictureFps : Now;
            run.events.Add(t.ToString("F5", CultureInfo.InvariantCulture) + " " + s);
        }

        void Update()
        {
            if (!started) return;
            double now = Now;
            if (!run.recording && finished < 0)
            {
                if (Time.captureDeltaTime != 0) throw new InvalidOperationException("Fixed step during real-time sample");
                if (last > 0 && now > last)
                {
                    // Attribute elapsed time to the work done since the previous Update.
                    string bucket = previousSegment == "transition" || segment == "transition" ? "transition" : previousSegment;
                    rows.Add(bucket + "," + ((now - last) * 1000).ToString("F6", CultureInfo.InvariantCulture));
                }
                last = now;
                previousSegment = segment;
            }
            if (finished < 0 || now < finished + 1) return;
            enabled = false;
            StopAllCoroutines();
            Release();
            run.duration = run.fixedStep ? run.pictures / (double)run.pictureFps : now;
            try
            {
                using (var process = System.Diagnostics.Process.GetCurrentProcess())
                {
                    run.cpuSeconds = process.TotalProcessorTime.TotalSeconds;
                    run.memoryMiB = process.PeakWorkingSet64 / 1048576.0;
                }
            }
            catch (Exception error) { Debug.LogWarning("Process metrics unavailable: " + error.Message); }
            run.complete = true;
            File.WriteAllLines(Path.Combine(folder, "intervals.csv"), rows);
            File.WriteAllText(Path.Combine(folder, "run.json"), JsonUtility.ToJson(run, true));
            Application.Quit();
        }

        IEnumerator Film()
        {
            var wait = new WaitForEndOfFrame();
            while (!started) yield return wait;
            screen = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            run.rate = AudioSettings.outputSampleRate;
            run.channels = AudioSettings.speakerMode == AudioSpeakerMode.Stereo ? 2 :
                AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 0;
            // A real-time native VideoPlayer needs the ordinary audio clock. The
            // offline renderer follows capture frames and can drift from the movie.
            if (run.gameMix)
            {
                run.rate = 48000;
                run.channels = 2;
                pcm = new float[run.channels * (run.rate / run.pictureFps)];
                bytes = new byte[pcm.Length * sizeof(float)];
                audio = File.Open(Path.Combine(folder, "mix.f32le"), FileMode.CreateNew, FileAccess.Write);
            }
            else if (!run.fixedStep && run.channels > 0 && run.rate > 0)
            {
                var listener = FindAnyObjectByType<AudioListener>();
                if (listener == null) throw new InvalidOperationException("Missing player listener");
                liveMix = listener.gameObject.AddComponent<LiveMix>();
                liveMix.Begin(run.rate, run.channels);
            }
            else if (run.channels > 0 && run.rate > 0 && AudioRenderer.Start())
            {
                ownsAudio = true;
                audio = File.Open(Path.Combine(folder, "mix.f32le"), FileMode.CreateNew, FileAccess.Write);
            }
            while (true)
            {
                if (Screen.width != screen.width || Screen.height != screen.height)
                    throw new InvalidOperationException("Resolution changed during recording");
                double at = Now;
                if (run.gameMix)
                {
                    OfflineFilm.MixGameFrame(pcm);
                    Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
                    audio.Write(bytes, 0, bytes.Length);
                }
                if (ownsAudio) CaptureMix();
                if (run.fixedStep || run.pictures <= at * run.pictureFps)
                {
                    screen.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0, false);
                    string name = run.pictures.ToString("D6") + ".jpg";
                    byte[] jpg = screen.EncodeToJPG(95);
                    using (var file = File.Open(Path.Combine(folder, name), FileMode.CreateNew, FileAccess.Write))
                        file.Write(jpg, 0, jpg.Length);
                    rows.Add(name + "," + at.ToString("F6", CultureInfo.InvariantCulture));
                    ++run.pictures;
                }
                yield return wait;
            }
        }

        void CaptureMix()
        {
            int count = AudioRenderer.GetSampleCountForCaptureFrame() * run.channels;
            if (count <= 0) return;
            if (pcm == null || pcm.Length != count)
            {
                pcm = new float[count];
                bytes = new byte[count * sizeof(float)];
            }
            using (var data = new NativeArray<float>(count, Allocator.Temp, NativeArrayOptions.UninitializedMemory))
            {
                if (!AudioRenderer.Render(data)) throw new InvalidOperationException("Could not read game audio");
                data.CopyTo(pcm);
            }
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            audio.Write(bytes, 0, bytes.Length);
        }

        void Release()
        {
            Application.logMessageReceived -= Observe;
            if (ownsAudio) AudioRenderer.Stop();
            ownsAudio = false;
            audio?.Dispose();
            audio = null;
            if (liveMix != null)
            {
                liveMix.Save(Path.Combine(folder, "mix.f32le"));
                liveMix = null;
            }
        }
        void OnDestroy() => Release();
    }

    // Only attached to the game listener during the short live launch review.
    // The mixer thread copies samples without changing them or touching the disk.
    sealed class LiveMix : MonoBehaviour
    {
        volatile float[] buffer;
        volatile int used;
        public void Begin(int rate, int channels) => buffer = new float[rate * channels * 180];
        void OnAudioFilterRead(float[] data, int channels)
        {
            var target = buffer;
            if (target == null || used + data.Length > target.Length) return;
            Array.Copy(data, 0, target, used, data.Length);
            used += data.Length;
        }
        public void Save(string path)
        {
            var source = buffer;
            buffer = null;
            int length = used * sizeof(float);
            if (length == 0) throw new InvalidOperationException("No game audio callbacks");
            using (var output = File.Open(path, FileMode.CreateNew, FileAccess.Write))
            {
                byte[] chunk = new byte[65536];
                for (int offset = 0; offset < length; offset += chunk.Length)
                {
                    int count = Math.Min(chunk.Length, length - offset);
                    Buffer.BlockCopy(source, offset, chunk, 0, count);
                    output.Write(chunk, 0, count);
                }
            }
        }
    }
}
#endif
