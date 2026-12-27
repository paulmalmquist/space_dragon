#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    internal abstract partial class StoryStage
    {
        // Only the first disposable Windows rehearsal records live cadence.
        // LateUpdate samples a monotonic wall clock. The chapter's own clock
        // slows for some scenes and clamps slow frames, hiding real hitches.
        [Serializable]
        private struct Interval
        {
            public int beat, frame;
            public double ms;
            public float scale;
        }

        [Serializable]
        private sealed class Timing
        {
            public string build = Application.buildGUID;
            public string platform = Application.platform.ToString();
            public string graphics = SystemInfo.graphicsDeviceType.ToString();
            public string renderer = SystemInfo.graphicsDeviceName;
            public int width = Screen.width, height = Screen.height;
            public int cap = Application.targetFrameRate, vsync = QualitySettings.vSyncCount;
            public bool invalid;
            public List<Interval> frames = new List<Interval>(32768);
        }

        private bool checkedTiming;
        private Timing timing;
        private string timingFile;
        private double lastSample;
        private int lastBeat;

        private void LateUpdate()
        {
            if (!checkedTiming)
            {
                checkedTiming = true;
                string[] args = Environment.GetCommandLineArgs();
                int step = Array.IndexOf(args, "-frontDoorRehearsal");
                if (step < 0 || step + 1 >= args.Length || args[step + 1] != "1" ||
                    Array.IndexOf(args, "-humTiming") < 0) return;
                string folder = Environment.GetEnvironmentVariable("SD_FRONT_DOOR_OUTPUT");
                if (string.IsNullOrEmpty(folder) || !Path.IsPathFullyQualified(folder) ||
                    !Directory.Exists(folder)) return;
                timingFile = Path.Combine(folder, "hum-frames.json");
                timing = new Timing();
            }
            if (timing == null || !ready || beat < 0) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (paused || Time.timeScale != 1 || Time.captureDeltaTime != 0 || offline || Watched ||
                !auto || Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                Screen.width != timing.width || Screen.height != timing.height ||
                Application.targetFrameRate != timing.cap || QualitySettings.vSyncCount != timing.vsync)
                timing.invalid = true;

            // Attribute the interval to the frame just submitted. Keep cuts,
            // stalls and adaptive render-scale changes in the sample.
            if (lastSample > 0)
                timing.frames.Add(new Interval { beat = lastBeat, frame = Time.frameCount - 1,
                    ms = (now - lastSample) * 1000, scale = lastScale });
            lastSample = now;
            lastBeat = beat;
            lastScale = look.Scale;
        }

        private float lastScale;

        private void OnDisable()
        {
            if (timing == null) return;
            // The host pauses and unloads the scene after Goodnight. Never
            // serialize between frames or replace a previous run's evidence.
            var completed = timing;
            timing = null;
            try
            {
                using var stream = new FileStream(timingFile, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                using var writer = new StreamWriter(stream);
                writer.Write(JsonUtility.ToJson(completed));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError("[FrontDoor] FAIL chapter timing output");
            }
        }
    }
}
#endif
