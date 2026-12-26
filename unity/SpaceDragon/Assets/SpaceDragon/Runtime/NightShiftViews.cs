#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDragon.FirstContact
{
    // Explicit Windows picture run. No component in saved scenes, no input synthesis,
    // no camera or model clones. Use the player's existing rendering pipeline.
    [DefaultExecutionOrder(30000)]
    public sealed class NightShiftViews : MonoBehaviour
    {
        private const string Flag = "-nightShiftViews";
        private MonoBehaviour controller;
        private Camera lens;
        private Func<bool> ready;
        private Action<NightShiftViews> compose;
        private Action<Vector3> refresh;
        private string directory;
        private readonly Report report = new Report();

        [Serializable] private sealed class Report
        {
            public string scene, buildGuid, unity, device, error;
            public int width, height;
            public bool success;
            public List<Shot> views = new List<Shot>();
        }

        [Serializable] private sealed class Shot
        {
            public string slot, subject, file;
            public int version;
            public Vector3 eye, target, euler;
            public float verticalFov;
        }

        // AfterSceneLoad precedes Start, so the adapters can inject memory-only
        // stores before a controller reads its first checkpoint.
        public static T Requested<T>() where T : MonoBehaviour
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Flag);
            if (at < 0) return null;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var owner = root.GetComponentInChildren<T>();
                if (owner == null) continue;
                foreach (var other in new[] { "-phase0Probe", "-phase0Route", "-phase0Journey", "-journeySmoke",
                    "-frontDoorRehearsal", "--space-dragon-benchmark" })
                {
                    if (Array.IndexOf(args, other) < 0) continue;
                    owner.enabled = false;
                    Debug.LogError("SPACE_DRAGON_VIEWS_ERROR Run " + Flag + " separately from " + other);
                    Application.Quit(2);
                    return null;
                }
                return owner;
            }
            return null;
        }

        public static void Schedule(MonoBehaviour owner, Camera camera, Func<bool> isReady,
            Action<NightShiftViews> composeViews, Action<Vector3> refreshView = null)
        {
            Application.runInBackground = true;
            var run = owner.gameObject.AddComponent<NightShiftViews>();
            run.controller = owner;
            run.lens = camera;
            run.ready = isReady;
            run.compose = composeViews;
            run.refresh = refreshView;
        }

        public void Add(string slot, string angle, Transform subject, Vector3 eye, Vector3 target,
            float fov, string label = null)
        {
            if (subject == null || !subject.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Missing active subject " + slot);
            int version = 0;
            foreach (var group in subject.GetComponentsInChildren<LODGroup>())
                if (group.enabled && group.name == slot + ".v1(Clone)") version = 1;
            report.views.Add(new Shot
            {
                slot = slot, file = slot + "-" + angle + ".png", subject = label ?? subject.name,
                version = version, eye = eye, target = target, verticalFov = fov
            });
        }

        // Run after normal controller Start, before it polls controls or draws its HUD.
        private IEnumerator Start()
        {
            controller.enabled = false;
            Time.timeScale = 0;
            var run = Capture();
            while (true)
            {
                try { if (!run.MoveNext()) break; }
                catch (Exception error)
                {
                    report.error = error.ToString();
                    break;
                }
                yield return run.Current;
            }
            report.success = report.error == null;
            string summary = JsonUtility.ToJson(report);
            if (directory != null)
            {
                try
                {
                    using var file = new StreamWriter(File.Open(Path.Combine(directory, report.scene + "-views.json"),
                        FileMode.CreateNew, FileAccess.Write));
                    file.WriteLine(summary);
                }
                catch (Exception error)
                {
                    report.success = false;
                    report.error += " " + error.Message;
                    summary = JsonUtility.ToJson(report);
                }
            }
            Debug.Log("SPACE_DRAGON_VIEWS " + summary);
            Application.Quit(report.success ? 0 : 1);
        }

        private IEnumerator Capture()
        {
            report.scene = gameObject.scene.name;
            report.buildGuid = Application.buildGUID;
            report.unity = Application.unityVersion;
            report.device = SystemInfo.graphicsDeviceName;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, Flag) + 1;
            if (index >= args.Length || !Path.IsPathFullyQualified(args[index]))
                throw new ArgumentException(Flag + " requires an absolute output directory.");
            directory = Directory.CreateDirectory(args[index]).FullName;
            if (lens == null || !lens.isActiveAndEnabled || Application.isBatchMode ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("A visible graphics player and active scene camera are required.");

            double deadline = Time.realtimeSinceStartupAsDouble + 60;
            while (!ready())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException("Scene not ready");
                yield return null;
            }
            compose(this);
            if (report.views.Count == 0) throw new InvalidOperationException("No subjects were found.");
            var end = new WaitForEndOfFrame();
            for (int i = 0; i < 8; i++) yield return end;
            report.width = Screen.width;
            report.height = Screen.height;
            foreach (var shot in report.views)
            {
                var rotation = Quaternion.LookRotation(shot.target - shot.eye, Vector3.up);
                lens.transform.SetPositionAndRotation(shot.eye, rotation);
                lens.fieldOfView = shot.verticalFov;
                refresh?.Invoke(shot.eye);
                for (int i = 0; i < 5; i++) yield return end;
                if (Screen.width != report.width || Screen.height != report.height ||
                    Vector3.Distance(lens.transform.position, shot.eye) > .001f ||
                    Quaternion.Angle(lens.transform.rotation, rotation) > .1f ||
                    Mathf.Abs(lens.fieldOfView - shot.verticalFov) > .01f)
                    throw new InvalidOperationException("Camera changed before " + shot.file);
                shot.euler = lens.transform.eulerAngles;
                WriteFrame(shot.file);
            }
        }

        private void WriteFrame(string name)
        {
            // Match Town Drive's journey photos. ScreenCapture is not installed
            // in this project. Read the composited player after URP postprocessing.
            var image = new Texture2D(report.width, report.height, TextureFormat.RGB24, false);
            try
            {
                image.ReadPixels(new Rect(0, 0, report.width, report.height), 0, 0, false);
                image.Apply(false);
                // An occluded swap chain can return a black system buffer
                // without throwing. Never let a blank capture pass review.
                var pixels = image.GetPixels32();
                bool visible = false;
                for (int i = 0; i < pixels.Length; i += 31)
                {
                    var pixel = pixels[i];
                    if (pixel.r < 16 && pixel.g < 16 && pixel.b < 16) continue;
                    visible = true;
                    break;
                }
                if (!visible) throw new InvalidOperationException("Empty player frame. Keep the review window visible.");
                byte[] png = image.EncodeToPNG();
                using var output = File.Open(Path.Combine(directory, name), FileMode.CreateNew, FileAccess.Write);
                output.Write(png, 0, png.Length);
            }
            finally { Destroy(image); }
        }
    }
}
#endif
