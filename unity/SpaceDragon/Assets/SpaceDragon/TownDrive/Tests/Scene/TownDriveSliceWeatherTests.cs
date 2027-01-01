using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using SpaceDragon.TownDrive.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Editor.Tests
{
    public sealed partial class TownDriveSceneTests
    {
        [Serializable] sealed class WeatherTestRoute { public DriveRouteData route; }
        [Serializable] sealed class WeatherTestFlags
        {
            public string profile, configuredProfile;
            public bool weather, ambientOcclusion, wetRoad, actualAoActive, actualWetActive;
            public int wetRenderers;
        }
        [Serializable] sealed class WeatherTestReceipt
        {
            public string result, routeSha256;
            public int stage, filmRenderers, filmTriangles, sourceRoadRenderers;
            public float fromS, toS, filmLift, minimumFilmHeight, maximumFilmHeight;
            public bool sharedSourcesChanged;
        }

        [Test]
        public void SliceWeatherPersistsSwappableProfilesAndOnlyTheOwnedRendererHasAmbientOcclusion()
        {
            Assert.That(TownDriveProject.SliceStage, Is.GreaterThanOrEqualTo(2), "This suite requires the generated weather candidate; absence is not a pass.");
            Assert.That(receipt.sharedConfigurationDifferences, Is.Empty);
            // These are the v004 prerequisite assets observed before this task.
            // Normalizing line endings makes the immutable-content guard portable.
            Assert.That(WeatherTextHash("Assets/SpaceDragon/Generated/FirstContactURP.asset"),
                Is.EqualTo("c55ff85935100c8110562b1dabf1ee9586c4f89c25d80ce054b3b24e4ce07793"), "First Contact's pipeline is not owned by this slice.");
            Assert.That(WeatherTextHash("Assets/SpaceDragon/Generated/FirstContactRenderer.asset"),
                Is.EqualTo("3ec56192346fca69c60a49676b568be27a3c0502a675e631cd7d7ebf74cd7bd8"), "First Contact's renderer must stay unchanged.");
            Assert.That(TownDriveProject.HashFile(TownDriveProject.DataPath), Is.EqualTo("4c5eba111e226ffd53daf5dfe7ca68274eb1b643d58fb4c6955e863e401c47ff"));
            Assert.That(TownDriveProject.HashFile(TownDriveProject.ManifestPath), Is.EqualTo("a68bdc42688ac6746ce3f7addf184d0c95d958c2e3026a5e06ad8f8ffaa788bc"));

            var baseRenderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/SpaceDragon/Generated/FirstContactRenderer.asset");
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(TownDriveProject.RendererPath);
            Assert.That(renderer, Is.Not.SameAs(baseRenderer));
            Assert.That(new SerializedObject(baseRenderer).FindProperty("m_RendererFeatures").arraySize, Is.Zero);
            var rendererState = new SerializedObject(renderer);
            var features = rendererState.FindProperty("m_RendererFeatures");
            Assert.That(features.arraySize, Is.EqualTo(1), "The owned feature must survive PreparePipeline's copy and scene save.");
            var feature = features.GetArrayElementAtIndex(0).objectReferenceValue;
            Assert.That(feature, Is.Not.Null);
            Assert.That(feature.GetType().Name, Is.EqualTo("ScreenSpaceAmbientOcclusion"));
            Assert.That(AssetDatabase.GetAssetPath(feature), Is.EqualTo(TownDriveProject.RendererPath));
            Assert.That(EditorUtility.IsPersistent(feature), Is.True);
            Assert.That(AssetDatabase.LoadMainAssetAtPath(TownDriveProject.RendererPath), Is.SameAs(renderer));
            Assert.That(AssetDatabase.LoadAllAssetsAtPath(TownDriveProject.RendererPath).Contains(feature), Is.True);
            Assert.That(feature, Is.Not.SameAs(renderer), "URP hides feature subassets in the project browser; prove persisted file membership instead of IsSubAsset's visibility-dependent result.");
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long featureId), Is.True);
            var map = rendererState.FindProperty("m_RendererFeatureMap");
            Assert.That(map.arraySize, Is.EqualTo(1));
            Assert.That(map.GetArrayElementAtIndex(0).longValue, Is.EqualTo(featureId));
            var ao = new SerializedObject(feature);
            Assert.That(ao.FindProperty("m_Active").boolValue, Is.True);
            Assert.That(ao.FindProperty("m_Settings.Downsample").boolValue, Is.True);
            Assert.That(ao.FindProperty("m_Settings.Source").intValue, Is.Zero, "Depth reconstruction avoids a new normals prepass.");
            Assert.That(ao.FindProperty("m_Settings.Samples").intValue, Is.EqualTo(2), "Installed URP Low corresponds to four samples.");
            Assert.That(ao.FindProperty("m_Settings.AfterOpaque").boolValue, Is.True);
            Assert.That(ao.FindProperty("m_Settings.BlurQuality").intValue, Is.EqualTo(1), "Gaussian blur budget.");
            Assert.That(ao.FindProperty("m_Settings.Intensity").floatValue, Is.InRange(.1f, 1.2f));
            Assert.That(ao.FindProperty("m_Settings.Radius").floatValue, Is.InRange(.1f, 1f));
            Assert.That(ao.FindProperty("m_Settings.Falloff").floatValue, Is.InRange(25f, 100f));

            var weather = Node("TownDrive.Weather").GetComponent<TownDriveWeatherState>();
            Assert.That(weather, Is.Not.Null);
            var bindings = new SerializedObject(weather);
            Assert.That(bindings.FindProperty("townDrivePipeline").objectReferenceValue, Is.SameAs(AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(TownDriveProject.PipelinePath)));
            Assert.That(bindings.FindProperty("ambientOcclusion").objectReferenceValue, Is.SameAs(feature));
            Assert.That(bindings.FindProperty("wetRoad").objectReferenceValue, Is.SameAs(Node("TownDrive.WeatherWetRoad").gameObject));
            var sun = bindings.FindProperty("sun").objectReferenceValue as Light;
            Assert.That(sun, Is.Not.Null);
            Assert.That(sun.type, Is.EqualTo(LightType.Directional));
            Assert.That(sun.shadows, Is.EqualTo(LightShadows.Soft));
            Assert.That(sun.shadowStrength, Is.LessThan(.5f));
            var probe = bindings.FindProperty("reflection").objectReferenceValue as ReflectionProbe;
            Assert.That(probe, Is.Not.Null);
            Assert.That(probe.cullingMask, Is.Zero, "The wet-road reflection is bounded sky-only work.");
            Assert.That(probe.resolution, Is.LessThanOrEqualTo(128));
            Assert.That(probe.refreshMode, Is.EqualTo(ReflectionProbeRefreshMode.OnAwake));

            foreach (string profile in new[] { "dry", "filmed" })
            {
                var sky = bindings.FindProperty(profile + ".sky").objectReferenceValue as Material;
                var environment = bindings.FindProperty(profile + ".environment").objectReferenceValue as Cubemap;
                var grade = bindings.FindProperty(profile + ".grade").objectReferenceValue as GameObject;
                Assert.That(sky, Is.Not.Null); Assert.That(environment, Is.Not.Null); Assert.That(grade, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(sky), Does.StartWith(TownDriveProject.WeatherGenerated + "/"));
                Assert.That(sky.GetTexture("_Tex"), Is.SameAs(environment));
                if (profile == "filmed")
                {
                    Assert.That(environment.format, Is.EqualTo(TextureFormat.RGBAHalf), "Retain actual sky radiance in the explicit Web texture representation.");
                    Assert.That(environment.width, Is.EqualTo(256));
                }
                Assert.That(sky.GetFloat("_Exposure"), Is.InRange(.1f, 2f));
                Assert.That(grade.transform.IsChildOf(weather.transform), Is.True);
                Assert.That(grade.activeSelf, Is.EqualTo(profile == "filmed"));
                var volume = grade.GetComponents<Component>().Single(component => component.GetType().Name == "Volume");
                var volumeProfile = new SerializedObject(volume).FindProperty("sharedProfile").objectReferenceValue;
                Assert.That(volumeProfile, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(volumeProfile), Does.StartWith(TownDriveProject.WeatherGenerated + "/"));
                var components = new SerializedObject(volumeProfile).FindProperty("components");
                var types = Enumerable.Range(0, components.arraySize).Select(index => components.GetArrayElementAtIndex(index).objectReferenceValue.GetType().Name).ToArray();
                Assert.That(types, Does.Contain("Tonemapping").And.Contain("ColorAdjustments").And.Contain("WhiteBalance"));
            }
            Assert.That(bindings.FindProperty("dry.sky").objectReferenceValue, Is.Not.SameAs(bindings.FindProperty("filmed.sky").objectReferenceValue));
            Assert.That(AssetDatabase.GetAssetPath(bindings.FindProperty("dry.environment").objectReferenceValue), Is.EqualTo("Assets/SpaceDragon/Imported/daylight.hdr"));
            Assert.That(AssetDatabase.GetAssetPath(bindings.FindProperty("filmed.environment").objectReferenceValue), Is.EqualTo(TownDriveProject.WeatherInputs + "/overcast-sky.hdr"));
            Assert.That(bindings.FindProperty("filmed.sunIntensity").floatValue, Is.LessThan(bindings.FindProperty("dry.sunIntensity").floatValue));
            Assert.That(bindings.FindProperty("filmed.fogEnd").floatValue, Is.LessThan(bindings.FindProperty("dry.fogEnd").floatValue));
            var flags = JsonUtility.FromJson<WeatherTestFlags>(weather.FeatureStateJson());
            Assert.That(flags.weather && flags.ambientOcclusion && flags.wetRoad && flags.actualAoActive && flags.actualWetActive, Is.True);
            Assert.That(flags.wetRenderers, Is.EqualTo(1));
            try
            {
                weather.SelectProfile("dry-v004");
                var dryFlags = JsonUtility.FromJson<WeatherTestFlags>(weather.FeatureStateJson());
                Assert.That(dryFlags.profile, Is.EqualTo("dry-v004"));
                Assert.That(dryFlags.actualAoActive || dryFlags.actualWetActive, Is.False);
                Assert.Throws<ArgumentException>(() => weather.SelectProfile("unrecognized-weather"));
                Assert.That(JsonUtility.FromJson<WeatherTestFlags>(weather.FeatureStateJson()).profile, Is.EqualTo("dry-v004"));
            }
            finally { weather.RestoreReviewFeatures(); }
            var restored = JsonUtility.FromJson<WeatherTestFlags>(weather.FeatureStateJson());
            Assert.That(restored.profile, Is.EqualTo(restored.configuredProfile).And.EqualTo("filmed-bright-wet"));
            Assert.That(restored.actualAoActive && restored.actualWetActive, Is.True);
        }

        [Test]
        public void SliceWetFilmRetainsMappedRoadGeometryAndHasBoundedVariedSurfaceCoverage()
        {
            Assert.That(TownDriveProject.SliceStage, Is.GreaterThanOrEqualTo(2));
            var weatherReceipt = JsonUtility.FromJson<WeatherTestReceipt>(File.ReadAllText(TownDriveProject.WeatherReceipt));
            Assert.That(weatherReceipt.result, Is.EqualTo("Succeeded"));
            Assert.That(weatherReceipt.stage, Is.GreaterThanOrEqualTo(2));
            Assert.That(weatherReceipt.fromS, Is.Zero); Assert.That(weatherReceipt.toS, Is.EqualTo(175));
            Assert.That(weatherReceipt.sharedSourcesChanged, Is.False);
            Assert.That(weatherReceipt.routeSha256, Is.EqualTo("4c5eba111e226ffd53daf5dfe7ca68274eb1b643d58fb4c6955e863e401c47ff"));
            Assert.That(weatherReceipt.sourceRoadRenderers, Is.GreaterThan(0));
            var root = Node("TownDrive.WeatherWetRoad");
            Assert.That(root.gameObject.activeInHierarchy, Is.True);
            Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(1));
            Assert.That(root.CompareTag("EditorOnly"), Is.False);
            var mesh = root.GetComponent<MeshFilter>().sharedMesh;
            var renderer = root.GetComponent<MeshRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(mesh), Does.StartWith(TownDriveProject.WeatherGenerated + "/"));
            Assert.That(mesh.triangles.Length / 3, Is.EqualTo(weatherReceipt.filmTriangles).And.GreaterThan(10).And.LessThan(10000));
            Assert.That(weatherReceipt.filmLift, Is.InRange(.001f, .003f));
            Assert.That(weatherReceipt.maximumFilmHeight, Is.LessThan(.085f), "The unmarked court/junction surfaces have different elevations from the main painted ribbon.");
            // Independently match each copied point back to an actual imported
            // asphalt point. Merely asserting a constant overlay height missed
            // the initial film being occluded beneath the .014 road surface.
            var asphaltPoints = Node("TownDrive.World").GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.sharedMaterials.Any(m => m != null && m.name.StartsWith("drive.pbr.asphalt")))
                .SelectMany(r => r.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => r.transform.TransformPoint(v)))
                .Where(v => Mathf.Abs(v.y) < .08f)
                .GroupBy(v => Mathf.RoundToInt(v.x * 10000) + ":" + Mathf.RoundToInt(v.z * 10000))
                .ToDictionary(g => g.Key, g => g.Select(v => v.y).ToArray());
            foreach (var vertex in mesh.vertices)
            {
                var point = root.TransformPoint(vertex); string key = Mathf.RoundToInt(point.x * 10000) + ":" + Mathf.RoundToInt(point.z * 10000);
                Assert.That(asphaltPoints.ContainsKey(key), Is.True);
                Assert.That(asphaltPoints[key].Any(y => Mathf.Abs(point.y - y - weatherReceipt.filmLift) < .0001f), Is.True, "Wet film must sit just ABOVE its original road surface.");
            }
            var filmPoints = mesh.vertices.Select(root.TransformPoint).ToArray(); var filmIndices = mesh.triangles;
            int checkedPaintPoints = 0;
            foreach (var filter in Node("TownDrive.RoadArt").GetComponentsInChildren<MeshFilter>())
            foreach (var v in filter.sharedMesh.vertices)
            {
                var point = filter.transform.TransformPoint(v);
                if (point.x < renderer.bounds.min.x || point.x > renderer.bounds.max.x || point.z < renderer.bounds.min.z || point.z > renderer.bounds.max.z) continue;
                for (int i = 0; i < filmIndices.Length; i += 3)
                {
                    var a = filmPoints[filmIndices[i]]; var b = filmPoints[filmIndices[i + 1]]; var c = filmPoints[filmIndices[i + 2]];
                    float denominator = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(denominator) < .00001f) continue;
                    float u = ((b.z - c.z) * (point.x - c.x) + (c.x - b.x) * (point.z - c.z)) / denominator;
                    float w = ((c.z - a.z) * (point.x - c.x) + (a.x - c.x) * (point.z - c.z)) / denominator;
                    if (u < 0 || w < 0 || u + w > 1) continue;
                    Assert.That(a.y * u + b.y * w + c.y * (1 - u - w), Is.LessThan(point.y - .001f), "Actual paint must remain above overlapping wet film.");
                    checkedPaintPoints++;
                }
            }
            Assert.That(checkedPaintPoints, Is.GreaterThan(5));
            Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("SpaceDragon/TownDrive/WetFilm"));
            Assert.That(TownDriveProject.SupportsTownDrivePipeline(renderer.sharedMaterial), Is.True);
            Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader), Is.False);
            Assert.That(renderer.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(renderer.sharedMaterial.GetTexture("_BumpMap"), Is.Not.Null);
            var mask = renderer.sharedMaterial.GetTexture("_WetMask") as Texture2D;
            Assert.That(mask, Is.Not.Null);
            string maskPath = AssetDatabase.GetAssetPath(mask);
            Assert.That(maskPath, Is.EqualTo(TownDriveProject.WeatherGenerated + "/WetMask.png"));
            var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath);
            Assert.That(importer.sRGBTexture, Is.False, "Roughness/coverage are data rather than gamma-encoded color.");
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                Assert.That(ImageConversion.LoadImage(decoded, File.ReadAllBytes(maskPath)), Is.True);
                Assert.That(decoded.width, Is.EqualTo(1024)); Assert.That(decoded.height, Is.EqualTo(512));
                var pixels = decoded.GetPixels32();
                var active = pixels.Where(pixel => pixel.a > 200).ToArray();
                Assert.That(active.Length, Is.GreaterThan(10000).And.LessThan(pixels.Length / 4), "A narrow local street mask, not a whole-world overlay.");
                Assert.That(active.Max(pixel => pixel.r) - active.Min(pixel => pixel.r), Is.GreaterThan(90), "Damp bands and shallow puddles must differ.");
                Assert.That(active.Max(pixel => pixel.g) - active.Min(pixel => pixel.g), Is.GreaterThan(40), "No uniform mirror-gloss surface.");
                var mapping = renderer.sharedMaterial.GetVector("_MaskWorld");
                var routeData = JsonUtility.FromJson<WeatherTestRoute>(File.ReadAllText(TownDriveProject.DataPath)).route;
                var route = new DriveRoute(routeData);
                var end = route.PointAtDistance(175);
                int outsideBoundary = 0;
                // Validate decoded coverage in world space, independently of the
                // generator's receipt. Masked triangles may extend farther, but
                // their alpha must not change the untouched remainder of town.
                for (int y = 0; y < decoded.height; y++) for (int x = 0; x < decoded.width; x++)
                {
                    if (pixels[y * decoded.width + x].a < 16) continue;
                    float wx = mapping.x + (x + .5f) / decoded.width / mapping.z;
                    float wz = mapping.y + (y + .5f) / decoded.height / mapping.w;
                    double beyond = (wx - end.x) * Math.Sin(end.yaw) + (wz - end.z) * Math.Cos(end.yaw);
                    if (beyond > .2 || wx < -165 || wx > 16 || wz < -98 || wz > 16) outsideBoundary++;
                }
                Assert.That(outsideBoundary, Is.Zero, "Visible wet-film coverage cannot continue beyond the S175 end plane.");
                foreach (double s in new[] { 18d, 35, 65, 105, 155 })
                {
                    var point = route.PointAtDistance(s);
                    Assert.That(WeatherMaskSample(decoded, mapping, (float)point.x, (float)point.z).a, Is.GreaterThan(.85f), "Wet road is actually present at S" + s);
                    Assert.That(WeatherMaskSample(decoded, mapping, (float)(point.x + Math.Cos(point.yaw) * 10), (float)(point.z - Math.Sin(point.yaw) * 10)).a,
                        Is.LessThan(.03f), "Do not wet lawns/side frontage at S" + s);
                }
                foreach (double s in new[] { 185d, 210, 300 })
                {
                    var point = route.PointAtDistance(s);
                    Assert.That(WeatherMaskSample(decoded, mapping, (float)point.x, (float)point.z).a, Is.LessThan(.03f), "The rest of the route keeps its original road surface.");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(decoded); }
        }

        static Color WeatherMaskSample(Texture2D texture, Vector4 mapping, float x, float z)
        {
            float u = (x - mapping.x) * mapping.z, v = (z - mapping.y) * mapping.w;
            return u < 0 || u > 1 || v < 0 || v > 1 ? Color.clear : texture.GetPixelBilinear(u, v);
        }
        static string WeatherTextHash(string path)
        {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(File.ReadAllText(path).Replace("\r\n", "\n")))).Replace("-", "").ToLowerInvariant();
        }
    }
}
