using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Light, lens and grade. The family stands on its own layer, so a scene can
    /// light faces the way a film would without washing out the room.
    /// </summary>
    internal sealed class StoryLook
    {
        public const int Actors = 8;
        private readonly Transform stage;
        private readonly Camera lens;
        private readonly UniversalRenderPipelineAsset pipeline;
        private readonly float oldShadows, oldScale = 1;
        private readonly int oldLights, oldShadowMap;
        public readonly Light key;                 // the one light that casts shadows
        private readonly VolumeProfile profile;
        public readonly ColorAdjustments grade;
        public readonly WhiteBalance warmth;
        public readonly DepthOfField focus;
        public readonly Vignette edge;
        public readonly Bloom bloom;
        public readonly ChromaticAberration split;
        public readonly FilmGrain grain;
        public readonly List<Light> house = new List<Light>();
        private readonly Dictionary<string, Light> lamps = new Dictionary<string, Light>();

        public StoryLook(Transform stage, Camera lens)
        {
            this.stage = stage; this.lens = lens;
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                oldShadows = pipeline.shadowDistance; oldScale = pipeline.renderScale; oldLights = pipeline.maxAdditionalLightsCount; oldShadowMap = pipeline.mainLightShadowmapResolution;
                pipeline.maxAdditionalLightsCount = 8; pipeline.mainLightShadowmapResolution = 2048;
            }
            foreach (var root in lens.gameObject.scene.GetRootGameObjects())
            foreach (var lamp in root.transform.GetComponentsInChildren<Light>(true))
                if (lamp.type == LightType.Directional) key = lamp; else house.Add(lamp);
            var holder = new GameObject("Story.grade").AddComponent<Volume>();
            holder.transform.SetParent(stage, false);
            holder.isGlobal = true; holder.priority = 20;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            holder.sharedProfile = profile;
            grade = profile.Add<ColorAdjustments>(true);
            grade.contrast.value = 6; grade.postExposure.value = .5f; grade.saturation.value = 4;
            warmth = profile.Add<WhiteBalance>(true);
            focus = profile.Add<DepthOfField>(true);
            focus.mode.value = DepthOfFieldMode.Off;
            edge = profile.Add<Vignette>(true);
            edge.intensity.value = .22f; edge.smoothness.value = .55f;
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1; bloom.intensity.value = .32f; bloom.scatter.value = .66f; bloom.highQualityFiltering.value = true;
            split = profile.Add<ChromaticAberration>(true); split.intensity.value = 0;
            grain = profile.Add<FilmGrain>(true); grain.intensity.value = 0;
            var data = lens.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
        }

        /// <summary>A named lamp. Ask again to move or change it.</summary>
        public Light Lamp(string name, Vector3 at, Color color, float power, float range, bool actorsOnly = false)
        {
            if (!lamps.TryGetValue(name, out var lamp))
            {
                lamp = new GameObject("Story.lamp." + name).AddComponent<Light>();
                lamp.transform.SetParent(stage, false);
                lamp.type = LightType.Point; lamp.shadows = LightShadows.None;
                lamps[name] = lamp;
            }
            lamp.transform.position = at; lamp.color = color; lamp.intensity = power; lamp.range = range;
            lamp.cullingMask = actorsOnly ? 1 << Actors : ~0;
            lamp.enabled = power > 0;
            return lamp;
        }

        public void ReflectEyes(StoryRig[] actors)
        {
            var camera = lens.transform;
            float tanY = Mathf.Tan(.5f * lens.fieldOfView * Mathf.Deg2Rad);
            float tanX = tanY * lens.aspect;
            float focal = .5f * lens.pixelHeight / tanY;
            foreach (var actor in actors)
                if (actor.root.gameObject.activeInHierarchy)
                    actor.ReflectEyes(camera, focal, tanX, tanY, key, lamps);
        }

        public Light this[string name] => lamps[name];
        public void Out(string name) { if (lamps.TryGetValue(name, out var lamp)) lamp.enabled = false; }

        public void Ambient(Color sky, Color side, Color floor)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = side; RenderSettings.ambientGroundColor = floor;
        }

        public void Key(Vector3 aim, Color color, float power, float shadow = 1)
        {
            key.transform.rotation = Quaternion.LookRotation(aim);
            key.color = color; key.intensity = power; key.shadowStrength = shadow; Shade(null);
        }

        /// <summary>A soft shade in front of the moon: a square picture, so many meters across, with its middle at a place.</summary>
        public void Shade(Texture picture, Vector3 middle = default, float size = 1)
        {
            key.cookie = picture; if (picture == null) return;
            var data = key.GetUniversalAdditionalLightData(); data.lightCookieSize = new Vector2(size, size); data.lightCookieOffset = Vector2.zero;
            key.transform.position = middle;
        }

        public void Air(float near, float far, Color color, float clip)
        {
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = near; RenderSettings.fogEndDistance = far; RenderSettings.fogColor = color;
            lens.farClipPlane = clip;
        }

        /// <summary>How much of the full sharpness is drawn. Less is quicker.</summary>
        public float Scale { get => pipeline != null ? pipeline.renderScale : 1; set { if (pipeline != null) pipeline.renderScale = value; } }

        public void ShadowReach(float distance) { if (pipeline != null) pipeline.shadowDistance = distance; }

        /// <summary>Keep one distance sharp, the way a lens does. Zero turns it off.</summary>
        public bool Plain;                         // a slower computer skips the lens blur
        public void Focus(float distance, float stop = 4, float length = 50)
        {
            if (Plain) distance = 0;
            focus.mode.value = distance > 0 ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off;
            focus.focusDistance.value = Mathf.Max(.1f, distance);
            focus.aperture.value = stop; focus.focalLength.value = length;
        }

        public void Restore()
        {
            // Scene unloading can destroy the key light before StoryStage.OnDestroy.
            // The shared pipeline settings and temporary effects still need cleanup.
            if (key != null) Shade(null);
            if (pipeline != null) { pipeline.shadowDistance = oldShadows; pipeline.renderScale = oldScale; pipeline.maxAdditionalLightsCount = oldLights; pipeline.mainLightShadowmapResolution = oldShadowMap; }
            Object.Destroy(grade); Object.Destroy(warmth); Object.Destroy(focus); Object.Destroy(edge);
            Object.Destroy(bloom); Object.Destroy(split); Object.Destroy(grain);
            Object.Destroy(profile);
        }
    }
}
