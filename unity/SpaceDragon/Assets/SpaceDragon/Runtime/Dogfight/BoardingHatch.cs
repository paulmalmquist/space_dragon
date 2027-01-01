using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// The belly of the spacecraft, in metres. The outer sill is at y=0, with
    /// +Y into the ship. Presentation only. No colliders or boarding decisions.
    /// </summary>
    public sealed class BoardingHatch
    {
        public Transform Root { get; }
        public const float GripY = -.68f;
        public static float GripHalfWidth(float height) => Mathf.Clamp(.27f * height, .18f, .39f);

        const float RailX = .68f, RailY = -.18f;
        readonly Transform[] shutters = new Transform[2], arms = new Transform[2], grips = new Transform[2];
        readonly List<Object> owned = new List<Object>();
        readonly Material alloy;
        float gripX = .32f, lastOpen = -1, lastCapture = -1, lastExtension = -1;
        float? lastGripY;

        public BoardingHatch(Transform parent, Vector3 offset, Material lit)
        {
            Root = new GameObject("Dragon / boarding bay").transform;
            Root.SetParent(parent, false);
            Root.localPosition = offset;
            try
            {
                alloy = Finish(lit);
                Part("Armoured sill", Own(Housing()));
                Mesh door = Own(Shutter()), struts = Own(Struts()), grip = Own(Grip());
                for (int i = 0; i < 2; i++)
                {
                    string side = i == 0 ? "Port " : "Starboard ";
                    shutters[i] = Part(side + "shutter", door);
                    if (i == 0) shutters[i].localRotation = Quaternion.AngleAxis(180, Vector3.up);
                    arms[i] = Part(side + "cradle cylinders", struts);
                    arms[i].localPosition = new Vector3(i == 0 ? -RailX : RailX, RailY, 0);
                    grips[i] = Part(side + "handhold", grip);
                }
                Present(0, 0);
            }
            catch { Release(); throw; }
        }

        public void Fit(float height)
        {
            gripX = GripHalfWidth(height);
            lastExtension = -1;
        }

        /// <summary>Open the shutters, signal the returning suit, extend both grips.
        /// While the passenger is held in the bay, supply the height of the palms
        /// relative to the sill. The cradle then travels vertically with the suit.</summary>
        public void Present(float open, float capture, float extension = 0, float? localGripY = null)
        {
            open = Mathf.Clamp01(open);
            capture = Mathf.Clamp01(capture);
            extension = Mathf.Clamp01(extension) * open;
            if (open != lastOpen || capture != lastCapture)
            {
                // The lights go from dark to amber on release, then cyan on receipt.
                alloy.SetTextureOffset("_BaseMap", new Vector2(0, Mathf.Lerp(open, 2, capture) / 3));
                for (int i = 0; i < 2; i++)
                {
                    // Nested blades concertina into the pockets behind the sill.
                    shutters[i].localPosition = Vector3.right * ((i == 0 ? -.59f : .59f) * open);
                    shutters[i].localScale = new Vector3(1 - .8f * open, 1, 1);
                }
                lastOpen = open;
                lastCapture = capture;
            }
            if (open <= .93f) localGripY = null;
            if (extension == lastExtension && lastGripY == localGripY) return;
            for (int i = 0; i < 2; i++)
            {
                // Two short pistons pivot about the fixed rail. The grip itself stays
                // parallel to the keel throughout the stroke, even while banking.
                bool outboard = localGripY.HasValue || extension > .005f;
                if (outboard != arms[i].gameObject.activeSelf)
                {
                    arms[i].gameObject.SetActive(outboard);
                    grips[i].gameObject.SetActive(outboard);
                }
                if (!outboard) continue;
                float y = localGripY.HasValue ? Mathf.Clamp(localGripY.Value, GripY, .64f) : GripY;
                Vector3 end = new Vector3(i == 0 ? -gripX : gripX, y, 0);
                Vector3 stroke = (end - arms[i].localPosition) * (localGripY.HasValue ? 1 : extension);
                arms[i].localRotation = Quaternion.FromToRotation(Vector3.down, stroke);
                arms[i].localScale = new Vector3(1, stroke.magnitude, 1);
                grips[i].localPosition = arms[i].localPosition + stroke;
            }
            lastExtension = extension;
            lastGripY = localGripY;
        }

        Transform Part(string name, Mesh mesh)
        {
            var part = new GameObject(name);
            part.transform.SetParent(Root, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = alloy;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        // A tiny linear trim atlas. Every face samples a column centre. The same
        // UV offset moves base and emission between the three status rows in URP Lit.
        const int Seal = 0, Plate = 1, Edge = 2, Brass = 3, Lamp = 4;
        Material Finish(Material source)
        {
            Color[] colours = {
                new Color(.012f,.016f,.023f), new Color(.083f,.105f,.14f),
                new Color(.28f,.34f,.39f), new Color(.48f,.19f,.048f),
                new Color(.08f,.04f,.02f), new Color(1,.31f,.025f), new Color(.06f,.83f,1)
            };
            Texture2D Trim(bool lit)
            {
                var tex = Own(new Texture2D(5, 3, TextureFormat.RGBA32, false, true) {
                    name = lit ? "Hatch emission" : "Hatch alloy", wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                });
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i <= Lamp; i++)
                    {
                        Color tint = colours[i == Lamp ? Lamp + row : i];
                        if (lit && i != Lamp) tint *= .08f;
                        tint.a = 1;
                        tex.SetPixel(i, row, tint);
                    }
                tex.Apply(false, true);
                return tex;
            }
            var paint = Own(new Material(source) { name = "Boarding bay", shaderKeywords = System.Array.Empty<string>() });
            foreach (string property in paint.GetTexturePropertyNames()) paint.SetTexture(property, null);
            paint.SetTextureScale("_BaseMap", Vector2.one);
            paint.SetTexture("_BaseMap", Trim(false));
            paint.SetTexture("_EmissionMap", Trim(true));
            paint.SetColor("_BaseColor", Color.white);
            paint.SetColor("_EmissionColor", Color.white * 1.6f);
            paint.SetFloat("_Metallic", .55f);
            paint.SetFloat("_Smoothness", .46f);
            paint.EnableKeyword("_EMISSION");
            return paint;
        }

        static Mesh Housing()
        {
            var b = new Builder();
            // The upper fairing meets the narrower chest. Step down through a
            // machined edge and rubber gasket to a deep, dark octagonal well.
            var mount = Loop(.38f, .48f, .99f, .14f);
            var crown = Loop(.48f, .68f, .76f, .18f);
            var shoulder = Loop(.76f, .91f, .14f, .22f);
            var skirt = Loop(.76f, .91f, .03f, .22f);
            var rim = Loop(.715f, .865f, -.042f, .19f);
            var throat = Loop(.58f, .73f, -.042f, .15f);
            var inner = Loop(.58f, .73f, .43f, .15f);
            var back = Loop(.445f, .62f, .715f, .16f);
            b.Band(mount, crown, Seal);
            System.Array.Reverse(mount);
            b.Face(mount, Plate);
            b.Band(crown, shoulder, Plate);
            b.Band(shoulder, skirt, Seal);
            b.Band(skirt, rim, Edge);
            b.Band(rim, throat, Plate);
            b.Band(throat, inner, Seal);
            b.Band(inner, back, Plate);
            b.Face(back, Seal);
            for (int s = -1; s <= 1; s += 2)
            {
                // Separate raised bezels and lamps leave dark breaks at the four corners.
                float x = s * RailX;
                b.Rod(x, RailY, 0, .031f, .49f, Edge);
                b.Rod(x, RailY, 0, .034f, .29f, Seal);
                b.Tile(s * .62f, 0, .025f, .385f, -.055f, Lamp);
                b.Tile(s * .455f, 0, .025f, .36f, .68f, Lamp);
                for (int t = -1; t <= 1; t += 2)
                {
                    b.Tile(x, t * .46f, .069f, .062f, -.215f, Plate, .196f);
                    b.Rod(x, RailY, t * .38f, .04f, .026f, Brass);
                    b.Tile(s * .36f, t * .798f, .091f, .042f, -.066f, Brass);
                    // Inward arrows at both ends of the sill.
                    float z = t * .80f;
                    b.Quad(new Vector3(0, -.061f, z - t * .058f), new Vector3(s * .226f, -.061f, z + t * .021f),
                        new Vector3(s * .226f, -.061f, z + t * .060f), new Vector3(0, -.061f, z - t * .019f), Lamp, t != s);
                    // A pair of split V's on the vertical faces stay visible when the
                    // returning flyer is too low in the frame to see the rim itself.
                    float end = t * .912f;
                    b.Quad(new Vector3(0, .035f, end), new Vector3(s * .185f, .09f, end),
                        new Vector3(s * .185f, .135f, end), new Vector3(0, .08f, end), Lamp, t != s);
                    b.Rod(s * .255f, .08f, t * .91f, .047f, .016f, Lamp);
                }
            }
            return b.Mesh("Hatch / fairing and rails");
        }

        static Mesh Shutter()
        {
            var b = new Builder();
            b.Tile(.296f, 0, .296f, .74f, .069f, Seal, .04f);
            for (int i = 0; i < 3; i++)
                b.Tile(.106f + .186f * i, 0, .087f, .73f, .042f, Plate);
            b.Tile(.055f, 0, .019f, .29f, .027f, Lamp);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tile(.165f, s * .47f, .139f, .055f, .021f, Edge);
                b.Tile(.36f, s * .47f, .046f, .055f, .021f, Brass);
            }
            return b.Mesh("Hatch / nested armour");
        }

        static Mesh Struts()
        {
            var b = new Builder();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tile(0, s * .21f, .034f, .035f, -.55f, Plate, .55f);
                b.Tile(0, s * .21f, .023f, .024f, -1, Edge, .46f);
                b.Tile(0, s * .21f, .037f, .039f, -.58f, Lamp, .055f);
            }
            return b.Mesh("Hatch / receiving struts");
        }

        static Mesh Grip()
        {
            var b = new Builder();
            b.Rod(0, 0, 0, .024f, .21f, Brass);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rod(0, 0, s * .21f, .053f, .037f, Plate);
                b.Rod(0, 0, s * .248f, .035f, .006f, Lamp);
                b.Rod(0, 0, s * .149f, .032f, .02f, Lamp);
            }
            return b.Mesh("Hatch / grab bar");
        }

        static Vector3[] Loop(float x, float z, float y, float cut) => new[] {
            new Vector3(cut-x,y,-z), new Vector3(x-cut,y,-z), new Vector3(x,y,cut-z), new Vector3(x,y,z-cut),
            new Vector3(x-cut,y,z), new Vector3(cut-x,y,z), new Vector3(-x,y,z-cut), new Vector3(-x,y,cut-z)
        };

        // Build once. Each rigid group is a single opaque draw with flat-shaded facets.
        sealed class Builder
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> indices = new List<int>();
            void Vertex(Vector3 v, int tint) { points.Add(v); uv.Add(new Vector2((tint + .5f) / 5, 1f / 6)); }
            void Triangle(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int tint, bool reverse = false)
            {
                int start = points.Count;
                Vertex(a, tint); Vertex(reverse ? d : b, tint); Vertex(c, tint); Vertex(reverse ? b : d, tint);
                Triangle(start, start+1, start+2); Triangle(start, start+2, start+3);
            }
            public void Band(Vector3[] a, Vector3[] b, int tint)
            {
                for (int i = 0; i < a.Length; i++)
                {
                    int j = (i+1) % a.Length;
                    Quad(a[i], a[j], b[j], b[i], tint);
                }
            }
            public void Face(Vector3[] v, int tint)
            {
                int start = points.Count;
                foreach (var p in v) Vertex(p, tint);
                for (int i = 2; i < v.Length; i++) Triangle(start, start+i-1, start+i);
            }
            public void Tile(float x, float z, float w, float l, float y, int tint, float depth = .031f)
            {
                Vector3[] a = Loop(w, l, y, Mathf.Min(w,l) * .42f);
                Vector3[] b = new Vector3[8];
                for (int i = 0; i < 8; i++)
                {
                    a[i] += new Vector3(x, 0, z);
                    b[i] = a[i] + Vector3.up * depth;
                }
                Face(a, tint); Band(b, a, tint);
                System.Array.Reverse(b); Face(b, tint);
            }
            public void Rod(float x, float y, float z, float radius, float halfLength, int tint)
            {
                Vector3[] a = new Vector3[8], b = new Vector3[8];
                for (int i = 0; i < 8; i++)
                {
                    float angle = Mathf.PI * .25f * i;
                    a[i] = new Vector3(x + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle), z + halfLength);
                    b[i] = a[i] - Vector3.forward * (2 * halfLength);
                }
                Face(a, tint); Band(b, a, tint);
                System.Array.Reverse(b); Face(b, tint);
            }
            public Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(points);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        T Own<T>(T asset) where T : Object { owned.Add(asset); return asset; }

        public void Release()
        {
            if (Root != null) Dispose(Root.gameObject);
            foreach (Object asset in owned) if (asset != null) Dispose(asset);
            owned.Clear();
        }

        static void Dispose(Object asset)
        {
            if (Application.isPlaying) Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }
    }
}
