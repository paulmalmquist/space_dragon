using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SpaceDragon.BuildStamp
{
    // A small stamp in the lower-left corner of every scene: the build's code word and
    // commit. F2 opens "What's new", the list for this code word. The list also shows by
    // itself for a few seconds the first time a new code word starts on this computer.
    //
    // It starts itself after the first scene loads and survives scene changes, so no
    // scene or generator needs to add it. It reads two resources:
    //   SpaceDragonBuildNotes.txt   checked in; each quality cycle edits only this file
    //   SpaceDragonBuildCommit.txt  written by the Editor at build time, never checked in
    // -noBuildStamp on the command line hides it. It changes no game state or save.
    [DisallowMultipleComponent]
    public sealed class BuildStampOverlay : MonoBehaviour
    {
        const string NotesResource = "SpaceDragonBuildNotes";
        const string CommitResource = "SpaceDragonBuildCommit";
        const string SeenKey = "SpaceDragon.BuildStamp.LastCodeWord";
        const float AnnounceSeconds = 12f;

        static BuildStampOverlay instance;
        public static bool StampOnly => instance != null && instance.notes != null && !instance.open;

        BuildNotes notes;
        string stamp, problem, identity;
        GUIContent fullLabel, compactLabel;
        bool open;
        float closeAt = -1f;
        GUIStyle small, title, body, muted;
        Vector2 scroll;
        static Texture2D fill;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            string[] args = Array.Empty<string>();
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            try { args = Environment.GetCommandLineArgs(); } catch (Exception) { }
#endif
            if (BuildNotes.Hidden(args)) return;
            var host = new GameObject("Build stamp");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<BuildStampOverlay>();
#if UNITY_WEBGL && !UNITY_EDITOR
            instance.Load(BuildNotes.IsWebCapture(Application.absoluteURL));
#else
            instance.Load(BuildNotes.IsScripted(args));
#endif
        }

        void Load(bool scripted)
        {
            var commitAsset = Resources.Load<TextAsset>(CommitResource);
            string commit = BuildNotes.CleanCommit(commitAsset != null ? commitAsset.text : null);
            var notesAsset = Resources.Load<TextAsset>(NotesResource);
#if UNITY_EDITOR
            const string engine = "Unity Editor";
#elif UNITY_WEBGL
            const string engine = "Unity WebGL";
#elif UNITY_STANDALONE_WIN
            const string engine = "Unity Windows";
#else
            const string engine = "Unity Player";
#endif
            try
            {
                notes = BuildNotes.Parse(notesAsset != null ? notesAsset.text : null);
                identity = $"{notes.CodeWord} · {commit} · {engine}";
                stamp = identity + " · F2 what's new";
            }
            catch (FormatException error)
            {
                // A broken notes file must never stop the game. Show the commit and say why.
                problem = error.Message;
                stamp = identity = $"NO CODE WORD · {commit} · {engine}";
                Debug.LogWarning("Build stamp: " + error.Message);
                return;
            }
            Debug.Log($"Build stamp: {notes.CodeWord} {commit}");
            if (BuildNotes.ShouldAnnounce(PlayerPrefs.GetString(SeenKey, ""), notes.CodeWord, scripted))
            {
                open = true;
                closeAt = Time.unscaledTime + AnnounceSeconds;
                PlayerPrefs.SetString(SeenKey, notes.CodeWord);
                PlayerPrefs.Save();
            }
        }

        // The combined Story player keeps this overlay when switching scenes.
        void OnEnable() => SceneManager.activeSceneChanged += SceneChanged;
        void OnDisable() => SceneManager.activeSceneChanged -= SceneChanged;
        void SceneChanged(Scene previous, Scene current) => fullLabel = null;

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f2Key.wasPressedThisFrame)
            {
                // F2 pins the first announcement. A second press closes it.
                open = closeAt > 0 || !open;
                if (!open) scroll = Vector2.zero;
                closeAt = -1f;
            }
            if (open && closeAt > 0 && Time.unscaledTime >= closeAt) { open = false; closeAt = -1f; scroll = Vector2.zero; }
        }

        void OnGUI()
        {
            if (stamp == null) return;
            GUI.depth = -1000;
            Styles();
            float scale = Mathf.Clamp(Screen.height / 900f, .75f, 2f);
            float width = Screen.width / scale, height = Screen.height / scale;
            Matrix4x4 priorMatrix = GUI.matrix; Color priorColor = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.color = Color.white;
            try
            {
                if (fullLabel == null)
                {
                    string scene = SceneManager.GetActiveScene().name;
                    fullLabel = new GUIContent($"{scene} · {stamp}");
                    compactLabel = new GUIContent($"{scene} · {identity}");
                }
                var label = small.CalcSize(fullLabel).x <= width - 28 ? fullLabel : compactLabel;
                var size = small.CalcSize(label);
                float fit = Mathf.Min(1, (width - 28) / Mathf.Max(1, size.x));
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale * fit, scale * fit, 1));
                float bottom = height / fit;
                var corner = new Rect(8, bottom - size.y - 8, size.x + 12, size.y + 4);
                Fill(corner, new Color(0, 0, 0, .45f));
                GUI.Label(new Rect(corner.x + 6, corner.y + 2, size.x, size.y), label, small);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                if (open) Panel(width, corner.y * fit);
            }
            finally { GUI.matrix = priorMatrix; GUI.color = priorColor; }
        }

        void Panel(float width, float height)
        {
            float w = Mathf.Clamp(width - 40, 80, 620), inner = w - 40;
            string heading = notes != null ? $"What's new in {notes.CodeWord}" : "No code word";
            string since = notes != null && notes.Since.Length > 0 ? "Since " + notes.Since : null;
            string footer = closeAt > 0 ? "F2 keeps it open. It closes by itself in a moment." : "F2 closes this.";
            // Measure the wrapped text twice only if it needs a scrollbar.
            // Clamping the background alone left the last lines over the stamp.
            float ContentHeight(float lineWidth)
            {
                float total = title.CalcHeight(new GUIContent(heading), lineWidth) + 6;
                if (since != null) total += muted.CalcHeight(new GUIContent(since), lineWidth) + 10;
                if (notes != null) foreach (string change in notes.Changes) total += body.CalcHeight(new GUIContent("•  " + change), lineWidth) + 6;
                else total += body.CalcHeight(new GUIContent(problem), lineWidth) + 6;
                return total + 14 + muted.CalcHeight(new GUIContent(footer), lineWidth);
            }
            float content = ContentHeight(inner);
            float h = Mathf.Min(content + 44, Mathf.Max(48, height - 32));
            bool overflow = content + 44 > h;

            var box = new Rect((width - w) / 2, (height - h) / 2, w, h);
            Fill(box, new Color(.02f, .04f, .06f, .9f));
            Fill(new Rect(box.x, box.y, box.width, 3), new Color(.35f, .85f, 1f, 1f));
            float x = box.x + 20, y = box.y + 24;
            if (overflow)
            {
                inner -= 24;
                scroll = GUI.BeginScrollView(new Rect(x, y, inner + 24, h - 44), scroll,
                    new Rect(0, 0, inner, ContentHeight(inner)), false, true);
                x = y = 0;
            }
            try
            {
                y = Line(x, y, inner, heading, title) + 6;
                if (since != null) y = Line(x, y, inner, since, muted) + 10;
                if (notes != null) foreach (string change in notes.Changes) y = Line(x, y, inner, "•  " + change, body) + 6;
                else y = Line(x, y, inner, problem, body) + 6;
                Line(x, y + 14, inner, footer, muted);
            }
            finally { if (overflow) GUI.EndScrollView(); }
        }

        static float Line(float x, float y, float width, string text, GUIStyle style)
        {
            float h = style.CalcHeight(new GUIContent(text), width);
            GUI.Label(new Rect(x, y, width, h), text, style);
            return y + h;
        }

        static void Fill(Rect rect, Color color)
        {
            if (fill == null) { fill = new Texture2D(1, 1); fill.SetPixel(0, 0, Color.white); fill.Apply(); }
            Color prior = GUI.color; GUI.color = color;
            GUI.DrawTexture(rect, fill);
            GUI.color = prior;
        }

        void Styles()
        {
            if (small != null) return;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = false, richText = false };
            small.normal.textColor = new Color(1, 1, 1, .85f);
            title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = true, richText = false };
            title.normal.textColor = new Color(.55f, .9f, 1f);
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = false };
            body.normal.textColor = Color.white;
            muted = new GUIStyle(body) { fontSize = 13 };
            muted.normal.textColor = new Color(1, 1, 1, .65f);
        }
    }
}
