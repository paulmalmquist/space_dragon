// Hand-written stand-ins for the part of UnityEngine that chapter one needs in order to play
// without an Editor: a tree of transforms, meshes that remember what they were given, a clock
// and saved numbers. ../../dogfight-statetest/Shim/UnityMathShim.cs supplies the math, and
// QuietShim.cs beside this file supplies everything that is only seen or heard.
//
// What it is not: Unity. Nothing is skinned, drawn, lit, heard, imported or simulated. A run
// here proves what the story's own code does to its own bones. It does not replace the player.
// Keep it small. Add a member only when the story needs it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool inactive = false) where T : class
        {
            var all = new List<T>();
            void Look(Transform at)
            {
                if (!inactive && !at.gameObject.activeSelf) return;
                all.AddRange(at.gameObject.Parts.OfType<T>());
                foreach (var child in at.Children) Look(child);
            }
            Look(transform);
            return all.ToArray();
        }
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour
    {
        // The meter calls Start and Update itself. A side routine is only the player's camera.
        public Coroutine StartCoroutine(System.Collections.IEnumerator routine) => new Coroutine();
    }
    public class Coroutine { }
    public class YieldInstruction { }
    public class WaitForEndOfFrame : YieldInstruction { }

    public sealed partial class GameObject : Object
    {
        internal readonly List<Component> Parts = new List<Component>();
        public Transform transform { get; }
        public bool activeSelf { get; private set; } = true;
        public int layer;
        public string tag;
        public Scene scene => default;
        public GameObject(string name)
        {
            this.name = name; transform = new Transform { gameObject = this, name = name };
            Parts.Add(transform); Last = this; All?.Add(this);
        }
        /// <summary>The newest object, which is how the meter finds the chapter that just opened.</summary>
        public static GameObject Last { get; private set; }
        /// <summary>Every object made since a check set this. Left empty, nothing is kept.</summary>
        public static List<GameObject> All;
        public static GameObject Find(string name) => All?.Find(one => one.activeSelf && one.name == name);
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new()
        {
            var part = new T { gameObject = this, name = name };
            Parts.Add(part);
            return part;
        }
        public T GetComponent<T>() where T : class => Parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool inactive = false) where T : class => transform.GetComponentsInChildren<T>(inactive);
    }
    public struct Scene
    {
        /// <summary>What the scene already held before the story opened: the meter puts one empty house here.</summary>
        public static readonly List<GameObject> Roots = new List<GameObject>();
        public GameObject[] GetRootGameObjects() => Roots.ToArray();
    }

    /// <summary>A place, a turn and a size, seen from the parent. World values are worked out when asked for.</summary>
    public sealed class Transform : Component
    {
        internal readonly List<Transform> Children = new List<Transform>();
        public new Transform transform => this;
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;

        public void SetParent(Transform above, bool worldPositionStays = true)
        {
            Vector3 at = position; Quaternion turn = rotation;
            parent?.Children.Remove(this);
            parent = above;
            above?.Children.Add(this);
            if (worldPositionStays) SetPositionAndRotation(at, turn);
        }

        // Sizes here are even or belong to things without children, so a size never has to lean.
        private void World(out Vector3 at, out Quaternion turn, out Vector3 size)
        {
            if (parent == null) { at = localPosition; turn = localRotation; size = localScale; return; }
            parent.World(out Vector3 above, out Quaternion by, out Vector3 big);
            at = above + by * Vector3.Scale(big, localPosition);
            turn = Quaternion.Normalize(by * localRotation);
            size = Vector3.Scale(big, localScale);
        }

        public Quaternion rotation
        {
            get { World(out _, out Quaternion turn, out _); return turn; }
            set => localRotation = Quaternion.Normalize(parent == null ? value : Quaternion.Inverse(parent.rotation) * value);
        }
        public Vector3 position
        {
            get { World(out Vector3 at, out _, out _); return at; }
            set => localPosition = parent == null ? value : parent.InverseTransformPoint(value);
        }
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
        public Vector3 eulerAngles
        {
            get
            {
                Vector3 ahead = forward, side = right;
                float yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(Mathf.Clamp(ahead.y, -1, 1)) * Mathf.Rad2Deg;
                Quaternion level = Quaternion.Euler(pitch, yaw, 0);
                float roll = Vector3.SignedAngle(level * Vector3.right, side, ahead);
                return new Vector3(Mathf.Repeat(pitch, 360), Mathf.Repeat(yaw, 360), Mathf.Repeat(roll, 360));
            }
        }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 TransformPoint(Vector3 local) { World(out Vector3 at, out Quaternion turn, out Vector3 size); return at + turn * Vector3.Scale(size, local); }
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public Vector3 TransformDirection(Vector3 local) => rotation * local;
        public Vector3 InverseTransformPoint(Vector3 world)
        {
            World(out Vector3 at, out Quaternion turn, out Vector3 size);
            Vector3 local = Quaternion.Inverse(turn) * (world - at);
            return new Vector3(local.x / size.x, local.y / size.y, local.z / size.z);
        }
        public Matrix4x4 localToWorldMatrix { get { World(out Vector3 at, out Quaternion turn, out Vector3 size); return Matrix4x4.TRS(at, turn, size); } }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }

    /// <summary>A place, a turn and a size kept apart, which is all the story ever puts in one.</summary>
    public struct Matrix4x4
    {
        private Vector3 at, size; private Quaternion turn;
        public static Matrix4x4 identity => TRS(Vector3.zero, Quaternion.identity, Vector3.one);
        public static Matrix4x4 TRS(Vector3 at, Quaternion turn, Vector3 size) => new Matrix4x4 { at = at, turn = turn, size = size };
        public Vector3 MultiplyPoint3x4(Vector3 point) => at + turn * Vector3.Scale(size, point);
        public Vector3 MultiplyVector(Vector3 way) => turn * Vector3.Scale(size, way);
        /// <summary>For poses without a size of their own: bind poses and bones.</summary>
        public Matrix4x4 inverse
        {
            get
            {
                var back = Quaternion.Inverse(turn);
                return new Matrix4x4 { at = back * (at * -1f), turn = back, size = new Vector3(1 / size.x, 1 / size.y, 1 / size.z) };
            }
        }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => TRS(a.MultiplyPoint3x4(b.at), a.turn * b.turn, Vector3.Scale(a.size, b.size));
    }

    public struct BoneWeight
    {
        public int boneIndex0, boneIndex1, boneIndex2, boneIndex3;
        public float weight0, weight1, weight2, weight3;
    }

    public struct Bounds
    {
        public Vector3 min, max;
        public Bounds(Vector3 center, Vector3 size) { min = center - size * .5f; max = center + size * .5f; }
        public Vector3 center => (min + max) * .5f;
        public Vector3 size => max - min;
    }

    public sealed class Mesh : Object
    {
        private readonly List<string> shapes = new List<string>();
        private readonly Dictionary<int, int[]> faces = new Dictionary<int, int[]>();
        private readonly Dictionary<int, SubMeshDescriptor> shown = new Dictionary<int, SubMeshDescriptor>();
        private Vector3[] places = Array.Empty<Vector3>();
        /// <summary>Goes up when the shape changes, so a drawing knows which shapes it already has.</summary>
        public int Edition { get; private set; }
        /// <summary>Points and faces handed over as raw numbers: light, sparks and the soft shade under feet.</summary>
        public Array Raw { get; private set; }
        public int RawPoints { get; private set; }
        public int[] RawFaces { get; private set; }
        public Vector3[] vertices { get => (Vector3[])places.Clone(); set { places = (Vector3[])value.Clone(); Edition++; } }
        public Vector3[] normals = Array.Empty<Vector3>();
        public Vector4[] tangents;
        public Vector2[] uv;
        public Color[] colors;
        public Color32[] colors32;
        public BoneWeight[] boneWeights;
        public Matrix4x4[] bindposes;
        public int subMeshCount = 1;
        public IndexFormat indexFormat;
        public Bounds bounds;
        public int vertexCount => places.Length;
        public int[] triangles
        {
            get => faces.OrderBy(p => p.Key).SelectMany(p => p.Value).ToArray();
            set { faces.Clear(); faces[0] = (int[])value.Clone(); Edition++; }
        }
        public int[] GetTriangles(int part) => faces.TryGetValue(part, out var all) ? (int[])all.Clone() : Array.Empty<int>();
        public int LiveFaces => shown.TryGetValue(0, out var some) ? some.indexCount : RawFaces?.Length ?? 0;
        /// <summary>The faces that would be drawn: a suit shows only the part that has grown.</summary>
        public int[] Drawn(int part) => shown.TryGetValue(part, out var some) ? triangles.Skip(some.indexStart).Take(some.indexCount).ToArray() : GetTriangles(part);

        public int blendShapeCount => shapes.Count;
        public string GetBlendShapeName(int index) => shapes[index];
        public void AddBlendShapeFrame(string label, float weight, Vector3[] moved, Vector3[] normals, Vector3[] tangents) => shapes.Add(label);

        public void SetVertices(List<Vector3> all) { places = all.ToArray(); Edition++; }
        public void SetVertices(Vector3[] all) => vertices = all;
        public void SetNormals(List<Vector3> all) => normals = all.ToArray();
        public void SetUVs(int channel, List<Vector2> all) { if (channel == 0) uv = all.ToArray(); }
        public void SetUVs(int channel, Vector3[] all)
        {
            if (all.Length != vertexCount) throw new ArgumentException("One UV per vertex is required.");
        }
        public void SetUVs(int channel, List<Vector4> all) { }
        public void SetColors(List<Color> all) => colors = all.ToArray();
        public void SetTriangles(List<int> all, int part, bool calculateBounds = true) => faces[part] = all.ToArray();
        public void SetTriangles(int[] all, int part, bool calculateBounds = true) => faces[part] = (int[])all.Clone();
        public void SetIndices(ushort[] all, MeshTopology topology, int part, bool calculateBounds = true) => faces[part] = all.Select(i => (int)i).ToArray();

        public void RecalculateBounds()
        {
            if (places.Length == 0) return;
            Vector3 low = places[0], high = places[0];
            foreach (var v in places)
            {
                low = new Vector3(Math.Min(low.x, v.x), Math.Min(low.y, v.y), Math.Min(low.z, v.z));
                high = new Vector3(Math.Max(high.x, v.x), Math.Max(high.y, v.y), Math.Max(high.z, v.z));
            }
            bounds = new Bounds { min = low, max = high };
        }
        public void RecalculateNormals()
        {
            normals = new Vector3[places.Length];
            foreach (var part in faces.Values)
                for (int i = 0; i + 2 < part.Length; i += 3)
                {
                    Vector3 a = places[part[i]], face = Vector3.Cross(places[part[i + 1]] - a, places[part[i + 2]] - a);
                    for (int k = 0; k < 3; k++) normals[part[i + k]] += face;
                }
            for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].normalized;
        }
        public void RecalculateTangents() { }
        public void Clear() { places = Array.Empty<Vector3>(); faces.Clear(); shown.Clear(); Raw = null; RawFaces = null; RawPoints = 0; Edition++; }
        public void MarkDynamic() { }
        public void UploadMeshData(bool forget) { }
        public void SetVertexBufferParams(int count, params VertexAttributeDescriptor[] layout) { }
        public void SetVertexBufferData<T>(T[] data, int from, int to, int count, int stream = 0, MeshUpdateFlags flags = 0) where T : struct { Raw = data; RawPoints = count; }
        public void SetVertexBufferData<T>(List<T> data, int from, int to, int count, int stream = 0, MeshUpdateFlags flags = 0) where T : struct { Raw = data.ToArray(); RawPoints = count; }
        public void SetIndexBufferParams(int count, IndexFormat format) { }
        public void SetIndexBufferData<T>(T[] data, int from, int to, int count, MeshUpdateFlags flags = 0) where T : struct { if (data is int[] all) RawFaces = all; }
        public void SetIndexBufferData<T>(List<T> data, int from, int to, int count, MeshUpdateFlags flags = 0) where T : struct { if (data is List<int> all) RawFaces = all.ToArray(); }
        public void SetSubMesh(int part, SubMeshDescriptor what, MeshUpdateFlags flags = 0) { if (!shown.TryGetValue(part, out var was) || was.indexStart != what.indexStart || was.indexCount != what.indexCount) Edition++; shown[part] = what; }
        public SubMeshDescriptor GetSubMesh(int part) => new SubMeshDescriptor(0, GetTriangles(part).Length);
        public uint GetIndexCount(int part) => (uint)GetSubMesh(part).indexCount;
    }

    public class Renderer : Behaviour
    {
        public Material[] sharedMaterials = Array.Empty<Material>();
        public Material sharedMaterial { get => sharedMaterials.Length > 0 ? sharedMaterials[0] : null; set => sharedMaterials = new[] { value }; }
        public ShadowCastingMode shadowCastingMode;
        public bool receiveShadows = true;
        public LightProbeUsage lightProbeUsage;
        public ReflectionProbeUsage reflectionProbeUsage;
        public int sortingOrder;
        public Bounds bounds;
        public void SetPropertyBlock(MaterialPropertyBlock block) { }
    }
    public sealed class MeshRenderer : Renderer { }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; public Mesh mesh { get => sharedMesh; set => sharedMesh = value; } }
    public sealed class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh;
        public Transform[] bones;
        public Transform rootBone;
        public SkinQuality quality;
        public bool updateWhenOffscreen;
        private readonly Dictionary<int, float> shapes = new Dictionary<int, float>();
        public void SetBlendShapeWeight(int index, float value) => shapes[index] = value;
        public float GetBlendShapeWeight(int index) => shapes.TryGetValue(index, out float value) ? value : 0;
    }

    /// <summary>Finds the project this source file belongs to, so the story reads its real files.</summary>
    public static class Application
    {
        private static string Here([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;
        public static string dataPath => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here()), "../../../../unity/SpaceDragon/Assets"));
        public static string streamingAssetsPath => Path.Combine(dataPath, "StreamingAssets");
        public static bool runInBackground;
        public delegate void LogCallback(string message, string where, LogType kind);
