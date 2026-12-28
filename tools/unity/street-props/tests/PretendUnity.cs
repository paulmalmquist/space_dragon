// Hand-written stand-ins for the part of Unity that the street props touch: objects in a tree, an asset database that
// is a folder on disk, and models that are whatever their .gltf file says. ../../dogfight-statetest/Shim supplies the math.
//
// A pass here means that the switch list, the sizes, the paint, the flag and the fallbacks work. It doesn't show that
// glTFast imports a file this way, or how anything looks. Only the Editor and the player can.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace UnityEngine
{
    public partial class Object
    {
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object
        {
            var copy = ((GameObject)(Object)original).Copy();
            copy.transform.SetParent(parent, worldPositionStays);
            return (T)(Object)copy;
        }
    }

    public partial struct Vector3
    {
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        internal virtual void CopyTo(Component other, Dictionary<Component, Component> twins) { }
    }

    public sealed class Transform : Component
    {
        internal readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public void SetParent(Transform above, bool worldPositionStays)
        {
            if (worldPositionStays) throw new NotSupportedException("Every caller keeps local values.");
            parent?.Children.Remove(this);
            parent = above;
            above?.Children.Add(this);
        }
        public Vector3 TransformPoint(Vector3 local)
        {
            var at = localPosition + localRotation * Vector3.Scale(localScale, local);
            return parent ? parent.TransformPoint(at) : at;
        }
    }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Parts = new List<Component>();
        public Transform transform { get; }
        public bool activeSelf { get; private set; } = true;
        public GameObject(string name) { this.name = name; transform = AddComponent<Transform>(); }
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new()
        {
            var part = new T { gameObject = this, name = name };
            Parts.Add(part);
            return part;
        }
        public T GetComponent<T>() where T : class => Parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool inactive) where T : class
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
        internal GameObject Copy()
        {
            var twins = new Dictionary<Component, Component>();
            GameObject Twin(GameObject source)
            {
                var copy = new GameObject(source.name);
                copy.transform.localPosition = source.transform.localPosition;
                copy.transform.localRotation = source.transform.localRotation;
                copy.transform.localScale = source.transform.localScale;
                foreach (var part in source.Parts.Skip(1))
                {
                    var other = (Component)Activator.CreateInstance(part.GetType());
                    other.gameObject = copy;
                    copy.Parts.Add(other);
                    twins[part] = other;
                }
                foreach (var child in source.transform.Children) Twin(child.gameObject).transform.SetParent(copy.transform, false);
                return copy;
            }
            var result = Twin(this);
            foreach (var (from, to) in twins) from.CopyTo(to, twins);
            return result;
        }
    }

    public struct Bounds
    {
        public Vector3 center, size;
        public Bounds(Vector3 low, Vector3 high, bool corners) { center = (low + high) * .5f; size = high - low; }
        public Vector3 min => center - size * .5f;
        public Vector3 max => center + size * .5f;
        public void Encapsulate(Bounds other) => this = new Bounds(Vector3.Min(min, other.min), Vector3.Max(max, other.max), true);
        public override string ToString() => $"center {center}, size {size}";
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        static float Linear(float v) => v <= .04045f ? v / 12.92f : (float)Math.Pow((v + .055) / 1.055, 2.4);
        public Color linear => new Color(Linear(r), Linear(g), Linear(b), a);
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }

    public sealed class Mesh : Object { public Bounds bounds; }
    public sealed class MeshFilter : Component
    {
        public Mesh sharedMesh;
        internal override void CopyTo(Component other, Dictionary<Component, Component> twins) => ((MeshFilter)other).sharedMesh = sharedMesh;
    }
    public class Renderer : Component
    {
        Material[] worn = Array.Empty<Material>();
        public Material[] sharedMaterials { get => worn.ToArray(); set => worn = value.ToArray(); }
        public Material sharedMaterial { get => worn.FirstOrDefault(); set => worn = new[] { value }; }
        internal override void CopyTo(Component other, Dictionary<Component, Component> twins) => ((Renderer)other).worn = worn.ToArray();
    }
    public sealed class MeshRenderer : Renderer { }

    public class Texture : Object { }
    public sealed class Material : Object
    {
        readonly Dictionary<string, object> values;
        public Material(string name, Dictionary<string, object> values) { this.name = name; this.values = values; }
        public Material(Material source) { name = source.name; values = new Dictionary<string, object>(source.values); }
        public bool HasProperty(string property) => values.ContainsKey(property);
        public Texture GetTexture(string property) => (Texture)values[property];
        public Color GetColor(string property) => (Color)values[property];
        public void SetColor(string property, Color color) => values[property] = color;
    }

    public struct LOD
    {
        public float screenRelativeTransitionHeight;
        public Renderer[] renderers;
        public LOD(float height, Renderer[] renderers) { screenRelativeTransitionHeight = height; this.renderers = renderers; }
    }
    public sealed class LODGroup : Component
    {
        LOD[] levels;
        public void SetLODs(LOD[] all) => levels = all;
        public LOD[] GetLODs() => levels;
        public void RecalculateBounds() { }
        internal override void CopyTo(Component other, Dictionary<Component, Component> twins) =>
            ((LODGroup)other).levels = levels.Select(level => new LOD(level.screenRelativeTransitionHeight, level.renderers.Select(r => (Renderer)twins[r]).ToArray())).ToArray();
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object =>
            UnityEditor.PrefabUtility.Saved.FirstOrDefault(saved => File.Exists(saved.Key) && saved.Key.EndsWith("/Resources/" + path + ".prefab", StringComparison.Ordinal)).Value as T;
    }

    public static class JsonUtility
    {
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { IncludeFields = true });
    }
}

