#if UNITY_EDITOR && UNITY_6000_0_OR_NEWER
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace SpaceDragon.FirstContact
{
    // One graphical Editor process per take. Leave the Game view rendering:
    // Peeking and Filming both wait for an actual end-of-frame.
    // -executeMethod SpaceDragon.FirstContact.StoryPlayReview.Run -storyBeat 2
    //   -storyReview idle|press -storyPeek <fresh directory>
    //   -storyReview film -storyAuto 1 -storyFilm 12 -storyFrom 20 -storyUntil 80 -storyOut <fresh directory>
    public static class StoryPlayReview
    {
        const string KeyName = "SpaceDragon.PodReview";
        const string Scene = "Assets/SpaceDragon/Generated/FirstContact.unity";
        internal static string Mode { get; private set; }
        internal static Keyboard Keys { get; private set; }
        static InputSettings original;
        static string ModeArg => StoryShots.Argument("-storyReview");
        static string Folder => StoryShots.Argument(ModeArg == "film" ? "-storyOut" : "-storyPeek");

        public static void Run()
        {
            try
            {
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || EditorApplication.isPlayingOrWillChangePlaymode ||
                    Array.IndexOf(Environment.GetCommandLineArgs(), "-quit") >= 0)
                    throw new InvalidOperationException("Use a graphical Editor without -quit for frame readback.");
                if (StoryShots.Argument("-storyBeat") != "2" || StoryShots.Argument("-storySnap") != null ||
                    (ModeArg != "idle" && ModeArg != "press" && ModeArg != "film"))
                    throw new ArgumentException("Expected -storyBeat 2 and -storyReview idle, press or film.");
                if (ModeArg == "film")
                {
                    if (StoryShots.Argument("-storyFilm") != "12" || StoryShots.Argument("-storyAuto") != "1" ||
                        StoryShots.Argument("-storyFrom") != "20" || StoryShots.Argument("-storyUntil") != "80")
                        throw new ArgumentException("Expected the 12 fps automatic take from 20 to 80 seconds.");
                }
                else if (StoryShots.Argument("-storyFilm") != null || StoryShots.Argument("-storyAuto") != null)
                    throw new ArgumentException("Use -storyPeek alone for live play.");
                if (string.IsNullOrWhiteSpace(Folder) || !Path.IsPathFullyQualified(Folder))
                    throw new ArgumentException("Supply an absolute output directory.");
                Directory.CreateDirectory(Folder);
                if (File.Exists(Path.Combine(Folder, "cues.txt")) || File.Exists(Path.Combine(Folder, "sound.txt")) ||
                    Directory.GetFiles(Folder, "*.jpg").Length > 0)
                    throw new IOException("A previous take already exists here.");
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("An open scene is unsaved.");
                EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
                SessionState.SetBool(KeyName, true);
                SessionState.SetBool(KeyName + ".ok", false);
                SessionState.SetFloat(KeyName + ".deadline", (float)EditorApplication.timeSinceStartup + 480);
                Subscribe();
                EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(2); }
        }

        [InitializeOnLoadMethod]
        static void Subscribe()
        {
            if (!SessionState.GetBool(KeyName, false)) return;
            EditorApplication.playModeStateChanged -= Changed;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.update -= Watch;
            EditorApplication.update += Watch;
        }

        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < SessionState.GetFloat(KeyName + ".deadline", 0)) return;
            Debug.LogError("Story review timed out waiting for the rendered take.");
            End(false);
        }

        static void Changed(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                Mode = ModeArg;
                if (!Application.isBatchMode) EditorApplication.ExecuteMenuItem("Window/General/Game");
                Application.runInBackground = true;
                if (Mode == "press")
                {
                    // The graphical batch Editor has no focused Game tab. Use a
                    // temporary settings instance so the project never changes.
                    original = InputSystem.settings;
                    var isolated = UnityEngine.Object.Instantiate(original);
                    isolated.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    isolated.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings = isolated;
                    InputSystem.RegisterLayout(@"{""name"":""PodReviewKeyboard"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
                    Keys = (Keyboard)InputSystem.AddDevice("PodReviewKeyboard");
                }
                Debug.Log("[StoryReview] Play " + Mode);
            }
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Mode = null;
                if (Keys != null && Keys.added) InputSystem.RemoveDevice(Keys);
                Keys = null;
                if (original) InputSystem.settings = original;
                original = null;
            }
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                bool ok = SessionState.GetBool(KeyName + ".ok", false);
                SessionState.EraseBool(KeyName);
                EditorApplication.update -= Watch;
                EditorApplication.playModeStateChanged -= Changed;
                EditorApplication.delayCall += () => EditorApplication.Exit(ok ? 0 : 2);
            }
        }

        internal static void End(bool ok)
        {
            EditorApplication.update -= Watch;
            SessionState.SetBool(KeyName + ".ok", ok);
            Mode = null;
            Debug.Log("[StoryReview] " + ModeArg + (ok ? " completed " : " incomplete ") + Folder);
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            else EditorApplication.Exit(2);
        }
    }

    // Observe the real play loop. Only the virtual keyboard supplies input.
    // No manual movement, clock steps, saves, replacement scene or auto mode
    // for the two live takes.
    internal abstract partial class StoryStage
    {
        bool reviewStarted, walking, observedForward;
        int reviewTaps, reviewShots, reviewPhotos, reviewEndFrames;
        Request answeredLook;
        Func<View> reviewShot;

        void LateUpdate()
        {
            string mode = StoryPlayReview.Mode;
            if (mode == null) return;
            try
            {
                Application.runInBackground = true;
                if (!ready) return;
                if (mode == "film")
                {
                    // Let the chapter write the final frame before leaving play.
                    if (clock >= filmEnd && ++reviewEndFrames >= 3)
                        StoryPlayReview.End(Watched && filmed > 0 && beat >= 3);
                    return;
                }
                if (Watched || auto || paused || opening != null || Session.CanSave)
                    throw new InvalidOperationException("Expected live unsaved play from scene two.");
                if (!reviewStarted)
                {
                    company.notes?.Dispose();
                    company.notes = new StreamWriter(Path.Combine(filmFolder, "cues.txt")) { AutoFlush = true };
                    voice.Log = new StreamWriter(Path.Combine(filmFolder, "sound.txt")) { AutoFlush = true };
                    Note("live " + mode);
                    reviewStarted = true;
                }
                if (beat == 2)
                {
                    if (ask?.icon == "forward") observedForward = true;
                    if (ask?.icon == "space" && !ask.hold)
                    {
                        walking = false;
                        reviewShot ??= shot;
                    }
                    if (mode == "press")
                    {
                        if (ask?.icon == "forward" && ask.age >= .8f) walking = true;
                        bool tap = ask?.icon == "space" && !ask.hold && ask.age >= .8f && answeredLook != ask;
                        if (tap)
                        {
                            answeredLook = ask;
                            Note("press " + ++reviewTaps);
                        }
                        var state = tap ? new KeyboardState(Key.Space) : walking ? new KeyboardState(Key.UpArrow) : default;
                        InputSystem.QueueStateEvent(StoryPlayReview.Keys, state);
                    }
                    if (reviewShot != null && reviewShot != shot)
                    {
                        if (mode == "press" && reviewShots < 3 && answeredLook != null && answeredLook.age > 2)
                            throw new InvalidOperationException("Input did not advance the look before auto-finish.");
                        reviewShot = shot;
                        Note("view " + ++reviewShots);
                    }
                    // The last cut lasts less than the ordinary three-second peek interval.
                    if (reviewShots > reviewPhotos && shotAge >= .9f)
                    {
                        reviewPhotos = reviewShots;
                        StartCoroutine(ReviewPicture(reviewShots));
                    }
                }
                if (beat == 3 && beatClock >= 2)
                {
                    bool complete = observedForward && reviewTaps == (mode == "press" ? 3 : 0) &&
                        reviewShots == 6 && Directory.GetFiles(filmFolder, "view-*.jpg").Length == 6 &&
                        Directory.GetFiles(filmFolder, "p_*.jpg").Length > 0;
                    Note($"review {mode} taps {reviewTaps} views {reviewShots} complete {complete}");
                    StoryPlayReview.End(complete);
                }
            }
            catch (Exception error) { Debug.LogException(error); StoryPlayReview.End(false); }
        }

        IEnumerator ReviewPicture(int index)
        {
            yield return CaptureBoundary();
            Save("view-" + index);
        }

        // A graphical batch Editor does not present a Game tab or send
        // WaitForEndOfFrame. Read the live camera offscreen in that case.
        Texture2D ReviewFrame()
        {
            var active = RenderTexture.active;
            var target = lens.targetTexture;
            var frame = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            try
            {
                lens.targetTexture = frame;
                lens.Render();
                RenderTexture.active = frame;
                var texture = new Texture2D(frame.width, frame.height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                texture.Apply();
                return texture;
            }
            finally
            {
                lens.targetTexture = target;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(frame);
            }
        }
    }
}
#endif
