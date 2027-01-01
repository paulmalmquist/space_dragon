using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor
{
    public static partial class TownDriveProject
    {
        [Serializable] public sealed class SliceIsland
        {
            public string id, reference;
            public float fromS, toS, halfWidth, curbWidth, height, tipAgaveS;
        }
        static GameObject[] BuildSliceIslands(GameObject world, GameObject parent, DriveRoute route, SliceSpan[] spans)
        {
            var roots = new List<GameObject>();
            var curb = SliceIslandMaterial("splitter-weathered-concrete", new Color(.52f, .53f, .50f), .18f);
            var leaf = SliceIslandMaterial("splitter-agave", new Color(.24f, .36f, .20f), .22f);
            var leafEdge = SliceIslandMaterial("splitter-agave-stripe", new Color(.57f, .61f, .35f), .17f);
            var lawn = world.GetComponentsInChildren<MeshRenderer>(true).SelectMany(renderer => renderer.sharedMaterials)
                .First(material => material != null && material.name.StartsWith("drive.pbr.grass", StringComparison.Ordinal));
            foreach (var span in spans) foreach (var island in span.islands ?? Array.Empty<SliceIsland>())
            {
                if (island.fromS < span.fromS || island.toS > span.toS || island.halfWidth > .55f || island.height > .16f)
                    throw new InvalidOperationException("Island escaped its authored span or unchanged traffic clearance.");
                var node = new GameObject(island.id); node.transform.SetParent(parent.transform, false);
                roots.Add(node);
                var perimeter = new List<Vector3>();
                // Explicit rounded tips, a joined curved edge, and a small bevel.
                for (float s = island.fromS + island.halfWidth; s <= island.toS - island.halfWidth; s += 2)
                    perimeter.Add(SlicePosition(route, s, island.halfWidth));
                float end = island.toS - island.halfWidth;
                for (int i = 0; i <= 8; i++)
                {
                    float a = i * Mathf.PI / 8;
                    perimeter.Add(SlicePosition(route, end, Mathf.Cos(a) * island.halfWidth, Mathf.Sin(a) * island.halfWidth));
                }
                for (float s = end; s >= island.fromS + island.halfWidth; s -= 2)
                    perimeter.Add(SlicePosition(route, s, -island.halfWidth));
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.PI + i * Mathf.PI / 8;
                    perimeter.Add(SlicePosition(route, island.fromS + island.halfWidth, Mathf.Cos(a) * island.halfWidth, Mathf.Sin(a) * island.halfWidth));
                }
                var vertices = new List<Vector3>(); var triangles = new List<int>();
                var inner = new List<Vector3>();
                foreach (var p in perimeter)
                {
                    var nearest = SliceNearest(route, p);
                    // End-cap insets are radial around their cap centers, not
                    // around a moving projection farther along the route.
                    var center = SlicePosition(route, Mathf.Clamp(nearest.x, island.fromS + island.halfWidth, end), 0);
                    var direction = p - center; direction.y = 0; direction.Normalize();
                    inner.Add(p - direction * island.curbWidth + Vector3.up * island.height);
                }
                for (int i = 0; i < perimeter.Count; i++)
                {
                    int next = (i + 1) % perimeter.Count;
                    var outerA = perimeter[i]; var outerB = perimeter[next];
                    var bevelA = Vector3.Lerp(outerA, inner[i], .18f); var bevelB = Vector3.Lerp(outerB, inner[next], .18f);
                    bevelA.y = bevelB.y = island.height - .018f;
                    // Perimeter runs forward on the right side; reverse these
                    // rings so curb normals face outward and the bevel faces up.
                    Quad(outerB + Vector3.up * .012f, outerA + Vector3.up * .012f, bevelA, bevelB);
                    Quad(bevelB, bevelA, inner[i], inner[next]);
                }
                PersistSliceMesh(node, island.id + ".curb", vertices, triangles, curb);
                // The narrow soil strip is a cosmetic addition, never a new road
                // collider or a change to the route/traffic lane representation.
                vertices.Clear(); triangles.Clear();
                for (float s = island.fromS + island.halfWidth; s < end; s += 2)
                {
                    float next = Mathf.Min(end, s + 2), width = island.halfWidth - island.curbWidth;
                    Quad(SlicePosition(route, s, -width) + Vector3.up * .115f,
                        SlicePosition(route, next, -width) + Vector3.up * .115f,
                        SlicePosition(route, next, width) + Vector3.up * .115f,
                        SlicePosition(route, s, width) + Vector3.up * .115f);
                }
                SoilCap(end, 0);
                SoilCap(island.fromS + island.halfWidth, Mathf.PI);
                PersistSliceMesh(node, island.id + ".soil", vertices, triangles, lawn);
                var agavePosition = SlicePosition(route, island.tipAgaveS, 0) + Vector3.up * island.height;
                var greenVertices = new List<Vector3>(); var greenTriangles = new List<int>();
                var stripeVertices = new List<Vector3>(); var stripeTriangles = new List<int>();
                // Three authored whorls with distinct heights: no random scatter.
                for (int whorl = 0; whorl < 3; whorl++) for (int index = 0; index < 8; index++)
                {
                    float a = (index * 45 + whorl * 19) * Mathf.Deg2Rad;
                    var direction = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var side = new Vector3(direction.z, 0, -direction.x);
                    float reach = .60f - whorl * .16f, height = .63f + whorl * .39f;
                    for (int segment = 0; segment < 4; segment++)
                    {
                        float a0 = segment / 4f, a1 = (segment + 1) / 4f;
                        var p0 = agavePosition + direction * (reach * a0 * a0) + Vector3.up * (height * a0);
                        var p1 = agavePosition + direction * (reach * a1 * a1) + Vector3.up * (height * a1);
                        float w0 = .065f * Mathf.Sin((a0 * .92f + .08f) * Mathf.PI), w1 = .065f * Mathf.Sin(a1 * Mathf.PI);
                        LeafStrip(greenVertices, greenTriangles, p0, p1, side, w0, w1);
                        LeafStrip(stripeVertices, stripeTriangles, p0 + direction * .003f, p1 + direction * .003f, side, w0 * .16f, w1 * .16f);
                    }
                }
                PersistSliceMesh(node, island.id + ".agave", greenVertices, greenTriangles, leaf);
                PersistSliceMesh(node, island.id + ".agave-veins", stripeVertices, stripeTriangles, leafEdge);

                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                { int first = vertices.Count; vertices.AddRange(new[] { a, b, c, d }); triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 }); }
                void SoilCap(float centerS, float startAngle)
                {
                    float radius = island.halfWidth - island.curbWidth;
                    var center = SlicePosition(route, centerS, 0) + Vector3.up * .115f;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = startAngle + i * Mathf.PI / 8, b = startAngle + (i + 1) * Mathf.PI / 8;
                        var edgeA = SlicePosition(route, centerS, Mathf.Cos(a) * radius, Mathf.Sin(a) * radius) + Vector3.up * .115f;
                        var edgeB = SlicePosition(route, centerS, Mathf.Cos(b) * radius, Mathf.Sin(b) * radius) + Vector3.up * .115f;
                        int first = vertices.Count;
                        vertices.AddRange(new[] { center, edgeB, edgeA });
                        triangles.AddRange(new[] { first, first + 1, first + 2 }); // Up-facing cap fan.
                    }
                }
            }
            return roots.ToArray();
        }
        static void LeafStrip(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 side, float wa, float wb)
        { int first = v.Count; v.AddRange(new[] { a - side * wa, b - side * wb, b + side * wb, a + side * wa }); t.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 }); }
        static Material SliceIslandMaterial(string id, Color color, float smoothness)
        {
            string path = SliceArtFolder + "/Materials/" + id + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", color.linear); material.SetFloat("_Smoothness", smoothness); material.SetFloat("_Cull", 0);
            material.enableInstancing = true; EditorUtility.SetDirty(material); return material;
        }
        static void PersistSliceMesh(GameObject parent, string id, List<Vector3> vertices, List<int> triangles, Material material)
        {
            var mesh = new Mesh { name = id }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, vertices.Select(p => new Vector2(p.x, p.z) * .7f).ToList()); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            string path = SliceArtFolder + "/" + id + ".asset"; var persisted = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (persisted == null) { persisted = mesh; AssetDatabase.CreateAsset(persisted, path); }
            else { EditorUtility.CopySerialized(mesh, persisted); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(persisted); }
            var node = new GameObject(id); node.transform.SetParent(parent.transform, false); node.AddComponent<MeshFilter>().sharedMesh = persisted;
            var renderer = node.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
