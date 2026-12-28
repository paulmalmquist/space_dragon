// The part of the Unity Editor the Playground's scene builder calls: round shapes, assets by name and
// flags that mean nothing here. ../walk-meter/Shim holds the engine itself. Add a member only when the
// builder needs it.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace UnityEngine
{
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public sealed partial class GameObject
    {
        private static Mesh cylinder, sphere;

        public static GameObject CreatePrimitive(PrimitiveType type)
        {
            var one = new GameObject(type.ToString());
            one.AddComponent<MeshFilter>().sharedMesh = type == PrimitiveType.Sphere ? sphere = sphere ?? Sphere() : cylinder = cylinder ?? Cylinder();
            one.AddComponent<MeshRenderer>();
            return one;
        }

        // Unity's sizes: a cylinder is 1 m wide and 2 m tall, a sphere 1 m wide.
        private static Mesh Cylinder()
        {
            const int sides = 20;
            var at = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var faces = new List<int>();
            void Point(float angle, float y, Vector3 normal) { at.Add(new Vector3(Mathf.Cos(angle) * .5f, y, Mathf.Sin(angle) * .5f)); normals.Add(normal); uv.Add(new Vector2(angle / (Mathf.PI * 2), y * .5f + .5f)); }
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides; var out_ = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Point(angle, -1, out_); Point(angle, 1, out_);
                if (i < sides) { int a = i * 2; faces.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); }
            }
            foreach (float y in new[] { -1f, 1f })
            {
                int middle = at.Count; at.Add(new Vector3(0, y, 0)); normals.Add(new Vector3(0, y, 0)); uv.Add(new Vector2(.5f, .5f));
                for (int i = 0; i <= sides; i++) Point(i * Mathf.PI * 2 / sides, y, new Vector3(0, y, 0));
                for (int i = 1; i <= sides; i++) faces.AddRange(y > 0 ? new[] { middle, middle + i + 1, middle + i } : new[] { middle, middle + i, middle + i + 1 });
            }
            return Shape("Cylinder", at, normals, uv, faces);
        }

        private static Mesh Sphere()
        {
            const int around = 24, down = 16;
            var at = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var faces = new List<int>();
            for (int j = 0; j <= down; j++)
                for (int i = 0; i <= around; i++)
                {
                    float fall = j * Mathf.PI / down, turn = i * Mathf.PI * 2 / around;
                    var way = new Vector3(Mathf.Sin(fall) * Mathf.Cos(turn), Mathf.Cos(fall), Mathf.Sin(fall) * Mathf.Sin(turn));
                    at.Add(way * .5f); normals.Add(way); uv.Add(new Vector2(i / (float)around, 1 - j / (float)down));
                    if (i < around && j < down) { int a = j * (around + 1) + i, below = a + around + 1; faces.AddRange(new[] { a, a + 1, below + 1, a, below + 1, below }); }
                }
            return Shape("Sphere", at, normals, uv, faces);
        }

        private static Mesh Shape(string name, List<Vector3> at, List<Vector3> normals, List<Vector2> uv, List<int> faces)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(faces, 0);
            return mesh;
        }
    }

    public partial struct Vector3
    {
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
    }
    public class Animator : Behaviour { }
    public sealed class LineRenderer : Renderer { public bool useWorldSpace, loop; public int positionCount; public float startWidth, endWidth; public void SetPosition(int index, Vector3 at) { } }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string text, out Color color)
        {
            int value = int.Parse(text.Substring(1), NumberStyles.HexNumber);
            color = new Color((value >> 16) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f);
            return true;
        }
    }
}

namespace UnityEditor
{
    /// <summary>Pictures are remembered by their path, which is all a drawing needs. Models aren't loaded.</summary>
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object =>
            typeof(T) == typeof(Texture2D) ? (T)(object)new Texture2D(1, 1) { name = path } :
            typeof(T) == typeof(Cubemap) ? (T)(object)new Cubemap(1, TextureFormat.RGBAHalf, true) { name = path } : null;
        public static void CreateAsset(UnityEngine.Object one, string path) => one.name = System.IO.Path.GetFileNameWithoutExtension(path);
        public static void AddObjectToAsset(UnityEngine.Object one, UnityEngine.Object to) { }
    }
    public static class EditorUtility { public static void SetDirty(UnityEngine.Object one) { } }
    [Flags] public enum StaticEditorFlags { BatchingStatic = 1, ReflectionProbeStatic = 2 }
    public static class GameObjectUtility { public static void SetStaticEditorFlags(GameObject one, StaticEditorFlags flags) { } }
    public static class PrefabUtility { public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object one) => null; }
}
