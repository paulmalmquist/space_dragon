using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.FirstContact
{
    /// <summary>The back yard: a fallen fence, a glow, and what it gives each of them.</summary>
    internal sealed partial class StoryNight
    {
        private Transform fence, pod, heart, ringA, ringB; private readonly Transform[] petals = new Transform[6];
        private Material heartPaint, petalPaint, bowlPaint;
        private float podGlow = .5f, podOpen, fenceTilt = 32, podHum;
        private MeshRenderer water;

        private void BuildYard()
        {
            var white = paint.Flat("White vinyl", LakeFence.White, .32f);
            LakeFence.Place(yard.root, paint.Keep(LakeFence.Border(true)), white).localPosition = Vector3.up * Lawn;
            fence = LakeFence.Place(yard.root, paint.Keep(LakeFence.LiftPanel()), white);
            pod = new GameObject("Story.pod").transform; pod.SetParent(stage, false); pod.position = Landing;
            props.Make("bowl", pod, out bowlPaint);
            for (int i = 0; i < 6; i++) { petals[i] = props.Make("petal", pod, out petalPaint); petals[i].localRotation = Quaternion.Euler(0, i * 60, 0); }
            heart = props.Make("heart", pod, out heartPaint); ringA = props.Make("ringA", pod); ringB = props.Make("ringB", pod);
            SetFence(32); SetPod(0);
        }

        /// <summary>Degrees from flat on the grass to standing in its gap.</summary>
        private void SetFence(float tilt)
        {
            fenceTilt = tilt;
            fence.SetPositionAndRotation(new Vector3(LakeFence.LiftX, Lawn, LakeFence.North), Quaternion.Euler(-(90 - tilt), 0, 0));
        }
        private Vector3 FenceEdge(float across, float up = LakeFence.Height)
        {
            float a = fenceTilt * Mathf.Deg2Rad;
            return new Vector3(LakeFence.LiftX + across, Lawn + up * Mathf.Sin(a), LakeFence.North - up * Mathf.Cos(a));
        }

        private void SetPod(float open)
        {
            podOpen = open;
            for (int i = 0; i < 6; i++)
            {
                float mine = Ease(Mathf.Clamp01(open * 1.5f - i * .1f));
                var turn = Quaternion.Euler(0, i * 60, 0);
                var hinge = new Vector3(0, .165f, .335f);
                var fold = Quaternion.Euler(104 * mine, 0, 0);
                petals[i].localRotation = turn * fold;
                petals[i].localPosition = turn * (hinge - fold * hinge);
            }
            float up = Ease(Mathf.Clamp01(open * 1.3f - .3f));
            heart.localPosition = ringA.localPosition = ringB.localPosition = new Vector3(0, .36f + .16f * up, 0);
        }

        private void PodLight()
        {
            float t = (float)clock, breathe = .85f + .15f * Mathf.Sin(t * 2.1f);
            float g = podGlow * breathe;
            heart.localRotation = Quaternion.Euler(0, t * 24, 0);
            ringA.localRotation = Quaternion.Euler(t * 38, t * 11, 20); ringB.localRotation = Quaternion.Euler(70, t * -27, t * 19);
            heartPaint.SetColor("_EmissionColor", Color.Lerp(Ice, Color.white, .35f) * (5 * g)); petalPaint.SetColor("_EmissionColor", Ice * (3.4f * g)); bowlPaint.SetColor("_EmissionColor", Ice * (4 * g));
            look.Lamp("pod", pod.position + new Vector3(0, .62f + .4f * podOpen, 0), new Color(.34f, .62f, 1), 2.7f * g, 6.5f);
            var core = heart.position;
            fx.Glow(core, .55f + .5f * podOpen, Ice * (.12f * g));
            fx.Disc(pod.position + Vector3.up * .06f, Vector3.right * 1.5f, Vector3.forward * 1.5f, Ice * (.045f * g), 28);
            if (podOpen < .5f)
            {
                // Light through the seams.
                for (int i = 0; i < 6; i++)
                {
                    float a = (i * 60 + 30) * Mathf.Deg2Rad; var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var low = pod.position + way * .43f + Vector3.up * .30f; var high = pod.position + way * .20f + Vector3.up * .77f; var mid = pod.position + way * .45f + Vector3.up * .53f;
                    fx.Line(low, mid, .012f, Ice * (.7f * g)); fx.Line(mid, high, .012f, Ice * (.7f * g));
                }
            }
        }

        private void YardLight(float exposure = 1.12f)
        {
            look.Air(26, 210, new Color(.020f, .031f, .056f), 900);
            look.Key(Moon, new Color(.60f, .76f, 1), 1.05f); PalmShade();
            look.key.cullingMask = ~(1 << Indoors);
            look.ShadowReach(22);
            look.Ambient(new Color(.085f, .115f, .19f), new Color(.093f, .094f, .115f), new Color(.066f, .054f, .043f));
            look.grade.postExposure.value = exposure; look.grade.contrast.value = 8; look.grade.saturation.value = 8;
            look.bloom.intensity.value = .42f; look.edge.intensity.value = .26f;
            look.Lamp("porch", new Vector3(-.10f, 2.15f, 1.31f), new Color(1, .68f, .38f), 2.6f, 6, true);
            look.Lamp("door", new Vector3(-1.5f, 2.35f, 0), new Color(1, .70f, .42f), 3.4f, 8, true);
            faces = 1.28f;
            look.Lamp("play", new Vector3(5.6f, 2.48f, -1.2f), new Color(.68f, .77f, 1), 3.95f, 7, true);
            look.Lamp("string", new Vector3(3.3f, 1.9f, 4.7f), new Color(1, .70f, .40f), 1.1f, 5, true);
            look.Lamp("string2", new Vector3(1.9f, 2.4f, .6f), new Color(1, .70f, .40f), 1.5f, 5, true);
        }

        // ---- where everybody stands around it ------------------------------------------

        private static Vector3 Around(float angle, float far)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector3(Landing.x + far * Mathf.Cos(a), 0, Landing.z + far * Mathf.Sin(a));
        }
        private static readonly Vector3 LunaSpot = Around(197, 2.45f), MariaSpot = Around(210, 2.5f), LylaSpot = Around(223, 2.4f), PaulSpot = Around(236, 2.5f), LukeSpot = Around(250, 2.55f);
        private static readonly Vector3 PodHeart = new Vector3(5.55f, .22f, 3.75f);

        private void Outside(bool fallen)
        {
            light.Remove(PodLight);
            if (fallen) light.Add(PodLight); else look.Out("pod");
            pod.gameObject.SetActive(fallen);
            podGlow = .5f; SetPod(0); SetFence(fallen ? 32 : 90);
            foreach (var one in new[] { puddle, slick }) one.enabled = false;
            HideLimbs();
        }


        /// <summary>Leaves the living room for good. From here on it is only light in a doorway.</summary>
        private void GoOutside()
        {
            light.Remove(ScreenLight); screenPower = 0; screenPaint.SetColor("_EmissionColor", Color.black); look.Out("screen"); look.Out("fill");
            YardLight();
            voice.Hold("amb_room", 0, 2); voice.Hold("amb_night", .55f, 2);
            Reflect(new Vector3(4.2f, 1.4f, 2.2f), 60, 1.6f);
        }

        // ---- everybody outside, holding hands ---------------------------------------------

        private static readonly Vector3[] WayOut = { new Vector3(-3.3f, 0, -.62f), new Vector3(-2.2f, 0, -.32f), new Vector3(-1.3f, 0, -.05f), new Vector3(-.4f, 0, 0), new Vector3(1.0f, 0, .05f), new Vector3(2.1f, 0, .45f), new Vector3(2.95f, 0, 1.15f), new Vector3(3.55f, 0, 1.75f) };


        private void Walkers(float far, float pace, float spread = 1)
        {
            void One(StoryRig who, float back, float side)
            {
                var at = Along(WayOut, far - back, out var way);
                Follow(who, at + Vector3.Cross(Vector3.up, way) * side * spread, way, pace);
            }
            One(maria, 0, .30f); One(luna, .04f, -.30f); One(paul, 1.12f, 0); One(luke, 1.06f, .62f); One(lyla, 1.08f, -.56f);
        }

        private IEnumerator WalkOut()
        {
            Lamps(1);
            foreach (var one in cast.all) { Put(one, 0, 0, 90); one.Calm(); one.Feel("browUp", .25f); }
            float far = 1.1f;
            void Place(StoryRig who, float back, float side) { var at = Along(WayOut, far - back, out var way); at += Vector3.Cross(Vector3.up, way) * side; Put(who, at.x, at.z, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); }
            Place(maria, 0, .30f); Place(luna, .04f, -.30f); Place(paul, 1.12f, 0); Place(luke, 1.06f, .62f); Place(lyla, 1.08f, -.56f);
            LetGo(); Hold(maria, true, luna, false, true); Hold(paul, true, lyla, false, true); Hold(paul, false, luke, true, true);
            AllWatch(() => PodHeart + Vector3.up * .5f);
            Bars(false);
            voice.Hold("m_home", 0, 1); voice.Hold("m_yard", .45f, 5); voice.Hold("podbreath", .10f, 4);
            float pace = 0, total = Length(WayOut); bool out_ = false, crane = false;
            float seen = far;
            Cut(() =>
            {
                seen = Mathf.Lerp(seen, far, 1 - Mathf.Exp(-4 * step));
                var c = Along(WayOut, seen - .5f, out var way);
                return new View(c - way * 2.75f + Vector3.up * 1.72f, c + way * 2.4f + Vector3.up * .92f, 47);
            }, .8f);
            Fade(0, .7f);
            bool hinted = false; float waited = 0;
            var mine = Ask("forward");
            while (far < total)
            {
                bool go = Steer.y > .3f || held || auto && mine != null && mine.age > .8f || waited > 11;
                waited = go && waited <= 11 ? 0 : waited + step;
                if (go && ask != null) { Asked(); }
                if (!go && waited > 2.5f && ask == null) Ask("forward");
                if (!hinted && waited > 5.5f) { hinted = true; Talk("h02"); }
                pace = Mathf.MoveTowards(pace, go ? 1.12f : 0, step * 1.8f);
                far += pace * step;
                Walkers(far, pace);
                if (!out_ && far > 3.4f) { out_ = true; GoOutside(); }
                if (!crane && far > 5.6f)
                {
                    crane = true;
                    Drift(() => new View(new Vector3(1.55f, 2.30f, .10f), new Vector3(4.75f, .55f, 2.9f), 48), 3.6f, .7f);
                }
                yield return null;
            }
            Asked();
            // They spread out around it, still holding on.
            Recorded("yard", out_ && crane && Steer.y > .3f);
            Go(FanOut());
            yield return Wait(1.6f);
            // Far enough back for all five, heads and all.
            if (StoryEye.KeepHeads) Push(new View(new Vector3(6.85f, .98f, 2.20f), new Vector3(3.80f, .98f, 2.08f), 42, 5, new Vector3(3.7f, 1, 2.1f)), new View(new Vector3(6.55f, .96f, 2.16f), new Vector3(3.80f, .98f, 2.06f), 40, 5, new Vector3(3.7f, 1, 2.1f)), 6);
            else Push(new View(new Vector3(5.75f, .82f, 2.35f), new Vector3(3.75f, .98f, 2.05f), 46, 5, new Vector3(3.7f, 1, 2.1f)), new View(new Vector3(5.55f, .80f, 2.30f), new Vector3(3.75f, .98f, 2.02f), 43, 5, new Vector3(3.7f, 1, 2.1f)), 6);
            luke.Feel("smile", .7f); foreach (var one in cast.all) one.Feel("wide", .4f);
            yield return Wait(.5f);
            yield return Say("l03", .25f);
            Watch(maria, luke);
            yield return Say("m04", .3f);
            yield return UpClose();
        }

        // ---- up close, before anybody touches it ----------------------------------------------------

        /// <summary>The shape from the screen, glowing in the seam that faces them.</summary>
        private static readonly Vector3 SeamSign = Landing + new Vector3(-.36f, .52f, -.34f);
        private static Vector3 PodTop => PodHeart + Vector3.up * .62f;
        private float signShown;

        /// <summary>
        /// Three looks, each a little closer, and what the family makes of them: it wears the shape
        /// from the screen, it's warm and asleep and hurt, it hums the screen's tune, and whoever sent
        /// it didn't send it to them. Nobody touches it yet. Each look waits for a press, and goes on
        /// by itself.
        /// </summary>
        private IEnumerator UpClose()
        {
            Action sign = () =>
            {
                if (signShown <= .01f) return;
                float pulse = .85f + .15f * Mathf.Sin((float)clock * 2.1f);
                fx.Mark(SeamSign, lens.transform.right * .075f, lens.transform.up * .075f, .010f, Ice * (1.3f * pulse * signShown), signShown);
                fx.Glow(SeamSign, .12f, Ice * (.25f * pulse * signShown));
            };
            light.Add(sign);
            // One. The shape from the computer.
            yield return Button(() => PodTop, "h07", 8);
            Go(Over(.8f, t => signShown = t));
            Push(new View(new Vector3(4.62f, .72f, 2.86f), SeamSign + new Vector3(.06f, -.05f, .06f), 36), new View(new Vector3(4.76f, .66f, 3.00f), SeamSign + new Vector3(.05f, -.04f, .05f), 33), 5, .4f);
            AllWatch(() => SeamSign);
            LetGo(luke);
            luke.Feel("wide", .8f); luke.Feel("smile", .6f);
            Point(luke, () => SeamSign);
            yield return Wait(.5f);
            yield return Say("l15", .2f);
            paul.Feel("browUp", .6f);
            yield return Say("p14", .25f);
            StopPointing(luke);
            Point(lyla, () => SeamSign, true);
            yield return Say("y01", .4f);
            StopPointing(lyla);
            // Two. Warm, and breathing, and something is wrong with it.
            yield return Button(() => PodTop, null, 4.5f);
            Push(new View(new Vector3(6.02f, 1.12f, 3.12f), new Vector3(3.85f, 1.03f, 2.22f), 44), new View(new Vector3(5.90f, 1.13f, 3.08f), new Vector3(3.85f, 1.09f, 2.22f), 41), 6, .4f);
            AllWatch(() => PodHeart + Vector3.up * .2f);
            voice.Hold("podbreath", .35f, 1);
            Go(Over(.8f, t => { float e = Ease(t); maria.lean = new Vector3(9 * e, 0, 0); luna.lean = new Vector3(10 * e, 0, 6 * e); }));
            yield return Wait(.6f);
            yield return Say("m12", .2f);
            luna.Feel("smile", .5f);
            yield return Say("u11", .3f, .8f);
            Go(Over(.9f, t => podGlow = .5f - .32f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3)) * (1 - t)));
            maria.Feel("browUp", .7f); maria.Feel("smile", 0);
            yield return Wait(.5f);
            yield return Say("m13", .35f);
            podGlow = .5f;
            Go(Over(.6f, t => { float e = 1 - Ease(t); maria.lean = new Vector3(9 * e, 0, 0); luna.lean = new Vector3(10 * e, 0, 6 * e); }));
            // Three. It hums the screen's tune, very quietly.
            yield return Button(() => PodTop, null, 4.5f);
            Push(new View(new Vector3(3.50f, .85f, 1.43f), new Vector3(5.55f, .38f, 3.75f), 40), new View(new Vector3(3.66f, .80f, 1.62f), new Vector3(5.55f, .38f, 3.75f), 38), 8, .4f);
            voice.Hold("podsing", .18f, 1.5f); voice.Hold("podbreath", .10f, 1.5f);
            yield return Wait(1.2f);
            Watch(luke, paul); luke.Feel("browUp", .6f);
            yield return Say("l16", .2f);
            Watch(paul, luke); paul.Feel("smile", .3f);
            yield return Say("p15", .3f);
            Watch(paul, () => PodHeart + Vector3.up * .2f); paul.Feel("browUp", .4f);
            yield return Say("p16", .4f);
            maria.Feel("browUp", .5f);
            yield return Say("m14", .5f);
            // Who sent it. Not them, and not for them.
            Watch(luke, paul);
            Cut(() => new View(Vector3.Lerp(paul.Eyes, PodHeart + Vector3.up * .45f, .45f) + new Vector3(.12f, .04f, -.10f), paul.Eyes - Vector3.up * .06f, 36), .5f);
            yield return Say("l17", .25f);
            Watch(paul, () => paul.Eyes + new Vector3(.4f, 2.6f, .6f));
            yield return Wait(.4f);
            yield return Say("p17", .2f);
            Watch(paul, () => PodHeart + Vector3.up * .2f); paul.Feel("smile", .2f); paul.Feel("browUp", .2f);
            yield return Say("p18", .45f);
            Cut(() => new View(Vector3.Lerp(maria.Eyes, PodHeart + Vector3.up * .45f, .45f) + new Vector3(.10f, .04f, -.12f), maria.Eyes - Vector3.up * .06f, 36), .5f);
            Watch(maria, paul); maria.Feel("smile", .55f); maria.Feel("browUp", .2f);
            voice.Hold("podsing", 0, 1.5f);
            Go(Over(.8f, t => signShown = 1 - t));
            // Dad looks at the fence while she says it. That is next.
            Watch(paul, () => FenceEdge(-.6f));
            yield return Say("m15", .8f);
            signShown = 0; light.Remove(sign);
            // A breath before Dad moves: all five and the glow, from the side. He steps off from a settled
            // stance, which the walk meter checks in the scenes after this one.
            Cut(Slide(new View(new Vector3(8.14f, 1.26f, .75f), new Vector3(4.60f, .84f, 2.85f), 46), new View(new Vector3(8.04f, 1.26f, .85f), new Vector3(4.60f, .86f, 2.85f), 44), 3), .4f);
            yield return Wait(1.4f);
        }
        private IEnumerator FanOut()
        {
            float t = 0;
            while (t < 3.2f)
            {
                t += step;
                void One(StoryRig who, Vector3 spot) { Follow(who, spot, (Landing - spot).normalized, 0, 1.0f); }
                One(maria, MariaSpot); One(luna, LunaSpot); One(lyla, LylaSpot); One(paul, PaulSpot); One(luke, LukeSpot);
                yield return null;
            }
            foreach (var one in cast.all) one.Move(Vector3.zero, step);
        }

        // ---- the fence, and what comes up through Dad's hands --------------------------------------

        private IEnumerator Lift()
        {
            Cut(() => new View(new Vector3(2.75f, 1.55f, .95f), new Vector3(5.0f, .62f, 3.6f), 44), .7f);
            Fade(0, .3f);
            LetGo(paul);
            AllWatch(paul); Watch(paul, () => FenceEdge(-.6f));
            Go(Say("p03"));
            var post = new Vector3(4.93f, 0, FenceEdge(0).z - .40f);
            var route = Walk(paul, post.x, post.z, 1.25f, post + Vector3.forward);
            yield return route;
            Cut(Slide(new View(new Vector3(6.95f, .92f, 2.25f), new Vector3(5.10f, .80f, 3.95f), 46), new View(new Vector3(6.55f, .80f, 2.05f), new Vector3(5.05f, 1.0f, 4.15f), 46), 5), .6f);
            var suit = suits[paul];
            void Grab(float t)
            {
                float bend = Mathf.Clamp01(1 - t * 1.6f);
                paul.left.To(FenceEdge(-.84f) + new Vector3(0, -.035f, -.03f)); paul.right.To(FenceEdge(-.42f) + new Vector3(0, -.035f, -.03f));
                paul.left.speed = paul.right.speed = 4;
                var fingers = Quaternion.Euler(-(90 - fenceTilt), 0, 0) * new Vector3(0, -.75f, .65f); var palm = Vector3.Slerp(Vector3.up, Vector3.forward, t);
                paul.left.hand = paul.HandTurn(true, (Vector3.forward + Vector3.up * .5f * t).normalized, palm); paul.right.hand = paul.HandTurn(false, (Vector3.forward + Vector3.up * .5f * t).normalized, palm);
                paul.left.gripGoal = paul.right.gripGoal = .45f;
                paul.lean = new Vector3(26 * bend, 0, 0); paul.hipOffset = new Vector3(0, -.13f * bend, -.04f * bend);
                if (bend > .01f) { paul.leftFoot.goal = paul.rightFoot.goal = 0; }
            }
            for (float t = 0; t < .7f; t += step) { Grab(0); yield return null; }
            bool growing = false, creaked = false;
            float done = 0;
            Action threads = () => Threads(done);
            light.Add(threads);
            voice.Hold("podbreath", .25f, 1);
            yield return Holding(() => FenceEdge(-.62f) + Vector3.up * .34f, 2.9f, t =>
            {
                done = t;
                float e = Ease(t);
                SetFence(Mathf.Lerp(32, 87, e) + (t > 0 && t < 1 ? Mathf.Sin((float)clock * 31) * .25f : 0));
                podGlow = Mathf.Lerp(.5f, 1.05f, e);
                if (!creaked && t > .04f) { creaked = true; voice.Play("creak", .7f); }
                if (t < .02f) creaked = false;
                Grab(e);
                Follow(paul, new Vector3(4.93f, 0, FenceEdge(0).z - .40f), Vector3.forward, 0, 1.1f);
                if (t > .30f && !growing) { growing = true; voice.Play("suit_paul", .9f); }
                if (growing) suit.Show(Mathf.Max(suit.Front, suit.reach * .50f * Mathf.InverseLerp(.30f, 1, t)));
                foreach (var one in new[] { maria, luke, luna, lyla }) one.Feel("wide", .3f + .5f * t);
            }, "h03");
            voice.Play("fence", .8f); voice.Play("block1", .7f, .6f); shake = .25f;
            fx.Burst(FenceEdge(-.6f, 1.2f), 26, new Color(.5f, .42f, .3f), 1.2f, .010f, .9f, 1.4f);
            Watch(paul, () => paul.Bone("R Hand").position);
            // It keeps going, up his arms and over his shoulders, until there is no sweater left.
            yield return Wait(.25f);
            paul.lean = Vector3.zero; paul.hipOffset = Vector3.zero; paul.left.Rest(); paul.right.Rest();
            Push(new View(new Vector3(3.75f, .62f, 3.35f), new Vector3(4.95f, 1.30f, 4.45f), 44), new View(new Vector3(3.95f, .70f, 3.10f), new Vector3(4.95f, 1.22f, 4.45f), 42), 5);
            Turn(paul, new Vector3(3.9f, 0, 3.0f), .9f);
            float at = suit.Front;
            paul.left.speed = paul.right.speed = 2.2f;
            yield return Over(1.7f, t =>
            {
                suit.Show(Mathf.Lerp(at, suit.reach, Mathf.Pow(t, 1.15f)));
                done = 1 - t;
                if (t > .15f)
                {
                    var c = paul.Bone("Spine2").position; var f = paul.root.forward; var r = paul.root.right;
                    paul.left.To(c + f * .33f - r * .16f - Vector3.up * .20f); paul.right.To(c + f * .36f + r * .15f - Vector3.up * .15f);
                    paul.left.hand = paul.HandTurn(true, (f + Vector3.up * .5f).normalized, Vector3.up); paul.right.hand = paul.HandTurn(false, (f + Vector3.up * .5f).normalized, Vector3.up);
                    paul.left.gripGoal = paul.right.gripGoal = .12f;
                }
            });
            light.Remove(threads);
            suit.Show(suit.reach);
            Recorded("suit-paul", suit.On && growing);
            voice.Play("shield", .35f, .7f);
            fx.Burst(paul.Bone("Spine2").position + paul.root.forward * .15f, 40, new Color(1.4f, .35f, .14f), 2.2f, .012f, .7f, .3f, 2.5f, .05f);
            podGlow = .8f;
            yield return Wait(.45f);
            Watch(paul, () => paul.Bone("L Hand").position);
            paul.Feel("browUp", .5f);
            yield return Say("p04", .2f);
            paul.left.Rest(); paul.right.Rest();
            Watch(paul, luke);
            Push(new View(new Vector3(5.35f, 1.12f, 2.45f), new Vector3(4.55f, .98f, 1.35f), 40), new View(new Vector3(5.30f, 1.12f, 2.35f), new Vector3(4.55f, 1.0f, 1.35f), 37), 3);
            luke.Feel("smile", 1); luke.Play("m.excited", .3f);
            yield return Say("l04", 0);
            Cut(() => new View(new Vector3(4.05f, 1.45f, 3.15f), paul.Eyes - Vector3.up * .10f, 34), .5f);
            paul.Feel("smile", .5f);
            yield return Say("p05", .35f);
            luke.Stand(.4f);
            Walk(paul, 4.52f, 4.38f, 1.2f, MariaSpot);
        }

        /// <summary>Light climbing out of the pod to a pair of hands.</summary>
        private void Threads(float much)
        {
            if (much <= .02f) return;
            float t = (float)clock;
            foreach (bool left in new[] { true, false })
            {
                var hand = paul.Bone(left ? "L Hand" : "R Hand").position; var from = pod.position + new Vector3(left ? -.15f : .1f, .55f, 0);
                for (int k = 0; k < 3; k++)
                {
                    var path = new Vector3[46]; float turn = t * 3 + k * 2.1f + (left ? 0 : 1);
                    for (int i = 0; i < path.Length; i++)
                    {
                        float u = i / 45f; var p = Vector3.Lerp(from, hand, u);
                        float wide = (.10f + .05f * k) * Mathf.Sin(u * Mathf.PI);
                        path[i] = p + new Vector3(Mathf.Cos(turn + u * 7), .6f + Mathf.Sin(turn * 1.1f + u * 6), Mathf.Sin(turn + u * 7)) * wide;
                    }
                    fx.Ribbon(path, u => .007f + .005f * Mathf.Sin(u * 20 - t * 14), u => Color.Lerp(Ice, Ember, Mathf.Clamp01(u * 1.3f)) * (.75f * much));
                }
                fx.Glow(hand, .16f, Ember * (.8f * much));
            }
            look.Lamp("hands", paul.Bone("R Hand").position + new Vector3(-.2f, .1f, -.3f), new Color(1, .35f, .18f), 1.8f * much, 2.6f, true);
            if (much < .03f) look.Out("hands");
        }

        // ---- the shield ----------------------------------------------------------------------------

        private float bubble; private Vector3 bubbleAt;
        private void Bubble()
        {
            if (bubble <= .01f) return;
            float t = (float)clock;
            fx.Bubble(bubbleAt, new Vector3(1.02f, 1.10f, 1.02f) * bubble, Quaternion.Euler(0, t * 14, 0), Violet * 1.5f, Violet * .055f, .018f, t, Vector3.up);
            look.Lamp("shield", bubbleAt + Vector3.up * .3f + (Landing - bubbleAt).normalized * .5f, Violet, 1.9f * bubble, 3.2f, true);
        }

        private IEnumerator Shield()
        {
            LetGo();
            foreach (var one in cast.all) one.Calm();
            // The lid breathes out, all at once.
            Push(new View(new Vector3(6.75f, .75f, 2.15f), new Vector3(5.0f, .45f, 3.35f), 46), new View(new Vector3(6.55f, .78f, 2.05f), new Vector3(4.6f, .55f, 3.0f), 46), 3);
            AllWatch(() => PodHeart);
            yield return Wait(.5f);
            voice.Play("hiss", .9f);
            podGlow = 1.3f;
            float mist = 1;
            bubbleAt = MariaSpot + new Vector3(.10f, .55f, .12f);
            Action breath = () =>
            {
                if (mist <= 0) return;
                for (int i = 0; i < 5; i++)
                {
                    float a = fx.Chance(0, Mathf.PI * 2); var way = new Vector3(Mathf.Sin(a), fx.Chance(.05f, .5f), Mathf.Cos(a));
                    var s = new StoryFx.Spark { at = pod.position + new Vector3(way.x * .4f, .32f + way.y * .4f, way.z * .4f), speed = way * fx.Chance(2.6f, 5.0f), color = Color.Lerp(Ice, Color.white, .5f) * (.055f * mist), size = fx.Chance(.10f, .26f), life = fx.Chance(.6f, 1.3f), drag = 1.7f, wander = 3, floor = float.NegativeInfinity };
                    fx.sparks.Add(s);
                }
                // Around the shield, never through it.
                if (bubble > .1f)
                    for (int i = 0; i < fx.sparks.Count; i++)
                    {
                        var s = fx.sparks[i]; var off = s.at - bubbleAt; float r = 1.06f * bubble;
                        if (off.sqrMagnitude < r * r) { var n = off.normalized; s.at = bubbleAt + n * r; s.speed = Vector3.ProjectOnPlane(s.speed, n) + n * .3f; fx.sparks[i] = s; }
                    }
            };
            light.Add(breath);
            luna.Feel("wide", 1); luna.Feel("browSad", .7f);
            Talk("u02");
            // Straight to Mom.
            maria.Play("f.crouch", .55f);
            var toward = (Landing - MariaSpot).normalized;
            var arms = MariaSpot + Quaternion.Euler(0, 28, 0) * toward * .33f;
            Walk(luna, arms.x, arms.z, 1.9f, MariaSpot);
            Turn(maria, arms, .4f);
            Watch(maria, luna); Watch(luna, maria);
            yield return Wait(.75f);
            Cut(Slide(new View(new Vector3(2.30f, .98f, 3.85f), new Vector3(3.72f, .60f, 2.50f), 46), new View(new Vector3(2.42f, .86f, 3.62f), new Vector3(3.72f, .62f, 2.50f), 44), 5), .6f);
            void Hug(float t)
            {
                var c = luna.Bone("Spine1").position; var f = maria.root.forward; var r = maria.root.right;
                maria.left.To(c - r * .15f + f * .045f + Vector3.up * .07f); maria.right.To(c + r * .15f + f * .045f - Vector3.up * .04f); maria.left.gripGoal = maria.right.gripGoal = .22f;
                maria.left.hand = maria.HandTurn(true, (r + f * .55f).normalized, -f); maria.right.hand = maria.HandTurn(false, (-r + f * .55f).normalized, -f);
                maria.left.pole = -r + Vector3.down * .3f; maria.right.pole = r + Vector3.down * .3f;
                luna.lean = new Vector3(10, 0, 0);
            }
            Action hug = () => Hug(1);
            after.Add(hug);
            yield return Wait(.45f);
            var suit = suits[maria]; bool growing = false;
            light.Add(Bubble);
            yield return Holding(() => maria.Eyes + Vector3.up * .55f, 2.1f, t =>
            {
                bubble = Ease(t); mist = 1;
                if (t > .05f && !growing) { growing = true; voice.Play("shield", .8f); voice.Play("suit_maria", .85f); }
                if (growing) suit.Show(Mathf.Max(suit.Front, suit.reach * .72f * t));
            }, null, .4f, 5);
            Talk("m05");
            float at = suit.Front;
            yield return Over(1.3f, t => { suit.Show(Mathf.Lerp(at, suit.reach, t)); mist = 1 - .75f * t; });
            suit.Show(suit.reach);
            Recorded("suit-maria", suit.On && growing);
            yield return Over(.8f, t => { mist = .25f * (1 - t); podGlow = Mathf.Lerp(1.3f, .75f, t); });
            light.Remove(breath);
            Cut(() => new View(new Vector3(2.72f, .92f, 3.32f), new Vector3(3.56f, .70f, 2.48f), 40, 4, luna.Eyes), .4f);
            Go(Over(1.4f, t => bubble = 1 - Ease(t)));
            luna.Feel("browSad", 0); luna.Feel("wide", .6f); luna.Feel("smile", .9f); luna.lean = new Vector3(-8, 0, 0);
            after.Remove(hug);
            maria.Feel("smile", .7f);
            yield return Wait(.35f);
            yield return Say("u03", .2f);
            yield return Say("m06", .35f);
            light.Remove(Bubble); look.Out("shield"); bubble = 0;
            maria.left.pole = maria.right.pole = Vector3.zero; maria.left.Rest(); maria.right.Rest(); maria.left.gripGoal = maria.right.gripGoal = 0;
            luna.lean = Vector3.zero;
        }
    }
}
