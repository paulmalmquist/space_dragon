using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>One read-only, open-socket blueprint on the Builder Core.
    /// Source geometry is shared with src/game/visual/dragon-signal.ts.</summary>
    internal sealed class ContactProjection : IDisposable
    {
        [Serializable] private sealed class Drawing { public Layer[] layers; }
        [Serializable] private sealed class Layer { public Color color; public Stroke[] paths; }
        [Serializable] private sealed class Stroke
        {
            public float[] p, arc;
            public float width;
            public bool flat, mirror;
        }

        private readonly Camera camera;
        private readonly GameObject display;
        private readonly Material light;
        private readonly Vector3 anchor;
        private readonly Mesh design;
        private readonly int signalState = Shader.PropertyToID("_SignalState");
        private bool benchmarking;
        internal Renderer DrawingRenderer => display != null ? display.GetComponent<Renderer>() : null;
        private float heading, age, sweep;

        public ContactProjection(Transform pod, Camera gameplayCamera)
        {
            camera = gameplayCamera;
            // Direct resource references keep the unlit shader in player builds.
            var shader = Resources.Load<Shader>("ContactProjection");
            var source = Resources.Load<TextAsset>("ContactDragon");
            if (shader == null || source == null)
            {
                Debug.LogWarning("Builder Core diagram missing. Pod interactions remain available.");
                return;
            }
            design = Draw(JsonUtility.FromJson<Drawing>(source.text));
            light = new Material(shader) { name = "Core blueprint light" };
            display = new GameObject("Core stored dragon design");
            display.SetActive(false);
            anchor = pod.position + Vector3.up * 2.25f;
            display.transform.position = anchor;
            display.AddComponent<MeshFilter>().sharedMesh = design;
            var renderer = display.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = light;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public void SetBenchmarkMode(bool enabled)
        {
            benchmarking = enabled;
            if (enabled && display != null) display.SetActive(false);
        }

        public void Pulse() { sweep = 0; }

        public void Tick(float seconds, bool active, bool reducedMotion)
        {
            if (display == null || benchmarking) return;
            if (!active)
            {
                if (display.activeSelf) display.SetActive(false);
                return;
            }
            if (!display.activeSelf)
            {
                Vector3 toPod = display.transform.position - camera.transform.position;
                heading = 0.57f + Mathf.Atan2(toPod.x, toPod.z);
                display.SetActive(true);
                age = 0;
                sweep = 1;
            }
            float scale = Mathf.Clamp((camera.aspect - 0.15f) / 0.65f, 0.27f, 1);
            display.transform.localScale = Vector3.one * scale;
            display.transform.position = anchor + Vector3.up * (0.57f * scale);
            age = reducedMotion ? 1 : age + seconds;
            sweep = reducedMotion ? 1 : Mathf.Min(1, sweep + seconds / 0.86f);
            float t = reducedMotion ? 0 : age;
            float yaw = heading + 0.13f * Mathf.Sin(t * 0.58f);
            display.transform.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            light.SetVector(signalState, new Vector4(t,
                reducedMotion ? 1.1f : Mathf.Min(1.1f, -1.62f + age * 3.35f),
                reducedMotion ? 2 : 3.7f * sweep - 1.88f, 1));
        }

        // Each line segment expands to a soft ribbon in the vertex shader. Its
        // NORMAL channel stores direction and UV stores signed side and radius.
        private static Mesh Draw(Drawing drawing)
        {
            var positions = new List<Vector3>();
            var directions = new List<Vector3>();
            var edges = new List<Vector2>();
            var colors = new List<Color>();
            var indices = new List<int>();
            var path = new List<Vector3>();

            void Vertex(Vector3 p, Vector3 dir, float edge, float width, Color tint)
            {
                positions.Add(p * 0.01f);
                directions.Add(dir);
                edges.Add(new Vector2(edge, width * 0.01f));
                colors.Add(tint);
            }

            foreach (var layer in drawing.layers)
            foreach (var stroke in layer.paths)
            for (int side = 1; side >= (stroke.mirror ? -1 : 1); side -= 2)
            {
                path.Clear();
                if (stroke.arc != null && stroke.arc.Length == 6)
                {
                    float[] arc = stroke.arc;
                    int segments = Mathf.CeilToInt((arc[5] - arc[4]) / 10);
                    for (int i = 0; i <= segments; i++)
                    {
                        float angle = Mathf.Lerp(arc[4], arc[5], (float)i / segments) * Mathf.Deg2Rad;
                        float r = arc[3] * Mathf.Sin(angle);
                        path.Add(new Vector3(arc[0] + arc[3] * Mathf.Cos(angle),
                            arc[1] + (stroke.flat ? 0 : r), side * (arc[2] + (stroke.flat ? r : 0))));
                    }
                }
                else
                {
                    var p = stroke.p;
                    for (int i = 0; i < p.Length; i += 3) path.Add(new Vector3(p[i], p[i + 1], p[i + 2] * side));
                }
                if (stroke.width > 0)
                {
                    for (int i = 1; i < path.Count; i++)
                    {
                        int start = positions.Count;
                        var dir = (path[i] - path[i - 1]).normalized;
                        Vertex(path[i - 1], dir, -1, stroke.width, layer.color);
                        Vertex(path[i - 1], dir, 1, stroke.width, layer.color);
                        Vertex(path[i], dir, -1, stroke.width, layer.color);
                        Vertex(path[i], dir, 1, stroke.width, layer.color);
                        indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
                        indices.Add(start + 2); indices.Add(start + 1); indices.Add(start + 3);
                    }
                }
                else
                {
                    int start = positions.Count;
                    foreach (var p in path) Vertex(p, Vector3.up, 0, 0, layer.color);
                    for (int i = 2; i < path.Count; i++)
                    {
                        indices.Add(start); indices.Add(start + i - 1); indices.Add(start + i);
                    }
                }
            }
            var mesh = new Mesh { name = "Open module blueprint" };
            mesh.SetVertices(positions);
            mesh.SetNormals(directions);
            mesh.SetUVs(0, edges);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            if (display != null) UnityEngine.Object.Destroy(display);
            if (design != null) UnityEngine.Object.Destroy(design);
            if (light != null) UnityEngine.Object.Destroy(light);
        }
    }
}
