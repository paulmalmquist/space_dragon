using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Back inside: a guest by the door, a new kind of list, and bed.</summary>
    internal sealed partial class StoryNight
    {
        private static Vector3 Bed => new Vector3(-1.32f, .083f, -.92f);
        private Transform blanket;
        private float coreGlow = 1, coreHum;
        private float settling;

        /// <summary>The Core, tucked in by the back door.</summary>
        private void TuckIn(bool on)
        {
            settling = 0;
            if (blanket == null) { blanket = props.Make("blanket", stage); foreach (var part in blanket.GetComponentsInChildren<Transform>()) part.gameObject.layer = StoryLook.Actors; }
            blanket.gameObject.SetActive(on);
            foreach (var petal in petals) petal.gameObject.SetActive(!on);
            light.Remove(CoreLight);
            if (!on) { pod.localScale = Vector3.one; pod.position = Landing; return; }
            blanket.SetPositionAndRotation(Bed, Quaternion.Euler(0, 24, 0));
            light.Remove(PodLight); light.Remove(Hologram); map.root.gameObject.SetActive(false); ghost.Show(false); mapShow = 0;
            pod.gameObject.SetActive(true); pod.localScale = Vector3.one * .60f; pod.SetPositionAndRotation(Bed + Vector3.up * .055f, Quaternion.Euler(0, 24, 0));
            heart.localPosition = ringA.localPosition = ringB.localPosition = new Vector3(0, .38f, 0);
            light.Add(CoreLight);
        }
        private void CoreLight()
        {
            float t = (float)clock, breathe = .72f + .28f * Mathf.Sin(t * 1.25f), g = coreGlow * breathe;
            heart.localRotation = Quaternion.Euler(0, t * 14, 0); ringA.localRotation = Quaternion.Euler(t * 20, t * 7, 20); ringB.localRotation = Quaternion.Euler(70, t * -15, t * 11);
            // The outer band settles upright under her palm so its high
            // point stays at a constant height even when the player waits.
            if (settling > 0)
                ringB.localRotation = Quaternion.Slerp(ringB.localRotation, Quaternion.Euler(90, 0, 0), settling);
            heartPaint.SetColor("_EmissionColor", Color.Lerp(Ice, Color.white, .35f) * (3.2f * g)); bowlPaint.SetColor("_EmissionColor", Ice * (1.6f * g));
            look.Lamp("pod", heart.position + Vector3.up * .20f, new Color(.34f, .62f, 1), .85f * g, 3.2f);
            fx.Glow(heart.position, .34f, Ice * (.10f * g));
        }

        /// <summary>Everyone in for the night, in pajamas, except for one of them.</summary>
        private void Indoor()
        {
            RoomLight(); Lamps(1);
            light.Remove(Water); town.Show(false); water.gameObject.SetActive(false); yard["far"].enabled = true; shade = 1; flying = false; thrust = 0;
            foreach (string lamp in new[] { "porch", "door", "string", "string2", "play", "hands", "shield" }) look.Out(lamp);
            puddle.enabled = false; Slick(0); SetFence(87); LetGo(); HideLimbs();
            foreach (var one in cast.all) { StopPointing(one); one.Calm(); suits[one].Show(one == paul ? suits[one].reach : -1); }
            TuckIn(true); coreGlow = 1;
            screenPaint.SetTexture("_EmissionMap", mapPicture); screenPower = 1; screenColor = new Color(.45f, .68f, 1); screenGlow = .55f; if (!light.Contains(ScreenLight)) light.Add(ScreenLight);
            foreach (var one in cubes) one.gameObject.SetActive(true);
            Reflect(new Vector3(-3.2f, 1.4f, -.2f), 14, 1);
        }


        private IEnumerator Home()
        {
            Indoor();
            Bars(true);
            Put(paul, -2.08f, -.13f, 132); Put(maria, -4.82f, -.34f, 24); Put(luke, -3.86f, .14f, -4); Put(lyla, -3.40f, .20f, -18); Put(luna, -1.86f, -.60f, 118, "f.crouch");
            AllWatch(() => heart.position); Watch(luke, () => OnScreen(.5f, .5f)); Watch(maria, () => OnScreen(.5f, .5f)); Watch(lyla, () => OnScreen(.5f, .5f));
            Smile(.6f, luna, paul, maria); Smile(.5f, luke, lyla);
            voice.Hold("m_home", .38f, 3); voice.Hold("m_yard", 0, 2); voice.Hold("amb_night", .10f, 2); voice.Hold("amb_room", .40f, 2); voice.Hold("podbreath", .22f, 2); voice.Hold("wind", 0, .5f); voice.Hold("thrust", 0, .5f);
            Push(new View(new Vector3(-2.62f, .66f, -1.95f), new Vector3(-1.45f, .42f, -.78f), 42), new View(new Vector3(-2.85f, .82f, -1.85f), new Vector3(-1.55f, .62f, -.62f), 44), 6);
            Fade(0, .8f);
            // Dad lets go of it, and the armor lets go of Dad.
            var suit = suits[paul]; float reach = suit.reach;
            paul.lean = new Vector3(30, 0, 0); paul.hipOffset = new Vector3(0, -.16f, -.05f);
            paul.left.To(heart.position + new Vector3(-.28f, .34f, .56f));
            paul.right.To(luna.root.position + new Vector3(-.12f, .67f, .10f));
            paul.right.hand = paul.HandTurn(false, new Vector3(.7f, -.4f, -.5f), Vector3.down);
            yield return Wait(1.0f);
            paul.left.Rest(); paul.right.Rest();
            Go(Over(.9f, t => { paul.lean = new Vector3(30 * (1 - Ease(t)), 0, 0); paul.hipOffset = new Vector3(0, -.16f, -.05f) * (1 - Ease(t)); }));
            voice.Play("suit_paul", .35f, 1.25f);
            yield return Over(1.5f, t => suit.Show(reach * (1 - t)));
            suit.Show(-1);
            Watch(paul, luna);
            yield return Wait(.5f);
            // Over at the TV, the town has seven new things in it.
            Put(paul, -2.94f, .19f, 52); Watch(paul, () => OnScreen(.5f, .5f));
            Action ringing = () =>
            {
                float t = (float)clock; var p = OnScreen(.588f, .683f); float k = Mathf.Repeat(t * .8f, 1);
                fx.Ring(p - Vector3.right * .004f, Vector3.back * (.055f + .05f * k), Vector3.up * (.055f + .05f * k), .005f, Gold * (1.6f * (1 - k)), 36);
                fx.Ring(p - Vector3.right * .004f, Vector3.back * .060f, Vector3.up * .060f, .004f, Gold * 1.2f, 36);
            };
            Cut(Slide(new View(new Vector3(-4.49f, 1.68f, 1.31f), new Vector3(-.94f, 1.17f, .96f), 48), new View(new Vector3(-4.12f, 1.62f, 1.39f), new Vector3(-.94f, 1.2f, 1.06f), 45), 7), .4f);
            yield return Wait(.5f);
            Go(Later(.3f, () => paul.Gesture("m.shrug", .8f, 0, 1, false)));
            yield return Say("p12", .35f);
            paul.EndGesture();
            maria.Gesture("f.talk", .5f);
            Push(new View(new Vector3(-2.24f, 1.44f, 1.70f), OnScreen(.55f, .58f), 40), new View(new Vector3(-2f, 1.46f, 1.76f), OnScreen(.57f, .62f), 38), 5);
            light.Add(ringing);
            voice.Play("tick", .6f);
            yield return Say("m11", .1f);
            yield return Button(() => OnScreen(.588f, .683f) - Vector3.up * .15f, null, 7);
            Recorded("town-selected", Press);
            voice.Play("ding", .8f);
            maria.EndGesture();
            Watch(lyla, () => OnScreen(.588f, .683f)); lyla.Feel("smile", 1); lyla.Feel("wide", .6f);
            Push(new View(new Vector3(-3.78f, 1.46f, .98f), new Vector3(-3.46f, .92f, .12f), 46), new View(new Vector3(-3.74f, 1.44f, .92f), new Vector3(-3.45f, .92f, .14f), 42), 3);
            lyla.Gesture("f.cheer2", .8f);
            yield return Say("y08", .45f);
            lyla.EndGesture();
            light.Remove(ringing);
            // Behind them, somebody has already decided.
            Cut(() => new View(new Vector3(-2.35f, .70f, -1.72f), new Vector3(-1.62f, .40f, -.78f), 38, 4, luna.Eyes), .4f);
            luna.root.SetPositionAndRotation(new Vector3(-1.63f, .097f, -.72f), Quaternion.Euler(0, 122, 0));
            var across = luna.root.right;
            var toward = luna.root.forward;
            luna.lean = new Vector3(19, 0, -4);
            luna.left.To(heart.position - toward * .12f - across * .14f + Vector3.up * .035f);
            luna.left.hand = luna.HandTurn(true, toward, across);
            luna.left.gripGoal = .26f;
            Watch(luna, () => heart.position); luna.Feel("smile", .75f);
            After(.12f, () =>
            {
                luna.right.To(heart.position - toward * .12f + across * .14f);
                luna.right.hand = luna.HandTurn(false, toward, -across);
                luna.right.gripGoal = .32f;
            });
            yield return Wait(.5f);
            Watch(luna, () => heart.position + Vector3.up * .08f);
            luna.Feel("squint", .24f);
            yield return Say("u09", .5f);
            Cut(Slide(new View(new Vector3(-1.62f, 1.22f, -1.05f), new Vector3(-3.55f, 1.05f, .02f), 46), new View(new Vector3(-1.72f, 1.22f, -1.0f), new Vector3(-3.50f, 1.08f, .02f), 43), 5), .4f);
            AllWatch(luna); Turn(maria, new Vector3(-1.7f, 0, -.7f), .6f); Turn(lyla, new Vector3(-1.7f, 0, -.7f), .5f); Turn(paul, new Vector3(-1.7f, 0, -.7f), .4f); Turn(luke, new Vector3(-1.7f, 0, -.7f), .5f);
            Smile(.9f, paul, maria, luke);
            yield return Wait(.7f);
            Watch(paul, luke); Watch(luke, paul);
            yield return Say("p13", .6f);
            luna.left.gripGoal = luna.right.gripGoal = 0;
            luna.left.Rest(); luna.right.Rest();
            yield return Fading(1, 1.1f);
        }

        private IEnumerator Goodnight()
        {
            Indoor();
            suits[paul].Show(-1);
            Bars(true);
            screenPower = 0; light.Remove(ScreenLight); screenPaint.SetColor("_EmissionColor", Color.black); look.Out("screen");
            foreach (var one in new[] { paul, luke, lyla }) one.root.gameObject.SetActive(false);
            Put(maria, -5.55f, -.55f, 80); Put(luna, -3.05f, .10f, 108);
            luna.Gaits("f.idle2", "f.stroll", "f.walk", "f.run");
            Lamps(.55f); look.Lamp("fill", new Vector3(-1.75f, 1.25f, .75f), new Color(1, .80f, .60f), 1.1f, 4, true);
            coreGlow = .85f;
            voice.Hold("m_home", 0, 2); voice.Hold("m_night", .5f, 2); voice.Hold("amb_night", .22f, 2); voice.Hold("amb_room", .25f, 2); voice.Hold("podbreath", .24f, 2); voice.Hold("m_yard", 0, .5f);
            Watch(luna, () => heart.position); Watch(maria, luna); Smile(.6f, maria, luna);
            Push(new View(new Vector3(-1.05f, .78f, .72f), new Vector3(-2.35f, .42f, -.42f), 46), new View(new Vector3(-.98f, .70f, .42f), new Vector3(-1.85f, .36f, -.60f), 44), 6);
            Fade(0, 1.2f);
            yield return Wait(.6f);
            yield return Walk(luna, -1.60f, -.765f, .75f, Bed);
            luna.Play("f.crouch", .5f);
            yield return Wait(.6f);
            luna.lean = new Vector3(20, 0, 0);
            Drift(() => new View(new Vector3(-1.62f, .52f, .28f), heart.position + new Vector3(-.16f, .06f, .05f), 42), 1.2f, .3f);
            // Place the wrist a palm length back from the top of the ring.
            // Keep contact between taps instead of restarting from the idle clip.
            Vector3 toward = new Vector3(.85f, 0, -.53f);
            Vector3 touch = heart.position - toward * .045f + Vector3.up * .157f;
            luna.right.hand = luna.HandTurn(false, toward, Vector3.down);
            luna.right.tied = .94f;
            Go(Over(.42f, t => settling = Ease(t)));
            luna.right.speed = 9;
            luna.right.gripGoal = .12f;
            luna.right.To(touch + Vector3.up * .057f);
            for (int i = 0; i < 3; i++)
            {
                pressed = false;
                var mine = Ask("space", () => heart.position + Vector3.up * .34f);
                while (!Press && mine.age < (i == 0 ? 8 : 4)) yield return null;
                Asked();
                float lift = .057f - i * .009f;
                yield return Over(.18f, t => luna.right.To(touch + Vector3.up * (lift * (1 - Ease(t)))));
                yield return Wait(.045f);
                voice.Play("soft", .7f, .9f + .06f * i); voice.Play("note" + (4 - i * 2), .22f);
                coreGlow = .95f - .16f * i;
                fx.Burst(heart.position + Vector3.up * .1f, 5, Ice * .7f, .3f, .005f, .9f, -.1f);
                yield return Over(.275f, t => luna.right.To(touch + Vector3.up * ((lift - .009f) * Ease(t))));
            }
            CheckChapterTake();
            Go(Over(.82f, t => settling = 1 - Ease(t)));
            luna.right.gripGoal = 0; luna.right.speed = 5; luna.right.Rest();
            luna.Feel("smile", .8f); luna.Feel("blinkL", .35f); luna.Feel("blinkR", .35f);
            After(.38f, () => { luna.Feel("blinkL", 0); luna.Feel("blinkR", 0); });
            yield return Wait(.3f);
            yield return Say("u10", .7f);
            // Lights out.
            voice.Play("lampclick", .8f);
            yield return Over(.14f, t => { Lamps(.55f * (1 - t)); look.Out("fill"); });
            Lamps(0); look.Lamp("moonroom", new Vector3(-1.0f, 1.9f, .1f), new Color(.45f, .60f, 1), .9f, 5, true);
            luna.lean = Vector3.zero; luna.Stand(.6f);
            yield return Wait(.6f);
            Walk(luna, -5.0f, -.50f, .85f); Go(Later(1.2f, () => { Walk(maria, -6.6f, -.75f, .7f); }));
            Drift(Slide(new View(new Vector3(.6f, 1.15f, -.20f), new Vector3(-1.8f, .55f, -.60f), 46), new View(new Vector3(3.4f, 1.5f, .3f), new Vector3(-1.4f, .85f, -.45f), 44), 9), 3.2f, .3f);
            coreGlow = .55f;
            yield return Wait(1.0f);
            yield return Say("n03", 1.1f);
            // Up, over the roof, over the whole sleeping town.
            town.Show(true); yard["far"].enabled = false; water.gameObject.SetActive(true); light.Add(Water); light.Add(TownLights); marksUp = 0;
            look.Air(300, 3200, new Color(.024f, .036f, .064f), 5000);
            room["walls+hall"].enabled = false;                 // it stands outside the roof
            look.key.cullingMask = ~(1 << Indoors);
            Drift(Slide(new View(new Vector3(7.5f, 3.4f, 5.5f), new Vector3(-1, 2.2f, -.2f), 48), new View(new Vector3(23, 15, 26), new Vector3(-6, 3, -10), 50), 15), 4.5f, .3f);
            foreach (var one in cast.all) one.root.gameObject.SetActive(false);
            Go(Later(3.0f, () => voice.Hold("longnote", .32f, 3)));
            yield return Say("n04", .7f);
            // Far off, past the last street, something the wrong color.
            float far = 0;
            Action gold = () => { var p = new Vector3(-430, 6, -560); fx.Glow(p, 26, new Color(1, .62f, .16f) * (.55f * far)); fx.Glow(p, 7, new Color(1.6f, 1.1f, .4f) * (1.2f * far)); fx.Ribbon(new[] { p, p + Vector3.up * 60, p + Vector3.up * 190 }, u => 2.2f * (1 - u), u => new Color(1, .60f, .15f) * (.5f * far * (1 - u))); };
            light.Add(gold);
            Drift(Slide(new View(new Vector3(24, 17, 30), new Vector3(-60, 9, -90), 40), new View(new Vector3(20, 19, 24), new Vector3(-70, 9, -100), 34), 9), 4, .3f);
            Go(Over(3.5f, t => far = Ease(t)));
            yield return Wait(2.2f);
            yield return Say("n05", 1.6f);
            voice.Hold("longnote", 0, 2.5f);
            yield return Fading(1, 2.2f);
            light.Remove(gold);
            Banner("next", .20f, .5f); voice.Play("ding", .5f, .8f);
            Recorded("next-chapter", banner == "next");
            yield return Wait(3.4f);
            Banner(null);
            yield return Wait(1.0f);
            voice.Hush(1.5f);
            yield return Wait(.6f);
            EndChapterTake();
        }

        /// <summary>Puts everything back the way it was before the rocket.</summary>
        protected override void Strike()
        {
            TuckIn(false); look.Out("moonroom"); look.Out("pod"); look.Out("fill");
            light.Clear(); after.Clear(); marksUp = 0; pink = 0; puddle.enabled = false; Slick(0); fx.sparks.Clear(); falls.Clear(); clasps.Clear(); free.Clear(); tempo = 1;
            luna.Gaits("f.idle2", "f.funnywalk", "f.funnywalk", "f.funnyrun");
            foreach (var one in cast.all) { StopPointing(one); one.root.gameObject.SetActive(true); }
            Bars(false);
        }
    }
}
