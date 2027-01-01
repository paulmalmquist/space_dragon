using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceDragon.TownDrive.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor
{
    public static partial class TownDriveProject
    {
        public const string WeatherInputs = Root + "/Art/v005/Weather";
        public const string WeatherGenerated = Generated + "/Weather";
        public const string WeatherReceipt = "Builds/town-drive-weather-receipt.json";
        const string WetRootName = "TownDrive.WeatherWetRoad";

        [Serializable] sealed class WeatherInputsData
        {
            public int schemaVersion;
            public string selectedProfile;
            public WeatherProfileInput dry, filmed;
            public WeatherAoInput ambientOcclusion;
            public WeatherMaskInput wetMask;
        }
        [Serializable] sealed class WeatherProfileInput
        {
            public string id;
            public float skyExposure, skyRotation, sunIntensity, shadowStrength, reflectionIntensity,
                fogStart, fogEnd, postExposure, contrast, saturation, temperature, tint, shadowDistance, skyHorizonLift;
            public int shadowResolution, shadowCascades;
            public bool ambientOcclusionEnabled, wetRoadEnabled;
            public Color skyTint, sunColor, ambientSky, ambientEquator, ambientGround, fogColor;
        }
        [Serializable] sealed class WeatherAoInput
        {
            public bool halfResolution, depthNormals;
            public int samples;
            public float radiusMetres, intensity, falloffMetres, directLightingStrength;
            public string blur;
        }
        [Serializable] sealed class WeatherMaskInput
        {
            public int width, height;
            public float minimumX, maximumX, minimumZ, maximumZ, fromS, toS, filmLiftMetres;
            public WeatherPatch[] patches;
        }
        [Serializable] sealed class WeatherPatch
        { public float s, offset, alongRadius, acrossRadius, strength; }
        [Serializable] sealed class WeatherRouteInput
        { public DriveRouteData route; public WeatherNeighborhood neighborhood; }
        [Serializable] sealed class WeatherNeighborhood { public WeatherBulb culdesac; }
        [Serializable] sealed class WeatherBulb { public float x, z, radius; }
        [Serializable] sealed class WeatherEvidence
        {
            public string result = "Succeeded", profile, configuredProfileSource, scope, routeSha256, inputSha256, skySha256;
            public float shadowDistance;
            public int shadowResolution, shadowCascades;
            public int stage, filmRenderers, filmTriangles, sourceTrianglesExamined, sourceRoadRenderers;
            public float fromS, toS, filmLift, minimumFilmHeight, maximumFilmHeight;
            public bool sharedSourcesChanged = false;
            public string aoScope = "Owned renderer subasset reattached after base CopySerialized; half-resolution, 4-sample depth-reconstructed, post-opaque Gaussian SSAO. This cheaper composite is an approximation, separately measured.";
            public string reflectionScope = "Sky-only 128px probe on load/profile change; no SSR or moving-object reflections.";
        }
        static WeatherEvidence currentWeatherEvidence;

        static WeatherInputsData ReadWeatherInputs()
        {
            var data = JsonUtility.FromJson<WeatherInputsData>(File.ReadAllText(WeatherInputs + "/weather-profiles.json"));
            if (data == null || data.schemaVersion != 1 || data.dry == null || data.filmed == null || data.wetMask == null ||
                data.ambientOcclusion == null || data.wetMask.fromS != 0 || data.wetMask.toS != 175 ||
                data.wetMask.width > 2048 || data.wetMask.height > 1024)
                throw new InvalidDataException("Weather inputs changed outside the explicit slice contract.");
            if (data.dry.id != TownDriveWeatherState.DryProfileId || data.filmed.id != TownDriveWeatherState.FilmedProfileId ||
                !TownDriveWeatherState.IsValidProfileId(data.selectedProfile))
                throw new InvalidDataException("Weather inputs must retain both named presets and a valid selectedProfile.");
            ResolveWeatherProfileId(LoadSlicePlan().weatherProfile, data.selectedProfile);
            return data;
        }

        // The slice plan is the explicit review selection; config supplies its
        // fallback when a plan leaves weatherProfile empty. Reject typos instead
        // of silently showing a different sky.
        public static string ResolveWeatherProfileId(string planProfile, string configuredFallback)
        {
            if (!TownDriveWeatherState.IsValidProfileId(configuredFallback))
                throw new InvalidDataException("Unknown weather config selectedProfile: " + configuredFallback);
            string selected = string.IsNullOrWhiteSpace(planProfile) ? configuredFallback : planProfile;
            if (!TownDriveWeatherState.IsValidProfileId(selected))
                throw new InvalidDataException("Unknown slice plan weatherProfile: " + selected);
            return selected;
        }

        // Called only after PreparePipeline copies the immutable base renderer.
        static void ConfigureSliceRenderer(UniversalRendererData renderer)
        {
            if (SliceStage < 2) return;
            var settings = ReadWeatherInputs().ambientOcclusion;
            var feature = AssetDatabase.LoadAllAssetsAtPath(RendererPath).OfType<ScreenSpaceAmbientOcclusion>().SingleOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                feature.name = "TownDrive.SliceAmbientOcclusion";
                AssetDatabase.AddObjectToAsset(feature, renderer);
            }
            // URP migrates renderer features to HideInHierarchy on validation.
            // Persistence is proven by this owned file and its GUID/local IDs,
            // rather than IsSubAsset's project-browser visibility predicate.
            feature.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.SetMainObject(renderer, RendererPath);
            var serialized = new SerializedObject(feature);
            Required(serialized, "m_Settings.Downsample").boolValue = settings.halfResolution;
            Required(serialized, "m_Settings.AfterOpaque").boolValue = true;
            Required(serialized, "m_Settings.Source").intValue = settings.depthNormals ? 1 : 0;
            Required(serialized, "m_Settings.NormalSamples").intValue = 1;
            Required(serialized, "m_Settings.Samples").intValue = 2; // installed URP Low = four samples
            Required(serialized, "m_Settings.SampleCount").intValue = -1;
            Required(serialized, "m_Settings.AOMethod").intValue = 1; // deterministic interleaved gradient
            Required(serialized, "m_Settings.BlurQuality").intValue = 1;
            Required(serialized, "m_Settings.Intensity").floatValue = settings.intensity;
            Required(serialized, "m_Settings.DirectLightingStrength").floatValue = settings.directLightingStrength;
            Required(serialized, "m_Settings.Radius").floatValue = settings.radiusMetres;
            Required(serialized, "m_Settings.Falloff").floatValue = settings.falloffMetres;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            feature.SetActive(true);
            renderer.rendererFeatures.Clear();
            renderer.rendererFeatures.Add(feature);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId))
                throw new InvalidDataException("Owned SSAO has no persistent renderer subasset identity.");
            var rendererSettings = new SerializedObject(renderer);
            var map = Required(rendererSettings, "m_RendererFeatureMap");
            map.arraySize = 1; map.GetArrayElementAtIndex(0).longValue = localId;
            rendererSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feature);
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
        }

        static Cubemap ImportWeatherSky()
        {
            string skyPath = WeatherInputs + "/overcast-sky.hdr";
            if (HashFile(skyPath) != "5f98aa01d43a49cd899299751a978b3e5559a76300198b5dd2d9c68ecc4ad130")
                throw new InvalidDataException("CC0 weather sky differs from its recorded source.");
            AssetDatabase.ImportAsset(skyPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(skyPath);
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.TextureCube;
            importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            var textureSettings = new TextureImporterSettings(); importer.ReadTextureSettings(textureSettings);
            textureSettings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            importer.SetTextureSettings(textureSettings);
            importer.sRGBTexture = false; importer.mipmapEnabled = true; importer.isReadable = false;
            // Keep floating-point sky radiance through the Web import. The
            // automatic DXT5/RGBM candidate rendered as a nearly flat field in
            // the actual player; a 256-face half-float cube is a small, explicit
            // cross-backend representation rather than relying on that decode.
            importer.maxTextureSize = 256; importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (string platformName in new[] { "DefaultTexturePlatform", "WebGL" })
            {
                var platform = importer.GetPlatformTextureSettings(platformName);
                platform.name = platformName; platform.overridden = platformName != "DefaultTexturePlatform";
                platform.maxTextureSize = 256; platform.format = TextureImporterFormat.RGBAHalf;
                platform.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SetPlatformTextureSettings(platform);
            }
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Cubemap>(skyPath) ?? throw new InvalidDataException("Overcast HDR did not import as a cubemap.");
        }

        static void ConfigureSliceWeather()
        {
            if (SliceStage < 2) throw new InvalidOperationException("Slice weather cannot alter the frozen baseline stage.");
            Folder(WeatherGenerated);
            var input = ReadWeatherInputs(); var filmedInput = input.filmed; var dryInput = input.dry;
            string configuredProfile = ResolveWeatherProfileId(LoadSlicePlan().weatherProfile, input.selectedProfile);
            var ownedPipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath)
                ?? throw new FileNotFoundException("Town Drive weather requires its owned pipeline asset.", PipelinePath);
            if (AssetDatabase.GetAssetPath(ownedPipeline) != PipelinePath)
                throw new InvalidDataException("Weather pipeline binding escaped Town Drive ownership.");
            var skyCube = ImportWeatherSky();
            var dryCube = AssetDatabase.LoadAssetAtPath<Cubemap>(DaylightPath);
            if (dryCube == null) throw new InvalidDataException("Original v004 daylight cubemap is unavailable.");
            var root = new GameObject("TownDrive.Weather");
            var lightNode = new GameObject("TownDrive.Weather.DiffuseSun"); lightNode.transform.SetParent(root.transform, false);
            var sun = lightNode.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(-.55f, -.85f, -.38f));
            sun.GetUniversalAdditionalLightData().usePipelineSettings = true;
            var drySky = MakeWeatherSky("DryV004Sky", dryCube, dryInput.skyExposure, dryInput.skyRotation);
            var filmedSky = MakeWeatherSky("FilmedSky", skyCube, filmedInput.skyExposure, filmedInput.skyRotation);
            filmedSky.shader = Shader.Find("SpaceDragon/TownDrive/FilmedSky") ?? throw new InvalidDataException("Owned filmed sky shader is missing.");
            filmedSky.SetFloat("_HorizonLift", filmedInput.skyHorizonLift);
            drySky.SetColor("_Tint", dryInput.skyTint); EditorUtility.SetDirty(drySky);
            filmedSky.SetColor("_Tint", filmedInput.skyTint); EditorUtility.SetDirty(filmedSky);
            var dry = new TownDriveWeatherPreset {
                id = dryInput.id, sky = drySky, environment = dryCube,
                sunColor = dryInput.sunColor, sunIntensity = dryInput.sunIntensity, shadowStrength = dryInput.shadowStrength,
                ambientSky = dryInput.ambientSky, ambientEquator = dryInput.ambientEquator, ambientGround = dryInput.ambientGround,
                reflectionIntensity = dryInput.reflectionIntensity, fogColor = dryInput.fogColor, fogStart = dryInput.fogStart, fogEnd = dryInput.fogEnd,
                shadowDistance = dryInput.shadowDistance, shadowResolution = dryInput.shadowResolution, shadowCascades = dryInput.shadowCascades,
                ambientOcclusionEnabled = dryInput.ambientOcclusionEnabled, wetRoadEnabled = dryInput.wetRoadEnabled,
                grade = MakeWeatherGrade(root, "DryV004Grade", dryInput.postExposure, dryInput.contrast, dryInput.saturation, dryInput.temperature, dryInput.tint)
            };
            var filmed = new TownDriveWeatherPreset {
                id = filmedInput.id, sky = filmedSky, environment = skyCube,
                sunColor = filmedInput.sunColor, sunIntensity = filmedInput.sunIntensity, shadowStrength = filmedInput.shadowStrength,
                ambientSky = filmedInput.ambientSky, ambientEquator = filmedInput.ambientEquator, ambientGround = filmedInput.ambientGround,
                reflectionIntensity = filmedInput.reflectionIntensity, fogColor = filmedInput.fogColor,
                fogStart = filmedInput.fogStart, fogEnd = filmedInput.fogEnd,
                shadowDistance = filmedInput.shadowDistance, shadowResolution = filmedInput.shadowResolution, shadowCascades = filmedInput.shadowCascades,
                ambientOcclusionEnabled = filmedInput.ambientOcclusionEnabled, wetRoadEnabled = filmedInput.wetRoadEnabled,
                grade = MakeWeatherGrade(root, "FilmedGrade", filmedInput.postExposure, filmedInput.contrast, filmedInput.saturation, filmedInput.temperature, filmedInput.tint)
            };
            var probeNode = new GameObject("TownDrive.Weather.SkyReflectionOnce"); probeNode.transform.SetParent(root.transform, false);
            var probe = probeNode.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.cullingMask = 0; probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.resolution = 128; probe.hdr = true; probe.size = new Vector3(12000, 400, 12000);
            probe.blendDistance = 0; probe.boxProjection = false; probe.intensity = 1;
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var ao = renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().Single();
            var state = root.AddComponent<TownDriveWeatherState>();
            state.Configure(sun, probe, ao, GameObject.Find(WetRootName), dry, filmed, ownedPipeline, configuredProfile);
            state.ApplyEditorDefaults();
            EditorUtility.SetDirty(ownedPipeline);
            if (currentWeatherEvidence == null) throw new InvalidOperationException("Wet-road setup receipt must precede ConfigureSliceWeather.");
            currentWeatherEvidence.profile = configuredProfile;
            currentWeatherEvidence.configuredProfileSource = string.IsNullOrWhiteSpace(LoadSlicePlan().weatherProfile) ? "weather-profiles.json:selectedProfile" : "slice-plan.json:weatherProfile";
            currentWeatherEvidence.shadowDistance = ownedPipeline.shadowDistance;
            currentWeatherEvidence.shadowResolution = ownedPipeline.mainLightShadowmapResolution;
            currentWeatherEvidence.shadowCascades = ownedPipeline.shadowCascadeCount;
            currentWeatherEvidence.skySha256 = HashFile(WeatherInputs + "/overcast-sky.hdr");
            File.WriteAllText(WeatherReceipt, JsonUtility.ToJson(currentWeatherEvidence, true));
        }

        static Material MakeWeatherSky(string name, Cubemap cube, float exposure, float rotation)
        {
            string path = WeatherGenerated + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Skybox/Cubemap")); AssetDatabase.CreateAsset(material, path); }
            material.SetTexture("_Tex", cube); material.SetFloat("_Exposure", exposure); material.SetFloat("_Rotation", rotation);
            EditorUtility.SetDirty(material); return material;
        }

        static GameObject MakeWeatherGrade(GameObject root, string name, float exposure, float contrast, float saturation, float temperature, float tint)
        {
            string path = WeatherGenerated + "/" + name + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
            Component<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var grade = Component<ColorAdjustments>(profile);
            grade.postExposure.Override(exposure); grade.contrast.Override(contrast); grade.saturation.Override(saturation);
            var balance = Component<WhiteBalance>(profile); balance.temperature.Override(temperature); balance.tint.Override(tint);
            var node = new GameObject("TownDrive.Weather." + name); node.transform.SetParent(root.transform, false);
            var volume = node.AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile); return node;
        }

        public static void ApplySliceWetRoad(GameObject world)
        {
            if (SliceStage < 2) return;
            Folder(WeatherGenerated);
            var input = ReadWeatherInputs();
            var source = JsonUtility.FromJson<WeatherRouteInput>(File.ReadAllText(DataPath));
            var route = new DriveRoute(source.route);
            var samples = new List<RouteSample>();
            for (double s = 0; s < input.wetMask.toS; s += 2) samples.Add(route.PointAtDistance(s));
            samples.Add(route.PointAtDistance(input.wetMask.toS));
            var mask = MakeWetMask(input.wetMask, samples, source.neighborhood.culdesac);
            var positions = new List<Vector3>(); var indices = new List<int>();
            Material asphaltSource = null;
            currentWeatherEvidence = new WeatherEvidence {
                stage = SliceStage, fromS = input.wetMask.fromS, toS = input.wetMask.toS,
                filmLift = input.wetMask.filmLiftMetres, routeSha256 = HashFile(DataPath),
                inputSha256 = HashFile(WeatherInputs + "/weather-profiles.json"),
                scope = "Added thin film copies only upward existing asphalt triangles near the slice. Source meshes/transforms/materials/colliders remain unchanged. Coverage mask is zero past S175 and off its mapped road/cul-de-sac. No random scatter."
            };
            foreach (var renderer in world.GetComponentsInChildren<MeshRenderer>(false))
            {
                var materials = renderer.sharedMaterials;
                if (!materials.Any(material => material != null && material.name.StartsWith("drive.pbr.asphalt", StringComparison.Ordinal))) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var mesh = filter.sharedMesh; var vertices = mesh.vertices;
                bool used = false;
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    if (submesh >= materials.Length || materials[submesh] == null || !materials[submesh].name.StartsWith("drive.pbr.asphalt", StringComparison.Ordinal)) continue;
                    var triangles = mesh.GetTriangles(submesh);
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        currentWeatherEvidence.sourceTrianglesExamined++;
                        var a = renderer.transform.TransformPoint(vertices[triangles[i]]);
                        var b = renderer.transform.TransformPoint(vertices[triangles[i + 1]]);
                        var c = renderer.transform.TransformPoint(vertices[triangles[i + 2]]);
                        if (Mathf.Abs(a.y) > .08f || Mathf.Abs(b.y) > .08f || Mathf.Abs(c.y) > .08f ||
                            Vector3.Cross(b - a, c - a).normalized.y < .95f) continue;
                        var midpoint = (a + b + c) / 3;
                        NearestWeatherPoint(samples, midpoint.x, midpoint.z, out float nearestS, out float lateral, out float distance);
                        bool bulb = new Vector2(midpoint.x, midpoint.z).magnitude <= source.neighborhood.culdesac.radius + 2;
                        if (!bulb && (distance > 16 || nearestS >= 175 && distance > 8)) continue;
                        // Follow the real imported surface. A constant Y=.012
                        // put the first candidate below the .014 road ribbon.
                        a.y += input.wetMask.filmLiftMetres; b.y += input.wetMask.filmLiftMetres; c.y += input.wetMask.filmLiftMetres;
                        int first = positions.Count; positions.Add(a); positions.Add(b); positions.Add(c);
                        indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
                        asphaltSource = materials[submesh]; used = true;
                    }
                }
                if (used) currentWeatherEvidence.sourceRoadRenderers++;
            }
            if (indices.Count < 30 || asphaltSource == null) throw new InvalidDataException("No mapped asphalt top surfaces found for local wet film.");
            var film = new Mesh { name = "TownDrive.SliceWetFilm", indexFormat = IndexFormat.UInt32 };
            film.SetVertices(positions); film.SetTriangles(indices, 0);
            film.RecalculateNormals(); film.RecalculateBounds();
            var meshPath = WeatherGenerated + "/SliceWetFilm.asset";
            var persisted = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (persisted == null) { persisted = film; AssetDatabase.CreateAsset(persisted, meshPath); }
            else { EditorUtility.CopySerialized(film, persisted); Object.DestroyImmediate(film); EditorUtility.SetDirty(persisted); }
            var shader = Shader.Find("SpaceDragon/TownDrive/WetFilm") ?? throw new InvalidDataException("Owned wet film shader is missing.");
            var materialPath = WeatherGenerated + "/SliceWetFilm.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
            material.shader = shader;
            material.SetTexture("_BaseMap", asphaltSource.GetTexture("baseColorTexture"));
            material.SetTexture("_BumpMap", asphaltSource.GetTexture("normalTexture"));
            material.SetTexture("_WetMask", mask);
            material.SetColor("_BaseColor", new Color(.36f, .42f, .45f).linear);
            material.SetVector("_MaskWorld", new Vector4(input.wetMask.minimumX, input.wetMask.minimumZ,
                1 / (input.wetMask.maximumX - input.wetMask.minimumX), 1 / (input.wetMask.maximumZ - input.wetMask.minimumZ)));
            material.enableInstancing = true; EditorUtility.SetDirty(material);
            var node = new GameObject(WetRootName); node.transform.SetParent(world.transform, false);
            node.AddComponent<MeshFilter>().sharedMesh = persisted;
            var filmRenderer = node.AddComponent<MeshRenderer>(); filmRenderer.sharedMaterial = material;
            filmRenderer.shadowCastingMode = ShadowCastingMode.Off; filmRenderer.receiveShadows = true;
            currentWeatherEvidence.filmRenderers = 1; currentWeatherEvidence.filmTriangles = indices.Count / 3;
            currentWeatherEvidence.minimumFilmHeight = positions.Min(p => p.y);
            currentWeatherEvidence.maximumFilmHeight = positions.Max(p => p.y);
            Directory.CreateDirectory("Builds");
        }

        static Texture2D MakeWetMask(WeatherMaskInput input, List<RouteSample> samples, WeatherBulb bulb)
        {
            var texture = new Texture2D(input.width, input.height, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[input.width * input.height];
            for (int y = 0; y < input.height; y++) for (int x = 0; x < input.width; x++)
            {
                float wx = Mathf.Lerp(input.minimumX, input.maximumX, (x + .5f) / input.width);
                float wz = Mathf.Lerp(input.minimumZ, input.maximumZ, (y + .5f) / input.height);
                NearestWeatherPoint(samples, wx, wz, out float s, out float lateral, out float distance);
                float gutter = Mathf.Exp(-Mathf.Pow((Mathf.Abs(lateral) - 3.15f) / .33f, 2));
                float damp = .22f + .06f * Mathf.Sin(s * .19f + lateral * .47f) + .48f * gutter;
                foreach (var patch in input.patches)
                {
                    float ellipse = Mathf.Pow((s - patch.s) / patch.alongRadius, 2) + Mathf.Pow((lateral - patch.offset) / patch.acrossRadius, 2);
                    damp = Mathf.Max(damp, Mathf.Exp(-ellipse * 1.6f) * patch.strength);
                }
                float tire = Mathf.Exp(-Mathf.Pow((Mathf.Abs(lateral) - .98f) / .14f, 2)) + Mathf.Exp(-Mathf.Pow((Mathf.Abs(lateral) - 2.52f) / .14f, 2));
                damp = Mathf.Clamp01(damp - tire * .11f);
                float coverage = Mathf.Clamp01((3.53f - distance) / .2f);
                var end = samples[samples.Count - 1];
                float beyondEnd = (wx - (float)end.x) * (float)Math.Sin(end.yaw) + (wz - (float)end.z) * (float)Math.Cos(end.yaw);
                coverage *= Mathf.Clamp01(-beyondEnd / 2f);
                float bulbDistance = new Vector2(wx - bulb.x, wz - bulb.z).magnitude;
                if (bulbDistance < bulb.radius - .05f)
                {
                    coverage = Mathf.Max(coverage, Mathf.Clamp01((bulb.radius - .05f - bulbDistance) / .25f));
                    damp = Mathf.Max(damp, .28f + .24f * Mathf.Exp(-Mathf.Pow((bulbDistance - 9.8f) / .45f, 2)));
                }
                float smoothness = Mathf.Lerp(.52f, .96f, Mathf.SmoothStep(.1f, .85f, damp));
                pixels[y * input.width + x] = new Color(damp, smoothness, damp * damp, coverage);
            }
            texture.SetPixels32(pixels); texture.Apply();
            string path = WeatherGenerated + "/WetMask.png";
            File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false; importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void NearestWeatherPoint(List<RouteSample> samples, float x, float z, out float s, out float lateral, out float distance)
        {
            s = 0; lateral = 0; float best = float.PositiveInfinity;
            for (int i = 1; i < samples.Count; i++)
            {
                var a = samples[i - 1]; var b = samples[i];
                float dx = (float)(b.x - a.x), dz = (float)(b.z - a.z);
                float lengthSquared = dx * dx + dz * dz;
                float t = Mathf.Clamp01(((x - (float)a.x) * dx + (z - (float)a.z) * dz) / lengthSquared);
                float px = (float)a.x + dx * t, pz = (float)a.z + dz * t;
                float squared = (x - px) * (x - px) + (z - pz) * (z - pz);
                if (squared >= best) continue;
                best = squared; s = (float)(a.s + (b.s - a.s) * t);
                lateral = ((x - px) * dz - (z - pz) * dx) / Mathf.Sqrt(lengthSquared);
            }
            distance = Mathf.Sqrt(best);
        }
    }
}
