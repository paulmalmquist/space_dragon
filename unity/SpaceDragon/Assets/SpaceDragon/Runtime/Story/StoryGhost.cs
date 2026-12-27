using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// The pod's own picture of the dragon it was meant to carry: the real design,
    /// drawn in light. Parts it can't remember yet flicker, or aren't there.
    /// </summary>
    internal sealed class StoryGhost
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Ink { public Vector3 at, along; public Color color; public Vector2 uv; }

        private readonly Vector3[] place, normal;
        private readonly byte[] kind;
        private readonly Ink[] ink;
        private readonly Mesh mesh;
        private readonly MeshRenderer pane;
        public readonly Transform root;
        public float Size = 2.1f, Reveal, Power = 1;
        public float Tail, Wing, Legs;            // how much of each part has come back
        public Color Tint = new Color(.36f, .80f, 1);
        private readonly System.Random dice = new System.Random(5);
        private readonly float[] slip = new float[24];
        private float slipIn;

        public StoryGhost(Transform stage, StoryPaint paint)
        {
            var file = new StoryFiles.Reader(StoryFiles.Bytes("dragon.dat"), "DRG1");
            int count = file.One<int>(), corners = file.One<int>();
            place = file.Many<Vector3>(count);
            var small = file.Many<Small4>(count);
            var faces = file.Many<ushort>(corners);
            normal = new Vector3[count]; kind = new byte[count]; ink = new Ink[count];
            for (int i = 0; i < count; i++) { normal[i] = new Vector3(small[i].x, small[i].y, small[i].z).normalized; kind[i] = (byte)small[i].w; }
            mesh = paint.Keep(new Mesh { name = "Story.ghost" }); mesh.MarkDynamic();
            mesh.SetVertexBufferParams(count, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetIndexBufferParams(corners, IndexFormat.UInt16); mesh.SetIndexBufferData(faces, 0, 0, corners);
            mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, corners));
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3);
            root = new GameObject("Story.ghost").transform; root.SetParent(stage, false);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            pane = root.gameObject.AddComponent<MeshRenderer>(); pane.sharedMaterial = paint.Air("Story.ghost");
            pane.shadowCastingMode = ShadowCastingMode.Off; pane.receiveShadows = false; pane.lightProbeUsage = LightProbeUsage.Off; pane.reflectionProbeUsage = ReflectionProbeUsage.Off;
            root.gameObject.SetActive(false);
        }

        public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        /// <summary>A place on the dragon, in the world.</summary>
        public Vector3 Spot(Vector3 at) => root.TransformPoint(at);

        public void Tick(float seconds, float time, Vector3 eye, bool calm)
        {
            if (!root.gameObject.activeSelf) return;
            root.localScale = Vector3.one * Size;
            var look = root.InverseTransformPoint(eye);
            slipIn -= seconds;
            float whole = (Tail + Wing + Legs) / 3;
            if (slipIn < 0)
            {
                // It can't hold itself together yet.
                bool hit = !calm && dice.NextDouble() < .45 * (1 - whole);
                for (int i = 0; i < slip.Length; i++) slip[i] = hit && dice.NextDouble() < .3 ? ((float)dice.NextDouble() - .5f) * .10f : 0;
                slipIn = hit ? .05f + .07f * (float)dice.NextDouble() : .15f + .7f * (float)dice.NextDouble();
            }
            float flap = Mathf.Sin(time * 2.1f), edge = Mathf.Lerp(.42f, -.46f, Reveal), flick = .75f + .25f * Mathf.Sin(time * 23) * Mathf.Sin(time * 7.3f);
            for (int i = 0; i < place.Length; i++)
            {
                var p = place[i]; var n = normal[i];
                float wide = Mathf.Abs(p.x);
                if (kind[i] == 1 && wide > .05f) { float lift = Mathf.Pow(wide - .05f, 1.25f); p.y += lift * .34f * flap; p.z -= lift * .06f * flap; }
                float back = Mathf.Max(0, -p.z - .05f);
                p.x += back * .16f * Mathf.Sin(time * 1.6f + p.z * 7); p.y += back * .05f * Mathf.Sin(time * 1.1f + p.z * 5);
                float fore = Mathf.Max(0, p.z - .10f); p.x += fore * .18f * Mathf.Sin(time * .8f); p.y += fore * .10f * Mathf.Sin(time * 1.2f + 1);
                p.x += slip[Mathf.Clamp((int)((p.y + .3f) * 40), 0, slip.Length - 1)];
                var view = (look - p).normalized;
                float face = Mathf.Abs(Vector3.Dot(n, view)), rim = (1 - face) * (1 - face);
                float here = 1;
                if (kind[i] == 2) here = Mathf.Lerp(.05f * flick, 1, Legs);
                else if (kind[i] == 1 && place[i].x > .02f) here = Mathf.Lerp(.10f * flick, 1, Wing);
                float tail = Mathf.InverseLerp(-.02f, -.12f, place[i].z);
                if (tail > 0 && kind[i] != 1) here *= Mathf.Lerp(1, Mathf.Lerp(.07f * flick, 1, Tail), tail);
                float come = Mathf.Clamp01((place[i].z - edge) * 14), hot = Mathf.Clamp01(1 - Mathf.Abs(place[i].z - edge) * 22) * (Reveal < 1 ? 1 : 0);
                float glow = (.035f + .60f * rim + .25f * rim * rim) * here * come + hot * .5f;
                var c = Tint * (glow * Power); c.a = 0;
                ink[i] = new Ink { at = p, along = Vector3.up, color = c };
            }
            mesh.SetVertexBufferData(ink, 0, 0, ink.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }
    }

    /// <summary>The town at night, seen from very high up: a thousand small lights.</summary>
    internal sealed class StoryMap
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Ink { public Vector3 at, along; public Color color; public Vector2 uv; }
        public readonly Transform root;
        private readonly Mesh mesh;
        private const float Scale = 1 / 230f;
        public static readonly Vector3 Middle = new Vector3(70, 0, -118);
        public readonly bool[] water; public readonly Vector3 waterMiddle; public readonly float waterHalf; public readonly int waterSize;
        public readonly Vector4[] lamps;

        public StoryMap(Transform stage, StoryPaint paint)
        {
            var file = new StoryFiles.Reader(StoryFiles.Bytes("town.dat"), "SDW1");
            float x = file.One<float>(), z = file.One<float>(); waterHalf = file.One<float>(); waterSize = (int)file.One<float>(); waterMiddle = new Vector3(x, 0, z);
            var bits = file.Many<byte>(waterSize * waterSize / 8); water = new bool[waterSize * waterSize];
            for (int i = 0; i < water.Length; i++) water[i] = (bits[i >> 3] >> (7 - (i & 7)) & 1) != 0;
            lamps = file.Many<Vector4>(file.One<int>());
            var drawn = new StoryFiles.Reader(StoryFiles.Bytes("map.dat"), "SMP1");
            var ink = new List<Ink>(); var faces = new List<int>();
            Vector3 Flat(float a, float b) => (new Vector3(a, 0, b) - Middle) * Scale;
            float Fade(Vector3 p) => Mathf.Clamp01((1.17f - p.magnitude) * 6);
            void Stroke(float x0, float z0, float x1, float z1, float width, Color color)
            {
                Vector3 a = Flat(x0, z0), b = Flat(x1, z1), along = (b - a).normalized; int k = ink.Count; color.a = 0;
                foreach (var p in new[] { a, b }) foreach (int side in new[] { -1, 1 }) ink.Add(new Ink { at = p, along = along, color = color * Fade(p), uv = new Vector2(side, width) });
                faces.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
            }
            int count = drawn.One<int>(); var number = drawn.Many<float>(count * 5);
            for (int i = 0; i < count; i++) { float wide = number[i * 5 + 4]; Stroke(number[i * 5], number[i * 5 + 1], number[i * 5 + 2], number[i * 5 + 3], .0022f + wide * .00042f, wide > 10 ? new Color(1.0f, .74f, .42f) * .85f : new Color(.34f, .72f, 1) * (wide > 4 ? .55f : .28f)); }
            count = drawn.One<int>(); number = drawn.Many<float>(count * 5);
            for (int i = 0; i < count; i++)
            {
                float c = Mathf.Cos(number[i * 5 + 4]), n = Mathf.Sin(number[i * 5 + 4]), a = number[i * 5 + 2] * .46f, b = number[i * 5 + 3] * .46f; int k = ink.Count;
                var tint = Color.Lerp(new Color(.16f, .42f, .75f), new Color(.95f, .66f, .32f), Mathf.Repeat(i * .618f, 1) < .4f ? .8f : .05f) * .30f; tint.a = 0;
                foreach (var (u, v) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var p = Flat(number[i * 5] + u * a * c - v * b * n, number[i * 5 + 1] + u * a * n + v * b * c); ink.Add(new Ink { at = p + Vector3.up * .006f, along = Vector3.up, color = tint * Fade(p) }); }
                faces.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            count = drawn.One<int>(); number = drawn.Many<float>(count * 5);
            for (int i = 0; i < count; i++) Stroke(number[i * 5], number[i * 5 + 1], number[i * 5 + 2], number[i * 5 + 3], .0042f, new Color(.08f, .42f, 1.0f) * .8f);
            mesh = paint.Keep(new Mesh { name = "Story.map", indexFormat = IndexFormat.UInt32 });
            mesh.SetVertexBufferParams(ink.Count, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetVertexBufferData(ink, 0, 0, ink.Count);
            mesh.SetIndexBufferParams(faces.Count, IndexFormat.UInt32); mesh.SetIndexBufferData(faces, 0, 0, faces.Count);
            mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, faces.Count)); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3);
            root = new GameObject("Story.map").transform; root.SetParent(stage, false);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var pane = root.gameObject.AddComponent<MeshRenderer>(); pane.sharedMaterial = paint.Air("Story.map");
            pane.shadowCastingMode = ShadowCastingMode.Off; pane.receiveShadows = false; pane.lightProbeUsage = LightProbeUsage.Off; pane.reflectionProbeUsage = ReflectionProbeUsage.Off;
            root.gameObject.SetActive(false);
        }

        private Vector3 Cell(int i, int j) => waterMiddle + new Vector3((i + .5f) / waterSize * 2 - 1, 0, (j + .5f) / waterSize * 2 - 1) * waterHalf;
        public Vector3 Spot(Vector3 town, float up = 0) { var p = (town - Middle) * Scale; p.y = up; return root.TransformPoint(p); }
        public bool Wet(float x, float z)
        {
            int i = (int)(((x - waterMiddle.x) / waterHalf + 1) * .5f * waterSize), j = (int)(((z - waterMiddle.z) / waterHalf + 1) * .5f * waterSize);
            return i >= 0 && j >= 0 && i < waterSize && j < waterSize && water[j * waterSize + i];
        }
    }
}
