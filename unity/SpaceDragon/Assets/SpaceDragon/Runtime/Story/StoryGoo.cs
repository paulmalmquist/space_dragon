using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Spilled liquid on a lawn: a smooth outline, a thick round rim, low swells, and streaks where somebody slid through.
    /// They are what catches the lamps, and what makes it read as wet instead of as a cut-out.
    /// </summary>
    internal static class StoryGoo
    {
        /// <summary>How high it stands, and how far in from its edge it takes to get there, in meters.</summary>
        public const float Thick = .016f, Rim = .032f;
        private static readonly float[] In = { 0, .0015f, .006f, .013f, .022f };
        private static readonly float[] Rings = { .18f, .34f, .48f, .60f, .70f, .79f, .87f };
        private const int Middle = 19;

        /// <summary>The surface's height so far in from the edge. The edge itself goes under the grass.</summary>
        private static float Height(float inside, float bumps) { float k = 1 - Mathf.Clamp01(inside / Rim); return Thick * Mathf.Sqrt(1 - k * k) + bumps * (1 - k) - .003f; }
        private static float Swell(float x, float z) => .0021f * (Mathf.Sin(x * 25 + z * 11) + Mathf.Sin(z * 29 - x * 14 + 1) + .7f * Mathf.Sin(x * 17 - z * 37 + 2));
        private static float Streak(float across, float along) => .0019f * Mathf.Sin(across * 58 + 1.5f * Mathf.Sin(along * 3.1f) + .6f) + .0011f * Mathf.Sin(across * 109 + 1.2f * Mathf.Sin(along * 4.7f + 2)) + .0012f * Mathf.Sin(along * 19 + across * 7);

        /// <summary>A round spill. The edge is told as a distance from the middle for every direction.</summary>
        public static void Pool(Vector3 middle, Func<float, Vector2> edge, List<Vector3> v, List<int> f)
        {
            const int n = 120; int rings = Rings.Length, around = rings + 1 + In.Length;
            v.Add(new Vector3(middle.x, middle.y + Height(1, Swell(middle.x, middle.z)), middle.z));
            for (int i = 0; i < n; i++)
            {
                var out_ = edge(i * Mathf.PI * 2 / n); float far = out_.magnitude;
                for (int r = 0; r < around; r++)
                {
                    float inside = r < rings ? Mathf.Lerp(far, Rim, Rings[r] / .95f) : r == rings ? Rim : In[around - 1 - r]; var at = out_ * (1 - inside / far);
                    float x = middle.x + at.x, z = middle.z + at.y; v.Add(new Vector3(x, middle.y + Height(inside, Swell(x, z)), z));
                }
            }
            for (int i = 0; i < n; i++)
            {
                int a = 1 + i * around, b = 1 + (i + 1) % n * around; f.AddRange(new[] { 0, b, a });
                for (int r = 0; r + 1 < around; r++) f.AddRange(new[] { a + r, b + r, b + r + 1, a + r, b + r + 1, a + r + 1 });
            }
        }

        /// <summary>Corners across a trail.</summary>
        public static int Across => In.Length * 2 + Middle;

        /// <summary>
        /// A trail so far along a way, with a round front. Its shape depends only on the place, so it can grow. It starts
        /// low, to come out from under the pool it leaves.
        /// </summary>
        public static void Trail(Func<float, (Vector3 at, Vector3 side)> way, float length, Func<float, float, float> ground, List<Vector3> v, List<int> f)
        {
            const float step = .025f; const int round = 12; float front = Mathf.Min(.15f, length), plain = length - front; int body = Mathf.CeilToInt(plain / step), across = Across, rim = In.Length;
            for (int i = 0; i <= body + round; i++)
            {
                float turn = Mathf.Max(0, i - body) * (Mathf.PI * .5f / round), s = i <= body ? Mathf.Min(i * step, plain) : plain + front * Mathf.Sin(turn), narrow = i == body + round ? 0 : Mathf.Cos(turn), rise = Mathf.SmoothStep(.4f, 1, s / .5f);
                var (at, side) = way(s);
                float Half(int which) => narrow * (.17f + .026f * Mathf.Sin(6.1f * s + which * 2.1f + .4f) + .015f * Mathf.Sin(13.7f * s + which * 1.3f + 2) + .007f * Mathf.Sin(27 * s + which * 3 + 1));
                float left = Half(0), right = Half(1);
                for (int k = 0; k < across; k++)
                {
                    float off = k < rim ? Mathf.Min(In[k], left) - left : k >= across - rim ? right - Mathf.Min(In[across - 1 - k], right)
                        : Mathf.Lerp(Mathf.Min(Rim, left) - left, right - Mathf.Min(Rim, right), (k - rim) / (Middle - 1f));
                    var p = at + side * off; p.y = ground(p.x, p.z) + Height(Mathf.Min(left + off, right - off), Streak(off, s)) * rise; v.Add(p);
                }
                if (i == 0) continue;
                int b = i * across, a = b - across;
                for (int k = 0; k + 1 < across; k++) f.AddRange(new[] { a + k, b + k, b + k + 1, a + k, b + k + 1, a + k + 1 });
            }
        }
    }
}
