using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Everybody's first time off the ground, all the way around town and home again.</summary>
    internal sealed partial class StoryNight
    {

        private static readonly Vector3 LiftSpot = new Vector3(5.0f, 0, 1.15f);
        private readonly Way sky1 = new Way(new Vector3(5.0f, 2.5f, 1.15f), new Vector3(4.2f, 11, 9), new Vector3(-12, 17, 42), new Vector3(-46, 14, 74), new Vector3(-54, 8, 96), new Vector3(-24, 3.7f, 104), new Vector3(14, 3.2f, 84), new Vector3(42, 3.2f, 52), new Vector3(64, 3.6f, 18), new Vector3(90, 7.5f, -5),
            new Vector3(118, 17, -31), new Vector3(140, 21, -78), new Vector3(152, 22, -122), new Vector3(170, 22, -180), new Vector3(184, 19, -236), new Vector3(160, 13, -274), new Vector3(112, 11, -281), new Vector3(62, 12, -288), new Vector3(18, 17, -290), new Vector3(-28, 23, -250), new Vector3(-54, 26, -188), new Vector3(-46, 29, -120), new Vector3(-18, 29, -60), new Vector3(2, 21, -20), new Vector3(5.2f, 9, -4), new Vector3(5.0f, 2.2f, 1.6f));

        private readonly float[] seat = { -1.98f, -.92f, 0, .86f, 1.72f };                 // Luke, Paul, Lyla, Maria, Luna
        private Vector3 flockAt; private float flockBank, flockPitch, thrust, wobble = 1;
        private StoryRig[] line;

        private Vector3 Seat(int i, out Quaternion frame)
        {
            float t = (float)clock;
            float N(float k, float speed) => Mathf.PerlinNoise(i * 7.7f + k, t * speed) * 2 - 1;
            frame = Quaternion.LookRotation(flockWay, Vector3.up) * Quaternion.Euler(0, 0, -flockBank);
            float x = seat[i], back = -.16f * Mathf.Abs(x);
            return flockAt + frame * new Vector3(x + .05f * N(1, .4f) * wobble, (.13f * N(3, .55f) + .05f * Mathf.Sin(t * 1.7f + i * 1.4f)) * wobble, back + .10f * N(5, .35f) * wobble);
        }

        /// <summary>Feet come down under everybody, and they all face the yard again, a little at a time.</summary>
        private void Level(float t)
        {
            if (!StoryMoves.SoftChanges) { flockTilt = 0; flockBank *= .9f; wobble = 1 - t; flockWay = Vector3.Slerp(flockWay, Vector3.forward, .1f); return; }
            if (t <= 0) { tiltBefore = flockTilt; bankBefore = flockBank; wobbleBefore = wobble; wayBefore = flockWay; }
            float e = Ease(Mathf.Clamp01(t * 1.25f));
            landed = Ease(t); wobble = wobbleBefore * (1 - e); flockTilt = tiltBefore * (1 - e); flockBank = bankBefore * (1 - e); flockWay = Vector3.Slerp(wayBefore, Vector3.forward, e).normalized;
        }
        private float tiltBefore, bankBefore, wobbleBefore, landed; private Vector3 wayBefore;

        private void Flock()
        {
            float t = (float)clock;
            var near = (lens.transform.position - flockAt).normalized;       // from the side we see them from
            look.Lamp("flock", flockAt + near * 2.7f + Vector3.up * 1.7f + lens.transform.right * -1.1f, new Color(.78f, .86f, 1), 9, 10, true);
            for (int i = 0; i < 5; i++)
            {
                var who = line[i]; float hip = who.leg;
                var at = Seat(i, out var frame);
                float roll = (Mathf.PerlinNoise(i * 3.1f + 40, t * .5f) * 2 - 1) * 9 * wobble, tip = (Mathf.PerlinNoise(i * 5.3f + 80, t * .45f) * 2 - 1) * 7 * wobble;
                var turn = frame * Quaternion.Euler(flockTilt * 74 + tip, 0, roll);
                var foot = at - turn * new Vector3(0, hip, 0);
                if (landed > 0) foot.y = Mathf.Lerp(foot.y, Floor(foot.x, foot.z), landed);
                who.root.SetPositionAndRotation(foot, turn);
            }
        }

        /// <summary>Little flames from ten boots.</summary>
        private void Boots()
        {
            if (thrust <= .01f) return;
            float t = (float)clock;
            for (int i = 0; i < 5; i++)
            {
                var who = line[i]; var tint = suits[who].light; float size = who.height / 1.8f;
                foreach (string side in new[] { "L", "R" })
                {
                    var foot = who.Bone(side + " Foot").position; var way = (foot - who.Bone(side + " Calf").position).normalized; foot += way * .05f * size;
                    float flick = .75f + .25f * Mathf.Sin(t * 41 + i * 9 + (side == "L" ? 0 : 2)), far = (.16f + .42f * flockTilt) * size * flick * thrust;
                    if (StoryEye.RealFlames) fx.Flame(foot, way, far * 1.2f, .062f * size, tint * thrust, t, i * 2 + (side == "L" ? 0 : 1));
                    else
                    {
                        fx.Line(foot, foot + way * far, .040f * size, Color.Lerp(tint, Color.white, .15f) * (1.0f * thrust));
                        fx.Line(foot, foot + way * far * .55f, .018f * size, Color.white * (1.3f * thrust));
                    }
                    fx.Glow(foot, .12f * size, tint * (.5f * thrust));
                    if (fx.Chance() < .22f * thrust) fx.sparks.Add(new StoryFx.Spark { at = foot + way * far, speed = way * 1.4f + fx.Scatter() * .35f + flockWay * (flockTilt * 5), color = tint * .55f, size = fx.Chance(.006f, .016f) * size, life = fx.Chance(.5f, 1.1f), drag = 2.2f, floor = float.NegativeInfinity });
                }
            }
        }

        // ---- the town underneath ------------------------------------------------------------------

        private float marksUp;
        private readonly Vector3[] cars = new Vector3[34];
        private void TownLights()
        {
            var eye = lens.transform.position; var look_ = lens.transform.forward; float t = (float)clock;
            foreach (var one in map.lamps)
            {
                var p = new Vector3(one.x, one.y, one.z); var way = p - eye; float far = way.magnitude;
                if (far > 420 || Vector3.Dot(way, look_) < 0) continue;
                bool big = one.w > .5f && one.w < 1.5f; var tint = big ? new Color(1, .70f, .38f) : new Color(1, .82f, .58f);
                fx.Glow(p, (big ? .9f : .6f) + far * .0032f, tint * .34f, 8); fx.Glow(p, .16f + far * .0010f, new Color(1.4f, 1.1f, .8f), 6);
            }
            // A few people still out, on the big road.
            for (int i = 0; i < cars.Length; i++)
            {
                bool west = i % 2 == 0; float lane = west ? -258.5f - i % 4 * 1.7f : -266 + i % 4 * 1.2f, speed = 13 + i % 5 * 1.4f;
                float x = Mathf.Repeat(i * 71.3f + (west ? -1 : 1) * t * speed, 900) - 380;
                var p = new Vector3(x, .7f, lane); var way = new Vector3(west ? -1 : 1, 0, 0); float far = (p - eye).magnitude;
                if (far > 520) continue;
                bool toward = Vector3.Dot(way, eye - p) > 0; var tint = toward ? new Color(1.2f, 1.15f, 1.0f) : new Color(1.1f, .08f, .05f);
                foreach (int s in new[] { -1, 1 }) { var q = p + way * (toward ? 2 : -2) + Vector3.forward * (s * .7f); fx.Glow(q, .22f + far * .0022f, tint * .9f, 6); }
                if (toward) fx.Glow(p + way * 4, 1.8f, tint * .10f, 8);
            }
            if (marksUp <= .01f) return;
            for (int i = 0; i < Places.Length; i++)
            {
                // Where each piece came down, a thread of light still stands.
                var p = Places[i]; float beat_ = .75f + .25f * Mathf.Sin(t * 2.4f + i), far = (p - eye).magnitude;
                float wide = .22f + far * .0019f;
                fx.Ribbon(new[] { p, p + Vector3.up * 16, p + Vector3.up * 46 }, u => wide * (1 - .4f * u), u => Ice * (.8f * (1 - u) * marksUp * beat_));
                fx.Glow(p + Vector3.up * 1.0f, 2.2f + far * .010f, Ice * (.28f * marksUp * beat_)); 
            }
        }

        // ---- rings to fly through --------------------------------------------------------------------

        private sealed class Gate { public float s; public Vector3 at; public Vector3 way; public bool done; public float pop; public int note; }
        private readonly List<Gate> gates = new List<Gate>();
        private void Gates()
        {
            float t = (float)clock;
            foreach (var one in gates)
            {
                if (one.done) { one.pop += step; if (one.pop > .8f) continue; }
                var side = Vector3.Cross(Vector3.up, one.way).normalized; var up = Vector3.Cross(one.way, side);
                float r = one.done ? 3.6f + one.pop * 9 : 3.6f + .10f * Mathf.Sin(t * 2 + one.note), fade = one.done ? 1 - one.pop / .8f : Mathf.Clamp01(1.25f - (one.at - lens.transform.position).magnitude / 190);
                if (fade <= 0) continue;
                fx.Ring(one.at, side * r, up * r, .075f, Color.Lerp(Ice, Gold, one.note / 6f) * (.85f * fade), 48);
                for (int i = 0; i < 6; i++) { float a = t * .7f + i * Mathf.PI / 3; fx.Glow(one.at + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r, .30f, Color.Lerp(Ice, Gold, one.note / 6f) * (.8f * fade), 8); }
            }
        }

        private void SkyLight()
        {
            look.Air(420, 3800, new Color(.030f, .044f, .075f), 5200);
            room["walls+hall"].enabled = false;
            look.Key(Moon, new Color(.60f, .76f, 1), .95f);
            look.key.cullingMask = ~(1 << Indoors);
            look.ShadowReach(14);
            look.Ambient(new Color(.12f, .16f, .26f), new Color(.10f, .115f, .16f), new Color(.075f, .065f, .06f));
            look.grade.postExposure.value = .95f; look.bloom.intensity.value = .48f;
            foreach (string lamp in new[] { "porch", "door", "string", "string2", "play" }) look.Out(lamp);
            faces = 1.1f;
        }

        // ---- the scene -----------------------------------------------------------------------------------

        private IEnumerator Fly()
        {
            line = new[] { luke, paul, lyla, maria, luna };
            foreach (var one in cast.all) { one.Calm(); one.Feel("smile", .3f); }
            Bars(false);
            Go(Over(.8f, t => mapShow = 1 - t));
            thrust = 0; flying = false; wobble = 1; landed = 0;
            light.Add(Boots);
            voice.Hold("podsing", 0, 2); voice.Hold("m_wonder", .35f, 2);
            // Luke first. He looks down. His boots are the subject, from the knee down as they light and leave the grass.
            var from_ = luke.root.position;
            if (StoryEye.KeepHeads) Push(new View(from_ + new Vector3(.62f, .16f, .84f), from_ + new Vector3(0, .15f, 0), 28), new View(from_ + new Vector3(.62f, .24f, .90f), from_ + new Vector3(0, .32f, 0), 30), 2.4f);
            else Push(new View(luke.root.position + new Vector3(.95f, .28f, -1.05f), luke.root.position + new Vector3(0, .22f, 0), 40), new View(luke.root.position + new Vector3(.95f, .34f, -1.15f), luke.root.position + new Vector3(0, .42f, 0), 42), 2.4f);
            Watch(luke, () => luke.root.position + luke.root.forward * .4f);
            voice.Play("thruston", .8f); voice.Hold("thrust", .16f, .5f);
            free.Add(luke); luke.Feel("wide", 1);
            float[] rise = new float[5];
            Vector3[] ground = new Vector3[5]; Quaternion[] facing = new Quaternion[5];
            for (int i = 0; i < 5; i++) { ground[i] = line[i].root.position; facing[i] = line[i].root.rotation; }
            void Hover(int i, float much)
            {
                var who = line[i]; float t = (float)clock;
                free.Add(who);
                var p = ground[i]; p.y = Floor(p.x, p.z) + rise[i] * much + .035f * Mathf.Sin(t * 2.6f + i * 2) * much;
                var lean = Quaternion.Euler((Mathf.PerlinNoise(i * 3, t * .9f) - .5f) * 30 * much, 0, (Mathf.PerlinNoise(i * 3 + 50, t * .8f) - .5f) * 34 * much);
                who.root.SetPositionAndRotation(p, facing[i] * lean);
                if (Holding(who)) return;
                var c = who.Bone("Spine2").position; var r = who.root.right; float k = who.height;
                who.left.To(c - r * k * .27f + Vector3.up * k * (.02f + .07f * Mathf.Sin(t * 5 + i)), much * .9f); who.right.To(c + r * k * .27f + Vector3.up * k * (.02f - .07f * Mathf.Sin(t * 5 + i)), much * .9f);
            }
            float up = 0; thrust = 1; bool all = false; float others = 0;
            rise[0] = .24f; rise[1] = .20f; rise[2] = .17f; rise[3] = .22f; rise[4] = .30f;
            var hover = Go(Hovering());
            IEnumerator Hovering()
            {
                while (true)
                {
                    up = Mathf.MoveTowards(up, 1, step * 1.3f); Hover(0, Ease(up));
                    if (all) { others = Mathf.MoveTowards(others, 1, step * .9f); for (int i = 1; i < 5; i++) Hover(i, Ease(Mathf.Clamp01(others * 1.6f - i * .12f))); }
                    yield return null;
                }
            }
            yield return Wait(.35f);
            Go(Later(.9f, () => { Watch(luke, paul); }));
            yield return Say("l11", 0);
            AllWatch(luke); Watch(luke, paul);
            all = true; voice.Play("thruston", .7f, .85f); voice.Hold("thrust", .30f, 1);
            Cut(Slide(new View(new Vector3(7.05f, 1.20f, 4.55f), new Vector3(4.60f, 1.08f, 2.85f), 50), new View(new Vector3(7.25f, 1.10f, 4.45f), new Vector3(4.70f, 1.15f, 2.55f), 52), 8), .6f);
            foreach (var one in cast.all) { one.Feel("wide", .9f); one.Feel("browUp", .7f); }
            Watch(paul, () => paul.root.position + paul.root.forward * .5f); Watch(luna, maria); Watch(maria, luna); Watch(lyla, paul);
            yield return Wait(.55f);
            Watch(paul, maria);
            yield return Say("p10", .1f);
            Watch(maria, paul);
            yield return Say("m09", .1f);
            // Hands. Every hand has to have another hand in it.
            hover.Stop();
            flying = true; flockWay = Vector3.forward; flockTilt = 0; flockBank = 0;
            var begin = new Vector3[5]; var was = new Quaternion[5];
            for (int i = 0; i < 5; i++) { begin[i] = line[i].root.position; was[i] = line[i].root.rotation; line[i].left.Rest(); line[i].right.Rest(); if (line[i].Playing != "m.breathe" && line[i].Playing != "f.idle") line[i].Play(i < 2 ? "m.breathe" : "f.idle", .5f); }
            float base_ = Floor(LiftSpot.x, LiftSpot.z) + .95f;
            flockAt = LiftSpot + Vector3.up * (base_ + .25f);
            Hold(luke, false, paul, true); Hold(paul, false, lyla, true); Hold(lyla, false, maria, true); Hold(maria, false, luna, true);
            yield return Over(1.5f, t => { Flock(); for (int i = 0; i < 5; i++) { float e = Ease(Mathf.Clamp01(t * 1.25f - i * .04f)); var p = line[i].root.position; var q = line[i].root.rotation; line[i].root.SetPositionAndRotation(Vector3.Lerp(begin[i], p, e), Quaternion.Slerp(was[i], q, e)); } });
            Cut(Slide(new View(new Vector3(2.95f, .80f, 4.30f), new Vector3(5.05f, 1.22f, 1.15f), 57), new View(new Vector3(3.10f, .66f, 4.20f), new Vector3(5.05f, 1.36f, 1.15f), 56), 6), .5f);
            AllWatch(() => lens.transform.position + Vector3.up * .6f);
            Watch(luna, maria); Watch(maria, luna);
            float bounce = 0;
            Go(Say("u08"));
            foreach (var one in cast.all) { one.Feel("smile", .8f); one.Feel("wide", .4f); one.Feel("browUp", .3f); }
            for (float t = 0; t < 1.1f; t += step) { bounce = Mathf.Abs(Mathf.Sin(t * 6)) * .16f * (1 - t / 1.3f); Flock(); luna.root.position += Vector3.up * bounce; yield return null; }
            // Hold on, and up.
            voice.Hold("m_fly", .75f, 1.2f, 1, false); voice.Hold("m_wonder", 0, 1.5f);
            Watch(luna, () => new Vector3(5, 30, 20)); AllWatch(() => flockAt + new Vector3(0, 9, 7));
            float start = flockAt.y, high = start;
            yield return Holding(() => flockAt + Vector3.up * .95f, 2.0f, t => { high = Mathf.Lerp(start, 2.5f, t * t * (3 - 2 * t)); flockAt = new Vector3(LiftSpot.x, high, LiftSpot.z); thrust = 1 + .8f * t; voice.Hold("thrust", .30f + .35f * t, .2f, 1 + .25f * t); Flock(); }, null, .5f, 5);
            Recorded("takeoff", flying && high >= 2.49f);
            yield return Aloft();
        }

        private IEnumerator Aloft()
        {
            voice.Play("streak", .6f, .8f); voice.Hold("wind", .35f, 2); voice.Hold("amb_night", .2f, 3); shake = .3f;
            fx.Burst(new Vector3(LiftSpot.x, .1f, LiftSpot.z), 60, new Color(.5f, .6f, .75f), 4, .03f, .9f, 0, 2.5f);
            yard["far"].enabled = false; town.Show(true); water.gameObject.SetActive(true); if (!light.Contains(Water)) light.Add(Water); light.Add(TownLights); light.Add(Gates);
            if (mirror != null) mirror.enabled = false;
            shade = 0; marksUp = 1;
            gates.Clear();
            // One ring for each piece, a little to one side of the easy way.
            int[] near = { 4, 6, 9, 11, 14, 17, 20 }; float[] aside = { 1.6f, -2.2f, 2.0f, -2.4f, 2.2f, -2.0f, 1.8f }, above = { .5f, .8f, -.6f, 1.2f, .6f, 1.4f, -.8f };
            for (int i = 0; i < 7; i++) { float s0 = sky1.Point(near[i]); var toward = sky1.Toward(s0); gates.Add(new Gate { s = s0, at = sky1.At(s0) + Vector3.Cross(Vector3.up, toward).normalized * aside[i] + Vector3.up * above[i], way = toward, note = i }); }
            // Up past the roof.
            Cut(() => new View(new Vector3(3.15f, .85f, 4.25f), flockAt, 60), .8f);
            float s = 0, speed = 2.2f; Vector2 off = Vector2.zero, pushing = Vector2.zero; flockTilt = 0;
            Vector3 smooth = flockWay, bearing = flockWay; float tipping = 0; int next = 0;
            Vector3 cam = Vector3.zero, camWay = Vector3.forward;
            Func<View> chase = () =>
            {
                var side = Vector3.Cross(Vector3.up, camWay).normalized;
                return new View(cam - camWay * 3.9f + Vector3.up * 1.25f, cam + camWay * 9 + Vector3.up * .15f, 58);
            };
            var cues = new List<(float at, Action what)>
            {
                (sky1.Point(1) - 1, () => { SkyLight(); }),
                (sky1.Point(1) + 2, () => { cam = flockAt; camWay = smooth; Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; return new View(cam + camWay * 3.9f + side * 1.7f + Vector3.up * .15f, cam + side * -.1f + Vector3.up * .05f, 52); }, .7f); AllWatch(() => lens.transform.position + smooth * 2 + Vector3.up * .5f); Talk("l12"); }),
                (sky1.Point(2) + 4, () => { Watch(lyla, new Vector3(0, 2, 0)); Cut(() => { var b = lyla.Bone("Spine2").position; var home = new Vector3(-3, 1, 0); var w = (home - b).normalized; return new View(b - w * 1.9f + Vector3.up * .75f, b + w * 6 - Vector3.up * .3f, 50); }, .6f); }),
                (sky1.Point(2) + 9, () => Talk("y07")),
                (sky1.Point(3) + 4, () => { AllWatch(() => flockAt + smooth * 30 + Vector3.up * 2); Cut(chase, .8f); Ask("arrows"); }),
                (sky1.Point(5) + 14, () => { AllWatch(() => new Vector3(400, 60, -200)); Watch(maria, () => flockAt + smooth * 18 - Vector3.up * 4); Talk("m10"); }),
                (sky1.Point(6) + 26, () => { Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; return new View(cam - side * 4.4f + camWay * 1.3f - Vector3.up * 1.7f, cam + camWay * .5f + Vector3.up * .25f, 52); }, .7f); Watch(luna, () => luna.root.position - Vector3.up * 3 + smooth * 3); }),
                (sky1.Point(7) + 26, () => { AllWatch(() => flockAt + smooth * 30); Cut(chase, .8f); }),
                (sky1.Point(11) - 6, () => { Watch(luke, () => Places[1] + Vector3.up * 4); Talk("l13"); }),
                (sky1.Point(12) + 10, () => { Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; return new View(cam + camWay * 3.4f - side * 2.6f + Vector3.up * .5f, cam - side * .35f, 50); }, .7f); foreach (var one in cast.all) one.Feel("smile", 1); }),
                (sky1.Point(13) + 14, () => { Cut(chase, .8f); AllWatch(() => flockAt + smooth * 30); }),
                (sky1.Point(18) + 20, () => { Cut(() => { var side = Vector3.Cross(Vector3.up, camWay).normalized; return new View(cam + camWay * 3.2f - side * 1.9f + Vector3.up * .35f, cam - side * 1.45f + Vector3.up * .05f, 44); }, .6f); Watch(luke, () => flockAt + Vector3.up * 40 + smooth * 20); }),
                (sky1.Point(18) + 26, () => { Talk("l14"); After(1.25f, () => { Watch(paul, luke); Watch(luke, paul); Talk("p11"); }); }),
                (sky1.Point(19) + 16, () => { Cut(chase, .8f); AllWatch(() => flockAt + smooth * 30 - Vector3.up * 6); }),
                (sky1.Point(23) + 12, () => { Cut(() => new View(new Vector3(8.75f, 1.05f, 2.55f), flockAt * .8f + new Vector3(5, 1.2f, 1.4f) * .2f, 56), .7f); YardLight(); town.Show(true); }),
            };
            float total = sky1.Total;
            while (s < total - .4f)
            {
                float t = s / total;
                float want = s < 10 ? 5.5f : s < 26 ? 11 : s > total - 9 ? 2.4f : s > total - 34 ? 7.5f : flockAt.y < 5 ? 16.5f : 15;
                speed = Mathf.MoveTowards(speed, want, step * (want > speed ? 5 : 7));
                s += speed * step;
                var way = sky1.Toward(s); var line_ = sky1.At(s);
                while (next < cues.Count && s >= cues[next].at) cues[next++].what();
                // Steering slides them off the easy way and lets them drift back.
                bool can = s > 30 && s < total - 45;
                var gate = gates.Find(g => !g.done);
                if (gate != null) { var side0 = Vector3.Cross(Vector3.up, gate.way).normalized; var d = gate.at - sky1.At(gate.s); float near_ = gate.s - s; wish = near_ < 45 ? Vector2.ClampMagnitude((new Vector2(Vector3.Dot(d, side0), d.y) - off) * .8f, 1) : Vector2.zero; }
                var stick = can ? Steer : Vector2.zero;
                if (stick.magnitude > .2f && ask != null && ask.age > 1.5f || ask != null && ask.age > 6) Asked();
                pushing = Vector2.Lerp(pushing, new Vector2(stick.x * 6.2f, stick.y * 4.2f), 1 - Mathf.Exp(-3.2f * step));
                off += pushing * step; off -= off * ((can ? .22f : 1.1f) * step);
                float lowest = flockAt.y < 6 ? -1.6f : -4; off = new Vector2(Mathf.Clamp(off.x, -8, 8), Mathf.Clamp(off.y, lowest, 6));
                var side = Vector3.Cross(Vector3.up, way).normalized;
                flockAt = line_ + side * off.x + Vector3.up * off.y;
                // They lean into a bend and out of it again. The path itself has corners.
                if (StoryMoves.SoftChanges) { bearing = Vector3.Slerp(bearing, way, 1 - Mathf.Exp(-10 * step)).normalized; smooth = Vector3.Slerp(smooth, bearing, 1 - Mathf.Exp(-10 * step)).normalized; }
                else smooth = Vector3.Slerp(smooth, way, 1 - Mathf.Exp(-5 * step)).normalized;
                var flat_ = new Vector3(smooth.x, 0, smooth.z); if (flat_.sqrMagnitude < .02f) flat_ = Vector3.forward;
                var ahead = sky1.Toward(s + 9); float turn = Vector3.SignedAngle(new Vector3(way.x, 0, way.z), new Vector3(ahead.x, 0, ahead.z), Vector3.up);
                flockBank = Mathf.Lerp(flockBank, Mathf.Clamp(turn * 1.1f + pushing.x * 4.2f, -38, 38), 1 - Mathf.Exp(-2.6f * step));
                float lying = s < 12 || s > total - 11 ? 0 : 1, over = s > total - 40 ? .75f : .55f;
                flockTilt = StoryMoves.SoftChanges ? Mathf.SmoothDamp(flockTilt, lying, ref tipping, .25f, over * 1.3f, step) : Mathf.MoveTowards(flockTilt, lying, step * over);
                flockWay = Vector3.Slerp(flat_.normalized, new Vector3(smooth.x, Mathf.Clamp(smooth.y, -.5f, .5f), smooth.z).normalized, flockTilt).normalized;
                wobble = Mathf.Lerp(wobble, can ? .75f : .45f, step); thrust = Mathf.MoveTowards(thrust, s > total - 14 ? .8f : 1.35f, step);
                Flock();
                cam = Vector3.Lerp(cam, flockAt, 1 - Mathf.Exp(-7 * step)); if ((cam - flockAt).magnitude > 6) cam = flockAt; camWay = Vector3.Slerp(camWay, smooth, 1 - Mathf.Exp(-3.0f * step)).normalized;
                voice.Hold("thrust", .30f + .08f * pushing.magnitude * .2f, .3f, 1 + .02f * (speed - 12)); 
                foreach (var one in gates)
                    if (!one.done && s >= one.s)
                    {
                        one.done = true; bool through = (flockAt - one.at).magnitude < 4.2f;
                        Recorded("ring-" + (one.note + 1), through);
                        voice.Play("note" + one.note, through ? .85f : .35f); if (through) { voice.Play("ding", .35f, .8f + .06f * one.note); fx.Burst(flockAt + smooth * 3, 90, Color.Lerp(Ice, Gold, one.note / 6f) * .8f, 7, .075f, 1.2f, .6f, 1.5f); }
                    }
                // Low over the lake, ten boots leave ten lines in the water.
                if (flockAt.y < 5.2f && s > 60 && s < total * .5f && map.Wet(flockAt.x, flockAt.z))
                    for (int k = 0; k < 3; k++)
                    {
                        var who = line[(int)(fx.Chance() * 4.99f)]; var p = who.Bone("L Foot").position; p.y = -.1f;
                        fx.sparks.Add(new StoryFx.Spark { at = p, speed = new Vector3(fx.Chance(-.8f, .8f), fx.Chance(1.0f, 2.8f), fx.Chance(-.8f, .8f)) + smooth * 3, color = new Color(.45f, .60f, .85f) * .35f, size = fx.Chance(.02f, .06f), life = .9f, fall = 6, drag = 1.2f, floor = -.1f });
                    }
                yield return null;
            }
            Asked(); wish = Vector2.zero;
            // Down, softly, more or less together.
            var land = flockAt; float ground = Floor(land.x, land.z) + .95f;
            yard["far"].enabled = true; town.Show(false); water.gameObject.SetActive(false); light.Remove(Water); light.Remove(TownLights); light.Remove(Gates); marksUp = 0; YardLight(); if (mirror != null) mirror.enabled = true;
            shade = 1;
            voice.Hold("wind", 0, 1); voice.Hold("amb_night", .55f, 2); voice.Hold("m_fly", 0, 4); voice.Hold("m_yard", .4f, 4);
            yield return Over(1.3f, t => { flockAt = new Vector3(land.x, Mathf.Lerp(land.y, ground, Ease(t)), land.z); Level(t); thrust = 1.2f * (1 - t * t); voice.Hold("thrust", .3f * (1 - t), .1f); Flock(); });
            voice.Hold("thrust", 0, .2f);
            for (int i = 0; i < 5; i++) { voice.Play("grass" + i % 4, .4f, fx.Chance(.9f, 1.1f)); free.Remove(line[i]); var p = line[i].root.position; line[i].root.rotation = Quaternion.Euler(0, line[i].root.eulerAngles.y, 0); }
            thrust = 0; light.Remove(Boots); flying = false; look.Out("flock");
            Recorded("landed", gates.Count == 7 && gates.TrueForAll(gate => gate.done));
            foreach (var one in cast.all) { one.Feel("smile", 1); one.Stand(.4f); }
            AllWatch(maria); Watch(maria, paul); Watch(paul, luna);
            yield return Wait(1.3f);
            LetGo();
            yield return Fading(1, .8f);
        }
    }
}
