#if UNITY_EDITOR
using NUnit.Framework;
using SpaceDragon.Look;
using SpaceDragon.Look.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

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

        [TestCase(true)]
        [TestCase(false)]
        public void AbsentTierLeavesTheRendererPipelineAndGradeUntouched(bool house)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var light = new GameObject("Test key").AddComponent<Light>();
            try
            {
                pipeline.shadowDistance = house ? 35 : 120;
                pipeline.mainLightShadowmapResolution = house ? 1024 : 2048;
                var look = new PhotorealLook(null, house);
                var beforeRenderer = EditorJsonUtility.ToJson(renderer);
                var beforePipeline = EditorJsonUtility.ToJson(pipeline);
                var beforeProfile = EditorJsonUtility.ToJson(profile);
                Assert.That(look.Pipeline(pipeline, renderer, null), Is.SameAs(pipeline));
                look.Grade(profile, light);
                Assert.That(EditorJsonUtility.ToJson(renderer), Is.EqualTo(beforeRenderer));
                Assert.That(EditorJsonUtility.ToJson(pipeline), Is.EqualTo(beforePipeline));
                Assert.That(EditorJsonUtility.ToJson(profile), Is.EqualTo(beforeProfile));
                Assert.That(light.GetComponent<LensFlareComponentSRP>(), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(light.gameObject);
                Object.DestroyImmediate(profile);
                Object.DestroyImmediate(pipeline);
                Object.DestroyImmediate(renderer);
            }
        }

        [Test]
        public void HouseBakeUsesTheFurnishedCopyAndRestoresOnInterruption()
        {
            // The test runner can already have an untitled, unsaved scene.
            // Place our five roots in a preview without saving or closing that scene.
            var fixture = EditorSceneManager.NewPreviewScene();
            GameObject Place(GameObject item)
            {
                SceneManager.MoveGameObjectToScene(item, fixture);
                return item;
            }
            Material original = null;
            try
            {
                var world = Place(new GameObject("FirstContact.Environment"));
                var owner = Place(new GameObject("Fixture owner"));
                original = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                foreach (var name in new[] { "home.floor", "home.back-wall", "home.side-wall", "home.practical-lamp",
                    "computer.keyboard", "computer.signal-screen", "computer.desk", "desk.leg.1", "home.sofa", "yard.patio",
                    "fence.east.7", "fence.-5.2.0" })
                {
                    var part = Place(GameObject.CreatePrimitive(PrimitiveType.Cube));
                    part.name = name;
                    part.transform.SetParent(world.transform, false);
                    part.GetComponent<Renderer>().sharedMaterial = original;
                }
                world.transform.Find("fence.east.7").localPosition = new Vector3(10, .6f, .03f);
                world.transform.Find("fence.-5.2.0").localPosition = new Vector3(0, .6f, -5.2f);
                var key = Place(new GameObject("home.light")).AddComponent<Light>();
                key.intensity = 22;
                Place(new GameObject("arrival.light")).AddComponent<Light>();
                var clone = Place(Object.Instantiate(world));
                Assert.Throws<System.OperationCanceledException>(() =>
                {
                    using var stage = ContactHouseBake.Dress(owner.transform, clone);
                    foreach (var name in new[] { "home.side-wall", "computer.desk", "desk.leg.1", "home.sofa", "fence.east.7" })
                    {
                        Assert.That(world.transform.Find(name).GetComponent<Renderer>().enabled, Is.True);
                        Assert.That(clone.transform.Find(name).GetComponent<Renderer>().enabled, Is.False);
                    }
                    Assert.That(clone.transform.Find("fence.east.7").GetComponent<Collider>().enabled, Is.False);
                    Assert.That(clone.transform.Find("fence.-5.2.0").GetComponent<Collider>().enabled, Is.True);
                    var fence = clone.transform.Find("Home.Detail/Lake fence");
                    var walls = fence.GetComponents<BoxCollider>();
                    bool Blocks(float x, float z, float height) => System.Array.Exists(walls,
                        box => new Bounds(box.center, box.size).Contains(new Vector3(x, height, z)));
                    Assert.That(Blocks(10, -.41f, 1.82f) && Blocks(10, 1.21f, 1.82f), Is.True);
                    Assert.That(Blocks(10, -.39f, 1) || Blocks(10, 1.19f, 1) || Blocks(10, .4f, 1), Is.False);
                    Assert.That(Blocks(14.05f, .4f, .4f), Is.True, "The walk ends at the water.");
                    // These used to share a single batch. Check both stock models under their floor pivots.
                    foreach (var slot in new[] { "home.desk", "home.sofa" })
                    {
                        var stock = clone.transform.Find($"Home.Detail/{slot}/{slot}.v0");
                        Assert.That(stock, Is.Not.Null, slot);
                        Assert.That(stock.GetComponent<Renderer>().enabled && stock.gameObject.activeInHierarchy, Is.True, slot);
                    }
                    Assert.That(clone.transform.Find("Home.Detail/Room ceiling").gameObject.activeInHierarchy, Is.True);
                    Assert.That(clone.transform.Find("home.floor").GetComponent<Renderer>().sharedMaterial.name, Is.EqualTo("Warm stoneware"));
                    Assert.That(world.transform.Find("home.floor").GetComponent<Renderer>().sharedMaterial, Is.SameAs(original));
                    var lamp = clone.transform.Find("home.light").GetComponent<Light>();
                    Assert.That(lamp.intensity, Is.EqualTo(4.8f));
                    Assert.That(lamp.transform.position, Is.EqualTo(new Vector3(-3.6f, 2.29f, -1.1f)));
                    var bulbs = clone.GetComponentsInChildren<Light>();
                    Assert.That(bulbs.Length, Is.EqualTo(7));
                    foreach (var bulb in bulbs) Assert.That(bulb.lightmapBakeType, Is.EqualTo(LightmapBakeType.Mixed));
                    throw new System.OperationCanceledException();
                });
                Assert.That(key.intensity, Is.EqualTo(22));
                Assert.That(key.transform.position, Is.EqualTo(Vector3.zero));
                Assert.That(owner.transform.childCount, Is.Zero);
                Assert.That(clone.GetComponentsInChildren<Light>(), Is.Empty);
                Assert.That(clone.transform.Find("fence.east.7").GetComponent<Collider>().enabled, Is.True);
                Assert.That(clone.transform.childCount, Is.EqualTo(world.transform.childCount));
                Assert.That(fixture.rootCount, Is.EqualTo(5));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(fixture);
                if (original != null) Object.DestroyImmediate(original);
            }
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
