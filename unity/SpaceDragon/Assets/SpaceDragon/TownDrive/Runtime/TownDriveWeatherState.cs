using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Scripting;

namespace SpaceDragon.TownDrive.Runtime
{
    [Serializable] public sealed class TownDriveWeatherPreset
    {
        public string id;
        public Material sky;
        public Cubemap environment;
        public GameObject grade;
        public Color sunColor, ambientSky, ambientEquator, ambientGround, fogColor;
        public float sunIntensity, shadowStrength, reflectionIntensity, fogStart, fogEnd;
        public float shadowDistance = 120;
        public int shadowResolution = 2048, shadowCascades = 4;
        public bool ambientOcclusionEnabled = true, wetRoadEnabled = true;
    }

    /// <summary>Town Drive presentation only. Review ablations never touch route, input or saves.</summary>
    public sealed class TownDriveWeatherState : MonoBehaviour
    {
        public const string DryProfileId = "dry-v004", FilmedProfileId = "filmed-bright-wet";
        [Serializable] sealed class Features
        {
            public bool weather = true, ambientOcclusion = true, wetRoad = true;
        }
        [Serializable] sealed class Evidence
        {
            public string profile, configuredProfile, selectedProfile, ownedPipelineName;
            public string scope = "Explicit Town Drive owned weather/AO/wet-film presentation and three shadow settings; no simulation, MSAA, HDR or global pipeline-selection changes.";
            public bool weather, ambientOcclusion, wetRoad, actualAoActive, actualWetActive;
            public bool ownedPipelineBound;
            public int wetRenderers, actualShadowResolution, actualShadowCascades;
            public float actualShadowDistance;
        }

        [SerializeField] Light sun;
        [SerializeField] ReflectionProbe reflection;
        [SerializeField] ScriptableRendererFeature ambientOcclusion;
        [SerializeField] GameObject wetRoad;
        [SerializeField] UniversalRenderPipelineAsset townDrivePipeline;
        [SerializeField] TownDriveWeatherPreset dry, filmed;
        [SerializeField] string configuredProfile = FilmedProfileId, selectedProfile = FilmedProfileId;
        [SerializeField] Features features = new Features();
        bool ownsChanges, previousAo, lastAo, previousWet, lastWet, previousDryGrade, previousFilmedGrade;
        float previousShadowDistance, lastShadowDistance;
        int previousShadowResolution, previousShadowCascades, lastShadowResolution, lastShadowCascades;
        Color previousSunColor, lastSunColor;
        float previousSunIntensity, previousShadowStrength, lastSunIntensity, lastShadowStrength;
        EnvironmentState previousEnvironment, lastEnvironment;

