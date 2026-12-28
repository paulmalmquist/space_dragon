#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDragon
{
    // One isolated Windows process per version. The scene provides a real
    // traffic, enemy or street prop root after its normal appearance and pose are bound.
    // Aim from that pivot, never from the new mesh's (different) bounds.
    [DefaultExecutionOrder(30000)]
    public sealed class SlotPhoto : MonoBehaviour
    {
        [Serializable] sealed class View
        {
            public string slot, id, scene, guid, engine, graphicsApi;
            public bool replaced;
            public Vector3 position, angle, eye, direction;
            public float fov;
        }

        // Where the camera stands from the point it looks at, and how high that point is, in the
        // model's own space (z is its front). tools/screenshot_judge/views.py reads these lines
        // to find the floor in each picture.
        static readonly Dictionary<string, (Vector3 offset, float height)> Views = new Dictionary<string, (Vector3, float)>(StringComparer.Ordinal)
        {
            ["traffic.sedan"] = (new Vector3(-3.9f, 1.65f, 5), 1),
            ["traffic.suv"] = (new Vector3(-3.9f, 1.65f, 5), 1),
            ["traffic.van"] = (new Vector3(-3.9f, 1.65f, 5), 1),
            ["dogfight.fighter"] = (new Vector3(7, 5, -12), 0),
            ["street.mailbox"] = (new Vector3(-1.5f, .8f, 2.9f), .72f),
            ["street.bin"] = (new Vector3(-1.4f, .9f, 2.7f), .45f),
            ["street.pole"] = (new Vector3(-6, -1.9f, 12), 3.6f),
            ["street.fence"] = (new Vector3(-2, .8f, 4.6f), .7f),
            ["garden.fence"] = (new Vector3(-4, -.9f, 9.5f), 2.5f)
        };

        // The street's props are in the player only while they're switched on. The old shapes
        // are what -oldStreetProps shows, so for these the plain run is the candidate.
        static bool Street(string slot) => slot.StartsWith("street.", StringComparison.Ordinal) || slot == "garden.fence";

        static SlotPhoto instance;
        public static bool Active => instance != null;
        public static bool Wants(string slot) => Active && instance.photo.slot == slot && instance.subject == null;

        readonly View photo = new View();
        Transform subject;
        Camera lens;
        string folder;
        bool candidate, reverse, exposing;
        double deadline;

        public static bool StartRequested()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-slotPhoto");
            if (index < 0) return false;
            try
            {
                string slot = args[index + 1];
                string output = args[index + 2];
                bool fighter = slot == "dogfight.fighter";
                string scene = fighter ? "Dogfight" : "TownDrive";
                if (!Views.ContainsKey(slot) || !Path.IsPathFullyQualified(output) || !Directory.Exists(output) ||
                    File.Exists(Path.Combine(output, "frame.png")) || File.Exists(Path.Combine(output, "view.json")) ||
                    Array.IndexOf(args, "-offlineFilm") >= 0 || !Application.CanStreamedLevelBeLoaded(scene))
                    throw new ArgumentException();
                bool review = Array.IndexOf(args, "-nightShiftSlot") >= 0;
                int old = Array.IndexOf(args, "-oldStreetProps");
                if (NightShiftReview.Selected != (review ? slot : null) || (Street(slot) ? review : old >= 0) ||
                    (old >= 0 && (old + 1 >= args.Length || args[old + 1] != slot))) throw new InvalidOperationException();

                var host = new GameObject("Fixed review view");
                DontDestroyOnLoad(host);
                instance = host.AddComponent<SlotPhoto>();
                instance.photo.slot = slot;
                instance.photo.scene = scene;
                instance.folder = output;
                instance.candidate = Street(slot) ? old < 0 : review;
                instance.reverse = Array.IndexOf(args, "-slotReverse") >= 0;
                instance.deadline = Time.realtimeSinceStartupAsDouble + 90;
                Application.runInBackground = true;
                Time.captureFramerate = 60;
                UnityEngine.Random.InitState(7207);
                SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            }
            catch (Exception) { Stop("launch"); }
            return true;
        }

        public static void Subject(string slot, string id, Transform model, Camera camera, bool replaced)
        {
            if (!Wants(slot)) return;
            if (replaced != instance.candidate || camera == null || model == null ||
                string.IsNullOrEmpty(id) || SceneManager.GetActiveScene().name != instance.photo.scene)
            {
                // A street prop that's switched off isn't in the player, so it has no new model to show.
                Stop(Street(slot) && instance.candidate && !replaced ? "off" : "mount");
                return;
            }
            instance.subject = model;
            instance.lens = camera;
            instance.photo.id = id;
            instance.photo.replaced = replaced;
        }

        void LateUpdate()
        {
            if (exposing) return;
            if (Time.realtimeSinceStartupAsDouble > deadline) { Stop("timeout"); return; }
            if (subject == null || lens == null) return;
            exposing = true;
            var (offset, height) = Views[photo.slot];
            Vector3 focus = subject.position + Vector3.up * height;
            if (reverse) { offset.x = -offset.x; offset.z = -offset.z; }
            lens.transform.position = focus + subject.rotation * offset;
            lens.transform.LookAt(focus, Vector3.up);
            lens.fieldOfView = 35;
            lens.enabled = true;
            StartCoroutine(Expose());
        }

        IEnumerator Expose()
        {
            yield return new WaitForEndOfFrame();
            try
            {
                // The street's old shapes are part of one big mesh, so there's nothing of their own to look for.
                bool shared = Street(photo.slot) && !photo.replaced;
                if (!subject.gameObject.activeInHierarchy || !lens.isActiveAndEnabled || lens.targetTexture != null ||
                    (!shared && !Array.Exists(subject.GetComponentsInChildren<Renderer>(), r => r.enabled && r.isVisible)))
                    throw new InvalidOperationException();
                photo.guid = Application.buildGUID;
                photo.engine = Application.unityVersion;
                photo.graphicsApi = SystemInfo.graphicsDeviceType.ToString();
                photo.position = subject.position;
                photo.angle = subject.eulerAngles;
                photo.eye = lens.transform.position;
                photo.direction = lens.transform.forward;
                photo.fov = lens.fieldOfView;
                var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0, false);
                File.WriteAllBytes(Path.Combine(folder, "frame.png"), frame.EncodeToPNG());
                Destroy(frame);
                File.WriteAllText(Path.Combine(folder, "view.json"), JsonUtility.ToJson(photo));
                Application.Quit(0);
            }
            catch (Exception) { Stop("frame"); }
        }

        static void Stop(string reason)
        {
            Debug.LogError("Slot photo stopped at " + reason);
            Application.Quit(1);
        }
    }
}
#endif
