using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#endif

namespace SpaceDragon.FirstContact
{
    /// <summary>Explicit, local standalone benchmark. No automatic behavior in normal launches or Web builds.</summary>
    public sealed class FirstContactNativeBenchmark : MonoBehaviour
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const string Flag = "--space-dragon-benchmark";
        private const string ContactScene = "FirstContact";
        private const double SampleSeconds = 10;
        private static readonly string[] Arguments = Environment.GetCommandLineArgs();
        public static bool Requested => Array.IndexOf(Arguments, Flag) >= 0;
        internal static readonly bool HomeReview = Requested && Array.IndexOf(Arguments, "--home-review") >= 0;
        private static string ReportName => HomeReview ? "native-home-measurements.json" : "native-arrival-measurements.json";
        private string outputFolder;
        private readonly Report report = new Report();

        [Serializable]
        private sealed class Report
        {
            public string result;
            public string scope = "Native Windows candidate, fixed arrival camera, 10-second run with a 300-frame rolling window and warmup exclusion. Not sustained gameplay, human review, or a browser result.";
            public string capturedUtc;
            public string operatingSystem;
            public string processor;
            public bool batchMode;
            public int targetFrameRate;
            public int vSyncCount;
            public double requestedRunSeconds = SampleSeconds;
            public double observedRunSeconds;
            public int homeFrameCount;
            public double[] homeIntervalsMs;
            public double homeP95Ms;
            public bool homeWithinBudget;
            public string persistence = "Disabled: no candidate checkpoint reads, writes, or rewards in this explicit benchmark run.";
            public string screenshot = "NOT CAPTURED";
            public string failure;
            public FirstContactRuntimeSnapshot snapshot;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartRequestedBenchmark()
        {
            if (!Requested) return;
            new GameObject("FirstContact.ExplicitNativeBenchmark").AddComponent<FirstContactNativeBenchmark>();
        }

        private IEnumerator Start()
        {
            int flagIndex = Array.IndexOf(Arguments, Flag);
            bool validArguments = true;
            try
            {
                if (flagIndex < 0 || flagIndex + 1 >= Arguments.Length)
                    throw new ArgumentException("The benchmark flag requires an existing absolute output folder.");
                if (Array.IndexOf(Arguments, "-offlineFilm") >= 0)
                    throw new ArgumentException("Offline film capture changes the clock and cannot run with a benchmark.");
                string supplied = Arguments[flagIndex + 1];
                if (!Path.IsPathFullyQualified(supplied) || !Directory.Exists(supplied))
                    throw new ArgumentException("The benchmark output must be an existing absolute folder.");
                outputFolder = Path.GetFullPath(supplied);
                if (File.Exists(Path.Combine(outputFolder, ReportName)) || File.Exists(Path.Combine(outputFolder, "native-arrival.png")))
                    throw new IOException("Benchmark output already exists. Select a fresh task folder to preserve the earlier run.");
            }
            catch (Exception error)
            {
                Debug.LogError("SPACE_DRAGON_NATIVE_BENCHMARK_ARGUMENT_ERROR " + error.Message);
                Application.Quit(2);
                validArguments = false;
            }
            if (!validArguments) yield break;

            Application.runInBackground = true;
            // Measure render headroom without the 60 Hz limiter or v-sync wait.
            if (HomeReview) QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = HomeReview ? -1 : 60;
            report.capturedUtc = DateTime.UtcNow.ToString("O");
            report.operatingSystem = SystemInfo.operatingSystem;
            report.processor = SystemInfo.processorType;
            report.batchMode = Application.isBatchMode;
            report.targetFrameRate = Application.targetFrameRate;
            report.vSyncCount = QualitySettings.vSyncCount;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                FinishFailure("A real graphics device is required; -nographics cannot benchmark rendering.");
                yield break;
            }

            // The shared Windows build starts at the title. Direct First Contact
            // builds already have the candidate and must not reload it.
            double readyDeadline = Time.realtimeSinceStartupAsDouble + 60;
            if (SceneManager.GetActiveScene().name == "FrontDoor")
            {
                if (!Application.CanStreamedLevelBeLoaded(ContactScene))
                {
                    FinishFailure("FirstContact is missing from this Windows build.");
                    yield break;
                }
                DontDestroyOnLoad(gameObject);
                AsyncOperation load;
                try { load = SceneManager.LoadSceneAsync(ContactScene, LoadSceneMode.Single); }
                catch (Exception error)
                {
                    FinishFailure("Failed to load FirstContact: " + error.Message);
                    yield break;
                }
                if (load == null)
                {
                    FinishFailure("Unity could not start loading FirstContact.");
                    yield break;
                }
                while (!load.isDone && Time.realtimeSinceStartupAsDouble < readyDeadline) yield return null;
                if (!load.isDone || SceneManager.GetActiveScene().name != ContactScene)
                {
                    FinishFailure(!load.isDone ? "FirstContact did not load within 60 seconds." :
                        "The loaded scene was not FirstContact.");
                    yield break;
                }
            }
            var experience = FindFirstObjectByType<FirstContactExperience>();
            if (experience == null)
            {
                FinishFailure("The First Contact candidate component is missing.");
                yield break;
            }
            while (!experience.IsVisualReady && Time.realtimeSinceStartupAsDouble < readyDeadline) yield return null;
            if (!experience.IsVisualReady)
            {
                report.snapshot = JsonUtility.FromJson<FirstContactRuntimeSnapshot>(experience.CaptureSnapshotJson());
                FinishFailure("The scene and its single reflection capture did not become ready within 60 seconds.");
                yield break;
            }

