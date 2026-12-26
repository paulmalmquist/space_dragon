using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Presentation dressing for the committed and regenerated First Contact scenes.
    /// The original room, fence, furniture and trigger colliders
    /// remain in place except for the west wall, now the way into the kitchen.
    /// </summary>
    [DefaultExecutionOrder(100)] // Evaluate removable walls after the late shoulder/plan eye.
    internal sealed partial class ContactHome : MonoBehaviour
    {
        private Camera viewer;
        private NightShiftModels night;
        private readonly List<NightShiftSlots.Swap> furniture = new List<NightShiftSlots.Swap>();
        private Material palette;
        private readonly List<Object> owned = new List<Object>();
        private Renderer display;
        private Material previousDisplay, instrument;
        private Texture2D signalTexture, mapTexture, launchTexture;
        private Light arrivalLight;
        private const float ArrivalLevel = 3.8f;
        private bool showingLaunch;
        private bool showingMap;
        private readonly List<Renderer> hiddenProxies = new List<Renderer>();
        private GameObject shelves, stairs, side, patioDoor, awning, ceiling;
        private Color oldSky;

        public static ContactHome Install(Transform owner, Camera camera, Transform environment = null, GameObject[] lamps = null)
        {
            if (owner == null || camera == null || owner.Find("Home.Detail") != null) return null;
            if (environment == null)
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
            owner.TryGetComponent(out home.night);
            home.oldSky = camera.backgroundColor;
            if (camera.clearFlags == CameraClearFlags.SolidColor)
                camera.backgroundColor = new Color(.066f, .121f, .212f);
            home.PrepareSurfaces(environment, lamps);
            home.Build(environment, keyboard.GetComponent<Renderer>().sharedMaterial, screen.GetComponent<Renderer>());
            home.LateUpdate();
            return home;
        }

        // Sample a small point-filtered palette with URP/Lit. This keeps all the trim, books,
        // upholstery and plants batched without custom shaders or per-object materials.
        private enum Paint { Plaster, Linen, Walnut, Steel, Gold, Blue, Terracotta, Fern, Leaf, Turquoise, Rose, Ink, Sand, Sky, Pool, Bark, Orange, Plum, Granite, Mist, Scarlet, Onyx, Ivory, Cocoa }
        private const int Count = (int)Paint.Cocoa + 1;
        // Unity's floor surface sits at +8 cm. These match the relative heights
        // of the workstation in the browser study. The floor and body stay put.
        private const float Top = .08f + .87f, MonitorY = .08f + 1.36f;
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

            // Four-sided struts for angled ironwork, the hoop and chair frames.
            public void Beam(Paint color, Vector3 a, Vector3 b, float width)
            {
                var along = (b - a).normalized;
                var normal = Mathf.Abs(along.y) > .94f ? Vector3.right : Vector3.up;
                var u = Vector3.Cross(normal, along).normalized * (.5f * width);
                var v = Vector3.Cross(along, u);
                Face(a - u - v, a - u + v, a + u + v, a + u - v, color);
                Face(b - u - v, b + u - v, b + u + v, b - u + v, color);
                foreach (int sign in Sides)
                {
                    var offset = u * sign;
                    Face(a + offset - v * sign, a + offset + v * sign, b + offset + v * sign, b + offset - v * sign, color);
                    offset = v * sign;
                    Face(a + offset + u * sign, a + offset - u * sign, b + offset - u * sign, b + offset + u * sign, color);
                }
            }

            public void Cushion(Paint color, Vector3 center, Vector3 radii, float tilt = 0)
            {
                var rotation = Quaternion.Euler(0, 0, tilt);
                float Curve(float value) => Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), .44f);
                Vector3 Skin(int j, int i)
                {
                    if (j == 0 || j == 10) return center + rotation * Vector3.up * (j == 0 ? -radii.y : radii.y);
                    float lat = (j - 5) * Mathf.PI / 10, angle = (i % 20) * Mathf.PI / 10;
                    float width = Curve(Mathf.Cos(lat));
                    return center + rotation * Vector3.Scale(radii, new Vector3(width * Curve(Mathf.Sin(angle)),
                        Curve(Mathf.Sin(lat)), width * Curve(Mathf.Cos(angle))));
                }
                for (int j = 0; j < 10; j++)
                    for (int i = 0; i < 20; i++)
                    {
                        var a = Skin(j, i);
                        var b = Skin(j, i + 1);
                        var c = Skin(j + 1, i + 1);
                        var d = Skin(j + 1, i);
                        if (j == 0) Face(a, c, d, a, color);
                        else Face(a, b, c, j == 9 ? a : d, color);
                    }
            }

            // The arced coping follows the same edge as the water. Keep the deck
            // below both so the rounded corners remain solid when seen from above.
            public void Pool(Batch deck)
            {
                var center = new Vector3(4.07f, -.037f, -7.46f);
                const int segments = 64;
                Vector3 Edge(int n, float outset)
                {
                    float t = (n % segments) * Mathf.PI * 2 / segments;
                    float Arc(float p) => Mathf.Sign(p) * Mathf.Pow(Mathf.Abs(p), .70f);
                    float z = Arc(Mathf.Cos(t));
                    return center + new Vector3(Arc(Mathf.Sin(t)) * (3.42f + outset), 0,
                        z * (1.53f + outset) - Mathf.Max(z, 0) * .38f * Mathf.Pow(z, 5));
                }
                for (int i = 0; i < segments; i++)
                {
                    var a = Edge(i, 0);
                    var b = Edge(i + 1, 0);
                    Face(center, a, b, center, Paint.Pool);
                    var lip = Vector3.up * .074f;
                    deck.Face(a, a + lip, b + lip, b, i % 3 == 0 ? Paint.Turquoise : Paint.Blue);
                    deck.Face(a + lip, Edge(i, .148f) + lip, Edge(i + 1, .148f) + lip, b + lip, Paint.Ivory);
                    deck.Face(Edge(i, .148f) - Vector3.up * .022f, Edge(i + 1, .148f) - Vector3.up * .022f,
                        Edge(i + 1, .148f) + lip, Edge(i, .148f) + lip, Paint.Sand);
                }
            }

            public void Bungalow(float x, float z, float width, float height, Paint tint, bool tall)
            {
                const float depth = 6;
                var center = new Vector3(x, height, z);
                Box(tint, x, height * .5f, z, width, height, depth);
                var half = width * .5f;
                var eave = half + .37f;
                Box(Paint.Mist, x, height - .061f, z, eave * 2, .143f, depth + .74f);
                var crest = center + Vector3.up * 1.365f;
                foreach (int sign in Sides)
                {
                    var a = center + new Vector3(-eave * sign, 0, -3.37f * sign);
                    var b = center + new Vector3(eave * sign, 0, -3.37f * sign);
                    var c = center + new Vector3(eave * sign, 0, 3.37f * sign);
                    var ridge = Vector3.right * ((half - 2.9f) * sign);
                    Face(a, crest - ridge, crest + ridge, b, Paint.Cocoa);
                    Face(b, crest + ridge, c, b, Paint.Bark);
                }
                for (int floor = 0; floor < (tall ? 2 : 1); floor++)
                {
                    float y = 1.58f + floor * 2.664f;
                    foreach (int sign in Sides)
                    {
                        // The distant houses face either the western or northern shore.
                        Box(Paint.Ink, x - half, y, z + sign * 1.49f, .098f, 1.216f, 1.59f);
                        Box(Paint.Ink, x + sign * width * .278f, y, z + 3, 2.04f, 1.216f, .098f);
                        if (sign > 0 && floor == 0)
                        {
                            Box(Paint.Gold, x - half - .055f, y, z + 1.49f, .021f, .996f, 1.424f);
                            Box(Paint.Gold, x + width * .278f, y, z + 3.055f, 1.882f, .996f, .021f);
                        }
                    }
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
                // The editor's temporary APV scene still needs the CPU-side mesh.
                mesh.UploadMeshData(Application.isPlaying);
                var piece = new GameObject(name);
                piece.transform.SetParent(owner.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
                return piece;
            }
        }

        // Keep the original mixed draw batches when no replacement is available.
        // Only dedicated children can be hidden. The live LCD, rug, lights, window,
        // navigation and interactable colliders stay in the original hierarchy.
        private Batch Split(string slot, Batch shared) =>
            night != null && night.Has(slot) ? new Batch() : shared;

        private GameObject Dress(string slot, GameObject piece, Vector3 position, float yaw)
        {
            if (night == null) return piece;
            var swap = night.Apply(slot, piece.transform.parent, position, yaw, new[] { piece.GetComponent<MeshRenderer>() });
            if (swap == null) return piece;
            furniture.Add(swap);
            return swap.Model.transform.parent.gameObject;
        }

        private void Build(Transform environment, Material source, Renderer monitor)
        {
            var colors = new[] { "adaea6","f3ebd7","75462c","262932","d69a59","375469","be6f49","274938",
                "537348","4a8583","814563","152b40","ceb698","91bfc6","329caa","746453",
                "e5773c","552642","827f7c","b7b0a5","ca3332","111820","efeadd","593728" };
            var strip = new Texture2D(Count, 1, TextureFormat.RGBA32, false) { name = "Home swatches", filterMode = FilterMode.Point };
            owned.Add(strip);
            for (int i = 0; i < Count; i++)
            {
                ColorUtility.TryParseHtmlString("#" + colors[i], out var color);
                strip.SetPixel(i, 0, color);
            }
            strip.Apply(false, Application.isPlaying);
            palette = new Material(source) { name = "Home painted details" };
            owned.Add(palette);
            palette.SetTexture("_BaseMap", strip); palette.SetColor("_BaseColor", Color.white);
            palette.SetFloat("_Metallic", 0); palette.SetFloat("_Smoothness", .26f);
            // Render detailed replacements while the generated box colliders,
            // including the press-to-use area, remain at their authored positions.
            foreach (Transform part in environment)
                if (part.name.StartsWith("computer.") || part.name.StartsWith("desk.leg.") ||
                    part.name.StartsWith("home.sofa")) HideProxy(part);
            SetDisplay(BuildScreen(monitor.sharedMaterial));
            BuildSurroundings(environment);
            BuildWing(environment);
            AddContactShading();

            var room = new Batch();
            var desk = Split("home.desk", room);
            var sofa = Split("home.sofa", room);
            // The original upright has a collider, so keep it legible from the floor.
            room.Round(Paint.Steel, new Vector3(-3.6f, .111f, -1.1f), .139f, .123f, .046f);
            room.Round(Paint.Gold, new Vector3(-3.6f, .179f, -1.1f), .055f, .034f, .104f);
            desk.Box(Paint.Walnut, -4, Top - .037f, 1, 2.6f, .074f, 1.10f);
            desk.Box(Paint.Onyx, -4, MonitorY, 1.28f, 1.245f, .72f, .065f);
            desk.Box(Paint.Steel, -4, Top + .081f, 1.30f, .089f, .161f, .085f);
            desk.Box(Paint.Steel, -4, Top + .012f, 1.28f, .39f, .024f, .225f);
            desk.Box(Paint.Onyx, -4, Top + .015f, .70f, 1, .03f, .35f);
            room.Box(Paint.Blue, -4, .084f, -.39f, 3.53f, .007f, 1.59f);
            foreach (int sign in new[] { -1, 1 })
            {
                room.Box(Paint.Gold, -4, .089f, -.39f + sign * .71f, 3.375f, .007f, .018f);
                room.Box(Paint.Gold, -4 + sign * 1.68f, .089f, -.39f, .018f, .007f, 1.42f);
                float x = -4 + sign;
                desk.Box(Paint.Blue, x, .48f, 1, .55f, .80f, 1.013f);
                for (int i = 0; i < 4; i++)
                {
                    desk.Box(Paint.Steel, x, .19f + i * .191f, .48f, .49f, .012f, .03f);
                    desk.Box(Paint.Gold, x, .278f + i * .191f, .478f, .18f, .017f, .048f);
                }
            }
            for (int i = 0; i < 6; i++)
                room.Box(i % 2 == 0 ? Paint.Gold : Paint.Terracotta, -5.31f + i * .525f, .089f, -.39f, .28f, .006f, .28f, 0, 45);
            for (int i = 0; i < 13; i++) for (int j = 0; j < 4; j++)
                desk.Box(Paint.Linen, -4.42f + i * .07f, Top + .036f, .596f + j * .07f, .06f, .012f, .056f);
            desk.Round(Paint.Bark, new Vector3(-4.914f, Top + .003f, .785f), .089f, .089f, .006f);
            desk.Round(Paint.Terracotta, new Vector3(-4.92f, Top + .087f, .775f), .059f, .071f, .164f);
            desk.Round(Paint.Steel, new Vector3(-4.92f, Top + .17f, .775f), .064f, .064f, .003f);
            desk.Box(Paint.Terracotta, -5.031f, Top + .09f, .775f, .019f, .109f, .031f);
            desk.Box(Paint.Terracotta, -5.008f, Top + .137f, .775f, .057f, .019f, .031f);
            desk.Box(Paint.Terracotta, -5.008f, Top + .038f, .775f, .057f, .019f, .031f);
            desk.Round(Paint.Terracotta, new Vector3(-3.03f, Top + .007f, 1.025f), .127f, .134f, .014f);
            desk.Round(Paint.Linen, new Vector3(-3.03f, Top + .122f, 1.025f), .095f, .127f, .219f);
            desk.Round(Paint.Bark, new Vector3(-3.03f, Top + .233f, 1.025f), .116f, .116f, .004f);
            desk.Rosette(new Vector3(-3.03f, Top + .235f, 1.025f), .44f, 16);
            // Charcoal sectional with the plum and orange throws from the stair view.
            sofa.Box(Paint.Cocoa, -4.60f, .182f, -1.83f, 2.64f, .19f, .96f);
            sofa.Cushion(Paint.Granite, new Vector3(-4.6f, .412f, -1.82f), new Vector3(1.40f, .19f, .55f));
            for (int i = 0; i < 3; i++)
            {
                float x = -5.412f + .812f * i;
                sofa.Cushion(Paint.Mist, new Vector3(x, .647f, -1.696f), new Vector3(.406f, .101f, .458f));
                sofa.Cushion(Paint.Mist, new Vector3(x, .931f, -2.185f), new Vector3(.41f, .326f, .165f));
            }
            foreach (int sign in Sides)
                sofa.Cushion(Paint.Granite, new Vector3(-4.6f + sign * 1.298f, .741f, -1.81f), new Vector3(.123f, .253f, .535f));
            sofa.Cushion(Paint.Plum, new Vector3(-3.928f, .895f, -1.89f), new Vector3(.226f, .182f, .137f), -12);
            sofa.Cushion(Paint.Orange, new Vector3(-4.198f, .841f, -1.675f), new Vector3(.189f, .116f, .172f), 8);
            room.Finish(this, "Workstation and lounge");
            if (desk != room)
                Dress("home.desk", desk.Finish(this, "home.desk.v0"), new Vector3(-4, .08f, 1), 180);
            if (sofa != room)
                Dress("home.sofa", sofa.Finish(this, "home.sofa.v0"), new Vector3(-4.6f, .087f, -1.804f), 0);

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
            for (int i = 0; i < 8; i++) north.Box(Paint.Ivory, -4, .831f + i * .209f, 2.715f, 2.1f, .159f, .029f);
            var bindings = new[] { Paint.Gold, Paint.Terracotta, Paint.Turquoise, Paint.Rose, Paint.Linen };
            bool separateShelves = night != null && night.Has("home.shelves");
            if (separateShelves) shelves = north.Finish(this, "Built-in shelves");
            foreach (var x in new[] { -6.05f, -1.95f })
            {
                var shelf = separateShelves ? new Batch() : north;
                shelf.Box(Paint.Steel, x, 1.30f, 2.861f, 1.38f, 2.31f, .06f);
                shelf.Box(Paint.Linen, x, .48f, 2.745f, 1.39f, .80f, .23f);
                foreach (var shift in new[] { -.68f, .68f })
                    shelf.Box(Paint.Linen, x + shift, 1.27f, 2.757f, .064f, 2.356f, .221f);
                for (int i = 0; i < 4; i++) shelf.Box(Paint.Linen, x, .89f + i * .51f, 2.735f, 1.324f, .052f, .245f);
                for (int i = 0; i < 3; i++) for (int b = 0; b < 7; b++)
                {
                    float h = .2f + ((i * 7 + b * 3) % 9) * .024f;
                    shelf.Box(bindings[(i + b) % bindings.Length], x + (i == 1 ? .09f : -.56f) + b * .077f,
                        .917f + i * .51f + h * .5f, 2.711f, .071f, h, .17f);
                }
                if (separateShelves)
                {
                    var piece = shelf.Finish(this, "home.shelves.v0");
                    piece.transform.SetParent(shelves.transform, false);
                    Dress("home.shelves", piece, new Vector3(x, .08f, 2.75175f), 180);
                }
            }
            if (!separateShelves) shelves = north.Finish(this, "Built-in shelves");
            var south = new Batch();
            south.Box(Paint.Plaster, -4, 1.62f, -3, 7, 1.94f, .2f);
            BuildStair(south);
            stairs = south.Finish(this, "Stair and rails");
            var west = new Batch();
            // The large black screen faces into the room. Narrow, open console.
            west.Box(Paint.Steel, -7.33f, 1.506f, 0, .115f, 1.058f, 1.837f);
            west.Box(Paint.Onyx, -7.267f, 1.506f, 0, .015f, 1.007f, 1.786f);
            west.Box(Paint.Steel, -7.285f, 2.096f, 0, .079f, .067f, 1.086f);
            foreach (int sign in Sides)
            {
                west.Box(Paint.Cocoa, -7.224f, .421f + sign * .274f, 0, .297f, .043f, 1.52f);
                foreach (int end in Sides)
                    west.Box(Paint.Steel, -7.224f + end * .115f, .38f, .716f * sign, .028f, .60f, .029f);
            }
            west.Box(Paint.Steel, -7.228f, .779f, 0, .22f, .111f, .46f);
            for (int i = 0; i < 3; i++)
                west.Round(bindings[i], new Vector3(-7.202f, .259f, -.214f + i * .213f), .058f, .083f, .176f);
            side = west.Finish(this, "TV and console");
            side.transform.localPosition = new Vector3(0, 0, -.35f);
            side = Dress("home.tv", side, new Vector3(-7.2315f, .08f, -.35f), 90);
            var east = new Batch();
            var cover = new Batch();
            foreach (int sign in new[] { -1, 1 })
            {
                east.Box(Paint.Plaster, -.5f, 2.293f, 2 * sign, .2f, .59f, 2);
                east.Box(Paint.Plaster, -.5f, 1.355f, sign * 1.137f, .199f, 1.41f, .21f);
                east.Box(Paint.Plaster, -.5f, 1.355f, sign * 2.865f, .199f, 1.41f, .27f);
                east.Box(Paint.Linen, -.5f, .674f, sign * 1.971f, .258f, .095f, 1.58f);
                east.Box(Paint.Linen, -.5f, 1.377f, sign * 1.971f, .239f, 1.354f, .046f);
                for (int i = 0; i < 5; i++)
                    east.Box(Paint.Ivory, -.5f, 2.038f - i * .148f, 1.969f * sign, .265f, .103f, 1.503f);
                float z = sign > 0 ? 3.654f : -2.502f;
                east.Box(Paint.Ivory, 1.9f, 1.286f, z, .084f, 2.735f, .084f);
                east.Box(Paint.Mist, 1.9f, -.014f, z, .167f, .126f, .167f);
                cover.Box(Paint.Ivory, .765f, 2.646f, z, 2.408f, .131f, .079f);
            }
            patioDoor = east.Finish(this, "Door and shades");
            cover.Box(Paint.Ivory, .748f, 2.763f, .576f, 2.523f, .105f, 6.497f);
            cover.Box(Paint.Ivory, 1.9f, 2.65f, .576f, .109f, .13f, 6.293f);
            cover.Round(Paint.Steel, new Vector3(.753f, 2.654f, .546f), .107f, .093f, .146f);
            cover.Round(Paint.Ivory, new Vector3(.753f, 2.532f, .546f), .053f, .136f, .109f);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f;
                cover.Box(Paint.Mist, .753f + .347f * Mathf.Cos(angle * Mathf.Deg2Rad), 2.586f,
                    .546f + .347f * Mathf.Sin(angle * Mathf.Deg2Rad), .508f, .024f, .177f, 0, -angle);
            }
            awning = cover.Finish(this, "Covered patio");
            var yard = new Batch();
            PlantGarden();
            // Keep the original horizontal fence colliders and leave a view to the
            // water through both the white slats and the dark pool enclosure.
            foreach (Transform part in environment)
                if (part.name.StartsWith("fence.east.") ||
                    part.name.StartsWith("fence.") && Mathf.Abs(part.position.z + 5.2f) < .01f) HideProxy(part);
            BuildPatio(yard);
            BuildBasket(yard);
            // Raised clay tile seams on the roof above the side yard.
            for (int i = 0; i < 22; i++)
            {
                float x = 5.6f + i * .201f;
                foreach (int side in Sides)
                {
                    var high = new Vector3(x, 4.051f, 7.1f);
                    var low = new Vector3(x, 3.52f, 7.1f + side * 1.68f);
                    yard.Beam(i % 3 == 0 ? Paint.Cocoa : Paint.Terracotta, low, high, .201f);
                    yard.Beam(Paint.Bark, low + new Vector3(.095f, .102f, 0), high + new Vector3(.095f, .102f, 0), .038f);
                }
            }
            yard.Box(Paint.Terracotta, 7.7f, 4.157f, 7.1f, 4.46f, .091f, .154f);
            BuildPoolFence(yard);
            BuildShore(source);
            yard.Box(Paint.Sand, 4.1f, -.092f, -7.45f, 8.99f, .082f, 4.48f);
            var water = new Batch();
            water.Pool(yard);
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

        private void PrepareSurfaces(Transform environment, GameObject[] lamps)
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
            var paleWood = Surface(wood, "Weathered cedar", new Color(.71f, .69f, .62f), .39f, .88f);
            var slab = environment.Find("yard.patio")?.GetComponent<Renderer>();
            var tile = Surface(slab != null && slab.sharedMaterial != null ? slab.sharedMaterial : stucco,
                "Warm stoneware", new Color(.91f, .733f, .546f), 3.5f, 3);
            tile.SetFloat("_Smoothness", .49f);
            foreach (Transform part in environment)
            {
                var face = part.GetComponent<Renderer>();
                if (face == null) continue;
                Material replacement = null;
                if (part.name == "home.floor") replacement = tile;
                if (part.name.StartsWith("fence.") && !part.name.StartsWith("fence.rail.")) replacement = paleWood;
                if (replacement == null) continue;
                originals.Add((face, face.sharedMaterial));
                face.sharedMaterial = replacement;
            }
            foreach (var root in lamps ?? gameObject.scene.GetRootGameObjects())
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
                    arrivalLight = lamp;
                    lamp.intensity = ArrivalLevel;
                    lamp.range = 4.9f;
                }
            }
            // Four yard and lounge lights, within the generated URP per-object limit.
            AddBounce("Screen spill", new Vector3(-4, MonitorY, .94f), new Color(.38f, .73f, 1), .34f, 1.8f);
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
            trim.Box(Paint.Linen, -7.38f, .143f, -1.03f, .038f, .124f, 3.73f);
            for (int i = 1; i < 14; i++)
            {
                trim.Box(Paint.Bark, -7.5f + i * .5f, .0804f, 0, .004f, .0008f, 5.79f);
                if (i < 12) trim.Box(Paint.Bark, -4, .0802f, -3 + i * .5f, 6.8f, .0004f, .004f);
            }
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

        private static void BuildPatio(Batch terrace)
        {
            // Keep the grouped seating well to the side of the two-metre opening.
            terrace.Box(Paint.Sand, .97f, -.072f, 2.651f, 2.77f, .084f, 2.30f);
            terrace.Box(Paint.Sand, .52f, -.072f, -2.051f, 1.73f, .084f, 1.10f);
            const float cx = .825f, cz = 2.683f;
            terrace.Round(Paint.Steel, new Vector3(cx, .431f, cz), .334f, .339f, .047f);
            terrace.Round(Paint.Onyx, new Vector3(cx, .189f, cz), .131f, .10f, .441f);
            terrace.Round(Paint.Turquoise, new Vector3(cx, .55f, cz), .043f, .059f, .195f);
            foreach (int sign in Sides)
            {
                float x = cx + sign * .737f;
                terrace.Box(Paint.Steel, x, .321f, cz, .527f, .138f, .578f);
                terrace.Box(Paint.Onyx, x + .225f * sign, .598f, cz, .048f, .494f, .602f);
                for (int n = 0; n < 7; n++)
                    terrace.Box(Paint.Steel, x + .201f * sign, .442f + n * .06f, cz, .014f, .042f, .574f);
                foreach (int side in Sides)
                {
                    terrace.Box(Paint.Onyx, x, .414f, cz + side * .275f, .508f, .334f, .047f);
                    foreach (int end in Sides)
                        terrace.Box(Paint.Steel, x + end * .214f, .124f, cz + side * .255f, .027f, .309f, .027f);
                }
            }
        }

        private static void BuildBasket(Batch yard)
        {
            var center = new Vector3(7.82f, 1.84f, 4.143f);
            yard.Box(Paint.Onyx, center.x, -.025f, 4.691f, .55f, .15f, .669f);
            yard.Round(Paint.Steel, new Vector3(center.x, 1.16f, 4.596f), .044f, .034f, 2.28f, 10);
            yard.Box(Paint.Steel, center.x, 2.10f, 4.487f, .102f, .113f, .276f);
            foreach (int sign in Sides)
            {
                yard.Box(Paint.Onyx, center.x + .53f * sign, 2.116f, 4.385f, .041f, .754f, .04f);
                yard.Box(Paint.Onyx, center.x, 2.116f + .362f * sign, 4.385f, 1.072f, .038f, .04f);
                yard.Box(Paint.Scarlet, center.x + .23f * sign, 2.002f, 4.359f, .027f, .331f, .025f);
                yard.Box(Paint.Scarlet, center.x, 2.002f + .158f * sign, 4.359f, .486f, .026f, .025f);
            }
            Vector3 Rim(float index, float radius, float drop)
            {
                float angle = Mathf.PI * index / 12;
                return center + new Vector3(radius * Mathf.Cos(angle), -drop, radius * Mathf.Sin(angle));
            }
            for (int i = 0; i < 24; i++)
            {
                yard.Beam(Paint.Scarlet, Rim(i, .217f, 0), Rim(i + 1, .217f, 0), .022f);
                if (i % 2 != 0) continue;
                foreach (int side in Sides)
                {
                    var middle = Rim(i + side, .159f, .189f);
                    yard.Beam(Paint.Ivory, Rim(i, .217f, 0), middle, .006f);
                    yard.Beam(Paint.Ivory, middle, Rim(i, .122f, .337f), .005f);
                }
            }
        }

        private static void BuildPoolFence(Batch deck)
        {
            // Sag each black screen panel a little between the uprights.
            for (int i = 0; i < 11; i++)
            {
                float x = -.5f + 1.05f * i;
                deck.Box(Paint.Onyx, x, .63f, -5.2f, .042f, 1.46f, .042f);
                if (i == 10) break;
                Vector3 TopEdge(float u) => new Vector3(x + 1.05f * u,
                    1.30f - .079f * Mathf.Sin(u * Mathf.PI), -5.2f);
                for (int j = 0; j < 6; j++) deck.Beam(Paint.Onyx, TopEdge(j / 6f), TopEdge((j + 1f) / 6), .023f);
                for (int j = 1; j < 19; j++)
                {
                    var high = TopEdge(j / 19f);
                    deck.Box(Paint.Steel, high.x, (high.y - .10f) / 2, high.z, .007f, high.y + .10f, .007f);
                }
            }
            deck.Box(Paint.Steel, 4.75f, -.064f, -5.2f, 10.55f, .041f, .038f);
            for (int i = 0; i < 21; i++)
                deck.Box(Paint.Onyx, 4.75f, -.025f + i * .061f, -5.2f, 10.5f, .006f, .006f);
            // Shallow white rods on the property line give a clear lake view.
            for (int i = 0; i <= 80; i++)
            {
                float w = i % 16 == 0 ? .074f : .023f;
                deck.Box(Paint.Ivory, 10, .60f, -5.2f + .13f * i, w, 1.40f, w);
                deck.Box(Paint.Ivory, -.4f + .13f * i, .60f, -9.76f, w, 1.40f, w);
            }
            foreach (float h in new[] { .036f, 1.276f })
            {
                deck.Box(Paint.Ivory, 10, h, 0, .06f, .057f, 10.45f);
                deck.Box(Paint.Ivory, 4.8f, h, -9.76f, 10.45f, .057f, .06f);
            }
        }

        private void BuildShore(Material template)
        {
            // Background only. The generated yard ends at x=14 and z=-11.
            var water = new Batch();
            water.Box(Paint.Pool, 13, -.39f, -8, 68, .09f, 66);
            var surface = water.Finish(this, "Water beyond the boundary").GetComponent<Renderer>();
            var lake = Surface(template, "Evening water", new Color(.125f, .226f, .291f));
            lake.SetFloat("_Smoothness", .78f);
            lake.SetFloat("_Metallic", .18f);
            surface.sharedMaterial = lake;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bank = new Batch();
            bank.Box(Paint.Fern, 40, 0, -6, 15, .974f, 60);
            bank.Box(Paint.Fern, 6, 0, -36, 56, .974f, 14);
            for (int i = 0; i < 5; i++)
            {
                var shade = i % 2 == 0 ? Paint.Mist : Paint.Sand;
                bank.Bungalow(38 + i % 2, -23 + i * 10, 8.74f, i == 2 ? 6.23f : 3.54f, shade, i == 2);
                bank.Bungalow(-16 + i * 11, -34 - i % 2, 9.56f, i == 1 ? 6.18f : 3.46f, shade, i == 1);
            }
            var opposite = bank.Finish(this, "Houses across the lake").GetComponent<Renderer>();
            opposite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
                    float hedge = 1.58f + Unit() * 1.53f;
                    bank.Rosette(root, Mathf.Abs(lateral) < 3.2f ? hedge * .17f : hedge, leaves);
                    float depth = side > 0 ? 6.2f : -10.25f;
                    var shrub = new Vector3(-5.1f + i * .94f, -.12f, depth + side * Unit() * .7f);
                    float crown = 1.47f + Unit() * 1.34f;
                    bank.Rosette(shrub, side < 0 && i > 4 ? crown * .18f : crown, leaves);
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
            Shade(-4, Top, .7f, .64f, .25f, .69f);
            Shade(-4.92f, Top, .775f, .148f, .155f, .73f);
            Shade(-3.03f, Top, 1.025f, .235f, .238f, .71f);
            Shade(-4, Top, 1.295f, .27f, .23f, .64f);
            Shade(-4, .08f, 1, 1.64f, .92f, .42f);
            foreach (var x in new[] { -5f, -3f }) Shade(x, .08f, 1, .57f, .77f, .84f);
            Shade(-4.6f, .08f, -1.8f, 1.86f, .91f, .87f);
            Shade(-10.4f, .08f, -1.43f, 1.69f, 1.42f, .61f);
            Shade(-10.51f, .08f, 2.19f, 3.89f, .72f, .83f);
            Shade(-15.41f, .08f, -2.63f, 1.79f, .614f, .72f);
            Shade(-11.09f, ContactHousePlan.Paving, 6, .779f, 3.72f, .84f);
            Shade(-13.72f, ContactHousePlan.Paving, 8.45f, 1.57f, .541f, .74f);
            Shade(.825f, -.03f, 2.68f, 1.33f, .688f, .72f);
            Shade(7.803f, -.1f, 4.674f, .573f, .488f, .74f);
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

        private void HideProxy(Transform part)
        {
            var face = part.GetComponent<Renderer>();
            if (face == null || !face.enabled) return;
            face.enabled = false;
            hiddenProxies.Add(face);
        }

        private Renderer BuildScreen(Material template)
        {
            var panel = new Mesh { name = "Workstation LCD" };
            owned.Add(panel);
            panel.vertices = new[] { new Vector3(-.6f, -.3375f, 0), new Vector3(-.6f, .3375f, 0),
                new Vector3(.6f, .3375f, 0), new Vector3(.6f, -.3375f, 0) };
            panel.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            panel.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            panel.RecalculateNormals();
            panel.RecalculateTangents();
            panel.UploadMeshData(Application.isPlaying);
            var obj = new GameObject("Workstation signal");
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(-4, MonitorY, 1.244f);
            obj.AddComponent<MeshFilter>().sharedMesh = panel;
            var screen = obj.AddComponent<MeshRenderer>();
            screen.sharedMaterial = template;
            return screen;
        }

        private static void BuildStair(Batch stair)
        {
            // A short landing at the top of the visible flight. Keep the spindle
            // details inside the horizontal projection of the handrail.
            for (int i = 0; i < 12; i++)
            {
                float x = -6.56f + i * .266f;
                float h = .249f + Mathf.Min(i, 8) * .163f;
                stair.Box(Paint.Plaster, x, h / 2 + .08f, -2.705f, .266f, h, .32f);
                stair.Box(Paint.Walnut, x, h + .08f, -2.706f, .269f, .047f, .382f);
                foreach (float shift in new[] { -.066f, .066f })
                {
                    var rail = .794f + (i < 8 ? shift * .613f : 0);
                    stair.Box(Paint.Onyx, x + shift, h + .08f + rail / 2, -2.54f, .016f, rail, .016f);
                    if (shift < 0) continue;
                    var c = new Vector3(x + shift, h + .499f, -2.54f);
                    foreach (int sign in Sides)
                    {
                        var mid = c + Vector3.right * .046f * sign;
                        stair.Beam(Paint.Onyx, c - Vector3.up * .08f, mid, .011f);
                        stair.Beam(Paint.Onyx, mid, c + Vector3.up * .08f, .011f);
                    }
                }
            }
            stair.Box(Paint.Walnut, -5.496f, 1.774f, -2.54f, 2.526f, .073f, .093f, 31.50f);
            stair.Box(Paint.Walnut, -5.496f, .871f, -2.532f, 2.655f, .206f, .085f, 31.50f);
            stair.Box(Paint.Walnut, -3.969f, 2.433f, -2.54f, .967f, .076f, .093f);
            stair.Box(Paint.Walnut, -3.969f, 1.539f, -2.532f, .967f, .209f, .085f);
            foreach (float x in new[] { -4.431f, -3.508f })
                stair.Box(Paint.Walnut, x, 2.03f, -2.528f, .085f, .912f, .085f);
        }

        private static void BuildClock(Batch stair)
        {
            var center = new Vector3(-11.04f, 1.716f, -2.846f);
            for (int i = 0; i < 60; i++)
            {
                float angle = i * Mathf.PI / 30;
                var radial = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0);
                stair.Beam(Paint.Cocoa, center + radial * .406f,
                    center + new Vector3(Mathf.Sin(angle + Mathf.PI / 30), Mathf.Cos(angle + Mathf.PI / 30), 0) * .406f, .022f);
                stair.Beam(Paint.Steel, center + radial * (i % 5 == 0 ? .305f : .367f), center + radial * .387f, i % 5 == 0 ? .021f : .008f);
            }
            stair.Beam(Paint.Onyx, center, center + new Vector3(.165f, .097f, 0), .023f);
            stair.Beam(Paint.Onyx, center, center + new Vector3(-.221f, .161f, 0), .014f);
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
            texture.SetPixels32(pixels); texture.Apply(true, Application.isPlaying);
            var signal = new Material(previousDisplay) { name = "Home signal" };
            owned.Add(signal);
            signal.SetTexture("_BaseMap", texture);
            signal.SetTexture("_EmissionMap", texture);
            signal.SetColor("_EmissionColor", new Color(.67f, 1.26f, 1.59f));
            monitor.sharedMaterial = signal;
            instrument = signal;
            signalTexture = texture;
        }

        public void ImpactGlow(float amount)
        {
            if (arrivalLight != null) arrivalLight.intensity = ArrivalLevel + 14f * Mathf.Clamp01(amount);
        }

        // One original LCD graphic, swapped for the signal on loss of contact.
        // No external movie, texture streaming or per-frame pixel updates.
        public void ShowLaunch(bool active)
        {
            if (showingMap || showingLaunch == active) return;
            if (active && launchTexture == null)
            {
                launchTexture = new Texture2D(384, 216, TextureFormat.RGBA32, true) { name = "Launch feed" };
                owned.Add(launchTexture);
                var pixels = new Color32[384 * 216];
                var moon = new Color32(212, 235, 255, 255);
                var red = new Color32(242, 89, 47, 255);
                var gold = new Color32(255, 172, 44, 255);
                for (int y = 0; y < 216; y++)
                for (int x = 0; x < 384; x++)
                {
                    int u = Mathf.Abs(x - 192);
                    var sky = new Color32(12, (byte)(112 - y / 3), (byte)(188 - y / 2), 255);
                    if ((x * 71 + y * 139 + x * y) % 883 == 1 || (x-296)*(x-296) + (y-151)*(y-151) < 411) sky = moon;
                    if (y < 28 + 12 * Mathf.Sin(x * .057f) + 7 * Mathf.Cos(x * .155f))
                        sky = new Color32(135, 183, 207, 255);
                    if (y < 85 && u < y * .16f) sky = u < y * .075f ? moon : gold;
                    if (y >= 79 && y < 171 && u < 14 && u * 3 < 171 - y)
                        sky = y >= 145 || y < 90 ? red : moon;
                    if (u > 10 && u < 26 && y > 69 && y + u * 2 < 128) sky = red;
                    if (u * u + (y-119)*(y-119) < 61) sky = new Color32(4, 29, 61, 255);
                    if (u > 147 && u < 165 && y > 92 && y < 95 || u > 156 && u < 160 && y > 55 && y < 136) sky = gold;
                    pixels[y * 384 + x] = sky;
                }
                launchTexture.SetPixels32(pixels);
                launchTexture.Apply(true, true);
            }
            showingLaunch = active;
            Texture2D layer = active ? launchTexture : signalTexture;
            instrument.SetTexture("_BaseMap", layer);
            instrument.SetTexture("_EmissionMap", layer);
        }

        public void PrepareMap()
        {
            if (mapTexture == null)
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
        }

        public void SetMapActive(bool active)
        {
            if (showingMap == active) return;
            if (active) PrepareMap();
            showingMap = active;
            showingLaunch = false;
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
            side.SetActive(eye.y < 2.48f || eye.x > -7.02f);
            patioDoor.SetActive(eye.x < -.81f || eye.x > -.16f);
            awning.SetActive(eye.x > 1.2f || eye.y < 2.3f);
        }

        private void OnDestroy()
        {
            RestoreSurfaces();
            if (legacyPartition != null) legacyPartition.enabled = true;
            if (viewer != null) viewer.backgroundColor = oldSky;
            if (display != null) display.sharedMaterial = previousDisplay;
            foreach (var proxy in hiddenProxies) if (proxy != null) proxy.enabled = true;
            foreach (var item in owned) Destroy(item);
        }
    }
}
