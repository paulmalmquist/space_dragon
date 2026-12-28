// The few engine types the Earth's light touches (Runtime/Dogfight/EarthLight.cs). They remember what they are
// given and nothing more, so a check can read it back. Nothing is drawn.
using System.Collections.Generic;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color black => new Color(0, 0, 0);
        public static Color white => new Color(1, 1, 1);
        public Color linear => new Color(Light(r), Light(g), Light(b), a);
        public Color gamma => new Color(Screen(r), Screen(g), Screen(b), a);
        // The standard sRGB curve. Above 1 Unity uses a plain power; the two differ by under 1% near 1.
        static float Light(float v) => v <= .04045f ? v / 12.92f : v < 1 ? Mathf.Pow((v + .055f) / 1.055f, 2.4f) : Mathf.Pow(v, 2.2f);
        static float Screen(float v) => v <= .0031308f ? v * 12.92f : v < 1 ? 1.055f * Mathf.Pow(v, 1 / 2.4f) - .055f : Mathf.Pow(v, 1 / 2.2f);
    }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureFormat { RGBAHalf = 17 }
    public enum CubemapFace { PositiveX, NegativeX, PositiveY, NegativeY, PositiveZ, NegativeZ }
    [System.Flags] public enum HideFlags { None = 0, DontSave = 52 }
    public partial class Object { public HideFlags hideFlags; }
    public class Texture : Object { public int width, height; public FilterMode filterMode; }
    public sealed class Cubemap : Texture
    {
        public readonly Dictionary<(int copy, CubemapFace face), ushort[]> Dots = new Dictionary<(int, CubemapFace), ushort[]>();
        public bool Sent { get; private set; }
        public Cubemap(int size, TextureFormat format, bool copies) { width = height = size; }
        public void SetPixelData(ushort[] all, int copy, CubemapFace face) => Dots.Add((copy, face), (ushort[])all.Clone());
        public void Apply(bool copies, bool forget) => Sent = true;
    }
    public sealed class Light : Object { public bool enabled = true; public Color color; public float intensity; }
    public static class RenderSettings
    {
        public static Texture customReflection;
        public static float reflectionIntensity;
        public static Color ambientSkyColor, ambientEquatorColor, ambientGroundColor;
    }
    public static class Application { public static bool isPlaying => true; }
    public static partial class Mathf
    {
        public static ushort FloatToHalf(float value) => System.BitConverter.HalfToUInt16Bits((System.Half)value);
        public static float HalfToFloat(ushort value) => (float)System.BitConverter.UInt16BitsToHalf(value);
    }
}
