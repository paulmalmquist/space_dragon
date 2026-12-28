using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceDragon.TownDrive.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor
{
    /// <summary>SD-169. Replaces the 83 code-made street houses with the Florida houses from
    /// assets/game/houses/v1 (built in Blender by assets/source/houses/v1/houses.py) and, SD-172, the Tripo houses in
    /// assets/game/houses/tripo-v1, as houses-unity.json's sources (or SD_TOWN_HOUSE_SOURCES=v1,tripo-v1) say. Off unless houses-unity.json says
    /// enabled, or SD_TOWN_HOUSES=1 for one Editor run; SD_TOWN_HOUSES=0 refuses it. The family's house, the court
    /// (drive.home), the minivan, colliders, the route and every saved state stay as they are. If anything is missing or
    /// wrong it changes nothing, logs why, and the build goes on with today's houses.</summary>
    internal static class TownDriveHouses
    {
        const string Game = "../../assets/game/houses/v1";
        const string Houses = "../../assets/game/houses";
        const string Stage = TownDriveProject.Generated + "/Houses";
        const string ReceiptPath = "Builds/town-drive-houses-receipt.json";

        [Serializable] sealed class Switch
        {
            public bool enabled = false, mapped = false;
            public int version = 0;
            public string[] sources = { "v1" };
            public string stripUnder = "drive.development";
            public string[] keepMaterials = Array.Empty<string>(), hideObjects = Array.Empty<string>();
            public NearLots stripNearLots = new NearLots();
            public float groundLift = .16f;
            public Lod lod = new Lod();
            public TownDriveHouseKit.Slot[] paletteSlots = Array.Empty<TownDriveHouseKit.Slot>();
            public DriveHouses.FitRules fit = new DriveHouses.FitRules();
        }
        [Serializable] sealed class NearLots { public string[] materials = Array.Empty<string>(); public float radius = 14; }
        [Serializable] sealed class Lod { public float near = .10f, far = .012f; }
        [Serializable] sealed class Facts
        {
            public TownDriveHouseKit.Size[] sizes = null;
            public TownDriveHouseKit.Palette[] palettes = null;
            public TownDriveHouseKit.RoofTint[] roofTints = null;
            public FactVariant[] variants = null;
        }
        [Serializable] sealed class FactVariant { public string name = null, size = null, roof = null; public int lod0 = 0, lod1 = 0; public bool turnChecked = false, off = false; }
        [Serializable] sealed class LotEnvelope { public LotContext context = null; }
        [Serializable] sealed class LotContext { public LotRow[] lots = null; }
        [Serializable] sealed class LotRow { public double x = 0, z = 0, yaw = 0; public long seed = 0; public bool compact = false; }

        [Serializable] public sealed class Evidence
        {
            public string result = "Off", reason = "", gltfSha256 = "", switchSha256 = "";
            public int placed, variants, swappedRenderers, removedSubmeshes, removedProxyTriangles, hiddenObjects;
            public long lod0Triangles, lod1Triangles;
            public int[] variantUse = Array.Empty<int>(), paletteUse = Array.Empty<int>();
            public bool mapped;
            public string[] sources = Array.Empty<string>();
        }

        /// <summary>Call after the residential art, with URP selected. Returns the receipt's result.</summary>
        public static string Apply(GameObject world)
        {
            var evidence = new Evidence();
            GameObject kitObject = null, parent = null;
            bool swapped = false;
            try
            {
                string flag = Environment.GetEnvironmentVariable("SD_TOWN_HOUSES");
                string switchPath = Game + "/houses-unity.json";
                if (flag == "0") { evidence.reason = "SD_TOWN_HOUSES=0"; return Done(evidence); }
                if (!File.Exists(switchPath)) { evidence.reason = "No " + switchPath; return Done(evidence); }
                var sw = JsonUtility.FromJson<Switch>(File.ReadAllText(switchPath));
                evidence.switchSha256 = TownDriveProject.HashFile(switchPath);
                if (!sw.enabled && flag != "1") { evidence.reason = "houses-unity.json has enabled false"; return Done(evidence); }
                string pick = Environment.GetEnvironmentVariable("SD_TOWN_HOUSE_SOURCES");
                var sources = (string.IsNullOrWhiteSpace(pick) ? sw.sources : pick.Split(',')).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToArray();
                if (sources.Length == 0) sources = new[] { "v1" };
                if (sources.Any(x => x.Any(c => !(char.IsLetterOrDigit(c) || c == '-')))) throw new InvalidDataException("A house source name can hold only letters, digits and hyphens.");
                evidence.sources = sources;
                Facts facts = null;
                var variants = new List<TownDriveHouseKit.Variant>();
                var finishes = new PlanFinishes();
                foreach (string source in sources)
                {
                    // 1. Bring each source's model in. v1 keeps the folder it always had.
                    string from = Houses + "/" + source;
                    var some = JsonUtility.FromJson<Facts>(File.ReadAllText(from + "/houses.json"));
                    if (some?.variants == null || some.variants.Length == 0) throw new InvalidDataException(source + "/houses.json lists no houses.");
                    facts ??= some;
                    string models = Stage + (source == "v1" ? "/Models" : "/Models-" + source);
                    Directory.CreateDirectory(models + "/textures");
                    Copy(from + "/houses.gltf", models + "/houses.gltf");
                    Copy(from + "/houses.bin", models + "/houses.bin");
                    foreach (string file in Directory.GetFiles(from + "/textures"))
                        Copy(file, models + "/textures/" + Path.GetFileName(file));
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    string gltf = models + "/houses.gltf";
                    TownDriveProject.ConfigureStreetKitTextures(models);
                    TownDriveProject.ConfigureGltfImport(gltf, false);
                    evidence.gltfSha256 += (evidence.gltfSha256.Length > 0 ? " " : "") + TownDriveProject.HashFile(gltf);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(gltf) ?? throw new InvalidDataException("glTFast made no prefab for " + gltf);
                    // 2. One kit entry per house, checked the right way round.
                    // A house the screenshot judge switched off stays out, unless SD_TOWN_HOUSES_TRY=all asks for every one.
                    bool all = Environment.GetEnvironmentVariable("SD_TOWN_HOUSES_TRY") == "all";
                    foreach (var fact in some.variants.Where(v => all || !v.off))
                    {
                        var variant = Variant(prefab, fact, evidence);
                        if (source == "v1") finishes.Apply(variant);
                        variants.Add(variant);
                    }
                }
                // The street needs a compact and a standard house at least.
                foreach (var size in new[] { "compact", "standard" })
                    if (!variants.Any(v => v.size == size)) throw new InvalidDataException("The chosen sources have no " + size + " house.");

                kitObject = new GameObject("TownDrive.HouseKit");
                kitObject.transform.SetParent(world.transform, false);
                var kit = kitObject.AddComponent<TownDriveHouseKit>();
                kit.variants = variants.ToArray();
                kit.palettes = facts.palettes; kit.roofTints = facts.roofTints; kit.sizes = facts.sizes;
                kit.slots = sw.paletteSlots; kit.groundLift = sw.groundLift; kit.lodNear = sw.lod.near; kit.lodFar = sw.lod.far;
                kit.fit = sw.fit; kit.mapped = sw.mapped;
                Directory.CreateDirectory(Stage + "/Materials");
                kit.keep = Keep;
                evidence.variants = kit.variants.Length;

                // 3. Choose a house for every lot.
                var lots = JsonUtility.FromJson<LotEnvelope>(File.ReadAllText(TownDriveProject.DataPath))?.context?.lots;
                if (lots == null || lots.Length != 83) throw new InvalidDataException("The houses need the 83 mapped lots.");
                var picks = DriveHouses.PickLots(kit.Shape(), lots.Select(l => new DriveHouses.Lot { x = l.x, z = l.z, yaw = l.yaw, seed = l.seed, compact = l.compact }).ToList());

                // 4. Work out what comes out of the old houses before changing anything.
                var centres = lots.Select(l => new Vector2((float)l.x, (float)l.z)).ToArray();
                var swaps = PlanSwaps(world, sw, centres, evidence);

                // 5. Place the new houses, then make the swap.
                parent = new GameObject("TownDrive.Houses");
                parent.transform.SetParent(world.transform, false);
                evidence.variantUse = new int[kit.variants.Length];
                evidence.paletteUse = new int[kit.palettes.Length];
                foreach (var p in picks)
                {
                    kit.Place(parent.transform, "TownDrive.House." + p.index.ToString("D2") + "." + kit.variants[p.variant].name,
                        new Vector3((float)p.x, 0, (float)p.z), (float)p.yaw, (float)p.scaleX, (float)p.scaleZ, false, p.variant, p.palette, p.roofTint, kit.groundLift);
                    evidence.variantUse[p.variant]++;
                    evidence.paletteUse[p.palette]++;
                    evidence.lod0Triangles += Triangles(kit.variants[p.variant].lod0);
                    evidence.lod1Triangles += Triangles(kit.variants[p.variant].lod1);
                    evidence.placed++;
                }
                swapped = true;
                foreach (var swap in swaps)
                {
                    swap.filter.sharedMesh = swap.after;
                    swap.renderer.sharedMaterials = swap.afterMaterials;
                    if (!swap.afterEnabled) swap.renderer.enabled = false;
                }
                var hidden = new List<GameObject>();
                foreach (Transform child in world.transform)
                    if (sw.hideObjects.Contains(child.name)) { child.gameObject.SetActive(false); hidden.Add(child.gameObject); }
                kit.swaps = swaps.ToArray();
                kit.hidden = hidden.ToArray();
                kit.lotHouses = parent;
                kit.lotCentres = centres;
                kit.keep = null;
                evidence.swappedRenderers = swaps.Count;
                evidence.hiddenObjects = hidden.Count;
                evidence.mapped = kit.mapped;
                EditorUtility.SetDirty(kit);
                evidence.result = "Succeeded";
                Debug.Log($"Town Drive houses | {evidence.placed} Florida houses in, {evidence.swappedRenderers} old renderers trimmed, " +
                    $"{evidence.removedSubmeshes} old surfaces and {evidence.removedProxyTriangles} far-copy triangles out, mapped houses {(kit.mapped ? "on" : "off")}");
            }
            catch (Exception error)
            {
                if (!swapped)
                {
                    // Nothing old has changed yet: take out what was added, so today's houses stand alone.
                    if (parent) Object.DestroyImmediate(parent);
                    if (kitObject) Object.DestroyImmediate(kitObject);
                }
                Debug.LogWarning("Town Drive houses | " + (swapped ? "the swap stopped partway: " : "today's houses stay. ") + error.Message);
                evidence.result = "Kept today's houses";
                evidence.reason = error.Message;
            }
            return Done(evidence);
        }

        static string Done(Evidence evidence)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReceiptPath));
                File.WriteAllText(ReceiptPath, JsonUtility.ToJson(evidence, true));
            }
            catch (Exception error) { Debug.LogWarning("Town Drive houses | no receipt. " + error.Message); }
            return evidence.result;
        }

        static void Copy(string from, string to)
        {
            if (!File.Exists(from)) throw new FileNotFoundException("Missing house file.", from);
            if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(from).Length && TownDriveProject.HashFile(to) == TownDriveProject.HashFile(from)) return;
            File.Copy(from, to, true);
        }

        static Material Keep(Material made)
        {
            string path = Stage + "/Materials/" + string.Concat(made.name.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_')) + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null) { AssetDatabase.CreateAsset(made, path); return made; }
            EditorUtility.CopySerialized(made, existing);
            Object.DestroyImmediate(made);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static long Triangles(Mesh mesh)
        {
            long n = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) n += mesh.GetIndexCount(i) / 3;
            return n;
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var hit = Find(child, name);
                if (hit) return hit;
            }
            return null;
        }

        static TownDriveHouseKit.Variant Variant(GameObject prefab, FactVariant fact, Evidence evidence)
        {
            var v = new TownDriveHouseKit.Variant { name = fact.name, size = fact.size, roof = fact.roof };
            for (int level = 0; level < 2; level++)
            {
                var node = Find(prefab.transform, "house." + fact.name + ".LOD" + level) ?? throw new InvalidDataException("The model has no house." + fact.name + ".LOD" + level);
                Gather(node, fact.name + ".LOD" + level, out var mesh, out var materials);
                if (fact.name.StartsWith("tripo-", StringComparison.Ordinal))
                    materials = materials.Select(m => TownDriveProject.StreetScanFinish(m, false)).ToArray();
                if (level == 0) { v.lod0 = mesh; v.materials0 = materials; }
                else { v.lod1 = mesh; v.materials1 = materials; }
            }
            // The garage must be at +X and the street at -Z, or every driveway would end at a wall. A model with no
            // named garage door (the Tripo houses) was turned and checked when it was made: tools/tripo/README.md.
            if (fact.turnChecked) return v;
            int garage = Array.FindIndex(v.materials0, m => m && TownDriveHouseKit.BaseName(m.name) == "house.garage");
            if (garage < 0) throw new InvalidDataException("house." + fact.name + " has no garage door to check its turn by.");
            var at = v.lod0.GetSubMesh(garage).bounds.center;
            if (at.x < 1 || at.z > -1) throw new InvalidDataException("house." + fact.name + " is turned the wrong way: its garage is at " + at);
            return v;
        }

        // Share these finishes across the 18 Blender plans and both detail levels. The
        // Tripo scans use their own atlases. No per-lot textures or extra renderers.
        sealed class PlanFinishes
        {
            readonly Dictionary<string, Material> shared = new Dictionary<string, Material>();
            Texture2D plaster;

            public void Apply(TownDriveHouseKit.Variant v)
            {
                Directory.CreateDirectory(Stage + "/Materials");
                Directory.CreateDirectory(Stage + "/Meshes");
                int garage = Array.FindIndex(v.materials0, m => m && TownDriveHouseKit.BaseName(m.name) == "house.garage");
                // The v1 panel door has 32 raised panel boxes, the carriage door
                // has only its eight window edges. Each open-backed box has five faces.
                bool carriage = v.lod0.GetIndexCount(garage) < 32 * 5 * 6;
                // Blender projects each raised panel separately in metres. Map the
                // entire assembly in door space to line up with the far quad's 0..1 UV.
                var near = Object.Instantiate(v.lod0);
                near.name = "TownDrive.House." + v.name + ".LOD0";
                var uv = near.uv;
                var points = near.vertices;
                var box = near.GetSubMesh(garage).bounds;
                foreach (int i in near.GetTriangles(garage))
                    uv[i] = new Vector2((points[i].x - box.min.x) / box.size.x, (points[i].y - box.min.y) / box.size.y);
                near.uv = uv;
                v.lod0 = Save(near, Stage + "/Meshes/" + v.name + ".facade.asset");
                Finish(v.materials0, carriage, false);
                Finish(v.materials1, carriage, true);
            }

            void Finish(Material[] materials, bool carriage, bool distant)
            {
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (!source) continue;
                    string key = TownDriveHouseKit.BaseName(source.name);
                    if (key == "house.garage" && carriage) key = "house.garage.001";
                    if (key == "house.glass" && distant) key = "house.glass-far";
                    if (!shared.TryGetValue(key, out var material))
                    {
                        switch (key)
                        {
                            case "house.stucco":
                            case "house.stucco-base":
                            case "house.band":
                                if (!plaster) plaster = Plaster();
                                material = new Material(source);
                                material.SetTexture("baseColorTexture", plaster);
                                material.SetFloat("normalTexture_scale", 1.45f);
                                break;
                            case "house.soffit":
                                // The underside also blocks light through corrugated eaves.
                                material = new Material(source);
                                material.SetFloat("_Cull", 0);
                                break;
                            case "house.glass":
                                // Preserve the real recessed blinds and room behind the near pane.
                                material = new Material(source);
                                material.SetColor("baseColorFactor", new Color(.34f, .43f, .48f, .48f));
                                material.SetFloat("roughnessFactor", .16f);
                                break;
                            case "house.glass-far":
                                // The distant openings lack a room, blinds and meeting rails.
                                material = Lit(Map("Sash", 128, 128, Sash), .62f);
                                break;
                            case "house.garage":
                            case "house.garage.001":
                                material = Lit(Map(carriage ? "Carriage" : "Panels", 512, 256,
                                    (u, v) => Garage(u, v, carriage)), .32f);
                                break;
                            default: continue;
                        }
                        material.name = key;
                        material.enableInstancing = true;
                        shared.Add(key, Keep(material));
                    }
                    materials[i] = shared[key];
                }
            }

            static Material Lit(Texture2D map, float smoothness)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetTexture("_BaseMap", map);
                m.SetFloat("_Smoothness", smoothness);
                return m;
            }

            static float Edge(float x) => Mathf.Min(x, 1 - x);

            static Color Sash(float u, float v)
            {
                if (Edge(u) < .04f || Edge(v) < .04f || Mathf.Abs(v - .53f) < .019f || Mathf.Abs(u - .5f) < .02f)
                    return new Color(.77f, .77f, .73f);
                return Color.Lerp(new Color(.19f, .215f, .23f), new Color(.33f, .39f, .43f), v);
            }

            static Color Garage(float u, float v, bool carriage)
            {
                // Align the folds with the four moving sections in houses.py.
                float row = Mathf.Repeat(v * 4, 1);
                float y = Edge(row);
                float tone = .94f;
                if (carriage && v > .75f)
                {
                    float x = Edge(Mathf.Repeat(u * 4, 1));
                    if (x > .157f && row > .15f && row < .80f)
                        return new Color(.21f, .27f, .31f);
                }
                else if (carriage)
                {
                    if (Edge(Mathf.Repeat(u * 30, 1)) < .052f) tone = .71f;
                }
                else
                {
                    float x = Edge(Mathf.Repeat(u * 8, 1));
                    float inset = Mathf.Min(x - .082f, y - .124f);
                    // Recess around each stamped panel. The physical panels
                    // provide the highlights at close range.
                    tone -= .27f * Mathf.Clamp01(1 - Mathf.Abs(inset) / .062f);
                    if (inset > .065f) tone = .98f;
                }
                if (y < .022f) tone = .54f;
                if (v < .019f || Edge(u) < .007f) tone = .29f;
                return new Color(tone, tone, tone);
            }

            static Texture2D Plaster()
            {
                // Retain the scan's hue and registration with its original normal
                // and roughness maps. Restore contrast lost to distance filtering.
                var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!copy.LoadImage(File.ReadAllBytes(Game + "/textures/stucco-color.jpg")))
                        throw new InvalidDataException("Cannot read the v1 stucco scan.");
                    var pixels = copy.GetPixels32();
                    var mean = new Color(.844f, .827f, .815f);
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = mean + ((Color)pixels[i] - mean) * 2.4f;
                    return SaveMap("Plaster", copy.width, copy.height, pixels, TextureWrapMode.Repeat);
                }
                finally { Object.DestroyImmediate(copy); }
            }

            static Texture2D Map(string name, int width, int height, Func<float, float, Color> sample)
            {
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        pixels[y * width + x] = sample((x + .5f) / width, (y + .5f) / height);
                return SaveMap(name, width, height, pixels, TextureWrapMode.Clamp);
            }

            static Texture2D SaveMap(string name, int width, int height, Color32[] pixels, TextureWrapMode wrap)
            {
                string path = Stage + "/Materials/" + name + ".asset";
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                bool create = !map;
                if (create) map = new Texture2D(width, height, TextureFormat.RGBA32, true, false) { name = name };
                map.wrapMode = wrap;
                map.filterMode = FilterMode.Trilinear;
                map.anisoLevel = 4;
                map.SetPixels32(pixels);
                map.Apply(true);
                if (create) AssetDatabase.CreateAsset(map, path);
                else EditorUtility.SetDirty(map);
                return map;
            }
        }

        /// <summary>One mesh with one submesh per material under node, in node's own space.</summary>
        static void Gather(Transform node, string name, out Mesh mesh, out Material[] materials)
        {
            var renderers = node.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) throw new InvalidDataException("No mesh under " + node.name);
            if (renderers.Length == 1 && renderers[0].transform == node)
            {
                mesh = renderers[0].GetComponent<MeshFilter>().sharedMesh;
                materials = renderers[0].sharedMaterials;
                return;
            }
            var parts = new List<CombineInstance>();
            var mats = new List<Material>();
            var toNode = node.worldToLocalMatrix;
            foreach (var renderer in renderers)
            {
                var source = renderer.GetComponent<MeshFilter>().sharedMesh;
                for (int i = 0; i < source.subMeshCount; i++)
                {
                    parts.Add(new CombineInstance { mesh = source, subMeshIndex = i, transform = toNode * renderer.transform.localToWorldMatrix });
                    mats.Add(renderer.sharedMaterials[Math.Min(i, renderer.sharedMaterials.Length - 1)]);
                }
            }
            var combined = new Mesh { name = "TownDrive.House." + name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            combined.CombineMeshes(parts.ToArray(), false, true);
            combined.RecalculateBounds();
            Directory.CreateDirectory(Stage + "/Meshes");
            mesh = Save(combined, Stage + "/Meshes/" + name + ".asset");
            materials = mats.ToArray();
        }

        static Mesh Save(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static bool Under(Transform t, string prefix)
        {
            for (; t; t = t.parent) if (t.name.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Inside the drive.development objects (the code-made houses and their yards) keep only the yard
        /// surfaces; take the far copy of each house out of the distant proxy, leaving the skyline beyond the street.</summary>
        static List<TownDriveHouseKit.Swap> PlanSwaps(GameObject world, Switch sw, Vector2[] lots, Evidence evidence)
        {
            var swaps = new List<TownDriveHouseKit.Swap>();
            float r2 = sw.stripNearLots.radius * sw.stripNearLots.radius;
            Directory.CreateDirectory(Stage + "/Meshes");
            int n = 0;
            foreach (var renderer in world.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!Under(renderer.transform, sw.stripUnder) || Under(renderer.transform, "TownDrive.House")) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var mesh = filter.sharedMesh;
                var mats = renderer.sharedMaterials;
                var keptIndices = new List<int[]>();
                var keptMaterials = new List<Material>();
                bool changed = false;
                var toWorld = renderer.transform.localToWorldMatrix;
                Vector3[] vertices = null;
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    var m = i < mats.Length ? mats[i] : null;
                    string name = m ? m.name : "";
                    bool keep = sw.keepMaterials.Any(k => name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);
                    bool proxy = sw.stripNearLots.materials.Any(k => name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!keep) { changed = true; evidence.removedSubmeshes++; continue; }
                    var tris = mesh.GetTriangles(i);
                    if (proxy)
                    {
                        vertices ??= mesh.vertices;
                        var left = new List<int>(tris.Length);
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            var c = toWorld.MultiplyPoint3x4((vertices[tris[t]] + vertices[tris[t + 1]] + vertices[tris[t + 2]]) / 3);
                            bool near = false;
                            foreach (var lot in lots)
                                if ((lot.x - c.x) * (lot.x - c.x) + (lot.y - c.z) * (lot.y - c.z) < r2) { near = true; break; }
                            if (near) { evidence.removedProxyTriangles++; changed = true; }
                            else { left.Add(tris[t]); left.Add(tris[t + 1]); left.Add(tris[t + 2]); }
                        }
                        tris = left.ToArray();
                    }
                    if (tris.Length == 0) continue;
                    keptIndices.Add(tris);
                    keptMaterials.Add(m);
                }
                if (!changed) continue;
                Mesh after = null;
                if (keptIndices.Count > 0)
                {
                    after = Object.Instantiate(mesh);
                    after.name = mesh.name + ".without-old-house";
                    after.subMeshCount = keptIndices.Count;
                    for (int k = 0; k < keptIndices.Count; k++) after.SetTriangles(keptIndices[k], k, true, 0);
                    after = Save(after, Stage + "/Meshes/strip-" + (n++).ToString("D3") + ".asset");
                }
                swaps.Add(new TownDriveHouseKit.Swap
                {
                    filter = filter, renderer = renderer, before = mesh, after = after,
                    beforeMaterials = mats, afterMaterials = keptMaterials.ToArray(), afterEnabled = after != null && renderer.enabled
                });
            }
            return swaps;
        }
    }
}
