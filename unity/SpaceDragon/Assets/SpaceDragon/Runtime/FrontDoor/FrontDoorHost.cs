using System;
using System.IO;
using SpaceDragon.Campaign.Core;
using SpaceDragon.FirstContact;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace SpaceDragon.FrontDoor
{
    [DefaultExecutionOrder(-1000)]
    public sealed partial class FrontDoorHost : MonoBehaviour
    {
        const string TitleScene = "FrontDoor";
        const string SceneWarning = "Scene save unavailable. Your files are safe. Try Play again.";
        string SceneSlot => Path.Combine(root, "scenes", campaign.SlotId);
        bool sceneBlocked;
        const string Pref = "space-dragon.front-door.";
        FrontDoorCampaign campaign;
        FrontDoorRoute route;
        DoorPanel panel;
        string root, problem;
        int focus, rehearsal;
        bool inGame, loading, resuming, lessMotion, words, sound, retrySave;
        CursorLockMode oldLock;
        bool oldVisible;
        float oldTimeScale, retryAt;
        GameObject yard;
        AudioSource song;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name != TitleScene || FindObjectOfType<FrontDoorHost>() != null) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // The benchmark owns its scene load. Do not open a family campaign.
            if (FirstContactNativeBenchmark.Requested) return;
            if (SlotPhoto.StartRequested()) return;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-oscarCockpit") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-oscarCombat") >= 0)
            {
                SceneManager.LoadSceneAsync(DoorMenu.Scene(FrontDoorRoute.Dogfight), LoadSceneMode.Single);
                return;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-townDrive") >= 0)
            {
                SceneManager.LoadSceneAsync(DoorMenu.Scene(FrontDoorRoute.Drive), LoadSceneMode.Single);
                return;
            }
            // Only open the standalone chapter with an explicit chapter number.
            // StorySession then ignores saved progress and disables all checkpoint writes.
            var args = Environment.GetCommandLineArgs();
            int chapter = Array.IndexOf(args, "-storyChapter");
            if (Array.IndexOf(args, "-humPreview") >= 0 && chapter >= 0 &&
                chapter + 1 < args.Length && args[chapter + 1] == "1")
            {
                SceneManager.LoadSceneAsync(DoorMenu.Scene(FrontDoorRoute.Opening), LoadSceneMode.Single);
                return;
            }
            // The two scene pilots must run without menu input, title music or
            // a campaign slot. The Hum records the real title and day change.
            if (OfflineFilm.Requested("town-drive") || OfflineFilm.Requested("dogfight"))
            {
                var route = OfflineFilm.Requested("town-drive") ? FrontDoorRoute.Drive : FrontDoorRoute.Dogfight;
                SceneManager.LoadSceneAsync(DoorMenu.Scene(route), LoadSceneMode.Single);
                return;
            }
#endif
            var host = new GameObject("Space Dragon");
            DontDestroyOnLoad(host);
            host.AddComponent<FrontDoorHost>();
        }

        void Awake()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            string[] args = Environment.GetCommandLineArgs();
#else
            string[] args = Array.Empty<string>();
#endif
            root = Path.Combine(Application.persistentDataPath, "story");
            if (!PrepareRehearsal(args)) return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            filming = OfflineFilm.Requested("first-contact");
            if (filming)
            {
                // One disposable campaign. Never open or update a family slot.
                root = Path.Combine(Application.temporaryCachePath, "film-" + Guid.NewGuid().ToString("N"));
                Application.runInBackground = true;
            }
