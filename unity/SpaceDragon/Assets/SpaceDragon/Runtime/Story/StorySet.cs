using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// A finished place. Its lamps, bounce light and soft shadows were worked out
    /// beforehand and painted on. Live lights add to it: the moon, the pod, a glove.
    /// </summary>
    internal sealed class StorySet
    {
        public readonly Transform root;
        private readonly Dictionary<string, Material[]> looks = new Dictionary<string, Material[]>();
        private readonly Dictionary<string, MeshRenderer> parts = new Dictionary<string, MeshRenderer>();
        private readonly float range;              // the brightest light its pictures can hold
        private static readonly float[] Shine = { .06f, .42f, .74f };
        /// <summary>The palm crowns, when they are a piece of their own. They cast no live shadow. StoryShade draws their shade.</summary>
        public Vector3[] crownPoints; public int[] crownFaces;

        /// <param name="crown">Leaves higher than this become a piece of their own. Zero leaves them where they are.</param>
        public StorySet(string name, Transform parent, StoryPaint paint, bool castShadows, float response, string pictures = null, float range = 3, float crown = 0)
        {
            this.range = range;
            root = new GameObject("Story.set." + name).transform;
            root.SetParent(parent, false);
            var file = new StoryFiles.Reader(StoryFiles.Bytes(name + ".sds"), "SDT1");
            int count = file.One<int>();
            for (int g = 0; g < count; g++)
            {
                string part = file.Text();
                int verts = file.One<int>(), subs = file.One<int>();
                var mesh = new Mesh { name = name + "." + part, indexFormat = verts > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                var points = file.Many<Vector3>(verts); mesh.vertices = points;
                var small = file.Many<Small4>(verts);
                var normals = new Vector3[verts];
                for (int i = 0; i < verts; i++) normals[i] = new Vector3(small[i].x, small[i].y, small[i].z).normalized;
                mesh.normals = normals;
                var at = file.Many<ushort>(verts * 2);
                var uv = new Vector2[verts];
                for (int i = 0; i < verts; i++) uv[i] = new Vector2(at[i * 2] / 65535f, at[i * 2 + 1] / 65535f);
                mesh.uv = uv;
                mesh.subMeshCount = subs; bool split = crown > 0 && part == "leaves"; var high = split ? new List<int>[subs] : null;
                string sheet = pictures ?? name + "_" + part.Split('+')[0];      // "walls+hall" is painted on the same sheet as "walls"
                var glow = StoryFiles.Picture(sheet + "_l.jpg");
                var color = StoryFiles.Picture(sheet + "_c.jpg");
                var materials = new Material[subs];
                for (int s = 0; s < subs; s++)
                {
                    var faces = file.Many<int>(file.One<int>());
                    if (split) faces = Below(points, faces, crown, high[s] = new List<int>());
                    mesh.SetTriangles(faces, s, false);
                    materials[s] = paint.Lit($"{name}.{part}.{s}", Color.white * response, Color.white * range, Shine[s], 0, color, glow);
                }
                if (split) Piece(part + ".crowns", Crowns(mesh, high), materials, false);
                Piece(part, mesh, materials, castShadows);
            }

            void Piece(string part, Mesh mesh, Material[] materials, bool casts)
            {
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                paint.Keep(mesh);
                var piece = new GameObject(part);
                piece.transform.SetParent(root, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.CustomProvided;   // no second helping of ambient light
                var none = new MaterialPropertyBlock();
                none.CopySHCoefficientArraysFrom(new[] { new SphericalHarmonicsL2() });
                renderer.SetPropertyBlock(none);
                looks[part] = materials; parts[part] = renderer;
            }
        }

        /// <summary>The faces with a corner at or below a height. The others go into the list.</summary>
        private static int[] Below(Vector3[] points, int[] faces, float height, List<int> above)
        {
            var below = new List<int>(faces.Length);
            for (int i = 0; i < faces.Length; i += 3)
            {
                var to = points[faces[i]].y > height && points[faces[i + 1]].y > height && points[faces[i + 2]].y > height ? above : below;
                to.Add(faces[i]); to.Add(faces[i + 1]); to.Add(faces[i + 2]);
            }
            return below.ToArray();
        }

        private Mesh Crowns(Mesh whole, List<int>[] high)
        {
            Vector3[] points = whole.vertices, normals = whole.normals; var uv = whole.uv;
            var place = new int[points.Length]; var at = new List<Vector3>(); var out_ = new List<Vector3>(); var on = new List<Vector2>(); var all = new List<int>();
            foreach (var faces in high) for (int i = 0; i < faces.Count; i++)
            {
                int old = faces[i]; if (place[old] == 0) { at.Add(points[old]); out_.Add(normals[old]); on.Add(uv[old]); place[old] = at.Count; }
                all.Add(faces[i] = place[old] - 1);
            }
            var mesh = new Mesh { name = whole.name + ".crowns", indexFormat = at.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(at); mesh.SetNormals(out_); mesh.SetUVs(0, on); mesh.subMeshCount = high.Length;
            for (int s = 0; s < high.Length; s++) mesh.SetTriangles(high[s].ToArray(), s, false);
            crownPoints = at.ToArray(); crownFaces = all.ToArray();
            return mesh;
        }

        public MeshRenderer this[string part] => parts[part];

        /// <summary>Turns every baked lamp up or down together.</summary>
        public void Glow(Color tint)
        {
            foreach (var set in looks.Values) foreach (var look in set) look.SetColor("_EmissionColor", tint * range);
        }

        public void Swap(string part, Texture lit) { foreach (var look in looks[part]) look.SetTexture("_EmissionMap", lit); }
        /// <summary>Thin things such as blades of grass have a front on either side.</summary>
        public void BothSides() { foreach (var set in looks.Values) foreach (var look in set) look.SetFloat("_Cull", 0); }
        public void Response(float amount) { foreach (var set in looks.Values) foreach (var look in set) look.SetColor("_BaseColor", Color.white * amount); }
        public void Show(bool on) => root.gameObject.SetActive(on);
    }

    /// <summary>The night sky: six pictures the camera sees behind everything.</summary>
    internal sealed class StorySky
    {
        private static readonly string[] Names = { "px", "nx", "py", "ny", "pz", "nz" };
        public readonly Cubemap map;
        public readonly Material material;

        public StorySky(Camera lens, StoryPaint paint)
        {
            Color32[] First(string file, out int size)
            {
                var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                ImageConversion.LoadImage(picture, StoryFiles.Bytes(file), false);
                size = picture.width;
                var pixels = picture.GetPixels32();
                Object.Destroy(picture);
                return pixels;
            }
            var half = new ushort[256];
            for (int i = 0; i < 256; i++) half[i] = Mathf.FloatToHalf(Mathf.GammaToLinearSpace(i / 255f) * 3);
            for (int f = 0; f < 6; f++)
            {
                var from = First($"sky_{Names[f]}.png", out int size);
                if (map == null) map = paint.Keep(new Cubemap(size, TextureFormat.RGBAHalf, true) { name = "Story.sky", filterMode = FilterMode.Trilinear });
                // A cube wants its rows from the top. Pictures arrive from the bottom.
                var turned = new ushort[from.Length * 4];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var pixel = from[(size - 1 - y) * size + x];
                        int k = (y * size + x) * 4;
                        turned[k] = half[pixel.r]; turned[k + 1] = half[pixel.g]; turned[k + 2] = half[pixel.b]; turned[k + 3] = half[255];
                    }
                map.SetPixelData(turned, 0, (CubemapFace)f);
            }
            map.Apply(true, false);
            var source = RenderSettings.skybox;
            material = paint.Keep(new Material(source) { name = "Story.sky" });
            material.SetTexture("_Tex", map);
            material.SetColor("_Tint", new Color(.5f, .5f, .5f, .5f));
            material.SetFloat("_Exposure", 1);
            material.SetFloat("_Rotation", 0);
            var box = lens.GetComponent<Skybox>();
            if (box == null) box = lens.gameObject.AddComponent<Skybox>();
            box.material = material;
            lens.clearFlags = CameraClearFlags.Skybox;
        }
    }
}

namespace SpaceDragon.FirstContact
{
    /// <summary>Loose things: each a small mesh with its own picture, ready to be placed and moved.</summary>
    internal sealed class StoryProps
    {
        private sealed class Kind { public Mesh mesh; public Material[] looks; public int light = -1; }
        private readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>();
        private readonly StoryPaint paint;

        public StoryProps(StoryPaint paint)
        {
            this.paint = paint;
            var file = new StoryFiles.Reader(StoryFiles.Bytes("props.sds"), "SDP1");
            int count = file.One<int>();
            for (int g = 0; g < count; g++)
            {
                string name = file.Text();
                int verts = file.One<int>(), subs = file.One<int>();
                var mesh = paint.Keep(new Mesh { name = "prop." + name });
                mesh.vertices = file.Many<Vector3>(verts);
                var small = file.Many<Small4>(verts);
                var normals = new Vector3[verts];
                for (int i = 0; i < verts; i++) normals[i] = new Vector3(small[i].x, small[i].y, small[i].z).normalized;
                mesh.normals = normals;
                var at = file.Many<ushort>(verts * 2);
                var uv = new Vector2[verts];
                for (int i = 0; i < verts; i++) uv[i] = new Vector2(at[i * 2] / 65535f, at[i * 2 + 1] / 65535f);
                mesh.uv = uv;
                var faces = new List<int[]>(); var looks = new List<Material>();
                var kind = new Kind { mesh = mesh };
                var picture = StoryFiles.Picture($"prop_{name}.jpg");
                float[] shine = { .12f, .45f, .80f };
                for (int s = 0; s < subs; s++)
                {
                    var part = file.Many<int>(file.One<int>());
                    if (part.Length == 0) continue;
                    faces.Add(part);
                    if (s == 3) { kind.light = looks.Count; looks.Add(paint.Lit($"prop.{name}.light", Color.black, Color.white, .5f)); }
                    else looks.Add(paint.Flat($"prop.{name}.{s}", Color.white, shine[s], 0, picture));
                }
                mesh.subMeshCount = faces.Count;
                for (int s = 0; s < faces.Count; s++) mesh.SetTriangles(faces[s], s, false);
                mesh.RecalculateBounds();
                kind.looks = looks.ToArray();
                kinds[name] = kind;
            }
        }

        public Transform Make(string kind, Transform parent, bool ownLight = false) => Make(kind, parent, out _, ownLight);

        public Transform Make(string name, Transform parent, out Material light, bool ownLight = false)
        {
            var kind = kinds[name];
            var thing = new GameObject("Story." + name);
            thing.transform.SetParent(parent, false);
            thing.AddComponent<MeshFilter>().sharedMesh = kind.mesh;
            var looks = (Material[])kind.looks.Clone();
            if (ownLight && kind.light >= 0) looks[kind.light] = paint.Keep(new Material(looks[kind.light]));
            light = kind.light >= 0 ? looks[kind.light] : null;
            thing.AddComponent<MeshRenderer>().sharedMaterials = looks;
            return thing.transform;
        }

        public Material Light(string name) => kinds[name].looks[kinds[name].light];
    }
}