            experience.SetPaused(false);
            experience.SetBenchmarkMode(HomeReview ? "home" : "arrival");
            if (HomeReview)
            {
                if (!experience.HomeDetailReady)
                {
                    FinishFailure("The detailed home was missing or the player did not start at the desk.");
                    yield break;
                }
                report.scope = "Windows desk view inside the detailed home, uncapped, 1366 x 768. Full-minute frame intervals determine p95. The snapshot reports a rolling window.";
                report.requestedRunSeconds = 60;
                yield return new WaitForSecondsRealtime(2);
            }
            // Let the changed camera submit before starting a fresh, explicitly warmup-filtered sample.
            yield return null;
            experience.ResetMeasurement();
            var intervals = HomeReview ? new List<double>(4096) : null;
            double sampleStarted = Time.realtimeSinceStartupAsDouble, previous = sampleStarted;
            while (previous - sampleStarted < report.requestedRunSeconds)
            {
                yield return null;
                double now = Time.realtimeSinceStartupAsDouble;
                if (HomeReview)
                {
                    if (Screen.width != 1366 || Screen.height != 768 || Application.isBatchMode ||
                        !Application.isFocused || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                    {
                        FinishFailure("Home review needs a focused 1366 x 768 Direct3D 11 player for the full minute.");
                        yield break;
                    }
                    intervals.Add((now - previous) * 1000.0);
                }
                previous = now;
            }
            report.observedRunSeconds = previous - sampleStarted;
            report.snapshot = JsonUtility.FromJson<FirstContactRuntimeSnapshot>(experience.CaptureSnapshotJson());
            if (report.snapshot == null || !report.snapshot.ready || report.snapshot.paused || report.snapshot.performance == null ||
                report.snapshot.performance.frames == null || report.snapshot.performance.frames.sampleCount < 30)
            {
                FinishFailure("The sample was unready, paused, or contained fewer than 30 measured frames.");
                yield break;
            }
            if (report.snapshot.podRewardCount != 0 || report.snapshot.podOpened)
            {
                FinishFailure("Benchmark isolation failed: this run must not load or grant pod progress.");
                yield break;
            }

            if (HomeReview)
            {
                if (!experience.HomeDetailReady || !report.snapshot.benchmarkMode || report.snapshot.benchmarkShot != "home")
                {
                    FinishFailure("Home camera was not active.");
                    yield break;
                }
                // Preserve order locally so a long frame can be traced to its exact time.
                report.homeIntervalsMs = intervals.ToArray();
                intervals.Sort();
                report.homeFrameCount = intervals.Count;
                report.homeP95Ms = intervals[(int)Math.Ceiling(intervals.Count * .95) - 1];
                report.homeWithinBudget = report.homeP95Ms < 16.7;
                report.result = "PASS: home sample recorded. See homeWithinBudget for the frame-time verdict.";
                WriteReportAndQuit(0);
                yield break;
            }
            // This is a standalone Player, where end-of-frame coroutines run in batch mode.
            // Readback occurs after the saved measurement snapshot and cannot inflate its frame statistics.
            yield return new WaitForEndOfFrame();
            CaptureScreenshot();
            report.result = "PASS: bounded native measurement recorded";
            WriteReportAndQuit(0);
        }

        private void CaptureScreenshot()
        {
            Texture2D capture = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = null;
                capture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                capture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                capture.Apply(false);
                byte[] png = ImageConversion.EncodeToPNG(capture);
                using (var file = new FileStream(Path.Combine(outputFolder, "native-arrival.png"), FileMode.CreateNew, FileAccess.Write))
                    file.Write(png, 0, png.Length);
                report.screenshot = "native-arrival.png; captured after the measurement interval";
            }
            catch (Exception error) { report.screenshot = "NOT CAPTURED: " + error.Message; }
            finally
            {
                RenderTexture.active = previous;
                if (capture != null) Destroy(capture);
            }
        }

        private void FinishFailure(string reason)
        {
            report.result = "FAIL";
            report.failure = reason;
            WriteReportAndQuit(3);
        }

        private void WriteReportAndQuit(int exitCode)
        {
            try
            {
                string filePath = Path.Combine(outputFolder, ReportName);
                using (var file = new StreamWriter(new FileStream(filePath, FileMode.CreateNew, FileAccess.Write)))
                    file.Write(JsonUtility.ToJson(report, true));
                Debug.Log("SPACE_DRAGON_NATIVE_BENCHMARK " + report.result + " " + filePath);
            }
            catch (Exception error)
            {
                Debug.LogError("SPACE_DRAGON_NATIVE_BENCHMARK_WRITE_ERROR " + error.Message);
                exitCode = 4;
            }
            Application.Quit(exitCode);
        }
#else
        public static bool Requested => false;
        internal static bool HomeReview => false;
#endif
    }
}