#endif
            sound = filming || rehearsal != 0 || PlayerPrefs.GetInt(Pref + "sound", 1) == 1;
            lessMotion = !filming && (rehearsal != 0 || PlayerPrefs.GetInt(Pref + "steady", 0) == 1);
            words = !filming && rehearsal == 0 && Array.IndexOf(args, "-frontDoorNoWords") < 0 &&
                    PlayerPrefs.GetInt(Pref + "words", 1) == 1;
            LoadPictures();
            song = gameObject.AddComponent<AudioSource>();
            song.playOnAwake = false;
            song.spatialBlend = 0;
            SceneManager.sceneLoaded += Arrived;
            OpenTitle();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= Arrived;
            StoryBridge.Clear();
            if (song != null && song.clip != null) Destroy(song.clip);
        }

        void OpenTitle()
        {
            if (yard == null)
            {
                yard = new GameObject("Backyard", typeof(Camera), typeof(AudioListener));
                var camera = yard.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.cullingMask = 0;
                camera.backgroundColor = new Color(.025f, .043f, .1f);
            }
            inGame = loading = resuming = retrySave = false;
            Time.timeScale = 1;
            AudioListener.pause = false;
            song.mute = false;
            AudioListener.volume = sound ? 1 : 0;
            Show(DoorPanel.Title);
            try
            {
                campaign = new FrontDoorCampaign(root);
                problem = campaign.NeedsRecovery ? "Save unreadable. Your old files are safe." :
                    sceneBlocked ? SceneWarning :
                    campaign.State?.Recovered == true ? "Recovered a backup" : null;
                Sing();
            }
            catch (Exception e) when (StorageError(e))
            {
                campaign = null;
                SaveWarning();
            }
        }

        // Initial title is opened in Awake. Subsequent titles are fresh single
        // scene loads. Launch's additive OrbitLab must never reset the host.
        void Arrived(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || !loading) return;
            if (scene.name == TitleScene)
            {
                StoryBridge.Clear();
                OpenTitle();
                return;
            }
            loading = false;
            inGame = true;
            Show(DoorPanel.Playing);
        }

        void Enter(FrontDoorRoute next, bool oscarTrial = false)
        {
            route = next;
            if (next == FrontDoorRoute.Dogfight)
            {
                var host = AppDomain.CurrentDomain;
                host.SetData("SpaceDragon.Oscar.Trial",oscarTrial);
                host.SetData("SpaceDragon.Oscar.Slot",oscarTrial ? null : campaign.SlotId);
                host.SetData("SpaceDragon.Oscar.Signal",campaign.State != null &&
                    (campaign.State.Completed("earth.1") || campaign.Title.Next == FrontDoorRoute.Home));
            }
            StoryBridge.Configure(SceneSlot, sound, lessMotion, next == FrontDoorRoute.Opening, rehearsal != 0);
            song.Stop();
            yard.SetActive(false);
            loading = true;
            SceneManager.LoadSceneAsync(DoorMenu.Scene(next), LoadSceneMode.Single);
        }

        void SaveProgress()
        {
            if (!inGame || campaign.Title.Next != route || !StoryBridge.Ready) return;
            switch (route)
            {
                case FrontDoorRoute.Opening:
                    if (StoryBridge.FinishedOpening) campaign.Record(route, FrontDoorMilestone.Map);
                    else if (StoryBridge.Pod) campaign.Record(route, FrontDoorMilestone.Pod);
                    break;
                case FrontDoorRoute.Blocks:
                    if (StoryBridge.Installed) campaign.Record(route, FrontDoorMilestone.Installed);
                    else if (StoryBridge.Assembly) campaign.Record(route, FrontDoorMilestone.Assembly);
                    break;
                case FrontDoorRoute.Drive:
                    if (StoryBridge.Returned) campaign.Record(route, FrontDoorMilestone.Returned);
                    else if (StoryBridge.Pickup) campaign.Record(route, FrontDoorMilestone.Pickup);
                    break;
            }
        }

        void Home()
        {
            // Leave the scene alive on failed writes. Its in-memory checkpoint
            // remains available for another tap on Home.
            // The recorder's fixed clock must keep ticking even on omitted
            // loading frames. This scripted return needs no pause panel.
            bool saved = !filming && panel == DoorPanel.Playing ? Pause() : TryCheckpoint();
            if (!saved) return;
            loading = true;
            SceneManager.LoadSceneAsync(TitleScene, LoadSceneMode.Single);
        }

        static bool StorageError(Exception e) => e is IOException || e is InvalidDataException ||
            e is UnauthorizedAccessException || e is NotSupportedException;

        // A scene must be durable before its campaign milestone can advance.
        // A failed attempt leaves the live scene available for play and retry.
        bool TryCheckpoint()
        {
            try
            {
                if (StoryBridge.Flush())
                {
                    SaveProgress();
                    if (retrySave) { retrySave = false; problem = null; }
                    return true;
                }
            }
            catch (Exception e) when (StorageError(e)) { }
            SaveWarning();
            return false;
        }

        void SaveWarning()
        {
            problem = "Could not save. Try again.";
            retrySave = true;
            retryAt = Time.realtimeSinceStartup + 2f;
            if (rehearsal != 0) Fail("storage");
        }

        void OnApplicationQuit()
        {
            if (!inGame || loading) return;
            if (!TryCheckpoint()) Debug.LogWarning("[FrontDoor] Checkpoint not written.");
        }

        void Show(DoorPanel next)
        {
            panel = next;
            focus = 0;
            if (panel != DoorPanel.Playing)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        bool Pause()
        {
            oldVisible = Cursor.visible;
            oldLock = Cursor.lockState;
            oldTimeScale = Time.timeScale;
            StoryBridge.SetPaused(true);
            AudioListener.pause = true;
            Time.timeScale = 0;
            Show(DoorPanel.Paused);
            return TryCheckpoint();
        }

        void Resume()
        {
            resuming = false;
            if (retrySave) TryCheckpoint();
            StoryBridge.SetPaused(false);
            Time.timeScale = oldTimeScale;
            AudioListener.pause = false;
            Cursor.lockState = oldLock;
            Cursor.visible = oldVisible;
            Show(DoorPanel.Playing);
        }

        void OptionsChanged()
        {
            AudioListener.volume = sound ? 1 : 0;
            StoryBridge.SetOptions(sound, lessMotion);
            if (rehearsal != 0) return;
            PlayerPrefs.SetInt(Pref + "sound", sound ? 1 : 0);
            PlayerPrefs.SetInt(Pref + "steady", lessMotion ? 1 : 0);
            PlayerPrefs.SetInt(Pref + "words", words ? 1 : 0);
            PlayerPrefs.Save();
        }

        void Select(DoorAction action)
        {
            if (action == DoorAction.None || loading) return;
            if (campaign == null) { OpenTitle(); return; }
            switch (action)
            {
                case DoorAction.Play:
                    if (inGame) { resuming = true; return; }
                    if (campaign.NeedsRecovery) { Show(DoorPanel.Options); return; }
                    var next = campaign.Title.Next;
                    if ((next == FrontDoorRoute.Opening || next == FrontDoorRoute.Blocks) &&
                        !FirstContactStorage.CanResumeStory(new StoryBridgeStore(SceneSlot), next == FrontDoorRoute.Blocks))
                    {
                        sceneBlocked = true;
                        problem = SceneWarning;
                        return;
                    }
                    if (sceneBlocked) { sceneBlocked = false; problem = null; }
                    campaign.Begin();
                    if (!Application.CanStreamedLevelBeLoaded(DoorMenu.Scene(campaign.Title.Next)))
                    {
                        problem = "This chapter continues in the Windows player.";
                        return;
                    }
                    if (retrySave) { retrySave = false; problem = null; }
                    if (campaign.Title.DayCard && panel != DoorPanel.Morning) Show(DoorPanel.Morning);
                    else { campaign.AcknowledgeDay(); Enter(campaign.Title.Next); }
                    break;
                case DoorAction.Options: Show(DoorPanel.Options); break;
                case DoorAction.Pause: Pause(); break;
                case DoorAction.Home: Home(); break;
                case DoorAction.Back:
                    var dest = DoorMenu.BackFrom(panel, inGame);
                    if (dest == DoorPanel.Playing) resuming = true;
                    else if (dest == DoorPanel.Paused && panel == DoorPanel.Playing) Pause();
                    else Show(dest);
                    break;
                case DoorAction.Sound:
                    sound = !sound;
                    OptionsChanged();
                    if (!inGame && sound) Sing();
                    break;
                case DoorAction.Motion: lessMotion = !lessMotion; OptionsChanged(); break;
                case DoorAction.Words: words = !words; OptionsChanged(); break;
                case DoorAction.Controls: Show(DoorPanel.Controls); break;
                case DoorAction.Practice: Show(DoorPanel.Practice); break;
                case DoorAction.Reset: Show(DoorPanel.Confirm); break;
                case DoorAction.Confirm:
                    if (panel != DoorPanel.Confirm || inGame) return;
                    campaign.StartOver();
                    sceneBlocked = false;
                    OpenTitle();
                    break;
                case DoorAction.Playground: Enter(FrontDoorRoute.Playground); break;
                case DoorAction.Arena: Enter(FrontDoorRoute.Arena); break;
                case DoorAction.Relay: Enter(FrontDoorRoute.Relay); break;
                case DoorAction.Dogfight: Enter(FrontDoorRoute.Dogfight); break;
                case DoorAction.Launch: Enter(FrontDoorRoute.Launch); break;
                case DoorAction.Quit: Application.Quit(); break;
            }
        }

        void Update()
        {
            try
            {
                // The first software run plays the entire chapter, clamping
                // each frame to 1/15 s. Leave the runner a minute to collect
                // the failure before its 22-minute process deadline.
                if (rehearsal != 0 && Time.realtimeSinceStartup > (rehearsal == 1 ? 1260 : 180)) { Fail("timeout"); return; }
                if (loading) return;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                if (!inGame && panel == DoorPanel.Title && Keyboard.current?.f8Key.wasPressedThisFrame == true
                    && Array.IndexOf(Environment.GetCommandLineArgs(), "-noAI") < 0
                    && Application.CanStreamedLevelBeLoaded(DoorMenu.Scene(FrontDoorRoute.Dogfight)))
                {
                    Enter(FrontDoorRoute.Dogfight,true);
                    return;
                }
#endif
                // A replacement by another session, or a failed initial read,
                // permanently protects this handle. Reopen from the title.
                // Transient write failures still retry in the running scene.
                if (inGame && StoryBridge.SaveBlocked)
                {
                    sceneBlocked = true;
                    loading = true;
                    SceneManager.LoadSceneAsync(TitleScene, LoadSceneMode.Single);
                    return;
                }
                if (resuming)
                {
                    // Consume the whole menu gesture before enabling the scene.
                    if (Keyboard.current?.escapeKey.isPressed != true &&
                        Keyboard.current?.enterKey.isPressed != true &&
                        Keyboard.current?.spaceKey.isPressed != true &&
                        Gamepad.current?.buttonEast.isPressed != true &&
                        Gamepad.current?.startButton.isPressed != true &&
                        Gamepad.current?.buttonSouth.isPressed != true &&
                        Mouse.current?.leftButton.isPressed != true) Resume();
                    return;
                }
                if (panel == DoorPanel.Playing && StoryBridge.Ready)
                {
                    if (!retrySave && StoryBridge.WritePending) SaveWarning();
                    if (!retrySave) SaveProgress();
                    else if (Time.realtimeSinceStartup >= retryAt) TryCheckpoint();
                    if (!retrySave && (route == FrontDoorRoute.Opening || route == FrontDoorRoute.Blocks ||
                        route == FrontDoorRoute.Drive) && campaign.Title.Next != route)
                    {
                        Home();
                        return;
                    }
                }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (filming) { FilmOpening(); return; }
#endif
                if (rehearsal != 0) Rehearse();
                else ReadInput();
            }
            catch (Exception e) when (StorageError(e)) { SaveWarning(); }
        }

        bool filming;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        int titleStep, sunriseFrame;
        void FilmOpening()
        {
            if (!PicturesReady || problem != null || campaign == null || campaign.NeedsRecovery)
            {
                OfflineFilm.Fail("Missing title pictures or disposable save");
                return;
            }
            if (inGame || Time.frameCount < 10) return;
            if (titleStep == 0)
            {
                if (panel != DoorPanel.Title || campaign.Title.Started)
                {
                    OfflineFilm.Fail("Expected a fresh title");
                    return;
                }
                OfflineFilm.Begin();
                OfflineFilm.Mark("title");
                titleStep = 1;
            }
            else if (titleStep == 1 && OfflineFilm.Frame >= 120)
            {
                OfflineFilm.Pause();
                Select(DoorAction.Play);
                titleStep = 2;
            }
            else if (titleStep == 2)
            {
                var title = campaign.Title;
                if (!title.DayCard || title.Day != 2 || title.Next != FrontDoorRoute.Blocks ||
                    title.Notes != 1 || title.Pieces != 1)
                {
                    OfflineFilm.Fail("Missing campaign sunrise");
                    return;
                }
                Select(DoorAction.Play);
                if (panel != DoorPanel.Morning) { OfflineFilm.Fail("Missing morning card"); return; }
                OfflineFilm.Resume();
                OfflineFilm.Mark("day-2");
                sunriseFrame = OfflineFilm.Frame;
                titleStep = 3;
            }
            else if (titleStep == 3 && OfflineFilm.Frame - sunriseFrame >= 119)
            {
                OfflineFilm.Complete();
                titleStep = 4;
            }
        }
#endif

        void OnApplicationFocus(bool focused)
        {
            if (!focused && inGame && !loading && panel == DoorPanel.Playing &&
                route == FrontDoorRoute.Opening && !Application.runInBackground) Pause();
        }

        void ReadInput()
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            if (keys?.escapeKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true ||
                (panel != DoorPanel.Playing && pad?.buttonEast.wasPressedThisFrame == true))
            {
                if (panel != DoorPanel.Playing || !StoryBridge.ViewOpen) Select(DoorAction.Back);
                return;
            }
            var buttons = DoorMenu.Buttons(panel, inGame);
            var mouse = Mouse.current;
            if (mouse != null && Cursor.lockState != CursorLockMode.Locked)
            {
                var pos = mouse.position.ReadValue();
                var local = new Vector2(pos.x - Screen.width / 2f, Screen.height / 2f - pos.y) / Scale;
                var hit = DoorMenu.Hit(panel, inGame, local.x + 640, local.y + 360);
                if (hit != DoorAction.None && mouse.leftButton.wasPressedThisFrame) { Select(hit); return; }
                if (mouse.delta.ReadValue().sqrMagnitude > 0)
                    for (int i = 0; i < buttons.Length; ++i)
                        if (buttons[i].Action == hit) focus = i;
            }
            if (panel == DoorPanel.Playing) return;
            if (keys?.rightArrowKey.wasPressedThisFrame == true || keys?.downArrowKey.wasPressedThisFrame == true ||
                keys?.tabKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true ||
                pad?.dpad.down.wasPressedThisFrame == true) focus = (focus + 1) % buttons.Length;
            if (keys?.leftArrowKey.wasPressedThisFrame == true || keys?.upArrowKey.wasPressedThisFrame == true ||
                pad?.dpad.left.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true)
                focus = (focus + buttons.Length - 1) % buttons.Length;
            if (keys?.enterKey.wasPressedThisFrame == true || keys?.spaceKey.wasPressedThisFrame == true ||
                pad?.buttonSouth.wasPressedThisFrame == true) Select(buttons[focus].Action);
        }
    }
}