        sealed class EnvironmentState
        {
            public Material sky;
            public Light sun;
            public AmbientMode ambientMode;
            public Color ambientSky, ambientEquator, ambientGround, fogColor;
            public float ambientIntensity, reflectionIntensity, fogStart, fogEnd;
            public DefaultReflectionMode reflectionMode;
            public Texture reflectionTexture;
            public bool fog;
            public FogMode fogMode;
            public static EnvironmentState Capture() => new EnvironmentState {
                sky = RenderSettings.skybox, sun = RenderSettings.sun, ambientMode = RenderSettings.ambientMode,
                ambientSky = RenderSettings.ambientSkyColor, ambientEquator = RenderSettings.ambientEquatorColor,
                ambientGround = RenderSettings.ambientGroundColor, ambientIntensity = RenderSettings.ambientIntensity,
                reflectionMode = RenderSettings.defaultReflectionMode, reflectionTexture = RenderSettings.customReflectionTexture,
                reflectionIntensity = RenderSettings.reflectionIntensity, fog = RenderSettings.fog, fogMode = RenderSettings.fogMode,
                fogColor = RenderSettings.fogColor, fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance
            };
            public void RestoreStillOwned(EnvironmentState last)
            {
                // A later scene's sun relinquishes all global environment ownership.
                if (last == null || RenderSettings.sun != last.sun) return;
                if (RenderSettings.skybox == last.sky) RenderSettings.skybox = sky;
                if (RenderSettings.ambientMode == last.ambientMode) RenderSettings.ambientMode = ambientMode;
                if (RenderSettings.ambientSkyColor == last.ambientSky) RenderSettings.ambientSkyColor = ambientSky;
                if (RenderSettings.ambientEquatorColor == last.ambientEquator) RenderSettings.ambientEquatorColor = ambientEquator;
                if (RenderSettings.ambientGroundColor == last.ambientGround) RenderSettings.ambientGroundColor = ambientGround;
                if (RenderSettings.ambientIntensity == last.ambientIntensity) RenderSettings.ambientIntensity = ambientIntensity;
                if (RenderSettings.defaultReflectionMode == last.reflectionMode) RenderSettings.defaultReflectionMode = reflectionMode;
                if (RenderSettings.customReflectionTexture == last.reflectionTexture) RenderSettings.customReflectionTexture = reflectionTexture;
                if (RenderSettings.reflectionIntensity == last.reflectionIntensity) RenderSettings.reflectionIntensity = reflectionIntensity;
                if (RenderSettings.fog == last.fog) RenderSettings.fog = fog;
                if (RenderSettings.fogMode == last.fogMode) RenderSettings.fogMode = fogMode;
                if (RenderSettings.fogColor == last.fogColor) RenderSettings.fogColor = fogColor;
                if (RenderSettings.fogStartDistance == last.fogStart) RenderSettings.fogStartDistance = fogStart;
                if (RenderSettings.fogEndDistance == last.fogEnd) RenderSettings.fogEndDistance = fogEnd;
                RenderSettings.sun = sun;
            }
        }

        public void Configure(Light light, ReflectionProbe probe, ScriptableRendererFeature ao,
            GameObject wetRoot, TownDriveWeatherPreset dryProfile, TownDriveWeatherPreset filmedProfile,
            UniversalRenderPipelineAsset ownedPipeline, string defaultProfileId)
        {
            if (ownsChanges) throw new InvalidOperationException("Cannot replace an active weather ownership scope.");
            if (ownedPipeline == null || ownedPipeline.name != "TownDriveURP")
                throw new ArgumentException("Weather requires the explicitly bound TownDriveURP asset.", nameof(ownedPipeline));
            if (light == null || dryProfile == null || filmedProfile == null ||
                dryProfile.id != DryProfileId || filmedProfile.id != FilmedProfileId)
                throw new ArgumentException("Both named Town Drive weather profiles and their owned light are required.");
            ValidatePreset(dryProfile); ValidatePreset(filmedProfile);
            if (!IsValidProfileId(defaultProfileId)) throw new ArgumentException("Unknown weather profile: " + defaultProfileId);
            sun = light; reflection = probe; ambientOcclusion = ao; wetRoad = wetRoot;
            dry = dryProfile; filmed = filmedProfile; townDrivePipeline = ownedPipeline;
            configuredProfile = selectedProfile = defaultProfileId;
            features = Defaults(Preset(defaultProfileId));
            if (Application.isPlaying) { CaptureOwnership(); Apply(false); }
        }

        public static bool IsValidProfileId(string id) => id == DryProfileId || id == FilmedProfileId;

        public static void ValidatePreset(TownDriveWeatherPreset preset)
        {
            if (preset == null || !IsValidProfileId(preset.id) || preset.sky == null || preset.environment == null || preset.grade == null)
                throw new ArgumentException("Weather preset requires a known ID and its sky, environment and grade.");
            if (float.IsNaN(preset.shadowDistance) || float.IsInfinity(preset.shadowDistance) || preset.shadowDistance <= 0 || preset.shadowDistance > 1000 ||
                preset.shadowResolution < 256 || preset.shadowResolution > 8192 || (preset.shadowResolution & (preset.shadowResolution - 1)) != 0 ||
                preset.shadowCascades < 1 || preset.shadowCascades > 4)
                throw new ArgumentException("Weather shadow settings exceed the explicit URP preset limits.");
        }

