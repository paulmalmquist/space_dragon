using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using SpaceDragon.FirstContact;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.NightShift.Editor
{
    /// <summary>Runs inside the scene generator's URP scope. glTFast handles the
    /// handedness, UVs, tangents and packed channels. Only static derivatives ship.</summary>
    public static class NightShiftBuilder
    {
        public const string Output = "Assets/SpaceDragon/Generated/NightShift";
        private const ImportAssetOptions Import = ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate;

        [Serializable] private sealed class Card { public string slot; public int version; public Level[] levels; }
        [Serializable] private sealed class Level { public int triangles; }
        [Serializable] private sealed class Resource { public string uri; }
        [Serializable] private sealed class Document { public Resource[] buffers, images; public Surface[] materials; }
        [Serializable] private sealed class Surface { public string name; public float[] emissiveFactor; public Extensions extensions; }
        [Serializable] private sealed class Extensions
        {
            public Coat KHR_materials_clearcoat;
            public Glow KHR_materials_emissive_strength;
        }
        [Serializable] private sealed class Coat { public float clearcoatFactor, clearcoatRoughnessFactor; }
        [Serializable] private sealed class Glow { public float emissiveStrength; }

        public static bool Attach(GameObject owner, string prefix)
        {
            string mode = Environment.GetEnvironmentVariable("SD_NIGHT_MODELS");
            if (!string.IsNullOrEmpty(mode) && mode != "1") return false;
            try
            {
                string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../assets/game/night-shift"));
                var names = new List<string>();
                string json = NightShiftReview.ForScene(File.ReadAllText(Path.Combine(root, "slots.json")), prefix, names, mode == "1");
                if (json == null) throw new InvalidDataException("Invalid night shift manifest");
                var prefabs = new List<GameObject>();
                foreach (string name in names)
                {
                    try
                    {
                        string id = name == "traffic.suv" ? "traffic" : name.Substring(prefix.Length);
                        var prefab = Prepare(Path.Combine(root, "v1", id), name, id, json);
                        prefabs.Add(prefab);
                        Debug.Log("SPACE_DRAGON_MODEL_READY " + prefab.name);
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning("SPACE_DRAGON_MODEL_FALLBACK " + name + " " + error);
                    }
                }
                if (prefabs.Count == 0) return false;
                owner.AddComponent<NightShiftModels>().Configure(json, prefabs.ToArray());
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("SPACE_DRAGON_MODEL_FALLBACK " + prefix + " " + error);
                return false;
            }
        }

        private static GameObject Prepare(string source, string slot, string id, string json)
        {
            string cardText = File.ReadAllText(Path.Combine(source, "license.json"));
            var card = JsonUtility.FromJson<Card>(cardText);
            if (card?.slot != slot || card.version != 1 || card.levels?.Length != 3)
                throw new InvalidDataException("Wrong slot, version or LOD count");

            string folder = Output + "/" + id;
            EnsureFolder(folder);
            var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            byte[] Verified(string file)
            {
                if (!Regex.IsMatch(file, @"\A[a-zA-Z0-9_-]+\.(bin|gltf|jpg)\z"))
                    throw new InvalidDataException("Expected a local export filename");
                if (files.TryGetValue(file, out var data)) return data;
                data = File.ReadAllBytes(Path.Combine(source, file));
                using var hash = SHA256.Create();
                string digest = BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
                if (!Regex.IsMatch(cardText, "\"" + Regex.Escape(file) + "\"\\s*:\\s*\"" + digest + "\""))
                    throw new InvalidDataException("Changed or incomplete export " + file);
                files.Add(file, data);
                return data;
            }

            var docs = new Document[3];
            for (int i = 0; i < 3; i++)
            {
                string stem = "lod" + i;
                docs[i] = JsonUtility.FromJson<Document>(System.Text.Encoding.UTF8.GetString(Verified(stem + ".gltf")));
                if (docs[i].buffers?.Length != 1 || docs[i].buffers[0].uri != stem + ".bin")
                    throw new InvalidDataException("Unexpected buffer");
                Verified(stem + ".bin");
                foreach (var image in docs[i].images ?? Array.Empty<Resource>())
                {
                    if (!image.uri.EndsWith(".jpg", StringComparison.Ordinal)) throw new InvalidDataException("Unexpected map");
                    Verified(image.uri);
                }
            }

            // Import maps before the .gltf, so glTFast resolves the final texture types.
            foreach (var pair in files.Where(f => !f.Key.EndsWith(".gltf", StringComparison.Ordinal)))
            {
                string path = folder + "/" + pair.Key;
                File.WriteAllBytes(path, pair.Value);
                AssetDatabase.ImportAsset(path, Import);
                if (!pair.Key.EndsWith(".jpg", StringComparison.Ordinal)) continue;
                var texture = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = pair.Key.EndsWith("normal.jpg", StringComparison.Ordinal);
                texture.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                texture.sRGBTexture = !normal && !pair.Key.EndsWith("surface.jpg", StringComparison.Ordinal);
                texture.mipmapEnabled = true;
                texture.maxTextureSize = 2048;
                texture.SaveAndReimport();
            }

            var root = new GameObject(slot + ".v1");
            try
            {
                var surfaces = new Dictionary<string, Material>(StringComparer.Ordinal);
                var group = root.AddComponent<LODGroup>();
                var levels = new LOD[3];
                for (int i = 0; i < 3; i++)
                {
                    string file = "lod" + i + ".gltf";
                    string path = folder + "/" + file;
                    File.WriteAllBytes(path, files[file]);
                    AssetDatabase.ImportAsset(path, Import);
                    var sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (sourceModel == null) throw new InvalidDataException("glTFast could not import " + path);
                    var renderers = Bake(sourceModel, root.transform, surfaces, docs[i], folder, id, i);
                    int triangles = renderers.Sum(r => (int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3);
                    if (triangles != card.levels[i].triangles)
                        throw new InvalidDataException("Triangle count changed on import " + path);
                    levels[i] = new LOD(i == 0 ? .28f : i == 1 ? .095f : 0, renderers);
                }
                group.SetLODs(levels);
                group.RecalculateBounds();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + root.name + ".prefab");
                VerifySwap(prefab, slot, json);
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(slash + 1))))
                throw new IOException("Cannot create model directory " + path);
        }

        private static Renderer[] Bake(GameObject source, Transform root, Dictionary<string, Material> materials,
            Document doc, string folder, string id, int level)
        {
            var output = new List<Renderer>();
            var pieces = source.GetComponentsInChildren<MeshRenderer>(true);
            if (pieces.Length == 0 || pieces.Any(r => r.sharedMaterials.Length != r.GetComponent<MeshFilter>().sharedMesh.subMeshCount))
                throw new InvalidDataException("Incorrect number of material slots");

            // The SUV greenhouse alone has several submeshes, including trim and glass.
            var sections = pieces.SelectMany(r => r.sharedMaterials.Select((material, index) =>
                (renderer: r, material, index)));
            foreach (var parts in sections.GroupBy(part => part.material.name))
            {
                var definition = doc.materials.Single(m => m.name == parts.Key);
                if (!materials.TryGetValue(parts.Key, out var material))
                {
                    material = PrepareSurface(parts.First().material, definition, folder, id);
                    materials.Add(parts.Key, material);
                }

                // Merge by material and LOD only. Lamps remain standalone, switchable
                // renderers. All meshes in these exports already share the floor pivot.
                string key = "LOD" + level + "." + parts.Key;
                var inputs = parts.Select(part => new CombineInstance
                {
                    mesh = part.renderer.GetComponent<MeshFilter>().sharedMesh,
                    subMeshIndex = part.index,
                    transform = source.transform.worldToLocalMatrix * part.renderer.transform.localToWorldMatrix
                }).ToArray();
                var combined = new Mesh { name = key };
                combined.CombineMeshes(inputs, true, true);
                combined.RecalculateBounds();
                if (material.HasProperty("normalTexture") && material.GetTexture("normalTexture") != null &&
                    !combined.HasVertexAttribute(VertexAttribute.Tangent)) combined.RecalculateTangents();
                string path = folder + "/" + key + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { mesh = combined; AssetDatabase.CreateAsset(mesh, path); }
                else
                {
                    EditorUtility.CopySerialized(combined, mesh);
                    Object.DestroyImmediate(combined);
                    EditorUtility.SetDirty(mesh);
                }
                var child = new GameObject(key);
                child.transform.SetParent(root, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                output.Add(renderer);
            }
            if (output.Count != doc.materials.Length)
                throw new InvalidDataException("Missing surface role");
            if (id == "traffic" || id == "sedan" || id == "van")
                foreach (string role in new[] { "paint", "alloy", "brake" })
                    if (!materials.ContainsKey("drive.traffic." + role)) throw new InvalidDataException("Lost " + role);
            return output.ToArray();
        }

        private static Material PrepareSurface(Material imported, Surface surface, string folder, string id)
        {
            var shader = imported.shader;
            var pipeline = new ShaderTagId("RenderPipeline");
            if (shader == null || !Enumerable.Range(0, shader.subshaderCount)
                .Any(index => shader.FindSubshaderTagValue(index, pipeline).name == "UniversalPipeline"))
                throw new InvalidDataException("Expected a URP shader for " + surface.name);
            var coat = surface.extensions?.KHR_materials_clearcoat;
            if (coat != null && coat.clearcoatFactor > 0 && (!imported.HasProperty("clearcoatFactor") ||
                !imported.HasProperty("clearcoatRoughnessFactor") ||
                Mathf.Abs(imported.GetFloat("clearcoatFactor") - coat.clearcoatFactor) > .001f ||
                Mathf.Abs(imported.GetFloat("clearcoatRoughnessFactor") - coat.clearcoatRoughnessFactor) > .001f))
                throw new InvalidDataException("Clearcoat mismatch on " + surface.name);
            bool atlas = id == "sedan" || id == "van" || surface.name == "fighter.gold";
            if (atlas || surface.name == "bake")
            {
                foreach (var map in new[] { "baseColorTexture", "normalTexture", "metallicRoughnessTexture" })
                {
                    if (!atlas && map == "metallicRoughnessTexture") continue;
                    if (!imported.HasProperty(map) || imported.GetTexture(map) == null)
                        throw new InvalidDataException("Missing " + map + " on " + surface.name);
                }
                if (!imported.HasProperty("normalTexture_scale") || Mathf.Abs(imported.GetFloat("normalTexture_scale") - 1) > .001f)
                    throw new InvalidDataException("Normal scale mismatch on " + surface.name);
            }

            string path = folder + "/" + surface.name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(imported); AssetDatabase.CreateAsset(material, path); }
            EditorUtility.CopySerialized(imported, material);
            material.name = surface.name;
            // glTFast 6.20 omits KHR_materials_emissive_strength. Always start from
            // unscaled source factors, including on a second run of the generator.
            float strength = surface.extensions?.KHR_materials_emissive_strength?.emissiveStrength ?? 0;
            if (strength > 0)
            {
                var rgb = surface.emissiveFactor;
                if (rgb?.Length != 3 || !material.HasProperty("emissiveFactor"))
                    throw new InvalidDataException("Missing emissive channel on " + surface.name);
                material.SetColor("emissiveFactor", new Color(rgb[0] * strength, rgb[1] * strength, rgb[2] * strength));
                material.EnableKeyword("_EMISSIVE");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        // Exercise the actual player gate before serializing the resolver. A missing,
        // damaged, misaligned or scripted prefab never enters the scene's inventory.
        private static void VerifySwap(GameObject prefab, string slot, string json)
        {
            var anchor = new GameObject(slot);
            try
            {
                var original = new GameObject(slot + ".v0");
                original.transform.SetParent(anchor.transform, false);
                var renderer = original.AddComponent<MeshRenderer>();
                NightShiftSlots.Swap swap = null;
                if (prefab == null || prefab.name != slot + ".v1" ||
                    !NightShiftSlots.TryApply(json, slot, anchor.transform, new[] { renderer },
                        (name, version) => name == slot && version == 1 ? prefab : null, ref swap) || renderer.enabled)
                    throw new InvalidDataException("Prefab rejected by NightShiftSlots for " + slot);
                swap.Restore();
                if (!renderer.enabled) throw new InvalidDataException("Restore failed for " + slot);
            }
            finally { Object.DestroyImmediate(anchor); }
        }
    }
}
