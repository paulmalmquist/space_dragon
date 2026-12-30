using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    // Cosmetic layer for the metre-projected grass. Do not change shared
    // textures or the mesh used to locate the verge, walkway and front door.
    internal sealed partial class TownDriveLawn : IDisposable
    {
        readonly List<Object> owned = new List<Object>();
        readonly Dictionary<MeshRenderer, Material[]> restore = new Dictionary<MeshRenderer, Material[]>();
        readonly Dictionary<string, Material> lawns = new Dictionary<string, Material>();
        Texture2D turf, normal;
        Material detail, contact;
        int triangles, cells;
        float scale;

        T Keep<T>(T value) where T : Object { owned.Add(value); return value; }

        public static TownDriveLawn Open(Transform host, Transform map, DriveRoute route)
        {
            if (!host || route == null || Array.IndexOf(Environment.GetCommandLineArgs(), "-oldLawn") >= 0) return null;
            var layer = new TownDriveLawn();
            try
            {
                layer.Install(host, map, route);
                return layer;
            }
            catch (Exception e)
            {
                layer.Dispose();
                Debug.LogWarning("Town Drive retained original grass. " + e);
                return null;
            }
        }

        static Stream OpenMaps()
        {
            var data = Resources.Load<TextAsset>("TownDriveTurf");
            if (data) return new MemoryStream(data.bytes, false);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // The incremental Windows player predates this Resources asset.
            string file = Path.Combine(Application.streamingAssetsPath, "TownDriveLocal", "turf.bytes");
            if (File.Exists(file)) return File.OpenRead(file);
#endif
            return null;
        }

        Texture2D Map(BinaryReader input, int expected, bool linear)
        {
            int length = input.ReadInt32();
            if (length < 4 || length > 8*1024*1024 || length > input.BaseStream.Length-input.BaseStream.Position)
                throw new InvalidDataException("Invalid turf map length");
            var texture = Keep(new Texture2D(2, 2, TextureFormat.RGB24, true, linear) {
                name = linear ? "Town Drive · turf relief" : "Town Drive · turf",
                filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 5
            });
            if (!texture.LoadImage(input.ReadBytes(length),true) ||
                texture.width != expected || texture.height != expected || texture.mipmapCount < 2)
                throw new InvalidDataException("Invalid turf map");
            return texture;
        }

        void Install(Transform host, Transform map, DriveRoute route)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit || !lit.isSupported) return;
            using (var stream = OpenMaps())
            {
                if (stream == null) return;
                using var reader = new BinaryReader(stream);
                if (reader.ReadUInt32() != 0x31544453 || reader.ReadSingle() != 12f)
                    throw new InvalidDataException("Unexpected turf format");
                // Reuse the world projection from SurfaceTileMetres and MappedScan.
                scale = 2.51f / 12f;
                turf = Map(reader,3072,false);
                normal = Map(reader,1536,true);
                if (stream.Position != stream.Length) throw new InvalidDataException("Trailing turf data");
            }

            var renderers = new List<MeshRenderer>();
            var slots = new List<Material>();
            foreach (var root in host.gameObject.scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, renderers);
                foreach (var renderer in renderers)
                {
                    renderer.GetSharedMaterials(slots);
                    bool changed = false;
                    for (int i = 0; i < slots.Count; i++)
                    {
                        var source = slots[i];
                        if (!source || !IsTurf(source.name)) continue;
                        slots[i] = Surface(source.name,lit);
                        changed = true;
                    }
                    if (!changed) continue;
                    restore.Add(renderer, renderer.sharedMaterials);
                    renderer.sharedMaterials = slots.ToArray();
                }
            }
            if (restore.Count == 0) return;
            var grass = Resources.Load<Shader>("TownDriveVerge");
            var shade = Resources.Load<Shader>("TownDriveLightPass");
            if (grass && grass.isSupported)
            {
                detail = Keep(new Material(grass) { name = "Town Drive · lawn tips" });
                if (shade && shade.isSupported)
                    contact = Keep(new Material(shade) { name = "Town Drive · planting contacts" });
                var kit = Object.FindAnyObjectByType<TownDriveHouseKit>();
                var lots = kit && kit.lotHouses && kit.gameObject.scene == host.gameObject.scene
                    ? kit.lotHouses.transform : null;
                Grade(host,lots,route.Data.id == "town-drive-v1");
                Plant(host, lots, map, route);
            }
            Debug.Log($"Town Drive | Lawn {restore.Count} renderers, {lawns.Count} turf materials, " +
                $"{cells} detail cells, {triangles} detail triangles, {turf.mipmapCount} turf mips");
        }

        static bool IsTurf(string name) => name == "drive.pbr.terrain-grass.surface-art" ||
            name == "drive.pbr.grass.surface-art" || name == "drive.pbr.median-grass.surface-art";

        Material Surface(string source, Shader lit)
        {
            if (lawns.TryGetValue(source, out var result)) return result;
            result = Keep(new Material(lit) { name = source + ".lawn", enableInstancing = true });
            bool median = source == "drive.pbr.median-grass.surface-art";
            result.SetTexture("_BaseMap", turf);
            result.SetTexture("_BumpMap", normal);
            result.SetFloat("_Smoothness", .14f);
            result.SetFloat("_BumpScale", .61f);
            result.EnableKeyword("_NORMALMAP");
            // Project the same field across the soil and the sloping fronts.
            // Only the strip beyond the public walk gets drier, warmer tips.
            result.SetTextureScale("_BaseMap", Vector2.one * scale * (median ? 1.18f : 1));
            result.SetTextureOffset("_BaseMap", median ? new Vector2(.16f,.42f) : Vector2.zero);
            result.SetColor("_BaseColor", median ? new Color(.98f,.94f,.86f) : new Color(.955f,.955f,.93f));
            lawns.Add(source, result);
            return result;
        }

        public void Dispose()
        {
            foreach (var pair in restore)
                if (pair.Key) pair.Key.sharedMaterials = pair.Value;
            restore.Clear();
            foreach (var pair in originals)
                if (pair.Key) pair.Key.sharedMesh = pair.Value;
            originals.Clear();
            graded.Clear();
            foreach (var o in owned)
                if (o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
            owned.Clear();
        }
    }
}
