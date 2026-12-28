using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// The palm crowns' shade on the yard. The moon is half a degree wide, so leaves twelve meters off throw a soft patch
    /// with no edges. Live shadows can't do that: they drew every leaflet across the family's faces. So the crowns stay out
    /// of the live shadows, and this picture, worked out once from the yard's own leaves, goes in front of the moon instead.
    /// </summary>
    internal static class StoryShade
    {
        /// <summary>Leaves higher than this are a palm's. Nothing in the yard grows between the bushes and the crowns.</summary>
        public const float Crown = 2.6f;
        public const int Pixels = 512;
        /// <summary>How many meters the picture covers, and the place at its middle.</summary>
        public const float Size = 28;
        public static readonly Vector3 Middle = new Vector3(3, 1.2f, 1);
        /// <summary>How far the moon's width softens an edge to either side, twelve meters behind it.</summary>
        public const float Soft = 12 * .00465f;

        /// <summary>How much of the moon gets past the leaves, 0 to 1, a pixel at a time. Rows go up the light's own up.</summary>
        public static float[] Past(Vector3[] points, int[] faces, Quaternion light)
        {
            const float pixel = Size / Pixels; var cover = new float[Pixels * Pixels]; var turn = Quaternion.Inverse(light);
            var flat = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++) { var p = turn * (points[i] - Middle); flat[i] = new Vector2(p.x / pixel + Pixels * .5f - .5f, p.y / pixel + Pixels * .5f - .5f); }
            for (int f = 0; f + 2 < faces.Length; f += 3)
            {
                Vector2 a = flat[faces[f]], b = flat[faces[f + 1]] - a, c = flat[faces[f + 2]] - a;
                float area = Mathf.Abs(b.x * c.y - b.y * c.x) * .5f; int count = Mathf.Clamp(Mathf.CeilToInt(area * 6), 1, 64);
                for (int i = 0; i < count; i++)
                {
                    // Evenly over the leaf, each point with its part of the area.
                    float s = Mathf.Sqrt((i + .5f) / count), v = i * .618034f; v -= Mathf.Floor(v);
                    float x = a.x + b.x * s * (1 - v) + c.x * s * v, y = a.y + b.y * s * (1 - v) + c.y * s * v;
                    int l = Mathf.FloorToInt(x), t = Mathf.FloorToInt(y); if (l < 1 || t < 1 || l > Pixels - 3 || t > Pixels - 3) continue;
                    float r = x - l, u = y - t, much = area / count; int at = t * Pixels + l;
                    cover[at] += much * (1 - r) * (1 - u); cover[at + 1] += much * r * (1 - u); cover[at + Pixels] += much * (1 - r) * u; cover[at + Pixels + 1] += much * r * u;
                }
            }
            // The moon's disc, about three pixels across.
            const float radius = Soft / pixel; float side = Mathf.Clamp01(radius + .5f - 1), corner = Mathf.Clamp01(radius + .5f - 1.414214f), all = 1 + 4 * side + 4 * corner;
            var past = new float[cover.Length];
            for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
            {
                int at = y * Pixels + x; if (x == 0 || y == 0 || x == Pixels - 1 || y == Pixels - 1) { past[at] = 1; continue; }
                float sum = cover[at] + side * (cover[at - 1] + cover[at + 1] + cover[at - Pixels] + cover[at + Pixels])
                    + corner * (cover[at - Pixels - 1] + cover[at - Pixels + 1] + cover[at + Pixels - 1] + cover[at + Pixels + 1]);
                past[at] = Mathf.Exp(-sum / all);       // leaves lie over one another by chance
            }
            return past;
        }

        public static Texture2D Picture(float[] past)
        {
            var pixels = new Color32[past.Length];
            for (int i = 0; i < pixels.Length; i++) { byte light = (byte)(255 * Mathf.Clamp01(past[i]) + .5f); pixels[i] = new Color32(light, light, light, 255); }
            var picture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, true, true) { name = "Story.shade.palms", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            picture.SetPixels32(pixels); picture.Apply(true, true);
            return picture;
        }
    }
}
