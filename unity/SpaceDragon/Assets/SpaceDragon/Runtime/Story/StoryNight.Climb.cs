using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Luke goes up to see where the others fell. Luna finds a puddle.</summary>
    internal sealed partial class StoryNight
    {
        private const float PlayX = 7.55f, PlayZ = -3.15f;
        private static readonly float PlayY = Grass(PlayX, PlayZ);

        // ---- things falling out of the sky, far away ------------------------------------------

        private sealed class Fall { public Vector3 from, to; public float at, take; public Color color; public bool boom; }
        private readonly List<Fall> falls = new List<Fall>();
        private void Falls()
        {
            for (int i = falls.Count - 1; i >= 0; i--)
            {
                var one = falls[i];
                one.at += step;
                float t = one.at / one.take;
                if (t > 1.9f) { falls.RemoveAt(i); continue; }
                float u = Mathf.Min(t, 1), e = u * u * .35f + u * .65f; float far = (one.to - one.from).magnitude;
                var head = Vector3.Lerp(one.from, one.to, e); var tail = Vector3.Lerp(one.from, one.to, Mathf.Max(0, e - .30f));
                float fade = t < 1 ? 1 : Mathf.Clamp01(1 - (t - 1) / .9f), wide = far * .0016f;
                if (t < 1)
                {
                    var path = new[] { tail, Vector3.Lerp(tail, head, .5f), head };
                    fx.Ribbon(path, v => wide * (.15f + .85f * v), v => one.color * (2.6f * v * v));
                    fx.Glow(head, wide * 9, one.color * .8f); fx.Glow(head, wide * 3, Color.white * 1.6f);
                }
                else
                {
                    if (!one.boom) { one.boom = true; voice.Play("whump", .16f, 1.3f); }
                    float grow = 1 + (t - 1) * 3;
                    fx.Glow(one.to, far * .012f * grow, one.color * (1.1f * fade)); fx.Glow(one.to + Vector3.up * far * .01f, far * .035f * grow, one.color * (.16f * fade));
                }
            }
        }
        private void Drop(Vector3 to, Vector3 from, float take = 1.5f) { falls.Add(new Fall { from = from, to = to, take = take, color = Ice }); voice.Play("streak", .4f, fx.Chance(.9f, 1.25f), fx.Chance(-.6f, .6f)); }

        // ---- four silver limbs --------------------------------------------------------------------

        private sealed class Limb
        {
            public Transform a, b, c, k1, k2;
            public Vector3 foot, goal, from, out_, up = Vector3.up; public float shown, wish, swing = 1; public Vector3 root;
        }
        private Limb[] limbs; private Vector3 limbHub, limbBack, limbUp, limbSide;

        private void BuildLimbs()
        {
            limbs = new Limb[4];
            for (int i = 0; i < 4; i++)
                limbs[i] = new Limb { a = props.Make("limbA", stage), b = props.Make("limbB", stage), c = props.Make("limbC", stage), k1 = props.Make("knuckle", stage), k2 = props.Make("knuckle", stage) };
            HideLimbs();
        }
        private void HideLimbs()
        {
            if (limbs == null) return;
            foreach (var one in limbs) { one.shown = one.wish = 0; foreach (var part in new[] { one.a, one.b, one.c, one.k1, one.k2 }) part.gameObject.SetActive(false); }
            after.Remove(Limbs);
        }
        private static void Bone(Transform part, Vector3 from, Vector3 to, float thick, Vector3 up)
        {
            var way = to - from; float far = way.magnitude;
            part.SetPositionAndRotation(from, Quaternion.LookRotation(far > 1e-4f ? way / far : Vector3.forward, up)); part.localScale = new Vector3(thick, thick, Mathf.Max(far, .001f));
        }
        private void Limbs()
        {
            var spine = luke.Bone("Spine2");
            limbBack = -luke.ChestForward; limbUp = luke.ChestUp; limbSide = Vector3.Cross(limbUp, luke.ChestForward).normalized;
            limbHub = spine.position + limbBack * .125f + limbUp * .02f;
            for (int i = 0; i < 4; i++)
            {
                var one = limbs[i];
                one.shown = Mathf.MoveTowards(one.shown, one.wish, step * (one.wish > one.shown ? 6.5f : 1.6f));
                bool on = one.shown > .02f;
                if (on != one.a.gameObject.activeSelf) foreach (var part in new[] { one.a, one.b, one.c, one.k1, one.k2 }) part.gameObject.SetActive(on);
                if (!on) continue;
                float side = i % 2 == 0 ? -1 : 1, high = i < 2 ? 1 : -1;
                one.root = limbHub + limbSide * (.055f * side) + limbUp * (.07f * high);
                if (one.swing < 1)
                {
                    one.swing = Mathf.Min(1, one.swing + step * 5.5f);
                    one.foot = Vector3.Lerp(one.from, one.goal, Ease(one.swing)) + Vector3.up * (.22f * Mathf.Sin(one.swing * Mathf.PI));
                    if (one.swing >= 1) voice.Play("limbs", .22f, fx.Chance(1.2f, 1.5f));
                }
                float e = 1 - Mathf.Pow(1 - one.shown, 2);
                // Folded, they lie flat along his back. Out, they reach.
                var tip = Vector3.Lerp(one.root + limbBack * .05f + limbUp * (.10f * high), one.foot, e);
                var span = tip - one.root; float far = span.magnitude;
                var bend = (limbBack * .9f + limbSide * (side * .55f) + Vector3.up * .75f).normalized;
                float reach = Mathf.Max(.62f, far * .60f), lift = Mathf.Sqrt(Mathf.Max(.0004f, reach * reach - far * far * .25f * .72f)) * e;
                var knee = one.root + span * .36f + Vector3.ProjectOnPlane(bend, span.normalized).normalized * (lift * .92f);
                var ankle = tip + (one.up * .55f + (knee - tip).normalized * .45f).normalized * (.24f * e);
                float thick = .235f * Mathf.Lerp(.3f, 1, e);
                Bone(one.a, one.root, knee, thick, bend); Bone(one.b, knee, ankle, thick, bend); Bone(one.c, ankle, tip, thick, bend);
                one.k1.SetPositionAndRotation(knee, Quaternion.LookRotation(Vector3.Cross(ankle - knee, one.root - knee).normalized + Vector3.one * 1e-4f)); one.k2.SetPositionAndRotation(ankle, one.k1.rotation);
                one.k1.localScale = Vector3.one * (.50f * e); one.k2.localScale = Vector3.one * (.38f * e);
            }
        }
        private void Shoot(int i, Vector3 to, Vector3 up) { var one = limbs[i]; one.foot = one.goal = to; one.up = up; one.swing = 1; one.wish = 1; }

        /// <summary>The limbs carry him: each one steps when its spot has fallen behind.</summary>
        private void Stride(Vector3 heading)
        {
            var side = Vector3.Cross(Vector3.up, heading).normalized;
            for (int pair = 0; pair < 2; pair++)
            {
                if (limbs[pair == 0 ? 1 : 0].swing < 1 || limbs[pair == 0 ? 2 : 3].swing < 1) continue;
                foreach (int i in pair == 0 ? new[] { 0, 3 } : new[] { 1, 2 })
                {
                    var one = limbs[i];
                    var home = luke.root.position + side * (i % 2 == 0 ? -.58f : .58f) + heading * (i < 2 ? .62f : -.34f) + heading * .16f;
                    home.y = Floor(home.x, home.z);
                    if (one.swing >= 1 && (one.foot - home).magnitude > .40f) { one.from = one.foot; one.goal = home + heading * .14f; one.goal.y = Floor(one.goal.x, one.goal.z); one.swing = 0; one.up = Vector3.up; }
                }
            }
        }

        private void LimbLight() { if (limbs != null) props.Light("knuckle").SetColor("_EmissionColor", Gold * 5); props.Light("limbA").SetColor("_EmissionColor", Gold * 4); }

        // ---- up the ladder -----------------------------------------------------------------------------

        private static Vector3 Rung(float k) { float t = (k + .7f) / 6.4f; return new Vector3(PlayX - 1.02f + .38f * t, PlayY + 1.95f * t, PlayZ + .32f); }

        private IEnumerator Climb()
        {
            foreach (var one in new[] { paul, maria, luna, lyla, luke }) { one.Calm(); }
            light.Add(Falls); light.Add(LimbLight);
            Bars(false);
            // More of them. One, then a whole handful.
            Cut(() => new View(new Vector3(4.9f, .85f, .55f), new Vector3(4.4f, 3.1f, 5.5f), 58), .6f);
            var sky0 = new Vector3(60, 62, 40);
            Drop(new Vector3(-20, 0, 190), sky0 + new Vector3(-10, 0, -30), 1.6f);
            AllWatch(() => falls.Count > 0 ? Vector3.Lerp(falls[0].from, falls[0].to, .5f) : new Vector3(20, 14, 60));
            maria.Stand(.7f);
            yield return Wait(.35f); Drop(new Vector3(60, 0, 170), sky0 + new Vector3(30, 6, -40), 1.7f);
            yield return Wait(.3f); Drop(new Vector3(-60, 0, 150), sky0 + new Vector3(-60, 10, -30), 1.5f);
            yield return Wait(.9f);
            Watch(luke, maria); luke.Feel("smile", .9f); luke.Play("m.excited", .3f);
            Cut(() => new View(new Vector3(5.55f, 1.05f, 2.35f), luke.Eyes - Vector3.up * .12f, 40), .6f);
            yield return Say("l05", 0);
            AllWatch(luke); Watch(luke, () => Rung(4));
            luke.Stand(.2f);
            Go(Say("m07"));
            // Run, climb. One direction does it all.
            var path = new[] { luke.root.position, new Vector3(5.35f, 0, .10f), new Vector3(5.98f, 0, -1.75f), new Vector3(6.34f, 0, -2.83f) };
            float far = 0, total = Length(path), pace = 0, climb = 0, waited = 0;
            Vector3 seen = luke.root.position;
            Cut(() =>
            {
                seen = Vector3.Lerp(seen, luke.root.position, 1 - Mathf.Exp(-6 * step));
                var eye = new Vector3(4.02f, 1.22f, -.92f);
                return new View(eye, seen + Vector3.up * .72f, Mathf.Lerp(56, 40, Mathf.InverseLerp(1.6f, 3.2f, (seen - eye).magnitude)));
            }, .8f);
            Ask("forward");
            bool side = false;
            while (climb < 1)
            {
                bool go = Steer.magnitude > .3f || held || auto && (ask == null || ask.age > .7f) || waited > 9;
                waited = go && waited <= 9 ? 0 : waited + step;
                if (go) Asked(); else if (waited > 2.5f && ask == null) Ask("forward");
                if (far < total - .05f)
                {
                    // He slows down for the ladder. Nobody runs into one.
                    float most = StoryMoves.SoftChanges ? Mathf.Min(2.5f, .8f + Mathf.Sqrt(2 * 4 * Mathf.Max(0, total - far))) : 2.5f;
                    pace = Mathf.MoveTowards(pace, go ? most : 0, step * 5);
                    far = Mathf.Min(total, far + pace * step);
                    var at = Along(path, far, out var way);
                    Follow(luke, at, way, pace, 3.2f);
                }
                else
                {
                    if (!side)
                    {
                        inHand = StoryMoves.SoftChanges ? luke.Going * (2.1f / 8) : Vector3.zero;
                        side = true; free.Add(luke); luke.Stand(.2f);
                        toLadder = StoryMoves.SoftChanges ? luke.root.position - new Vector3(6.34f, Lawn, PlayZ + .32f) : Vector3.zero;
                        Drift(() => new View(new Vector3(5.05f, 1.75f, -1.05f), luke.root.position + new Vector3(.45f, .70f, 0), 46), 1.1f, .6f);
                    }
                    if (StoryMoves.EasyTurns) luke.Face(Vector3.right, step, 360); else luke.root.rotation = Quaternion.RotateTowards(luke.root.rotation, Quaternion.Euler(0, 90, 0), 360 * step);
                    climb = Mathf.Min(1, climb + (go ? step / 2.1f : 0));
                    Ladder(climb);
                }
                yield return null;
            }
            luke.leftFoot.Rest(); luke.rightFoot.Rest(); luke.left.Rest(); luke.right.Rest(); luke.left.gripGoal = luke.right.gripGoal = 0; luke.lean = Vector3.zero;
            // Across the boards to the far rail.
            float deck = PlayY + 1.418f;
            var start = luke.root.position;
            luke.gaitIdle = "m.idle2";
            for (float t = 0; t < 1.05f; t += step)
            {
                var goal = new Vector3(PlayX + .40f, deck, PlayZ + .02f);
                Follow(luke, goal, Vector3.right, 0, 1.3f);
                var p = luke.root.position; p.y = Mathf.MoveTowards(p.y, deck, step * 1.6f); luke.root.position = p;
                yield return null;
            }
            luke.Move(Vector3.zero, step);
            luke.root.rotation = Quaternion.Euler(0, 90, 0);
            // What he sees from up there: the whole dark town, and more of them coming down on it.
            yard["far"].enabled = false; town.Show(true); water.gameObject.SetActive(true); if (!light.Contains(Water)) light.Add(Water); look.Air(90, 1500, new Color(.024f, .036f, .064f), 3000);
            Cut(() => new View(new Vector3(PlayX - .22f, deck + 1.12f, PlayZ + .42f), new Vector3(PlayX + 4.2f, deck + .95f, PlayZ - .35f), 54), .7f);
            Drop(new Vector3(150, 3, -118), new Vector3(330, 210, -40), 1.6f);
            Watch(luke, () => falls.Count > 0 ? Vector3.Lerp(falls[falls.Count - 1].from, falls[falls.Count - 1].to, Mathf.Clamp01(falls[falls.Count - 1].at / falls[falls.Count - 1].take)) : new Vector3(150, 3, -118));
            yield return Wait(.8f); Drop(new Vector3(235, 3, -60), new Vector3(420, 230, 60), 1.5f);
            yield return Wait(.6f); Drop(new Vector3(120, 3, 30), new Vector3(300, 190, 190), 1.6f);
            // Closer. One foot up on the rail.
            luke.leftFoot.To(new Vector3(PlayX + .55f, deck + .33f, PlayZ + .16f)); luke.left.To(new Vector3(PlayX + .64f, PlayY + 2.10f, PlayZ + .28f)); luke.right.To(new Vector3(PlayX + .64f, PlayY + 2.10f, PlayZ - .20f)); luke.left.gripGoal = luke.right.gripGoal = .8f;
            float back = StoryMoves.SoftChanges ? luke.root.position.x : PlayX + .40f;
            yield return Over(1.1f, t => { luke.lean = new Vector3(24 * Ease(t), 0, 0); luke.root.position = new Vector3(Mathf.Lerp(back, PlayX + .50f, Ease(t)), deck + .16f * Ease(t), luke.root.position.z); });
            yield return Slip(deck);
        }

        private Vector3 toLadder, inHand;                      // how far from the first rung he stopped, and how fast he came
        private void Ladder(float c)
        {
            float up = c * 1.38f, x = 6.34f + .38f * up / 1.95f;
            float over = Mathf.Clamp01((c - .86f) / .14f);
            luke.root.position = new Vector3(x + .42f * over, Mathf.Lerp(Lawn, PlayY + up, Mathf.Clamp01(c * 8)), PlayZ + .32f - .06f * over) + toLadder * (1 - Ease(Mathf.Clamp01(c * 8))) + inHand * (Mathf.Clamp01(c * 8) * (1 - Mathf.Clamp01(c * 8)) * (1 - Mathf.Clamp01(c * 8)));
            float phase = c * 5.2f;
            Vector3 Foot(float p, float z)
            {
                float k = Mathf.Floor(p) * 2, t = Ease(Mathf.Clamp01((p - Mathf.Floor(p)) * 1.6f));
                // The last step is onto the boards, not onto a rung as high as he is.
                Vector3 a = Rung(StoryMoves.SoftChanges ? Mathf.Min(k, 4) : k), b = Rung(StoryMoves.SoftChanges ? Mathf.Min(k + 2, 4) : k + 2); a.z = b.z = PlayZ + .32f + z;
                return Vector3.Lerp(a, b, t) + new Vector3(-.10f - .05f * Mathf.Sin(t * Mathf.PI), .085f, 0);
            }
            float free_ = 1 - over;
            luke.leftFoot.To(Foot(phase * .5f - .35f, .09f), free_ * Mathf.Clamp01(c * 10)); luke.rightFoot.To(Foot(phase * .5f + .15f, -.09f) + new Vector3(0, .305f * 0, 0), free_ * Mathf.Clamp01(c * 10));
            Vector3 Stile(float height, float z) { float h = Mathf.Min(height, 2.05f); return new Vector3(6.53f + .38f * h / 1.95f - .02f, PlayY + h, PlayZ + .32f + z); }
            float beat_ = Mathf.Sin(phase * Mathf.PI) * .07f;
            luke.left.To(Stile(up + .98f + beat_, .21f), free_); luke.right.To(Stile(up + .98f - beat_, -.21f), free_); luke.left.gripGoal = luke.right.gripGoal = .8f; luke.left.speed = luke.right.speed = luke.leftFoot.speed = luke.rightFoot.speed = 9;
            luke.lean = new Vector3(14 * free_, 0, 0);
        }

        private IEnumerator Slip(float deck)
        {
            var suit = suits[luke];
            luke.Feel("smile", 0); luke.Feel("wide", 1); luke.Feel("browUp", 1);
            Cut(() => new View(new Vector3(9.70f, 1.35f, -.95f), new Vector3(8.40f, 1.86f, -3.05f), 56), .5f);
            Talk("l06"); voice.Play("creak", .5f, 1.4f);
            luke.left.Rest(); luke.right.Rest(); luke.leftFoot.Rest(); luke.rightFoot.Rest(); luke.left.gripGoal = luke.right.gripGoal = 0;
            luke.Play("f.funnyrun", .3f, .8f);
            Watch(luke, () => new Vector3(9.1f, Lawn, PlayZ));
            // Over he goes. The night slows right down.
            Vector3 a = luke.root.position; float hip = luke.leg;
            void Tumble(float t)
            {
                float turn = Mathf.Lerp(0, 82, Ease(t));
                var pelvis = Vector3.Lerp(a + new Vector3(0, hip, 0), new Vector3(8.72f, 1.42f, PlayZ + .02f), t) + Vector3.up * (.34f * Mathf.Sin(t * Mathf.PI));
                var rot = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(turn, 0, 0);
                luke.root.SetPositionAndRotation(pelvis - rot * new Vector3(0, hip, 0), rot);
            }
            tempo = calm ? .6f : .30f;
            voice.Hold("wind", .25f, .2f);
            pressed = false;
            var mine = Ask("space", () => luke.Bone("Spine2").position + Vector3.up * .45f);
            float s = 0;
            while (s < .46f || !Press && mine.age < 5) { s = Mathf.Min(.84f, s + step * (s < .5f ? 1.35f : .11f)); Tumble(s); yield return null; }
            Asked();
            voice.Play("thwip", .9f);
            if (!after.Contains(Limbs)) after.Add(Limbs);
            float ground = Grass(9.3f, PlayZ);
            Shoot(0, new Vector3(PlayX + .66f, PlayY + 2.09f, PlayZ + .40f), Vector3.right); yield return Wait(.05f);
            Shoot(1, new Vector3(PlayX + .66f, PlayY + 2.09f, PlayZ - .42f), Vector3.right); voice.Play("thwip", .8f, 1.12f); yield return Wait(.05f);
            Shoot(2, new Vector3(9.45f, Grass(9.45f, PlayZ + .75f), PlayZ + .75f), Vector3.up); voice.Play("limbs", .8f); yield return Wait(.05f);
            Shoot(3, new Vector3(9.45f, Grass(9.45f, PlayZ - .70f), PlayZ - .70f), Vector3.up); voice.Play("thwip", .8f, 1.2f);
            shake = .22f;
            fx.Burst(luke.Bone("Spine2").position, 30, Gold * 1.4f, 2.4f, .012f, .6f, .5f, 2.5f, .05f);
            voice.Play("suit_luke", .9f);
            float from_ = s;
            yield return Over(.55f, t => { Tumble(Mathf.Lerp(from_, 1, Ease(t))); suit.Show(suit.reach * .45f * t); tempo = Mathf.Lerp(calm ? .6f : .30f, 1, t); });
            tempo = 1; voice.Hold("wind", 0, 1);
            luke.Play("m.idle2", .5f);
            yield return Over(.9f, t =>
            {
                Tumble(1); luke.root.position += Vector3.up * (-.06f * Mathf.Exp(-t * 4) * (StoryMoves.SoftChanges ? Mathf.Sin(t * 16) : Mathf.Cos(t * 16)));
                suit.Show(suit.reach * (.45f + .55f * t));
            });
            suit.Show(suit.reach);
            Recorded("suit-luke", suit.On && mine.age < 5);
            // Hanging there. Perfectly fine. Thinking about it.
            Cut(() => new View(new Vector3(9.85f, .62f, -2.72f), luke.Bone("Spine2").position + new Vector3(.14f, .02f, 0), 50), .5f);
            Watch(luke, () => limbs[0].k1.position);
            luke.Feel("wide", .7f);
            yield return Wait(.4f);
            Watch(luke, () => lens.transform.position + new Vector3(-.1f, .25f, .25f));
            luke.Feel("smile", 1); luke.Feel("wide", .5f);
            yield return Say("l07", .2f);
            // They set him down the right way up, and then don't quite stop.
            Vector3 p0 = luke.root.position; var q0 = luke.root.rotation;
            var head = new Vector3(-.10f, 0, 1).normalized; var land = new Vector3(8.85f, 0, -2.75f); land.y = Floor(land.x, land.z);
            Cut(() => new View(new Vector3(5.35f, 1.25f, 1.05f), paul.Eyes - Vector3.up * .08f, 36), .5f);
            Watch(paul, luke); paul.Feel("browUp", .8f);
            Go(Over(1.1f, t => { luke.root.SetPositionAndRotation(Vector3.Lerp(p0, land + Vector3.up * .42f, Ease(t)), Quaternion.Slerp(q0, Quaternion.LookRotation(head), Ease(t))); if (t > .35f) Stride(head); }));
            yield return Say("p06", .1f);
            paul.Feel("browUp", 0);
            yield return Wait(.25f);
            yard["far"].enabled = true; town.Show(false); water.gameObject.SetActive(false); light.Remove(Water); YardLight();
            var way = new[] { land, new Vector3(8.62f, 0, -.55f), new Vector3(7.75f, 0, .62f), new Vector3(6.25f, 0, 1.15f), new Vector3(LukeSpot.x + .55f, 0, LukeSpot.z - .05f) };
            float far = 0, total = Length(way);
            Vector3 eye = luke.root.position;
            Cut(() => { eye = Vector3.Lerp(eye, luke.root.position, 1 - Mathf.Exp(-5 * step)); return StoryEye.KeepHeads ? new View(new Vector3(5.62f, 1.02f, 2.62f), eye + Vector3.up * .72f, 50) : new View(new Vector3(6.35f, .62f, 2.25f), eye + Vector3.up * .40f, 48); }, .7f);
            luke.Feel("smile", 1); Watch(luke, paul);
            bool said = false, not = false;
            while (far < total)
            {
                far += step * 1.9f;
                var at = Along(way, far, out var toward); at.y = Floor(at.x, at.z) + .42f + .025f * Mathf.Sin((float)clock * 9);
                luke.root.position = at; luke.root.rotation = Quaternion.RotateTowards(luke.root.rotation, Quaternion.LookRotation(toward), 220 * step);
                Stride(toward);
                if (!said && far > .7f) { said = true; Talk("l08"); }
                if (said && !not && far > .7f + 1.9f * (voice.Length("l08") - .05f)) { not = true; Talk("p07"); }
                yield return null;
            }
            var end = luke.root.position; var stand = LukeSpot; stand.y = Floor(stand.x, stand.z);
            foreach (var one in limbs) one.wish = 0;
            Go(Over(.5f, t => { var p = Vector3.Lerp(end, stand, Ease(t)); p.y = Mathf.Lerp(end.y, stand.y, t * t); luke.root.position = p; }));
            yield return Wait(.5f);
            free.Remove(luke);
            Turn(luke, Landing, .4f);
            AllWatch(luke); Watch(luke, paul);
            Push(new View(new Vector3(5.6f, 1.08f, 2.55f), new Vector3(4.55f, 1.0f, 1.5f), 42), new View(new Vector3(5.5f, 1.08f, 2.45f), new Vector3(4.55f, 1.0f, 1.5f), 39), 5);
            luke.Gesture("m.talk", .7f);
            yield return Say("l09", .3f);
            luke.EndGesture();
            light.Remove(LimbLight);
            HideLimbs();
        }

        // ---- the puddle ------------------------------------------------------------------------------------

        private static readonly Vector3 Pool = new Vector3(3.78f, 0, 1.02f);
        private MeshRenderer puddle, slick; private Material puddlePaint, slickPaint; private Mesh slickMesh; private float pink;
        private static readonly Vector3[] SlideWay = { new Vector3(3.78f, 0, 1.02f), new Vector3(4.05f, 0, 1.55f), new Vector3(4.45f, 0, 2.05f), new Vector3(4.72f, 0, 2.52f), new Vector3(4.86f, 0, 2.86f) };
        private const int SlickSteps = 40;
        private bool goo; private float slid; private readonly List<Vector3> gooAt = new List<Vector3>(); private readonly List<int> gooFaces = new List<int>();
        private Color wet = new Color(.86f, .17f, .43f), wetGlow = new Color(.30f, .04f, .13f);

        private void BuildPuddle()
        {
            puddlePaint = paint.Lit("Story.puddle", new Color(.030f, .040f, .058f), Color.black, .97f);
            var v = new List<Vector3>(); var f = new List<int>(); const int n = 48;
            if (StoryEye.RoundPuddle)
            {
                wet = new Color(.80f, .20f, .47f); wetGlow = new Color(.17f, .03f, .08f);
                StoryGoo.Pool(new Vector3(Pool.x, Grass(Pool.x, Pool.z), Pool.z), a => new Vector2(.60f * Mathf.Cos(a), .46f * Mathf.Sin(a)) * (1 + .13f * Mathf.Sin(a * 3 + 1) + .07f * Mathf.Sin(a * 5 + 2)), v, f);
                puddle = Sheet("Story.puddle", v, f, puddlePaint, out _); slickPaint = paint.Lit("Story.slick", wet, wetGlow, .93f);
                Goo(slid = Length(SlideWay)); slick = Sheet("Story.slick", gooAt, gooFaces, slickPaint, out slickMesh); slickMesh.MarkDynamic(); goo = true;
                puddle.enabled = slick.enabled = false;
                return;
            }
            v.Add(new Vector3(Pool.x, Grass(Pool.x, Pool.z) + .012f, Pool.z));
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, r = 1 + .13f * Mathf.Sin(a * 3 + 1) + .07f * Mathf.Sin(a * 5 + 2);
                float x = Pool.x + .60f * r * Mathf.Cos(a), z = Pool.z + .46f * r * Mathf.Sin(a); v.Add(new Vector3(x, v[0].y, z));
            }
            for (int i = 0; i < n; i++) f.AddRange(new[] { 0, 1 + (i + 1) % n, 1 + i });
            puddle = Sheet("Story.puddle", v, f, puddlePaint, out _);
            slickPaint = paint.Lit("Story.slick", new Color(.85f, .16f, .42f), new Color(.30f, .04f, .13f), .95f);
            v.Clear(); f.Clear();
            for (int i = 0; i <= SlickSteps; i++)
            {
                var at = Along(SlideWay, Length(SlideWay) * i / SlickSteps, out var way); var side = Vector3.Cross(Vector3.up, way) * (.17f + .035f * Mathf.Sin(i * 1.3f) + .02f * Mathf.Sin(i * 2.9f));
                foreach (int k in new[] { -1, 0, 1 }) { var p = at + side * k; p.y = Grass(p.x, p.z) + (k == 0 ? .020f : .010f); v.Add(p); }
                if (i == 0) continue;
                int b = i * 3; f.AddRange(new[] { b - 3, b, b + 1, b - 3, b + 1, b - 2, b - 2, b + 1, b + 2, b - 2, b + 2, b - 1 });
            }
            slick = Sheet("Story.slick", v, f, slickPaint, out slickMesh);
            puddle.enabled = slick.enabled = false;
        }
        private void Goo(float length)
        {
            gooAt.Clear(); gooFaces.Clear();
            StoryGoo.Trail(s => { var at = Along(SlideWay, s, out var way); return (at, Vector3.Cross(Vector3.up, way)); }, length, Grass, gooAt, gooFaces);
        }
        private void Slick(float much)
        {
            slick.enabled = much > 0;
            if (goo)
            {
                float length = Length(SlideWay) * Mathf.Clamp01(much); if (length <= 0 || length == slid) return;
                Goo(slid = length); slickMesh.Clear(); slickMesh.SetVertices(gooAt); slickMesh.SetTriangles(gooFaces, 0); slickMesh.RecalculateNormals(); slickMesh.RecalculateBounds();
                return;
            }
            int quads = Mathf.Clamp(Mathf.CeilToInt(much * SlickSteps), 0, SlickSteps);
            slickMesh.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, quads * 12));
        }
        private void PuddleLook()
        {
            puddlePaint.SetColor("_BaseColor", Color.Lerp(new Color(.030f, .040f, .058f), wet, pink));
            puddlePaint.SetColor("_EmissionColor", wetGlow * pink); if (goo) puddlePaint.SetFloat("_Smoothness", Mathf.Lerp(.97f, .93f, pink));
        }

        private float ripple = 9;
        private void Ripples()
        {
            ripple += step;
            var at = Pool; at.y = Grass(at.x, at.z) + .02f;
            for (int i = 0; i < 3; i++)
            {
                float t = ripple * 1.1f - i * .16f;
                if (t < 0 || t > 1) continue;
                float r = .10f + .42f * t;
                fx.Ring(at, Vector3.right * r * 1.15f, Vector3.forward * r * .9f, .010f, Color.Lerp(new Color(.25f, .35f, .5f), Rose, pink) * (.55f * (1 - t)), 36);
            }
        }

        private void Splash(float much)
        {
            var at = Pool; at.y = Grass(at.x, at.z) + .03f;
            var tint = Color.Lerp(new Color(.45f, .62f, .85f), new Color(1.3f, .30f, .75f), Mathf.Clamp01(pink * 1.4f));
            int n = (int)(130 * much);
            for (int i = 0; i < n; i++)
            {
                float a = fx.Chance(0, Mathf.PI * 2), out_ = fx.Chance(.5f, 1.7f) * much;
                fx.sparks.Add(new StoryFx.Spark { at = at + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .16f, speed = new Vector3(Mathf.Sin(a) * out_, fx.Chance(1.2f, 3.1f) * Mathf.Sqrt(much), Mathf.Cos(a) * out_), color = tint * fx.Chance(.35f, .9f), size = fx.Chance(.003f, .009f), life = fx.Chance(.6f, 1.1f), fall = 6.5f, drag = .35f, streak = i % 2 == 0 ? 0 : .012f, floor = at.y });
            }
            ripple = 0;
        }

        private IEnumerator Puddle()
        {
            light.Add(Ripples);
            puddle.enabled = true; pink = 0; PuddleLook();
            foreach (var one in cast.all) one.Calm();
            AllWatch(() => luna.Eyes, luna);
            Watch(luna, () => Pool);
            Walk(paul, 3.80f, 3.45f, 1.2f, Pool); Walk(maria, 3.12f, 2.92f, 1.1f, Pool); Walk(lyla, 3.22f, 2.22f, .9f, Pool); Walk(luke, 2.72f, 1.78f, 1.6f, Pool);
            luna.Feel("smile", .9f); luna.Feel("browUp", .6f);
            Cut(() => new View(new Vector3(4.75f, .62f, .15f), luna.Bone("Spine1").position * .55f + (Pool + Vector3.up * .3f) * .45f, 46), .6f);
            var edge_ = Pool + new Vector3(-.02f, 0, .04f);
            yield return Walk(luna, edge_.x, edge_.z, 1.7f, new Vector3(4.9f, 0, .2f));
            Drift(() => new View(new Vector3(4.98f, .50f, -.12f), new Vector3(3.78f, .42f, 1.02f), 44), .8f, .5f);
            for (int i = 0; i < 3; i++)
            {
                Asked(); pressed = false;
                var mine = Ask("space", () => luna.Eyes + Vector3.up * .34f);
                while (!Press && mine.age < (i == 0 ? 7 : 4)) { if (i == 0 && mine.age > 4 && mine.age - step <= 4) Talk("h05"); yield return null; }
                Asked();
                yield return Hop(.16f + .07f * i);
                pink = Mathf.Lerp(0, 1, (i + 1) / 3f); PuddleLook();
                voice.Play("splash" + i % 3, .9f); if (i > 0) voice.Play("goo" + (i - 1), .7f);
                Splash(.7f + .45f * i); shake = .06f + .05f * i;
                if (i == 0) Talk("u04");
                for (float t = 0; t < (i == 2 ? .30f : .22f); t += step) { luna.hipOffset = new Vector3(0, -.055f * Mathf.Exp(-t * 9), 0); yield return null; }
                luna.hipOffset = Vector3.zero;
            }
            // Pink, and very, very slippery.
            var suit = suits[luna];
            Talk("u05"); voice.Play("slide", .9f); voice.Play("suit_luna", .85f);
            luna.Play("f.sit", .22f); luna.Feel("smile", 1.1f); luna.Feel("wide", .5f);
            free.Add(luna);
            float total = Length(SlideWay);
            Vector3 eye = luna.root.position;
            float first = Mathf.Atan2(SlideWay[1].x - SlideWay[0].x, SlideWay[1].z - SlideWay[0].z) * Mathf.Rad2Deg;
            Cut(() => { eye = Vector3.Lerp(eye, luna.root.position, 1 - Mathf.Exp(-6 * step)); return new View(eye + new Vector3(1.55f, .72f, -.75f), eye + new Vector3(0, .30f, .15f), 48); }, .7f);
            yield return Over(1.75f, t =>
            {
                float e = 1 - (1 - t) * (1 - t);
                var at = Along(SlideWay, total * e, out var way);
                float drop = Mathf.Lerp(0, .20f, Mathf.Clamp01(t * 5));
                at.y = Grass(at.x, at.z) - drop + .02f;
                luna.root.SetPositionAndRotation(at, Quaternion.Euler(0, first + (720 + 128 - first) * (1 - Mathf.Pow(1 - t, 2.2f)), 0));
                luna.leftFoot.To(luna.root.TransformPoint(new Vector3(-.09f, drop + .06f, .34f))); luna.rightFoot.To(luna.root.TransformPoint(new Vector3(.09f, drop + .07f, .34f)));
                luna.left.To(luna.root.TransformPoint(new Vector3(-.30f, .62f + .05f * Mathf.Sin(t * 22), .10f))); luna.right.To(luna.root.TransformPoint(new Vector3(.30f, .64f + .05f * Mathf.Cos(t * 20), .10f)));
                Slick(e);
                suit.Show(suit.reach * Mathf.Clamp01(t * 1.12f));
                if (t < .85f) fx.sparks.Add(new StoryFx.Spark { at = at + Vector3.up * (drop + .02f), speed = fx.Scatter() * .7f + Vector3.up * .9f - way * .8f, color = new Color(1.2f, .28f, .7f) * .5f, size = fx.Chance(.008f, .018f), life = .7f, fall = 5, drag = .5f, floor = at.y + drop });
            });
            suit.Show(suit.reach);
            Recorded("suit-luna", suit.On && pink == 1);
            luna.left.Rest(); luna.right.Rest();
            fx.Burst(luna.Bone("Spine1").position, 36, Rose * 1.2f, 1.8f, .012f, .7f, .6f, 2.5f, .04f);
            yield return Wait(.25f);
            Watch(luna, maria);
            // Her new suit is the subject, with her sister whole beside her. Her parents, behind, show only to the waist.
            if (StoryEye.KeepHeads) Cut(() => new View(new Vector3(5.92f, .50f, 2.02f), luna.Bone("Spine2").position + new Vector3(-.10f, -.02f, -.11f), 40), .5f);
            else Cut(() => new View(new Vector3(5.92f, .50f, 2.02f), luna.Bone("Spine2").position + new Vector3(-.12f, .06f, 0), 42), .5f);
            yield return Say("u06", .35f);
            // Up she gets, and then she hears it.
            luna.leftFoot.Rest(); luna.rightFoot.Rest();
            var seat = luna.root.position; luna.Stand(.45f);
            var face = Quaternion.LookRotation(new Vector3(Landing.x - seat.x, 0, Landing.z - seat.z)); var was = luna.root.rotation;
            yield return Over(.55f, t => { luna.root.position = new Vector3(seat.x, Mathf.Lerp(seat.y, Floor(seat.x, seat.z), Ease(t)), seat.z); luna.Swivel(Quaternion.Slerp(was, face, Ease(t))); });
            free.Remove(luna);
            voice.Hold("podsing", .55f, 1.5f);
            Watch(luna, () => PodHeart); luna.lean = new Vector3(12, 0, 10);
            luna.Feel("smile", .5f); luna.Feel("browUp", .7f);
            Push(new View(new Vector3(6.35f, .72f, 2.75f), new Vector3(4.95f, .58f, 2.95f), 42), new View(new Vector3(6.25f, .72f, 2.75f), new Vector3(4.95f, .60f, 2.95f), 38), 4);
            yield return Wait(.9f);
            yield return Say("u07", .5f);
            luna.lean = Vector3.zero;
            light.Remove(Ripples);
        }

        /// <summary>A small jump: down a little, up, and both feet at once.</summary>
        private IEnumerator Hop(float high)
        {
            yield return Over(.13f, t => luna.hipOffset = new Vector3(0, -.075f * Ease(t), 0));
            free.Add(luna);
            float ground = luna.root.position.y, air = 2 * Mathf.Sqrt(2 * high / 9.8f) * 1.12f;
            luna.left.speed = luna.right.speed = 7;
            yield return Over(air, t =>
            {
                luna.hipOffset = new Vector3(0, -.075f * (1 - Mathf.Clamp01(t * 5)), 0);
                var p = luna.root.position; p.y = ground + high * 4 * t * (1 - t); luna.root.position = p;
                var c = luna.Bone("Spine2").position; float arm = Mathf.Sin(t * Mathf.PI);
                luna.left.To(c - luna.root.right * .27f + Vector3.up * (.02f + .16f * arm) + luna.root.forward * .05f, .9f); luna.right.To(c + luna.root.right * .27f + Vector3.up * (.02f + .16f * arm) + luna.root.forward * .05f, .9f);
            });
            var q = luna.root.position; q.y = ground; luna.root.position = q;
            free.Remove(luna); luna.left.Rest(); luna.right.Rest();
        }
    }
}
