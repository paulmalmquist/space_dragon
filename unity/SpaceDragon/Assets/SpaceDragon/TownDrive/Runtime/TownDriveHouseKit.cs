using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>SD-169. The Florida street houses: their meshes, colours and the swap that took the code-made boxes out.
    /// The Editor (TownDriveHouses) fills this in and places the 83 lot houses. In the player it also stands houses on
    /// the mapped buildings that fit one, when <see cref="mapped"/> is on.
    /// SpaceDragon.exe -oldHouses puts today's boxes back and shows none of these, for a side-by-side.</summary>
    public sealed class TownDriveHouseKit : MonoBehaviour
    {
        [Serializable] public sealed class Variant
        {
            public string name, size, roof;
            public Mesh lod0, lod1;
            public Material[] materials0, materials1;
        }
        [Serializable] public sealed class Palette { public string name; public float[] stucco, band, trim, door, shutter; }
        [Serializable] public sealed class RoofTint { public string roof; public float[] colours; }
        [Serializable] public sealed class Size { public string name; public float width, depth; }
        [Serializable] public sealed class Slot { public string material, colour; public float factor = 1; }
        [Serializable] public sealed class Swap
        {
            public MeshFilter filter;
            public MeshRenderer renderer;
            public Mesh before, after;
            public Material[] beforeMaterials, afterMaterials;
            public bool afterEnabled;
        }

        public Variant[] variants = Array.Empty<Variant>();
        public Palette[] palettes = Array.Empty<Palette>();
        public RoofTint[] roofTints = Array.Empty<RoofTint>();
        public Size[] sizes = Array.Empty<Size>();
        public Slot[] slots = Array.Empty<Slot>();
        public float groundLift = .16f, lodNear = .10f, lodFar = .012f;
        public bool mapped;
        public Vector2[] lotCentres = Array.Empty<Vector2>();
        public Swap[] swaps = Array.Empty<Swap>();
        public GameObject[] hidden = Array.Empty<GameObject>();
        public GameObject lotHouses;
        public DriveHouses.FitRules fit = new DriveHouses.FitRules();

        /// <summary>The Editor sets this to save the tinted materials it makes as assets. Null in the player.</summary>
        [NonSerialized] public Func<Material, Material> keep;
        readonly Dictionary<string, Material> tinted = new Dictionary<string, Material>(StringComparer.Ordinal);

#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool OldHouses => false;
#else
        public static bool OldHouses => Array.IndexOf(Environment.GetCommandLineArgs(), "-oldHouses") >= 0;
#endif

        void Awake()
        {
            if (OldHouses) ShowOld();
        }

        /// <summary>Put the code-made houses back and hide the new ones.</summary>
        public void ShowOld()
        {
            foreach (var swap in swaps)
            {
                if (swap == null || !swap.filter || !swap.renderer) continue;
                swap.filter.sharedMesh = swap.before;
                swap.renderer.sharedMaterials = swap.beforeMaterials;
                swap.renderer.enabled = true;
            }
            foreach (var g in hidden) if (g) g.SetActive(true);
            if (lotHouses) lotHouses.SetActive(false);
            mapped = false;
            Debug.Log("Town Drive houses | -oldHouses: today's code-made houses are back", this);
        }

        public DriveHouses.Kit Shape()
        {
            var kit = new DriveHouses.Kit
            {
                names = new string[variants.Length], sizes = new string[variants.Length], roofs = new string[variants.Length],
                roofTints = new int[variants.Length], palettes = palettes.Length,
                sizeNames = new string[sizes.Length], widths = new double[sizes.Length], depths = new double[sizes.Length]
            };
            for (int i = 0; i < variants.Length; i++)
            {
                kit.names[i] = variants[i].name; kit.sizes[i] = variants[i].size; kit.roofs[i] = variants[i].roof;
                kit.roofTints[i] = Math.Max(1, (TintsFor(variants[i].roof)?.colours?.Length ?? 0) / 3);
            }
            for (int i = 0; i < sizes.Length; i++)
            { kit.sizeNames[i] = sizes[i].name; kit.widths[i] = sizes[i].width; kit.depths[i] = sizes[i].depth; }
            return kit;
        }

        RoofTint TintsFor(string roof)
        {
            foreach (var t in roofTints) if (t.roof == roof) return t;
            return null;
        }

        /// <summary>One house with two levels of detail. yaw turns local -Z (the street side) to (-sin yaw, -cos yaw).</summary>
        public GameObject Place(Transform parent, string name, Vector3 position, float yaw, float scaleX, float scaleZ,
            bool mirror, int variant, int palette, int roofTint, float lift, bool onMap = false)
        {
            var v = variants[variant];
            var house = new GameObject(name);
            house.transform.SetParent(parent, false);
            house.transform.localPosition = position + Vector3.up * lift;
            house.transform.localRotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            house.transform.localScale = new Vector3(mirror ? -scaleX : scaleX, 1, scaleZ);
            var near = Level(house, "LOD0", v.lod0, Tint(v, v.materials0, palette, roofTint), ShadowCastingMode.On);
            // The kit plans have many small trim submeshes. Drop the trim sooner
            // on the long mapped streets. Keep single-material scans at full
            // fidelity until the authored switch to avoid texture distortion.
            bool detailedPlan = onMap && v.materials0.Length > 1;
            var far = Level(house, "LOD1", v.lod1, Tint(v, v.materials1, palette, roofTint),
                detailedPlan ? ShadowCastingMode.Off : ShadowCastingMode.On);
            var group = house.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(detailedPlan ? Mathf.Max(.36f, lodNear) : lodNear, new Renderer[] { near }), new LOD(lodFar, new Renderer[] { far }) });
            group.RecalculateBounds();
            return house;
        }

        static Renderer Level(GameObject house, string name, Mesh mesh, Material[] materials, ShadowCastingMode shadows)
        {
            var level = new GameObject(name);
            level.transform.SetParent(house.transform, false);
            level.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = level.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = shadows;
            renderer.receiveShadows = true;
            return renderer;
        }

        /// <summary>"house.stucco.003" and "house.stucco (Instance)" are both house.stucco.</summary>
        public static string BaseName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int space = name.IndexOf(" (", StringComparison.Ordinal);
            if (space > 0) name = name.Substring(0, space);
            int dot = name.LastIndexOf('.');
            if (dot > 0 && name.Length - dot == 4 && char.IsDigit(name[dot + 1]) && char.IsDigit(name[dot + 2]) && char.IsDigit(name[dot + 3]))
                name = name.Substring(0, dot);
            return name;
        }

        Material[] Tint(Variant v, Material[] source, int palette, int roofTint)
        {
            var result = new Material[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                var m = source[i];
                result[i] = m;
                if (!m) continue;
                string baseName = BaseName(m.name);
                Color? colour = null;
                string key = null;
                if (baseName == "house.roof" || baseName == "house.roof-cap")
                {
                    var t = TintsFor(v.roof);
                    if (t != null && t.colours != null && t.colours.Length >= 3)
                    {
                        int k = Mathf.Clamp(roofTint, 0, t.colours.Length / 3 - 1) * 3;
                        colour = new Color(t.colours[k], t.colours[k + 1], t.colours[k + 2]);
                        key = baseName + "|" + v.roof + "|" + k + "|" + m.name;
                    }
                }
                else
                {
                    foreach (var slot in slots)
                    {
                        if (slot.material != baseName) continue;
                        var p = palettes[Mathf.Clamp(palette, 0, palettes.Length - 1)];
                        float[] c = slot.colour == "stucco" ? p.stucco : slot.colour == "band" ? p.band : slot.colour == "trim" ? p.trim
                            : slot.colour == "door" ? p.door : slot.colour == "shutter" ? p.shutter : null;
                        if (c == null || c.Length < 3) break;
                        colour = new Color(Mathf.Min(1, c[0] * slot.factor), Mathf.Min(1, c[1] * slot.factor), Mathf.Min(1, c[2] * slot.factor));
                        key = baseName + "|" + palette + (baseName == "house.garage" ? "|" + m.name : "");
                        break;
                    }
                }
                if (colour == null) continue;
                if (!tinted.TryGetValue(key, out var made))
                {
                    made = new Material(m) { name = "TownDrive.House." + key.Replace('|', '.') };
                    made.enableInstancing = true;
                    // The palettes are linear values, as glTF's base colour factor is. SetColor reads gamma in a linear project.
                    var linear = colour.Value;
                    if (made.HasProperty("baseColorFactor")) made.SetColor("baseColorFactor", linear.gamma);
                    if (made.HasProperty("_BaseColor")) made.SetColor("_BaseColor", linear.gamma);
                    if (keep != null) made = keep(made);
                    tinted.Add(key, made);
                }
                result[i] = made;
            }
            return result;
        }

        /// <summary>Houses for the mapped buildings that fit one. Returns the building indices that became houses, so
        /// the caller draws no box there. Nothing when -oldHouses is on or mapped houses are off.</summary>
        public HashSet<int> PlaceMapped(Transform parent, IList<IList<double[]>> buildings, IList<double[][]> roads, double[][] route)
        {
            var done = new HashSet<int>();
            if (!mapped || OldHouses || variants.Length == 0) return done;
            try
            {
                var lots = new List<DriveHouses.Lot>();
                foreach (var c in lotCentres) lots.Add(new DriveHouses.Lot { x = c.x, z = c.y });
                var picks = DriveHouses.PickFootprints(Shape(), buildings, roads, lots, fit, out var refused, route);
                var root = new GameObject("TownDrive.MappedHouses").transform;
                root.SetParent(parent, false);
                int tripo = 0;
                foreach (var p in picks)
                {
                    Place(root, "TownDrive.MappedHouse." + p.index + "." + variants[p.variant].name, new Vector3((float)p.x, 0, (float)p.z),
                        (float)p.yaw, (float)p.scaleX, (float)p.scaleZ, p.mirror, p.variant, p.palette, p.roofTint, 0f, onMap: true);
                    done.Add(p.index);
                    if (variants[p.variant].name.StartsWith("tripo-", StringComparison.Ordinal)) tripo++;
                }
                var kept = new List<string>();
                foreach (var r in refused) kept.Add(r.Key + " " + r.Value);
                Debug.Log($"Town Drive mapped houses | {done.Count} of {buildings.Count} buildings are houses; Tripo: {tripo}; boxes kept: {string.Join(", ", kept)}", this);
            }
            catch (Exception error)
            {
                Debug.LogWarning("Town Drive mapped houses | today's boxes stay. " + error.Message, this);
                done.Clear();
            }
            return done;
        }
    }
}
