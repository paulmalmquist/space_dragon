#if UNITY_EDITOR
using NUnit.Framework;
using SpaceDragon.Look;
using SpaceDragon.Look.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class PhotorealLookTests
    {
        [TestCase(null, false, false)]
        [TestCase("", false, false)]
        [TestCase("off", false, false)]
        [TestCase("on", false, false)]
        [TestCase("full", true, false)]
        [TestCase("lite", true, true)]
        public void OnlyExplicitTiersSelectAnAlternateAsset(string setting, bool enabled, bool lite)
        {
            var look = new PhotorealLook(setting, true);
            Assert.That(look.Enabled, Is.EqualTo(enabled));
            Assert.That(look.Lite, Is.EqualTo(lite));
            Assert.That(look.Asset("House"), Is.EqualTo(enabled ? "House-" + setting + ".asset" : "House.asset"));
        }

        [TestCase(true, "full", 35)]
        [TestCase(true, "lite", 20)]
        [TestCase(false, "full", 120)]
        [TestCase(false, "lite", 75)]
        public void RegenerationKeepsOneFeatureAndLeavesTheSourceAlone(bool house, string setting, int distance)
        {
            var look = new PhotorealLook(setting, house);
            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "LookTest-" + System.Guid.NewGuid().ToString("N")));
            Assert.That(folder, Does.StartWith("Assets/LookTest-"));
            try
            {
                var original = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(original, folder + "/Base.asset");
                var source = UniversalRenderPipelineAsset.Create(original);
                AssetDatabase.CreateAsset(source, folder + "/Pipeline.asset");
                UniversalRenderPipelineAsset Generate() => look.Pipeline(source, original, folder + "/Test");
                Generate();
                var pipeline = Generate();
                Assert.That(original.rendererFeatures, Is.Empty);
                Assert.That(original.renderingMode, Is.EqualTo(RenderingMode.Forward));
                Assert.That(pipeline, Is.Not.SameAs(source));
                Assert.That(pipeline.colorGradingMode, Is.EqualTo(ColorGradingMode.HighDynamicRange));
                Assert.That(pipeline.mainLightShadowmapResolution, Is.EqualTo(2048));
                Assert.That(pipeline.lightProbeSystem, Is.EqualTo(LightProbeSystem.ProbeVolumes));
                Assert.That(pipeline.shadowDistance, Is.EqualTo(distance));
                Assert.That(pipeline.reflectionProbeBoxProjection, Is.EqualTo(house));
                Assert.That(pipeline.reflectionProbeBlending, Is.EqualTo(house));
                var data = (UniversalRendererData)new SerializedObject(pipeline)
                    .FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
                Assert.That(data.renderingMode, Is.EqualTo(RenderingMode.ForwardPlus));
                Assert.That(data.rendererFeatures.Count, Is.EqualTo(1));
                var feature = data.rendererFeatures[0];
                Assert.That(AssetDatabase.GetAssetPath(feature), Is.EqualTo(AssetDatabase.GetAssetPath(data)));
                if (look.Lite)
                {
                    Assert.That(feature, Is.TypeOf<QuarterOcclusion>());
                    Assert.That(((QuarterOcclusion)feature).shader, Is.Not.Null);
                }
                else
                {
                    Assert.That(feature, Is.TypeOf<ScreenSpaceAmbientOcclusion>());
                    Assert.That(new SerializedObject(feature).FindProperty("m_Settings.Downsample").boolValue, Is.True);
                }
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, folder + "/Profile.asset");
                var key = new GameObject("Test key").AddComponent<Light>();
                try
                {
                    key.type = LightType.Directional;
                    look.Grade(profile, key);
                    Assert.That(profile.TryGet<WhiteBalance>(out var balance), Is.True);
                    Assert.That(balance.temperature.value * (house ? -1 : 1), Is.Positive);
                    Assert.That(profile.TryGet<Vignette>(out var vignette), Is.True);
                    Assert.That(vignette.intensity.value, Is.InRange(.05f, .2f));
                    Assert.That(profile.TryGet<MotionBlur>(out var blur) && !blur.IsActive(), Is.True);
                    Assert.That(profile.TryGet<DepthOfField>(out var dof) && !dof.IsActive(), Is.True);
                    Assert.That(profile.TryGet<FilmGrain>(out var grain) && !grain.IsActive(), Is.True);
                    Assert.That(profile.TryGet<ChromaticAberration>(out var aberration) && !aberration.IsActive(), Is.True);
                    var flare = key.GetComponent<LensFlareComponentSRP>();
                    if (house) Assert.That(flare, Is.Null);
                    else Assert.That(flare != null && flare.useOcclusion && flare.lensFlareData != null, Is.True);
                }
                finally { Object.DestroyImmediate(key.gameObject); }
            }
            finally
            {
                if (!string.IsNullOrEmpty(folder) && folder.StartsWith("Assets/LookTest-"))
                    AssetDatabase.DeleteAsset(folder);
            }
        }
    }
}
#endif
