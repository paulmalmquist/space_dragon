using System;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // New looks wait here, switched off, until they win in a Windows player. To film them without changing the
    // tuning asset: SpaceDragon.exe -dogfightNewLooks all (or some of earth,travel,breakup).
    public sealed partial class DogfightEncounter
    {
        EarthLight earthLight;
        NearOrbitBackdrop earth;
        bool closeBreakup;
        /// <summary>The Earth is as bright as it is from orbit, and lights the ship.</summary>
        public bool EarthLit => earthLight != null;

        void InitializeLooks()
        {
            // The names the scene is built with (Editor/Dogfight/DogfightProject.cs). Without an Earth nothing changes.
            var planet = GameObject.Find("Near orbit planet.visual-only");
            earth = planet != null ? planet.GetComponent<NearOrbitBackdrop>() : null;
            closeBreakup = tuning.EnableCloseBreakup || Wanted("breakup");
            foreach (var blast in blastVisuals) blast.Close = closeBreakup;
            if (earth == null) return;
            if (tuning.EnableEarthLight || Wanted("earth")) LightFromEarth();
            earth.Travels = tuning.EnableEarthPassing || Wanted("travel");
            if (EarthLit || earth.Travels || closeBreakup)
                Debug.Log($"[Dogfight] New looks: earth={EarthLit} travel={earth.Travels} breakup={closeBreakup}");
        }

        void LightFromEarth()
        {
            var lamp = GameObject.Find("Space.fill.planet-bounce"); var sun = RenderSettings.sun;
            if (sun == null) { Debug.LogWarning("[Dogfight] No sun in this scene, so the Earth stays as it was."); return; }
            earthLight = new EarthLight(earth.CameraOffset, earth.transform.lossyScale.x * .5f, -sun.transform.forward,
                sun.color, sun.intensity, lamp != null ? lamp.GetComponent<Light>() : null);
            // The ground, the clouds and the air each read the ones they know.
            var air = new MaterialPropertyBlock();
            air.SetColor("_HazeColor", Shown(EarthSky.Haze)); air.SetColor("_AtmosphereColor", Shown(EarthSky.Edge));
            air.SetFloat("_Density", EarthSky.EdgeStrength);
            foreach (var part in earth.GetComponentsInChildren<Renderer>()) part.SetPropertyBlock(air);
        }

        void DisposeLooks()
        {
            if (earth != null)
            {
                earth.Travels = false;
                if (EarthLit) foreach (var part in earth.GetComponentsInChildren<Renderer>()) part.SetPropertyBlock(null);
            }
            earthLight?.Dispose(); earthLight = null; earth = null;
        }

        // Colors are set the way a screen would show them; Unity turns them back into light.
        static Color Shown(Vector3 light) => new Color(light.x, light.y, light.z).gamma;

        static bool Wanted(string look)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return false;
#else
            var all = Environment.GetCommandLineArgs(); int at = Array.IndexOf(all, "-dogfightNewLooks") + 1;
            return at > 0 && at < all.Length && (all[at] == "all" || Array.IndexOf(all[at].Split(','), look) >= 0);
#endif
        }
    }
}
