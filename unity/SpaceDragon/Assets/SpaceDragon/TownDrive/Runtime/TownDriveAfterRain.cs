using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Shared play-mode paint variants. No writes to scanned surfaces,
    /// vegetation imports, light probes, shared pipeline assets or road geometry.</summary>
    internal sealed class TownDriveAfterRain : IDisposable
    {
        private readonly Dictionary<Material, Material> paints = new Dictionary<Material, Material>();
        private readonly List<(Renderer renderer, Material[] original)> bindings = new List<(Renderer, Material[])>();
        private Material previousSky, cloudCover;
        private Light key;
        private Color oldSun, oldFog;
        public int RoadCount { get; private set; }
        public int GutterCount { get; private set; }
        public int LeafCount { get; private set; }
        internal bool RoadContrast { get; set; } = true;

        public void ApplyLighting(Scene scene)
        {
            // Preserve the capture's azimuth, cloud detail and reflection source.
            var sky = RenderSettings.skybox;
            if (RenderSettings.sun != null && RenderSettings.sun.name == "TownDrive.Daylight.Sun" &&
                RenderSettings.sun.gameObject.scene == scene && sky != null && sky.HasProperty("_Tint"))
            {
                previousSky = sky;
                cloudCover = new Material(sky) { name = "TownDrive passing clouds" };
                cloudCover.SetColor("_Tint", new Color(.409f, .457f, .515f, .5f));
                RenderSettings.skybox = cloudCover;
                key = RenderSettings.sun;
                oldSun = key.color;
                key.color = new Color(1, .94f, .845f);
                oldFog = RenderSettings.fogColor;
                RenderSettings.fogColor = new Color(.665f, .727f, .78f);
            }
        }

        // Share the signal binding pass, including inactive LODs. One original
        // slot array per changed renderer lets play mode restore every binding.
        public void Bind(Renderer renderer, List<Material> slots, bool changed)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                var variant = WetFinish(slots[i], renderer);
                if (variant == null) continue;
                slots[i] = variant;
                changed = true;
            }
            if (!changed) return;
            bindings.Add((renderer, renderer.sharedMaterials));
            renderer.sharedMaterials = slots.ToArray();
        }

        private Material WetFinish(Material source, Renderer renderer)
        {
            // Sidewalks and gutters share a scan. Only the horizontal .018 m
            // ribbon is drainage. Never recolour steps, building pads or walks.
            switch (source.name)
            {
                case "drive.pbr.concrete.surface-art":
                    var bounds = renderer.bounds;
                    if (bounds.extents.y > .0005f || Mathf.Abs(bounds.center.y - .018f) > .0005f) return null;
                    GutterCount++;
                    if (!RoadContrast) return Variant(source, new Color(.39f, .45f, .5f), .31f);
                    // A broad reflection on the drain can resemble another lane marking.
                    var drain = Variant(source, new Color(.36f, .35f, .335f), .82f);
                    if (drain.HasProperty("clearcoatFactor")) drain.SetFloat("clearcoatFactor", 0f);
                    return drain;
                case "drive.pbr.asphalt.surface-art":
                    RoadCount++;
                    if (RoadContrast)
                    {
                        if (paints.TryGetValue(source, out var road)) return road;
                        road = Variant(source, new Color(.78f, .80f, .82f), 1f);
                        MatteAsphalt(road);
                        return road;
                    }
                    return Variant(source, new Color(.83f, .867f, .89f), .57f);
                case "TownDrive.RoadPaint.white" when RoadContrast:
                case "TownDrive.RoadPaint.yellow" when RoadContrast:
                    if (paints.TryGetValue(source, out var paint)) return paint;
                    paint = Variant(source, Color.white, 1f);
                    LanePaint(paint, source.name == "TownDrive.RoadPaint.yellow");
                    return paint;
                case "TDv004.Hedge.PhotoLeaves":
                    LeafCount++;
                    return Variant(source, new Color(.862f, .954f, .922f), .78f);
                case "TDv004.Palm.AuthoredLeaf":
                    LeafCount++;
                    return Variant(source, new Color(.93f, .98f, .91f), .61f);
                default: return null;
            }
        }

        // Preserve the scan's roughness variation. A second clear coat reflects
        // bright sky even inside a cast shadow. Keep a little sheen along the drainage edge.
        internal static void MatteAsphalt(Material road)
        {
            if (road.HasProperty("roughnessFactor")) road.SetFloat("roughnessFactor", 1f);
            if (road.HasProperty("clearcoatFactor")) road.SetFloat("clearcoatFactor", 0f);
        }

        internal static void LanePaint(Material paint, bool yellow)
        {
            paint.SetColor("_BaseColor", yellow ? new Color(.99f, .81f, .22f) : new Color(.96f, .96f, .92f));
            paint.SetFloat("_Smoothness", .08f);
            paint.SetFloat("_Metallic", 0f);
        }

        private Material Variant(Material source, Color tint, float roughness)
        {
            if (paints.TryGetValue(source, out var variant)) return variant;
            variant = new Material(source) { name = source.name + ".after-rain" };
            // Modulate the scanned maps. Keep leaf alpha, UVs, normal maps,
            // masking, double-sidedness and the source instancing settings.
            if (source.HasProperty("baseColorFactor"))
                variant.SetColor("baseColorFactor", source.GetColor("baseColorFactor") * tint);
            if (source.HasProperty("roughnessFactor")) variant.SetFloat("roughnessFactor", roughness);
            paints.Add(source, variant);
            return variant;
        }

        public void Dispose()
        {
            foreach (var item in bindings)
                if (item.renderer != null) item.renderer.sharedMaterials = item.original;
            bindings.Clear();
            foreach (var variant in paints.Values) Object.Destroy(variant);
            paints.Clear();
            if (key != null) key.color = oldSun;
            if (cloudCover != null && RenderSettings.skybox == cloudCover)
            {
                RenderSettings.skybox = previousSky;
                RenderSettings.fogColor = oldFog;
            }
            if (cloudCover != null) Object.Destroy(cloudCover);
        }
    }
}
