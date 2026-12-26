using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Talking, looking, walking, holding hands: what every scene needs.</summary>
    internal sealed partial class StoryNight
    {
        // ---- the ground -------------------------------------------------------

        public const float Lawn = -.10f;
        public static Vector3 Landing => new Vector3(5.55f, -.25f, 3.75f);

        /// <summary>The same lawn the yard was built with, dent and all.</summary>
        private static float Grass(float x, float z)
        {
            float d = Mathf.Sqrt((x - 5.55f) * (x - 5.55f) + (z - 3.75f) * (z - 3.75f));
            float dent = d < 1.02f ? -.15f * (1 - d / 1.02f * (d / 1.02f)) : 0;
            float rim = .055f * Mathf.Exp(-((d - 1.12f) / .17f) * ((d - 1.12f) / .17f));
            float lump = .012f * Mathf.Sin(x * 1.7f + z * .6f) + .010f * Mathf.Sin(z * 2.3f - x * .9f);
            float edge = Mathf.Abs(z) < 4 ? Mathf.Clamp01((x - 2.9f) / .8f) : 1;
            return Lawn + dent + rim + lump * edge;
        }

        private static float Floor(float x, float z)
        {
            if (x < -.52f) return x > -5.8f && x < -2.2f && z > -1.32f && z < .48f ? .097f : .080f;
            if (x < -.15f) return .075f;
            if (x < 2.8f && Mathf.Abs(z) < 1.5f || x < 2.44f && z >= 1.5f && z < 3.82f || x < 1.5f && z <= -1.5f && z > -2.6f) return -.02f;
            return Grass(x, z);
        }

        private readonly HashSet<StoryRig> free = new HashSet<StoryRig>();      // anyone whose height the scene sets itself
        private readonly Dictionary<StoryRig, float> raised = new Dictionary<StoryRig, float>();

        private void Ground(float seconds)
        {
            foreach (var one in cast.all)
            {
                if (free.Contains(one)) continue;
                var at = one.root.position;
                raised.TryGetValue(one, out float up);
                float goal = Floor(at.x, at.z) + up;
                at.y = Mathf.Abs(goal - at.y) > .6f ? goal : Mathf.MoveTowards(at.y, goal, seconds * (.25f + 7 * Mathf.Abs(goal - at.y)));
                one.root.position = at;
            }
        }

        private void Put(StoryRig who, float x, float z, float turn, string clip = null, float up = 0, float rate = 1)
        {
            free.Remove(who); raised[who] = up;
            who.root.SetPositionAndRotation(new Vector3(x, Floor(x, z) + up, z), Quaternion.Euler(0, turn, 0));
            who.hipOffset = Vector3.zero; who.hipTilt = Quaternion.identity; who.lean = Vector3.zero;
            who.left.Rest(); who.right.Rest(); who.leftFoot.Rest(); who.rightFoot.Rest(); who.left.gripGoal = who.right.gripGoal = 0;
            who.EndGesture(); who.asleep = false; who.speed = 0;
            if (clip == null) who.Stand(0); else who.Play(clip, 0, rate, true, fx.Chance(0, 3));
        }

        // ---- talking -----------------------------------------------------------

        private sealed class Spoken { public StoryRig who; public string id; public float at, length; }
        private readonly List<Spoken> speaking = new List<Spoken>();
        private readonly Dictionary<string, string> captions = new Dictionary<string, string>();

        private StoryRig Speaker(string id)
        {
            switch (id[0])
            {
                case 'l': return luke; case 'm': return maria; case 'p': return paul; case 'u': return luna; case 'y': return lyla;
                case 'c': return id[3] == 'a' ? luke : id[3] == 'b' ? maria : paul;
                case 'h': return id == "h01" || id == "h04" ? luke : id == "h02" || id == "h06" ? maria : id == "h03" ? paul : luna;
            }
            return null;
        }

        /// <summary>Somebody says a line. Returns how long it takes.</summary>
        private float Talk(string id, float volume = 1)
        {
            var who = Speaker(id);
            if (who != null) speaking.RemoveAll(s => s.who == who);
            float pan = 0;
            if (who != null)
            {
                var side = who.Eyes - lens.transform.position;
                pan = Mathf.Clamp(Vector3.Dot(side.normalized, lens.transform.right), -1, 1) * .35f;
            }
            voice.Play(id, volume, 1, pan);
            float length = voice.Length(id);
            speaking.Add(new Spoken { who = who, id = id, length = length });
            Note("say " + id);
            return length;
        }
        private IEnumerator Say(string id, float rest = .15f, float volume = 1) { yield return Wait(Talk(id, volume) + rest); }

        private void Speech(float seconds)
        {
            for (int i = speaking.Count - 1; i >= 0; i--)
            {
                var one = speaking[i];
                one.at += seconds;
                if (one.at >= one.length) { one.who?.Speak(null); speaking.RemoveAt(i); continue; }
                one.who?.Speak(voice.Mouth(one.id, one.at));
            }
        }

        // ---- looking -------------------------------------------------------------

        private readonly Dictionary<StoryRig, Func<Vector3>> watching = new Dictionary<StoryRig, Func<Vector3>>();
        private void Watch(StoryRig who, Func<Vector3> what) { if (what == null) watching.Remove(who); else watching[who] = what; }
        private void Watch(StoryRig who, StoryRig other) => watching[who] = () => other.Eyes;
        private void Watch(StoryRig who, Vector3 place) => watching[who] = () => place;
        private void AllWatch(Func<Vector3> what, params StoryRig[] but) { foreach (var one in cast.all) if (Array.IndexOf(but, one) < 0) Watch(one, what); }
        private void AllWatch(StoryRig who) { foreach (var one in cast.all) if (one != who) Watch(one, who); }
        private void Attention()
        {
            foreach (var one in cast.all) one.gaze = watching.TryGetValue(one, out var what) ? what() : (Vector3?)null;
        }

        // ---- walking ---------------------------------------------------------------

        private readonly Dictionary<StoryRig, Routine> errand = new Dictionary<StoryRig, Routine>();
        private Routine Send(StoryRig who, IEnumerator where)
        {
            if (errand.TryGetValue(who, out var old)) old.Stop();
            return errand[who] = Go(where);
        }
        private Routine Walk(StoryRig who, float x, float z, float pace, Vector3? face = null) => Send(who, Walking(who, new Vector3(x, 0, z), pace, face));
        private IEnumerator Walking(StoryRig who, Vector3 to, float pace, Vector3? face)
        {
            if (who.gaitIdle != who.Playing) who.Stand(.25f);
            float left = 30;
            while (left > 0)
            {
                left -= step;
                var way = to - who.root.position; way.y = 0;
                float far = way.magnitude;
                if (far < .05f || far < .14f && who.speed < .3f) break;
                float slow = Mathf.Min(pace, Mathf.Max(.32f, Mathf.Sqrt(2 * 3.2f * far)));
                who.Move(way / far * slow, step);
                yield return null;
            }
            while (who.speed > .02f) { who.Move(Vector3.zero, step); yield return null; }
            who.Move(Vector3.zero, step);
            if (face.HasValue) yield return Turning(who, face.Value - who.root.position, .45f);
        }
        private Routine Turn(StoryRig who, Vector3 toward, float seconds = .5f) => Send(who, Turning(who, toward - who.root.position, seconds));
        private IEnumerator Turning(StoryRig who, Vector3 way, float seconds)
        {
            way.y = 0;
            if (way.sqrMagnitude < .0001f) yield break;
            var from = who.root.rotation; var to = Quaternion.LookRotation(way);
            seconds = Mathf.Max(seconds, Quaternion.Angle(from, to) / 260f);
            yield return Over(seconds, t => who.root.rotation = Quaternion.Slerp(from, to, Ease(t)));
        }

        // ---- holding hands ---------------------------------------------------------

        private sealed class Clasp { public StoryRig a, b; public bool aLeft, bLeft; public float swing; }
        private readonly List<Clasp> clasps = new List<Clasp>();
        private void Hold(StoryRig a, bool aLeft, StoryRig b, bool bLeft)
        {
            clasps.Add(new Clasp { a = a, aLeft = aLeft, b = b, bLeft = bLeft, swing = fx.Chance(0, 6) });
        }
        private void LetGo(StoryRig who = null)
        {
            foreach (var one in clasps)
                if (who == null || one.a == who || one.b == who)
                {
                    var p = one.aLeft ? one.a.left : one.a.right; var q = one.bLeft ? one.b.left : one.b.right;
                    p.Rest(); q.Rest(); p.gripGoal = q.gripGoal = 0;
                }
            clasps.RemoveAll(c => who == null || c.a == who || c.b == who);
        }
        private bool Holding(StoryRig who) { foreach (var c in clasps) if (c.a == who || c.b == who) return true; return false; }

        /// <summary>How high two joined hands hang: low between equals, up at a small one's shoulder beside a tall one.</summary>
        private static float Low(float high, float low, float reachA, float reachB)
        {
            float equal = low - Mathf.Min(reachA, reachB) * .74f, beside = Mathf.Max(high - Mathf.Max(reachA, reachB) * .93f, low + Mathf.Min(reachA, reachB) * .15f);
            return Mathf.Lerp(equal, beside, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, .40f, high - low)));
        }

        /// <summary>Hands meet where both arms can reach, a little nearer the smaller one's shoulder.</summary>
        private void Hands()
        {
            foreach (var one in clasps)
            {
                Vector3 s = one.a.Bone(one.aLeft ? "L UpperArm" : "R UpperArm").position, t = one.b.Bone(one.bLeft ? "L UpperArm" : "R UpperArm").position;
                float reachA = one.a.height * .315f, reachB = one.b.height * .315f;
                var middle = Vector3.Lerp(s, t, reachA / (reachA + reachB));
                float low = Mathf.Min(s.y, t.y), high = Mathf.Max(s.y, t.y);
                if (flying && flockTilt > .02f)
                {
                    // In the air, arms stretch out toward each other.
                    middle += flockWay * (.10f * flockTilt) - Vector3.up * .02f;
                    var pa = one.aLeft ? one.a.left : one.a.right; var pb = one.bLeft ? one.b.left : one.b.right; var gap = (t - s).normalized * .035f;
                    middle.y = Mathf.Lerp(Low(high, low, reachA, reachB), middle.y, flockTilt);
                    pa.To(middle - gap); pb.To(middle + gap); pa.gripGoal = pb.gripGoal = .55f; pa.speed = pb.speed = 3.5f; continue;
                }
                float y = Low(high, low, reachA, reachB);
                middle.y = y + .012f * Mathf.Sin((float)clock * 3.1f + one.swing);
                float side = Mathf.Clamp((s.y - t.y) / .25f, -1, 1);
                var p = one.aLeft ? one.a.left : one.a.right; var q = one.bLeft ? one.b.left : one.b.right;
                p.To(middle + Vector3.up * (side > 0 ? Mathf.Lerp(.03f, .055f, side) : Mathf.Lerp(.03f, -.045f, -side))); q.To(middle + Vector3.up * (side < 0 ? Mathf.Lerp(.03f, .055f, -side) : Mathf.Lerp(.03f, -.045f, side)));
                p.gripGoal = q.gripGoal = .55f; p.speed = q.speed = 3.5f;
            }
        }

        // ---- soft shade under feet ---------------------------------------------------

        private float shade = 1;
        private void Shades()
        {
            if (shade <= 0) return;
            foreach (var one in cast.all)
            {
                if (!one.root.gameObject.activeSelf) continue;
                Vector3 l = one.Bone("L Foot").position, r = one.Bone("R Foot").position, hip = one.Bone("Pelvis").position;
                foreach (var foot in new[] { l, r })
                {
                    float y = Floor(foot.x, foot.z), up = foot.y - y - .07f * one.height / 1.8f;
                    float dark = Mathf.Clamp01(1 - Mathf.Max(0, up) / .22f) * .55f * shade;
                    if (dark < .02f) continue;
                    var f = one.root.forward * .15f * one.height / 1.8f; var s = one.root.right * .085f * one.height / 1.6f;
                    fx.Shade(new Vector3(foot.x, y + .006f, foot.z) + f * .45f, s, f * 1.25f, dark);
                }
                float ground = Floor(hip.x, hip.z), above = hip.y - ground;
                if (above < 1.3f)
                {
                    float wide = one.height * .19f;
                    fx.Shade(new Vector3(hip.x, ground + .005f, hip.z), one.root.right * wide, one.root.forward * wide, .42f * shade * Mathf.Clamp01(1.5f - above));
                }
            }
        }

        // ---- the camera ----------------------------------------------------------------

        private struct View
        {
            public Vector3 eye, aim; public float fov, stop; public Vector3? sharp;
            public View(Vector3 eye, Vector3 aim, float fov = 42, float stop = 0, Vector3? sharp = null) { this.eye = eye; this.aim = aim; this.fov = fov; this.stop = stop; this.sharp = sharp; }
        }
        private Func<View> shot = () => new View(new Vector3(8.5f, 2, 1.5f), Vector3.up);
        private View now, from;
        private float blend = 1, blendTime = 1, shotAge, shake, hand = .5f, seed, faces;

        private void Cut(Func<View> to, float handheld = .5f) { shot = to; blend = 1; shotAge = 0; hand = handheld; seed += 17.3f; Reach(); Note("cut"); }
        /// <summary>Shadows only as far as this shot needs them, so they stay crisp up close.</summary>
        private void Reach() { if (yard == null) return; var v = shot(); look.ShadowReach(Mathf.Clamp((v.aim - v.eye).magnitude * 2.4f + 4, 8, 26)); }
        private void Cut(Vector3 eye, Vector3 aim, float fov = 42, float stop = 0, float handheld = .5f) { var v = new View(eye, aim, fov, stop); Cut(() => v, handheld); }
        /// <summary>A shot that slowly travels while it lasts.</summary>
        private void Push(View a, View b, float seconds, float handheld = .5f) => Cut(Slide(a, b, seconds), handheld);
        private Func<View> Slide(View a, View b, float seconds)
        {
            float start = (float)clock;
            return () => Mix(a, b, Ease(Mathf.Clamp01(((float)clock - start) / seconds)));
        }
        private void Drift(Func<View> to, float seconds, float handheld = .5f) { from = now; shot = to; blend = 0; blendTime = seconds; hand = handheld; Note("drift"); }
        private static View Mix(View a, View b, float t)
        {
            var eye = Vector3.Lerp(a.eye, b.eye, t);
            var way = Vector3.Slerp((a.aim - a.eye).normalized, (b.aim - b.eye).normalized, t);
            float far = Mathf.Lerp((a.aim - a.eye).magnitude, (b.aim - b.eye).magnitude, t);
            return new View(eye, eye + way * far, Mathf.Lerp(a.fov, b.fov, t), Mathf.Lerp(a.stop, b.stop, t),
                a.sharp.HasValue || b.sharp.HasValue ? Vector3.Lerp(a.sharp ?? a.aim, b.sharp ?? b.aim, t) : (Vector3?)null);
        }

        private void Frame(float seconds)
        {
            shotAge += seconds;
            var to = shot();
            if (blend < 1)
            {
                blend = Mathf.Min(1, blend + seconds / Mathf.Max(.01f, blendTime));
                to = Mix(from, to, Ease(blend));
            }
            now = to;
            var turn = Quaternion.LookRotation(to.aim - to.eye);
            float t = (float)clock;
            float N(float k, float speed) => Mathf.PerlinNoise(seed + k, t * speed) * 2 - 1;
            float still = calm ? 0 : hand;
            turn *= Quaternion.Euler(N(1, .35f) * .55f * still, N(4, .31f) * .6f * still, N(7, .27f) * .35f * still);
            var eye = to.eye + turn * new Vector3(N(11, .3f), N(14, .34f), 0) * (.012f * still);
            shake = Mathf.MoveTowards(shake, 0, seconds * (.35f + shake * 2.2f));
            if (shake > 0 && !calm)
            {
                turn *= Quaternion.Euler(N(21, 13) * 2.4f * shake, N(24, 12) * 2.0f * shake, N(27, 11) * 1.6f * shake);
                eye += new Vector3(N(31, 12), N(34, 13), N(37, 12)) * (.05f * shake);
            }
            lens.transform.SetPositionAndRotation(eye, turn);
            lens.fieldOfView = to.fov;
            // A little light from beside the camera, so faces read at night.
            if (faces > 0) look.Lamp("faces", eye + turn * new Vector3(-.55f, .45f, -.1f), new Color(.80f, .86f, 1), faces, 5.5f, true); else look.Out("faces");
            if (to.stop > 0) look.Focus(((to.sharp ?? to.aim) - eye).magnitude, to.stop, 62); else look.Focus(0);
        }

        // ---- asking for a button --------------------------------------------------------

        private sealed class Request { public string icon; public Func<Vector3> at; public float age, fill, press; public bool hold, gone; public float leave; }
        private Request ask, last;

        private Request Ask(string icon, Func<Vector3> at = null, bool hold = false)
        {
            return ask = new Request { icon = icon, at = at, hold = hold };
        }
        private void Asked() { if (ask != null) { last = ask; last.gone = true; ask = null; } }
        private void TickAsk(float seconds)
        {
            if (ask != null) { ask.age += seconds; ask.press = Mathf.MoveTowards(ask.press, held ? 1 : 0, seconds * 9); }
            if (last != null) { last.leave += seconds; if (last.leave > .35f) last = null; }
        }

        private bool Press => pressed || auto && ask != null && !ask.hold && ask.age > .8f;
        private bool Down => held || auto && ask != null && ask.age > .6f;
        private Vector2 Steer => auto ? wish : steer;

        /// <summary>Waits for the button. A small hint comes first, and later the story goes on by itself.</summary>
        private IEnumerator Button(Func<Vector3> at, string hint = null, float patience = 13)
        {
            pressed = false;
            var mine = Ask("space", at);
            bool hinted = hint == null;
            while (!Press && mine.age < patience)
            {
                if (!hinted && mine.age > 6) { hinted = true; Talk(hint); }
                yield return null;
            }
            voice.Play("soft", .5f);
            Asked();
        }

        /// <summary>Holding the button moves something along. Letting go lets it sink back a little.</summary>
        private IEnumerator Holding(Func<Vector3> at, float seconds, Action<float> what, string hint = null, float sink = .35f, float patience = 9)
        {
            var mine = Ask("space", at, true);
            float t = 0; bool hinted = hint == null, helping = false; float waiting = 0;
            while (t < 1)
            {
                bool now = Down || helping;
                if (!now) waiting += step; else if (held) waiting = 0;
                if (!hinted && waiting > 4.5f) { hinted = true; Talk(hint); }
                if (waiting > patience) helping = true;
                t = Mathf.Clamp01(t + step * (now ? 1 / seconds : -sink / seconds));
                mine.fill = t;
                what(t);
                yield return null;
            }
            Asked();
        }

        // ---- reflections --------------------------------------------------------------------

        private void Mirror()
        {
            mirror = FindFirstObjectByType<ReflectionProbe>(FindObjectsInactive.Include);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = sky.map;
            RenderSettings.reflectionIntensity = 1;
            if (mirror == null) return;
            mirror.enabled = true; mirror.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            mirror.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            mirror.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            mirror.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
            mirror.cullingMask = ~(1 << StoryLook.Actors);
            mirror.importance = 100; mirror.boxProjection = false; mirror.nearClipPlane = .1f; mirror.farClipPlane = 900;
        }
        /// <summary>What shiny things near this place should mirror.</summary>
        private void Reflect(Vector3 at, float size, float power = 1)
        {
            if (mirror == null) return;
            mirror.transform.position = at; mirror.size = Vector3.one * size; mirror.center = Vector3.zero; mirror.intensity = power;
            mirror.RenderProbe();
        }
    }
}
