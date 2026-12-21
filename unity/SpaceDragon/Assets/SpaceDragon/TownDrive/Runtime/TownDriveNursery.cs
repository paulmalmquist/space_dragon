using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>NR-10 garden department. All units are local metres from the garden
    /// gate. Geometry is a projection of the visit and never grants the part.</summary>
    public sealed partial class TownDriveNursery : IDisposable
    {
        private readonly GameObject root;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly Material paint, signal, fixtureFaces;
        private readonly Transform fragment, fan;
        private readonly Light glow;
        private Texture2D atlas;
        private bool disposed;
        private static readonly Vector3 Piece = new Vector3(
            (float)DriveGarden.FragmentX, (float)DriveGarden.FragmentY, (float)DriveGarden.FragmentZ);

        public TownDriveNursery(Transform parent)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("Town Drive URP/Lit missing");
            root = new GameObject("TownDrive.Nursery");
            root.transform.SetParent(parent, false);
            root.SetActive(false);
            try
            {
                paint = new Material(shader) { name = "Nursery finishes" };
                paint.SetFloat("_Smoothness", .21f);
                // The player builds only TownDrive. Keep Lit's emission variant
                // in Resources and pulse a private copy, never the shared asset.
                var luminous = Resources.Load<Material>("TownDriveDragonSignal");
                if (luminous && luminous.shader == shader && luminous.IsKeywordEnabled("_EMISSION"))
                    signal = new Material(luminous) { name = "Dragon inlay" };
                else
                {
                    Debug.LogWarning("TownDriveDragonSignal is missing or invalid. Using fallback inlay.");
                    signal = new Material(shader) { name = "Dragon inlay" };
                    signal.SetColor("_BaseColor", new Color(.54f, 1, .92f));
                    signal.EnableKeyword("_EMISSION");
                }

                var b = new Batch(this);
                b.Begin("Concrete and overhead structure", root.transform);
                b.Building();
                b.Begin("Garden tables", root.transform);
                b.Plants();
                b.Begin("Garden 55", root.transform);
                b.Stock();
                fan = Child("Ventilation", new Vector3(-4.5f, 4.5f, 29.5f));
                b.Begin("Blades", fan);
                b.Ventilator();
                fragment = Child("Signal source", Piece);
                b.Begin("Scales", fragment);
                b.Spine();
                b.Begin("Luminous seams", fragment, signal);
                b.Seams();
                b.Flush();
                atlas = b.Swatches.CreateAtlas();
                paint.SetTexture("_BaseMap", atlas);
                fixtureFaces = TownDriveLightPass.FitGarden(root.transform, meshes);

                // The short throw catches the shelf and sacks as the signal pulses.
                glow = Lamp("Signal spill", Piece + new Vector3(-.29f, .14f, -.17f), 2.05f, 0);
                glow.color = new Color(.28f, 1, .91f);
                // Each soft pool spans two pairs of ceiling strips. Aim down
                // so light doesn't spill through the solid roof and fascia.
                for (int i = 0; i < 3; i++)
                {
                    float z = 21.05f + (2*i + .5f)*3.49f;
                    var lamp = Lamp("Aisle fill", new Vector3(0, 5.23f, z), 8.85f, 11.7f);
                    lamp.type = LightType.Spot;
                    lamp.spotAngle = 126;
                    lamp.innerSpotAngle = 88;
                    lamp.transform.localRotation = Quaternion.Euler(90, 0, 0);
                }
                Pose(0, 40, false, 0);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private Transform Child(string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root.transform, false);
            t.localPosition = position;
            return t;
        }

        private Light Lamp(string name, Vector3 position, float range, float intensity)
        {
            var light = Child(name, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.color = new Color(.95f, .97f, 1);
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        public void Show(bool visible)
        {
            if (!disposed && root.activeSelf != visible) root.SetActive(visible);
        }

        public void Pose(double time, double distance, bool collected, double foundAt)
        {
            if (disposed) return;
            float t = (float)time;
            fan.localRotation = Quaternion.Euler(0, 0, -153 * t);
            float release = collected ? Mathf.SmoothStep(0, 1, (float)(time - foundAt) / .78f) : 0;
            bool visible = release < 1;
            if (fragment.gameObject.activeSelf != visible) fragment.gameObject.SetActive(visible);
            glow.enabled = visible;
            if (!visible) return;
            float near = Mathf.Clamp01(1 - (float)distance / 16f);
            float pulse = .5f + .5f * Mathf.Sin(t * 4.5f);
            fragment.localPosition = Piece + Vector3.up * (.044f * Mathf.Sin(t * 2.25f) + release * .38f);
            // The spill lifts off the gravel with the piece during recovery.
            glow.transform.localPosition = fragment.localPosition + new Vector3(-.29f, .14f, -.17f);
            fragment.localRotation = Quaternion.Euler(5 * Mathf.Cos(t), 54 + 19 * Mathf.Sin(t) + 122 * release, -7);
            fragment.localScale = (1 - release) * Vector3.one;
            signal.SetColor("_EmissionColor", new Color(.21f, .98f, .91f) * (1.5f + pulse + 2 * release));
            glow.intensity = (.34f + near * (.75f + .55f * pulse) + 2 * release) * (1 - release);
        }

        private static void Release(Object item)
        {
            if (!item) return;
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root) root.SetActive(false);
            Release(root);
            foreach (var mesh in meshes) Release(mesh);
            Release(paint);
            Release(signal);
            Release(fixtureFaces);
            Release(atlas);
        }

        // The builder and its staging buffers live only until construction ends.
        // Keep each mesh within the 16-bit index range, even at dense plant tables.
        private sealed partial class Batch
        {
            private readonly TownDriveNursery owner;
            private const int BatchLimit = 62000;
            private readonly List<Vector3> vertices = new List<Vector3>(BatchLimit);
            private readonly List<Vector2> uv = new List<Vector2>(BatchLimit);
            private readonly List<int> indices = new List<int>(BatchLimit * 3 / 2);
            private readonly System.Random seed = new System.Random(5510);
            private float Rand(float span) => (float)seed.NextDouble() * span;
            private Transform parent;
            private string name;
            private Material material;
            public readonly Palette Swatches = new Palette();

            public Batch(TownDriveNursery owner) { this.owner = owner; }

            public void Begin(string label, Transform attach, Material finish = null)
            {
                Flush();
                parent = attach;
                name = label;
                material = finish ? finish : owner.paint;
            }

            public void Flush()
            {
                if (vertices.Count == 0) return;
                var mesh = new Mesh { name = name };
                owner.meshes.Add(mesh);
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                var section = new GameObject(name);
                section.transform.SetParent(parent, false);
                section.AddComponent<MeshFilter>().sharedMesh = mesh;
                section.AddComponent<MeshRenderer>().sharedMaterial = material;
                vertices.Clear();
                uv.Clear();
                indices.Clear();
            }

            private void Quad(int finish, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool triangle = false)
            {
                if (vertices.Count + 4 > BatchLimit) Flush();
                int k = vertices.Count;
                var tile = Swatches.Tile(finish);
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                uv.Add(tile.min); uv.Add(new Vector2(tile.xMin, tile.yMax)); uv.Add(tile.max);
                indices.Add(k); indices.Add(k + 1); indices.Add(k + 2);
                if (triangle) return;
                vertices.Add(d);
                uv.Add(new Vector2(tile.xMax, tile.yMin));
                indices.Add(k); indices.Add(k + 2); indices.Add(k + 3);
            }

            // Across is the reader's right. Rise is up, including on side-facing labels.
            private void Panel(int finish, Vector3 center, Vector3 across, Vector3 rise)
            {
                Vector3 a = center - (across + rise) * .5f;
                Quad(finish, a, a + rise, a + across + rise, a + across);
            }

            private static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
            private void Box(int c, float x, float y, float z, float w, float h, float d)
                => Block(c, new Vector3(x, y, z), w * X, h * Y, d * Z);

            private void Block(int c, Vector3 p, Vector3 w, Vector3 h, Vector3 d)
            {
                Panel(c, p - .5f * d, w, h);
                Panel(c, p + .5f * d, -w, h);
                Panel(c, p + .5f * w, d, h);
                Panel(c, p - .5f * w, -d, h);
                Panel(c, p + .5f * h, w, d);
                Panel(c, p - .5f * h, -w, d);
            }

            private void Rod(int c, Vector3 a, Vector3 b, float radius, int sides = 8, float tip = -1)
            {
                if (tip < 0) tip = radius;
                var axis = (b - a).normalized;
                var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Z : Y).normalized;
                var v = Vector3.Cross(axis, u);
                Vector3 previous = u;
                for (int i = 1; i <= sides; i++)
                {
                    float angle = 2 * Mathf.PI * i / sides;
                    var next = Mathf.Cos(angle) * u + Mathf.Sin(angle) * v;
                    Quad(c, a + radius * previous, a + radius * next, b + tip * next, b + tip * previous);
                    Quad(c, a, a + radius * next, a + radius * previous, default, true);
                    Quad(c, b, b + tip * previous, b + tip * next, default, true);
                    previous = next;
                }
            }

            private void Front(int id, float x, float y, float z, float w, float h)
                => Panel(id, new Vector3(x, y, z), w * X, h * Y);

            private void Side(int id, float x, float y, float z, float w, float h)
                => Panel(id, new Vector3(x, y, z), (x > 0 ? -w : w) * Z, h * Y);
        }
    }
}
