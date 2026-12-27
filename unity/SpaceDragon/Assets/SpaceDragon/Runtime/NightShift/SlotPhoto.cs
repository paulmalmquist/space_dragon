#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDragon
{
    // One isolated Windows process per version. The scene provides a real
    // traffic or enemy root after its normal appearance and pose are bound.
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

        static SlotPhoto instance;
        public static bool Active => instance != null;
        public static bool Wants(string slot) => Active && instance.photo.slot == slot && instance.subject == null;

        readonly View photo = new View();
        Transform subject;
        Camera lens;
        string folder;
        bool reverse, exposing;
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
                if ((!fighter && slot != "traffic.sedan" && slot != "traffic.suv" && slot != "traffic.van") ||
                    !Path.IsPathFullyQualified(output) || !Directory.Exists(output) ||
                    File.Exists(Path.Combine(output, "frame.png")) || File.Exists(Path.Combine(output, "view.json")) ||
                    Array.IndexOf(args, "-offlineFilm") >= 0 || !Application.CanStreamedLevelBeLoaded(scene))
                    throw new ArgumentException();
                bool candidate = Array.IndexOf(args, "-nightShiftSlot") >= 0;
                if (NightShiftReview.Selected != (candidate ? slot : null)) throw new InvalidOperationException();

                var host = new GameObject("Fixed review view");
                DontDestroyOnLoad(host);
                instance = host.AddComponent<SlotPhoto>();
                instance.photo.slot = slot;
                instance.photo.scene = scene;
                instance.folder = output;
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
            if (replaced != (NightShiftReview.Selected == slot) || camera == null || model == null ||
                string.IsNullOrEmpty(id) || SceneManager.GetActiveScene().name != instance.photo.scene)
            {
                Stop("mount");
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
            bool fighter = photo.scene == "Dogfight";
            Vector3 focus = subject.position + Vector3.up * (fighter ? 0 : 1);
            Vector3 offset = fighter ? new Vector3(7, 5, -12) : new Vector3(-3.9f, 1.65f, 5);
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
                if (!subject.gameObject.activeInHierarchy || !lens.isActiveAndEnabled || lens.targetTexture != null ||
                    !Array.Exists(subject.GetComponentsInChildren<Renderer>(), r => r.enabled && r.isVisible))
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
