using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>
    /// Apply the outdoor fill only to the generated Town Drive scene. The
    /// existing sky, reflection probe, soft shadows and ACES grade stay bound.
    /// </summary>
    internal sealed class TownDriveDaylight : IDisposable
    {
        private const float HazeStart = 126, HazeEnd = 484;
        private static readonly Color Skylight = new Color(.48f, .585f, .72f);
        private static readonly Color Horizon = new Color(.365f, .398f, .422f);
        private static readonly Color Pavement = new Color(.235f, .212f, .17f);
        private static readonly Vector2 CloudSpan = new Vector2(352, 280);

        private readonly Scene scene;
        private readonly Light sun;
        private readonly Color previousSky, previousHorizon, previousGround;
        private readonly float previousStart, previousEnd;
        private readonly bool fill, haze;
        private readonly UniversalAdditionalLightData projection;
        private readonly Vector2 previousSize, previousOffset;
        private readonly Texture2D passingClouds;
        private Vector2 offset;
        private float phase;
        private bool disposed;

        public TownDriveDaylight(Scene scene)
        {
            var key = RenderSettings.sun;
            if (key == null || key.type != LightType.Directional || key.name != "TownDrive.Daylight.Sun" ||
                key.gameObject.scene != scene || SceneManager.GetActiveScene() != scene) return;
            this.scene = scene;
            sun = key;
            // Cool light on upward-facing surfaces and a low, warm bounce
            // under trees, porches and the van. Retain the imported HDR sky.
            fill = RenderSettings.ambientMode == AmbientMode.Trilight;
            if (fill)
            {
                previousSky = RenderSettings.ambientSkyColor;
                previousHorizon = RenderSettings.ambientEquatorColor;
                previousGround = RenderSettings.ambientGroundColor;
                RenderSettings.ambientSkyColor = Skylight;
                RenderSettings.ambientEquatorColor = Horizon;
                RenderSettings.ambientGroundColor = Pavement;
            }
            // At 200 m distant facades are already a little less contrasty.
            // The foreground, nearby junctions and traffic lights stay clear.
            haze = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear;
            if (haze)
            {
                previousStart = RenderSettings.fogStartDistance;
                previousEnd = RenderSettings.fogEndDistance;
                RenderSettings.fogStartDistance = HazeStart;
                RenderSettings.fogEndDistance = HazeEnd;
            }
            // The scene builder already binds this URP component. Leave any
            // authored cookie alone. No camera texture or shadow pass is added.
            if (sun.cookie != null) return;
            projection = sun.GetComponent<UniversalAdditionalLightData>();
            if (projection == null) return;
            previousSize = projection.lightCookieSize;
            previousOffset = projection.lightCookieOffset;
            passingClouds = CloudMask();
            projection.lightCookieSize = CloudSpan;
            projection.lightCookieOffset = offset;
            sun.cookie = passingClouds;
        }

        // Distort a few low-frequency, integer harmonics. The edges wrap on
        // both axes, including when the camera is travelling across the tile.
        internal static float Cover(float u, float v)
        {
            float a = u * (2 * Mathf.PI), b = v * (2 * Mathf.PI);
            float x = a + .39f*Mathf.Sin(2*b) + .12f*Mathf.Sin(4*a-5*b);
            float y = b + .35f*Mathf.Sin(a+b) + .11f*Mathf.Cos(5*a+3*b);
            float raw = .42f*Mathf.Cos(2*x+y) + .28f*Mathf.Sin(3*y-x) + .15f*Mathf.Cos(6*x-4*y)
                + .10f*Mathf.Cos(5*x+9*y) + .05f*Mathf.Sin(13*x-8*y);
            return Mathf.SmoothStep(0, 1, (raw + .19f) / .86f);
        }

        private static Texture2D CloudMask()
        {
            const int size = 128;
            var pixels = new Color32[size*size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Preserve at least 78% of direct sun, with a cooler penumbra.
                float shade = Cover((x + .5f)/size, (y + .5f)/size);
                pixels[y*size+x] = new Color32((byte)(255 - 55*shade), (byte)(255 - 51*shade),
                    (byte)(255 - 45*shade), 255);
            }
            var mask = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
                { name = "TownDrive · cloud transmission", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            mask.SetPixels32(pixels);
            mask.Apply(true, true);
            return mask;
        }

        public void Tick(float dt, bool paused)
        {
            if (paused || dt <= 0 || disposed || projection == null || sun == null ||
                SceneManager.GetActiveScene() != scene || RenderSettings.sun != sun ||
                sun.cookie != passingClouds || projection.lightCookieSize != CloudSpan ||
                projection.lightCookieOffset != offset) return;
            // A 200-second traverse in world space. Both the main and mirror
            // cameras see the same wind, independent of van speed and heading.
            phase = Mathf.Repeat(phase + dt/200, 1);
            offset = CloudSpan * phase;
            projection.lightCookieOffset = offset;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (passingClouds != null)
            {
                if (sun != null && sun.cookie == passingClouds)
                {
                    sun.cookie = null;
                    if (projection != null)
                    {
                        if (projection.lightCookieSize == CloudSpan) projection.lightCookieSize = previousSize;
                        if (projection.lightCookieOffset == offset) projection.lightCookieOffset = previousOffset;
                    }
                }
                if (Application.isPlaying) UnityEngine.Object.Destroy(passingClouds);
                else UnityEngine.Object.DestroyImmediate(passingClouds);
            }
            if (SceneManager.GetActiveScene() != scene) return;
            if (fill)
            {
                if (RenderSettings.ambientSkyColor == Skylight) RenderSettings.ambientSkyColor = previousSky;
                if (RenderSettings.ambientEquatorColor == Horizon) RenderSettings.ambientEquatorColor = previousHorizon;
                if (RenderSettings.ambientGroundColor == Pavement) RenderSettings.ambientGroundColor = previousGround;
            }
            if (haze)
            {
                if (Mathf.Approximately(RenderSettings.fogStartDistance, HazeStart)) RenderSettings.fogStartDistance = previousStart;
                if (Mathf.Approximately(RenderSettings.fogEndDistance, HazeEnd)) RenderSettings.fogEndDistance = previousEnd;
            }
        }
    }
}
