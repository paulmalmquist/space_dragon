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
    /// What a chapter is made of: a clock, a stage, one button and one direction.
    /// Nothing can be lost, nothing has to be read, and every wait finishes by
    /// itself if nobody presses anything.
    /// </summary>
    internal abstract partial class StoryStage : MonoBehaviour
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

        /// <summary>Opens the book where the family stopped.</summary>
        public static void Begin(Camera lens, Transform hero)
        {
            string say = StoryShots.Argument("-storyChapter");
            bool watching = say != null || StoryShots.Argument("-storyFilm") != null || StoryShots.Argument("-storySnap") != null || StoryShots.Argument("-storyAuto") != null;
            int chapter = say != null ? int.Parse(say, CultureInfo.InvariantCulture) : watching ? 1 : PlayerPrefs.GetInt(SavedChapter, 1);
            Open(new StoryCompany { lens = lens, hero = hero }, chapter, true);
        }
        private const string SavedChapter = "SpaceDragon.Story.Chapter";
        private const int Chapters = 1;

        private static void Open(StoryCompany company, int chapter, bool title)
        {
            if (chapter < 1 || chapter > Chapters) chapter = 1;
            var home = new GameObject("Story.chapter." + chapter);
            StoryStage next = home.AddComponent<StoryNight>();
            next.company = company; next.chapter = chapter; next.withTitle = title;
        }

        // ---- what every chapter brings ------------------------------------------

        /// <summary>Makes the places this chapter happens in.</summary>
        protected abstract IEnumerator Build();
        /// <summary>Everything that happens, in order.</summary>
        protected abstract Func<IEnumerator>[] Scenes { get; }
        /// <summary>The name of the game over this chapter's first place, and one button.</summary>
        protected abstract IEnumerator TitleOnly(int from);
        /// <summary>Puts everyone where they would be if the scenes before this one had played.</summary>
        protected abstract void Arrange(int from);
        /// <summary>Puts everything away.</summary>
        protected abstract void Strike();

        // ---- what's on stage --------------------------------------------------

        private StoryCompany company; private int chapter = 1; private bool withTitle, handedOn;
        protected Camera lens;
        protected Transform stage;                 // this chapter's own things
        protected StoryPaint paint;
        protected StoryCast cast;
        protected StoryLook look;
        protected StorySky sky;
        protected StoryFx fx;
        protected StoryVoice voice;
        protected StoryProps props;
        protected StoryRig paul, maria, luke, luna, lyla;
        protected Dictionary<StoryRig, StorySuit> suits;
        protected ReflectionProbe mirror;
        protected const int Indoors = 9;

        // ---- time -------------------------------------------------------------

        protected float step, tempo = 1;
        protected double clock;
        protected float beatClock;
        protected int beat = -1;
        protected bool ready, paused;
        private readonly List<Routine> routines = new List<Routine>();

        protected sealed class Routine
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
        protected Routine Go(IEnumerator what)
        {
            var routine = new Routine();
            routine.stack.Push(what);
            routines.Add(routine);
            return routine;
        }
        protected Routine After(float seconds, Action what) => Go(Later(seconds, what));
        protected IEnumerator Later(float seconds, Action what) { yield return Wait(seconds); what(); }
        protected IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += step) yield return null; }
        protected IEnumerator Until(Func<bool> done, float atMost = 30) { for (float t = 0; t < atMost && !done(); t += step) yield return null; }
        /// <summary>Runs a value from zero to one over some seconds.</summary>
        protected IEnumerator Over(float seconds, Action<float> what)
        {
            for (float t = 0; t < seconds; t += step) { what(t / seconds); yield return null; }
            what(1);
        }
        protected static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

        // ---- beginning --------------------------------------------------------

        private IEnumerator Start()
        {
            cover = 1;
            film = StoryShots.Argument("-storyFilm"); snap = StoryShots.Argument("-storySnap");
            auto = StoryShots.Argument("-storyAuto") != null;
            string say = StoryShots.Argument("-storyBeat");
            int from = say == null || !withTitle ? -1 : int.Parse(say, CultureInfo.InvariantCulture);
            bool jump = from >= 0;
            if (!company.gathered)
            {
                QualitySettings.skinWeights = SkinWeights.FourBones;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                Application.runInBackground = Watched;
                if (Watched) Application.logMessageReceived += (message, where, kind) => { if (kind == LogType.Exception) Application.Quit(); };
                company.Pictures();
                flat = company.flat; captions = company.captions;
                yield return null;
                yield return company.Gather();
                string peek = StoryShots.Argument("-storyPeek"); if (peek != null) StartCoroutine(Peeking(peek));
                OpenNotes();
            }
            flat = company.flat; captions = company.captions;
            lens = company.lens; paint = company.paint; cast = company.cast; look = company.look; sky = company.sky; fx = company.fx;
            voice = company.voice; props = company.props; suits = company.suits; mirror = company.mirror;
            paul = cast.paul; maria = cast.maria; luke = cast.luke; luna = cast.luna; lyla = cast.lyla;
            stage = new GameObject("Story.place").transform;
            stage.SetParent(company.stage, false);
            paintFrom = paint.Count; picturesFrom = StoryFiles.Count;
            yield return Build();
            foreach (string name in voice.Names)
                if (voice[name].Seconds < 4 && voice[name].clip == null) { voice.Ready(name); if (!Watched && Time.realtimeSinceStartup - lastFrame > .02f) { yield return null; lastFrame = Time.realtimeSinceStartup; } }
            if (Watched) { voice.Mute = true; OpenFilm(); }
            ready = true;
            if (from < 0) from = auto || Watched || !withTitle ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(Saved, 0), 0, Scenes.Length - 2);
            Go(Play(from, jump));
        }
        private float lastFrame; private int paintFrom, picturesFrom;
        private bool Watched => film != null || snap != null;
        private string Saved => "SpaceDragon.Story." + GetType().Name + ".Beat";

        /// <summary>Everything that happens, in order. Then the next chapter, or the title again.</summary>
        private IEnumerator Play(int from, bool jump)
        {
            var scenes = Scenes;
            if (withTitle && !jump) { yield return TitleOnly(from); if (from == 0) { Mark(0); yield return scenes[0](); from = 1; } }
            if (from > 0) Arrange(from);
            for (int b = from; b < scenes.Length; b++)
            {
                Mark(b);
                if (!auto) { PlayerPrefs.SetInt(SavedChapter, chapter); PlayerPrefs.SetInt(Saved, b); PlayerPrefs.Save(); }
                yield return scenes[b]();
            }
            Note("end");
            if (!auto) { PlayerPrefs.SetInt(Saved, 0); PlayerPrefs.SetInt(SavedChapter, chapter < Chapters ? chapter + 1 : 1); PlayerPrefs.Save(); }
            if (Watched && StoryShots.Argument("-storyLoop") == null) { filming = false; Application.Quit(); yield break; }
            Strike();
            handedOn = true;
            Destroy(stage.gameObject); Destroy(gameObject);
            paint.Release(paintFrom); StoryFiles.Forget(picturesFrom);
            Open(company, chapter < Chapters ? chapter + 1 : 1, chapter >= Chapters);
        }
        protected void Mark(int b) { beat = b; beatClock = 0; Note("beat " + b); }

        // ---- one moment -------------------------------------------------------

        protected readonly List<Action> after = new List<Action>();      // once bodies have moved: hands, things carried
        protected readonly List<Action> light = new List<Action>();      // drawn fresh every frame

        private void Advance(float seconds, bool draw)
        {
            float real = seconds; seconds *= tempo;                  // some moments run slow on purpose
            step = seconds; clock += seconds; beatClock += seconds;
            for (int i = 0; i < routines.Count; i++) routines[i].Step();
            routines.RemoveAll(r => r.Done);
            if (handedOn) return;
            Speech(seconds);
            Attention();
            Ground(seconds);
            Hands();
            cast.Tick(seconds);
            for (int i = 0; i < after.Count; i++) after[i]();
            if (Watched) Jumps(seconds);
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
            spin += Time.unscaledDeltaTime;
            if (!ready || handedOn) return;
            if (Watched) { Film(); return; }
            Listen();
            Watchful();
            if (paused) return;
            FlatTick(Time.deltaTime);
            Advance(Mathf.Min(Time.deltaTime, 1 / 15f), true);
        }

        // ---- hands on the controls ---------------------------------------------

        protected bool pressed, held, auto, pad, calm, words;
        protected Vector2 steer, wish;
        protected float idle;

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
        private void OnApplicationFocus(bool on) { if (!on && ready && !Watched && !Application.runInBackground && beat > 0) Hold(true); }

        // ---- keeping it smooth ---------------------------------------------------

        private float slowFor, watched; private int frames; private float worst;
        private void OpenNotes()
        {
            try
            {
                string at = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "story-notes.txt");
                company.notes = new StreamWriter(at, true) { AutoFlush = true };
                Note(FormattableString.Invariant($"started {DateTime.Now:yyyy-MM-dd HH:mm} {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}"));
            }
            catch (Exception) { company.notes = null; }          // a folder that can't be written to is fine
        }
        protected void Note(string what) => company.notes?.WriteLine(FormattableString.Invariant($"{clock:F2} {what}"));

        /// <summary>Counts frames, writes them down on this computer only, and trades sharpness for smoothness when it has to.</summary>
        private void Watchful()
        {
            float now = Time.unscaledDeltaTime;
            watched += now; frames++; worst = Mathf.Max(worst, now);
            if (watched < 2) return;
            float rate = frames / watched;
            Note(FormattableString.Invariant($"chapter {chapter} beat {beat} fps {rate:F1} worst {worst * 1000:F0}ms scale {look.Scale:F2}"));
            slowFor = rate < 46 ? slowFor + watched : 0;
            if (slowFor >= 4 && look.Scale > .56f) { look.Scale -= .12f; look.Plain = true; slowFor = 0; }
            watched = 0; frames = 0; worst = 0;
        }

        private void OnDestroy() { if (!handedOn) company?.Release(); }
    }
}
