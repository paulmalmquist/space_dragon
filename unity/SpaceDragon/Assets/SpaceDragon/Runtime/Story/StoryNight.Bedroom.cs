using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryNight
    {
        private Transform suite;
        private bool restoreYard;

        private void BuildBedroom()
        {
            suite = new GameObject("Story.primary").transform;
            suite.SetParent(stage, false);
            // The 16 x 11 ft bedroom in blueprint.ts. Local zero falls on the
            // centre of the desk chair and bed, 5.6 ft from the back wall.
            suite.localPosition = new Vector3(-4, 2.90f, -.03048f);
            new PrimaryRoom(paint).Furnish(suite);
            suite.gameObject.SetActive(false);
        }

        private void ShowBedroom(bool show)
        {
            if (suite.gameObject.activeSelf == show) return;
            // The exterior set has its own pitched roof over the playroom. It
            // crosses this upstairs set, so only show it in the downstairs views.
            if (show) restoreYard = yard.root.gameObject.activeSelf;
            yard.Show(!show && restoreYard);
            suite.gameObject.SetActive(show);
            if (!show)
            {
                look.Out("bedside"); look.Out("workLight"); look.Out("suiteFill"); look.Out("hallGlow");
                return;
            }
            Layer(suite, Indoors);
            void Pool(string name, float x, float y, float z, Color tint, float power, float range)
            {
                var lamp = look.Lamp(name, suite.TransformPoint(x, y, z), tint, power, range);
                lamp.cullingMask = 1 << Indoors;
            }
            Pool("bedside", -1.91f, 1.08f, 1.18f, new Color(1, .67f, .38f), 1.16f, 3.8f);
            Pool("workLight", 1.80f, 1.37f, .10f, new Color(.51f, .75f, 1), 1.15f, 3.3f);
            Pool("suiteFill", .06f, 2.27f, -.3f, new Color(1, .84f, .66f), 2.85f, 4.7f);
            Pool("hallGlow", .64f, 1.82f, -2.66f, new Color(1, .69f, .39f), 2.5f, 3.7f);
        }

        // A static set in metres. Geometry sharing a finish is submitted as a
        // single mesh. No additional scene, import settings or external images.
        private sealed class PrimaryRoom
        {
            private const float Half = 2.4384f, DoorWall = -1.64592f, Back = 1.70688f;
            private const float Tau = 2 * Mathf.PI;
            private static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
            private readonly StoryPaint paint;
            private readonly Material plaster, trim, oak, walnut, iron, brass, linen, white, sky, shade, coffee;
            private readonly Material blue, ink, honey, rug, floor, leaf, darkLeaf, screen, accent;
            private readonly Dictionary<Material, Batch> groups = new Dictionary<Material, Batch>();

            internal PrimaryRoom(StoryPaint paint)
            {
                this.paint = paint;
                Material Matte(string name, int rgb, Texture2D map = null, float polish = .24f) =>
                    paint.Flat("Suite." + name, Tint(rgb), polish, 0, map);
                var weave = Surface("Weave", 128, (u,v,n) => Color.white *
                    (.92f + .05f * Mathf.Cos(u * Tau * 46) * Mathf.Cos(v * Tau * 45) + .06f * n));
                var grain = Surface("Oak", 256, Grain);
                plaster = Matte("Plaster", 0xb1a9a0, weave);
                trim = Matte("Woodwork", 0xe7decd);
                oak = Matte("Oak", 0xb87a47, grain, .38f);
                walnut = Matte("Walnut", 0x74533d, grain, .35f);
                iron = Matte("Charcoal", 0x222830, null, .42f);
                coffee = Matte("Leather", 0x523f37, weave, .34f);
                brass = paint.Flat("Suite.Brass", Tint(0xc89551), .57f, .52f);
                linen = Matte("Linen", 0xada498, weave);
                white = Matte("Cotton", 0xf8ecda, weave);
                blue = Matte("Denim", 0x386079, weave);
                ink = Matte("Indigo", 0x1d344d, weave);
                accent = Matte("Jacquard", 0x85bbbf, Surface("Jacquard", 128, (u,v,n) =>
                    Color.white * (.88f + .08f * n + .09f * Mathf.Sin((u+v)*Tau*8) * Mathf.Cos((u-v)*Tau*6))));
                honey = Matte("Saffron", 0xd28b41, weave);
                leaf = Matte("Sage", 0x456d4c);
                darkLeaf = Matte("Fern", 0x294536);
                rug = Matte("Runner", 0xf0dfca, Surface("Runner", 256, Border));
                floor = Matte("Floor", 0xffffff, Surface("Floor", 384, Planks), .32f);
                var outside = Surface("Evening", 256, (u,v,n) =>
                {
                    if (v < .27f + .043f * Mathf.Sin(16*u) + .02f * Mathf.Cos(51*u)) return Tint(0x0d192b);
                    if (n > .998f) return Tint(0x9cb6cb);
                    return Color.Lerp(Tint(0x558bcc), Tint(0x101833), v);
                });
                sky = paint.Lit("Suite.Window", Color.black, new Color(.39f, .52f, .80f), .4f, 0, null, outside);
                screen = paint.Lit("Suite.Display", Color.black, new Color(.83f, .95f, 1.2f), .6f, 0, null, Surface("Horizon", 256, Horizon));
                shade = paint.Lit("Suite.Silk", Tint(0xc49868), new Color(1.35f, .74f, .31f));
            }

            private static Color Tint(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
            private Texture2D Surface(string name, int size, Func<float, float, float, Color> sample)
            {
                var map = paint.Keep(new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Suite." + name, anisoLevel = 4 });
                var pixels = new Color32[size * size];
                var random = new System.Random(20261229);
                for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                    pixels[j * size + i] = sample((i + .5f) / size, (j + .5f) / size, (float)random.NextDouble());
                map.SetPixels32(pixels);
                map.Apply(true, true);
                return map;
            }

            private static Color Grain(float u, float v, float n)
            {
                float k = v * 29 + Mathf.Sin(u * 6 + v * 30) * .28f + .1f * Mathf.Sin(12 * u + 85 * v);
                return Color.white * (.84f + .057f * Mathf.Sin(Tau * k) + .052f * Mathf.Cos(1.1f * k) + .072f * n);
            }

            private static Color Border(float u, float v, float n)
            {
                float border = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                float line = Mathf.Abs(Mathf.Cos(6 * Tau * u) + Mathf.Cos(8 * Tau * v));
                float fiber = .85f + .14f * n;
                if (border < .015f || Mathf.Abs(border - .05f) < .008f) fiber *= .54f;
                else if (line < .16f) fiber *= .80f;
                return Color.white * fiber;
            }

            private static Color Planks(float u, float v, float n)
            {
                float board = v * 19, strip = Mathf.Floor(board);
                float s = Mathf.Repeat(u * 3.6f + strip * .381f, 1);
                float seam = Mathf.Repeat(board, 1) < .042f || s < .0095f ? .66f : 1;
                float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                float shadow = Mathf.Lerp(.52f, 1, Mathf.Clamp01(edge * 28));
                // Fixed footprints make soft contact shading independent of the moon.
                float x = (u - .5f) * Half * 2, z = Mathf.Lerp(Back, DoorWall, v);
                shadow *= Mathf.Lerp(.42f, 1, Mathf.Clamp01((1.72f - x) * 3.8f + Mathf.Max(0, Mathf.Abs(z) - .71f) * 4));
                shadow *= Mathf.Lerp(.48f, 1, Mathf.Clamp01((new Vector2(x - 1.45f, z).magnitude - .08f) * 2.5f));
                return Tint(0xb08b6c) * Grain(s, v, n) * ((.95f + .052f * Mathf.Sin(strip * 8.7f)) * seam * shadow);
            }

            private static Color Horizon(float u, float v, float n)
            {
                float peak = .31f + .047f * Mathf.Cos(u * 19) + .044f * Mathf.Sin(u * 8) + .025f * Mathf.Sin(u * 43);
                if (v < peak * .65f + .02f * Mathf.Cos(u * 20)) return Tint(0x122741);
                if (v < peak) return Tint(0x285879);
                if (new Vector2((u - .68f) * 3.6f, v - .63f).sqrMagnitude < .008f || n > .997f) return Tint(0xffefbc);
                return Color.Lerp(Tint(0xfda881), Tint(0x152650), Mathf.Clamp01(v * 1.5f + .04f * Mathf.Cos(u * 7)));
            }

            private sealed class Batch
            {
                public readonly List<Vector3> points = new List<Vector3>();
                public readonly List<Vector2> uv = new List<Vector2>();
                public readonly List<int> faces = new List<int>();
            }
            private void Grid(Material surface, int cols, int rows, Func<float, float, Vector3> point,
                float tile = 1, float startU = 0, float widthU = 1)
            {
                if (!groups.TryGetValue(surface, out var batch)) groups[surface] = batch = new Batch();
                for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= cols; i++)
                {
                    float u = (float)i / cols, v = (float)j / rows;
                    int q = batch.points.Count;
                    batch.points.Add(point(u, v)); batch.uv.Add(new Vector2(startU + u * widthU, v) * tile);
                    if (i == 0 || j == 0) continue;
                    int a = q - cols - 2;
                    batch.faces.Add(a); batch.faces.Add(a + 1); batch.faces.Add(q);
                    batch.faces.Add(a); batch.faces.Add(q); batch.faces.Add(q - 1);
                }
            }

            private void Panel(Material m, Vector3 p, Vector3 u, Vector3 v) =>
                Grid(m, 1, 1, (s,t) => p + (s - .5f) * u + (t - .5f) * v);

            private void Box(Material m, float x, float y, float z, float w, float h, float d, float radius = .004f, float yaw = 0)
            {
                var centre = new Vector3(x,y,z);
                var extent = new Vector3(w,h,d) * .5f;
                float r = Mathf.Min(radius, Mathf.Min(Mathf.Min(w, h), d) * .42f);
                var turn = Quaternion.Euler(0, yaw, 0);
                float Along(float t, float k) => t == 0 ? -k : t == 1 ? k : t < .5f ? -k + r : k - r;
                foreach (var normal in Directions)
                {
                    var u = Mathf.Abs(normal.x) > .5f ? Z : X;
                    var v = Vector3.Cross(normal, u);
                    float a = Mathf.Abs(Vector3.Dot(extent, u)), b = Mathf.Abs(Vector3.Dot(extent, v));
                    var face = Vector3.Scale(extent, normal);
                    int n = r > 0 ? 3 : 1;
                    Grid(m, n, n, (s,t) =>
                    {
                        var p = face + u * Along(s,a) + v * Along(t,b);
                        if (r == 0) return centre + turn * p;
                        var inset = extent - Vector3.one * r;
                        var inner = Vector3.Max(-inset, Vector3.Min(p, inset));
                        return centre + turn * (inner + (p - inner).normalized * r);
                    });
                }
            }
            private static readonly Vector3[] Directions = { X,-X,Y,-Y,Z,-Z };

            private void Tube(Material m, Vector3 start, Vector3 end, float bottom, float top)
            {
                var axis = (end - start).normalized;
                var a = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? X : Y).normalized;
                var b = Vector3.Cross(axis, a);
                Vector3 Circle(float t) => a * Mathf.Cos(Tau * t) + b * Mathf.Sin(Tau * t);
                int steps = bottom >= .09f ? 28 : 12;
                Grid(m, steps, 1, (u,v) => Vector3.Lerp(start,end,v) + Circle(u) * Mathf.Lerp(bottom,top,v));
                Grid(m, steps, 1, (u,v) => end + Circle(u) * (top * (1 - v)));
                Grid(m, steps, 1, (u,v) => start + Circle(u) * (bottom * v));
            }

            internal void Furnish(Transform root)
            {
                Shell(); Bedside(); WorkCorner();
                foreach (var entry in groups)
                {
                    var mesh = paint.Keep(new Mesh { name = entry.Key.name });
                    var batch = entry.Value;
                    mesh.SetVertices(batch.points); mesh.SetUVs(0, batch.uv);
                    mesh.SetTriangles(batch.faces, 0); mesh.RecalculateNormals();
                    mesh.UploadMeshData(true);
                    var item = new GameObject(mesh.name);
                    item.transform.SetParent(root, false);
                    item.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = item.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = entry.Key;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            private void Shell()
            {
                const float y = 1.30f, middle = (Back + DoorWall) * .5f;
                Panel(floor, Z * middle, X * (2 * Half), -Z * (Back - DoorWall));
                Box(plaster, 0, 2.64f, middle, 5, .08f, 3.5f, 0);
                Box(plaster, 0, y, Back + .04f, 5, 2.6f, .08f, 0);
                Box(plaster, -Half - .04f, y, middle, .08f, 2.6f, Back - DoorWall, 0);
                Box(plaster, Half + .04f, y, middle, .08f, 2.6f, Back - DoorWall, 0);
                foreach (float s in new[] { -1f, 1f })
                {
                    Box(trim, s * (Half - .012f), .06f, middle, .024f, .12f, Back - DoorWall);
                    Box(trim, s * (Half - .022f), 2.55f, middle, .045f, .1f, Back - DoorWall);
                    Box(trim, 0, 2.55f, middle + s * 1.65f, 4.80f, .10f, .052f);
                }
                Box(trim, 0, .06f, Back - .01f, 4.82f, .12f, .024f);

                // Openings from the blueprint at x=4..7 ft and 10.5..14.5 ft.
                void Wall(float a, float b)
                {
                    float mid = (a+b) * .5f;
                    Box(plaster, mid, y, DoorWall - .055f, b-a, 2.6f, .11f, 0);
                    Box(trim, mid, .06f, DoorWall + .01f, b-a, .12f, .02f);
                }
                Wall(-Half, -1.2192f); Wall(-.3048f, .762f); Wall(1.9812f, Half);
                void Door(float a, float b)
                {
                    float mid = (a+b) * .5f;
                    Box(plaster, mid, 2.35f, DoorWall - .055f, b-a, .50f, .11f, 0);
                    Box(trim, mid, 2.091f, DoorWall - .05f, b-a+.13f, .081f, .165f);
                    foreach (var jamb in new[] { a,b })
                    {
                        Box(trim, jamb, 1.035f, DoorWall - .05f, .067f, 2.07f, .163f);
                        Box(trim, jamb, 1.035f, DoorWall + .041f, .045f, 2.07f, .018f);
                    }
                }
                Door(-1.2192f, -.3048f); Door(.762f, 1.9812f);
                // Closet beyond the first threshold. The second leads along the hall.
                Box(floor, 0, -.031f, DoorWall - 1.52f, 4.89f, .06f, 3.04f, 0);
                Box(plaster, 0, 2.64f, DoorWall - 1.52f, 4.89f, .08f, 3.04f, 0);
                Box(plaster, -.94f, y, -2.92f, 3.13f, 2.60f, .11f, 0);
                Box(plaster, -2.49f, y, -2.29f, .11f, 2.6f, 1.2f, 0);
                Box(plaster, .61f, y, -3.16f, .11f, 2.60f, 2.88f, 0);
                Box(plaster, Half + .04f, y, -3.16f, .08f, 2.60f, 2.88f, 0);
                Box(plaster, 1.55f, y, -4.62f, 1.97f, 2.60f, .09f, 0);
                Box(oak, -.93f, 1.90f, -2.60f, 2.92f, .044f, .51f);
                Tube(brass, new Vector3(-2.4f,1.74f,-2.57f), new Vector3(.53f,1.74f,-2.57f), .016f,.016f);
                Material[] clothes = { ink, blue, linen, white, coffee, honey };
                for (int i = 0; i < 18; i++)
                {
                    float x = -1.75f + .105f * i;
                    Tube(iron, new Vector3(x,1.75f,-2.57f), new Vector3(x,1.55f,-2.57f), .006f,.006f);
                    float length = .71f + .19f * Mathf.Sin(i * 4);
                    Box(clothes[(i * 5) % clothes.Length],x,1.60f-length/2,-2.57f,.09f,length,.44f,.04f, -4f);
                }
                Box(walnut, 1.55f, .38f, -4.4f, 1.36f,.76f,.32f);
                Box(oak, 1.55f, .78f, -4.4f, 1.41f,.04f,.36f);
                Print(new Vector3(1.55f,1.56f,-4.545f), X, .76f, .58f, 2);
                Print(new Vector3(.19f,1.50f,DoorWall+.025f), X, .55f, .74f, 3);

                // Moonlight through a recessed blind above the work surface.
                Panel(sky, new Vector3(2.421f,1.60f,0), Z * 1.75f, Y * 1.35f);
                foreach (float s in new[] {-1f,1f})
                {
                    Box(trim, 2.397f,1.60f,s * .89f,.08f,1.45f,.075f);
                    Box(trim, 2.397f,1.60f+s*.681f,0,.08f,.07f,1.82f);
                    Box(trim, 2.306f,1.81f,s*.654f,.006f,.89f,.013f,0);
                    // Soft, vertical folds gathered at the curtain rail.
                    Grid(linen, 32, 9, (u,v) => new Vector3(
                        2.24f + .044f * Mathf.Cos(4 * Tau * u) * (1 - v * .28f),
                        .076f + .014f * Mathf.Sin(u * 8) + 2.28f * v,
                        1.125f * s + (u - .5f) * (.43f - v * .11f)), 2);
                    Box(trim, 2.245f,2.373f,1.13f*s,.10f,.057f,.40f);
                }
                Box(trim, 2.412f,1.60f,0,.038f,1.39f,.047f);
                Box(trim, 2.362f,.892f,0,.194f,.056f,1.90f);
                for (int i = 0; i < 17; i++)
                    Box(trim, 2.346f,2.24f-i*.048f,0,.074f,.011f,1.727f,.003f);
                Tube(brass, new Vector3(2.233f,2.41f,-1.42f), new Vector3(2.233f,2.41f,1.42f), .018f,.018f);
            }

            private void Print(Vector3 centre, Vector3 right, float w, float h, int scene)
            {
                var face = Vector3.Cross(right,Y);
                void LayerOf(Material m, float depth, float width, float height) =>
                    Panel(m, centre + face * depth, right * width, Y * height);
                LayerOf(walnut, .001f,w,h); LayerOf(white,.004f,w-.035f,h-.035f);
                LayerOf(scene == 2 ? honey : ink,.007f,w-.128f,h-.128f);
                void Disc(Material tint, float x, float y, float radius)
                {
                    var at = centre + face*.009f + Y*h*y + right*w*x;
                    Tube(tint, at, at + face*.001f, radius*w, radius*w);
                }
                if (scene == 3)
                {
                    // A ringed planet and a scattering of stars over the hall.
                    Disc(honey,0,0,.213f);
                    Disc(accent,-.235f,.20f,.062f);
                    var orbital = centre + face*.014f;
                    Panel(linen,orbital, (right + Y*.30f)*w*.636f, Y*.022f);
                    for(int i=0; i<13; i++)
                        Disc(white,.27f*Mathf.Sin(i*2.3f),.28f*Mathf.Cos(i*2.3f),.007f);
                    return;
                }
                // Companion sunrise and moonrise prints on the headboard wall.
                if (scene == 1)
                {
                    Disc(white,-.119f,.174f,.087f);
                    Disc(linen,.113f,.103f,.014f);
                    Disc(linen,.243f,.25f,.011f);
                }
                else Disc(scene == 0 ? honey : white,.105f,.092f,.116f);
                for (int i = 0; i < 3; i++)
                {
                    int index = i;
                    var m = scene == 1 ? (i == 0 ? accent : i == 1 ? blue : ink)
                        : (i == 0 ? blue : i == 1 ? linen : coffee);
                    Grid(m, 48, 1, (u,v) =>
                    {
                        float ridge = .43f-index*.12f+.075f*Mathf.Sin(9*u+index*3+scene*2)+.045f*Mathf.Sin(16*u+index*5+scene);
                        return centre + face*(.012f+index*.003f) + right*((u-.5f)*(w-.128f)) + Y*((v*ridge-.5f)*(h-.128f));
                    });
                }
            }

            private void Bedside()
            {
                // The mattress runs toward the desk and shares its centreline.
                Box(rug,-1.212f,.012f,0,2.33f,.024f,2.35f,0);
                for (int i=0;i<64;i++)
                    Box(linen,-.023f,.016f,(i-31.5f)*.036f,.054f,.012f,.019f,0);
                foreach (float x in new[] {-2.16f,-.48f})
                foreach (float z in new[] {-.73f,.73f})
                    Box(walnut,x,.092f,z,.125f,.14f,.125f);
                Box(walnut,-1.295f,.246f,0,2.026f,.213f,1.759f,.022f);
                Box(ink,-1.295f,.346f,0,2.032f,.083f,1.762f,.019f);
                Box(white,-1.295f,.485f,0,1.98f,.24f,1.708f,.084f);
                Box(walnut,-2.326f,.69f,0,.121f,1.38f,1.85f,.02f);
                for (int i=-3;i<=3;i++)
                    Box(linen,-2.245f,.919f,i*.247f,.123f,.83f,.25f,.051f);
                // A pair of framed prints, just above the padded headboard.
                for (int i=-1;i<=1;i+=2)
                    Print(new Vector3(-2.417f,1.885f,i*.35f),-Z,.54f,.69f, i < 0 ? 0 : 1);

                // Broad draped cotton quilt, a turned-over cuff and a woven end throw.
                Drape(blue,-1.65f,-.17f,.666f,.348f);
                Drape(white,-1.69f,-1.443f,.719f,.365f);
                Drape(ink,-1.495f,-1.478f,.724f,.367f);
                Drape(honey,-.847f,-.392f,.701f,.39f);
                foreach (float start in new[] {-.815f,-.785f,-.47f,-.44f})
                    Drape(linen,start,start+.010f,.706f,.391f);
                for (int side=-1;side<=1;side+=2)
                {
                    Pillow(white,new Vector3(-1.968f,.843f,side*.414f), .188f,.307f,.390f,side*6);
                    Pillow(accent,new Vector3(-1.718f,.857f,side*.265f), .137f,.221f,.242f,side*-8);
                }

                // The bedside table sits at x=1.6 ft, depth 1.58 ft on the plan.
                Box(walnut,-1.953f,.278f,1.225f,.445f,.557f,.445f,.015f);
                Box(oak,-1.953f,.567f,1.225f,.46f,.039f,.46f,.009f);
                foreach (float y in new[] {.193f,.42f})
                {
                    Box(oak,-1.732f,y,1.225f,.026f,.199f,.403f,.009f);
                    Box(brass,-1.708f,y,1.225f,.025f,.018f,.13f);
                }
                var at = new Vector3(-1.985f,.592f,1.184f);
                Tube(brass,at,at+Y*.034f,.102f,.102f);
                Tube(brass,at+Y*.034f,at+Y*.509f,.018f,.013f);
                Tube(shade,at+Y*.355f,at+Y*.609f,.180f,.126f);
                Tube(brass,at+Y*.349f,at+Y*.356f,.181f,.181f);
                Tube(brass,at+Y*.606f,at+Y*.613f,.128f,.128f);
                Book(new Vector3(-1.815f,.588f,1.285f),ink,9);
                Book(new Vector3(-1.815f,.625f,1.285f),coffee,-6);
            }

            private void Book(Vector3 at, Material jacket, float yaw)
            {
                Box(jacket,at.x,at.y+.018f,at.z,.15f,.036f,.219f,.005f,yaw);
                Box(white,at.x+.003f,at.y+.018f,at.z,.151f,.025f,.207f,.003f,yaw);
            }

            private void Pillow(Material m, Vector3 centre, float a, float b, float c, float turn)
            {
                float Round(float x) => Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.58f);
                var lean = Quaternion.Euler(turn*.48f,turn,-18);
                Vector3 Shape(float angle, float tilt)
                {
                    float ring = Round(Mathf.Cos(tilt)), y = Round(Mathf.Sin(tilt));
                    float x = ring * Round(Mathf.Cos(angle));
                    float z = -ring * Round(Mathf.Sin(angle));
                    float dimple = .065f * Mathf.Sin(13*z+5*y) * Mathf.Pow(Mathf.Abs(y),3);
                    return centre + lean * new Vector3(a*x*(1+dimple), b*y, c*z);
                }
                Grid(m, 48, 22, (u,v) => Shape(u*Tau,(v-.5f)*Mathf.PI), 2);
            }

            private void Drape(Material m, float start, float end, float height, float drop)
            {
                int steps = Mathf.Max(2, Mathf.CeilToInt((end-start)*53));
                Grid(m, steps, 56, (u,v) =>
                {
                    float x = Mathf.Lerp(start,end,u), z = (1-2*v)*1.18f;
                    float side = Mathf.Max(0, Mathf.Abs(z)-.77f);
                    float knee = Mathf.Min(1, side/.136f);
                    float tuck = Mathf.Max(0, x+.398f);
                    float fold = .010f * Mathf.Sin(17*x+z*9) + .006f * Mathf.Sin(33*x-3*z);
                    float wrinkle = .008f * Mathf.Sin(36*z + Mathf.Sin(x*24)) + .0025f * Mathf.Cos(64*x - 37*z);
                    float y = height + fold + wrinkle - knee*knee*.064f - Mathf.Max(0,side-.136f)*drop*2.8f;
                    y -= 2.7f*tuck*tuck;
                    if (side>0)
                        z = Mathf.Sign(z)*(.77f+.107f*Mathf.Sin(knee*1.571f)+.155f*side+knee*(fold+.74f*(drop-.348f)));
                    x -= 2.15f*tuck*tuck;
                    return new Vector3(x+.008f*Mathf.Cos(11*z), y, z);
                },2);
            }

            private void WorkCorner()
            {
                // Full-size desktop with two pedestal sides and a rounded front lip.
                foreach (float z in new[] {-.669f,.669f})
                    Box(walnut,2.081f,.373f,z,.528f,.746f,.048f,.009f);
                Box(walnut,2.328f,.56f,0,.04f,.34f,1.338f);
                Box(oak,2.079f,.766f,0,.561f,.04f,1.463f,.012f);
                Box(walnut,1.802f,.754f,0,.012f,.014f,1.445f);
                foreach (int sign in new[] { -1, 1 })
                {
                    float z = sign*.302f;
                    Box(iron,2.158f,.796f,z,.156f,.02f,.22f,.007f);
                    Box(iron,2.21f,.932f,z,.043f,.286f,.046f);
                    Box(iron,2.15f,1.11f,z,.122f,.055f,.09f);
                    var centre = new Vector3(2.088f,1.138f,z);
                    var face = Quaternion.Euler(0,sign*-8,0);
                    Box(iron,centre.x,centre.y,z,.037f,.344f,.593f,.009f,sign*-8);
                    // The two screens share one panoramic wallpaper.
                    Grid(screen,1,1,(u,v) => centre + face * new Vector3(-.019f,(v-.5f)*.315f,(u-.5f)*.566f),
                        startU: sign < 0 ? 0 : .5f, widthU: .5f);
                    Box(brass,2.063f,.976f,z,.003f,.004f,.037f,.001f);
                }
                Box(iron,1.911f,.802f,.052f,.122f,.021f,.395f,.008f);
                for (int i=0;i<4;i++)
                for (int j=0;j<15;j++)
                    Box(linen,1.878f+i*.024f,.814f,.056f+(j-7)*.025f,.019f,.006f,.020f,0);
                Box(linen,1.851f,.814f,.052f,.021f,.006f,.125f,0);
                Box(white,1.936f,.809f,-.258f,.098f,.044f,.062f,.017f,-5);
                Box(iron,1.955f,.831f,-.255f,.02f,.006f,.006f);
                var cup = new Vector3(1.957f,.788f,-.515f);
                Tube(blue,cup,cup+Y*.105f,.041f,.048f);
                Tube(coffee,cup+Y*.105f,cup+Y*.106f,.043f,.043f);
                Box(blue,1.957f,.846f,-.569f,.021f,.061f,.05f,.009f);
                Book(new Vector3(1.959f,.786f,.518f),blue,12);

                // Upholstered swivel chair with a five-arm base.
                var hub = new Vector3(1.44f,.112f,0);
                Tube(iron,hub,hub+Y*.342f,.036f,.03f);
                Tube(brass,hub+Y*.202f,hub+Y*.317f,.032f,.032f);
                for (int i=0;i<5;i++)
                {
                    var end = hub + Quaternion.Euler(0,72*i,0)*X*.29f - Y*.034f;
                    Tube(iron,hub,end,.025f,.017f);
                    Tube(iron,end-Y*.075f,end,.035f,.027f);
                }
                Box(iron,1.445f,.443f,0,.489f,.069f,.48f,.03f);
                Box(coffee,1.447f,.497f,0,.48f,.09f,.494f,.037f);
                Box(iron,1.205f,.662f,0,.062f,.523f,.108f,.021f);
                Box(coffee,1.224f,.81f,0,.09f,.531f,.448f,.036f);
                for (int i=-2;i<=2;i++)
                    Box(coffee,1.269f,.822f+i*.095f,0,.04f,.09f,.41f,.014f);
                for (int i=-1;i<=1;i+=2)
                {
                    Box(iron,1.423f,.563f,i*.254f,.044f,.225f,.029f);
                    Box(iron,1.423f,.688f,i*.254f,.231f,.034f,.048f,.014f);
                }

                var pot = new Vector3(1.92f,.001f,1.04f);
                Tube(linen,pot,pot+.358f*Y,.135f,.196f);
                Tube(coffee,pot+.358f*Y,pot+.364f*Y,.18f,.18f);
                for (int i=0;i<16;i++)
                {
                    float angle = i*2.4f;
                    var way = new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    var side = Vector3.Cross(way,Y);
                    var stem = pot+.35f*Y+way*.035f;
                    float reach = .21f+.09f*Mathf.Sin(13*i), rise = .43f+.17f*Mathf.Cos(i*1.71f);
                    var tip = stem + way*reach*.54f + Y*rise*.73f;
                    Tube(darkLeaf,stem,tip,.004f,.003f);
                    Vector3 Frond(float u, float v)
                    {
                        float breadth = Mathf.Sin(v*Mathf.PI);
                        return tip + way * (.26f*v) + Y*(v*(.55f*rise-.147f)-.18f*v*v)
                            + (.083f*side*(2*u-1) + Y*.027f*Mathf.Abs(2*u-1))*breadth;
                    }
                    Grid(i%3==0?darkLeaf:leaf,4,10,Frond);
                    Grid(darkLeaf,4,10,(u,v)=>Frond(1-u,v));
                }
            }
        }
    }
}