        TownDriveWeatherPreset Preset(string id)
        {
            if (!IsValidProfileId(id)) throw new ArgumentException("Unknown weather profile: " + id);
            return id == DryProfileId ? dry : filmed;
        }
        string ActiveProfileId => features.weather ? selectedProfile : DryProfileId;
        static Features Defaults(TownDriveWeatherPreset preset) => new Features {
            weather = true, ambientOcclusion = preset.ambientOcclusionEnabled, wetRoad = preset.wetRoadEnabled
        };

        void Awake()
        {
            if (sun == null || townDrivePipeline == null || dry == null || filmed == null) return;
            ValidatePreset(dry); ValidatePreset(filmed);
            CaptureOwnership(); Apply(false);
        }

        // Authoring explicitly persists configured defaults. Runtime/review methods
        // below capture a reversible scope and never mark any asset dirty.
        public void ApplyEditorDefaults()
        {
            selectedProfile = configuredProfile; features = Defaults(Preset(configuredProfile)); Apply(false);
        }

        void CaptureOwnership()
        {
            if (ownsChanges) return;
            if (townDrivePipeline == null || townDrivePipeline.name != "TownDriveURP" || sun == null)
                throw new InvalidOperationException("Weather has no explicitly owned Town Drive pipeline/light binding.");
            previousEnvironment = EnvironmentState.Capture();
            previousShadowDistance = townDrivePipeline.shadowDistance;
            previousShadowResolution = townDrivePipeline.mainLightShadowmapResolution;
            previousShadowCascades = townDrivePipeline.shadowCascadeCount;
            previousAo = ambientOcclusion != null && ambientOcclusion.isActive;
            previousWet = wetRoad != null && wetRoad.activeSelf;
            previousDryGrade = dry.grade.activeSelf; previousFilmedGrade = filmed.grade.activeSelf;
            previousSunColor = sun.color; previousSunIntensity = sun.intensity; previousShadowStrength = sun.shadowStrength;
            ownsChanges = true;
        }

        void Apply(bool refreshReflection)
        {
            if (sun == null || dry == null || filmed == null) return;
            var preset = Preset(ActiveProfileId);
            RenderSettings.skybox = preset.sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = preset.ambientSky;
            RenderSettings.ambientEquatorColor = preset.ambientEquator;
            RenderSettings.ambientGroundColor = preset.ambientGround;
            RenderSettings.ambientIntensity = 1;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = preset.environment;
            RenderSettings.reflectionIntensity = preset.reflectionIntensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = preset.fogColor;
            RenderSettings.fogStartDistance = preset.fogStart;
            RenderSettings.fogEndDistance = preset.fogEnd;
            RenderSettings.sun = sun;
            sun.color = preset.sunColor;
            sun.intensity = preset.sunIntensity;
            sun.shadowStrength = preset.shadowStrength;
            dry.grade.SetActive(preset == dry);
            filmed.grade.SetActive(preset == filmed);
            // Only this explicit owned asset; never discover or select a pipeline
            // through GraphicsSettings/QualitySettings. Experience owns selection.
            townDrivePipeline.shadowDistance = preset.shadowDistance;
            townDrivePipeline.mainLightShadowmapResolution = preset.shadowResolution;
            townDrivePipeline.shadowCascadeCount = preset.shadowCascades;
            lastShadowDistance = townDrivePipeline.shadowDistance;
            lastShadowResolution = townDrivePipeline.mainLightShadowmapResolution;
            lastShadowCascades = townDrivePipeline.shadowCascadeCount;
            if (ambientOcclusion != null) ambientOcclusion.SetActive(features.ambientOcclusion);
            if (wetRoad != null) wetRoad.SetActive(features.wetRoad);
            lastAo = features.ambientOcclusion; lastWet = features.wetRoad;
            lastSunColor = sun.color; lastSunIntensity = sun.intensity; lastShadowStrength = sun.shadowStrength;
            lastEnvironment = EnvironmentState.Capture();
            // Recapture only after an explicit profile change, never per frame.
            if (refreshReflection && reflection != null) reflection.RenderProbe();
        }

