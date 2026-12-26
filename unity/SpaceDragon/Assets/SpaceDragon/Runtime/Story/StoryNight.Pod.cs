using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>The pod opens, half a dragon stands up in the air, and Lyla asks why.</summary>
    internal sealed partial class StoryNight
    {
        /// <summary>Seven places the rest of it came down. The same seven the later chapters go to.</summary>
        private static readonly Vector3[] Places =
        {
            new Vector3(38, 0, 54), new Vector3(150, 1, -112), new Vector3(128, 1, -42), new Vector3(172, 0, -300), new Vector3(96, 1, -262), new Vector3(24, 1, -312), new Vector3(-62, 1, -170)
        };

        private StoryGhost ghost; private StoryMap map;
        private float ghostTurn, mapShow; private int marked;
        private Transform cardA, cardB; private float cardShowA, cardShowB;

        private void BuildPod()
        {
            ghost = new StoryGhost(stage, paint);
            map = new StoryMap(stage, paint);
            cardA = Card("ui_card_sign.jpg"); cardB = Card("ui_card_paul.jpg");
        }

        private Transform Card(string picture)
        {
            // A rounded picture in the air, a little larger than a real one.
            const float w = .25f, h = .3125f, r = .030f; const int n = 6;
            var v = new List<Vector3> { Vector3.zero }; var u = new List<Vector2> { new Vector2(.5f, .5f) }; var f = new List<int>();
            foreach (var (cx, cy, a0) in new[] { (w / 2 - r, h / 2 - r, 0f), (-w / 2 + r, h / 2 - r, 90f), (-w / 2 + r, -h / 2 + r, 180f), (w / 2 - r, -h / 2 + r, 270f) })
                for (int i = 0; i <= n; i++) { float a = (a0 + 90f * i / n) * Mathf.Deg2Rad; var p = new Vector3(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a), 0); v.Add(p); u.Add(new Vector2(.5f + p.x / w, .5f + p.y / h)); }
            int k = v.Count - 1;
            for (int i = 0; i < k; i++) { f.AddRange(new[] { 0, 1 + (i + 1) % k, 1 + i }); f.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % k }); }
            var mesh = paint.Keep(new Mesh { name = picture }); mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(f, 0); mesh.RecalculateBounds();
            var normals = new Vector3[v.Count]; for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.back; mesh.normals = normals;
            var card = Thing("Story." + picture, mesh, paint.Lit(picture, Color.black, Color.white * .95f, .2f, 0, null, StoryFiles.Picture(picture)));
            card.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            card.gameObject.SetActive(false);
            return card;
        }
        private void ShowCard(Transform card, float much, Vector3 at)
        {
            card.gameObject.SetActive(much > .01f);
            if (much <= .01f) return;
            float pop = 1 + .18f * Mathf.Sin(Mathf.Clamp01(much) * Mathf.PI) * (much < 1 ? 1 : 0);
            card.localScale = Vector3.one * (Ease(much) * pop);
            card.SetPositionAndRotation(at + Vector3.up * .012f * Mathf.Sin((float)clock * 1.7f + at.x), Quaternion.LookRotation(at - lens.transform.position) * Quaternion.Euler(0, 6 * Mathf.Sin((float)clock * 1.1f), 0));
            fx.Glow(card.position + (card.position - lens.transform.position).normalized * .03f, .24f * much, Ice * .22f);
        }

        private void Hologram()
        {
            float t = (float)clock;
            if (ghost.root.gameObject.activeSelf)
            {
                ghost.root.SetPositionAndRotation(pod.position + new Vector3(0, 1.28f + .03f * Mathf.Sin(t * .9f), 0), Quaternion.Euler(-4, -134 + ghostTurn + 9 * Mathf.Sin(t * .45f), 3 * Mathf.Sin(t * .7f)));
                ghost.Tick(step, t, lens.transform.position, calm);
                Beam(ghost.Reveal * (1 - mapShow));
            }
            if (mapShow > 0)
            {
                map.root.gameObject.SetActive(true);
                map.root.SetPositionAndRotation(pod.position + new Vector3(0, .98f, 0), Quaternion.Euler(0, 6 * Mathf.Sin(t * .25f), 0));
                float e = Ease(mapShow); map.root.localScale = new Vector3(e, e, e);
                Beam(mapShow);
                var u = map.root.right; var v = map.root.forward;
                fx.Ring(map.root.position, u * 1.19f * e, v * 1.19f * e, .006f, Ice * .8f, 64);
                fx.Disc(map.root.position - Vector3.up * .01f, u * 1.25f * e, v * 1.25f * e, Ice * .020f, 40);
                // Home, warm. And the seven.
                var home = map.Spot(new Vector3(-2, 0, 2), .012f);
                fx.Glow(home, .055f * e, Gold * (.75f + .2f * Mathf.Sin(t * 2))); fx.Ring(home, u * .034f * e, v * .034f * e, .005f, Gold * 1.4f, 20);
                for (int i = 0; i < marked; i++)
                {
                    var p = map.Spot(Places[i], .015f); float beat_ = .8f + .2f * Mathf.Sin(t * 3 + i);
                    fx.Mark(p + Vector3.up * .11f, lens.transform.right * .042f, Vector3.up * .042f, .0055f, Ice * (1.5f * beat_));
                    fx.Line(p, p + Vector3.up * .07f, .004f, Ice * .8f); fx.Glow(p, .05f, Ice * (.55f * beat_));
                }
            }
            else if (map.root.gameObject.activeSelf) map.root.gameObject.SetActive(false);
        }
        /// <summary>The cone of light that holds a picture up.</summary>
        private void Beam(float much)
        {
            if (much <= .01f) return;
            var low = heart.position + Vector3.up * .05f; float t = (float)clock;
            for (int i = 0; i < 9; i++)
            {
                float a = i * .698f + t * .22f, w = .55f + .2f * Mathf.Sin(i * 2.4f);
                var top = pod.position + new Vector3(Mathf.Cos(a) * w, 1.08f, Mathf.Sin(a) * w);
                var c = Ice * (.055f * much);
                var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * .10f;
                fx.Triangle(low, top - side, top + side, c * 1.6f, Color.clear, Color.clear);
            }
            fx.Glow(low, .20f, Ice * (.5f * much));
        }

        // ---- the scene ---------------------------------------------------------------------------

        private static readonly Vector3 PaulSee = Around(186, 1.85f), MariaSee = Around(203, 1.90f), LunaSee = Around(219, 1.40f), LylaSee = Around(240, 1.35f), LukeSee = Around(261, 1.75f);

        private IEnumerator Unfold()
        {
            foreach (var one in cast.all) one.Calm();
            Walk(paul, PaulSee.x, PaulSee.z, 1.1f, Landing); Walk(maria, MariaSee.x, MariaSee.z, 1.1f, Landing); Walk(luna, LunaSee.x, LunaSee.z, .9f, Landing); Walk(lyla, LylaSee.x, LylaSee.z, 1.0f, Landing); Walk(luke, LukeSee.x, LukeSee.z, 1.4f, Landing);
            AllWatch(() => heart.position);
            Push(new View(new Vector3(4.05f, .42f, 1.95f), new Vector3(5.55f, .42f, 3.75f), 44), new View(new Vector3(4.20f, .62f, 2.10f), new Vector3(5.55f, .60f, 3.75f), 42), 5);
            voice.Hold("podsing", .5f, .5f); voice.Hold("m_yard", 0, 3);
            if (!light.Contains(Hologram)) light.Add(Hologram);
            yield return Wait(1.1f);
            voice.Play("unfold", .9f);
            yield return Over(2.7f, t => { SetPod(t); podGlow = Mathf.Lerp(.8f, 1.35f, t); if (fx.Chance() < .5f) fx.sparks.Add(new StoryFx.Spark { at = heart.position + fx.Scatter() * .2f, speed = Vector3.up * fx.Chance(.3f, .9f) + fx.Scatter() * .2f, color = Ice * .5f, size = fx.Chance(.003f, .009f), life = 1.6f, drag = .6f, wander = 1.2f, floor = float.NegativeInfinity }); });
            SetPod(1);
            // Half a dragon.
            voice.Hold("m_wonder", .6f, 1.5f);
            ghost.Show(true); ghost.Reveal = 0; ghost.Tail = ghost.Wing = ghost.Legs = 0; ghost.Power = 1; ghostTurn = 58;
            Drift(Slide(new View(new Vector3(3.15f, 1.55f, 1.05f), new Vector3(5.45f, 1.12f, 3.60f), 46), new View(new Vector3(3.35f, 1.35f, 1.25f), new Vector3(5.45f, 1.18f, 3.60f), 44), 9), 1.6f);
            AllWatch(() => ghost.root.position + Vector3.up * .1f);
            foreach (var one in cast.all) { one.Feel("wide", .7f); one.Feel("browUp", .5f); one.Feel("smile", .25f); one.Feel("jaw", .12f); }
            yield return Over(2.6f, t => ghost.Reveal = t);
            ghost.Reveal = 1;
            yield return Wait(.8f);
            // Lyla wants to know about all of it, one thing at a time.
            Vector3 sign = heart.position + new Vector3(-.10f, .34f, -.12f);
            float shown = 0;
            Action mark = () => { if (shown > 0) fx.Mark(sign, lens.transform.right * .085f, Vector3.up * .085f, .011f, Ice * 1.5f, shown); };
            light.Add(mark);
            Go(Over(.8f, t => shown = t));
            Cut(() => new View(new Vector3(6.32f, .98f, 3.12f), lyla.Eyes + new Vector3(.10f, -.08f, .06f), 38, 5, lyla.Eyes), .5f);
            Watch(lyla, () => sign);
            foreach (var one in cast.all) one.Feel("jaw", 0);
            Point(lyla, () => sign);
            yield return Wait(.3f);
            yield return Say("y02", .5f);
            Point(lyla, () => ghost.root.position); Watch(lyla, () => ghost.root.position);
            yield return Say("y03", .35f);
            // The light is curious about her, too.
            float curl = 0;
            Action ribbon = () => Curl(curl);
            light.Add(ribbon);
            AllWatch(lyla);
            Drift(() => new View(new Vector3(6.28f, .86f, 3.02f), lyla.Eyes + new Vector3(.10f, -.12f, .06f), 42, 4, lyla.Eyes), 1.2f, .5f);
            yield return Over(1.1f, t => curl = t);
            var suit = suits[lyla];
            voice.Play("visor", .8f); voice.Play("suit_lyla", .85f);
            lyla.Feel("wide", 1); lyla.Feel("smile", .9f);
            yield return Over(1.5f, t => { suit.Show(suit.reach * t); if (t > .5f) curl = 1 - (t - .5f) * 2; });
            suit.Show(suit.reach); curl = 0; light.Remove(ribbon);
            fx.Burst(lyla.Bone("Spine2").position, 26, new Color(.8f, .95f, 1.1f), 1.4f, .009f, .7f, .1f, 2.5f, .04f);
            // Ding. Her first card.
            Watch(lyla, () => sign);
            yield return Wait(.25f);
            voice.Play("ding", .9f);
            var spotA = Vector3.zero; Action cards = () => { spotA = lyla.root.TransformPoint(new Vector3(.36f, .96f, .22f)); ShowCard(cardA, cardShowA, spotA); ShowCard(cardB, cardShowB, lyla.root.TransformPoint(new Vector3(-.40f, 1.00f, .16f))); };
            light.Add(cards);
            Go(Over(.35f, t => cardShowA = t));
            Drift(() => new View(new Vector3(6.22f, 1.04f, 3.05f), lyla.Eyes + new Vector3(.02f, .02f, .02f), 44), .9f, .5f);
            Watch(lyla, () => spotA);
            yield return Wait(1.0f);
            // And then she turns around.
            Point(lyla, () => paul.Eyes); Watch(lyla, paul); Turn(lyla, paul.root.position, .5f);
            Watch(paul, lyla);
            yield return Wait(.4f);
            yield return Say("y04", .15f);
            voice.Play("ding", .9f, 1.12f);
            Go(Over(.35f, t => cardShowB = t));
            yield return Wait(.55f);
            StopPointing(lyla);
            Cut(() => new View(new Vector3(4.92f, 1.30f, 3.05f), paul.Eyes - Vector3.up * .05f, 38), .5f);
            Watch(paul, () => cardB.position);
            paul.Feel("browUp", .8f);
            yield return Wait(.35f);
            Watch(paul, lyla); paul.Feel("smile", .5f);
            yield return Say("p08", .3f);
            Go(Over(.4f, t => cardShowB = 1 - t)); Go(Over(.4f, t => cardShowA = 1 - t));
            light.Remove(mark);
            Turn(lyla, Landing, .5f); Watch(lyla, () => ghost.root.position); Watch(luke, () => ghost.root.position); Watch(luna, () => ghost.root.position);
            Push(new View(new Vector3(6.95f, 1.22f, 4.42f), new Vector3(4.55f, 1.02f, 2.95f), 48), new View(new Vector3(6.75f, 1.18f, 4.35f), new Vector3(4.55f, 1.04f, 2.95f), 45), 10);
            yield return Wait(.2f);
            yield return Say("y05", .4f);
            Watch(paul, () => ghost.root.position); paul.Feel("browUp", .25f); paul.Feel("smile", .25f);
            Watch(maria, paul);
            yield return Say("p09", .5f);
            light.Remove(cards); cardShowA = cardShowB = 0; cardA.gameObject.SetActive(false); cardB.gameObject.SetActive(false);
            Watch(maria, lyla); maria.Feel("smile", .6f); Watch(lyla, maria);
            maria.Gesture("f.talk", .5f);
            yield return Say("m08", .15f);
            maria.EndGesture();
            yield return Scan();
        }

        private readonly Dictionary<StoryRig, Action> pointing = new Dictionary<StoryRig, Action>();
        private void Point(StoryRig who, Func<Vector3> at, bool left = false)
        {
            StopPointing(who);
            Action hold = () =>
            {
                var arm = left ? who.left : who.right; var shoulder = who.Bone(left ? "L UpperArm" : "R UpperArm").position; var way = (at() - shoulder).normalized;
                arm.To(shoulder + way * who.height * .285f); arm.hand = who.HandTurn(left, way, Vector3.down); arm.gripGoal = 0; arm.speed = 4;
            };
            pointing[who] = hold; after.Add(hold);
        }
        private void StopPointing(StoryRig who)
        {
            if (!pointing.TryGetValue(who, out var old)) return;
            after.Remove(old); pointing.Remove(who); who.left.Rest(); who.right.Rest();
        }

        private void Curl(float much)
        {
            if (much <= .01f) return;
            var from = heart.position; var to = lyla.Bone("R Hand").position + (lyla.Bone("R Hand").position - lyla.Bone("R Forearm").position).normalized * .06f; float t = (float)clock;
            for (int k = 0; k < 3; k++)
            {
                var path = new Vector3[22];
                for (int i = 0; i < path.Length; i++)
                {
                    float u = i / 21f * much; var p = Vector3.Lerp(from, to, u) + Vector3.up * (.34f * Mathf.Sin(u * Mathf.PI));
                    float w = (.03f + .05f * k) * Mathf.Sin(u * Mathf.PI), a = t * 3.2f + u * 9 + k * 2.1f;
                    path[i] = p + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 1.1f), Mathf.Sin(a)) * w;
                }
                fx.Ribbon(path, u => .004f + .006f * u, u => Ice * (.25f + 1.0f * u));
            }
            fx.Glow(Vector3.Lerp(from, to, much) + Vector3.up * (.34f * Mathf.Sin(much * Mathf.PI)), .09f, Ice * 1.1f);
        }

        // ---- pointing at the sparkly part ------------------------------------------------------------

        private static readonly Vector3[] Missing = { new Vector3(0, .02f, -.24f), new Vector3(.13f, .05f, .03f), new Vector3(-.04f, -.10f, -.02f) };

        private IEnumerator Scan()
        {
            // Over her shoulder. Her visor's ring goes where the player leans.
            Watch(lyla, () => Vector3.zero);
            Drift(() => new View(new Vector3(4.05f, 1.32f, 1.55f), pod.position + new Vector3(-.05f, 1.22f, -.05f), 40), 1.5f, .4f);
            foreach (var one in new[] { paul, maria, luke, luna }) Watch(one, () => ghost.root.position);
            Vector2 at = new Vector2(-.46f, .20f), speed = Vector2.zero; int found = 0; float hold = 0, alone = 0; bool hinted = false;
            Vector3 middle() => pod.position + new Vector3(0, 1.28f, 0);
            Vector3 Where() => middle() + lens.transform.right * at.x + lens.transform.up * at.y;
            Watch(lyla, Where); Point(lyla, Where);
            float lit = 0;
            Action aim = () =>
            {
                lit = Mathf.MoveTowards(lit, 1, step * 2);
                var p = Where(); var r = lens.transform.right; var u = lens.transform.up; float t = (float)clock;
                float size = .105f - .035f * hold;
                fx.Ring(p, r * size, u * size, .006f, new Color(.8f, 1.1f, 1.3f) * (1.1f * lit), 40);
                if (hold > 0) fx.Ring(p, r * size * 1.22f, u * size * 1.22f, .010f, Gold * 1.8f, 40, 0, hold);
                for (int i = 0; i < 4; i++) { float a = t * .9f + i * Mathf.PI / 2; var d = r * Mathf.Cos(a) + u * Mathf.Sin(a); fx.Line(p + d * size * 1.05f, p + d * size * 1.32f, .005f, new Color(.8f, 1.1f, 1.3f) * lit); }
                var eye = lyla.Eyes + lyla.HeadForward * .05f;
                fx.Triangle(eye, p - r * size * .8f, p + r * size * .8f, Ice * .20f, Ice * .015f, Ice * .015f);
                if (found < 3)
                {
                    // The sparkly part.
                    var s = ghost.Spot(Missing[found]); float tw = .6f + .4f * Mathf.Sin(t * 7);
                    fx.Glow(s, .085f, Gold * (.55f * tw)); 
                    for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 4 + t * .4f; var d = (r * Mathf.Cos(a) + u * Mathf.Sin(a)) * (.055f + .05f * tw) * (i % 2 == 0 ? 1 : .55f); fx.Line(s - d, s + d, .005f, new Color(1.5f, 1.2f, .7f) * tw); }
                }
            };
            light.Add(aim);
            var mine = Ask("arrows", () => middle() + lens.transform.right * -.75f - lens.transform.up * .34f);
            while (found < 3)
            {
                var target = ghost.Spot(Missing[found]) - middle();
                var goal = new Vector2(Vector3.Dot(target, lens.transform.right), Vector3.Dot(target, lens.transform.up));
                wish = Vector2.ClampMagnitude((goal - at) * 6, 1);
                var push = Steer; bool moving = push.magnitude > .15f;
                alone = moving ? 0 : alone + step;
                if (moving && ask == mine && mine.age > 1.2f) Asked();
                if (!hinted && alone > 6) { hinted = true; Talk("h06"); }
                if (alone > 10) push = wish * .6f;                        // it finds its own way in the end
                // It leans toward what matters, and never overshoots by much.
                var need = goal - at; float near = Mathf.Clamp01(1 - need.magnitude / .30f);
                speed = Vector2.Lerp(speed, push * .85f + need * (2.2f * near + (hold > 0 ? 3 : 0)), 1 - Mathf.Exp(-9 * step));
                at += speed * step; at = new Vector2(Mathf.Clamp(at.x, -.85f, .85f), Mathf.Clamp(at.y, -.42f, .42f));
                bool on = need.magnitude < .085f;
                hold = Mathf.Clamp01(hold + step * (on ? 1.15f : -2.5f));
                if (hold >= 1)
                {
                    hold = 0; voice.Play("ding", .9f, 1 + .12f * found); voice.Play("note" + (found * 2 + 1), .6f);
                    fx.Burst(ghost.Spot(Missing[found]), 34, Color.Lerp(Ice, Gold, .3f), 1.3f, .008f, .8f, 0, 2.4f, .04f);
                    int which = found++;
                    Go(Over(.9f, t => { if (which == 0) ghost.Tail = t; else if (which == 1) ghost.Wing = t; else ghost.Legs = t; }));
                    lyla.Feel("smile", 1);
                    if (found == 3) break;
                }
                yield return null;
            }
            Asked(); wish = Vector2.zero;
            light.Remove(aim); StopPointing(lyla);
            // For a second it is whole.
            Cut(Slide(new View(new Vector3(3.55f, .80f, 1.35f), new Vector3(5.45f, 1.18f, 3.65f), 48), new View(new Vector3(3.85f, .85f, 1.65f), new Vector3(5.45f, 1.18f, 3.65f), 46), 3), .4f);
            AllWatch(() => ghost.root.position); foreach (var one in cast.all) { one.Feel("smile", .8f); one.Feel("wide", .5f); }
            float power = ghost.Power;
            yield return Over(1.5f, t => { ghost.Power = 1 + .5f * Mathf.Sin(t * Mathf.PI); ghost.Size = 2.1f + .25f * Ease(t); });
            Talk("y06");
            // Then it folds itself down into something flatter, and much more familiar.
            voice.Play("mapopen", .9f);
            yield return Over(.8f, t => { ghost.Reveal = 1 - t; ghost.Size = Mathf.Lerp(2.35f, .5f, Ease(t)); mapShow = Mathf.Clamp01(t * 1.4f - .4f); });
            ghost.Show(false); ghost.Size = 2.1f; mapShow = 1; ghostTurn = 0;
            Drift(Slide(new View(new Vector3(3.85f, 2.02f, 1.75f), new Vector3(5.50f, .92f, 3.70f), 46), new View(new Vector3(4.05f, 2.05f, 1.95f), new Vector3(5.52f, .92f, 3.70f), 43), 8), 1.3f, .4f);
            AllWatch(() => map.root.position);
            marked = 0;
            yield return Wait(.5f);
            for (int i = 0; i < 7; i++) { marked = i + 1; voice.Play("note" + i, .55f); fx.Burst(map.Spot(Places[i], .03f), 10, Ice, .5f, .006f, .5f); yield return Wait(.24f); }
            yield return Wait(.3f);
            Cut(Slide(new View(new Vector3(6.75f, 1.32f, 4.30f), new Vector3(4.75f, 1.0f, 2.85f), 46), new View(new Vector3(6.65f, 1.30f, 4.22f), new Vector3(4.75f, 1.02f, 2.85f), 44), 5), .4f);
            Point(luke, () => map.root.position);
            yield return Say("l10", .7f);
            StopPointing(luke);
        }
    }
}
