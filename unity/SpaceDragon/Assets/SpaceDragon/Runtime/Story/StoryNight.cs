using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Chapter one, "The Hum": the first night, played straight through.
    /// One button and one direction. Nothing can be lost, nothing has to be read,
    /// and every wait finishes by itself if nobody presses anything.
    /// </summary>
    internal sealed partial class StoryNight : MonoBehaviour
    {
        private static readonly string[] Turned = { "-phase0Journey", "-frontDoorRehearsal", "-firstContactBenchmark", "-storyOff" };

        /// <summary>The story runs wherever its files are, unless an older test asked for the older flow.</summary>
        public static bool Wanted
        {
            get
            {
                if (!StoryFiles.Present) return false;
                var all = Environment.GetCommandLineArgs();
                foreach (string flag in Turned) if (Array.IndexOf(all, flag) >= 0) return false;
                return true;
            }
        }

        public static StoryNight Begin(Camera lens, Transform hero)
        {
            var night = new GameObject("Story.night").AddComponent<StoryNight>();
            night.lens = lens; night.hero = hero;
            return night;
        }

        // ---- what's on stage --------------------------------------------------

        private Camera lens;
        private Transform hero, stage;
        private StoryPaint paint;
        private StoryCast cast;
        private StoryLook look;
        private StorySky sky;
        private StoryFx fx;
        private StoryVoice voice;
        private StoryProps props;
        private StorySet room, yard, blades, town;
        private StoryRig paul, maria, luke, luna, lyla;
        private readonly Dictionary<StoryRig, StorySuit> suits = new Dictionary<StoryRig, StorySuit>();
        private ReflectionProbe mirror;

        // ---- time -------------------------------------------------------------

        private float step;
        private double clock;
        private float beatClock;
        private int beat = -1;
        private bool ready, paused;
        private readonly List<Routine> routines = new List<Routine>();

        private sealed class Routine
        {
            public readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
            public bool Done => stack.Count == 0;
            public void Stop() { stack.Clear(); }
            public void Step()
            {
                while (stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (!top.MoveNext()) { if (stack.Count > 0 && stack.Peek() == top) stack.Pop(); continue; }
                    if (top.Current is IEnumerator inner) { stack.Push(inner); continue; }
                    if (top.Current is Routine other) { stack.Push(Join(other)); continue; }
                    return;
                }
            }
            private static IEnumerator Join(Routine other) { while (!other.Done) yield return null; }
        }

        /// <summary>Starts something alongside everything else.</summary>
        private Routine Go(IEnumerator what)
        {
            var routine = new Routine();
            routine.stack.Push(what);
            routines.Add(routine);
            return routine;
        }
        private Routine After(float seconds, Action what) => Go(Later(seconds, what));
        private IEnumerator Later(float seconds, Action what) { yield return Wait(seconds); what(); }
        private IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += step) yield return null; }
        private IEnumerator Until(Func<bool> done, float atMost = 30) { for (float t = 0; t < atMost && !done(); t += step) yield return null; }
        /// <summary>Runs a value from zero to one over some seconds.</summary>
        private IEnumerator Over(float seconds, Action<float> what)
        {
            for (float t = 0; t < seconds; t += step) { what(t / seconds); yield return null; }
            what(1);
        }
        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

        // ---- beginning --------------------------------------------------------

        private IEnumerator Start()
        {
            cover = 1;
            film = StoryShots.Argument("-storyFilm"); snap = StoryShots.Argument("-storySnap");
            auto = StoryShots.Argument("-storyAuto") != null;
            string say = StoryShots.Argument("-storyBeat");
            int from = say == null ? -1 : int.Parse(say, CultureInfo.InvariantCulture);
            QualitySettings.skinWeights = SkinWeights.FourBones;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Application.runInBackground = film != null || snap != null;
            if (film != null || snap != null) Application.logMessageReceived += (message, where, kind) => { if (kind == LogType.Exception) Application.Quit(); };
            LoadPictures();
            yield return null;
            Transform environment = null;
            foreach (var root in hero.gameObject.scene.GetRootGameObjects()) if (root.name == "FirstContact.Environment") environment = root.transform;
            paint = new StoryPaint(hero, environment);
            stage = new GameObject("Story").transform;
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) renderer.enabled = false;
            foreach (var wall in FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) wall.enabled = false;
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) source.mute = true;
            yield return null;
            voice = new StoryVoice(stage);
            yield return null;
            sky = new StorySky(lens, paint);
            yield return null;
            cast = new StoryCast(stage, paint);
            paul = cast.paul; maria = cast.maria; luke = cast.luke; luna = cast.luna; lyla = cast.lyla;
            yield return null;
            suits[paul] = new StorySuit(paul, "paul.suit", paint, new Color(.030f, .031f, .036f), new Color(1, .045f, .03f), new Color(.045f, .045f, .052f));
            suits[maria] = new StorySuit(maria, "maria.suit", paint, new Color(.52f, .13f, .66f), new Color(.80f, .45f, 1), new Color(.20f, .07f, .27f));
            suits[luke] = new StorySuit(luke, "luke.suit", paint, new Color(.045f, .25f, .74f), new Color(1, .55f, .10f), new Color(.075f, .11f, .19f));
            suits[luna] = new StorySuit(luna, "luna.suit", paint, new Color(1, .33f, .58f), new Color(1, .55f, .78f), new Color(.46f, .12f, .26f));
            suits[lyla] = new StorySuit(lyla, "lyla.suit", paint, new Color(.72f, .75f, .80f), new Color(.55f, .85f, 1), new Color(.19f, .21f, .25f));
            yield return null;
            look = new StoryLook(stage, lens);
            foreach (var lamp in look.house) lamp.enabled = false;
            fx = new StoryFx(stage, lens, paint);
            props = new StoryProps(paint);
            yield return null;
            room = new StorySet("room", stage, paint, false, .8f);
            yield return null;
            yard = new StorySet("yard", stage, paint, true, 1);
            blades = new StorySet("yard_grass", yard.root, paint, false, 1, "yard_ground"); blades.BothSides();
            foreach (string part in new[] { "far", "ground" }) yard[part].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            yield return null;
            town = new StorySet("town", stage, paint, false, .35f);
            yield return null;
            BuildRoom(); yield return null;
            BuildYard(); BuildLimbs(); BuildPuddle(); yield return null;
            BuildTown(); BuildPod(); yield return null;
            // Everyone and everything that moves takes light from the scene's own lamps.
            foreach (var part in stage.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = StoryLook.Actors;
            foreach (var set in new[] { room, yard, town }) foreach (var part in set.root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = set == room ? Indoors : 0;
            water.gameObject.layer = 0; screenPane.gameObject.layer = Indoors;
            Mirror();
            foreach (string name in voice.Names) if (voice[name].Seconds < 4) { voice.Ready(name); if (film == null && snap == null && Time.realtimeSinceStartup - lastFrame > .02f) { yield return null; lastFrame = Time.realtimeSinceStartup; } }
            OpenNotes();
            if (film != null || snap != null) { voice.Mute = true; OpenFilm(); }
            ready = true;
            if (from < 0) from = auto || film != null || snap != null ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(Saved, 0), 0, 9);
            Go(Night(from, say != null));
        }
        private float lastFrame;
        private const int Indoors = 9;
        private const string Saved = "SpaceDragon.Story.Hum.Beat";

        /// <summary>Everything that happens, in order. Then the title again.</summary>
        private IEnumerator Night(int from, bool jump)
        {
            Func<IEnumerator>[] beats = { Title, Countdown, WalkOut, Lift, Shield, Climb, Puddle, Unfold, Fly, Home, Goodnight };
            if (!jump) { yield return TitleOnly(from); if (from == 0) { Mark(0); yield return Title(); from = 1; } }
            while (true)
            {
                if (from > 0) Arrange(from);
                for (int b = from; b < beats.Length; b++)
                {
                    Mark(b);
                    if (!auto) { PlayerPrefs.SetInt(Saved, b); PlayerPrefs.Save(); }
                    yield return beats[b]();
                }
                if (!auto) { PlayerPrefs.SetInt(Saved, 0); PlayerPrefs.Save(); }
                Note("end");
                if ((film != null || snap != null) && StoryShots.Argument("-storyLoop") == null) { filming = false; Application.Quit(); yield break; }
                StrikeAll();
                from = 0;
                yield return TitleOnly(0);
            }
        }
        private void Mark(int b) { beat = b; beatClock = 0; Note("beat " + b); }

        // ---- one moment -------------------------------------------------------

        private readonly List<Action> after = new List<Action>();      // once bodies have moved: hands, things carried
        private readonly List<Action> light = new List<Action>();      // drawn fresh every frame

        private void Advance(float seconds, bool draw)
        {
            float real = seconds; seconds *= tempo;                  // some moments run slow on purpose
            step = seconds; clock += seconds; beatClock += seconds;
            for (int i = 0; i < routines.Count; i++) routines[i].Step();
            routines.RemoveAll(r => r.Done);
            Speech(seconds);
            Attention();
            Ground(seconds);
            Hands();
            cast.Tick(seconds);
            for (int i = 0; i < after.Count; i++) after[i]();
            if (snap != null || film != null) Jumps(seconds);
            foreach (var suit in suits.Values) suit.Tick(seconds, calm);
            voice.Duck = Mathf.MoveTowards(voice.Duck, speaking.Count > 0 ? .55f : 1, seconds * 2.2f);
            voice.Tick(seconds);
            Frame(seconds);
            fx.Begin();
            Shades();
            for (int i = 0; i < light.Count; i++) light[i]();
            fx.Tick(seconds);
            if (draw) fx.End();
            TickAsk(real);
            pressed = false;
        }

        private void Update()
        {
            if (!ready) { spin += Time.unscaledDeltaTime; return; }
            spin += Time.unscaledDeltaTime;
            if (snap != null || film != null) { Film(); return; }
            Listen();
            Watchful();
            if (paused) return;
            Advance(Mathf.Min(Time.deltaTime, 1 / 15f), true);
        }

        // ---- hands on the controls ---------------------------------------------

        private bool pressed, held, auto, pad, calm, words;
        private Vector2 steer, wish;
        private float idle;

        private void Listen()
        {
            var keys = Keyboard.current; var stick = Gamepad.current; var mouse = Mouse.current;
            bool now = false, down = false; Vector2 way = Vector2.zero;
            if (keys != null)
            {
                bool any = keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
                now |= any; down |= keys.spaceKey.isPressed || keys.enterKey.isPressed || keys.numpadEnterKey.isPressed;
                if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) way.x += 1;
                if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) way.x -= 1;
                if (keys.upArrowKey.isPressed || keys.wKey.isPressed) way.y += 1;
                if (keys.downArrowKey.isPressed || keys.sKey.isPressed) way.y -= 1;
                if (any || way != Vector2.zero) pad = false;
                if (keys.mKey.wasPressedThisFrame) voice.Master = voice.Master > 0 ? 0 : 1;
                if (keys.cKey.wasPressedThisFrame) words = !words;
                if (keys.escapeKey.wasPressedThisFrame) { if (paused) Application.Quit(); else Hold(true); return; }
            }
            if (mouse != null) { now |= mouse.leftButton.wasPressedThisFrame; down |= mouse.leftButton.isPressed; }
            if (stick != null)
            {
                bool any = stick.buttonSouth.wasPressedThisFrame;
                now |= any; down |= stick.buttonSouth.isPressed || stick.rightTrigger.isPressed;
                var lean = stick.leftStick.ReadValue(); if (lean.magnitude < .22f) lean = stick.dpad.ReadValue();
                if (lean.magnitude > .22f) { way += lean; pad = true; }
                if (any) pad = true;
                if (stick.startButton.wasPressedThisFrame) { Hold(!paused); return; }
            }
            if (paused) { if (now) Hold(false); return; }
            pressed |= now; held = down; steer = Vector2.ClampMagnitude(way, 1);
            idle = now || down || way != Vector2.zero ? 0 : idle + Time.unscaledDeltaTime;
        }

        private void Hold(bool on)
        {
            paused = on; held = pressed = false;
            AudioListener.pause = on;
        }
        private void OnApplicationFocus(bool on) { if (!on && ready && film == null && snap == null && !Application.runInBackground && beat > 0) Hold(true); }

        // ---- keeping it smooth ---------------------------------------------------

        private float slowFor, watched; private int frames; private StreamWriter notes; private float worst;
        private void OpenNotes()
        {
            try
            {
                string at = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "story-notes.txt");
                notes = new StreamWriter(at, true) { AutoFlush = true };
                Note(FormattableString.Invariant($"started {DateTime.Now:yyyy-MM-dd HH:mm} {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}"));
            }
            catch (Exception) { notes = null; }          // a folder that can't be written to is fine
        }
        private void Note(string what) => notes?.WriteLine(FormattableString.Invariant($"{clock:F2} {what}"));

        /// <summary>Counts frames, writes them down on this computer only, and trades sharpness for smoothness when it has to.</summary>
        private void Watchful()
        {
            float now = Time.unscaledDeltaTime;
            watched += now; frames++; worst = Mathf.Max(worst, now);
            if (watched < 2) return;
            float rate = frames / watched;
            Note(FormattableString.Invariant($"beat {beat} fps {rate:F1} worst {worst * 1000:F0}ms scale {look.Scale:F2}"));
            slowFor = rate < 46 ? slowFor + watched : 0;
            if (slowFor >= 4 && look.Scale > .56f) { look.Scale -= .12f; look.Plain = true; slowFor = 0; }
            watched = 0; frames = 0; worst = 0;
        }

        private void OnDestroy()
        {
            notes?.Dispose();
            look?.Restore(); paint?.Release(); StoryFiles.Forget();
        }
    }
}
