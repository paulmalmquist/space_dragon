// Everything chapter one shows or plays that a check of its motion doesn't need: light, color,
// sound, fog, screen text and buttons. These accept what the story tells them and do nothing.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color black => new Color(0, 0, 0); public static Color gray => new Color(.5f, .5f, .5f);
        public static Color white => new Color(1, 1, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
        public static Color operator -(Color a, Color b) => new Color(a.r - b.r, a.g - b.g, a.b - b.b, a.a - b.a);
        public static Color operator *(Color a, float by) => new Color(a.r * by, a.g * by, a.b * by, a.a * by);
        public static Color operator *(float by, Color a) => a * by;
        public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color(Vector4 v) => new Color(v.x, v.y, v.z, v.w);
    }
    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) => new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }

    public enum MeshTopology { Triangles }
    public enum SkinQuality { Bone4 }
    public enum SkinWeights { FourBones }
    public enum AnisotropicFiltering { ForceEnable }
    public enum TextureFormat { RGBA32, RGBAHalf, R8, RHalf, RGB24 }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum CubemapFace { PositiveX }
    public enum CameraClearFlags { Skybox }
    public enum FogMode { Linear }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum AudioRolloffMode { Linear }
    public enum SimulationMode { Script }
    public enum FindObjectsInactive { Exclude, Include }
    public enum FindObjectsSortMode { None }
    public enum EventType { Repaint, Layout }
    public enum TextAnchor { LowerCenter }
    public enum FontStyle { Bold }

    public static class QualitySettings { public static SkinWeights skinWeights; public static AnisotropicFiltering anisotropicFiltering; public static float shadowDistance; }

    public sealed class Shader : Object
    {
        public static Shader Find(string name) => new Shader { name = name };
        public static int PropertyToID(string name) => name.GetHashCode();
        public int FindPropertyIndex(string slot) => name == "CabinPortrait" && (slot == "_Story" || slot == "_PortraitId") ? 0 : -1;
    }
    public sealed class MaterialPropertyBlock { public void CopySHCoefficientArraysFrom(SphericalHarmonicsL2[] all) { } }
    /// <summary>Remembers what it was given, so storyboard.mjs can draw the scene. The meter never looks.</summary>
    public sealed class Material : Object
    {
        private readonly HashSet<string> words = new HashSet<string>();
        public readonly Dictionary<string, Texture> Pictures = new Dictionary<string, Texture>();
        public readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>();
        public readonly Dictionary<string, float> Numbers = new Dictionary<string, float>();
        public readonly Dictionary<string, Vector2> Scales = new Dictionary<string, Vector2>();
        private readonly Dictionary<string, Vector2> offsets = new Dictionary<string, Vector2>();
        public Shader shader = new Shader { name = "Quiet/Lit" };
        public int renderQueue;
        public Material() { }
        public Material(Material from)
        {
            if (from == null) return;
            shader = from.shader; words.UnionWith(from.words);
            foreach (var one in from.Pictures) Pictures[one.Key] = one.Value;
            foreach (var one in from.Colors) Colors[one.Key] = one.Value;
            foreach (var one in from.Numbers) Numbers[one.Key] = one.Value;
            foreach (var one in from.Scales) Scales[one.Key] = one.Value;
            foreach (var one in from.offsets) offsets[one.Key] = one.Value;
        }
        public Material(Shader from) { shader = from; }
        public bool HasProperty(string slot) => shader.FindPropertyIndex(slot) >= 0;
        public bool IsKeywordEnabled(string word) => words.Contains(word);
        public void EnableKeyword(string word) => words.Add(word);
        public void DisableKeyword(string word) => words.Remove(word);
        public void SetTexture(string slot, Texture picture) => Pictures[slot] = picture;
        public void SetColor(string slot, Color color) => Colors[slot] = color;
        public void SetFloat(string slot, float value) => Numbers[slot] = value;
        public void SetVector(string slot, Vector4 value) { }
        public void SetTextureScale(string slot, Vector2 value) => Scales[slot] = value;
        public void SetTextureOffset(string slot, Vector2 value) => offsets[slot] = value;
        public Vector2 GetTextureOffset(string slot) => offsets.TryGetValue(slot, out var value) ? value : Vector2.zero;
    }

    public class Texture : Object { public int width = 1, height = 1, anisoLevel; public FilterMode filterMode; public TextureWrapMode wrapMode; }
    public sealed class Texture2D : Texture
    {
        public static Texture2D whiteTexture => new Texture2D(1, 1);
        public Texture2D(int width, int height) { this.width = width; this.height = height; }
        public Texture2D(int width, int height, TextureFormat format, bool mips, bool linear = false) : this(width, height) { }
        public void Compress(bool high) { }
        public void Apply(bool mips = true, bool forget = false) { }
        public Color32[] GetPixels32() => new Color32[width * height];
        public Color32[] Pixels { get; private set; }
        public void SetPixels32(Color32[] all) => Pixels = (Color32[])all.Clone();
        public void SetPixels(Color[] all) { }
        public void SetPixelData<T>(T[] all, int mip) { }
    }
    public sealed class Cubemap : Texture
    {
        public Cubemap(int size, TextureFormat format, bool mips) { width = height = size; }
        public void SetPixelData<T>(T[] all, int mip, CubemapFace face) { }
        public void Apply(bool mips, bool forget) { }
    }
    public static class ImageConversion
    {
        public static bool LoadImage(this Texture2D picture, byte[] bytes, bool forget) => bytes != null && bytes.Length > 0;
        public static byte[] EncodeToJPG(Texture2D picture, int quality) => Array.Empty<byte>();
    }
    public static class ScreenCapture { public static Texture2D CaptureScreenshotAsTexture() => new Texture2D(1, 1); public static void CaptureScreenshot(string file) { } }
    public static class SystemInfo { public static string graphicsDeviceName => "none"; }
    public static class Screen { public static int width => 1280; public static int height => 720; }
    public sealed class TextAsset : Object { public byte[] bytes; }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object
        {
            if (typeof(T) == typeof(Texture2D)) return new Texture2D(1, 1) { name = path } as T;
            if (typeof(T) != typeof(TextAsset))
            {
                var asset = Activator.CreateInstance<T>();
                asset.name = path;
                return asset;
            }
            // Use the same SCC1 actor and vertex lighting files that Unity imports.
            var file = Path.Combine(Application.dataPath, "SpaceDragon/Runtime/Dogfight/Resources", path + ".bytes");
            if (!File.Exists(file)) return null;
            return new TextAsset { name = path, bytes = File.ReadAllBytes(file) } as T;
        }

        public static void UnloadAsset(Object asset) { }
    }

    public sealed class Camera : Behaviour
    {
        public float fieldOfView = 60, farClipPlane = 1000, nearClipPlane = .1f, aspect = 16 / 9f;
        public CameraClearFlags clearFlags;
        public int cullingMask;
        public Vector3 WorldToViewportPoint(Vector3 at) => new Vector3(.5f, .5f, 1);
    }
    public sealed class Skybox : Behaviour { public Material material; }
    public sealed class Light : Behaviour
    {
        public LightType type; public LightShadows shadows; public Color color; public float intensity, range, shadowStrength, spotAngle, innerSpotAngle, shadowBias, shadowNormalBias, shadowNearPlane; public int cullingMask;
        public LightRenderMode renderMode; public Texture cookie;
    }
    public enum LightRenderMode { Auto, ForcePixel }
    public sealed class ReflectionProbe : Behaviour
    {
        public Vector3 size, center; public float intensity, nearClipPlane, farClipPlane; public int resolution, cullingMask, importance; public bool hdr, boxProjection;
        public ReflectionProbeMode mode; public ReflectionProbeRefreshMode refreshMode; public ReflectionProbeClearFlags clearFlags; public Color backgroundColor; public ReflectionProbeTimeSlicingMode timeSlicingMode;
        /// <summary>Where it stood when it last took its picture.</summary>
        public Vector3? Taken { get; private set; }
        public int RenderProbe() { Taken = transform.position; return 0; }
    }
    public static class RenderSettings
    {
        public static AmbientMode ambientMode; public static Color ambientSkyColor, ambientEquatorColor, ambientGroundColor, fogColor; public static bool fog; public static FogMode fogMode; public static float fogStartDistance, fogEndDistance, reflectionIntensity;
        public static Material skybox = new Material(); public static Light sun; public static Texture customReflectionTexture; public static DefaultReflectionMode defaultReflectionMode;
    }

    public static class Physics { public static SimulationMode simulationMode; public static void Simulate(float seconds) { } }
    public class Collider : Behaviour { }
    public sealed class BoxCollider : Collider { public Vector3 size, center; }
    public sealed class SphereCollider : Collider { public float radius; public Vector3 center; }
    /// <summary>Falling things don't fall here. Nothing the family's feet do depends on them.</summary>
    public sealed class Rigidbody : Component
    {
        public float mass; public bool isKinematic, useGravity; public Vector3 linearVelocity, angularVelocity; public float maxAngularVelocity;
        public void AddTorque(Vector3 by, ForceMode mode = 0) { }
        public void AddForce(Vector3 by, ForceMode mode = 0) { }
        public void Sleep() { }
    }
    public enum ForceMode { Force, Impulse, VelocityChange }

    public sealed class AudioListener : Behaviour { public static bool pause; public static float volume; }
    public sealed class AudioClip : Object
    {
        public float length;
        public static AudioClip Create(string name, int samples, int channels, int rate, bool stream) => new AudioClip { name = name, length = samples / (float)rate };
        public bool SetData(float[] data, int from) => true;
    }
    public sealed class AudioSource : Behaviour
    {
        public AudioClip clip; public float volume, pitch = 1, panStereo, spatialBlend, time; public bool loop, mute, playOnAwake, bypassReverbZones, ignoreListenerPause; public int priority, timeSamples;
        public bool isPlaying { get; private set; }
        public void Play() => isPlaying = true;
        public void Stop() => isPlaying = false;
        public void Pause() { }
        public void UnPause() { }
    }

    public sealed class Event { public static Event current => new Event(); public EventType type => EventType.Layout; }
    public sealed class GUIStyleState { public Color textColor; }
    public sealed class GUIStyle { public GUIStyle() { } public GUIStyle(GUIStyle from) { } public TextAnchor alignment; public FontStyle fontStyle; public bool wordWrap; public int fontSize; public GUIStyleState normal = new GUIStyleState(); }
    public sealed class GUISkin { public GUIStyle label = new GUIStyle(); }
    public static class GUI
    {
        public static int depth; public static Color color; public static Matrix4x4 matrix; public static GUISkin skin = new GUISkin();
        public static void DrawTexture(Rect area, Texture picture) { }
        public static void Label(Rect area, string text, GUIStyle style) { }
    }
    public static class GUIUtility { public static void RotateAroundPivot(float turn, Vector2 at) { } }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
    public enum LightProbeUsage { Off, CustomProvided }
    public enum ReflectionProbeUsage { Off }
    public enum ReflectionProbeMode { Realtime }
    public enum ReflectionProbeRefreshMode { ViaScripting }
    public enum ReflectionProbeClearFlags { Skybox, SolidColor }
    public enum ReflectionProbeTimeSlicingMode { AllFacesAtOnce }
    public enum DefaultReflectionMode { Skybox, Custom }
    public enum AmbientMode { Skybox, Trilight }
    public enum IndexFormat { UInt16, UInt32 }
    public enum VertexAttribute { Position, Normal, Tangent, Color, TexCoord0, TexCoord1 }
    public enum VertexAttributeFormat { Float32 }
    [Flags] public enum MeshUpdateFlags { Default = 0, DontValidateIndices = 1, DontResetBoneBounds = 2, DontNotifyMeshUsers = 4, DontRecalculateBounds = 8 }
    public struct VertexAttributeDescriptor { public VertexAttributeDescriptor(VertexAttribute what, VertexAttributeFormat how = 0, int size = 3) { } }
    public struct SubMeshDescriptor { public int indexStart, indexCount; public SubMeshDescriptor(int from, int count, MeshTopology topology = 0) { indexStart = from; indexCount = count; } }
    public struct SphericalHarmonicsL2 { }
    public class RenderPipelineAsset : ScriptableObject { }
    public static class GraphicsSettings { public static RenderPipelineAsset currentRenderPipeline => null; }
    public sealed class VolumeParameter<T> { public T value; public bool overrideState; public void Override(T to) { value = to; overrideState = true; } }
    public class VolumeComponent : ScriptableObject { }
    public sealed class VolumeProfile : ScriptableObject
    {
        private readonly List<VolumeComponent> parts = new List<VolumeComponent>();
        public T Add<T>(bool overrides = false) where T : VolumeComponent { var one = CreateInstance<T>(); parts.Add(one); return one; }
        public bool TryGet<T>(out T one) where T : VolumeComponent { one = null; foreach (var part in parts) one = one ?? part as T; return one != null; }
    }
    public sealed class Volume : MonoBehaviour { public bool isGlobal; public float priority; public VolumeProfile sharedProfile; }
}

