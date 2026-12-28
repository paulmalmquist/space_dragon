using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Installed inside the route's daylight/after-rain lifetime. Both cameras
        // use the same world sky. No extra geometry, camera or probe refresh.
        Material palmettoSky, precedingSky;
        Color precedingFill, precedingBounce, precedingFog;
        bool adjustedFill, adjustedFog;
        static readonly Color OpenSkyFill = new Color(.515f, .62f, .755f);
        static readonly Color StreetBounce = new Color(.418f, .446f, .465f);
        static readonly Color CoastalHaze = new Color(.735f, .802f, .855f);

        void InstallPalmettoAtmosphere()
        {
            var sun = RenderSettings.sun;
            if (palmettoSky || !sun || sun.gameObject.scene != gameObject.scene ||
                SceneManager.GetActiveScene() != gameObject.scene ||
                System.Environment.GetEnvironmentVariable("SD_TOWN_ATMOSPHERE") == "0") return;
            var shader = Resources.Load<Shader>("PalmettoSky");
            if (!shader || !shader.isSupported) return;
            var clouds = Resources.Load<Texture2D>("PalmettoClouds");
            if (!clouds) return;

            precedingSky = RenderSettings.skybox;
            palmettoSky = new Material(shader) { name = "TownDrive coastal afternoon" };
            palmettoSky.SetTexture("_CloudLight", clouds);
            palmettoSky.SetVector("_TowardSun", -sun.transform.forward);
            RenderSettings.skybox = palmettoSky;

            adjustedFill = RenderSettings.ambientMode == AmbientMode.Trilight;
            if (adjustedFill)
            {
                precedingFill = RenderSettings.ambientSkyColor;
                precedingBounce = RenderSettings.ambientEquatorColor;
                RenderSettings.ambientSkyColor = OpenSkyFill;
                RenderSettings.ambientEquatorColor = StreetBounce;
            }
            // Keep the daylight pass's clear foreground and leave the optional
            // exponential street mist alone. Match the sky at the vanishing point.
            adjustedFog = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear;
            if (adjustedFog)
            {
                precedingFog = RenderSettings.fogColor;
                RenderSettings.fogColor = CoastalHaze;
            }
            palmettoSky.SetColor("_Horizon", RenderSettings.fog ? RenderSettings.fogColor : CoastalHaze);
        }

        void RestorePalmettoAtmosphere()
        {
            if (!palmettoSky) return;
            if (SceneManager.GetActiveScene() == gameObject.scene)
            {
                if (RenderSettings.skybox == palmettoSky) RenderSettings.skybox = precedingSky;
                if (adjustedFog && RenderSettings.fogColor == CoastalHaze) RenderSettings.fogColor = precedingFog;
                if (adjustedFill && RenderSettings.ambientSkyColor == OpenSkyFill) RenderSettings.ambientSkyColor = precedingFill;
                if (adjustedFill && RenderSettings.ambientEquatorColor == StreetBounce) RenderSettings.ambientEquatorColor = precedingBounce;
            }
            Destroy(palmettoSky);
            palmettoSky = precedingSky = null;
        }
    }
}
