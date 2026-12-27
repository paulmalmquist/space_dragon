using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor
{
    /// <summary>Brings in the asset workshop's street props, each only while assets/game/night-shift/street.json has it
    /// on. If one won't import, the game draws today's shape instead. It never stops a build.</summary>
    internal static class TownDriveStreetPropsImport
    {
        const string Game = "../../assets/game/night-shift";
        const string Stage = "Assets/SpaceDragon/Generated/StreetProps";
        const string Prefabs = Stage + "/Resources/StreetProps";

        // briefs.json says width, depth, height. Unity is Y-up.
        internal static readonly Dictionary<string, (string folder, Vector3 size)> Known =
            new Dictionary<string, (string, Vector3)>(StringComparer.Ordinal)
            {
                ["street.mailbox"] = ("mailbox", new Vector3(.31f, 1.5265f, .57f)),
                ["street.bin"] = ("bin", new Vector3(.65f, 1.0245f, .68f)),
                ["street.pole"] = ("pole", new Vector3(.48f, 7.507f, 1.375f)),
                ["street.fence"] = ("fence", new Vector3(3.172f, 1.5f, .172f)),
                ["garden.fence"] = ("pickets", new Vector3(2.35f, 5.34f, .23f))
            };

        [Serializable] sealed class Switches { public bool enabled = false; public Switch[] slots = null; }
        [Serializable] sealed class Switch { public string name = null; public int version = 0; }

        /// <summary>Call it while URP is selected. Returns the props that are in.</summary>
        public static string[] Prepare()
        {
            var ready = new List<string>();
            try
            {
                // A project that was built before must not keep a prop that has been switched off since.
                if (AssetDatabase.IsValidFolder(Prefabs)) AssetDatabase.DeleteAsset(Prefabs);
                if (!File.Exists(Game + "/street.json")) { Debug.Log("No street props here. Today's shapes stay."); return ready.ToArray(); }
                var list = JsonUtility.FromJson<Switches>(File.ReadAllText(Game + "/street.json"));
                if (list == null || !list.enabled || list.slots == null) return ready.ToArray();
                var on = list.slots.Where(slot => slot.version == 1 && Known.ContainsKey(slot.name)).Select(slot => slot.name).Distinct().ToArray();
                if (on.Length == 0) return ready.ToArray();
                Directory.CreateDirectory(Prefabs);
                foreach (string slot in on) Copy(Known[slot].folder);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach (string slot in on)
                {
                    try
                    {
                        Build(slot);
                        ready.Add(slot);
                    }
                    catch (Exception error) { Debug.LogWarning("Today's " + slot + " stays. " + error.Message); }
                }
                Debug.Log("Street props in: " + (ready.Count > 0 ? string.Join(", ", ready) : "none"));
            }
            catch (Exception error) { Debug.LogWarning("Today's street props stay. " + error.Message); }
            return ready.ToArray();
        }

        static string Models(string folder) => Stage + "/Models/" + folder;

        static void Copy(string folder)
        {
            Directory.CreateDirectory(Models(folder));
            foreach (string file in Directory.GetFiles(Game + "/v1/" + folder))
            {
                string name = Path.GetFileName(file);
                if (name.EndsWith(".gltf", StringComparison.Ordinal) || name.EndsWith(".bin", StringComparison.Ordinal) || name.EndsWith(".jpg", StringComparison.Ordinal))
                    File.WriteAllBytes(Models(folder) + "/" + name, File.ReadAllBytes(file));
            }
        }

        static void Build(string slot)
        {
            var (folder, size) = Known[slot];
            foreach (string finish in new[] { "color", "normal", "surface" }) Picture(Models(folder) + "/" + folder + "-" + finish + ".jpg", finish);
            var root = new GameObject(slot);
            try
            {
                var levels = new LOD[3];
                float[] thresholds = { .25f, .08f, 0f };
                for (int i = 0; i < levels.Length; i++) levels[i] = new LOD(thresholds[i], Level(root, folder, i, size));
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(levels);
                group.RecalculateBounds();
                if (PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + slot + ".prefab") == null) throw new IOException("Could not save its prefab.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Renderer[] Level(GameObject root, string folder, int level, Vector3 size)
        {
            string path = Models(folder) + "/lod" + level + ".gltf";
            TownDriveProject.ConfigureGltfImport(path, false);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            // The finisher bakes every transform into the vertices. Take only the meshes and their materials.
            foreach (var t in source.GetComponentsInChildren<Transform>(true))
                if (t.localPosition != Vector3.zero || t.localRotation != Quaternion.identity || t.localScale != Vector3.one)
                    throw new InvalidDataException("Level " + level + " has a moved part: " + t.name);
            var renderers = new List<Renderer>();
            Bounds bounds = default;
            foreach (var part in source.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                foreach (var material in part.sharedMaterials)
                    foreach (string texture in new[] { "baseColorTexture", "normalTexture", "metallicRoughnessTexture" })
                        if (material == null || !material.HasProperty(texture) || material.GetTexture(texture) == null)
                            throw new InvalidDataException("Level " + level + " lost its " + texture + ".");
                if (renderers.Count == 0) bounds = mesh.bounds;
                else bounds.Encapsulate(mesh.bounds);
                var child = new GameObject("LOD" + level + "." + renderers.Count);
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = part.sharedMaterials;
                renderers.Add(renderer);
            }
            if (renderers.Count == 0 || (bounds.size - size).magnitude > .005f || (bounds.center - Vector3.up * (.5f * size.y)).magnitude > .005f)
                throw new InvalidDataException("Level " + level + " isn't the size its brief says: " + bounds);
            return renderers.ToArray();
        }

        static void Picture(string path, string finish)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Missing picture.", path);
            var type = finish == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType == type && importer.sRGBTexture == (finish == "color") && importer.mipmapEnabled && importer.anisoLevel == 4) return;
            importer.textureType = type;
            importer.sRGBTexture = finish == "color";
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
    }
}