#pragma warning disable 67
        public static event LogCallback logMessageReceived;
#pragma warning restore 67
        public static void Quit() { }
    }
    public enum LogType { Error, Assert, Warning, Log, Exception }

    /// <summary>The clock. The meter sets how long each frame takes.</summary>
    public static class Time
    {
        public static float deltaTime, unscaledDeltaTime, realtimeSinceStartup, time, timeScale = 1;
        public static int frameCount;
    }

    /// <summary>Saved numbers, kept only while the meter runs. The family's own saves are never touched.</summary>
    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, int> numbers = new Dictionary<string, int>();
        public static int GetInt(string key, int otherwise = 0) => numbers.TryGetValue(key, out int value) ? value : otherwise;
        public static void SetInt(string key, int value) => numbers[key] = value;
        public static void Save() { }
        public static void DeleteAll() => numbers.Clear();
    }
}

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// The story writes a small diary beside the game. Its own namespace finds this one before
    /// System.IO's, so a run here keeps the diary in memory and never writes a file.
    /// </summary>
    internal sealed class StreamWriter : IDisposable
    {
        public readonly List<string> Lines = new List<string>();
        public bool AutoFlush;
        public StreamWriter(string file, bool append) { }
        public StreamWriter(string file) { }
        public void WriteLine(string line) => Lines.Add(line);
        public void Dispose() { }
    }
}
