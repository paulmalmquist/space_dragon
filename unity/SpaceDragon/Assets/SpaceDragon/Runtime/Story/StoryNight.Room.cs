using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>The living room: the title, the countdown, the signal, and the thing that fell out of the sky.</summary>
    internal sealed partial class StoryNight
    {
        private static readonly Vector3 Tower = new Vector3(-3.63f, .097f, -.27f);
        private const float Cube = .068f;

        // ---- a small film reel -----------------------------------------------------


        private Reel stream, signal;
        private Texture2D screenPicture, mapPicture;
        private Material screenPaint;
        private MeshRenderer screenPane;
        private float screenPower, screenGlow; private Color screenColor;
        private readonly List<Transform> cubes = new List<Transform>();
        private readonly List<Rigidbody> loose = new List<Rigidbody>();
        private Material[] cubePaint; private Mesh cubeMesh;
        private Material glass; private readonly List<MeshRenderer> shutters = new List<MeshRenderer>();
        private GameObject rugFloor;
        private Transform remote, remoteKey;
        private Material remoteLight;

        private void BuildRoom()
        {
            stream = new Reel("stream.reel"); signal = new Reel("signal.reel");
            screenPicture = paint.Keep(new Texture2D(2, 2, TextureFormat.RGB24, true)); stream.Show(0, screenPicture);
            mapPicture = StoryFiles.Picture("map.jpg");
            screenPaint = paint.Lit("Story.screen", Color.black, Color.white * 1.3f, .19f, 0, null, screenPicture);
            screenPane = Pane("Story.screen", Screen0, new Vector2(1.2f, .69f), ScreenTurn, screenPaint);
            // From inside, a window at night is dark. From outside it glows, until the lights go out.
            glass = paint.Flat("Story.glass", new Color(.010f, .016f, .030f), .90f);
            foreach (float z in new[] { -1.971f, 1.971f }) { Pane("Story.window", new Vector3(-.512f, 1.377f, z), new Vector2(1.44f, 1.33f), Quaternion.Euler(0, 90, 0), glass); shutters.Add(Pane("Story.window", new Vector3(-.488f, 1.377f, z), new Vector2(1.44f, 1.33f), Quaternion.Euler(0, -90, 0), glass)); }
            cubeMesh = paint.Keep(Block(Cube, .006f));
            BuildSlider();
            BuildRemote();
            var picture = StoryFiles.Picture("blocks.jpg");
            cubePaint = new Material[8];
            for (int i = 0; i < 8; i++)
            {
                cubePaint[i] = paint.Flat("Story.block." + i, Color.white, .38f, 0, picture);
                cubePaint[i].SetTextureScale("_BaseMap", new Vector2(.25f, .5f)); cubePaint[i].SetTextureOffset("_BaseMap", new Vector2(i % 4 * .25f, i / 4 * .5f));
            }
            for (int i = 0; i < 12; i++) cubes.Add(Thing("Story.block", cubeMesh, cubePaint[i * 3 % 8]));
            rugFloor = new GameObject("Story.floor"); rugFloor.transform.SetParent(stage, false);
            var box = rugFloor.AddComponent<BoxCollider>(); box.center = new Vector3(-4, .097f - .1f, -.4f); box.size = new Vector3(7, .2f, 5.6f);
        }



        // The yard opening stays walkable. The sliding leaf stacks over the
        // negative-Z window. The checked TV wall is packed with the playroom.
        private void BuildSlider()
        {
            var timber = paint.Flat("Oak lining", new Color(.50f, .34f, .24f), .33f);
            var dark = paint.Flat("Shadow gap", new Color(.10f, .095f, .105f));
            var frame = paint.Flat("Powder coated frame", new Color(.96f, .95f, .92f), .4f);
            var grip = paint.Flat("Slider handle", new Color(.52f, .43f, .31f), .48f, .60f);
            var track = paint.Flat("Brushed track", new Color(.24f, .29f, .33f), .48f, .55f);
            void Trim(Material surface, float x, float y, float z, float w, float h, float d)
            {
                var part = Thing(surface.name, cubeMesh, surface);
                part.SetParent(room.root, false);
                part.localPosition = new Vector3(x, y, z);
                part.localScale = new Vector3(w, h, d) / Cube;
                part.gameObject.layer = Indoors;
            }
            Trim(frame, -.69f, 2.54f, .00f, .18f, .10f, 5.72f);
            foreach (float z in new[] { -2.85f, -.97f, .98f })
                Trim(frame, -.702f, 1.29f, z, .087f, 2.45f, .052f);
            foreach (float y in new[] { .118f, 2.46f })
                Trim(frame, -.70f, y, -1.91f, .08f, .078f, 1.91f);
            foreach (float x in new[] { -.717f, -.66f })
                Trim(track, x, .097f, -.915f, .021f, .014f, 3.82f);
            Trim(grip, -.795f, 1.09f, -.996f, .026f, .40f, .031f);
            foreach (float y in new[] { .912f, 1.268f })
                Trim(grip, -.76f, y, -.996f, .073f, .025f, .032f);
            // Lamp plinth beside the relocated toy cabinet.
            Trim(timber, -5.25f, .335f, 2.68f, .48f, .51f, .41f);
            Trim(dark, -5.25f, .56f, 2.68f, .49f, .012f, .42f);
            // The atlas still carries contact shadows from the old television
            // and cabinet. Line that wall up to the original picture hooks.
            var plaster = paint.Flat("Linen plaster", new Color(.79f, .74f, .65f), .08f);
            var panel = paint.Flat("Sage panel", new Color(.26f, .36f, .35f), .21f);
            Trim(plaster, -6.10f, 1.71f, 2.892f, 2.72f, 1.71f, .012f);
            Trim(panel, -6.10f, .53f, 2.89f, 2.72f, .82f, .016f);
            Trim(timber, -6.10f, .946f, 2.873f, 2.72f, .026f, .054f);
            for (int i = 0; i < 5; i++)
                Trim(panel, -7.19f + i * .56f, .54f, 2.873f, .036f, .785f, .023f);
        }

        /// <summary>A wooden block with soft edges and one picture on every side.</summary>
        private static Mesh Block(float size, float edge)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var f = new List<int>();
            float h = size / 2, k = h - edge;
            var ways = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var way in ways)
            {
                var side = Mathf.Abs(way.y) > .5f ? Vector3.right : Vector3.Cross(Vector3.up, way); var up = Vector3.Cross(way, side);
                int first = v.Count;
                // a flat middle, and a ring that turns the corner
                for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++)
                {
                    float a = i == 0 ? -1 : i == 3 ? 1 : i == 1 ? -k / h : k / h, b = j == 0 ? -1 : j == 3 ? 1 : j == 1 ? -k / h : k / h;
                    var p = new Vector3(a, b, 1); bool ea = i == 0 || i == 3, eb = j == 0 || j == 3;
                    var normal = new Vector3(ea ? Mathf.Sign(a) * .7f : 0, eb ? Mathf.Sign(b) * .7f : 0, 1).normalized;
                    float depth = h - (ea || eb ? edge * .30f : 0), across = h - edge * .30f;
                    v.Add(side * (ea ? Mathf.Sign(a) * across : a * h) + up * (eb ? Mathf.Sign(b) * across : b * h) + way * depth);
                    n.Add(side * normal.x + up * normal.y + way * normal.z); u.Add(new Vector2(.5f + a * .48f, .5f + b * .48f));
                }
                for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
                {
                    int q = first + j * 4 + i;
                    f.AddRange(new[] { q, q + 1, q + 5, q, q + 5, q + 4 });
                }
            }
            var mesh = new Mesh { name = "Story.block" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetTriangles(f, 0); mesh.RecalculateBounds();
            // Whichever way the corners came out, faces look outward.
            var t = mesh.triangles; var c = v[t[0]]; if (Vector3.Dot(Vector3.Cross(v[t[1]] - c, v[t[2]] - c), n[t[0]]) < 0) { for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); mesh.triangles = t; }
            return mesh;
        }

        // A slim TV remote. All parts share the bevelled block mesh. The grip is
        // measured in metres relative to the wrist, independent of bone scale.
        private void BuildRemote()
        {
            remote = new GameObject("Story.remote").transform;
            remote.SetParent(stage, false);
            var shell = paint.Flat("Remote.shell", new Color(.08f, .105f, .14f), .45f);
            var rim = paint.Flat("Remote.edge", new Color(.70f, .75f, .79f), .52f, .45f);
            var key = paint.Flat("Remote.key", new Color(.70f, .74f, .78f));
            var power = paint.Flat("Remote.power", new Color(.94f, .075f, .035f));
            remoteLight = paint.Lit("Remote.send", new Color(.40f, .025f, .015f), Color.black);
            Transform Part(Material material, float x, float y, float z, float width, float height, float length)
            {
                var piece = Thing(material.name, cubeMesh, material);
                piece.SetParent(remote, false);
                piece.localPosition = new Vector3(x, y, z) * .001f;
                piece.localScale = new Vector3(width, height, length) * (.001f / Cube);
                return piece;
            }
            Part(shell, 0, -2, 0, 39, 11, 185);
            Part(rim, 0, 2, 0, 40, 3, 186);
            Part(shell, 0, 5, 0, 39, 5, 185);
            Part(remoteLight, 0, 0, 88, 19, 6, 6);
            Part(rim, 0, 8, 46, 26, 3, 26);
            Part(shell, 0, 9, 46, 15, 3, 15);
            remoteKey = Part(power, 10, 9, 11, 12, 4, 12);
            Part(key, -9, 9, 18, 11, 4, 12);
            for (int i = -1; i <= 1; i++) Part(key, i * 11, 9, 69, 8, 3, 8);
            remote.gameObject.SetActive(false);
        }

        private void AimRemote(Vector3 wrist)
        {
            var aim = Quaternion.LookRotation(Screen0 - wrist);
            paul.right.To(wrist);
            paul.right.hand = aim * remoteGrip;
        }

        private Quaternion remoteGrip;
        private Vector3 remoteSeat;
        private void HoldRemote()
        {
            // Express the hand in the remote's frame. Invert the grip once, then
            // follow the solved wrist after IK, even while the reach is easing.
            remoteGrip = paul.HandTurn(false, new Vector3(-.211f, -.708f, .674f), new Vector3(-.850f, .474f, .231f));
            remoteSeat = new Vector3(-.05766f, -.01813f, .07584f);
            paul.right.gripGoal = .80f;
            paul.right.stillGoal = 1;
            AimRemote(new Vector3(-3.99f, .86f, .19f));
            remote.gameObject.SetActive(true);
            after.Add(FollowRemote);
        }

        private void FollowRemote()
        {
            var wrist = paul.Bone("R Hand");
            var rotation = wrist.rotation * Quaternion.Inverse(remoteGrip);
            remote.SetPositionAndRotation(wrist.position + rotation * remoteSeat, rotation);
            // The seated clip was recorded at a table. Support the free hand
            // on his own leg as he leans forward to press the button.
            Vector3 hip = paul.Bone("L Thigh").position, knee = paul.Bone("L Calf").position;
            paul.left.To(Vector3.Lerp(hip, knee, .68f) + Vector3.up * .108f);
            paul.left.hand = paul.HandTurn(true, (knee - hip).normalized - Vector3.up * .14f, Vector3.down);
            paul.left.gripGoal = .18f;
        }

        private void ReleaseRemote()
        {
            after.Remove(FollowRemote);
            remote.gameObject.SetActive(false);
            remoteKey.localPosition = new Vector3(.010f, .009f, .011f);
            remoteLight.SetColor("_EmissionColor", Color.black);
            paul.right.gripGoal = 0;
            paul.right.Rest();
            paul.left.gripGoal = 0;
            paul.left.Rest();
        }

        // ---- light -------------------------------------------------------------------

        private float lampLevel = 1;
        private void RoomLight()
        {
            look.Air(60, 400, new Color(.02f, .03f, .05f), 700);
            look.Key(Moon, new Color(.60f, .76f, 1), .85f); PalmShade();
            look.key.cullingMask = ~(1 << Indoors | 1 << StoryLook.Actors);      // no moon through the roof
            look.ShadowReach(22);
            look.grade.postExposure.value = .5f; look.grade.contrast.value = 3; look.grade.saturation.value = -2;
            look.bloom.intensity.value = .32f; look.edge.intensity.value = .24f;
            room["walls+hall"].enabled = true;
            Lamps(1);
        }
        private void Lamps(float level)
        {
            lampLevel = level;
            foreach (var one in shutters) one.enabled = level < .1f;
            var warm = Color.Lerp(new Color(.35f, .45f, .75f), Color.white, level);
            look.Ambient(new Color(.40f, .33f, .27f) * Mathf.Lerp(.10f, 1, level) * warm, new Color(.34f, .26f, .20f) * Mathf.Lerp(.10f, 1, level) * warm, new Color(.26f, .17f, .11f) * Mathf.Lerp(.10f, 1, level) * warm);
            faces = 0;
            look.Lamp("floor", new Vector3(-2.8f, 1.62f, -2.02f), new Color(1, .80f, .63f), 4.35f * level, 6, true);
            look.Lamp("side", new Vector3(-6.46f, 1.1f, -2.06f), new Color(1, .79f, .61f), 2.15f * level, 5, true);
            look.Lamp("desk", new Vector3(-5.25f, 1.10f, 2.68f), new Color(1, .81f, .66f), 1.94f * level, 4, true);   // the lamp on the TV console
            // Broader, cooler return from the light wall beside the screen.
            // Reuse the existing actor fill, preserving the room light budget.
            look.Lamp("fill", new Vector3(-2.90f, 2.04f, 1.32f), new Color(.80f, .91f, 1), 3.18f * level, 6, true);
            // A little reflected pendant light on the island front and the appliance doors.
            look.Lamp("island", new Vector3(-7.95f, 1.35f, .22f), new Color(1, .83f, .66f), 2.1f * level, 3.5f);
            look.Lamp("cabinets", new Vector3(-10.85f, 1.42f, 1.24f), new Color(1, .86f, .72f), 1.6f * level, 3.2f);
            look.Lamp("banister", new Vector3(-15.4f, 2.18f, -.12f), new Color(1, .80f, .59f), 3.3f * level, 4.4f);
            look.Lamp("dining", new Vector3(-13.38f, 1.77f, -.70f), new Color(1, .79f, .60f), 1.25f * level, 3.1f);
            // Soft reflected light from the opening. Keep it off faces, the TV and the lawn.
            var bounce = look.Lamp("lining", new Vector3(-2.52f, 1.81f, 1.10f),
                                   new Color(.86f, .90f, 1), 1.38f * level, 4.2f);
            bounce.cullingMask = 1 << Indoors;
            var threshold = look.Lamp("sill", new Vector3(-.12f, 1.68f, -.23f),
                                      new Color(1, .76f, .55f), 1.20f * level, 3.85f);
            threshold.cullingMask = 1 << Indoors;
            room.Glow(Color.Lerp(new Color(.030f, .040f, .070f), Color.white, level));
        }

        // The floor atlas predates these pieces. Feather the contact at their feet
        // on the proper plane (the rug sits 17 mm above the tile).
        private void RoomContacts()
        {
            if (!room.root.gameObject.activeSelf || lens.transform.position.x > .3f) return;
            void Contact(float x, float z, float width, float depth, float darkness, float y = .083f)
                => fx.Shade(new Vector3(x, y, z), Vector3.right * width, Vector3.forward * depth, darkness);
            Contact(-1.025f, 1.96f, .49f, .81f, .54f);
            Contact(-1.42f, 2.625f, .40f, .31f, .44f);
            Contact(-2.56f, -2.525f, .40f, .37f, .50f);
            Contact(-3.07f, -2.30f, .38f, .29f, .50f);
            Contact(-3.37f, 2.06f, 1.52f, .83f, .44f);
            Contact(-2.87f, 1.36f, .69f, .45f, .38f, .10f);
            Contact(-1.52f, 1.36f, .22f, .23f, .45f, .10f);
            Contact(-2.08f, 1.04f, .16f, .17f, .47f, .10f);
        }

        private void ScreenLight()
        {
            // The picture itself, and the light it throws on faces.
            screenPaint.SetColor("_EmissionColor", Color.white * (1.35f * screenPower));
            look.Lamp("screen", Screen0 - Vector3.right * .58f, screenColor, 6.5f * screenGlow * screenPower, 7, true);
        }

        // ---- the title ----------------------------------------------------------------

        /// <summary>The yard at night, the lit house, the name of the game, and one button.</summary>
        protected override IEnumerator TitleOnly(int from)
        {
            Mark(-1);
            SetRoom();
            Outside(false);
            shade = 1;
            Cut(Slide(new View(new Vector3(8.9f, 1.15f, 2.9f), new Vector3(-1.2f, 2.35f, -.4f), 47), new View(new Vector3(8.3f, 1.5f, 1.9f), new Vector3(-1.2f, 2.2f, -.3f), 45), 40), .35f);
            screenPower = 1;
            if (opening != null)
            {
                // Play was pressed on the shared title. Keep the establishing
                // shot and narration without asking for the same press twice.
                now = shot(); // The first drift starts before Frame has run.
                voice.Hold("amb_night", .5f, 2);
                Fade(0, 1.6f);
                yield break;
            }
            voice.Hold("amb_night", .5f, 2); voice.Hold("m_title", .7f, 2);
            Fade(0, 1.6f);
            yield return Wait(.8f);
            titleGoal = 1;
            yield return Wait(1.0f);
            pressed = false;
            var mine = Ask("space");
            while (!Press) yield return null;
            voice.Play("ding", .5f);
            Asked();
            titleGoal = 0;
            if (from > 0) { yield return Fading(1, .8f); voice.Hush(1); }
            else voice.Hold("m_title", 0, 3);
        }

        private void SetRoom()
        {
            ShowBedroom(false);
            RoomLight();
            room.Show(true); yard.Show(true); town.Show(false); water.gameObject.SetActive(false); Shore(true);
            foreach (var one in cast.all) { suits[one].Show(-1); one.root.gameObject.SetActive(true); one.Calm(); }
            LetGo(); after.Clear(); light.Clear(); speaking.Clear();
            ReleaseRemote();
            Put(paul, -4.42f, .22f, 49, "m.sittable");
            Put(luke, -3.26f, .05f, 38, "m.idle2");
            Put(maria, -4.42f, -1.80f, 6, "f.sit2");
            Put(luna, -3.84f, -1.74f, 4, "f.sit", .27f);
            if (StoryMoves.HeldThings) Put(lyla, Builder.x, Builder.y, -48, "f.crouch"); else Put(lyla, -3.36f, -.50f, -48, "f.crouch");
            paul.gazeWeight = 1;
            AllWatch(() => Screen0, lyla); Watch(lyla, Tower + Vector3.up * .2f);
            foreach (var one in cast.all) one.Feel("smile", .35f);
            // Her pile, and the tower so far.
            foreach (var body in loose) if (body != null) Destroy(body);
            loose.Clear();
            built = 0;
            for (int i = 0; i < cubes.Count; i++)
            {
                cubes[i].gameObject.SetActive(true);
                var hit = cubes[i].GetComponent<BoxCollider>(); if (hit != null) Destroy(hit);
                if (i < 3) { Stack(i); built++; }
                else
                {
                    float a = i * 2.4f, r = .06f + .035f * (i - 3) * .8f;
                    var spot = StoryMoves.HeldThings ? PileSpot(i - 3) : new Vector3(-3.10f + r * Mathf.Cos(a), .097f + Cube / 2, -.22f + r * Mathf.Sin(a) * .8f);
                    cubes[i].SetPositionAndRotation(spot, Quaternion.Euler(i % 3 * 90, a * 57, i % 2 * 90));
                }
            }
            stream.Again(); stream.Show(0, screenPicture); screenPaint.SetTexture("_EmissionMap", screenPicture); screenPane.enabled = true;
            screenColor = new Color(.46f, .64f, 1); screenGlow = .62f; screenPower = 1;
            light.Add(ScreenLight);
            light.Add(RoomContacts);
        }

        private int built;
        private Vector3 Top(int k) => Tower + new Vector3(.006f * Mathf.Sin(k * 2.1f), Cube * (k + .5f), .006f * Mathf.Cos(k * 1.7f));
        private Quaternion Set(int k) => Quaternion.Euler(0, 24 + 9 * Mathf.Sin(k * 3.3f), 0);
        private void Stack(int k) => cubes[k].SetPositionAndRotation(Top(k), Set(k));

        private IEnumerator Title()
        {
            // The upstairs desk and the banister lead us downstairs during the existing narration.
            voice.Hold("amb_room", .4f, 4); voice.Hold("m_home", .55f, 4);
            Bars(true);
            After(.7f, () => Banner("chapter", .30f, .30f)); After(4.4f, () => Banner(null));
            Drift(Slide(new View(new Vector3(6.6f, 1.7f, 1.0f), new Vector3(-2, 1.35f, -.1f), 44), new View(new Vector3(.7f, 1.55f, .15f), new Vector3(-4, 1.1f, -.1f), 44), 7.5f), 2.5f, .4f);
            yield return Wait(1.6f);
            After(1.7f, () =>
            {
                ShowBedroom(true);
                Push(new View(new Vector3(-3.98f, 5.30f, 1.575f), new Vector3(-4, 3.14f, -.16f), 87),
                     new View(new Vector3(-3.84f, 5.24f, 1.54f), new Vector3(-4.01f, 3.25f, -.14f), 83), 5, .08f);
            });
            yield return Say("n01", .5f);
            ShowBedroom(false);
            Push(new View(new Vector3(-14.40f, 1.78f, 1.61f), new Vector3(-15.93f, .85f, -.8f), 64),
                 new View(new Vector3(-14.50f, 1.69f, 1.48f), new Vector3(-15.99f, .83f, -1), 61), 4, .1f);
            After(3.1f, () => Push(new View(new Vector3(-7.12f, 1.58f, -1.18f), new Vector3(-11, 1.16f, .82f), 56),
                                    new View(new Vector3(-7.63f, 1.55f, -.96f), new Vector3(-11, 1.17f, .85f), 54), 4, .1f));
            After(5.9f, () => Push(new View(new Vector3(-1.24f, 1.51f, .63f), new Vector3(-4.35f, .93f, -.53f), 48),
                                    new View(new Vector3(-1.35f, 1.46f, .58f), new Vector3(-4.35f, .85f, -.47f), 46), 4, .2f));
            yield return Wait(.2f);
            yield return Say("n02", .3f);
        }

        // ---- ten, nine, eight ------------------------------------------------------------

        private float count0; private int number;

        private IEnumerator Countdown()
        {
            Bars(false);
            voice.Hold("amb_room", .4f, 2); voice.Hold("m_home", .5f, 2); voice.Hold("amb_night", .12f, 2);
            Fade(0, .6f);
            number = 10; count0 = (float)clock;
            Action film = () => { int first = number == 10 ? 0 : 14 + (9 - number) * 13; stream.Show(first + Mathf.Min(number == 10 ? 13 : 12, (int)(((float)clock - count0) * 10)), screenPicture); };
            light.Add(film);
            // Everyone, from the desk side.
            Push(new View(new Vector3(-1.35f, 1.42f, .55f), new Vector3(-4.35f, .82f, -.45f), 44), new View(new Vector3(-1.75f, 1.36f, .45f), new Vector3(-4.35f, .82f, -.45f), 42), 9);
            Talk("s10", .8f);
            Recorded("opening-room", screenPane.enabled && built == 3);
            luke.Play("m.excited", .4f); Smile(.8f, luke, luna); Smile(.5f, maria, paul, lyla);
            // The sofa is behind him. Step into the turn before he calls across
            // the room, then let his eyes lead the way back to the countdown.
            After(.37f, () => Turn(luke, luke.root.position + new Vector3(.69f, 0, -.72f), .50f));
            After(.64f, () => Watch(luke, maria));
            yield return Wait(.9f);
            Watch(maria, luke);
            After(.21f, () => Watch(luna, luke));
            // Maria registers Luke before answering him with a smile.
            maria.Feel("browUp", .36f);
            After(.24f, () => maria.Feel("smile", .74f));
            After(.59f, () => maria.Feel("browUp", .07f));
            After(1.18f, () => maria.Feel("smile", .39f));
            yield return Say("l00", .15f);
            Watch(luke, Screen0);
            // One burst of excitement, then listen. Do not loop the arm wave across the countdown.
            luke.Play("m.idle2", .55f);
            Turn(luke, Screen0, .42f);
            After(.24f, () => Watch(maria, Screen0));
            After(.48f, () => Watch(luna, Screen0));
            for (int n = 10; n >= 3; n--)
            {
                number = n; count0 = (float)clock;
                if (n == 9) Cut(() => new View(new Vector3(-4.32f, .74f, -.78f), new Vector3(-3.45f, .30f + .02f * built, -.36f), 46), .4f);
                if (n == 7) Push(new View(new Vector3(-4.18f, 1.51f, .85f), new Vector3(-.80f, 1.25f, .96f), 45), new View(new Vector3(-3.86f, 1.47f, 1.13f), new Vector3(-.80f, 1.29f, 1.12f), 42), 5);
                if (n == 6) Push(new View(new Vector3(-2.72f, 1.12f, -.36f), new Vector3(-4.12f, .88f, -1.80f), 41), new View(new Vector3(-2.84f, 1.10f, -.46f), new Vector3(-4.14f, .88f, -1.80f), 40), 5);
                // She gets up for the last one, so this looks from further back: her, the whole tower, and her brother counting.
                if (n == 4 && StoryMoves.HeldThings) Cut(() => new View(new Vector3(-4.66f, 1.20f, -1.02f), new Vector3(-3.465f, .74f, -.33f), 47), .4f);
                else if (n == 4) Cut(() => new View(new Vector3(-4.28f, .80f, -.66f), new Vector3(-3.45f, .52f, -.36f), 44), .4f);
                if (n == 3) break;
                string id = "c" + n.ToString("00");
                Talk(id + "a"); After(.06f, () => Talk(id + "b", .8f)); After(.13f, () => Talk(id + "d", .75f));
                // Give the numbers different emphasis. Luna checks the tower
                // on the sofa close-up, then looks up for the last few counts.
                float lift = n == 10 || n == 5 ? 4.6f : n % 2 == 0 ? 3.2f : 1.8f;
                luke.lean = new Vector3(-lift, 0, n % 2 == 0 ? -.8f : .6f);
                After(.21f + lift * .026f, () => luke.lean = Vector3.zero);
                if (n == 8)
                {
                    Watch(paul, luke);
                    paul.Feel("smile", .61f);
                    After(.52f, () => { Watch(paul, Screen0); paul.Feel("smile", .27f); });
                }
                if (n == 6)
                {
                    maria.Feel("browUp", .34f);
                    After(.55f, () => maria.Feel("browUp", .08f));
                    Watch(luna, () => Top(built));
                    After(.28f, () => { Watch(maria, lyla); maria.Feel("smile", .68f); });
                }
                if (n == 5)
                {
                    Watch(maria, Screen0);
                    After(.33f, () => Watch(luna, Screen0));
                }
                yield return StoryMoves.HeldThings ? OneBlockHeld(n) : OneBlock(n);
            }
            // Three. And everything stops.
            Recorded("tower-built", built == 10);
            Talk("c03a"); After(.06f, () => Talk("c03b", .8f)); After(.13f, () => Talk("c03d", .75f)); Talk("s03", .7f);
            count0 = (float)clock;
            yield return Wait(.55f);
            light.Remove(film);
            voice.Hold("m_home", 0, .25f);
            for (int i = 0; i < 3; i++) { voice.Play("glitch", .5f, 1 + i * .06f); stream.Show(92 + i % 2 * 3, screenPicture); Talk("s03", .5f - .1f * i); yield return Wait(.26f); }
            yield return Signal();
        }

        /// <summary>One number, one block. The player puts it on, or Lyla gets to it herself. The old way: the block goes by itself, with her hand somewhere behind it.</summary>
        private IEnumerator OneBlock(int n)
        {
            int k = built;
            var block = cubes[k];
            var from = block.position; var turn = block.rotation;
            bool said = false;
            pressed = false;
            var mine = Ask("space", () => Top(k) + Vector3.up * .16f);
            // Her hand is on the next one already.
            lyla.right.To(from + new Vector3(0, .05f, 0)); lyla.right.speed = 6; lyla.right.gripGoal = .5f;
            Watch(lyla, () => block.position);
            float limit = n == 10 ? 6 : 1.9f;
            while (!Press && mine.age < limit)
            {
                if (n == 10 && mine.age > 4.2f && !said) { said = true; Talk("h01"); }
                yield return null;
            }
            Asked();
            Action carry = () => { };
            var palm = lyla.Bone("R Hand");
            // She carries it at a child's speed. The rest after it is shorter by as much, so every number still takes as long.
            float carrying = StoryMoves.CalmHands ? Mathf.Clamp(.42f + .55f * (Top(k) - from).magnitude, .42f, .85f) : .42f, longer = carrying - .42f;
            yield return Over(carrying, t =>
            {
                float e = Ease(t);
                var p = Vector3.Lerp(from, Top(k), e) + Vector3.up * (.10f * Mathf.Sin(e * Mathf.PI) + (1 - e) * .0f);
                block.SetPositionAndRotation(p, Quaternion.Slerp(turn, Set(k), e));
                lyla.right.To(p + new Vector3(.03f, .055f, -.02f));
            });
            built++;
            voice.Play("block" + k % 4, .8f, 1 + .03f * (k - 3));
            fx.Burst(Top(k) - Vector3.up * Cube * .5f, 6, new Color(.35f, .26f, .12f), .35f, .006f, .5f, .4f);
            lyla.right.gripGoal = 0;
            Talk(n % 3 == 0 ? "y7b" : n % 2 == 0 ? "y7a" : "y7c", .95f);
            lyla.Feel("smile", .9f);
            float rest = Mathf.Max(.75f - longer, 1.30f - longer - (mine.age - .3f));
            float s = 0;
            while (s < rest) { s += step; if (s > .15f) lyla.right.Rest(); yield return null; }
        }

        // ---- the signal -----------------------------------------------------------------------

        private IEnumerator Signal()
        {
            float start = (float)clock;
            signal.Again();
            Action film = () =>
            {
                float t = (float)clock - start;
                signal.Show((int)(t * 12) % signal.Count, screenPicture);
                screenColor = Color.Lerp(new Color(.55f, .40f, 1), new Color(.24f, .58f, 1), Mathf.Clamp01(t - 1));
                screenGlow = .62f + .42f * Mathf.PerlinNoise(t * 9, 3);
            };
            light.Add(film);
            voice.Hold("signal", .7f, .15f);
            luke.Play("m.idle2", .5f);
            void Notice(StoryRig actor, float lift)
            {
                Watch(actor, Screen0);
                actor.Feel("smile", 0); actor.Feel("browUp", lift); actor.Feel("wide", lift * .82f);
                // A startled expression peaks briefly, then becomes attention.
                After(.51f + lift * .33f, () =>
                {
                    actor.Feel("browUp", lift * .39f); actor.Feel("wide", lift * .27f);
                });
            }
            Notice(luke, .84f);
            After(.11f, () => Notice(paul, .49f));
            After(.18f, () => Notice(maria, .44f));
            After(.32f, () => Notice(luna, .68f));
            After(.45f, () => Notice(lyla, .59f));
            // Hold the signal full in the frame above the chaise.
            Push(new View(new Vector3(-3.82f, 1.36f, 1.68f), Screen0, 22), new View(new Vector3(-3.39f, 1.41f, 1.86f), Screen0, 19), 3, .8f);
            HoldRemote();
            yield return Wait(2.1f);
            paul.Feel("browUp", 0); paul.Feel("browDown", .52f);
            paul.Feel("wide", 0); paul.Feel("squint", .31f);
            // Luke catches the movement of the remote before he looks up at Dad.
            After(.18f, () =>
            {
                Watch(luke, () => remote.position);
                Turn(luke, luke.root.position + new Vector3(-.34f, 0, .94f), .42f);
            });
            yield return Say("l01", .25f);
            // Their faces, in its light.
            Push(new View(new Vector3(-2.92f, 1.30f, 1.20f), new Vector3(-4.21f, 1.02f, -.08f), 42, 6, paul.Eyes), new View(new Vector3(-3.02f, 1.29f, 1.16f), new Vector3(-4.19f, 1.04f, -.10f), 39, 6, paul.Eyes), 6);
            AimRemote(new Vector3(-3.81f, 1.12f, .43f));
            paul.lean = new Vector3(5, -3, 0);
            After(.4f, () => { paul.Feel("squint", 0); paul.Feel("browDown", .12f); });
            yield return Wait(.25f);
            remoteKey.localPosition += Vector3.down * .002f;
            remoteLight.SetColor("_EmissionColor", new Color(3, .06f, .025f));
            After(.16f, () =>
            {
                remoteKey.localPosition += Vector3.up * .002f;
                remoteLight.SetColor("_EmissionColor", Color.black);
            });
            Watch(luke, paul);
            Watch(paul, luke);
            After(.39f, () => Watch(paul, Screen0));
            After(.54f, () => Watch(maria, paul));
            yield return Say("p01", .3f);
            Watch(lyla, luke);
            yield return Say("y01", .35f);
            // It lets go all at once.
            voice.Play("screenoff", .8f);
            light.Remove(film);
            voice.Hold("signal", 0, .08f);
            yield return Over(.16f, t => { screenPower = 1 - t; });
            screenPower = 0;
            paul.lean = Vector3.zero;
            Watch(luke, () => Screen0);
            After(.28f, () => Watch(luke, paul));
            maria.Feel("browSad", .56f);
            AimRemote(new Vector3(-3.99f, .86f, .19f));
            // Keep the seated clip running through the exchange. Restarting
            // it here used to move Maria's hands just as the screen went dark.
            Watch(maria, paul); maria.lean = new Vector3(4, -2, 0);
            yield return Wait(.7f);
            Push(new View(new Vector3(-2.15f, 1.35f, .85f), new Vector3(-4.35f, .92f, -.65f), 45), new View(new Vector3(-2.3f, 1.33f, .7f), new Vector3(-4.35f, .92f, -.65f), 43), 7);
            yield return Say("m01", .25f);
            // Let his ribcage follow the look over his shoulder. The chair
            // stays put and FollowRemote still supports his hand on his knee.
            paul.lean = new Vector3(1, 24, -2);
            Watch(paul, maria);
            Watch(luna, maria);
            yield return Say("m02", .2f);
            Watch(paul, () => remote.position);
            paul.lean = new Vector3(3, 6, 0);
            After(.34f, () => Watch(paul, Screen0));
            yield return Say("p02", .35f);
            // One low note, from nowhere in particular.
            voice.Hold("longnote", .55f, .8f);
            yield return Wait(.55f);
            // Separate the first listener from those following the listener.
            Vector3 outside = new Vector3(-.4f, 1.5f, .1f);
            void Listen(StoryRig actor, float lift, float tilt)
            {
                actor.Feel("browUp", lift);
                actor.lean = new Vector3(1, 0, tilt);
                Watch(actor, outside);
            }
            Listen(luna, .57f, 4);
            Watch(maria, luna);
            After(.13f, () => Listen(paul, .34f, -2));
            After(.23f, () =>
            {
                Listen(luke, .65f, 3);
                Turn(luke, outside, .50f);
            });
            After(.40f, () => Listen(maria, .49f, -3));
            After(.54f, () => Listen(lyla, .48f, 1));
            yield return Wait(1.5f);
            yield return Crash();
        }

        private IEnumerator Crash()
        {
            // A line of light goes over the house. The whole room turns to follow it.
            voice.Play("streak", .9f);
            Push(new View(new Vector3(-5.6f, 1.35f, -.9f), new Vector3(-.6f, 1.35f, .15f), 50), new View(new Vector3(-5.5f, 1.35f, -.85f), new Vector3(-.6f, 1.35f, .2f), 48), 4);
            var a = new Vector3(4, 15, -13); var b = new Vector3(Landing.x, .3f, Landing.z);
            float flash = 0;
            // Follow the moving source through the glass rather than staring
            // at the centre of the doorway for the entire flyover.
            Vector3 trail = new Vector3(4, 4.8f, -3.2f);
            Watch(luke, () => trail);
            After(.09f, () => Watch(paul, () => trail));
            After(.15f, () => Watch(maria, () => trail));
            After(.22f, () => Watch(luna, () => trail));
            Action streak = () =>
            {
                look.Lamp("flash", new Vector3(.8f, 2.0f, .2f), new Color(.65f, .88f, 1), 9 * flash, 12);
            };
            light.Add(streak);
            yield return Over(.95f, t =>
            {
                var at = Vector3.Lerp(a, b, t * t);
                trail = new Vector3(at.x, Mathf.Min(at.y, 4.8f), Mathf.Max(at.z, -3.2f));
                flash = Mathf.Pow(t, 3);
                fx.Line(at, at + (a - b).normalized * 5, .16f, new Color(1.4f, 1.9f, 2.4f, 0)); fx.Glow(at, .8f, new Color(.9f, 1.4f, 1.8f, 0));
            });
            // Leave room for the fence hit on the same audio frame.
            voice.Play("whump", .9f); voice.Play("fence", .6f);
            voice.Hold("longnote", 0, .5f);
            shake = 1;
            Outside(true);
            Recorded("pod-arrived", pod.gameObject.activeSelf && podOpen == 0);
            Topple();
            // The flash closes the lids first. Each back gives a different
            // amount, then the family leans forward to find the impact.
            void Flinch(StoryRig actor, float recoil, float blink)
            {
                actor.Feel("blinkL", blink); actor.Feel("blinkR", blink);
                actor.lean = new Vector3(-recoil, 0, actor.lean.z * .5f);
                After(.11f, () =>
                {
                    actor.Feel("blinkL", 0); actor.Feel("blinkR", 0);
                    actor.Feel("wide", .48f);
                });
                After(.22f + recoil * .012f, () => actor.lean = new Vector3(recoil * .35f, 0, 0));
                After(.59f, () => { actor.lean = Vector3.zero; actor.Feel("wide", .16f); });
            }
            Flinch(luke, 5.4f, 1);
            After(.04f, () => Flinch(paul, 3, .78f));
            After(.08f, () => Flinch(maria, 4.5f, .9f));
            After(.12f, () => Flinch(lyla, 7, 1));
            After(.15f, () => Flinch(luna, 6.5f, 1));
            yield return Over(.5f, t => { flash = 1 - t; float dip = .55f + .45f * Mathf.Abs(Mathf.Sin(t * 19)); Lamps(Mathf.Lerp(dip, 1, t * t)); });
            light.Remove(streak); look.Out("flash");
            Lamps(1);
            yield return Wait(.35f);
            Cut(new Vector3(-4.42f, .52f, -.88f), new Vector3(-3.50f, .24f, -.34f), 48, 0);
            Watch(luna, () => Tower); Watch(lyla, () => Tower);
            yield return Wait(.85f);
            Watch(luna, maria);
            After(.18f, () => Watch(maria, luna));
            Push(new View(new Vector3(-2.84f, 1.12f, -.42f), new Vector3(-4.10f, .92f, -1.78f), 39, 5), new View(new Vector3(-2.92f, 1.11f, -.50f), new Vector3(-4.10f, .92f, -1.78f), 37, 5), 3);
            yield return Say("u01", .4f);
            Watch(luke, () => new Vector3(1, 1.2f, .4f));
            luke.Play("m.excited", .3f); luke.Feel("smile", .5f);
            Push(new View(new Vector3(-1.45f, 1.30f, -.75f), new Vector3(-3.65f, .98f, .05f), 40), new View(new Vector3(-1.5f, 1.28f, -.65f), new Vector3(-3.65f, .98f, .05f), 38), 4);
            Turn(luke, new Vector3(-.5f, 0, 0), .4f);
            yield return Say("l02", .3f);
            Watch(luna, maria);
            Watch(maria, luke);
            After(.09f, () => Watch(lyla, maria));
            After(.17f, () =>
            {
                Turn(luke, maria.Eyes, .6f);
                Watch(luke, maria);
            });
            After(.28f, () => { paul.lean = new Vector3(2, 22, 0); Watch(paul, maria); });
            Push(new View(new Vector3(-2.88f, 1.20f, -.48f), new Vector3(-4.30f, .98f, -1.76f), 38), new View(new Vector3(-2.98f, 1.19f, -.56f), new Vector3(-4.30f, .99f, -1.76f), 36), 5);
            maria.Feel("browUp", .3f); maria.Feel("smile", .25f);
            maria.Gesture("f.talk", .5f);
            yield return Say("m03", .1f);
            maria.EndGesture();
            yield return Fading(1, .35f);
            ReleaseRemote();
        }

        /// <summary>The tower comes down the way a real one would.</summary>
        private void Topple()
        {
            BeginFall();
            for (int i = 0; i < built; i++)
            {
                var hit = cubes[i].gameObject.AddComponent<BoxCollider>(); hit.size = Vector3.one * Cube;
                var body = cubes[i].gameObject.AddComponent<Rigidbody>(); body.mass = .06f;
                StoryEngine.Throw(body, new Vector3(-.10f - .13f * i, .25f, .05f * i) * (.6f + .1f * i)); body.angularVelocity = fx.Scatter() * 5;
                loose.Add(body);
            }
            int clacks = 0;
            Go(Falling());
            IEnumerator Falling()
            {
                for (float t = 0; t < 3; t += step)
                {
                    for (float s = step; s > 1e-5f; s -= 1 / 90f) Physics.Simulate(Mathf.Min(s, 1 / 90f));
                    if (t > .12f + clacks * .11f && clacks < 7) { voice.Play("block" + clacks % 4, .7f - .07f * clacks, fx.Chance(.85f, 1.15f), fx.Chance(-.2f, .2f)); if (clacks == 0) voice.Play("tower", .6f); clacks++; }
                    yield return null;
                }
                foreach (var body in loose) if (body != null) Destroy(body);
                loose.Clear();
                EndFall();
            }
        }
    }
}