        [Preserve] public string FeatureStateJson()
        {
            return JsonUtility.ToJson(new Evidence {
                profile = ActiveProfileId, configuredProfile = configuredProfile, selectedProfile = selectedProfile,
                ownedPipelineName = townDrivePipeline != null ? townDrivePipeline.name : "",
                ownedPipelineBound = townDrivePipeline != null,
                actualShadowDistance = townDrivePipeline != null ? townDrivePipeline.shadowDistance : 0,
                actualShadowResolution = townDrivePipeline != null ? townDrivePipeline.mainLightShadowmapResolution : 0,
                actualShadowCascades = townDrivePipeline != null ? townDrivePipeline.shadowCascadeCount : 0,
                weather = features.weather, ambientOcclusion = features.ambientOcclusion, wetRoad = features.wetRoad,
                actualAoActive = ambientOcclusion != null && ambientOcclusion.isActive,
                actualWetActive = wetRoad != null && wetRoad.activeInHierarchy,
                wetRenderers = wetRoad != null && wetRoad.activeInHierarchy ? wetRoad.GetComponentsInChildren<Renderer>().Length : 0
            });
        }

        [Preserve] public void SelectProfile(string id)
        {
            var preset = Preset(id); ValidatePreset(preset);
            string before = ActiveProfileId; CaptureOwnership();
            selectedProfile = id; features = Defaults(preset); Apply(before != ActiveProfileId);
        }

        [Preserve] public void ApplyReviewFeatures(string json)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var next = JsonUtility.FromJson<Features>(json);
            if (next == null) throw new ArgumentException("Expected explicit weather, ambientOcclusion and wetRoad booleans.", nameof(json));
            string before = ActiveProfileId; CaptureOwnership();
            features = next;
            Apply(before != ActiveProfileId);
#endif
        }

        [Preserve] public void RestoreReviewFeatures()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            string before = ActiveProfileId; CaptureOwnership();
            selectedProfile = configuredProfile; features = Defaults(Preset(configuredProfile));
            Apply(before != ActiveProfileId);
#endif
        }

        void OnDestroy()
        {
            if (!ownsChanges) return;
            // Restore only values still equal to our last write, never another
            // scene/operation's changes. No global pipeline assignments are owned.
            if (townDrivePipeline != null)
            {
                if (townDrivePipeline.shadowDistance == lastShadowDistance) townDrivePipeline.shadowDistance = previousShadowDistance;
                if (townDrivePipeline.mainLightShadowmapResolution == lastShadowResolution) townDrivePipeline.mainLightShadowmapResolution = previousShadowResolution;
                if (townDrivePipeline.shadowCascadeCount == lastShadowCascades) townDrivePipeline.shadowCascadeCount = previousShadowCascades;
            }
            if (ambientOcclusion != null && ambientOcclusion.isActive == lastAo) ambientOcclusion.SetActive(previousAo);
            if (wetRoad != null && wetRoad.activeSelf == lastWet) wetRoad.SetActive(previousWet);
            if (dry?.grade != null && dry.grade.activeSelf == (ActiveProfileId == DryProfileId)) dry.grade.SetActive(previousDryGrade);
            if (filmed?.grade != null && filmed.grade.activeSelf == (ActiveProfileId == FilmedProfileId)) filmed.grade.SetActive(previousFilmedGrade);
            if (sun != null)
            {
                if (sun.color == lastSunColor) sun.color = previousSunColor;
                if (sun.intensity == lastSunIntensity) sun.intensity = previousSunIntensity;
                if (sun.shadowStrength == lastShadowStrength) sun.shadowStrength = previousShadowStrength;
            }
            previousEnvironment?.RestoreStillOwned(lastEnvironment);
            ownsChanges = false;
        }
    }
}
