using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Everything made of light, drawn fresh each frame into one mesh: ribbons,
    /// sparks, shields, wings, streaks in the sky. Also the soft shade under feet.
    /// </summary>
    internal sealed class StoryFx
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Ink { public Vector3 at, along; public Color color; public Vector2 uv; }
        [StructLayout(LayoutKind.Sequential)]
        private struct Dark { public Vector3 at, disc; }

        public struct Spark
        {
            public Vector3 at, speed;
            public Color color;
            public float size, age, life, drag, fall, streak, floor, wander;
            public bool bounce;
        }

        private readonly Mesh air, floor;
        private Ink[] ink = new Ink[8192];
        private int[] faces = new int[24576];
        private int inks, corners;
        private Dark[] dark = new Dark[512];
        private int[] darkFaces = new int[768];
        private int darks, darkCorners;
        public readonly List<Spark> sparks = new List<Spark>();
        private readonly Camera lens;
        private readonly System.Random dice = new System.Random(77);
        private Vector3 eye, right, up;
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };
        private static readonly VertexAttributeDescriptor[] DarkLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3)
        };
        public float Chance() => (float)dice.NextDouble();
        public float Chance(float low, float high) => low + (high - low) * (float)dice.NextDouble();
        public Vector3 Scatter() => new Vector3(Chance(-1, 1), Chance(-1, 1), Chance(-1, 1));

        public StoryFx(Transform stage, Camera lens, StoryPaint paint)
        {
            this.lens = lens;
            Mesh Piece(string name, Material material)
            {
                var mesh = paint.Keep(new Mesh { name = name, indexFormat = IndexFormat.UInt32 });
                mesh.MarkDynamic();
                var thing = new GameObject(name);
                thing.transform.SetParent(stage, false);
                thing.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = thing.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                return mesh;
            }
            air = Piece("Story.light", paint.Air("Story.light"));
            floor = Piece("Story.shade", paint.Shade("Story.shade"));
        }

        public void Begin()
        {
            inks = corners = darks = darkCorners = 0;
            eye = lens.transform.position; right = lens.transform.right; up = lens.transform.up;
        }

        private void Room(int vertices, int indices)
        {
            if (inks + vertices > ink.Length) Array.Resize(ref ink, Mathf.Max(ink.Length * 2, inks + vertices));
            if (corners + indices > faces.Length) Array.Resize(ref faces, Mathf.Max(faces.Length * 2, corners + indices));
        }

        private int Dot(Vector3 at, Vector3 along, Color color, float u, float v)
        {
            ink[inks] = new Ink { at = at, along = along, color = color, uv = new Vector2(u, v) };
            return inks++;
        }
        private void Face(int a, int b, int c) { faces[corners++] = a; faces[corners++] = b; faces[corners++] = c; }

        /// <summary>A soft line of light through the points. Widths and colors may change along it.</summary>
        public void Ribbon(IList<Vector3> path, Func<float, float> width, Func<float, Color> color, int count = -1)
        {
            int n = count < 0 ? path.Count : count;
            if (n < 2) return;
            Room(n * 2, (n - 1) * 6);
            int first = inks;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                var along = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                var tint = color(t); float w = width(t);
                Dot(path[i], along, tint, -1, w); Dot(path[i], along, tint, 1, w);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = first + i * 2;
                Face(a, a + 1, a + 3); Face(a, a + 3, a + 2);
            }
        }

        public void Line(Vector3 a, Vector3 b, float width, Color color)
        {
            Room(4, 6);
            var along = (b - a).normalized;
            int k = Dot(a, along, color, -1, width); Dot(a, along, color, 1, width); Dot(b, along, color, -1, width); Dot(b, along, color, 1, width);
            Face(k, k + 1, k + 3); Face(k, k + 3, k + 2);
        }

        private readonly Vector3[] flame = new Vector3[8];
        /// <summary>
        /// A small jet's flame: a hot thin core in a wider, dimmer sheath, both narrowing to nothing, with a loose tail. The
        /// bright knots near the nozzle are round, so it also holds up from straight behind.
        /// </summary>
        public void Flame(Vector3 from, Vector3 way, float length, float width, Color tint, float time, float seed)
        {
            int n = flame.Length; float Loose(float u, float other) => (Mathf.PerlinNoise(time * 7 - u * 2.6f, seed * 5.7f + other) - .5f) * 2 * u * u * width * 1.6f;
            for (int i = 0; i < n; i++) { float u = i / (n - 1f); flame[i] = from + way * (length * u) + right * Loose(u, 0) + up * Loose(u, 40); }
            for (int layer = 0; layer < 2; layer++)
            {
                Room(n * 2, (n - 1) * 6); int first = inks;
                for (int i = 0; i < n; i++)
                {
                    float u = i / (n - 1f), left = Mathf.Max(0, 1 - u * (layer == 0 ? 1 : 1.5f)); var along = (flame[Mathf.Min(i + 1, n - 1)] - flame[Mathf.Max(i - 1, 0)]).normalized;
                    float wide = width * (layer == 0 ? (.62f + .9f * u) * Mathf.Sqrt(left) : .36f * Mathf.Sqrt(left));
                    var color = layer == 0 ? tint * (.75f * left * left) : Color.Lerp(tint, Color.white * Mathf.Max(tint.r, Mathf.Max(tint.g, tint.b)), .30f + .60f * left) * (1.35f * left);
                    Dot(flame[i], along, color, -1, wide); Dot(flame[i], along, color, 1, wide);
                }
                for (int i = 0; i < n - 1; i++) { int a = first + i * 2; Face(a, a + 1, a + 3); Face(a, a + 3, a + 2); }
            }
            for (int i = 0; i < 3; i++) Glow(from + way * (length * (.06f + .13f * i)), width * (.80f - .14f * i), Color.Lerp(tint, Color.white, .30f) * (.42f - .10f * i), 8);
        }

        /// <summary>A soft round glow that always faces the camera.</summary>
        public void Glow(Vector3 at, float radius, Color color, int sides = 12)
        {
            Disc(at, right * radius, up * radius, color, sides);
        }

        public void Disc(Vector3 at, Vector3 u, Vector3 v, Color color, int sides = 16)
        {
            Room(sides + 1, sides * 3);
            int middle = Dot(at, Vector3.up, color, 0, 0);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                Dot(at + u * Mathf.Cos(a) + v * Mathf.Sin(a), Vector3.up, color, 1, 0);
            }
            for (int i = 0; i < sides; i++) Face(middle, middle + 1 + i, middle + 1 + (i + 1) % sides);
        }

        public void Ring(Vector3 at, Vector3 u, Vector3 v, float width, Color color, int sides = 40, float from = 0, float to = 1)
        {
            Room((sides + 1) * 2, sides * 6);
            int first = inks;
            for (int i = 0; i <= sides; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)sides) * Mathf.PI * 2;
                var p = at + u * Mathf.Sin(a) + v * Mathf.Cos(a);
                var along = (u * Mathf.Cos(a) - v * Mathf.Sin(a)).normalized;
                Dot(p, along, color, -1, width); Dot(p, along, color, 1, width);
            }
            for (int i = 0; i < sides; i++) { int a = first + i * 2; Face(a, a + 1, a + 3); Face(a, a + 3, a + 2); }
        }

        /// <summary>A bubble: bright where it curves away, nearly clear in the middle.</summary>
        public void Bubble(Vector3 at, Vector3 size, Quaternion turn, Color rim, Color core, float ripple, float time, Vector3 cap, float open = 2)
        {
            const int rows = 18, around = 28;
            Room((rows + 1) * (around + 1), rows * around * 6);
            int first = inks;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= around; i++)
                {
                    float lat = Mathf.PI * j / rows, lon = Mathf.PI * 2 * i / around;
                    var n = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                    var dir = turn * n;
                    float wave = 1 + ripple * Mathf.Sin(9 * n.y + 4 * lon + time * 5) * .5f;
                    var p = at + turn * Vector3.Scale(n, size) * wave;
                    float face = Mathf.Abs(Vector3.Dot(dir, (eye - p).normalized));
                    float edge = Mathf.Pow(1 - face, 2.6f);
                    float cover = open >= 2 ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(open, open + .35f, Vector3.Dot(dir, cap)));
                    float hex = .75f + .25f * Mathf.Sin(lon * 14) * Mathf.Sin(lat * 14);
                    var tint = (core * hex + rim * edge) * cover;
                    tint.a = 0;
                    Dot(p, Vector3.up, tint, 0, 0);
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < around; i++)
                {
                    int a = first + j * (around + 1) + i, b = a + around + 1;
                    Face(a, a + 1, b + 1); Face(a, b + 1, b);
                }
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            Room(3, 3);
            int k = Dot(a, Vector3.up, ca, 0, 0); Dot(b, Vector3.up, cb, 0, 0); Dot(c, Vector3.up, cc, 0, 0);
            Face(k, k + 1, k + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ab, Color cd)
        {
            Triangle(a, b, c, ab, ab, cd); Triangle(a, c, d, ab, cd, cd);
        }

        public void Mark(Vector3 at, Vector3 u, Vector3 v, float width, Color color, float grow = 1)
        {
            // The sign on every pod: a small ring, and a line that curves back to it.
            float r = .60f;
            Ring(at, u * r, v * r, width, color, 32, 0, Mathf.Clamp01(grow * 1.6f));
            if (grow <= .35f) return;
            const int n = 24;
            Room((n + 1) * 2, n * 6);
            int first = inks;
            float reach = Mathf.Clamp01((grow - .35f) / .65f);
            Vector3 Point(float t)
            {
                float a = Mathf.Lerp(-.35f, 3.5f, t), k = 1.28f * Mathf.Lerp(1, .92f, t);
                return at + u * (k * Mathf.Cos(a)) + v * (k * Mathf.Sin(a) - .05f);
            }
            for (int i = 0; i <= n; i++)
            {
                float t = reach * i / n;
                var p = Point(t); var along = (Point(t + .02f) - p).normalized;
                Dot(p, along, color, -1, width); Dot(p, along, color, 1, width);
            }
            for (int i = 0; i < n; i++) { int a = first + i * 2; Face(a, a + 1, a + 3); Face(a, a + 3, a + 2); }
        }

        /// <summary>Soft shade on the ground under something.</summary>
        public void Shade(Vector3 at, Vector3 u, Vector3 v, float strength)
        {
            if (darks + 4 > dark.Length) { Array.Resize(ref dark, dark.Length * 2); Array.Resize(ref darkFaces, darkFaces.Length * 2); }
            int k = darks;
            dark[darks++] = new Dark { at = at - u - v, disc = new Vector3(-1, -1, strength) };
            dark[darks++] = new Dark { at = at + u - v, disc = new Vector3(1, -1, strength) };
            dark[darks++] = new Dark { at = at + u + v, disc = new Vector3(1, 1, strength) };
            dark[darks++] = new Dark { at = at - u + v, disc = new Vector3(-1, 1, strength) };
            foreach (int i in new[] { 0, 2, 1, 0, 3, 2 }) darkFaces[darkCorners++] = k + i;
        }

        public void Burst(Vector3 at, int count, Color color, float speed, float size, float life, float fall = 0, float drag = 2, float streak = 0)
        {
            for (int i = 0; i < count; i++)
                sparks.Add(new Spark
                {
                    at = at, speed = UnityVector() * (speed * Chance(.35f, 1)), color = color * Chance(.6f, 1.2f), size = size * Chance(.5f, 1.2f),
                    life = life * Chance(.5f, 1.1f), fall = fall, drag = drag, streak = streak, floor = float.NegativeInfinity
                });
        }
        public Vector3 UnityVector() { var v = Scatter(); return v.sqrMagnitude > .001f ? v.normalized : Vector3.up; }

        public void Tick(float seconds)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                s.age += seconds;
                if (s.age >= s.life) { sparks[i] = sparks[sparks.Count - 1]; sparks.RemoveAt(sparks.Count - 1); continue; }
                s.speed *= Mathf.Exp(-s.drag * seconds);
                s.speed.y -= s.fall * seconds;
                if (s.wander > 0) s.speed += Scatter() * (s.wander * seconds);
                s.at += s.speed * seconds;
                if (s.at.y < s.floor) { s.at.y = s.floor; if (s.bounce) { s.speed.y *= -.35f; s.speed.x *= .6f; s.speed.z *= .6f; } else s.speed = Vector3.zero; }
                sparks[i] = s;
                float t = s.age / s.life, fade = Mathf.Min(1, (1 - t) * 2.2f) * Mathf.Min(1, s.age * 18);
                var tint = s.color * fade; tint.a = s.color.a * fade;
                if (s.streak > 0 && s.speed.sqrMagnitude > .01f) Line(s.at, s.at - s.speed * s.streak, s.size, tint);
                else Glow(s.at, s.size, tint, 7);
            }
        }

        public void End()
        {
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            air.Clear();
            if (corners > 0)
            {
                air.SetVertexBufferParams(inks, Layout); air.SetVertexBufferData(ink, 0, 0, inks, 0, quiet);
                air.SetIndexBufferParams(corners, IndexFormat.UInt32); air.SetIndexBufferData(faces, 0, 0, corners, quiet);
                air.subMeshCount = 1; air.SetSubMesh(0, new SubMeshDescriptor(0, corners), quiet);
            }
            air.bounds = new Bounds(eye, Vector3.one * 4000);
            floor.Clear();
            if (darkCorners > 0)
            {
                floor.SetVertexBufferParams(darks, DarkLayout); floor.SetVertexBufferData(dark, 0, 0, darks, 0, quiet);
                floor.SetIndexBufferParams(darkCorners, IndexFormat.UInt32); floor.SetIndexBufferData(darkFaces, 0, 0, darkCorners, quiet);
                floor.subMeshCount = 1; floor.SetSubMesh(0, new SubMeshDescriptor(0, darkCorners), quiet);
            }
            floor.bounds = new Bounds(eye, Vector3.one * 400);
        }
    }
}
