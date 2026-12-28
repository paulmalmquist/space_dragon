using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Sunlight coming back up from the Earth. The Earth fills nearly half of everything around the dragon, and
    /// the scene had only one weak lamp in its place and no Earth at all in its reflections. So whatever faced
    /// away from the sun was black, most of all against black space. This lights matte surfaces and mirrors the
    /// Earth in metal ones. It is worked out once, costs nothing per frame and saves the lamp.
    /// </summary>
    public sealed class EarthLight : IDisposable
    {
        const int Size = 64, Copies = 7;
        static readonly int[] Looks = { 1, 16, 64, 128, 256, 512, 512 };
        // What the nebula put into every reflection. Its brightest spots reach .03, too faint to see.
        static readonly Vector3 Space = new Vector3(.0015f, .0013f, .0055f);

        readonly Light lamp;
        readonly bool lampOn;
        readonly Texture mirrorBefore;
        readonly float strengthBefore;
        readonly Color sideBefore, groundBefore;
        Cubemap mirror;

        /// <summary>What a matte surface facing straight down receives.</summary>
        public Vector3 Below { get; }

        /// <param name="middle">From the camera to the middle of the Earth, in metres.</param>
        /// <param name="lamp">The lamp that stood in for this light. It may be missing.</param>
        public EarthLight(Vector3 middle, float radius, Vector3 sun, Color sunlight, float strength, Light lamp)
        {
            this.lamp = lamp;
            var earth = new EarthSky(middle, radius, sun, Vector3.Scale(Of(sunlight), EarthSky.Share) * strength, Space);

            mirror = new Cubemap(Size, TextureFormat.RGBAHalf, true)
                { name = "Space.earth-mirror", filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            for (int copy = 0; copy < Copies; copy++)
            {
                int size = Size >> copy; float roughness = EarthSky.Roughness(copy);
                var dots = new ushort[size * size * 4];
                for (int face = 0; face < 6; face++)
                {
                    for (int y = 0, k = 0; y < size; y++) for (int x = 0; x < size; x++, k += 4)
                    {
                        var light = earth.Mirrored(EarthSky.Way(face, (x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1), roughness, Looks[copy]);
                        dots[k] = Mathf.FloatToHalf(light.x); dots[k + 1] = Mathf.FloatToHalf(light.y); dots[k + 2] = Mathf.FloatToHalf(light.z);
                        dots[k + 3] = Mathf.FloatToHalf(1);
                    }
                    mirror.SetPixelData(dots, copy, (CubemapFace)face);
                }
            }
            mirror.Apply(false, true);

            mirrorBefore = Mirror; strengthBefore = RenderSettings.reflectionIntensity;
            sideBefore = RenderSettings.ambientEquatorColor; groundBefore = RenderSettings.ambientGroundColor;
            lampOn = lamp != null && lamp.enabled;
            Mirror = mirror; RenderSettings.reflectionIntensity = 1;
            Below = earth.Falling(Vector3.down);
            var beside = (earth.Falling(Vector3.left) + earth.Falling(Vector3.right) + earth.Falling(Vector3.forward) + earth.Falling(Vector3.back)) / 4;
            RenderSettings.ambientGroundColor = Of(Of(groundBefore) + Below);
            RenderSettings.ambientEquatorColor = Of(Of(sideBefore) + beside);
            if (lamp != null) lamp.enabled = false;
        }

        /// <summary>Puts the scene back exactly as it was.</summary>
        public void Dispose()
        {
            if (mirror == null) return;
            if (Mirror == mirror)
            {
                Mirror = mirrorBefore; RenderSettings.reflectionIntensity = strengthBefore;
                RenderSettings.ambientEquatorColor = sideBefore; RenderSettings.ambientGroundColor = groundBefore;
            }
            if (lamp != null) lamp.enabled = lampOn;
            if (Application.isPlaying) Object.Destroy(mirror); else Object.DestroyImmediate(mirror);
            mirror = null;
        }

        // Unity keeps the colors of lamps and of the ambient light as a screen would show them, not as light.
        static Vector3 Of(Color color) { color = color.linear; return new Vector3(color.r, color.g, color.b); }
        static Color Of(Vector3 light) => new Color(light.x, light.y, light.z).gamma;

        static Texture Mirror
        {
#if UNITY_2022_1_OR_NEWER
            get => RenderSettings.customReflectionTexture;
            set => RenderSettings.customReflectionTexture = value;
#else       // Its name in the reference engine that the checks compile against.
            get => RenderSettings.customReflection;
            set => RenderSettings.customReflection = value;
#endif
        }
    }
}
