using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>The few flat things on screen: the title, one button at a time, bars, a fade. And a camera for filming.</summary>
    internal abstract partial class StoryStage
    {
        protected Dictionary<string, Texture2D> flat;
        protected float cover = 1, coverGoal = 1, coverSpeed = 1, bars, barsGoal, titleShow, titleGoal, spin;
        protected string banner; private float bannerShow, bannerGoal, bannerY = .5f, bannerSize = .30f;
        protected Color coverColor = Color.black;
        protected GUIStyle captionStyle;

        protected void Fade(float to, float seconds, Color? color = null) { coverGoal = to; coverSpeed = Mathf.Abs(to - cover) / Mathf.Max(.01f, seconds); if (color.HasValue) coverColor = color.Value; }
        protected IEnumerator Fading(float to, float seconds) { Fade(to, seconds); yield return Wait(seconds); }
        protected void Bars(bool on) => barsGoal = on ? 1 : 0;
        protected void Banner(string name, float size = .3f, float y = .5f) { if (name != null) { banner = name; bannerSize = size; bannerY = y; } bannerGoal = name == null ? 0 : 1; }

        protected void FlatTick(float seconds)
        {
            cover = Mathf.MoveTowards(cover, coverGoal, coverSpeed * seconds);
            bars = Mathf.MoveTowards(bars, barsGoal, seconds * 1.6f);
            titleShow = Mathf.MoveTowards(titleShow, titleGoal, seconds * .9f);
            bannerShow = Mathf.MoveTowards(bannerShow, bannerGoal, seconds * 1.1f);
        }

        protected void Paint(string name, float x, float y, float w, float h, float alpha, float turn = 0)
        {
            if (alpha <= .003f) return;
            var old = GUI.matrix; var tint = GUI.color;
            if (turn != 0) GUIUtility.RotateAroundPivot(turn, new Vector2(x, y));
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTexture(new Rect(x - w / 2, y - h / 2, w, h), flat[name]);
            GUI.color = tint; GUI.matrix = old;
        }
        protected static void Fill(Rect area, Color color)
        {
            if (color.a <= .003f) return;
            var tint = GUI.color; GUI.color = color; GUI.DrawTexture(area, Texture2D.whiteTexture); GUI.color = tint;
        }

        protected void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || flat == null || handedOn) return;
            float w = Screen.width, h = Screen.height, u = h / 720f;
            GUI.depth = -50;
            float bar = Ease(bars) * h * .085f;
            if (bar > .5f) { Fill(new Rect(0, 0, w, bar), Color.black); Fill(new Rect(0, h - bar, w, bar), Color.black); }
            if (titleShow > 0)
            {
                var image = flat["title"]; float tw = Mathf.Min(w * .62f, 900 * u), th = tw * image.height / image.width;
                Paint("title", w * .5f, h * .30f + (1 - Ease(titleShow)) * 14 * u, tw, th, Ease(titleShow));
            }
            Prompt(ask, w, h, u); Prompt(last, w, h, u);
            if (words && speaking.Count > 0) Caption(w, h, u, bar);
            if (cover > 0) Fill(new Rect(0, 0, w, h), new Color(coverColor.r, coverColor.g, coverColor.b, cover));
            if (bannerShow > 0 && banner != null)
            {
                var image = flat[banner]; float bh = h * bannerSize, bw = bh * image.width / image.height;
                if (bw > w * .9f) { bh *= w * .9f / bw; bw = w * .9f; }
                Paint(banner, w * .5f, h * bannerY, bw, bh, Ease(bannerShow));
            }
            if (!ready)
            {
                float beat = .55f + .45f * Mathf.Sin(spin * 2.6f);
                Paint("mark", w * .5f, h * .5f, 120 * u, 120 * u, Mathf.Clamp01(spin * 1.5f) * (.35f + .55f * beat));
            }
            if (paused)
            {
                Fill(new Rect(0, 0, w, h), new Color(.01f, .02f, .05f, .62f));
                Paint("mark", w * .5f, h * .40f, 130 * u, 130 * u, .9f);
                Paint(pad ? "a" : "space", w * .5f, h * .63f + 4 * u * Mathf.Sin(spin * 4), 110 * u, 110 * u, 1);
            }
        }

        protected void Prompt(Request one, float w, float h, float u)
        {
            if (one == null) return;
            float alpha = one.gone ? 1 - one.leave / .35f : Mathf.Clamp01(one.age * 4);
            string icon = one.icon == "space" ? pad ? "a" : "space" : one.icon == "arrows" ? pad ? "stick" : "arrows" : one.icon == "forward" ? pad ? "stick" : "forward" : one.icon;
            float size = (one.icon == "arrows" ? 128 : 108) * u;
            float x = w * .5f, y = h * .87f;
            if (one.at != null)
            {
                var p = lens.WorldToViewportPoint(one.at());
                if (p.z > 0) { x = Mathf.Clamp(p.x, .10f, .90f) * w; y = Mathf.Clamp(1 - p.y, .16f, .82f) * h; }
            }
            float bob = Mathf.Sin(one.age * 4.2f), press = one.hold ? one.press : 0;
            float grow = one.gone ? 1 + one.leave * 1.4f : 1 + .035f * bob - .07f * press;
            Paint("plate", x, y, size * 2.1f, size * 1.25f, alpha * .55f);
            Paint(icon, x, y + (one.gone ? 0 : 3 * u * bob) + press * 4 * u, size * grow, size * grow, alpha);
            if (one.hold)
                for (int i = 0; i < 28; i++)
                {
                    float a = i / 28f * Mathf.PI * 2, r = size * .72f; bool lit = i / 28f < one.fill;
                    Paint("dot", x + Mathf.Sin(a) * r, y - Mathf.Cos(a) * r, (lit ? 9 : 5) * u, (lit ? 9 : 5) * u, alpha * (lit ? .95f : .35f));
                }
        }

        protected void Caption(float w, float h, float u, float bar)
        {
            string text = null;
            foreach (var one in speaking) if (captions.TryGetValue(one.id, out string line)) text = text == null ? line : text + "  " + line;
            if (text == null) return;
            captionStyle = captionStyle ?? new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            captionStyle.fontSize = Mathf.RoundToInt(22 * u);
            var area = new Rect(w * .14f, h * .72f, w * .72f, h * .22f - bar);
            captionStyle.normal.textColor = new Color(0, 0, 0, .8f);
            GUI.Label(new Rect(area.x + 1.5f * u, area.y + 1.5f * u, area.width, area.height), text, captionStyle);
            captionStyle.normal.textColor = Color.white;
            GUI.Label(area, text, captionStyle);
        }

        // ---- filming, from the command line only ------------------------------------------

        protected string film, snap, filmFolder; private bool filming; private int filmed, waiting; private float filmStep = 1 / 30f; private List<float> stops; private bool busy;

        protected void OpenFilm()
        {
            filmFolder = StoryShots.Argument("-storyOut");
            Directory.CreateDirectory(filmFolder);
            company.notes?.Dispose(); company.notes = new StreamWriter(Path.Combine(filmFolder, "cues.txt")) { AutoFlush = true };
            voice.Log = new StreamWriter(Path.Combine(filmFolder, "sound.txt")) { AutoFlush = true };
            if (film != null) filmStep = 1 / float.Parse(film, CultureInfo.InvariantCulture);
            if (snap != null) { stops = new List<float>(); foreach (string s in snap.Split(',')) if (s.Length > 0) stops.Add(float.Parse(s, CultureInfo.InvariantCulture)); }
            string until = StoryShots.Argument("-storyUntil"); filmEnd = until == null ? 99999 : float.Parse(until, CultureInfo.InvariantCulture);
            string since = StoryShots.Argument("-storyFrom"); filmFrom = since == null ? 0 : float.Parse(since, CultureInfo.InvariantCulture);
            string sharp = StoryShots.Argument("-storyScale"); if (sharp != null) { look.Scale = float.Parse(sharp, CultureInfo.InvariantCulture); look.Plain = true; }
            filming = true;
        }
        protected float filmEnd, filmFrom;

        protected void Film()
        {
            if (busy || !filming) return;
            StartCoroutine(snap != null ? Snapping() : Filming());
        }

        // Anything that moves faster than a body can, written down with the time it happened.
        protected static readonly string[] Joints = { "Pelvis", "Head", "L Hand", "R Hand", "L Foot", "R Foot" };
        protected readonly Vector3[,] lastAt = new Vector3[5, 6], lastBy = new Vector3[5, 6]; private int seenFor; private Func<View> lastShot;
        protected void Jumps(float seconds)
        {
            bool cut = lastShot != shot && blend >= 1; lastShot = shot; seenFor++;
            if (seconds <= 0) return;
            // Hands that are supposed to be holding each other, and aren't.
            if (((int)(clock * 30)) % 15 == 0)
                foreach (var one in clasps)
                {
                    float apart = (one.a.Bone(one.aLeft ? "L Hand" : "R Hand").position - one.b.Bone(one.bLeft ? "L Hand" : "R Hand").position).magnitude;
                    if (apart > .17f && one.a.right.weight + one.a.left.weight > .95f) Note(FormattableString.Invariant($"apart {one.a.name} {one.b.name} {apart:F2}"));
                }
            for (int i = 0; i < 5; i++)
                for (int k = 0; k < 6; k++)
                {
                    var one = cast.all[i]; var at = one.Bone(Joints[k]).position; var by = (at - lastAt[i, k]) / seconds; float jerk = (by - lastBy[i, k]).magnitude * tempo;
                    if (seenFor > 3 && !cut && one.root.gameObject.activeSelf && jerk > (k == 0 ? 3.2f : k == 1 ? 4.5f : 8.5f) && cover < .98f) Note(FormattableString.Invariant($"jump {one.name} {Joints[k]} {jerk:F1} ({one.Playing} {one.PlayingTime:F2} arms {one.left.weight:F2} {one.right.weight:F2})"));
                    lastAt[i, k] = at; lastBy[i, k] = by;
                }
        }

        protected void Move(float seconds, bool draw) { FlatTick(seconds); Advance(seconds, draw); }

        protected IEnumerator Snapping()
        {
            busy = true;
            const float tick = 1 / 30f;
            foreach (float stop in stops)
            {
                lens.enabled = false;
                int n = 0;
                while (clock < stop - tick && filming) { Move(tick, false); if (++n % 600 == 0) yield return null; }
                if (!filming) break;
                Move(tick, true);
                lens.enabled = true;
                yield return null; yield return null;
                yield return new WaitForEndOfFrame();
                Save(string.Format(CultureInfo.InvariantCulture, "s_{0:000.00}_b{1}", clock, beat));
            }
            Application.Quit();
        }

        protected IEnumerator Filming()
        {
            busy = true;
            lens.enabled = false;
            while (clock < filmFrom && filming) Move(filmStep, false);
            lens.enabled = true;
            while (filming && clock < filmEnd)
            {
                Move(filmStep, true);
                yield return CaptureBoundary();
                Save(string.Format(CultureInfo.InvariantCulture, "f_{0:00000}", filmed++));
                yield return null;
            }
            Application.Quit();
        }

        /// <summary>
        /// What somebody playing sees, every few seconds, while the game runs exactly as it does for them.
        /// The other pictures step the clock themselves, so they can't show that the screen is dark.
        /// </summary>
        private IEnumerator Peeking(string folder)
        {
            filmFolder = folder;
            Directory.CreateDirectory(folder);
            float every = Time.realtimeSinceStartup;
            while (true)
            {
                while (Time.realtimeSinceStartup < every) yield return null;
                every = Time.realtimeSinceStartup + 3;
                yield return CaptureBoundary();
                Save(string.Format(CultureInfo.InvariantCulture, "p_{0:00000}_b{1}_{2:000.0}", filmed++, beat, clock));
            }
        }

        static object CaptureBoundary()
        {
#if UNITY_EDITOR && UNITY_6000_0_OR_NEWER
            if (Application.isBatchMode && StoryPlayReview.Mode != null) return null;
#endif
            return new WaitForEndOfFrame();
        }

        protected void Save(string name)
        {
#if UNITY_EDITOR && UNITY_6000_0_OR_NEWER
            var picture = Application.isBatchMode && StoryPlayReview.Mode != null
                ? ReviewFrame() : ScreenCapture.CaptureScreenshotAsTexture();
#else
            var picture = ScreenCapture.CaptureScreenshotAsTexture();
#endif
            File.WriteAllBytes(Path.Combine(filmFolder, name + ".jpg"), ImageConversion.EncodeToJPG(picture, 90));
            Destroy(picture);
        }
    }
}