namespace UnityEngine.Rendering.Universal
{
    public enum DepthOfFieldMode { Off, Gaussian, Bokeh }
    public enum TonemappingMode { None, Neutral, ACES }
    public sealed class Tonemapping : VolumeComponent { public VolumeParameter<TonemappingMode> mode = new VolumeParameter<TonemappingMode>(); }
    public enum AntialiasingMode { None, SubpixelMorphologicalAntiAliasing }
    public enum AntialiasingQuality { Low, Medium, High }
    public sealed class ColorAdjustments : VolumeComponent { public VolumeParameter<float> contrast = new VolumeParameter<float>(), postExposure = new VolumeParameter<float>(), saturation = new VolumeParameter<float>(); }
    public sealed class WhiteBalance : VolumeComponent { public VolumeParameter<float> temperature = new VolumeParameter<float>(), tint = new VolumeParameter<float>(); }
    public sealed class DepthOfField : VolumeComponent { public VolumeParameter<DepthOfFieldMode> mode = new VolumeParameter<DepthOfFieldMode>(); public VolumeParameter<float> focusDistance = new VolumeParameter<float>(), aperture = new VolumeParameter<float>(), focalLength = new VolumeParameter<float>(); }
    public sealed class Vignette : VolumeComponent { public VolumeParameter<float> intensity = new VolumeParameter<float>(), smoothness = new VolumeParameter<float>(); }
    public sealed class Bloom : VolumeComponent { public VolumeParameter<float> threshold = new VolumeParameter<float>(), intensity = new VolumeParameter<float>(), scatter = new VolumeParameter<float>(); public VolumeParameter<bool> highQualityFiltering = new VolumeParameter<bool>(); }
    public sealed class ChromaticAberration : VolumeComponent { public VolumeParameter<float> intensity = new VolumeParameter<float>(); }
    public sealed class FilmGrain : VolumeComponent { public VolumeParameter<float> intensity = new VolumeParameter<float>(); }
    public sealed class UniversalRenderPipelineAsset : RenderPipelineAsset { public float shadowDistance { get; set; } public float renderScale { get; set; } public int maxAdditionalLightsCount { get; set; } public int mainLightShadowmapResolution { get; set; } }
    public sealed class UniversalAdditionalCameraData : MonoBehaviour { public bool renderPostProcessing; public AntialiasingMode antialiasing; public AntialiasingQuality antialiasingQuality; }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera lens) => new UniversalAdditionalCameraData(); }
    public sealed class UniversalAdditionalLightData : MonoBehaviour { public Vector2 lightCookieSize = Vector2.one, lightCookieOffset; }
    public static class LightExtensions { public static UniversalAdditionalLightData GetUniversalAdditionalLightData(this Light light) => light.gameObject.GetComponent<UniversalAdditionalLightData>() ?? light.gameObject.AddComponent<UniversalAdditionalLightData>(); }
}

namespace SpaceDragon
{
    /// <summary>The meter never records the player's film.</summary>
    public static class OfflineFilm
    {
        public static Action<float[]> MixStory;
        /// <summary>Whether the chapter plays its scripted film, and how that went.</summary>
        public static bool Taking, Done;
        public static string Trouble;
        public static int Marks;
        public static bool Requested(string key) => Taking && key == "first-contact";
        public static void Begin() { }
        public static void Mark(string name) => Marks++;
        public static void Fail(string reason) => Trouble = Trouble ?? reason;
        public static void Complete() => Done = true;
    }
}
