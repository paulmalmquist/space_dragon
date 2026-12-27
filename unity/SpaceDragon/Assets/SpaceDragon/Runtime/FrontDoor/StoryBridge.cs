using System;
using System.Collections.Generic;
using System.IO;
using SpaceDragon.Campaign.Core;
using SpaceDragon.FirstContact;
using SpaceDragon.LaunchLab;
using SpaceDragon.TownDrive.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDragon.FrontDoor
{
    /// <summary>One hosted scene at a time. Never infer a reward from loading
    /// a scene, a raw preference, a practice run or an unverified save.</summary>
    public static class StoryBridge
    {
        private static StoryBridgeStore store;
        private static FirstContactExperience contact;
        private static TownDriveExperience drive;
        private static LaunchLabExperience launch;
        private static bool sound, lessMotion, opening, rehearse, returned, bound, paused;
        private static readonly List<MonoBehaviour> suspended = new List<MonoBehaviour>();

        public static bool Ready => bound && (contact != null ? contact.StoryReady :
            drive == null || drive.StoryReady);
        private static FirstContactProgress Checkpoint =>
            contact != null && contact.StoryReady ? contact.StoryCheckpoint : null;
        public static bool ViewOpen => contact != null && contact.StoryViewOpen;
        public static bool AtMap => Map && Checkpoint.Stage == BlocksStage.Map;
        public static bool PlayableMap => AtMap && contact.StoryMapReady;
        public static bool Pod => Checkpoint?.PodOpened == true;
        public static bool Map => Checkpoint?.MapOnline == true;
        public static bool FinishedOpening => Checkpoint?.OpeningComplete == true;
        public static bool SaveBlocked => contact != null && contact.StorySaveBlocked;
        public static bool WritePending => contact != null && contact.StoryWritePending;
        public static int StoryBeat => contact != null ? contact.StoryBeat : -1;
        public static float StoryBeatSeconds => contact != null ? contact.StoryBeatSeconds : 0;
        public static bool Assembly => Checkpoint?.CarryingAssembly == true;
        public static bool Installed => Checkpoint?.InstallCount == 1 && Checkpoint.SosNotesRestored == 1;
        public static bool Pickup => drive != null && drive.StoryReady && drive.Session.Find.Saved;
        public static bool Returned => Pickup && returned;

        public static void Configure(string slot, bool sound, bool lessMotion, bool playOpening, bool rehearseOpening = false)
        {
            Clear();
            store = new StoryBridgeStore(slot);
            opening = playOpening;
            rehearse = rehearseOpening;
            SetOptions(sound, lessMotion);
            SceneManager.sceneLoaded += Bind;
        }

        // Unity invokes sceneLoaded after Awake and before Start. Inject the
        // store before either scene can read the standalone PlayerPrefs.
        private static void Bind(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            SceneManager.sceneLoaded -= Bind;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (contact == null) contact = root.GetComponentInChildren<FirstContactExperience>(true);
                if (drive == null) drive = root.GetComponentInChildren<TownDriveExperience>(true);
                if (launch == null) launch = root.GetComponentInChildren<LaunchLabExperience>(true);
            }
            if (contact != null) contact.UseStorySlot(store, sound, lessMotion, opening, rehearse, AvoidPause);
            if (drive != null)
            {
                drive.UseStorySlot(store, lessMotion, RecordReturn, AvoidPause);
                try { returned = store.Returned; }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                {
                    Debug.LogWarning("The previous trip home could not be verified.");
                }
            }
            if (launch != null) SetOptions(sound, lessMotion);
            bound = true;
        }

        // Keep native help, replay and driving controls reachable. The picture
        // is in a centered 16:9 frame while scene HUDs use physical pixels.
        private static Rect AvoidPause(Rect controls)
        {
            var button = DoorMenu.Buttons(DoorPanel.Playing, true)[0];
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float size = button.Size * scale;
            var picture = new Rect(Screen.width * .5f + (button.X - 640) * scale - size * .5f,
                Screen.height * .5f + (button.Y - 360) * scale - size * .5f, size, size);
            if (controls.Overlaps(picture)) controls.y = picture.yMax + 6;
            return controls;
        }

        private static bool RecordReturn()
        {
            if (!Pickup) return false;
            if (returned) return true;
            try
            {
                store.MarkReturn();
                returned = true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
            {
                Debug.LogWarning("The trip home could not be verified.");
            }
            return returned;
        }

        public static void SetOptions(bool sound, bool lessMotion)
        {
            StoryBridge.sound = sound;
            StoryBridge.lessMotion = lessMotion;
            if (contact != null) contact.SetStoryOptions(sound, lessMotion);
            if (drive != null) drive.SetStoryMotion(lessMotion);
            if (launch != null)
            {
                launch.SetSoundEnabled(sound ? "true" : "false");
                launch.SetReducedMotion(lessMotion ? "true" : "false");
            }
        }

        public static void SetPaused(bool value)
        {
            if (!bound || paused == value) return;
            paused = value;
            // These games intentionally use unscaled time and draw their own
            // controls. Freeze the scene's scripts too, leaving the persistent
            // front door, cameras and engine components alone.
            if (launch != null) launch.SetPaused(value);
            if (value)
            {
                // The host checkpoints once the pause controls are available.
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var script in root.GetComponentsInChildren<MonoBehaviour>())
                {
                    if (script == null || !script.enabled ||
                        script.GetType().Namespace?.StartsWith("SpaceDragon.", StringComparison.Ordinal) != true) continue;
                    suspended.Add(script);
                    script.enabled = false;
                }
            }
            else
            {
                foreach (var script in suspended) if (script != null) script.enabled = true;
                suspended.Clear();
                if (contact != null) contact.ResumeStory();
                if (drive != null) drive.Resume();
            }
        }

        public static bool Flush() => (contact == null || contact.FlushStory()) &&
            (drive == null || drive.FlushStory());

        public static void Clear()
        {
            SceneManager.sceneLoaded -= Bind;
            suspended.Clear();
            contact = null;
            drive = null;
            launch = null;
            store = null;
            bound = returned = opening = rehearse = paused = false;
        }
    }
}
