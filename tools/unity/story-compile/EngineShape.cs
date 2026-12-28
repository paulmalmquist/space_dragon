// Just enough of the render pipeline for the chapter's lens, light and color to compile.
using System;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public class VolumeParameter<T> { public T value; public bool overrideState; }
    public class VolumeComponent : ScriptableObject { }
    public class VolumeProfile : ScriptableObject { public T Add<T>(bool overrides = false) where T : VolumeComponent => CreateInstance<T>(); }
    public class Volume : MonoBehaviour { public bool isGlobal; public float priority; public VolumeProfile sharedProfile; }
}

namespace UnityEngine.Rendering.Universal
{
    public enum DepthOfFieldMode { Off, Gaussian, Bokeh }
    public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing }
    public enum AntialiasingQuality { Low, Medium, High }
    public class ColorAdjustments : VolumeComponent { public VolumeParameter<float> contrast, postExposure, saturation; }
    public class WhiteBalance : VolumeComponent { public VolumeParameter<float> temperature, tint; }
    public class DepthOfField : VolumeComponent { public VolumeParameter<DepthOfFieldMode> mode; public VolumeParameter<float> focusDistance, aperture, focalLength; }
    public class Vignette : VolumeComponent { public VolumeParameter<float> intensity, smoothness; }
    public class Bloom : VolumeComponent { public VolumeParameter<float> threshold, intensity, scatter; public VolumeParameter<bool> highQualityFiltering; }
    public class ChromaticAberration : VolumeComponent { public VolumeParameter<float> intensity; }
    public class FilmGrain : VolumeComponent { public VolumeParameter<float> intensity; }
    public class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public float shadowDistance { get; set; }
        public float renderScale { get; set; }
        public int maxAdditionalLightsCount { get; set; }
        public int mainLightShadowmapResolution { get; set; }
        public override RenderPipeline CreatePipeline() => null;
    }
    public class UniversalAdditionalCameraData : MonoBehaviour { public bool renderPostProcessing; public AntialiasingMode antialiasing; public AntialiasingQuality antialiasingQuality; }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera lens) => lens.GetComponent<UniversalAdditionalCameraData>(); }
    public class UniversalAdditionalLightData : MonoBehaviour { public Vector2 lightCookieSize { get; set; } public Vector2 lightCookieOffset { get; set; } }
    public static class LightExtensions { public static UniversalAdditionalLightData GetUniversalAdditionalLightData(this Light light) => light.GetComponent<UniversalAdditionalLightData>(); }
}
