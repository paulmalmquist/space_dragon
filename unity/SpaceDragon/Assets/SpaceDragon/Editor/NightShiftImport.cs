using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace SpaceDragon.Editor
{
    // Call after scene setup selects URP. Only hash-verified static geometry and
    // textures enter Assets. The checked-in manifest leaves every slot disabled.
    public static class NightShiftImport
    {
        const string Generated = "Assets/SpaceDragon/Generated/NightShiftStage";
        const string ResourcesPath = Generated + "/Resources/NightShift";
        const string Manifest = ResourcesPath + "/slots.json";
        static readonly string[] Names = { "home.sofa", "home.tv", "home.desk", "home.shelves",
            "traffic.suv", "dogfight.fighter", "traffic.sedan", "traffic.van" };

        [Serializable] sealed class Inventory { public string manifest = null; public Model[] models = null; }
        [Serializable] sealed class Model { public string slot = null, folder = null, sha256 = null; }

        public static void Prepare()
        {
            // Never let a warmed-up build pick a stale prefab when staging fails.
            Remove(Manifest);
            foreach (string slot in Names) Remove(PrefabPath(slot));
            string source = Directory.Exists("NightShiftStage") ? "NightShiftStage" : "../..";
            string game = source + "/assets/game/night-shift";
            var staged = new List<Model>();
            try
            {
                string inventory = source + "/tools/night_shift/unity-v1.json";
                if (!File.Exists(inventory)) { Debug.Log("No night shift staging. Keeping version 0."); return; }
                var pins = JsonUtility.FromJson<Inventory>(File.ReadAllText(inventory));
                var manifest = File.ReadAllBytes(game + "/slots.json");
                if (Hash(manifest) != pins.manifest || !pins.models.Select(m => m.slot).SequenceEqual(Names))
                    throw new InvalidDataException("Unexpected night shift manifest or model list.");

                Directory.CreateDirectory(ResourcesPath + "/v1");
                foreach (var model in pins.models)
                {
                    try
                    {
                        Stage(game, model);
                        staged.Add(model);
                    }
                    catch (Exception error) { Fallback(model, error); }
                }
                if (staged.Count == 0) return;
                File.WriteAllBytes(Manifest, manifest);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            catch (Exception error)
            {
                Remove(Manifest);
                Debug.LogWarning("Night shift kept all originals. " + error.Message);
                return;
            }
            foreach (var model in staged)
            {
                try { Pictures(model); Assemble(model); }
                catch (Exception error) { Remove(PrefabPath(model.slot)); Fallback(model, error); }
            }
        }

        static string PrefabPath(string slot) => ResourcesPath + "/v1/" + slot + ".prefab";
        static string ModelPath(Model model) => Generated + "/Models/" + model.folder;
        static void Fallback(Model model, Exception error) =>
            Debug.LogWarning("Night shift kept " + model.slot + " at version 0. " + error.Message);

        static void Remove(string path)
        {
            if (File.Exists(path) && !AssetDatabase.DeleteAsset(path))
                throw new IOException("Could not clear a stale generated night shift resource: " + path);
        }

        static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        static void Stage(string game, Model model)
        {
            if (!Regex.IsMatch(model.folder, "^[a-z]+$")) throw new InvalidDataException("Invalid model folder.");
            string folder = game + "/v1/" + model.folder;
            var input = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var file in Directory.GetFiles(folder))
            {
                string name = Path.GetFileName(file);
                if (!Regex.IsMatch(name, @"^(license\.json|lod[012]\.(bin|gltf)|[a-z-]+\.jpg)$") ||
                    (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Unexpected model dependency.");
                input.Add(name, File.ReadAllBytes(file));
            }
            string record = string.Concat(input.Select(pair => pair.Key + ":" + Hash(pair.Value) + "\n"));
            if (Hash(Encoding.UTF8.GetBytes(record)) != model.sha256)
                throw new InvalidDataException("Model bytes differ from the pinned export.");
            Directory.CreateDirectory(ModelPath(model));
            foreach (var pair in input)
                if (pair.Key != "license.json") File.WriteAllBytes(ModelPath(model) + "/" + pair.Key, pair.Value);
        }

        // Unity imports the pictures beside a glTF model by itself, and takes every one for a color. A bump map read
        // that way tilts every surface, and a surface map comes out too smooth or too shiny.
        static void Pictures(Model model)
        {
            foreach (string file in Directory.GetFiles(ModelPath(model), "*.jpg"))
            {
                string name = Path.GetFileNameWithoutExtension(file), path = ModelPath(model) + "/" + name + ".jpg";
                bool bumps = name == "normal" || name.EndsWith("-normal", StringComparison.Ordinal);
                bool color = !bumps && !name.EndsWith("-surface", StringComparison.Ordinal);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new FileNotFoundException("Missing picture.", path);
                var type = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType == type && importer.sRGBTexture == color) continue;
                importer.textureType = type;
                importer.sRGBTexture = color;
                importer.SaveAndReimport();
            }
        }

        static void Assemble(Model model)
        {
            var root = new GameObject(model.slot);
            try
            {
                var levels = new LOD[3];
                float[] thresholds = { .25f, .08f, 0f };
                for (int i = 0; i < levels.Length; ++i)
                {
                    string path = ModelPath(model) + "/lod" + i + ".gltf";
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (source == null) throw new InvalidDataException("glTFast did not import LOD " + i);
                    // Copy only mesh references and shared materials. Do not
                    // transfer importer scripts, nested prefabs or colliders.
                    foreach (var t in source.GetComponentsInChildren<Transform>(true))
                        if (t.localPosition != Vector3.zero || t.localRotation != Quaternion.identity || t.localScale != Vector3.one)
                            throw new InvalidDataException("Expected baked model transforms.");
                    var renderers = new List<Renderer>();
                    foreach (var part in source.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var child = new GameObject("LOD" + i + "." + renderers.Count);
                        child.transform.SetParent(root.transform, false);
                        child.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                        var renderer = child.AddComponent<MeshRenderer>();
                        renderer.sharedMaterials = part.sharedMaterials;
                        renderers.Add(renderer);
                    }
                    if (renderers.Count == 0) throw new InvalidDataException("Empty model tier.");
                    if (model.slot.StartsWith("traffic.", StringComparison.Ordinal)) CheckFleet(renderers);
                    levels[i] = new LOD(thresholds[i], renderers.ToArray());
                }
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(levels);
                group.RecalculateBounds();
                ContactWebMaterials.Bind(root, ModelPath(model));
                if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(model.slot)) == null)
                    throw new InvalidDataException("Could not save model prefab.");
                Debug.Log("Night shift staged " + model.slot + " v1 (three levels, disabled).");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void CheckFleet(List<Renderer> renderers)
        {
            var expected = new HashSet<string> { "drive.traffic.paint", "drive.traffic.alloy",
                "drive.traffic.tail", "drive.traffic.rubber", "drive.traffic.brake" };
            foreach (var renderer in renderers)
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material.name == "drive.traffic.brake" && renderer.sharedMaterials.Length != 1)
                        throw new InvalidDataException("Traffic brakes need their own renderer.");
                    expected.Remove(material.name);
                }
            if (expected.Count > 0) throw new InvalidDataException("Missing traffic finish or brake channel.");
        }
    }
}
