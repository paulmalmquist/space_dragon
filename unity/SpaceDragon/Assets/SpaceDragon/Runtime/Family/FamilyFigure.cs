using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Family
{
    /// <summary>
    /// One fitted SCC1 actor per family member. The wardrobe, poses and gaze
    /// belong to each performance. Sharing those would move both actors.
    /// The weak cache releases the packed data when the last scene lets go.
    /// </summary>
    public sealed class FamilyFigure
    {
        static readonly Dictionary<string, WeakReference<FamilyFigure>> cast =
            new Dictionary<string, WeakReference<FamilyFigure>>();

        public static FamilyFigure For(string id)
        {
            id = FamilyMember.ById[id].Id;
            if (cast.TryGetValue(id, out var previous) && previous.TryGetTarget(out var figure)) return figure;
            figure = new FamilyFigure(id);
            cast[id] = new WeakReference<FamilyFigure>(figure);
            return figure;
        }

        public readonly struct Joint
        {
            public readonly string Name;
            public readonly int Parent;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            internal Joint(string name, int parent, Vector3 position, Quaternion rotation)
            {
                Name = name; Parent = parent; Position = position; Rotation = rotation;
            }
        }

        // Preserve detail in the black weave and plates under low light.
        public static Color SuitTint(Color tint) =>
            Mathf.Max(tint.r, Mathf.Max(tint.g, tint.b)) < .08f ? tint * 3.9f : tint;

        public FamilyMember Member { get; }
        public string Id => Member.Id;
        public float Height { get; }
        public IReadOnlyList<Joint> Joints { get; }
        public Vector3 FingerPad(bool left) => contacts[left ? 0 : 2];
        public Vector3 Heel(bool left) => contacts[left ? 1 : 3];
        readonly Vector3[] contacts;
        readonly byte[] data, light;
        readonly int pictures, portrait;
        readonly float millimetres;
        readonly Vector3 origin;

        FamilyFigure(string id)
        {
            Member = FamilyMember.ById[id];
            portrait = Member.Portrait;
            millimetres = 1000f / Member.FaceScale;
            data = ReadAsset(id);
            light = ReadAsset(id + ".light");
            var file = new Reader(data);
            file.Skip(file.Get<int>());
            Height = file.Get<float>();
            contacts = file.Array<Vector3>(4);
            var joints = new Joint[file.Get<int>()];
            var rest = new Matrix4x4[joints.Length];
            int eyes = 0;
            for (int i = 0; i < joints.Length; i++)
            {
                var joint = joints[i] = new Joint(file.Text(), file.Get<short>(), file.Get<Vector3>(), file.Get<Quaternion>());
                var local = Matrix4x4.TRS(joint.Position, joint.Rotation, Vector3.one);
                rest[i] = joint.Parent < 0 ? local : rest[joint.Parent] * local;
                if (joint.Name == "Bip01 LEye" || joint.Name == "Bip01 REye")
                {
                    origin += rest[i].MultiplyPoint3x4(Vector3.zero) * .5f;
                    eyes++;
                }
            }
            if (eyes != 2) throw new InvalidDataException("Missing portrait anchors for " + id);
            Joints = System.Array.AsReadOnly(joints);
            pictures = file.Position;
        }

        public void CheckWardrobe(byte[] expected)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            if (!new ReadOnlySpan<byte>(sha.ComputeHash(data)).SequenceEqual(expected))
                throw new InvalidDataException("Stale wardrobe for " + Id + ". Repack with tools/tripo/cabin-crew.py.");
        }

        // The six common suit textures occur once at the front of Paul's pack.
        public static Texture2D[] SuitMaps(Action<Object> keep)
        {
            var file = new Reader(For("paul").data);
            int size = file.Get<int>();
            int end = file.Position + size;
            var maps = new Texture2D[6];
            for (int i = 0; i < maps.Length; i++)
            {
                maps[i] = file.Picture("Crew.suit." + i, i % 3 != 0);
                keep(maps[i]);
            }
            if (file.Position != end) throw new InvalidDataException("Invalid shared suit maps");
            return maps;
        }

        public sealed class Model
        {
            public Texture2D[] Maps { get; } = new Texture2D[3];
            public Mesh Head { get; internal set; }
            public Mesh Suit { get; internal set; }
            public ushort[][] Pieces { get; } = new ushort[3][];
        }

        // Read the same fitted eyes, skull weights, expressions and tucked suit
        // in both scenes. A local mesh lets the chapter animate its seam and
        // reveal its armour while the cabin can upload and discard CPU copies.
        public Model Instantiate(Matrix4x4[] bind, Action<Object> keep, bool includeSuit = true)
        {
            var model = new Model();
            var file = new Reader(data, false);
            file.Skip(pictures);
            var lighting = new Reader(light, false);
            for (int i = 0; i < model.Maps.Length; i++)
            {
                model.Maps[i] = file.Picture(Id + ".face." + i, i != 0);
                keep(model.Maps[i]);
            }
            model.Head = Skin(file, lighting, Id + ".head", bind, keep, null);
            if (!includeSuit) return model;
            model.Suit = Skin(file, lighting, Id + ".suit", bind, keep, model.Pieces);
            if (!file.Done || !lighting.Done) throw new InvalidDataException("Trailing crew data for " + Id);
            return model;
        }

        internal Vector3 PortraitPoint(Vector3 point) => (point - origin) * millimetres;

        public void SetPortrait(Material face)
        {
            if (!face.HasProperty("_PortraitId")) return;
            face.SetFloat("_PortraitId", portrait);
            face.SetTexture("_PortraitMap", Resources.Load<Texture2D>("PortraitWeave"));
        }

        public Texture2D IrisMap() => Iris(Id == "paul");

        public static void Gaze(Material eyes, Vector2 direction)
        {
            eyes.SetTextureOffset("_BaseMap", new Vector2(-.047f * Mathf.Clamp(direction.x, -1, 1),
                -.092f * Mathf.Clamp(direction.y, -1, 1)));
        }

        static Texture2D Iris(bool hazel)
        {
            const int w = 256, h = 80;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true, false)
                { name = "Crew / Iris", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            var pixels = new Color32[w*h];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = ((i%w+.5f)/w-.5f)*64, y = ((i/w+.5f)/h-.5f)*20-.11f;
                float d = Mathf.Sqrt(x*x + y*y), a = Mathf.Atan2(y,x);
                float fibres = .5f + .17f*Mathf.Sin(31*a-d) + .13f*Mathf.Sin(77*a+d*.6f)
                    + .15f*Mathf.Cos(117*a+Mathf.Sin(12*a));
                Color dark = new Color(.059f,.048f,.056f);
                Color color = Color.Lerp(dark, hazel ? new Color(.42f,.39f,.30f) : new Color(.41f,.27f,.16f), fibres);
                color = Color.Lerp(new Color(.026f,.021f,.028f), color, Mathf.SmoothStep(0,1,(d-2.36f)/.36f));
                color = Color.Lerp(color,dark,Mathf.SmoothStep(0,1,(d-4.61f)/.92f));
                var white = Color.Lerp(new Color(.63f,.60f,.565f),new Color(.32f,.206f,.183f),Mathf.InverseLerp(5,13,d));
                color = Color.Lerp(color,white,Mathf.SmoothStep(0,1,(d-5.62f)/.68f));
                color *= Mathf.Lerp(1,.42f,Mathf.InverseLerp(-.5f,4.4f,y));
                float glint = Mathf.Exp(-((x-1.86f)*(x-1.86f)+(y-1.43f)*(y-1.43f))*1.32f);
                pixels[i] = x > 19 ? new Color(.095f,.057f,.05f)
                    : x < -19 ? new Color(.32f,.181f,.147f)
                    : color + new Color(.92f,.97f,1)*glint;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Packed
        {
            public sbyte x, y, z, w;
            public Vector3 Direction => new Vector3(x, y, z).normalized;
        }

        Mesh Skin(Reader file, Reader lighting, string name, Matrix4x4[] bind, Action<Object> keep, ushort[][] pieces)
        {
            int count = file.Get<int>(), parts = file.Get<int>();
            if (count < 1 || count > 65535 || parts != (pieces == null ? 2 : pieces.Length))
                throw new InvalidDataException("Invalid crew geometry for " + name);

            var mesh = new Mesh { name = name };
            keep(mesh);
            var positions = file.Array<Vector3>(count);
            mesh.vertices = positions;
            if (pieces == null)
            {
                for (int i = 0; i < count; i++) positions[i] = PortraitPoint(positions[i]);
                mesh.SetUVs(1, positions);
            }
            mesh.colors32 = lighting.Array<Color32>(count);
            Attributes(file, mesh, count, bind, pieces == null);
            mesh.subMeshCount = parts;
            for (int i = 0; i < parts; i++)
            {
                var triangles = file.Array<ushort>(file.Get<int>());
                if (pieces != null) pieces[i] = triangles;
                mesh.SetIndices(triangles, MeshTopology.Triangles, i, false);
            }
            mesh.RecalculateBounds();

            int shapes = file.Get<int>();
            if (shapes > 0)
            {
                var moved = new Vector3[count];
                for (int i = 0; i < shapes; i++)
                {
                    string label = file.Text();
                    int n = file.Get<int>();
                    var at = file.Array<ushort>(n);
                    var by = file.Array<Vector3>(n);
                    for (int k = 0; k < n; k++) moved[at[k]] = by[k];
                    mesh.AddBlendShapeFrame(label, 100, moved, null, null);
                    for (int k = 0; k < n; k++) moved[at[k]] = Vector3.zero;
                }
            }
            return mesh;
        }

        internal static void Attributes(Reader file, Mesh mesh, int count, Matrix4x4[] bind, bool signed)
        {
            var normal = file.Array<Packed>(count);
            var tangent = file.Array<Packed>(count);
            mesh.uv = file.Array<Vector2>(count);
            var indices = file.Array<byte>(4 * count);
            var influence = file.Array<byte>(4 * count);
            var normals = new Vector3[count];
            var tangents = new Vector4[count];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                normals[i] = normal[i].Direction;
                var axis = tangent[i].Direction;
                tangents[i] = new Vector4(axis.x, axis.y, axis.z, signed && tangent[i].w < 0 ? -1 : 1);
                int j = 4 * i;
                weights[i] = new BoneWeight
                {
                    boneIndex0 = indices[j], boneIndex1 = indices[j + 1],
                    boneIndex2 = indices[j + 2], boneIndex3 = indices[j + 3],
                    weight0 = influence[j] / 255f, weight1 = influence[j + 1] / 255f,
                    weight2 = influence[j + 2] / 255f, weight3 = influence[j + 3] / 255f
                };
            }
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.bindposes = bind;
            mesh.boneWeights = weights;
        }

        public static byte[] ReadAsset(string id)
        {
            var file = Resources.Load<TextAsset>("TripoCrew/" + id);
            if (file == null) throw new FileNotFoundException(id);
            var data = file.bytes;
            Resources.UnloadAsset(file);
            return data;
        }

        // Same little-endian layout as the chapter reader. Vertex streams are
        // contiguous so each attribute can be copied without a per-float read.
        internal sealed class Reader
        {
            readonly byte[] data;
            int at;
            public int Position => at;
            public bool Done => at == data.Length;
            public Reader(byte[] data, bool checkHeader = true)
            {
                this.data = data;
                if (checkHeader && Get<uint>() != 0x31434353) throw new InvalidDataException("Expected SCC1");
            }

            ReadOnlySpan<byte> Take(int length)
            {
                if (length < 0 || length > data.Length - at) throw new InvalidDataException("Short crew data");
                var slice = new ReadOnlySpan<byte>(data, at, length);
                at += length;
                return slice;
            }

            public void Skip(int size) => Take(size);
            public T Get<T>() where T : struct => MemoryMarshal.Read<T>(Take(Marshal.SizeOf<T>()));
            public T[] Array<T>(int n) where T : struct =>
                MemoryMarshal.Cast<byte, T>(Take(checked(n * Marshal.SizeOf<T>()))).ToArray();
            public string Text() => Encoding.UTF8.GetString(Array<byte>(Get<byte>()));

            public Texture2D Picture(string name, bool linear)
            {
                var bytes = Array<byte>(Get<int>());
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear)
                    { name = name, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                if (texture.LoadImage(bytes, true)) return texture;
                Object.Destroy(texture);
                throw new InvalidDataException("Bad crew map " + name);
            }
        }

    }
}
