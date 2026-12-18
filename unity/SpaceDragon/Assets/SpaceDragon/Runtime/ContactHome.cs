using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Presentation dressing for the committed and regenerated First Contact scenes.
    /// All additions are visual. The original room, fence, furniture and trigger colliders
    /// remain authoritative. Each independently cut wall costs a single opaque draw.
    /// </summary>
    internal sealed class ContactHome : MonoBehaviour
    {
        private Camera viewer;
        private Material palette;
        private readonly List<Object> owned = new List<Object>();
        private Renderer display;
        private Material previousDisplay, instrument;
        private Texture2D signalTexture, mapTexture;
        private bool showingMap;
        private readonly List<Renderer> pickets = new List<Renderer>();
        private GameObject shelves, stairs, side, patioDoor, awning, ceiling;
        private Color oldSky;

        public static ContactHome Install(Transform owner, Camera camera)
        {
            if (owner == null || camera == null || owner.Find("Home.Detail") != null) return null;
            Transform environment = null;
            foreach (var root in owner.gameObject.scene.GetRootGameObjects())
                if (root.name == "FirstContact.Environment") { environment = root.transform; break; }
            if (environment == null) return null;
            var keyboard = environment.Find("computer.keyboard");
            var screen = environment.Find("computer.signal-screen");
            if (keyboard == null || screen == null) return null;
            var home = new GameObject("Home.Detail").AddComponent<ContactHome>();
            home.transform.SetParent(owner, true);
            home.viewer = camera;
            home.oldSky = camera.backgroundColor;
            if (camera.clearFlags == CameraClearFlags.SolidColor)
                camera.backgroundColor = new Color(.066f, .121f, .212f);
            home.Build(environment, keyboard.GetComponent<Renderer>().sharedMaterial, screen.GetComponent<Renderer>());
            home.LateUpdate();
            return home;
        }

        // Sample a small point-filtered palette with URP/Lit. This keeps all the trim, books,
        // upholstery and plants batched without custom shaders or per-object materials.
        private enum Paint { Plaster, Linen, Walnut, Steel, Gold, Blue, Terracotta, Fern, Leaf, Turquoise, Rose, Ink, Sand, Sky, Pool, Bark }
        private const int Count = 16;
        private sealed class Batch
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> indices = new List<int>();

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Paint color)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                var swatch = new Vector2(((int)color + .5f) / Count, .5f);
                for (int i = 0; i < 4; i++) uv.Add(swatch);
                indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
                indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
            }

            public void Box(Paint color, float x, float y, float z, float width, float height, float depth, float tilt = 0, float yaw = 0)
            {
                var mid = new Vector3(x, y, z);
                var rotation = Quaternion.Euler(0, yaw, tilt);
                Vector3 u = rotation * Vector3.right * (width / 2), v = rotation * Vector3.up * (height / 2),
                    w = rotation * Vector3.forward * (depth / 2);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var a = mid + u * sign;
                    Face(a - v - w * sign, a + v - w * sign, a + v + w * sign, a - v + w * sign, color);
                    var b = mid + v * sign;
                    Face(b - w - u * sign, b + w - u * sign, b + w + u * sign, b - w + u * sign, color);
                    var c = mid + w * sign;
                    Face(c - u - v * sign, c + u - v * sign, c + u + v * sign, c - u + v * sign, color);
                }
            }

            public void Palm(float x, float z, float h, float turn)
            {
                // Segmented bent trunk, then three curved sections per feather.
                float lean = .12f * h;
                for (int i = 0; i < 14; i++)
                {
                    float t = (i + .5f) / 14;
                    Box(i % 3 == 0 ? Paint.Walnut : Paint.Bark, x + t * t * lean, t * h, z,
                        .35f - .17f * t, h / 14 + .05f, .35f - .17f * t, -14 * t);
                }
                for (int i = 0; i < 15; i++)
                {
                    float angle = turn + i * 137.5f, radians = angle * Mathf.Deg2Rad;
                    float lift = .56f + (i % 4) * .24f, length = 2.3f + (i % 5) * .29f;
                    Vector3 Point(float t) => new Vector3(x + lean + length * t * Mathf.Cos(radians),
                        h + lift * Mathf.Sin(t * Mathf.PI) - 1.34f * t * t, z + length * t * Mathf.Sin(radians));
                    var side = new Vector3(-Mathf.Sin(radians), 0, Mathf.Cos(radians));
                    for (int j = 0; j < 6; j++)
                    {
                        float u = j / 6f, v = (j + 1) / 6f;
                        var a = Point(u); var b = Point(v);
                        var outer = a + side * (.42f * Mathf.Sin(.12f + u * 3.02f));
                        var tip = b + side * (.42f * Mathf.Sin(.12f + v * 3.02f));
                        var color = i % 3 == 0 ? Paint.Leaf : Paint.Fern;
                        Face(a, b, tip, outer, color);
                        Face(outer, tip, b, a, color);
                        Face(a, b, b + (b - tip), a + (a - outer), color);
                        Face(a + (a - outer), b + (b - tip), b, a, color);
                    }
                }
            }

            public GameObject Finish(ContactHome owner, string name)
            {
                var mesh = new Mesh { name = name };
                owner.owned.Add(mesh);
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0); mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                var piece = new GameObject(name);
                piece.transform.SetParent(owner.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterial = owner.palette;
                return piece;
            }
        }

        private void Build(Transform environment, Material source, Renderer monitor)
        {
            var colors = new[] { "adaea6","f3ebd7","75462c","262932","d69a59","375469","be6f49","274938",
                "537348","4a8583","814563","152b40","ceb698","91bfc6","329caa","746453" };
            var strip = new Texture2D(Count, 1, TextureFormat.RGBA32, false) { name = "Home swatches", filterMode = FilterMode.Point };
            owned.Add(strip);
            for (int i = 0; i < Count; i++)
            {
                ColorUtility.TryParseHtmlString("#" + colors[i], out var color);
                strip.SetPixel(i, 0, color);
            }
            strip.Apply(false, true);
            palette = new Material(source) { name = "Home painted details" };
            owned.Add(palette);
            palette.SetTexture("_BaseMap", strip); palette.SetColor("_BaseColor", Color.white);
            palette.SetFloat("_Metallic", 0); palette.SetFloat("_Smoothness", .26f);
            SetDisplay(monitor);

            var room = new Batch();
            room.Box(Paint.Blue, -4, .084f, -.39f, 3.53f, .007f, 1.59f);
            foreach (int sign in new[] { -1, 1 })
            {
                room.Box(Paint.Gold, -4, .089f, -.39f + sign * .71f, 3.375f, .007f, .018f);
                room.Box(Paint.Gold, -4 + sign * 1.68f, .089f, -.39f, .018f, .007f, 1.42f);
                float x = -4 + sign;
                room.Box(Paint.Blue, x, .55f, 1, .55f, .94f, 1.013f);
                for (int i = 0; i < 4; i++)
                {
                    room.Box(Paint.Steel, x, .20f + i * .219f, .48f, .49f, .012f, .03f);
                    room.Box(Paint.Gold, x, .33f + i * .219f, .478f, .18f, .017f, .048f);
                }
            }
            for (int i = 0; i < 6; i++)
                room.Box(i % 2 == 0 ? Paint.Gold : Paint.Terracotta, -5.31f + i * .525f, .089f, -.39f, .28f, .006f, .28f, 0, 45);
            for (int i = 0; i < 13; i++) for (int j = 0; j < 4; j++)
                room.Box(Paint.Plaster, -4.42f + i * .07f, 1.266f, .596f + j * .07f, .06f, .012f, .056f);
            room.Box(Paint.Walnut, -4.914f, 1.191f, .785f, .164f, .003f, .154f);
            room.Box(Paint.Terracotta, -4.92f, 1.277f, .775f, .135f, .17f, .135f);
            room.Box(Paint.Walnut, -4.92f, 1.363f, .775f, .116f, .004f, .116f);
            room.Box(Paint.Terracotta, -5.031f, 1.28f, .775f, .019f, .109f, .031f);
            room.Box(Paint.Terracotta, -5.008f, 1.327f, .775f, .057f, .019f, .031f);
            room.Box(Paint.Terracotta, -5.008f, 1.228f, .775f, .057f, .019f, .031f);
            room.Box(Paint.Walnut, -3.027f, 1.191f, 1.031f, .245f, .006f, .239f);
            room.Box(Paint.Linen, -3.03f, 1.305f, 1.025f, .215f, .233f, .215f);
            for (int i = -3; i <= 3; i++) room.Box(i % 2 == 0 ? Paint.Leaf : Paint.Fern,
                -3.03f + i * .048f, 1.548f, 1.04f + (i % 3) * .022f, .054f, .41f, .045f, -i * 14);
            room.Box(Paint.Rose, -5.33f, .971f, -1.74f, .40f, .415f, .176f, 13);
            room.Box(Paint.Turquoise, -3.75f, .858f, -1.76f, .405f, .41f, .165f, -11);
            room.Finish(this, "Workstation and lounge");

            var overhead = new Batch();
            overhead.Box(Paint.Sand, -4, 2.642f, 0, 7.1f, .11f, 6.13f);
            foreach (int sign in new[] { -1, 1 })
                overhead.Box(Paint.Linen, -4, 2.548f, sign * 2.867f, 6.904f, .098f, .099f);
            ceiling = overhead.Finish(this, "Room ceiling");
            var north = new Batch();
            north.Box(Paint.Plaster, -4, 1.62f, 3, 7, 1.94f, .2f);
            north.Box(Paint.Linen, -4, 1.54f, 2.815f, 2.3f, 1.80f, .06f);
            north.Box(Paint.Ink, -4, 1.54f, 2.764f, 2.13f, 1.664f, .047f);
            for (int i = 0; i < 17; i++) north.Box(Paint.Plaster, -4, .76f + i * .097f, 2.715f, 2.1f, .081f, .03f);
            var bindings = new[] { Paint.Gold, Paint.Terracotta, Paint.Turquoise, Paint.Rose, Paint.Linen };
            foreach (var x in new[] { -6.05f, -1.95f })
            {
                north.Box(Paint.Steel, x, 1.30f, 2.861f, 1.38f, 2.31f, .06f);
                north.Box(Paint.Linen, x, .48f, 2.745f, 1.39f, .80f, .23f);
                foreach (var shift in new[] { -.68f, .68f })
                    north.Box(Paint.Linen, x + shift, 1.27f, 2.757f, .064f, 2.356f, .221f);
                for (int i = 0; i < 4; i++) north.Box(Paint.Linen, x, .89f + i * .51f, 2.735f, 1.324f, .052f, .245f);
                for (int i = 0; i < 3; i++) for (int b = 0; b < 7; b++)
                {
                    float h = .2f + ((i * 7 + b * 3) % 9) * .024f;
                    north.Box(bindings[(i + b) % bindings.Length], x + (i == 1 ? .09f : -.56f) + b * .077f,
                        .917f + i * .51f + h * .5f, 2.711f, .071f, h, .17f);
                }
            }
            shelves = north.Finish(this, "Built-in shelves");
            var south = new Batch();
            south.Box(Paint.Plaster, -4, 1.62f, -3, 7, 1.94f, .2f);
            for (int i = 0; i < 13; i++)
            {
                float h = .737f + i * .114f, x = -6.5f + i * .292f;
                south.Box(Paint.Sand, x, h / 2 + .08f, -2.705f, .292f, h, .32f);
                south.Box(Paint.Walnut, x, h + .08f, -2.706f, .297f, .047f, .382f);
                foreach (float shift in new[] { -.07f, .07f })
                {
                    float rail = Mathf.Min(.762f + shift * .39f, 2.51f - h);
                    south.Box(Paint.Steel, x + shift, .08f + h + rail / 2, -2.54f, .023f, rail, .023f);
                }
            }
            south.Box(Paint.Walnut, -5.34f, 2.035f, -2.54f, 2.82f, .073f, .093f, 21.32f);
            south.Box(Paint.Walnut, -1.79f, 1.58f, -2.764f, 1.52f, 1.12f, .085f);
            south.Box(Paint.Linen, -1.79f, 1.58f, -2.7f, 1.455f, 1.046f, .046f);
            south.Box(Paint.Blue, -1.79f, 1.58f, -2.655f, 1.333f, .905f, .041f);
            for (int i = 0; i < 9; i++)
                south.Box(i % 3 == 0 ? Paint.Gold : Paint.Turquoise, -1.79f, 1.158f + .046f * i, -2.620f, 1.322f, .038f, .013f);
            stairs = south.Finish(this, "Stair and framed sunset");
            var west = new Batch();
            west.Box(Paint.Plaster, -7.5f, 1.62f, 0, .2f, 1.94f, 6);
            for (int i = 0; i < 3; i++)
            {
                float z = -1.2f + 1.2f * i;
                west.Box(Paint.Walnut, -7.35f, 1.51f, z, .06f, 1.25f, .89f);
                west.Box(Paint.Linen, -7.31f, 1.51f, z, .025f, 1.175f, .806f);
                west.Box(bindings[i], -7.29f, 1.51f, z, .02f, .938f, .63f);
            }
            side = west.Finish(this, "Gallery");
            var east = new Batch();
            var cover = new Batch();
            foreach (int sign in new[] { -1, 1 })
            {
                east.Box(Paint.Plaster, -.5f, 2.293f, 2 * sign, .2f, .59f, 2);
                east.Box(Paint.Plaster, -.5f, 1.355f, sign * 1.137f, .199f, 1.41f, .21f);
                east.Box(Paint.Plaster, -.5f, 1.355f, sign * 2.865f, .199f, 1.41f, .27f);
                east.Box(Paint.Linen, -.5f, .674f, sign * 1.971f, .258f, .095f, 1.58f);
                east.Box(Paint.Linen, -.5f, 1.377f, sign * 1.971f, .239f, 1.354f, .046f);
                for (int i = 0; i < 11; i++) east.Box(Paint.Sand, -.5f, 2.386f - i * .047f, 1.969f * sign, .264f, .031f, 1.503f);
                east.Box(Paint.Linen, -.29f, 1.3f, 2.467f * sign, .183f, 2.8f, .176f);
                cover.Box(Paint.Walnut, .254f, 2.669f, 2.467f * sign, 1.1f, .11f, .1f);
            }
            patioDoor = east.Finish(this, "Door and shades");
            cover.Box(Paint.Linen, .191f, 2.786f, 0, 1.243f, .097f, 5.43f);
            cover.Box(Paint.Steel, .247f, 2.633f, 0, .149f, .213f, .149f);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f;
                cover.Box(Paint.Walnut, .247f + .27f * Mathf.Cos(angle * Mathf.Deg2Rad), 2.55f,
                    .27f * Mathf.Sin(angle * Mathf.Deg2Rad), .44f, .027f, .115f, 0, -angle);
            }
            awning = cover.Finish(this, "Covered patio");
            var yard = new Batch();
            yard.Palm(11.8f, -3.8f, 7.5f, 60); yard.Palm(12.3f, 4.2f, 8.35f, 0);
            yard.Palm(7.9f, -9.75f, 6.8f, 18); yard.Palm(4.3f, 10.25f, 6.79f, 34);
            // The pool cover is outside the fenced landing area. Keep original fence colliders.
            foreach (Transform part in environment)
            {
                if (!part.name.StartsWith("fence.") || Mathf.Abs(part.position.z + 5.2f) > .01f) continue;
                var face = part.GetComponent<Renderer>();
                if (face == null || !face.enabled) continue;
                face.enabled = false; pickets.Add(face);
            }
            for (int i = 0; i < 11; i++) yard.Box(Paint.Steel, -.5f + 1.05f * i, .63f, -5.2f, .044f, 1.46f, .044f);
            for (int i = 0; i < 15; i++) yard.Box(Paint.Ink, 4.75f, -.052f + i * .097f, -5.2f, 10.5f, .009f, .012f);
            yard.Box(Paint.Steel, 4.75f, 1.33f, -5.2f, 10.55f, .048f, .046f);
            yard.Box(Paint.Sand, 4.1f, -.09f, -7.45f, 8.1f, .08f, 4.11f);
            for (int i = 0; i < 37; i++)
            {
                float u = (i - 18) / 18.5f;
                float d = 2f + 1.28f * Mathf.Sqrt(1 - u * u);
                yard.Box(i % 3 == 0 ? Paint.Turquoise : Paint.Pool, 4.07f + (i - 18) * .187f, -.035f, -7.46f, .18f, .026f, d);
            }
            // Terrace lights use the existing URP practical lamp, with no extra real-time lights.
            var bulbs = new Batch();
            for (int i = 0; i <= 2; i++)
                yard.Box(Paint.Steel, .12f + i * 4.79f, 1.53f, 5.13f, .064f, .56f, .064f);
            for (int span = 0; span < 2; span++)
            {
                float Height(float t) => 1.78f - .27f * Mathf.Sin(t * Mathf.PI);
                for (int i = 0; i < 12; i++)
                {
                    float a = i / 12f, b = (i + 1) / 12f;
                    float x = .12f + (span + (a + b) / 2) * 4.79f;
                    float slope = Mathf.Atan2(Height(b) - Height(a), 4.79f / 12f) * Mathf.Rad2Deg;
                    yard.Box(Paint.Steel, x, (Height(a) + Height(b)) / 2, 5.13f, .408f, .018f, .018f, slope);
                    if (i % 2 == 0) bulbs.Box(Paint.Linen, x, Height(a) - .064f, 5.13f, .078f, .115f, .078f);
                }
            }
            var festoon = bulbs.Finish(this, "Patio lights");
            var lamp = environment.Find("home.practical-lamp");
            if (lamp != null) festoon.GetComponent<Renderer>().sharedMaterial = lamp.GetComponent<Renderer>().sharedMaterial;
            yard.Finish(this, "Pool cover and palm silhouettes");
        }

        private void SetDisplay(Renderer monitor)
        {
            display = monitor;
            previousDisplay = monitor.sharedMaterial;
            var texture = new Texture2D(384, 216, TextureFormat.RGBA32, true) { name = "SOS trace" };
            owned.Add(texture);
            var pixels = new Color32[384 * 216];
            for (int y = 0; y < 216; y++)
                for (int x = 0; x < 384; x++)
                {
                    float u = x - 192, v = y - 108, r = Mathf.Sqrt(u * u + v * v);
                    float wave = Mathf.Sin(u * .225f) * (3 + 53 * Mathf.Exp(-u * u / 529f));
                    var color = x % 18 == 0 || y % 18 == 0 ? new Color32(16, 45, 62, 255) : new Color32(4, 20, 39, 255);
                    if (r > 31 && r < 99 && r % 16 < 1.2f) color = new Color32(42, 121, 143, 255);
                    if (Mathf.Abs(v - wave) < 2) color = new Color32(136, 241, 255, 255);
                    pixels[y * 384 + x] = color;
                }
            texture.SetPixels32(pixels); texture.Apply(true, true);
            var signal = new Material(previousDisplay) { name = "Home signal" };
            owned.Add(signal);
            signal.SetTexture("_BaseMap", texture);
            signal.SetTexture("_EmissionMap", texture);
            signal.SetColor("_EmissionColor", new Color(.67f, 1.26f, 1.59f));
            monitor.sharedMaterial = signal;
            instrument = signal;
            signalTexture = texture;
        }

        public void SetMapActive(bool active)
        {
            if (showingMap == active) return;
            if (active && mapTexture == null)
            {
                mapTexture = new Texture2D(384, 216, TextureFormat.RGBA32, true) { name = "Town map" };
                owned.Add(mapTexture);
                var ink = new Color32(10, 47, 59, 255);
                var water = new Color32(8, 82, 125, 255);
                var road = new Color32(62, 125, 134, 255);
                var signal = new Color32(145, 245, 252, 255);
                var pin = new Color32(255, 195, 78, 255);
                var pixels = new Color32[384 * 216];
                var stops = new[] { new Vector2(73, 46), new Vector2(131, 103), new Vector2(198, 103),
                    new Vector2(259, 161), new Vector2(305, 161) };
                for (int y = 0; y < 216; y++)
                    for (int x = 0; x < 384; x++)
                    {
                        var p = new Vector2(x, y);
                        var color = x > 321 + 17 * Mathf.Sin(y * .065f) ? water :
                            (x + y / 7) % 39 < 3 || (y + x / 11) % 25 < 2 ? road : ink;
                        for (int i = 0; i < stops.Length; i++)
                        {
                            var v = p - stops[i];
                            if (i < stops.Length - 1)
                            {
                                var segment = stops[i + 1] - stops[i];
                                var t = Mathf.Clamp01(Vector2.Dot(v, segment) / segment.sqrMagnitude);
                                if ((v - t * segment).sqrMagnitude < 5f) color = signal;
                            }
                            if (v.sqrMagnitude < 68f || v.sqrMagnitude > 128f && v.sqrMagnitude < 188f)
                                color = i == 0 || i == stops.Length - 1 ? pin : signal;
                        }
                        pixels[y * 384 + x] = color;
                    }
                mapTexture.SetPixels32(pixels); mapTexture.Apply(true, true);
            }
            showingMap = active;
            Texture2D layer = active ? mapTexture : signalTexture;
            instrument.SetTexture("_BaseMap", layer);
            instrument.SetTexture("_EmissionMap", layer);
        }

        private void LateUpdate()
        {
            if (viewer == null || ceiling == null) return;
            Vector3 eye = viewer.transform.position;
            ceiling.SetActive(eye.y < 2.48f);
            shelves.SetActive(eye.z < 2.42f);
            stairs.SetActive(eye.z > -2.43f);
            side.SetActive(eye.x > -7.24f);
            patioDoor.SetActive(eye.x < -.81f || eye.x > -.16f);
            awning.SetActive(eye.x > 1.2f || eye.y < 2.3f);
        }

        private void OnDestroy()
        {
            if (viewer != null) viewer.backgroundColor = oldSky;
            if (display != null) display.sharedMaterial = previousDisplay;
            foreach (var picket in pickets) if (picket != null) picket.enabled = true;
            foreach (var item in owned) Destroy(item);
        }
    }
}
