using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Presentation dressing for the committed and regenerated First Contact scenes.
    /// All additions are visual. The original room, fence, furniture and trigger colliders
    /// remain authoritative. Each wall can still be cut with its trim and surface maps.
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
            // A minimal physics fixture may not contain the dressed scene.
            foreach (var part in new[] { keyboard, screen, environment.Find("home.floor"),
                environment.Find("home.back-wall"), environment.Find("home.practical-lamp") })
                if (part == null || !part.TryGetComponent<Renderer>(out var renderer) || renderer.sharedMaterial == null) return null;
            var home = new GameObject("Home.Detail").AddComponent<ContactHome>();
            home.transform.SetParent(owner, true);
            home.viewer = camera;
            home.oldSky = camera.backgroundColor;
            if (camera.clearFlags == CameraClearFlags.SolidColor)
                camera.backgroundColor = new Color(.066f, .121f, .212f);
            home.PrepareSurfaces(environment);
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
            private readonly List<int> plaster = new List<int>();
            private readonly List<int> oak = new List<int>();

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Paint color)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                // The existing 1.83 m oak and 2 m plaster scans are world scaled.
                // Rotate the grain onto the long side of horizontal boards.
                var tris = color == Paint.Plaster ? plaster : color == Paint.Walnut ? oak : indices;
                if (tris == indices)
                {
                    var swatch = new Vector2(((int)color + .5f) / Count, .5f);
                    for (int i = 0; i < 4; i++) uv.Add(swatch);
                }
                else
                {
                    float repeat = tris == oak ? 1.83f : 2f;
                    var u = (b - a).normalized;
                    var v = (d - a).normalized;
                    if (tris == oak && (b - a).sqrMagnitude < (d - a).sqrMagnitude) (u, v) = (v, u);
                    Vector2 Project(Vector3 pt) => new Vector2(Vector3.Dot(pt, u), Vector3.Dot(pt, v)) / repeat;
                    uv.Add(Project(a)); uv.Add(Project(b)); uv.Add(Project(c)); uv.Add(Project(d));
                }
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                if (a != d)
                {
                    tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
                }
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

            // Low hipped roof. One continuous slope per run, a dark lip on each
            // course and a short ridge. Cut it with the ceiling for high cameras.
            public void Roof()
            {
                Box(Paint.Linen, -3.57f, 2.766f, 0, 8.65f, .137f, 6.82f);
                for (int row = 0; row < 12; row++)
                {
                    // A clockwise loop viewed from above gives outward-facing
                    // faces for both the slope and the exposed tile edge.
                    Vector3 Corner(int n, int level) =>
                        new Vector3(-3.57f + (n < 2 ? -1 : 1) * (4.354f - level * .283f),
                            2.838f + level * .083f,
                            (n == 1 || n == 2 ? 1 : -1) * (3.432f - level * .283f));
                    for (int edge = 0; edge < 4; edge++)
                    {
                        int next = (edge + 1) % 4;
                        var a = Corner(edge, row);
                        var b = Corner(next, row);
                        var lip = Vector3.up * .021f;
                        Face(a, b, b + lip, a + lip, Paint.Bark);
                        Face(a + lip, b + lip, Corner(next, row + 1), Corner(edge, row + 1), Paint.Terracotta);
                    }
                }
                Box(Paint.Bark, -3.57f, 3.845f, 0, 1.98f, .081f, .176f);
            }

            public void Round(Paint color, Vector3 center, float bottom, float top, float height, int sides = 20)
            {
                var low = center - Vector3.up * (height / 2);
                var high = center + Vector3.up * (height / 2);
                Vector3 Ray(int n) => Quaternion.AngleAxis(360f * n / sides, Vector3.up) * Vector3.forward;
                for (int i = 0; i < sides; i++)
                {
                    var a = Ray(i);
                    var b = Ray(i + 1);
                    Face(low + a * bottom, low + b * bottom, high + b * top, high + a * top, color);
                    Face(high, high + a * top, high + b * top, high, color);
                    Face(low, low + b * bottom, low + a * bottom, low, color);
                }
            }

            // A two-sided tapered blade. The change in direction at the midrib
            // catches the moon on only one side of a frond at a time.
            private void Blade(Vector3 root, Vector3 elbow, Vector3 tip, Vector3 side, Paint color)
            {
                void Skin(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    Face(a, b, c, d, color);
                    Face(d, c, b, a, color);
                }
                Skin(root - side * .35f, root + side * .35f, elbow + side, elbow - side);
                Skin(elbow - side, elbow + side, tip + side * .035f, tip - side * .035f);
            }

            public void Rosette(Vector3 center, float h, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    var spin = Quaternion.AngleAxis(i * 137.5f + center.x * 77, Vector3.up);
                    float t = (i + 1f) / count;
                    var reach = spin * Vector3.forward * ((.09f + .63f * t) * h);
                    Blade(center, center + reach * .48f + Vector3.up * (h * (.63f - .24f * t)),
                        center + reach + Vector3.up * (h * (1 - .84f * t)),
                        spin * Vector3.right * (.071f * h), i % 3 == 0 ? Paint.Leaf : Paint.Fern);
                }
            }

            public void Palm(float x, float z, float h, float turn, int pairs)
            {
                var lean = Quaternion.AngleAxis(turn, Vector3.up) * Vector3.right * (.11f * h);
                Vector3 Trunk(float t) => new Vector3(x, -.14f + t * h, z) + lean * (t * t);
                Vector3 Ring(float t, int i) => Trunk(t) + Quaternion.AngleAxis(36 * i, Vector3.up)
                    * Vector3.forward * (.19f - t * .089f);
                for (int i = 0; i < 22; i++)
                {
                    float a = i / 22f, b = (i + 1) / 22f;
                    for (int k = 0; k < 10; k++)
                        Face(Ring(a, k), Ring(a, k + 1), Ring(b, k + 1), Ring(b, k),
                            i % 4 == 0 ? Paint.Sand : Paint.Bark);
                }
                for (int i = 0; i < 15; i++)
                {
                    var spin = Quaternion.AngleAxis(turn + i * 137.5f, Vector3.up);
                    var outwards = spin * Vector3.forward;
                    var side = spin * Vector3.right;
                    float lift = .61f + i % 4 * .23f;
                    float length = 2.2f + i % 5 * .29f;
                    float drop = .34f + i % 3 * .52f;
                    Vector3 Point(float t) => Trunk(1) + outwards * (length * t)
                        + Vector3.up * (lift * Mathf.Sin(t * Mathf.PI) - drop * t * t);
                    for (int j = 0; j < pairs; j++)
                    {
                        float t = j / (float)pairs;
                        var a = Point(t);
                        var b = Point((j + 1f) / pairs);
                        var half = side * (.032f - t * .023f);
                        Face(a - half, b - half, b + half, a + half, Paint.Fern);
                        Face(a + half, b + half, b - half, a - half, Paint.Fern);
                        float reach = .08f + .43f * Mathf.Sin(.21f + t * 2.93f);
                        foreach (int sign in Sides)
                        {
                            var ray = (side * sign + outwards * .55f) * reach;
                            var basePoint = Vector3.Lerp(a, b, sign < 0 ? .2f : .6f);
                            Blade(basePoint, basePoint + ray * .56f - Vector3.up * (.08f * reach),
                                basePoint + ray - Vector3.up * (.68f * reach), (b - a) * .36f,
                                (j + sign + i) % 4 == 0 ? Paint.Leaf : Paint.Fern);
                        }
                    }
                }
            }

            public GameObject Finish(ContactHome owner, string name)
            {
                var mesh = new Mesh { name = name };
                owner.owned.Add(mesh);
                mesh.SetVertices(vertices); mesh.SetUVs(0, uv);
                // Compact submeshes by surface. Pure swatch geometry stays one draw.
                var materials = new List<Material>();
                if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                void Add(List<int> faces, Material material)
                {
                    if (faces.Count == 0) return;
                    mesh.subMeshCount = materials.Count + 1;
                    mesh.SetTriangles(faces, materials.Count, false);
                    materials.Add(material);
                }
                Add(indices, owner.palette);
                Add(plaster, owner.plaster);
                Add(oak, owner.oak);
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                if (plaster.Count + oak.Count > 0) mesh.RecalculateTangents();
                mesh.UploadMeshData(true);
                var piece = new GameObject(name);
                piece.transform.SetParent(owner.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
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
            BuildSurroundings(environment);
            AddContactShading();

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
                room.Box(Paint.Linen, -4.42f + i * .07f, 1.266f, .596f + j * .07f, .06f, .012f, .056f);
            room.Round(Paint.Bark, new Vector3(-4.914f, 1.193f, .785f), .089f, .089f, .006f);
            room.Round(Paint.Terracotta, new Vector3(-4.92f, 1.277f, .775f), .059f, .071f, .164f);
            room.Round(Paint.Steel, new Vector3(-4.92f, 1.360f, .775f), .064f, .064f, .003f);
            room.Box(Paint.Terracotta, -5.031f, 1.28f, .775f, .019f, .109f, .031f);
            room.Box(Paint.Terracotta, -5.008f, 1.327f, .775f, .057f, .019f, .031f);
            room.Box(Paint.Terracotta, -5.008f, 1.228f, .775f, .057f, .019f, .031f);
            room.Round(Paint.Terracotta, new Vector3(-3.03f, 1.197f, 1.025f), .127f, .134f, .014f);
            room.Round(Paint.Linen, new Vector3(-3.03f, 1.312f, 1.025f), .095f, .127f, .219f);
            room.Round(Paint.Bark, new Vector3(-3.03f, 1.423f, 1.025f), .116f, .116f, .004f);
            room.Rosette(new Vector3(-3.03f, 1.425f, 1.025f), .44f, 16);
            room.Box(Paint.Rose, -5.33f, .971f, -1.74f, .40f, .415f, .176f, 13);
            room.Box(Paint.Turquoise, -3.75f, .858f, -1.76f, .405f, .41f, .165f, -11);
            room.Finish(this, "Workstation and lounge");

            var overhead = new Batch();
            overhead.Box(Paint.Plaster, -4, 2.642f, 0, 7.1f, .11f, 6.13f);
            overhead.Roof();
            foreach (int sign in new[] { -1, 1 })
                overhead.Box(Paint.Linen, -4, 2.548f, sign * 2.867f, 6.904f, .098f, .099f);
            ceiling = overhead.Finish(this, "Room ceiling");
            var north = new Batch();
            north.Box(Paint.Plaster, -4, 1.62f, 3, 7, 1.94f, .2f);
            north.Box(Paint.Linen, -4, 1.54f, 2.815f, 2.3f, 1.80f, .06f);
            north.Box(Paint.Ink, -4, 1.54f, 2.764f, 2.13f, 1.664f, .047f);
            for (int i = 0; i < 17; i++) north.Box(Paint.Linen, -4, .76f + i * .097f, 2.715f, 2.1f, .081f, .03f);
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
            PlantGarden();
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
            foreach (int sign in Sides)
            {
                yard.Box(Paint.Linen, 4.07f, -.04f, -7.46f + sign * 1.62f, 7.18f, .03f, .16f);
                yard.Box(Paint.Linen, 4.07f + sign * 3.51f, -.04f, -7.46f, .16f, .03f, 3.1f);
            }
            var water = new Batch();
            water.Box(Paint.Pool, 4.07f, -.044f, -7.46f, 6.87f, .009f, 3.09f);
            var waterSurface = water.Finish(this, "Pool surface").GetComponent<Renderer>();
            var pool = new Material(source) { name = "Pool enamel" };
            owned.Add(pool);
            pool.SetColor("_BaseColor", new Color(.07f, .34f, .38f));
            pool.SetFloat("_Metallic", .06f);
            pool.SetFloat("_Smoothness", .91f);
            waterSurface.sharedMaterial = pool;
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
                    if (i % 2 == 0)
                    {
                        float y = Height((a + b) * .5f);
                        yard.Round(Paint.Steel, new Vector3(x, y - .027f, 5.13f), .021f, .018f, .06f, 8);
                        bulbs.Round(Paint.Linen, new Vector3(x, y - .088f, 5.13f), .029f, .038f, .066f, 10);
                    }
                }
            }
            var festoon = bulbs.Finish(this, "Patio lights");
            var lamp = environment.Find("home.practical-lamp");
            festoon.GetComponent<Renderer>().sharedMaterial = lamp.GetComponent<Renderer>().sharedMaterial;
            yard.Finish(this, "Pool fence and deck");
        }

        // Only scene-local material variants. No texture copies, global sky replacement,
        // Editor side effects or extra realtime shadow maps.
        private static readonly int[] Sides = { -1, 1 };
        private Material oak, plaster;
        private Skybox cloudCover;
        private CameraClearFlags oldClearFlags;
        private readonly List<(Renderer surface, Material material)> originals = new List<(Renderer, Material)>();
        private readonly List<(Light lamp, Vector3 position, Color color, float power, float range)> originalLights =
            new List<(Light, Vector3, Color, float, float)>();

        private Material Surface(Material template, string label, Color tint, float u = 1, float v = 1)
        {
            var surface = new Material(template) { name = label };
            surface.SetColor("_BaseColor", tint);
            surface.SetTextureScale("_BaseMap", new Vector2(u, v));
            owned.Add(surface);
            return surface;
        }

        private void PrepareSurfaces(Transform environment)
        {
            oldClearFlags = viewer.clearFlags;
            var sky = RenderSettings.skybox;
            if (oldClearFlags == CameraClearFlags.SolidColor && viewer.GetComponent<Skybox>() == null &&
                sky != null && sky.HasProperty("_Tint") && sky.HasProperty("_Exposure"))
            {
                // Use the same local CC0 cloud HDR as the reflection probe. Keep the
                // camera grade separate from the lighting cubemap and the benchmark.
                var blueHour = new Material(sky) { name = "First Contact twilight" };
                owned.Add(blueHour);
                blueHour.SetColor("_Tint", new Color(.31f, .44f, .63f));
                blueHour.SetFloat("_Exposure", .16f);
                cloudCover = viewer.gameObject.AddComponent<Skybox>();
                cloudCover.material = blueHour;
                viewer.clearFlags = CameraClearFlags.Skybox;
            }

            var wood = environment.Find("home.floor").GetComponent<Renderer>().sharedMaterial;
            var stucco = environment.Find("home.back-wall").GetComponent<Renderer>().sharedMaterial;
            oak = Surface(wood, "Cut oak", new Color(.85f, .69f, .57f));
            plaster = Surface(stucco, "Lime plaster", new Color(.8f, .79f, .74f));
            var desktop = Surface(wood, "Waxed oak", new Color(.94f, .79f, .62f), 2.6f / 1.83f, 1.1f / 1.83f);
            var paleWood = Surface(wood, "Weathered cedar", new Color(.71f, .69f, .62f), .39f, .88f);
            foreach (Transform part in environment)
            {
                var face = part.GetComponent<Renderer>();
                if (face == null) continue;
                Material replacement = null;
                if (part.name == "computer.desk") replacement = desktop;
                if (part.name.StartsWith("fence.") && !part.name.StartsWith("fence.rail.")) replacement = paleWood;
                if (replacement == null) continue;
                originals.Add((face, face.sharedMaterial));
                face.sharedMaterial = replacement;
            }
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var lamp = root.GetComponent<Light>();
                if (lamp == null || (root.name != "home.light" && root.name != "arrival.light")) continue;
                originalLights.Add((lamp, lamp.transform.position, lamp.color, lamp.intensity, lamp.range));
                if (root.name == "home.light")
                {
                    // Move the practical below the finished ceiling and limit spill through walls.
                    lamp.transform.position = new Vector3(-3.6f, 2.29f, -1.1f);
                    lamp.intensity = 4.8f;
                    lamp.range = 4.5f;
                    lamp.color = new Color(1f, .79f, .58f);
                }
                else
                {
                    lamp.intensity = 3.8f;
                    lamp.range = 4.9f;
                }
            }
            // Four local lights total, within the generated URP per-object limit.
            AddBounce("Screen spill", new Vector3(-4, 1.73f, .94f), new Color(.38f, .73f, 1), .34f, 1.8f);
            AddBounce("Lanai sconce", new Vector3(.03f, 2.03f, 1.31f), new Color(1, .66f, .39f), 2.1f, 3.85f);
        }

        private void AddBounce(string label, Vector3 at, Color color, float power, float range)
        {
            var bulb = new GameObject(label).AddComponent<Light>();
            bulb.transform.SetParent(transform, false);
            bulb.transform.localPosition = at;
            bulb.type = LightType.Point;
            bulb.color = color;
            bulb.intensity = power;
            bulb.range = range;
            bulb.shadows = LightShadows.None;
        }

        private void RestoreSurfaces()
        {
            if (cloudCover != null) Destroy(cloudCover);
            if (viewer != null) viewer.clearFlags = oldClearFlags;
            foreach (var pair in originals) if (pair.surface != null) pair.surface.sharedMaterial = pair.material;
            foreach (var old in originalLights)
            {
                if (old.lamp == null) continue;
                old.lamp.transform.position = old.position;
                old.lamp.color = old.color;
                old.lamp.intensity = old.power;
                old.lamp.range = old.range;
            }
        }

        private void BuildSurroundings(Transform environment)
        {
            // Physical joints catch grazing light at the sill, between pavers
            // and where the house meets the ground. No new trigger or collider.
            var trim = new Batch();
            foreach (var sign in Sides)
            {
                trim.Box(Paint.Linen, -4, .143f, 2.879f * sign, 6.9f, .124f, .038f);
                trim.Box(Paint.Linen, -.63f, .143f, 1.978f * sign, .048f, .124f, 1.86f);
                trim.Box(Paint.Steel, -.497f + .11f * sign, .112f, 0, .025f, .006f, 1.85f);
            }
            trim.Box(Paint.Linen, -7.38f, .143f, 0, .038f, .124f, 5.77f);
            for (int i = 1; i < 6; i++)
            {
                trim.Box(Paint.Bark, -.5f + i * .5333f, -.029f, 0, .005f, .004f, 3);
                trim.Box(Paint.Bark, 1.1f, -.029f, -1.5f + i * .5f, 3.2f, .004f, .005f);
            }
            for (int i = 0; i < 7; i++)
            {
                trim.Box(Paint.Bark, .06f + i * 1.59f, 1.335f, 5.2f, .145f, .068f, .18f);
                trim.Box(Paint.Bark, 10, 1.335f, -4.8f + i * 1.61f, .18f, .068f, .145f);
            }
            trim.Box(Paint.Linen, 4.77f, 1.308f, 5.2f, 10.31f, .04f, .155f);
            trim.Box(Paint.Linen, 10, 1.308f, 0, .155f, .04f, 10.43f);
            trim.Box(Paint.Steel, -.35f, 2.15f, 1.31f, .122f, .33f, .174f);
            trim.Box(Paint.Steel, -.239f, 2.28f, 1.31f, .211f, .044f, .207f);
            trim.Box(Paint.Steel, -.239f, 2.02f, 1.31f, .211f, .044f, .207f);
            trim.Finish(this, "Skirting, paving and lantern");

            var fixture = new Batch();
            fixture.Round(Paint.Linen, new Vector3(-.214f, 2.15f, 1.31f), .07f, .07f, .22f);
            fixture.Round(Paint.Linen, new Vector3(-3.6f, 2.548f, -1.1f), .28f, .3f, .078f);
            var shade = fixture.Finish(this, "Opal diffusers");
            shade.GetComponent<Renderer>().sharedMaterial = environment.Find("home.practical-lamp").GetComponent<Renderer>().sharedMaterial;
        }

        private void PlantGarden()
        {
            // Two cullable banks with a lower leaf count for the lowest quality tier.
            // Root all plants outside the traversable fence. Never block the scanner.
            bool low = QualitySettings.GetQualityLevel() == 0;
            var random = new System.Random(5287);
            float Unit() => (float)random.NextDouble();
            foreach (int side in Sides)
            {
                var bank = new Batch();
                bank.Palm(12.1f + side * .3f, side * 4.2f, side > 0 ? 8.35f : 7.5f, side * 60, low ? 8 : 16);
                bank.Palm(side > 0 ? 4.3f : 7.9f, side * 9.76f, 6.8f, side * 32, low ? 7 : 12);
                int leaves = low ? 7 : 13;
                for (int i = 0; i < 12; i++)
                {
                    float lateral = side * (i * .74f + Unit() * .29f);
                    var root = new Vector3(11.32f + Unit() * .84f, -.13f, lateral);
                    bank.Rosette(root, 1.58f + Unit() * 1.53f, leaves);
                    float depth = side > 0 ? 6.2f : -10.25f;
                    bank.Rosette(new Vector3(-5.1f + i * .94f, -.12f, depth + side * Unit() * .7f),
                        1.47f + Unit() * 1.34f, leaves);
                }
                bank.Finish(this, side > 0 ? "Cabbage palms and north border" : "Palms beyond the pool");
            }
        }

        // Small static, feathered contact areas under existing objects. The primary
        // directional light supplies cast shadows. This pass has no screen buffers.
        private void AddContactShading()
        {
            var shader = Resources.Load<Shader>("ContactShade");
            if (shader == null || !shader.isSupported) return;
            var vertices = new List<Vector3>();
            var coords = new List<Vector3>();
            var indices = new List<int>();
            void Shade(float x, float y, float z, float radiusX, float radiusZ, float opacity)
            {
                int start = vertices.Count;
                void Corner(float a, float b)
                {
                    vertices.Add(new Vector3(x + radiusX * a, y + .0015f, z + radiusZ * b));
                    coords.Add(new Vector3(a, b, opacity));
                }
                Corner(-1, -1); Corner(-1, 1); Corner(1, 1); Corner(1, -1);
                indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
                indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
            }
            // Desk, keys, coaster, ceramic pot and side cabinets.
            Shade(-4, 1.19f, .7f, .64f, .25f, .69f);
            Shade(-4.92f, 1.19f, .775f, .148f, .155f, .73f);
            Shade(-3.03f, 1.19f, 1.025f, .235f, .238f, .71f);
            Shade(-4, 1.19f, 1.295f, .27f, .23f, .64f);
            Shade(-4, .08f, 1, 1.64f, .92f, .42f);
            foreach (var x in new[] { -5f, -3f }) Shade(x, .08f, 1, .57f, .77f, .84f);
            Shade(-4.6f, .08f, -1.8f, 1.86f, .91f, .87f);
            Shade(3.5f, -.1f, 0, 1.71f, 1.25f, .89f);
            for (int i = 0; i < 5; i++) Shade(1.4f + i * 1.25f, -.1f, -2.7f, .53f, .73f, .74f);
            Shade(4.75f, -.1f, 5.2f, 6.2f, .52f, .54f);
            Shade(10, -.1f, 0, .52f, 6.3f, .54f);

            var mesh = new Mesh { name = "Furnished surfaces" };
            var shade = new Material(shader) { name = "Ground contact" };
            owned.Add(mesh); owned.Add(shade);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, coords);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            var obj = new GameObject("Static contact shading");
            obj.transform.SetParent(transform, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shade;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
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
            ceiling.SetActive(eye.y < 2.48f || eye.x > 1.2f);
            shelves.SetActive(eye.z < 2.42f);
            stairs.SetActive(eye.z > -2.43f);
            side.SetActive(eye.x > -7.24f);
            patioDoor.SetActive(eye.x < -.81f || eye.x > -.16f);
            awning.SetActive(eye.x > 1.2f || eye.y < 2.3f);
        }

        private void OnDestroy()
        {
            RestoreSurfaces();
            if (viewer != null) viewer.backgroundColor = oldSky;
            if (display != null) display.sharedMaterial = previousDisplay;
            foreach (var picket in pickets) if (picket != null) picket.enabled = true;
            foreach (var item in owned) Destroy(item);
        }
    }
}
