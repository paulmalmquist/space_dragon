using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using SpaceDragon.TownDrive.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor
{
    public static partial class TownDriveProject
    {
        public const string SliceInputs = Root + "/Art/v005";
        [Serializable] sealed class SliceRouteEnvelope { public DriveRouteData route; }
        public const string SlicePlanPath = SliceInputs + "/slice-plan.json";
        [Serializable] public sealed class TownDriveSlicePlan
        {
            public int version, stage;
            public float fromS, toS;
            public string scope, weatherProfile;
            public string[] spanFiles;
        }
        public static TownDriveSlicePlan LoadSlicePlan()
        {
            var plan = JsonUtility.FromJson<TownDriveSlicePlan>(File.ReadAllText(SlicePlanPath));
            if (plan == null || plan.version != 1 || plan.stage < 0 || plan.stage > 6 || plan.fromS != 0 || plan.toS != 175)
                throw new InvalidDataException("Town Drive slice must preserve the approved S0–175 boundary and named stage.");
            return plan;
        }
        public static int SliceStage => LoadSlicePlan().stage;
        public const string SliceArtFolder = Generated + "/SliceArt";
        public const string SliceArtReceipt = "Builds/town-drive-slice-art-receipt.json";
        [Serializable] public sealed class SliceSpan
        {
            public string id, reference, scope;
            public float fromS, toS, clearDistance;
            public SlicePlant[] plants;
            public SliceBackdrop[] backdrops;
            public SliceIsland[] islands;
        }
        [Serializable] public sealed class SlicePlant
        {
            public string id, kind;
            public float s, offset, along, height, width, depth, yaw, collisionRadius;
        }
        [Serializable] public sealed class SliceBackdrop
        {
            public string id, texture;
            public float s, offset, along, width, height, bottom, yaw;
        }
        [Serializable] public sealed class SliceChange
        { public string id, kind; public Vector3 position; public float s, distance; }
        [Serializable] public sealed class SliceEvidence
        {
            public string result = "Succeeded", scope, routeSha256, sourceManifestSha256;
            public int stage, canopyTrees, referencePlants, backdrops;
            public string[] hiddenSourcePlantIds, hiddenReferenceInstanceNames, spanHashes;
            public SliceChange[] placements;
        }
        public static SliceSpan[] LoadSliceSpans() => LoadSlicePlan().spanFiles.Select(file =>
        {
            var span = JsonUtility.FromJson<SliceSpan>(File.ReadAllText(SliceInputs + "/" + file));
            if (span.fromS < 0 || span.toS > 175 || span.fromS > span.toS || span.clearDistance > 45)
                throw new InvalidDataException("Slice span exceeds the approved neighborhood boundary.");
            return span;
        }).ToArray();
        public static Vector3 SlicePosition(DriveRoute route, float s, float offset, float along = 0)
        {
            var p = route.PointAtDistance(s);
            return new Vector3((float)p.x + Mathf.Cos((float)p.yaw) * offset + Mathf.Sin((float)p.yaw) * along, 0,
                (float)p.z - Mathf.Sin((float)p.yaw) * offset + Mathf.Cos((float)p.yaw) * along);
        }
        // Query only this outbound segment. The loop's return near the court must
        // not make a later-route root silently qualify as new slice dressing.
        public static Vector2 SliceNearest(DriveRoute route, Vector3 position)
        {
            float best = float.PositiveInfinity, bestS = 0;
            for (int i = 1; i < route.Data.samples.Length; i++)
            {
                var first = route.Data.samples[i - 1]; if (first.s >= 175) break;
                var last = route.Data.samples[i]; var clipped = route.PointAtDistance(Math.Min(175, last.s));
                var a = new Vector2((float)first.x, (float)first.z); var b = new Vector2((float)clipped.x, (float)clipped.z);
                var delta = b - a; if (delta.sqrMagnitude < .00001f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(new Vector2(position.x, position.z) - a, delta) / delta.sqrMagnitude);
                float distance = Vector2.Distance(new Vector2(position.x, position.z), a + delta * t);
                if (distance < best) { best = distance; bestS = Mathf.Lerp((float)first.s, (float)Math.Min(175, last.s), t); }
            }
            return new Vector2(bestS, best);
        }
        public static bool SliceOverridesPlant(DriveRoute route, Vector3 position, SliceSpan[] spans)
        {
            var near = SliceNearest(route, position);
            var end = route.PointAtDistance(175);
            // Flat-cap only the terminal projection. Applying this half-plane
            // globally would wrongly cut the earlier court/Green Island lots
            // because this street bends before S175.
            if (near.x >= 174.999f && (position.x - end.x) * Math.Sin(end.yaw) + (position.z - end.z) * Math.Cos(end.yaw) > .001) return false;
            return spans.Any(span => near.x >= span.fromS && near.x <= span.toS && near.y <= span.clearDistance);
        }
        static void ApplySliceEnclosure(GameObject world)
        {
            if (SliceStage < 3) return;
            Folder(SliceArtFolder); Folder(SliceArtFolder + "/Materials");
            var data = JsonUtility.FromJson<SliceRouteEnvelope>(File.ReadAllText(DataPath));
            var route = new DriveRoute(data.route); var spans = LoadSliceSpans();
            var source = LoadManifest(); var hiddenSource = new List<string>(); var hiddenReference = new List<string>();
            var report = new SliceEvidence { stage = SliceStage, routeSha256 = HashFile(DataPath), sourceManifestSha256 = HashFile(ManifestPath),
                scope = "SD-088 hand-authored S0–175 enclosure. Original roots and TRS retained inactive/EditorOnly; outside source plants untouched. Explicit per-span placements, no random scatter.",
                spanHashes = LoadSlicePlan().spanFiles.Select(file => file + ":" + HashFile(SliceInputs + "/" + file)).ToArray() };
            foreach (var plant in source.vegetationInstances)
            {
                if (!SliceOverridesPlant(route, plant.position, spans)) continue;
                var node = world.transform.Find("TownDrive.Vegetation/TownDrive.PlantPart." + plant.id);
                if (node == null) throw new InvalidDataException("Missing source plant for scoped rollback: " + plant.id);
                node.gameObject.SetActive(false); MarkReferenceRollbackEditorOnly(node.gameObject); hiddenSource.Add(plant.id);
            }
            var referenceReport = JsonUtility.FromJson<TownDriveReferenceEvidence>(File.ReadAllText(ReferenceArtReceipt));
            foreach (var plant in referenceReport.placements)
            {
                if (!SliceOverridesPlant(route, plant.position, spans)) continue;
                var node = world.transform.Find("TownDrive.ReferenceArt/" + plant.instanceName);
                node.gameObject.SetActive(false); MarkReferenceRollbackEditorOnly(node.gameObject); hiddenReference.Add(plant.instanceName);
            }
            var root = new GameObject("TownDrive.SliceArt.Enclosure"); root.transform.SetParent(world.transform, false);
            var input = LoadReferenceArtManifest(); var materials = new Dictionary<string, Material>();
            var models = input.models.ToDictionary(model => model.id, model => ImportReferenceModel(model, materials));
            var canopyAsset = source.assets.Single(asset => asset.id == "vegetation-canopy");
            var canopy = AssetDatabase.LoadAssetAtPath<GameObject>(ImportedPath(canopyAsset.path));
            var canopyParts = source.vegetationInstances.Where(plant => plant.assetId == "vegetation-canopy")
                .GroupBy(plant => plant.meshName).Select(group => group.First()).ToArray();
            var canopyBounds = LocalBounds(FindUnique(canopy, canopyParts[0].lods[0].meshName).gameObject, canopy.transform);
            foreach (var part in canopyParts.Skip(1)) canopyBounds.Encapsulate(LocalBounds(FindUnique(canopy, part.lods[0].meshName).gameObject, canopy.transform));
            var records = new List<SliceChange>();
            var canopyRoots = new List<GameObject>(); var plantRoots = new List<GameObject>(); var backdropRoots = new List<GameObject>();
            foreach (var span in spans)
            {
                var spanRoot = new GameObject(span.id); spanRoot.transform.SetParent(root.transform, false);
                foreach (var plant in span.plants ?? Array.Empty<SlicePlant>())
                {
                    if (plant.s < span.fromS || plant.s > span.toS || Mathf.Abs(plant.offset) > 55 || Mathf.Abs(plant.along) > 20)
                        throw new InvalidDataException("Explicit planting escaped its span: " + plant.id);
                    var position = SlicePosition(route, plant.s, plant.offset, plant.along);
                    if (plant.kind == "canopy")
                    {
                        // Reuse the licensed middle-distance canopy mesh for the
                        // large enclosure layer; no duplicated world-space meshes.
                        var node = new GameObject(plant.id); node.transform.SetParent(spanRoot.transform, false);
                        canopyRoots.Add(node);
                        foreach (var part in canopyParts)
                            CreateVegetationPart(new TownDriveVegetationInstance { id = plant.id + "." + part.meshName,
                                meshName = part.lods[0].meshName, position = position, rotationQuaternion = Quaternion.Euler(0, plant.yaw, 0),
                                scale = new Vector3(plant.width / canopyBounds.size.x, plant.height / canopyBounds.max.y, plant.depth / canopyBounds.size.z),
                                lods = new[] { new TownDrivePartLod { distance = 85, meshName = part.lods[1].meshName }, new TownDrivePartLod { distance = 230, meshName = "" } } }, canopy, node.transform);
                        report.canopyTrees++;
                    }
                    else
                    {
                        var model = models[plant.kind];
                        var node = new GameObject(plant.id); node.transform.SetParent(spanRoot.transform, false);
                        plantRoots.Add(node);
                        node.transform.localPosition = position; node.transform.localRotation = Quaternion.Euler(0, plant.yaw, 0);
                        node.transform.localScale = new Vector3(plant.width / model.data.sourceWidth, plant.height / model.data.sourceHeight, plant.depth / model.data.sourceDepth);
                        var lods = new List<Renderer[]>();
                        for (int level = 0; level < 2; level++)
                        {
                            var levelRoot = new GameObject("LOD" + level); levelRoot.transform.SetParent(node.transform, false);
                            var renderers = new List<Renderer>();
                            foreach (var part in model.levels[level])
                            {
                                var child = new GameObject(part.name); child.transform.SetParent(levelRoot.transform, false);
                                child.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                                var renderer = child.AddComponent<MeshRenderer>(); renderer.sharedMaterial = part.material;
                                renderer.shadowCastingMode = level == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                                renderers.Add(renderer);
                            }
                            lods.Add(renderers.ToArray());
                        }
                        ConfigureDistanceLods(node.AddComponent<LODGroup>(), lods, new List<float> { 65, 220 });
                        report.referencePlants++;
                    }
                    var near = SliceNearest(route, position);
                    records.Add(new SliceChange { id = plant.id, kind = plant.kind, position = position, s = near.x, distance = near.y });
                }
                foreach (var card in span.backdrops ?? Array.Empty<SliceBackdrop>())
                {
                    var position = SlicePosition(route, card.s, card.offset, card.along); position.y = card.bottom + card.height / 2;
                    string texturePath = SliceInputs + "/Enclosure/" + card.texture;
                    var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter ?? throw new FileNotFoundException(texturePath);
                    importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true; importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.alphaIsTransparency = true; importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Clamp;
                    importer.maxTextureSize = 1024; importer.textureCompression = TextureImporterCompression.Compressed; importer.SaveAndReimport();
                    string materialPath = SliceArtFolder + "/Materials/" + card.texture + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(material, materialPath); }
                    material.shader = Shader.Find("Universal Render Pipeline/Unlit");
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)); material.SetColor("_BaseColor", Color.white);
                    material.SetFloat("_AlphaClip", 1); material.SetFloat("_Cutoff", .42f); material.EnableKeyword("_ALPHATEST_ON");
                    material.SetFloat("_Cull", 0); material.renderQueue = 2450;
                    material.SetOverrideTag("RenderType", "TransparentCutout"); material.enableInstancing = true; EditorUtility.SetDirty(material);
                    var node = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(node.GetComponent<Collider>());
                    backdropRoots.Add(node);
                    node.name = card.id; node.transform.SetParent(spanRoot.transform, false); node.transform.localPosition = position;
                    node.transform.localRotation = Quaternion.Euler(0, card.yaw, 0); node.transform.localScale = new Vector3(card.width, card.height, 1);
                    var renderer = node.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off;
                    var near = SliceNearest(route, position); records.Add(new SliceChange { id = card.id, kind = "footage-tree-line", position = position, s = near.x, distance = near.y }); report.backdrops++;
                }
            }
            report.hiddenSourcePlantIds = hiddenSource.ToArray(); report.hiddenReferenceInstanceNames = hiddenReference.ToArray(); report.placements = records.ToArray();
            var islandRoots = BuildSliceIslands(world, root, route, spans);
            root.AddComponent<TownDriveSlicePresentation>().Configure(canopyRoots.ToArray(), backdropRoots.ToArray(), plantRoots.ToArray(), islandRoots);
            File.WriteAllText(SliceArtReceipt, JsonUtility.ToJson(report, true));
        }
    }
}
