using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SpaceDragon.Look.Editor
{
    public static class AdaptiveProbeBake
    {
        // The generators have already saved the scene without any probe data.
        // Save again only after the APV-only baker has written fresh SH and bricks.
        public static void Generate(Scene scene, Camera camera, GameObject world, IReadOnlyList<Bounds> areas,
            Func<GameObject, IDisposable> dressHouse = null)
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            bool house = dressHouse != null;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            GameObject root = null;
            var sun = RenderSettings.sun;
            var originalBakeType = sun.lightmapBakeType;
            var originalOutput = sun.bakingOutput;
            var originalSettings = Lightmapping.GetLightingSettingsForScene(scene);
            var originalData = Lightmapping.GetLightingDataAssetForScene(scene);
            var changes = new List<(MeshRenderer renderer, StaticEditorFlags flags, ReceiveGI mode)>();
            ProbeVolumePerSceneData Binding() => scene.GetRootGameObjects()
                .Select(go => go.GetComponent<ProbeVolumePerSceneData>()).SingleOrDefault(data => data != null);
            try
            {
                if (SceneManager.sceneCount != 1 || scene != SceneManager.GetActiveScene() ||
                    Lightmapping.isRunning || AdaptiveProbeVolumes.isRunning || Binding() != null)
                    throw new InvalidOperationException("Requires one generated scene and an idle light baker.");
                if (!SystemInfo.supportsComputeShaders || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    throw new InvalidOperationException("A graphics device with compute shaders is required. Omit -nographics.");

                // Batch setup has no Scene view. A tiny, explicit URP frame
                // initializes the probe system and its GPU resources.
                var target = RenderTexture.GetTemporary(64, 64, 24);
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                }
                finally { RenderTexture.ReleaseTemporary(target); }
                if (!ProbeReferenceVolume.instance.isInitialized)
                    throw new InvalidOperationException("URP did not initialize Adaptive Probe Volumes.");

                string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
                string stem = folder + "/" + scene.name + "Probes";
                root = new GameObject("Photoreal.AdaptiveProbes");
                var set = PrepareSet(scene, stem, house);
                sun.lightmapBakeType = LightmapBakeType.Mixed;
                foreach (var bounds in areas)
                {
                    var volume = new GameObject("Local volume").AddComponent<ProbeVolume>();
                    volume.transform.SetParent(root.transform, false);
                    volume.transform.position = bounds.center;
                    volume.mode = ProbeVolume.Mode.Local;
                    volume.size = bounds.size;
                }

                int contributors;
                // The original room contains benchmark proxies and player collision.
                // Only the dressed copy receives ContributeGI during a house bake.
                var geometry = house ? Object.Instantiate(world) : world;
                try
                {
                    using var dressing = dressHouse?.Invoke(geometry);
                    contributors = MarkContributors(geometry, house, changes);
                    if (contributors == 0) throw new InvalidDataException("No eligible GI contributors.");
                    Debug.Log($"SPACE_DRAGON_APV starting {scene.name} volumes={areas.Count} contributors={contributors}");
                    var started = DateTime.UtcNow;
                    Bake(timer, house ? 120 : 180);
                    var binding = Binding();
                    if (binding == null || binding.bakingSet != set || !set.HasBakedData())
                        throw new InvalidDataException("No completed APV binding for the generated scene.");
                    foreach (string suffix in new[] { "-Default.CellData.bytes", ".CellBricksData.bytes", ".CellSharedData.bytes" })
                    {
                        var file = new FileInfo(stem + suffix);
                        if (!file.Exists || file.Length == 0 || file.LastWriteTimeUtc < started)
                            throw new InvalidDataException("Missing, empty or stale APV output: " + file.Name);
                    }
                }
                finally { if (house) Object.DestroyImmediate(geometry); }
                if (house)
                {
                    // Core 17.6 records all scene lights in the Lighting Data Asset.
                    // Drop temporary bulb references after the indirect bake.
                    var lighting = Lightmapping.GetLightingDataAssetForScene(scene);
                    if (lighting != null && lighting != originalData)
                    {
                        lighting.SetLights(scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Light>()).ToArray());
                        EditorUtility.SetDirty(lighting);
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save the baked scene.");
                Debug.Log($"SPACE_DRAGON_APV baked {scene.name} seconds={timer.Elapsed.TotalSeconds:F1} " +
                          $"volumes={areas.Count} contributors={contributors} set={stem}.asset");
            }
            catch (Exception ex)
            {
                if (root != null)
                {
                    if (AdaptiveProbeVolumes.isRunning)
                        throw new InvalidOperationException("Cannot resume building while the generated scene is still baking.", ex);
                    Object.DestroyImmediate(root);
                    var binding = Binding();
                    if (binding != null) Object.DestroyImmediate(binding.gameObject);
                    sun.lightmapBakeType = originalBakeType;
                    sun.bakingOutput = originalOutput;
                    Lightmapping.SetLightingSettingsForScene(scene, originalSettings);
                    Lightmapping.SetLightingDataAssetForScene(scene, originalData);
                    foreach (var change in changes)
                    {
                        if (change.renderer == null) continue;
                        change.renderer.receiveGI = change.mode;
                        GameObjectUtility.SetStaticEditorFlags(change.renderer.gameObject, change.flags);
                    }
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot restore pre-bake scene.", ex);
                }
                var settings = new SerializedObject(pipeline);
                PhotorealLook.Setting(settings, "m_LightProbeSystem").intValue = (int)LightProbeSystem.LegacyLightProbes;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
                Debug.LogWarning($"SPACE_DRAGON_APV unavailable {scene.name} using legacy probes. " + ex.GetBaseException().Message);
            }
        }

        static ProbeVolumeBakingSet PrepareSet(Scene scene, string stem, bool house)
        {
            var set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(stem + ".asset");
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
                AssetDatabase.CreateAsset(set, stem + ".asset");
            }
            string guid = AssetDatabase.AssetPathToGUID(scene.path);
            if (set.sceneGUIDs.Any(id => id != guid) || (!set.sceneGUIDs.Contains(guid) && !set.TryAddScene(guid)))
                throw new InvalidDataException("Refusing to change a shared or unrelated probe set.");
            set.minDistanceBetweenProbes = house ? .75f : 8;
            set.simplificationLevels = 2;
            set.minRendererVolumeSize = 0;
            set.probeOffset = new Vector3(0, -1.5f, 0);
            EditorUtility.SetDirty(set);
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(stem + ".lighting");
            if (lighting == null)
            {
                lighting = new LightingSettings();
                AssetDatabase.CreateAsset(lighting, stem + ".lighting");
            }
            lighting.bakedGI = true;
            lighting.mixedBakeMode = MixedLightingMode.IndirectOnly;
            lighting.lightProbeSampleCountMultiplier = 1;
            lighting.directSampleCount = 16;
            lighting.indirectSampleCount = lighting.environmentSampleCount = house ? 64 : 32;
            lighting.maxBounces = 2;
            EditorUtility.SetDirty(lighting);
            Lightmapping.SetLightingSettingsForScene(scene, lighting);
            return set;
        }

        static int MarkContributors(GameObject world, bool house,
            List<(MeshRenderer renderer, StaticEditorFlags flags, ReceiveGI mode)> changes)
        {
            int count = 0;
            foreach (var renderer in world.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled || renderer.sharedMaterial == null || renderer.sharedMaterial.renderQueue > 2500 ||
                    !renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null ||
                    filter.sharedMesh.subMeshCount == 0 || filter.sharedMesh.GetTopology(0) != MeshTopology.Triangles) continue;
                if (!house)
                {
                    // Street structure and road surfaces only. Never include a
                    // vehicle, runtime population or a dense tree canopy.
                    var group = renderer.transform;
                    while (group.parent != world.transform && group.parent != null) group = group.parent;
                    if (!group.name.StartsWith("TownDrive.Asset.", StringComparison.Ordinal) ||
                        renderer.bounds.size.sqrMagnitude < 9) continue;
                }
                var go = renderer.gameObject;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                if (!house) changes.Add((renderer, flags, renderer.receiveGI));
                GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.ContributeGI);
                renderer.receiveGI = ReceiveGI.LightProbes;
                count++;
            }
            return count;
        }

        static void Bake(System.Diagnostics.Stopwatch timer, int limitSeconds)
        {
            // The pinned Core 17.6 baker advances on EditorApplication.update.
            // -executeMethod -quit never reaches that loop. Pump only its own
            // callback on the main thread and cancel only the job we started.
            var tick = typeof(AdaptiveProbeVolumes).GetMethod("AsyncBakeCallback", BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new MissingMethodException("Core APV batch callback changed.");
            if (!AdaptiveProbeVolumes.BakeAsync())
                throw new InvalidOperationException("APV-only baker declined the scene.");
            try
            {
                while (AdaptiveProbeVolumes.isRunning)
                {
                    if (timer.Elapsed.TotalSeconds >= limitSeconds) throw new TimeoutException("Probe bake time limit reached.");
                    tick.Invoke(null, null);
                    if (AdaptiveProbeVolumes.isRunning) Thread.Sleep(5);
                }
            }
            finally
            {
                if (AdaptiveProbeVolumes.isRunning && !AdaptiveProbeVolumes.Cancel())
                    throw new InvalidOperationException("Unity failed to cancel the probe bake.");
            }
        }
    }
}