namespace UnityEditor
{
    using UnityEngine;

    [Flags] public enum ImportAssetOptions { Default = 0, ForceSynchronousImport = 8 }
    public enum TextureImporterType { Default = 0, NormalMap = 1 }

    public class AssetImporter : UnityEngine.Object
    {
        internal static readonly Dictionary<string, AssetImporter> All = new Dictionary<string, AssetImporter>();
        public static AssetImporter GetAtPath(string path)
        {
            if (!File.Exists(path)) return null;
            if (!All.TryGetValue(path, out var importer)) All.Add(path, importer = path.EndsWith(".jpg", StringComparison.Ordinal) ? new TextureImporter() : new AssetImporter());
            return importer;
        }
        public void SaveAndReimport() { }
    }
    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get; set; }
        public bool sRGBTexture { get; set; } = true;
        public bool mipmapEnabled { get; set; } = true;
        public int anisoLevel { get; set; } = 1;
    }

    public static class AssetDatabase
    {
        public static bool IsValidFolder(string path) => Directory.Exists(path);
        public static bool DeleteAsset(string path)
        {
            if (File.Exists(path)) File.Delete(path); else Directory.Delete(path, true);
            return true;
        }
        public static void Refresh(ImportAssetOptions options) { }

        /// <summary>The model a .gltf describes. Like glTFast, it mirrors x, because Unity's space is left-handed.</summary>
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object
        {
            if (!File.Exists(path)) return null;
            var doc = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            string folder = Path.GetDirectoryName(path);
            Texture Picture(JsonElement holder, string key)
            {
                if (!holder.TryGetProperty(key, out var use)) return null;
                int image = doc.GetProperty("textures")[use.GetProperty("index").GetInt32()].GetProperty("source").GetInt32();
                string uri = doc.GetProperty("images")[image].GetProperty("uri").GetString();
                return File.Exists(folder + "/" + uri) ? new Texture { name = uri } : null;
            }
            var materials = doc.GetProperty("materials").EnumerateArray().Select(material =>
            {
                var pbr = material.GetProperty("pbrMetallicRoughness");
                return new Material(material.GetProperty("name").GetString(), new Dictionary<string, object>
                {
                    ["baseColorTexture"] = Picture(pbr, "baseColorTexture"), ["metallicRoughnessTexture"] = Picture(pbr, "metallicRoughnessTexture"),
                    ["normalTexture"] = Picture(material, "normalTexture"), ["baseColorFactor"] = new Color(1, 1, 1)
                });
            }).ToArray();
            Vector3 Corner(JsonElement three) => new Vector3(-three[0].GetSingle(), three[1].GetSingle(), three[2].GetSingle());
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            foreach (var node in doc.GetProperty("nodes").EnumerateArray())
            {
                var child = new GameObject(node.GetProperty("name").GetString());
                child.transform.SetParent(root.transform, false);
                if (node.TryGetProperty("translation", out var moved)) child.transform.localPosition = Corner(moved);
                var parts = doc.GetProperty("meshes")[node.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray().ToArray();
                Bounds bounds = default;
                for (int i = 0; i < parts.Length; i++)
                {
                    var positions = doc.GetProperty("accessors")[parts[i].GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                    Vector3 a = Corner(positions.GetProperty("min")), b = Corner(positions.GetProperty("max"));
                    var box = new Bounds(Vector3.Min(a, b), Vector3.Max(a, b), true);
                    if (i == 0) bounds = box; else bounds.Encapsulate(box);
                }
                child.AddComponent<MeshFilter>().sharedMesh = new Mesh { bounds = bounds };
                child.AddComponent<MeshRenderer>().sharedMaterials = parts.Select(part => materials[part.GetProperty("material").GetInt32()]).ToArray();
            }
            return root as T;
        }
    }

    public static class PrefabUtility
    {
        internal static readonly Dictionary<string, GameObject> Saved = new Dictionary<string, GameObject>();
        public static GameObject SaveAsPrefabAsset(GameObject root, string path)
        {
            File.WriteAllText(path, root.name);
            return Saved[path] = root.Copy();
        }
    }
}

namespace SpaceDragon.Editor
{
    // The real one is ContactWebMaterials.cs. It makes web materials, so it does nothing in a Windows build.
    internal static class ContactWebMaterials { public static void Bind(UnityEngine.GameObject root, string folder) { } }
}

namespace SpaceDragon.TownDrive.Editor
{
    // The real one is in TownDriveMaterials.cs. It sets glTFast's options and checks the materials.
    public static partial class TownDriveProject
    {
        internal static void ConfigureGltfImport(string path, bool animated)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("No model here.", path);
        }
    }
}
