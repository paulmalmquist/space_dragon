using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SpaceDragon.Look.Editor
{
    // Build-time choices only. The base renderer is also the template for other scenes.
    public readonly struct PhotorealLook
    {
        public static PhotorealLook House => new(Environment.GetEnvironmentVariable("SD_HOUSE_LOOK"), true);
        public static PhotorealLook Town => new(Environment.GetEnvironmentVariable("SD_TOWN_LOOK"), false);
        readonly bool house;
        readonly string tier;
        public bool Enabled => tier != null;
        public bool Lite => tier == "lite";
        public string Asset(string stem) => stem + (Enabled ? "-" + tier : "") + ".asset";

        public PhotorealLook(string setting, bool house)
        {
            this.house = house;
            tier = setting == "full" || setting == "lite" ? setting : null;
        }

        public UniversalRenderPipelineAsset Pipeline(UniversalRenderPipelineAsset source, UniversalRendererData original, string stem)
        {
            if (!Enabled) return source;
            if (original.rendererFeatures.Count != 0)
                throw new InvalidDataException("Expected an unmodified base renderer: " + original.name);

            var renderer = Clone(original, Asset(stem + "Renderer"));
            renderer.renderingMode = RenderingMode.ForwardPlus;
            if (Lite)
            {
                var ao = Feature<QuarterOcclusion>(renderer);
                ao.shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/SpaceDragon/Rendering/QuarterOcclusion.shader")
                    ?? throw new FileNotFoundException("Missing quarter-resolution occlusion shader.");
                EditorUtility.SetDirty(ao);
            }
            else
            {
                var ao = new SerializedObject(Feature<ScreenSpaceAmbientOcclusion>(renderer));
                // URP 17.6 preserves feature settings unless a volume overrides SSAO.
                Setting(ao, "m_Settings.Downsample").boolValue = true;
                Setting(ao, "m_Settings.Intensity").floatValue = house ? 1.6f : 1.3f;
                Setting(ao, "m_Settings.Radius").floatValue = house ? .15f : .3f;
                Setting(ao, "m_Settings.Falloff").floatValue = house ? 24 : 65;
                Setting(ao, "m_Settings.DirectLightingStrength").floatValue = .2f;
                ao.ApplyModifiedPropertiesWithoutUndo();
            }
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);

            var pipeline = Clone(source, Asset(stem + "URP"));
            var settings = new SerializedObject(pipeline);
            Setting(settings, "m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            Setting(settings, "m_LightProbeSystem").intValue = (int)LightProbeSystem.ProbeVolumes;
            Setting(settings, "m_ProbeVolumeMemoryBudget").intValue = (int)ProbeVolumeTextureMemoryBudget.MemoryBudgetLow;
            Setting(settings, "m_SupportDataDrivenLensFlare").boolValue = true;
            if (house)
            {
                Setting(settings, "m_SoftShadowQuality").intValue = (int)SoftShadowQuality.High;
                Setting(settings, "m_ReflectionProbeBlending").boolValue = true;
                Setting(settings, "m_ReflectionProbeBoxProjection").boolValue = true;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            pipeline.mainLightShadowmapResolution = 2048;
            pipeline.shadowDistance = house ? (Lite ? 20 : 35) : (Lite ? 75 : 120);
            pipeline.supportsHDR = true;
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            EditorUtility.SetDirty(pipeline);
            Debug.Log($"SPACE_DRAGON_LOOK {stem} tier={tier} ForwardPlus SSAO=1/{(Lite ? 4 : 2)} linear " +
                      $"shadow={pipeline.mainLightShadowmapResolution} distance={pipeline.shadowDistance}m HDR ACES");
            return pipeline;
        }

        static T Clone<T>(T source, string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = Object.Instantiate(source);
                AssetDatabase.CreateAsset(asset, path);
            }
            else EditorUtility.CopySerialized(source, asset);
            asset.name = Path.GetFileNameWithoutExtension(path);
            return asset;
        }

        // CopySerialized resets the feature list. Reuse the existing owned subasset
        // and its local file ID on subsequent runs instead of leaking one per build.
        static T Feature<T>(UniversalRendererData renderer) where T : ScriptableRendererFeature
        {
            var feature = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(renderer)).OfType<T>().SingleOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<T>();
                feature.name = typeof(T).Name;
                feature.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(feature, renderer);
            }
            feature.SetActive(true);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id))
                throw new InvalidDataException("No local ID for " + feature.name);
            var data = new SerializedObject(renderer);
            var features = Setting(data, "m_RendererFeatures");
            var map = Setting(data, "m_RendererFeatureMap");
            features.arraySize = map.arraySize = 1;
            features.GetArrayElementAtIndex(0).objectReferenceValue = feature;
            map.GetArrayElementAtIndex(0).longValue = id;
            data.ApplyModifiedPropertiesWithoutUndo();
            return feature;
        }

        internal static SerializedProperty Setting(SerializedObject data, string property) =>
            data.FindProperty(property) ?? throw new InvalidDataException("URP 17.6 setting missing: " + property);

        public void Grade(VolumeProfile profile, Light key)
        {
            if (!Enabled) return;
            var balance = Component<WhiteBalance>(profile);
            balance.temperature.Override(house ? -7f : 5f);
            var vignette = Component<Vignette>(profile);
            vignette.intensity.Override(house ? .14f : .10f);
            vignette.smoothness.Override(.45f);
            // Explicit zeros preserve the comfort defaults even with a global profile.
            Component<MotionBlur>(profile).intensity.Override(0);
            Component<DepthOfField>(profile).mode.Override(DepthOfFieldMode.Off);
            Component<FilmGrain>(profile).intensity.Override(0);
            Component<ChromaticAberration>(profile).intensity.Override(0);

            // The night key is moonlight. Only daylight gets a warm solar halo.
            if (house) return;
            var path = AssetDatabase.GetAssetPath(profile).Replace(".asset", "-Sun.asset");
            var data = AssetDatabase.LoadAssetAtPath<LensFlareDataSRP>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<LensFlareDataSRP>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.elements = new[]
            {
                new LensFlareDataElementSRP { flareType = SRPLensFlareType.Circle, uniformScale = 1.2f,
                    tint = new Color(1, .84f, .65f), fallOff = .8f, edgeOffset = .04f },
                new LensFlareDataElementSRP { flareType = SRPLensFlareType.Circle, uniformScale = .19f,
                    tint = new Color(1, .96f, .84f), localIntensity = 1.8f, fallOff = .5f }
            };
            EditorUtility.SetDirty(data);
            var flare = key.gameObject.AddComponent<LensFlareComponentSRP>();
            flare.lensFlareData = data;
            flare.intensity = .18f;
            flare.useOcclusion = true;
            flare.sampleCount = 16;
            flare.allowOffScreen = false;
        }

        static T Component<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var component))
            {
                component = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(component);
            return component;
        }
    }
}
