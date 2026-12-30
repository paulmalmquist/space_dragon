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

        // Keep a continuous colour across the knitted base and its flexible
        // reinforcement. No second metal layer at elbows, shoulders or knees.
        public static Color FabricColor(FamilyMember member, bool panel)
        {
            var cloth = SuitTint(member.Cloth);
            var face = SuitTint(member.Plate);
            var color = Color.Lerp(cloth, face, panel ? .82f : .19f);
            color.a = 1;
            return color;
        }

        public static void FitFabric(Material material, FamilyMember member, bool panel)
        {
            material.SetColor("_BaseColor", FabricColor(member, panel));
            material.DisableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Metallic", .025f);
            material.SetFloat("_Smoothness", panel ? .36f : .26f);
            material.SetFloat("_BumpScale", panel ? .46f : .70f);
        }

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
            float scale = Member.BodyScale;
            millimetres = 1000f / (Member.FaceScale * scale);
            data = ReadAsset(id);
            light = ReadAsset(id + ".light");
            var file = new Reader(data);
            file.Skip(file.Get<int>());
            float crown = file.Get<float>() * scale;
            contacts = file.Array<Vector3>(4);
            for (int i = 0; i < contacts.Length; i++) contacts[i] *= scale;
            var joints = new Joint[file.Get<int>()];
            var rest = new Matrix4x4[joints.Length];
            int eyes = 0;
            for (int i = 0; i < joints.Length; i++)
            {
                var joint = joints[i] = new Joint(file.Text(), file.Get<short>(), file.Get<Vector3>() * scale, file.Get<Quaternion>());
                var local = Matrix4x4.TRS(joint.Position, joint.Rotation, Vector3.one);
                rest[i] = joint.Parent < 0 ? local : rest[joint.Parent] * local;
                if (joint.Name == "Bip01 LEye" || joint.Name == "Bip01 REye")
                {
                    origin += rest[i].MultiplyPoint3x4(Vector3.zero) * .5f;
                    eyes++;
                }
            }
            if (eyes != 2) throw new InvalidDataException("Missing portrait anchors for " + id);
            Height = Member == FamilyMember.Luke
                ? FitHead(new Vector3(0, crown, 0)).y : crown;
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
            => Instantiate(bind, keep, includeSuit, false);

        public bool HasLooseHair => Member == FamilyMember.Maria || Member == FamilyMember.Lyla || Member == FamilyMember.Luna;

        // The optional last joint is a second copy of the head bind pose.
        // It belongs only to the hair renderer, never to a stored skeleton.
        public Model Instantiate(Matrix4x4[] bind, Action<Object> keep, bool includeSuit, bool movingTips)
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
            model.Head = Skin(file, lighting, Id + ".head", bind, keep, null, movingTips);
            if (!includeSuit) return model;
            model.Suit = Skin(file, lighting, Id + ".suit", bind, keep, model.Pieces);
            if (!file.Done || !lighting.Done) throw new InvalidDataException("Trailing crew data for " + Id);
            return model;
        }

        internal Vector3 PortraitPoint(Vector3 point) => (point - origin) * millimetres;

        // Luke at five and a half. Work around the eyes in the exact same
        // anatomical coordinates as the portrait material. Keep the crown
        // full as the body shortens, round the cheeks and soften the chin.
        // A smooth transition back to the original neck preserves the seal.
        Vector3 FitHead(Vector3 point)
        {
            var p = PortraitPoint(point);
            if (p.y <= -124) return point;
            float side = Mathf.Abs(p.x);
            float skull = Mathf.SmoothStep(0, 1, (p.y + 124) / 72);
            float front = Mathf.SmoothStep(0, 1, (p.z + 72) / 52);
            float cheek = front * Bell(side - 47, 26) * Bell(p.y + 44, 34);
            float nose = front * Bell(side, 18) * Bell(p.y + 33, 22);
            float lower = Mathf.SmoothStep(0, 1, (-p.y - 10) / 60);
            float lid = front * Bell(side - 32, 21) * Bell(p.y, 13);

            p.x *= 1 + skull * (.123f + .066f * cheek);
            p.y *= 1 + skull * (.105f + .058f * lid - .142f * lower * front);
            p.z += skull * (Mathf.Min(0, p.z) * .09f + 5.6f * cheek - 3.6f * nose);
            return origin + p / millimetres;
        }

        static float Bell(float distance, float width)
        {
            float t = distance / width;
            return Mathf.Exp(-t * t);
        }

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
            // The two eye patches share a 64 x 20 mm chart. The lids use
            // separate strips beyond +/-19 mm, and the gaze offset moves the
            // iris with respect to the aperture. Keep some reflected detail
            // after downsampling the iris to only a few pixels in a wide shot.
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = ((i%w+.5f)/w-.5f)*64, y = ((i/w+.5f)/h-.5f)*20+.39f;
                float d = Mathf.Sqrt(x*x + y*y), a = Mathf.Atan2(y,x);
                float ridge = Mathf.Sin(29*a+d*.67f)+.67f*Mathf.Cos(51*a-d*1.4f);
                float fibre = .51f+.084f*ridge+.063f*Mathf.Sin(107*a+.55f*ridge)
                    +.042f*Mathf.Sin(159*a+d*1.8f);
                float ring = Mathf.SmoothStep(0,1,(d-2.14f)/.48f);
                float edge = Mathf.SmoothStep(0,1,(d-4.77f)/.65f);
                float light = Mathf.InverseLerp(3,-3,y);
                var ground = hazel ? new Color(.30f,.27f,.21f) : new Color(.30f,.19f,.132f);
                var fleck = hazel ? new Color(.47f,.42f,.30f) : new Color(.445f,.311f,.20f);
                var stroma = Color.Lerp(ground,fleck,fibre+.22f*light);
                stroma *= .71f+.30f*light+.09f*ridge;
                var iris = Color.Lerp(new Color(.045f,.037f,.045f),stroma,ring);
                iris = Color.Lerp(iris,new Color(.095f,.069f,.060f),edge);

                float warmth = Mathf.SmoothStep(0,1,(Mathf.Abs(x)-4.9f)/7);
                var sclera = Color.Lerp(new Color(.62f,.592f,.56f),new Color(.33f,.227f,.196f),warmth);
                var color = Color.Lerp(iris,sclera,Mathf.SmoothStep(0,1,(d-5.34f)/.62f));
                color *= Mathf.Lerp(1,.57f,Mathf.InverseLerp(.1f,4.8f,y));

                // A broad, dim window and a tighter glint survive mip filtering.
                float sky = Mathf.Exp(-(.18f*(x-.55f)*(x-.55f)+.76f*(y-1.38f)*(y-1.38f)));
                float shine = Mathf.Exp(-(1.14f*(x-1.68f)*(x-1.68f)+1.65f*(y-1.19f)*(y-1.19f)));
                color += new Color(.10f,.13f,.15f)*sky + new Color(.84f,.89f,.91f)*shine;
                pixels[i] = x>19 ? new Color(.128f,.075f,.072f)
                    : x< -19 ? new Color(.42f,.256f,.227f) : color;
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

        Mesh Skin(Reader file, Reader lighting, string name, Matrix4x4[] bind, Action<Object> keep, ushort[][] pieces, bool movingTips = false)
        {
            int count = file.Get<int>(), parts = file.Get<int>();
            if (count < 1 || count > 65535 || parts != (pieces == null ? 2 : pieces.Length))
                throw new InvalidDataException("Invalid crew geometry for " + name);

            var mesh = new Mesh { name = name };
            keep(mesh);
            var positions = file.Array<Vector3>(count);
            var scale = Member.BodyScale;
            bool tailor = pieces == null && Member == FamilyMember.Luke;
            if (scale != 1)
                for (int i = 0; i < count; i++) positions[i] *= scale;
            // Preserve the undeformed UV1 chart for the eye, lip and hair
            // masks. Every expression must pass through the same fit as rest.
            Vector3[] fitted = null;
            if (tailor)
            {
                fitted = new Vector3[count];
                for (int i = 0; i < count; i++) fitted[i] = FitHead(positions[i]);
            }
            mesh.vertices = fitted ?? positions;
            if (pieces == null)
            {
                var chart = tailor ? new Vector3[count] : positions;
                for (int i = 0; i < count; i++) chart[i] = PortraitPoint(positions[i]);
                mesh.SetUVs(1, chart);
            }
            var masks = lighting.Array<Color32>(count);
            mesh.colors32 = masks;
            Attributes(file, mesh, count, bind, pieces == null);
            if (pieces == null && HasLooseHair) FitLocks(mesh, positions, masks, bind, movingTips);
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
                    for (int k = 0; k < n; k++)
                    {
                        int vertex = at[k];
                        moved[vertex] = tailor
                            ? FitHead(positions[vertex] + by[k] * scale) - fitted[vertex]
                            : by[k] * scale;
                    }
                    mesh.AddBlendShapeFrame(label, 100, moved, null, null);
                    for (int k = 0; k < n; k++) moved[at[k]] = Vector3.zero;
                }
            }
            return mesh;
        }

        // The armature was fitted in a T pose. At the back of the head
        // its nearest bones include the upper arms. Keep the locks from
        // stretching with a reach. The root follows the head, the ends
        // either settle on the upper back or use a simulated tip joint.
        void FitLocks(Mesh mesh, Vector3[] points, Color32[] masks, Matrix4x4[] bind, bool moving)
        {
            int Find(string name)
            {
                for (int i = 0; i < Joints.Count; i++)
                    if (Joints[i].Name == name) return i;
                throw new InvalidDataException("Missing hair anchor " + name);
            }
            int head = Find("Bip01 Head");
            int anchor = Member == FamilyMember.Maria ? Find("Bip01 Spine2") : Find("Bip01 Neck");
            if (moving)
            {
                anchor = bind.Length;
                var extended = new Matrix4x4[anchor + 1];
                bind.CopyTo(extended, 0);
                extended[anchor] = bind[head];
                mesh.bindposes = extended;
            }

            var weights = mesh.boneWeights;
            // Merge the extra influence before selecting the strongest four.
            // Dropping the original weights at a hard boundary creases the
            // side of a long lock when its owner leans over a console.
            var ids = new int[5];
            var mix = new float[5];
            for (int i = 0; i < points.Length; i++)
            {
                if (masks[i].g < 128) continue;
                // Coordinates are relative to the eyes in adult-scale mm.
                var p = points[i];
                float free;
                if (Member == FamilyMember.Maria)
                {
                    free = Mathf.SmoothStep(0, .94f, (-p.y - 12) / 219)
                        * Mathf.SmoothStep(0, 1, (-p.z - 100) / 101);
                }
                else if (Member == FamilyMember.Lyla)
                {
                    if (p.z > -90 || Mathf.Abs(p.x) < 65) continue;
                    free = Mathf.SmoothStep(0, .87f, (45 - p.y) / 148)
                        * Mathf.SmoothStep(0, 1, (Mathf.Abs(p.x) - 65) / 59);
                }
                else
                {
                    if (p.z > -194) continue;
                    free = Mathf.SmoothStep(0, .89f, (-p.z - 194) / 130);
                }
                if (!moving && Member != FamilyMember.Maria) free *= .32f;
                if (free <= 0) continue;
                var w = weights[i];
                ids[0] = w.boneIndex0; ids[1] = w.boneIndex1;
                ids[2] = w.boneIndex2; ids[3] = w.boneIndex3; ids[4] = anchor;
                mix[0] = w.weight0 * (1-free); mix[1] = w.weight1 * (1-free);
                mix[2] = w.weight2 * (1-free); mix[3] = w.weight3 * (1-free); mix[4] = 0;
                mix[System.Array.IndexOf(ids, anchor)] += free;
                System.Array.Sort(mix, ids);
                float sum = mix[4] + mix[3] + mix[2] + mix[1];
                weights[i] = new BoneWeight {
                    boneIndex0 = ids[4], boneIndex1 = ids[3], boneIndex2 = ids[2], boneIndex3 = ids[1],
                    weight0 = mix[4]/sum, weight1 = mix[3]/sum, weight2 = mix[2]/sum, weight3 = mix[1]/sum
                };
            }
            mesh.boneWeights = weights;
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
