using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // The pressure seal is modelled in metres, with negative Y towards the
    // flyer. The only moving parent is the armour plate. Loose drops use the
    // original latch frame so they do not rotate away with the cover.
    internal sealed class BoardingGoo
    {
        const int Black = 0, Metal = 1, Edge = 2, Copper = 3, Gold = 4, Ice = 5, Slime = 6, Glint = 7, Moss = 8;
        const int Slots = 9;
        const float Radius = .34f, Start = .78f;
        readonly List<Object> owned = new List<Object>();
        readonly Transform face, port, head, plunger, seal, handlePin;
        readonly Material finish;
        readonly Mesh fluid;
        readonly MeshRenderer liquid;
        readonly Light workLight;
        readonly Vector3[] vertices, normals;
        readonly Vector2[] uv;
        static readonly Vector3 socket = new Vector3(.145f, -.025f, .145f);
        static readonly Vector3 handle = new Vector3(-.147f, -.132f, .115f);
        public Transform Face => face;
        public Vector3 Inlet => seal.TransformPoint(socket);
        public Vector3 Brace => seal.TransformPoint(handle);
        public bool Discharged { get; private set; }
        public float Elapsed { get; private set; }
        public GooPressure Pressure { get; private set; }
        int count;
        T Own<T>(T item) where T : Object { owned.Add(item); return item; }

        public BoardingGoo(Transform parent, Transform cover, Material source, TripoHullLibrary models)
        {
            finish = Paint(source);
            port = Own(new GameObject("Heart / pressure chamber")).transform;
            port.SetParent(parent, false);
            port.localPosition = cover.localPosition + Vector3.down * .25f;
            workLight = new GameObject("Recessed work lamp").AddComponent<Light>();
            workLight.transform.SetParent(port, false);
            workLight.transform.localPosition = new Vector3(.46f, -.32f, .56f);
            workLight.type = LightType.Point;
            workLight.shadows = LightShadows.None;
            workLight.range = 1.65f;
            cover.localScale = Vector3.one;
            cover.GetComponent<Renderer>().enabled = false;
            face = Own(new GameObject("Removable shield / gasket")).transform;
            face.SetParent(cover, false);
            face.localPosition = Vector3.down * .25f;
            BuildHousing();
            models.FitPressurePlate(face);
            seal = Part(face, "Pressure lock", Lock());
            handlePin = Part(seal, "Lock / brace grip", BracePin());
            head = Part(port, "Luna / injector collar", Nozzle(false));
            plunger = Part(port, "Luna / pump piston", Nozzle(true));
            // Tubes and beads occupy one dynamic mesh. Topology, UVs and
            // centre-line samples stay allocated across deployment and recall.
            fluid = Own(new Mesh { name = "Viscous seam, strands and escaping beads" });
            fluid.MarkDynamic();
            vertices = new Vector3[Stations * Sides];
            normals = new Vector3[vertices.Length];
            uv = new Vector2[vertices.Length];
            var indices = new List<int>();
            for (int i = 0; i < 2; i++) Strip(indices, ArcSteps);
            for (int i = 0; i < SpurCount; i++) Strip(indices, SpurSteps);
            Strip(indices, FeedSteps);
            for (int i = 0; i < Drops; i++) Strip(indices, BallSteps);
            fluid.vertices = vertices;
            fluid.uv = uv;
            fluid.SetTriangles(indices, 0);
            liquid = Part(port, "Luna / injected gel", fluid).GetComponent<MeshRenderer>();
            Reset();
        }

        public void Reset()
        {
            Pressure = default;
            Discharged = false;
            Elapsed = 0;
            seal.localPosition = Vector3.zero;
            seal.localRotation = Quaternion.identity;
            handlePin.gameObject.SetActive(false);
            workLight.enabled = false;
            liquid.enabled = false;
            head.gameObject.SetActive(false);
            plunger.gameObject.SetActive(false);
        }

        public void Burst()
        {
            Discharged = true;
            Elapsed = 0;
            Pressure = new GooPressure(1);
        }

        public void Tick(float dt, bool exposed, bool engaged, float work, bool reduced)
        {
            if (Discharged)
            {
                if (!exposed) { Reset(); return; }
                Elapsed += dt;
            }
            else Pressure = new GooPressure(engaged ? work : 0);
            float bulge = Pressure.Swell * (reduced ? .021f : .038f);
            bool brace = Pressure.Grip > 0 && !Discharged;
            if (handlePin.gameObject.activeSelf != brace) handlePin.gameObject.SetActive(brace);
            if (brace)
                handlePin.localPosition = handle + Vector3.up * (.124f * (1 - Pressure.Grip));
            seal.localPosition = Vector3.down * bulge;
            seal.localRotation = Quaternion.Euler(0, 14 * Pressure.Swell, 0);
        }

        public void Draw(bool engaged, Vector3 hand, float reach, bool reduced)
        {
            var p = Pressure;
            float t = Elapsed;
            workLight.enabled = reach > .01f;
            if (workLight.enabled)
            {
                float green = Mathf.Clamp01(p.Fill * .55f + p.Swell * .35f) * (1 - BoardingState.Ramp(0, .42f, t));
                workLight.color = Color.Lerp(new Color(.62f, .79f, 1), new Color(.36f, 1, .12f), green);
                workLight.intensity = (.29f + .19f * green) * reach;
            }
            bool pumping = engaged && !Discharged && p.Grip > .55f;
            if (pumping != head.gameObject.activeSelf)
            {
                head.gameObject.SetActive(pumping);
                plunger.gameObject.SetActive(pumping);
            }
            liquid.enabled = pumping || p.Fill > 0 && t < .93f;
            if (!liquid.enabled) return;

            count = 0;
            Vector3 anchor = port.InverseTransformPoint(Inlet);
            Vector3 wrist = port.InverseTransformPoint(hand);
            if (pumping)
            {
                Vector3 axis = wrist - anchor;
                Quaternion turn = Quaternion.FromToRotation(Vector3.up, axis.normalized);
                head.localPosition = anchor;
                plunger.localPosition = wrist;
                head.localRotation = plunger.localRotation = turn;
                head.localScale = plunger.localScale = Vector3.one * BoardingState.Ramp(.55f, .97f, p.Grip);
            }
            float fill = p.Fill;
            float collapse = 1 - BoardingState.Ramp(.015f, .22f, t);
            float grow = collapse * (.013f + .015f * fill + .063f * p.Swell);
            float wave = reduced ? 0 : .16f;
            // Paired menisci leave the nozzle in opposite directions, then
            // meet at the far side. Each turn of the groove retains its fill.
            for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j <= ArcSteps; j++)
                {
                    float u = j / (float)ArcSteps;
                    float theta = Start + s * u * Mathf.PI;
                    Vector3 radial = Radial(theta);
                    float bead = BoardingState.Ramp(u, u + .065f, fill * 1.09f);
                    float r = grow * bead * (1 + wave * Mathf.Sin(11 * theta + 6 * fill) + .10f * Mathf.Cos(21 * theta));
                    Vector3 centre = radial * Radius - Vector3.up * (.015f + .024f * p.Swell);
                    Ring(centre, radial * s, Vector3.up, r, 1, 0);
                }
            for (int k = 0; k < SpurCount; k++)
            {
                var axis = Radial(Start + k * Mathf.PI / 3);
                float begin = k == 0 ? .005f : .24f + .145f * Mathf.Min(k, SpurCount - k);
                for (int j = 0; j <= SpurSteps; j++)
                {
                    float u = j / (float)SpurSteps;
                    float front = k == 0 ? fill * 9 : (fill - begin) * 3;
                    float bead = BoardingState.Ramp(u, u + .11f, front);
                    float r = grow * (.64f - .34f * u + .1f * Mathf.Sin(15 * u + k)) * bead;
                    var side = Vector3.Cross(axis, Vector3.up);
                    Vector3 at = k == 0
                        ? Vector3.Lerp(anchor, axis * Radius + Vector3.down * .018f, u)
                        : axis * (Radius + u * (.33f + .13f * Mathf.Cos(k * 7)))
                            + side * (.025f * Mathf.Sin(u * 8 + k) * u)
                            + Vector3.down * (.015f + .05f * p.Swell * u * u);
                    if (k > 0) r *= 1 - BoardingState.Ramp(.84f, 1, u);
                    Ring(at, side, Vector3.up, r, 1, 0);
                }
            }
            // A continuous green column runs inside the telescoping metal
            // piston. The metal end caps follow the glove and socket separately.
            Vector3 dir = pumping ? (wrist - anchor).normalized : Vector3.down;
            Vector3 x = Vector3.Cross(dir, Vector3.forward).normalized;
            for (int j = 0; j <= FeedSteps; j++)
            {
                float u = j / (float)FeedSteps;
                float r = pumping ? (.019f + .01f * Mathf.Sin(Mathf.PI * u) * p.Stroke) * head.localScale.x : 0;
                Ring(pumping ? Vector3.Lerp(anchor, wrist, u) : Vector3.zero, x, Vector3.Cross(x, dir), r, 1, 0);
            }
            // The swollen beads keep their own inertia when the plate blows.
            for (int i = 0; i < Drops; i++)
            {
                float angle = Start + i * 2.39996f;
                Vector3 ray = Radial(angle);
                float seed = .5f + .5f * Mathf.Cos(i * 11.33f);
                float arc = Mathf.Acos(Mathf.Clamp(Vector3.Dot(ray, Radial(Start)), -1, 1)) / Mathf.PI;
                float bead = BoardingState.Ramp(arc * .87f, arc * .87f + .12f, fill);
                float radius = bead * (.016f + p.Swell * .059f) * (.5f + .88f * seed);
                Vector3 at = ray * (Radius + .033f * Mathf.Sin(i * 7)) + Vector3.down * (.018f + .071f * p.Swell);
                if (Discharged)
                {
                    float speed = reduced ? .3f : 1;
                    at += (ray * (.58f + 1.45f * seed) + Vector3.down * (.27f + (i % 7) * .31f)) * (t * speed);
                    radius *= (1 - BoardingState.Ramp(.03f, .21f, t) * .68f) * (1 - BoardingState.Ramp(.26f, .88f, t));
                }
                for (int j = 0; j <= BallSteps; j++)
                {
                    float a = j * Mathf.PI / BallSteps;
                    float y = Mathf.Cos(a);
                    Ring(at + Vector3.up * (y * radius), Vector3.right, Vector3.forward, radius * Mathf.Sin(a), Mathf.Sin(a), y);
                }
            }
            fluid.vertices = vertices;
            fluid.normals = normals;
            fluid.bounds = new Bounds(Vector3.zero, Vector3.one * 8);
        }

        const int ArcSteps = 48, SpurCount = 6, SpurSteps = 12, FeedSteps = 6, Drops = 28, BallSteps = 7, Sides = 10;
        const int Stations = 2 * (ArcSteps + 1) + SpurCount * (SpurSteps + 1) + FeedSteps + 1 + Drops * (BallSteps + 1);
        readonly Vector2[] circle = new Vector2[Sides];

        static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));

        void Strip(List<int> triangles, int n)
        {
            for (int j = 0; j <= n; j++)
            {
                for (int i = 0; i < Sides; i++)
                {
                    float a = i * 2 * Mathf.PI / Sides;
                    circle[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    uv[count + i] = Swatch(i == 7 ? Glint : i == 2 ? Moss : Slime);
                    if (j == n) continue;
                    int a0 = count + i, a1 = count + (i + 1) % Sides;
                    triangles.Add(a0); triangles.Add(a1); triangles.Add(a0 + Sides);
                    triangles.Add(a1); triangles.Add(a1 + Sides); triangles.Add(a0 + Sides);
                }
                count += Sides;
            }
        }

        void Ring(Vector3 at, Vector3 x, Vector3 y, float radius, float plane, float lift)
        {
            for (int i = 0; i < Sides; i++)
            {
                Vector3 radial = x * circle[i].x + y * circle[i].y;
                vertices[count] = at + radial * radius;
                normals[count++] = radial * plane + Vector3.up * lift;
            }
        }

        static Vector2 Swatch(int slot) => new Vector2((slot + .5f) / Slots, .5f);

        Material Paint(Material source)
        {
            Color[] colours = {
                new Color(.014f,.022f,.042f), new Color(.11f,.16f,.25f), new Color(.41f,.56f,.68f),
                new Color(.55f,.21f,.04f), new Color(1,.52f,.06f), new Color(.20f,.74f,1),
                new Color(.22f,.98f,.032f), new Color(.83f,1,.23f), new Color(.023f,.62f,.12f)
            };
            Texture2D StripMap(bool emission)
            {
                var texture = Own(new Texture2D(Slots, 1, TextureFormat.RGBA32, false, true));
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                for (int i = 0; i < Slots; i++)
                {
                    float gain = !emission ? 1 : i <= Copper ? .13f : i == Ice ? .32f : i == Glint ? 1 : i == Moss ? .42f : .74f;
                    Color c = colours[i] * gain; c.a = 1;
                    texture.SetPixel(i, 0, c);
                }
                texture.Apply(false, true);
                return texture;
            }
            Material paint = Own(new Material(source) { name = "Reactor / ceramic and biogel", shaderKeywords = System.Array.Empty<string>() });
            foreach (var prop in paint.GetTexturePropertyNames()) paint.SetTexture(prop, null);
            paint.SetTextureScale("_BaseMap", Vector2.one);
            paint.SetTextureOffset("_BaseMap", Vector2.zero);
            paint.SetTexture("_BaseMap", StripMap(false));
            paint.SetTexture("_EmissionMap", StripMap(true));
            paint.SetColor("_BaseColor", Color.white);
            paint.SetColor("_EmissionColor", Color.white * 1.32f);
            paint.SetFloat("_Metallic", .37f);
            paint.SetFloat("_Smoothness", .73f);
            paint.SetFloat("_Cull", 0);
            paint.EnableKeyword("_EMISSION");
            return paint;
        }

        Transform Part(Transform root, string label, Mesh mesh)
        {
            var t = new GameObject(label).transform;
            t.SetParent(root, false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = finish;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return t;
        }

        void BuildHousing()
        {
            var b = new Lathe();
            b.Ring(3.42f, 4.25f, .42f, 3.85f, Metal);
            b.Ring(3.54f, 3.72f, .33f, .55f, Edge);
            b.Ring(2.78f, 3.54f, .33f, .33f, Black);
            b.Ring(2.74f, 2.81f, .33f, .33f, Gold);
            for (int i = 0; i < 24; i++)
                b.Arc(i, 24, .82f, 2.86f, 3.46f, .30f, .30f, i % 4 == 0 ? Gold : Copper);
            Part(port, "Armoured collar", Own(b.Finish()));
            b = new Lathe();
            b.Ring(0, 1.27f, .16f, .16f, Black);
            b.Ring(1.27f, 1.27f, .16f, .026f, Black);
            b.Ring(1.27f, 3.47f, .026f, .026f, Black);
            b.Ring(3.47f, 3.47f, .026f, .32f, Metal);
            b.Ring(3.47f, 0, .32f, .32f, Edge);
            b.Ring(3.37f, 3.47f, 0, .026f, Edge);
            b.Ring(.305f, .372f, .005f, .005f, Black);
            b.Ring(.301f, .308f, -.012f, .005f, Edge);
            b.Ring(.369f, .383f, .005f, -.018f, Copper);
            b.Ring(.383f, .395f, -.018f, -.018f, Ice);
            for (int i = 0; i < 24; i++)
            {
                b.Arc(i, 24, .88f, 1.27f, 1.35f, 0, 0, i % 3 == 0 ? Gold : Copper);
                b.Arc(i, 24, .97f, 1.37f, 3.31f, .005f, .005f, Metal);
                b.Arc(i, 24, .72f, 3.24f, 3.29f, 0, 0, Ice);
            }
            Part(face, "Plate / concentric armour", Own(b.Finish()));
        }

        Mesh Lock()
        {
            var b = new Lathe();
            b.Ring(.01f, .293f, -.012f, -.012f, Metal);
            b.Ring(.29f, .304f, -.012f, .005f, Copper);
            b.Ring(.27f, .285f, -.016f, -.016f, Gold);
            b.Ring(.07f, .11f, -.029f, -.015f, Edge);
            b.Ring(0, .07f, -.029f, -.029f, Black);
            b.Ring(.035f, .047f, -.031f, -.031f, Ice);
            for (int i = 0; i < 8; i++)
            {
                b.Arc(i, 8, .72f, .13f, .25f, -.016f, -.016f, Black);
                b.Arc(i, 8, .41f, .22f, .232f, -.018f, -.018f, Copper);
            }
            return Own(b.Finish());
        }

        Mesh BracePin()
        {
            var b = new Lathe();
            b.Ring(.038f, .031f, .125f, .095f, Copper);
            b.Ring(.031f, .021f, .095f, .082f, Edge);
            b.Ring(.021f, .021f, .082f, .017f, Black);
            b.Ring(.021f, .034f, .017f, .011f, Copper);
            b.Ring(.034f, .034f, .011f, -.005f, Gold);
            b.Ring(.034f, 0, -.005f, -.005f, Edge);
            return Own(b.Finish());
        }

        Mesh Nozzle(bool piston)
        {
            var b = new Lathe();
            float sign = piston ? -1 : 1;
            b.Ring(.019f, .043f, 0, 0, Edge);
            b.Ring(.043f, .037f, 0, .026f * sign, Metal);
            b.Ring(.037f, .036f, .026f * sign, .038f * sign, Slime);
            b.Ring(.036f, .022f, .038f * sign, .048f * sign, Edge);
            return Own(b.Finish());
        }

        sealed class Lathe
        {
            readonly List<Vector3> pos = new List<Vector3>();
            readonly List<Vector2> coords = new List<Vector2>();
            readonly List<int> faces = new List<int>();
            public void Ring(float a, float b, float y0, float y1, int pigment)
            {
                for (int i = 0; i < 48; i++) Arc(i, 48, 1, a, b, y0, y1, pigment);
            }
            public void Arc(int i, int n, float portion, float a, float b, float y0, float y1, int pigment)
            {
                float step = 2 * Mathf.PI / n;
                Vector3 x = Radial(step * (i + .5f - .5f * portion)), y = Radial(step * (i + .5f + .5f * portion));
                int j = pos.Count;
                pos.Add(x * a + Vector3.up * y0); pos.Add(x * b + Vector3.up * y1);
                pos.Add(y * b + Vector3.up * y1); pos.Add(y * a + Vector3.up * y0);
                for (int k = 0; k < 4; k++) coords.Add(Swatch(pigment));
                faces.Add(j); faces.Add(j + 1); faces.Add(j + 2);
                faces.Add(j); faces.Add(j + 2); faces.Add(j + 3);
            }
            public Mesh Finish()
            {
                var result = new Mesh();
                result.SetVertices(pos); result.SetUVs(0, coords); result.SetTriangles(faces, 0);
                result.RecalculateNormals();
                return result;
            }
        }

        public void Release()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Object.Destroy(item);
                else Object.DestroyImmediate(item);
            owned.Clear();
        }
    }
}
