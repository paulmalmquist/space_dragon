using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Family
{
    /// <summary>One family yard in both the home block and The Hum. Metres, +X toward the lake.</summary>
    public static class LakeFence
    {
        public const float Height = 1.8288f;
        public const float LiftX = 5.56f, North = 5.2f;
        public const float OpeningSouth = -.4f, OpeningNorth = 1.2f;
        public static readonly Color White = new Color(.94f, .946f, .93f);
        const float HalfPost = .06f, HalfPanel = 1.02f;

        // The middle section is a separate mesh only when Dad can lift it.
        public static Mesh Border(bool loosePanel)
        {
            var b = new Builder();
            b.Run(-.5f, North, LiftX - HalfPanel - HalfPost, North);
            b.Run(LiftX + HalfPanel + HalfPost, North, 10, North);
            if (!loosePanel) b.Panel(new Vector3(LiftX, 0, North), Vector3.right, HalfPanel * 2);
            b.Run(-.5f, -North, 10, -North);
            b.Run(-.5f, -North, -.5f, -3.16f);
            if (loosePanel) b.Run(-.5f, North, -.5f, 3.16f); // Short return alongside the porch.
            AddShore(b);
            return b.Mesh("Lake fence");
        }

        public static Mesh Shore()
        {
            var b = new Builder();
            b.Run(-.5f, North, 10, North);
            b.Run(-.5f, North, -.5f, 3.16f);
            b.Run(-.5f, -North, -.5f, -3.16f);
            AddShore(b);
            return b.Mesh("Lake fence");
        }

        static void AddShore(Builder b)
        {
            b.Run(10, -North, 10, OpeningSouth - HalfPost);
            b.Run(10, North, 10, OpeningNorth + HalfPost);
        }

        public static Mesh LiftPanel()
        {
            var b = new Builder();
            b.Panel(Vector3.zero, Vector3.right, HalfPanel * 2);
            return b.Mesh("Loose section");
        }

        public static Transform Place(Transform parent, Mesh mesh, Material material)
        {
            var obj = new GameObject(mesh.name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return obj.transform;
        }

        // Batch the boards, rails and posts into a single renderer. Only the bevels
        // break the surface, so daylight cannot leak between neighbouring boards.
        sealed class Builder
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<int> triangles = new List<int>();
            readonly HashSet<Vector3> posts = new HashSet<Vector3>();
            static readonly Vector3 Up = Vector3.up;

            public Mesh Mesh(string name) => new Mesh
            {
                name = name, vertices = vertices.ToArray(), normals = normals.ToArray(), triangles = triangles.ToArray()
            };

            public void Run(float x, float z, float endX, float endZ)
            {
                var a = new Vector3(x, 0, z);
                var b = new Vector3(endX, 0, endZ);
                int bays = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.18f));
                var step = (b - a) / bays;
                for (int i = 0; i <= bays; i++)
                {
                    var p = i == bays ? b : a + step * i;
                    if (posts.Add(p))
                    {
                        Box(p, Vector3.right, HalfPost * 2, -.035f, Height + .028f, HalfPost);
                        Box(p, Vector3.right, .152f, Height + .028f, Height + .053f, .076f);
                        Box(p, Vector3.right, .13f, Height + .053f, Height + .066f, .065f);
                    }
                    if (i < bays) Panel(p + step * .5f, step.normalized, step.magnitude - HalfPost * 2);
                }
            }

            public void Panel(Vector3 middle, Vector3 along, float width)
            {
                const float low = .165f, high = Height - .134f;
                Box(middle, along, width, .025f, low, .043f);
                Box(middle, along, width, high, Height, .043f);
                int count = Mathf.RoundToInt(width / .157f);
                var step = along * (width / count);
                var rise = Up * (high - low);
                var first = middle - along * (width * .5f) + Up * low;
                for (int side = -1; side <= 1; side += 2)
                {
                    var face = Vector3.Cross(along, Up) * side;
                    for (int i = 0; i < count; i++)
                    {
                        var a = first + step * i + face * .017f;
                        var d = a + step;
                        var b = a + along * .004f + face * .005f;
                        var c = d - along * .004f + face * .005f;
                        Strip(a, b); Strip(b, c); Strip(c, d);
                    }
                    void Strip(Vector3 a, Vector3 b)
                    {
                        if (side > 0) Quad(a, b - a, rise);
                        else Quad(b, a - b, rise);
                    }
                }
            }

            void Box(Vector3 center, Vector3 along, float length, float bottom, float top, float depth)
            {
                var x = along * length;
                var y = Up * (top - bottom);
                var z = Vector3.Cross(along, Up) * (2 * depth);
                var o = center + Up * bottom - (x + z) * .5f;
                Quad(o, y, x); Quad(o + z, x, y);
                Quad(o, z, y); Quad(o + x, y, z);
                Quad(o, x, z); Quad(o + y, z, x);
            }

            void Quad(Vector3 o, Vector3 a, Vector3 b)
            {
                int v = vertices.Count;
                vertices.Add(o); vertices.Add(o + a); vertices.Add(o + a + b); vertices.Add(o + b);
                var normal = Vector3.Cross(a, b).normalized;
                for (int i = 0; i < 4; i++) normals.Add(normal);
                triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
                triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 3);
            }
        }
    }
}
