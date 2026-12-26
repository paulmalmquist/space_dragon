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
        private static readonly Vector3 Screen0 = new Vector3(-4, 1.44f, 1.268f);
        private static readonly Vector3 Tower = new Vector3(-3.63f, .097f, -.27f);
        private const float Cube = .068f;

        // ---- a small film reel -----------------------------------------------------

        private sealed class Reel
        {
            private readonly byte[] data; private readonly int[] at, size; public readonly int fps; private int shown = -1;
            public int Count => at.Length;
            public Reel(string name)
            {
                data = StoryFiles.Bytes(name);
                int n = BitConverter.ToInt32(data, 4); fps = BitConverter.ToInt32(data, 8);
                at = new int[n]; size = new int[n]; int p = 12;
                for (int i = 0; i < n; i++) { size[i] = BitConverter.ToInt32(data, p); at[i] = p + 4; p += 4 + size[i]; }
            }
            public void Show(int frame, Texture2D on)
            {
                frame = Mathf.Clamp(frame, 0, at.Length - 1);
                if (frame == shown) return;
                shown = frame;
                var bytes = new byte[size[frame]]; Buffer.BlockCopy(data, at[frame], bytes, 0, bytes.Length);
                ImageConversion.LoadImage(on, bytes, false);
            }
            public void Again() => shown = -1;
        }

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

        private void BuildRoom()
        {
            stream = new Reel("stream.reel"); signal = new Reel("signal.reel");
            screenPicture = paint.Keep(new Texture2D(2, 2, TextureFormat.RGB24, true)); stream.Show(0, screenPicture);
            mapPicture = StoryFiles.Picture("map.jpg");
            screenPaint = paint.Lit("Story.screen", Color.black, Color.white * 1.3f, .72f, 0, null, screenPicture);
            screenPane = Pane("Story.screen", Screen0, new Vector2(1.2f, .69f), Quaternion.identity, screenPaint);
            // From inside, a window at night is dark. From outside it glows, until the lights go out.
            glass = paint.Flat("Story.glass", new Color(.010f, .016f, .030f), .90f);
            foreach (float z in new[] { -1.971f, 1.971f }) { Pane("Story.window", new Vector3(-.512f, 1.377f, z), new Vector2(1.44f, 1.33f), Quaternion.Euler(0, 90, 0), glass); shutters.Add(Pane("Story.window", new Vector3(-.488f, 1.377f, z), new Vector2(1.44f, 1.33f), Quaternion.Euler(0, -90, 0), glass)); }
            cubeMesh = paint.Keep(Block(Cube, .006f));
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

        private Transform Thing(string name, Mesh mesh, params Material[] looks)
        {
            var thing = new GameObject(name); thing.transform.SetParent(stage, false);
            thing.AddComponent<MeshFilter>().sharedMesh = mesh; thing.AddComponent<MeshRenderer>().sharedMaterials = looks;
            return thing.transform;
        }

        /// <summary>A flat picture facing back along its own forward.</summary>
        private MeshRenderer Pane(string name, Vector3 at, Vector2 size, Quaternion turn, Material look)
        {
            var mesh = paint.Keep(new Mesh { name = name });
            float x = size.x / 2, y = size.y / 2;
            mesh.vertices = new[] { new Vector3(-x, -y, 0), new Vector3(x, -y, 0), new Vector3(x, y, 0), new Vector3(-x, y, 0) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            var thing = Thing(name, mesh, look);
            thing.SetPositionAndRotation(at, turn);
            var renderer = thing.GetComponent<MeshRenderer>(); renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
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

        // ---- light -------------------------------------------------------------------

        private float lampLevel = 1;
        private void RoomLight()
        {
            look.Air(60, 400, new Color(.02f, .03f, .05f), 700);
            look.Key(new Vector3(-.78f, -.50f, .36f), new Color(.60f, .76f, 1), .85f);
            look.key.cullingMask = ~(1 << Indoors | 1 << StoryLook.Actors);      // no moon through the roof
            look.ShadowReach(22);
            look.grade.postExposure.value = .5f; look.grade.contrast.value = 6; look.grade.saturation.value = 4;
            look.bloom.intensity.value = .32f; look.edge.intensity.value = .24f;
            Lamps(lampLevel);
        }
        private void Lamps(float level)
        {
            lampLevel = level;
            foreach (var one in shutters) one.enabled = level < .1f;
            var warm = Color.Lerp(new Color(.35f, .45f, .75f), Color.white, level);
            look.Ambient(new Color(.40f, .33f, .27f) * Mathf.Lerp(.10f, 1, level) * warm, new Color(.34f, .26f, .20f) * Mathf.Lerp(.10f, 1, level) * warm, new Color(.26f, .17f, .11f) * Mathf.Lerp(.10f, 1, level) * warm);
            faces = 0;
            look.Lamp("floor", new Vector3(-2.8f, 1.62f, -2.02f), new Color(1, .70f, .42f), 5.2f * level, 6, true);
            look.Lamp("side", new Vector3(-6.46f, 1.1f, -2.06f), new Color(1, .70f, .42f), 2.4f * level, 5, true);
            look.Lamp("desk", new Vector3(-5.02f, 1.5f, 1.24f), new Color(1, .72f, .45f), 2.0f * level, 4, true);
            look.Lamp("fill", new Vector3(-2.2f, 2.2f, .9f), new Color(1, .82f, .62f), 1.5f * level, 6, true);
            room.Glow(Color.Lerp(new Color(.030f, .040f, .070f), Color.white, level));
        }

        private void ScreenLight()
        {
            // The picture itself, and the light it throws on faces.
            screenPaint.SetColor("_EmissionColor", Color.white * (1.35f * screenPower));
            look.Lamp("screen", new Vector3(-4, 1.44f, 1.05f), screenColor, screenGlow * screenPower, 3.4f, true);
        }

        // ---- the title ----------------------------------------------------------------

        /// <summary>The yard at night, the lit house, the name of the game, and one button.</summary>
        private IEnumerator TitleOnly(int from)
        {
            Mark(-1);
            SetRoom();
            Outside(false);
            shade = 1;
            Cut(Slide(new View(new Vector3(8.9f, 1.15f, 2.9f), new Vector3(-1.2f, 2.35f, -.4f), 47), new View(new Vector3(8.3f, 1.5f, 1.9f), new Vector3(-1.2f, 2.2f, -.3f), 45), 40), .35f);
            screenPower = 1;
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
            RoomLight();
            room.Show(true); yard.Show(true); town.Show(false); water.gameObject.SetActive(false); yard["far"].enabled = true;
            foreach (var one in cast.all) { suits[one].Show(-1); one.root.gameObject.SetActive(true); one.Calm(); }
            LetGo(); after.Clear(); light.Clear(); speaking.Clear();
            Put(paul, -4.42f, .22f, 4, "m.sittable");
            Put(luke, -3.42f, .16f, -14, "m.idle2");
            Put(maria, -4.42f, -1.80f, 6, "f.sit2");
            Put(luna, -3.84f, -1.74f, 4, "f.sit", .27f);
            Put(lyla, -3.36f, -.50f, -48, "f.crouch");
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
                    cubes[i].SetPositionAndRotation(new Vector3(-3.10f + r * Mathf.Cos(a), .097f + Cube / 2, -.22f + r * Mathf.Sin(a) * .8f), Quaternion.Euler(i % 3 * 90, a * 57, i % 2 * 90));
                }
            }
            stream.Again(); stream.Show(0, screenPicture); screenPaint.SetTexture("_EmissionMap", screenPicture); screenPane.enabled = true;
            screenColor = new Color(.46f, .64f, 1); screenGlow = .62f; screenPower = 1;
            light.Add(ScreenLight);
        }

        private int built;
        private Vector3 Top(int k) => Tower + new Vector3(.006f * Mathf.Sin(k * 2.1f), Cube * (k + .5f), .006f * Mathf.Cos(k * 1.7f));
        private Quaternion Set(int k) => Quaternion.Euler(0, 24 + 9 * Mathf.Sin(k * 3.3f), 0);
        private void Stack(int k) => cubes[k].SetPositionAndRotation(Top(k), Set(k));

        private IEnumerator Title()
        {
            // In through the back door, past the boxes, while someone tells us where we are.
            voice.Hold("amb_room", .4f, 4); voice.Hold("m_home", .55f, 4);
            Bars(true);
            After(.7f, () => Banner("chapter", .30f, .30f)); After(4.4f, () => Banner(null));
            Drift(Slide(new View(new Vector3(6.6f, 1.7f, 1.0f), new Vector3(-2, 1.35f, -.1f), 44), new View(new Vector3(.7f, 1.55f, .15f), new Vector3(-4, 1.1f, -.1f), 44), 7.5f), 2.5f, .4f);
            yield return Wait(1.6f);
            yield return Say("n01", .5f);
            Drift(Slide(new View(new Vector3(-.2f, 1.55f, .35f), new Vector3(-2.6f, .75f, 1.9f), 42), new View(new Vector3(-1.35f, 1.45f, .1f), new Vector3(-4.2f, .95f, .1f), 42), 9), 3, .4f);
            yield return Wait(.2f);
            yield return Say("n02", .3f);
        }

        // ---- ten, nine, eight ------------------------------------------------------------

        private void Smile(float much, params StoryRig[] who) { foreach (var one in who) one.Feel("smile", much); }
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
            luke.Play("m.excited", .4f); Smile(.8f, luke, luna); Smile(.5f, maria, paul, lyla);
            yield return Wait(.9f);
            Watch(luke, () => maria.Eyes);
            yield return Say("l00", .15f);
            Watch(luke, () => Screen0);
            for (int n = 10; n >= 3; n--)
            {
                number = n; count0 = (float)clock;
                if (n == 9) Cut(() => new View(new Vector3(-4.32f, .74f, -.78f), new Vector3(-3.45f, .30f + .02f * built, -.36f), 46), .4f);
                if (n == 7) Push(new View(new Vector3(-3.05f, 1.62f, -1.35f), new Vector3(-4.05f, 1.22f, 1.2f), 44), new View(new Vector3(-3.25f, 1.55f, -1.05f), new Vector3(-4.05f, 1.25f, 1.2f), 42), 5);
                if (n == 6) Push(new View(new Vector3(-2.72f, 1.12f, -.36f), new Vector3(-4.12f, .88f, -1.80f), 41), new View(new Vector3(-2.84f, 1.10f, -.46f), new Vector3(-4.14f, .88f, -1.80f), 40), 5);
                if (n == 4) Cut(() => new View(new Vector3(-4.28f, .80f, -.66f), new Vector3(-3.45f, .52f, -.36f), 44), .4f);
                if (n == 3) break;
                string id = "c" + n.ToString("00");
                Talk(id + "a"); After(.06f, () => Talk(id + "b", .8f)); After(.13f, () => Talk(id + "d", .75f));
                luke.lean = new Vector3(-6, 0, 0); After(.25f, () => luke.lean = Vector3.zero);
                yield return OneBlock(n);
            }
            // Three. And everything stops.
            Talk("c03a"); After(.06f, () => Talk("c03b", .8f)); After(.13f, () => Talk("c03d", .75f)); Talk("s03", .7f);
            count0 = (float)clock;
            yield return Wait(.55f);
            light.Remove(film);
            voice.Hold("m_home", 0, .25f);
            for (int i = 0; i < 3; i++) { voice.Play("glitch", .5f, 1 + i * .06f); stream.Show(92 + i % 2 * 3, screenPicture); Talk("s03", .5f - .1f * i); yield return Wait(.26f); }
            yield return Signal();
        }

        /// <summary>One number, one block. The player puts it on, or Lyla gets to it herself.</summary>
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
            yield return Over(.42f, t =>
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
            float rest = Mathf.Max(.75f, 1.30f - (mine.age - .3f));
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
                screenColor = Color.Lerp(new Color(.55f, .40f, 1), new Color(.35f, .85f, 1), Mathf.Clamp01(t - 1));
                screenGlow = .62f + .42f * Mathf.PerlinNoise(t * 9, 3);
            };
            light.Add(film);
            voice.Hold("signal", .7f, .15f);
            luke.Play("m.idle2", .5f);
            foreach (var one in cast.all) { one.Feel("smile", 0); one.Feel("browUp", .5f); one.Feel("wide", .35f); }
            AllWatch(() => Screen0);
            Push(new View(new Vector3(-3.72f, 1.36f, -.15f), Screen0, 40), new View(new Vector3(-3.90f, 1.41f, .28f), Screen0, 36), 5, .8f);
            yield return Wait(2.1f);
            yield return Say("l01", .25f);
            // Their faces, in its light.
            Push(new View(new Vector3(-3.55f, 1.32f, 1.10f), new Vector3(-4.25f, 1.02f, -.35f), 46, 6, paul.Eyes), new View(new Vector3(-3.62f, 1.30f, 1.02f), new Vector3(-4.2f, 1.02f, -.35f), 43, 6, paul.Eyes), 6);
            paul.right.To(new Vector3(-4.06f, .985f, .72f)); paul.right.gripGoal = .3f;
            yield return Wait(.25f);
            Watch(luke, paul);
            yield return Say("p01", .3f);
            Watch(lyla, luke);
            yield return Say("y01", .35f);
            // It lets go all at once.
            voice.Play("screenoff", .8f);
            light.Remove(film);
            voice.Hold("signal", 0, .08f);
            yield return Over(.16f, t => { screenPower = 1 - t; });
            screenPower = 0;
            paul.right.Rest();
            Watch(maria, paul); maria.Play("f.sit2", .3f);
            yield return Wait(.7f);
            Push(new View(new Vector3(-2.15f, 1.35f, .85f), new Vector3(-4.35f, .92f, -.65f), 45), new View(new Vector3(-2.3f, 1.33f, .7f), new Vector3(-4.35f, .92f, -.65f), 43), 7);
            yield return Say("m01", .25f);
            Watch(paul, maria);
            yield return Say("m02", .2f);
            yield return Say("p02", .35f);
            // One low note, from nowhere in particular.
            voice.Hold("longnote", .55f, .8f);
            yield return Wait(.55f);
            foreach (var one in cast.all) one.Feel("browUp", .8f);
            AllWatch(() => new Vector3(-.4f, 1.5f, .1f));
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
            Action streak = () =>
            {
                look.Lamp("flash", new Vector3(.8f, 2.0f, .2f), new Color(.65f, .88f, 1), 9 * flash, 12);
            };
            light.Add(streak);
            yield return Over(.95f, t =>
            {
                var at = Vector3.Lerp(a, b, t * t);
                flash = Mathf.Pow(t, 3);
                fx.Line(at, at + (a - b).normalized * 5, .16f, new Color(1.4f, 1.9f, 2.4f, 0)); fx.Glow(at, .8f, new Color(.9f, 1.4f, 1.8f, 0));
            });
            voice.Play("whump", 1); voice.Play("fence", .6f);
            voice.Hold("longnote", 0, .5f);
            shake = 1;
            Outside(true);
            Topple();
            foreach (var one in cast.all) { one.Feel("wide", .9f); one.lean = new Vector3(-7, 0, 0); }
            yield return Over(.5f, t => { flash = 1 - t; float dip = .55f + .45f * Mathf.Abs(Mathf.Sin(t * 19)); Lamps(Mathf.Lerp(dip, 1, t * t)); });
            light.Remove(streak); look.Out("flash");
            Lamps(1);
            foreach (var one in cast.all) one.lean = Vector3.zero;
            yield return Wait(.35f);
            Cut(new Vector3(-4.42f, .52f, -.88f), new Vector3(-3.50f, .24f, -.34f), 48, 0);
            Watch(luna, () => Tower); Watch(lyla, () => Tower);
            yield return Wait(.85f);
            Watch(luna, maria);
            Push(new View(new Vector3(-2.84f, 1.12f, -.42f), new Vector3(-4.10f, .92f, -1.78f), 39, 5), new View(new Vector3(-2.92f, 1.11f, -.50f), new Vector3(-4.10f, .92f, -1.78f), 37, 5), 3);
            yield return Say("u01", .4f);
            Watch(luke, () => new Vector3(1, 1.2f, .4f));
            luke.Play("m.excited", .3f); luke.Feel("smile", .5f);
            Push(new View(new Vector3(-1.45f, 1.30f, -.75f), new Vector3(-3.65f, .98f, .05f), 40), new View(new Vector3(-1.5f, 1.28f, -.65f), new Vector3(-3.65f, .98f, .05f), 38), 4);
            Turn(luke, new Vector3(-.5f, 0, 0), .4f);
            yield return Say("l02", .3f);
            AllWatch(maria);
            Push(new View(new Vector3(-2.88f, 1.20f, -.48f), new Vector3(-4.30f, .98f, -1.76f), 38), new View(new Vector3(-2.98f, 1.19f, -.56f), new Vector3(-4.30f, .99f, -1.76f), 36), 5);
            maria.Feel("browUp", .3f); maria.Feel("smile", .25f);
            maria.Gesture("f.talk", .5f);
            yield return Say("m03", .1f);
            maria.EndGesture();
            yield return Fading(1, .35f);
        }

        /// <summary>The tower comes down the way a real one would.</summary>
        private void Topple()
        {
            Physics.simulationMode = SimulationMode.Script;
            for (int i = 0; i < built; i++)
            {
                var hit = cubes[i].gameObject.AddComponent<BoxCollider>(); hit.size = Vector3.one * Cube;
                var body = cubes[i].gameObject.AddComponent<Rigidbody>(); body.mass = .06f;
                body.linearVelocity = new Vector3(-.10f - .13f * i, .25f, .05f * i) * (.6f + .1f * i); body.angularVelocity = fx.Scatter() * 5;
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
            }
        }
    }
}
