using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // Fully dressed KINSHIP rig from tools/tripo/cabin-crew.py. The cabin
    // drives local pose and expression independently of the story playback.
    internal sealed class CabinActor : IDisposable
    {
        public Transform Root { get; }
        public float Height { get; }
        public Transform Bone(string suffix) => bones[suffix];
        public Vector3 FingerPad(bool left) => contacts[left ? 0 : 2]; // Finger12 local
        public Vector3 Heel(bool left) => contacts[left ? 1 : 3];      // Foot local

        readonly Vector3[] contacts;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Dictionary<string, int> expressions = new Dictionary<string, int>();
        readonly List<Object> owned = new List<Object>();
        readonly SkinnedMeshRenderer face;
        readonly Material eyes;
        static Texture2D[] suitMaps;
        static Texture2D detail;
        readonly Vector4 station;
        static int users;
        bool registered, disposed;

        public CabinActor(Transform parent, string id)
        {
            Root = Child(parent, "Crew." + id);
            try
            {
                var file = new Reader(ReadAsset(id));
                var lighting = new Reader(ReadAsset(id + ".light"), false);
                foreach (var post in CrewPost.Posts)
                {
                    if (post.Id != id) continue;
                    station = post.Standing ? new Vector4(1.91f,2.21f,.44f,1)
                        : new Vector4(post.Hip.x*.5f-.44f,2.14f,post.Hip.z-1.11f,1);
                    break;
                }
                int common = file.Get<int>();
                if (suitMaps == null)
                {
                    // The six shared maps live once at the front of Paul's file.
                    // Crew members may be constructed and released in any order.
                    var source = common > 0 ? file : new Reader(ReadAsset("paul"));
                    if (common == 0 && source.Get<int>() <= 0) throw new InvalidDataException("Missing suit maps");
                    var maps = new Texture2D[6];
                    try
                    {
                        for (int i = 0; i < maps.Length; i++)
                            maps[i] = source.Picture("Crew.suit." + i, i % 3 != 0);
                    }
                    catch
                    {
                        foreach (var map in maps) if (map) Object.Destroy(map);
                        throw;
                    }
                    suitMaps = maps;
                    detail = CabinRoom.Grain();
                }
                else file.Skip(common);
                users++;
                registered = true;
                Height = file.Get<float>();
                contacts = file.Array<Vector3>(4);

                // Build bind matrices in model space to keep millimetre contacts
                // accurate even when the cabin sits far from the flight origin.
                int count = file.Get<int>();
                var joints = new Transform[count];
                var bind = new Matrix4x4[count];
                var rest = new Matrix4x4[count];
                for (int i = 0; i < count; i++)
                {
                    string name = file.Text();
                    int above = file.Get<short>();
                    var position = file.Get<Vector3>();
                    var rotation = file.Get<Quaternion>();
                    var joint = joints[i] = Child(above < 0 ? Root : joints[above], name);
                    joint.localPosition = position;
                    joint.localRotation = rotation;
                    var local = Matrix4x4.TRS(position, rotation, Vector3.one);
                    rest[i] = above < 0 ? local : rest[above] * local;
                    bind[i] = rest[i].inverse;
                    bones.Add(name.Substring("Bip01 ".Length), joint);
                }

                var headMaps = new Texture2D[3];
                for (int i = 0; i < headMaps.Length; i++) headMaps[i] = Own(file.Picture(id + ".face." + i, i != 0));
                var look = BoardingSuitFigure.Looks[id];
                // Keep the black flight plates readable in the indirect cabin light.
                if (id == "paul")
                {
                    look.plate = new Color(.158f,.179f,.221f);
                    look.cloth = new Color(.106f,.126f,.147f);
                }
                var complexion = Surface(id + ".head", headMaps, 0, Color.white, 0);
                eyes = Finish(id + ".eyes", Color.white, 3);
                var iris = Own(Iris(id == "paul"));
                eyes.SetTexture("_BaseMap", iris);

                var weave = Surface(id + ".weave", suitMaps, 0, look.cloth, 1);
                weave.SetTextureScale("_BaseMap", new Vector2(3.2f, 3.2f));
                var armor = Surface(id + ".armor", suitMaps, 3, look.plate, 2);
                var lights = Lit(id + ".seams", Color.black, look.light * 1.21f);
                face = Skin(file, lighting, id + ".head", joints, bind, new[] { complexion, eyes });
                face.receiveShadows = false;
                Skin(file, lighting, id + ".suit", joints, bind, new[] { weave, armor, lights });
                if (!file.Done || !lighting.Done) throw new InvalidDataException("Trailing crew data for " + id);
            }
            catch { Dispose(); throw; }
        }

        // The cornea spans a 40 x 20 mm window in the fitted mesh. Let the
        // iris track the current key without dragging the canthi or eyebrows.
        public void Gaze(Vector2 direction)
        {
            Vector2 offset = new Vector2(-.047f * direction.x, -.092f * direction.y);
            eyes.SetTextureOffset("_BaseMap", offset);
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

        public void Shape(string name, float weight)
        {
            if (expressions.TryGetValue(name, out int index))
                face.SetBlendShapeWeight(index, Mathf.Clamp01(weight) * 100);
        }

        static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name) { layer = 30 };
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        T Own<T>(T value) where T : Object { owned.Add(value); return value; }

        Material Lit(string name, Color tint, Color fill)
        {
            var material = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name });
            material.SetColor("_BaseColor", tint);
            material.SetColor("_EmissionColor", fill);
            material.EnableKeyword("_EMISSION");
            return material;
        }

        Material Finish(string name, Color tint, int kind)
        {
            var m = Own(new Material(Resources.Load<Shader>("CabinPortrait")) { name = name });
            m.SetVector("_Tint", tint.linear);
            m.SetVector("_Station", station);
            m.SetTexture("_Detail", detail);
            m.SetFloat("_Kind", kind);
            return m;
        }

        Material Surface(string name, Texture2D[] maps, int first, Color tint, int kind)
        {
            var m = Finish(name, tint, kind);
            m.SetTexture("_BaseMap", maps[first]);
            m.SetTexture("_SurfaceNormal", maps[first + 1]);
            m.SetTexture("_SurfaceData", maps[first + 2]);
            return m;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Packed
        {
            public sbyte x, y, z, w;
            public Vector3 Direction => new Vector3(x, y, z).normalized;
        }

        SkinnedMeshRenderer Skin(Reader file, Reader lighting, string name, Transform[] joints, Matrix4x4[] bind, Material[] materials)
        {
            int count = file.Get<int>(), parts = file.Get<int>();
            if (count < 1 || count > 65535 || parts != materials.Length)
                throw new InvalidDataException("Invalid crew geometry for " + name);

            var mesh = Own(new Mesh { name = name });
            mesh.vertices = file.Array<Vector3>(count);
            mesh.colors32 = lighting.Array<Color32>(count);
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
                tangents[i] = new Vector4(axis.x, axis.y, axis.z, parts == 2 && tangent[i].w < 0 ? -1 : 1);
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
            mesh.subMeshCount = parts;
            for (int i = 0; i < parts; i++)
                mesh.SetIndices(file.Array<ushort>(file.Get<int>()), MeshTopology.Triangles, i, false);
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
                    expressions.Add(label, i);
                    for (int k = 0; k < n; k++) moved[at[k]] = Vector3.zero;
                }
            }
            var skin = Child(Root, name).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = joints;
            skin.rootBone = Root;
            skin.localBounds = new Bounds(Vector3.up * (.48f * Height), Vector3.one * (1.8f * Height));
            skin.quality = SkinQuality.Bone4;
            skin.sharedMaterials = materials;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mesh.UploadMeshData(true);
            return skin;
        }

        static byte[] ReadAsset(string id)
        {
            var file = Resources.Load<TextAsset>("TripoCrew/" + id);
            if (file == null) throw new FileNotFoundException(id);
            var data = file.bytes;
            Resources.UnloadAsset(file);
            return data;
        }

        // Same little-endian layout as the chapter reader. Vertex streams are
        // contiguous so each attribute can be copied without a per-float read.
        sealed class Reader
        {
            readonly byte[] data;
            int at;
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

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (Root) Object.Destroy(Root.gameObject);
            foreach (var item in owned) if (item) Object.Destroy(item);
            if (registered && --users == 0)
            {
                foreach (var map in suitMaps) if (map) Object.Destroy(map);
                suitMaps = null;
                if (detail) Object.Destroy(detail);
                detail = null;
            }
        }
    }
}
