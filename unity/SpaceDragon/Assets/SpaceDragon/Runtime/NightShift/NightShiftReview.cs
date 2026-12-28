using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon
{
    // Presentation only. No component on the replacement may run an Awake.
    public static class NightShiftReview
    {
        // briefs.json uses width, depth, height. Unity is Y-up.
        private static readonly Dictionary<string, Vector3> Sizes = new Dictionary<string, Vector3>(StringComparer.Ordinal)
        {
            ["home.sofa"] = new Vector3(2.842f, 1.170f, 1.132f),
            ["home.tv"] = new Vector3(1.837f, 2.0495f, .312f),
            ["home.desk"] = new Vector3(2.6f, 1.72f, 1.10f),
            ["home.shelves"] = new Vector3(1.424f, 2.375f, .2785f),
            ["traffic.suv"] = new Vector3(2.340f, 1.862f, 4.736f),
            ["dogfight.fighter"] = new Vector3(3.31748f, .875f, 2.72f),
            ["traffic.sedan"] = new Vector3(2.260f, 1.533f, 4.786f),
            ["traffic.van"] = new Vector3(2.360f, 2.0597f, 5.036f)
        };

        [Serializable] private sealed class Manifest
        {
            public bool enabled = false;
            public Entry[] slots = null;
        }

        [Serializable] private sealed class Entry
        {
            public string name = null;
            public int version = 0, fallback = 0, previous = 0;
        }

        private static Manifest Read(string json)
        {
            var list = JsonUtility.FromJson<Manifest>(json);
            if (list?.slots == null || list.slots.Length != Sizes.Count) return null;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in list.slots)
                if (entry == null || string.IsNullOrEmpty(entry.name) || !Sizes.ContainsKey(entry.name) ||
                    !seen.Add(entry.name) || entry.fallback != 0 || entry.version < 0 || entry.previous < 0) return null;
            return list;
        }

        public static int Version(string json, string name)
        {
            var list = Read(json);
            if (list == null || !list.enabled) return 0;
            foreach (var entry in list.slots) if (entry.name == name) return entry.version;
            return 0;
        }

#if UNITY_EDITOR
        // Scene generation only. Only the explicit all-on comparison overrides
        // the saved selections. Other builds respect off and per-slot rollback.
        public static string ForScene(string json, string prefix, List<string> selected, bool trial)
        {
            var list = Read(json);
            if (list == null || (prefix != "home." && prefix != "traffic." && prefix != "dogfight.")) return null;
            if (trial) list.enabled = true;
            foreach (var entry in list.slots)
            {
                bool supported = trial || (list.enabled && entry.version == 1);
                entry.version = supported && entry.name.StartsWith(prefix, StringComparison.Ordinal) ? 1 : 0;
                if (entry.version == 1) selected.Add(entry.name);
            }
            return JsonUtility.ToJson(list);
        }
#endif

        public static bool Known(string slot) => slot != null && Sizes.ContainsKey(slot);

        // Build a temporary, one-slot manifest from the same validated eight
        // entries as the player. Never modify the asset or a save file.
        public static string ForReview(string slot)
        {
            var source = Resources.Load<TextAsset>("NightShift/slots");
            if (source == null || !Known(slot)) return null;
            try
            {
                var list = JsonUtility.FromJson<Manifest>(source.text);
                list.enabled = true;
                foreach (var entry in list.slots) entry.version = entry.name == slot ? 1 : 0;
                string json = JsonUtility.ToJson(list);
                return Version(json, slot) == 1 ? json : null;
            }
            catch (Exception) { return null; }
        }

        public static string Selected { get; private set; }
        public static string ManifestJson { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ReadSlots()
        {
            Selected = ManifestJson = null;
            var source = Resources.Load<TextAsset>("NightShift/slots");
            if (source == null) return;
            try
            {
                string json = source.text;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
                var args = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(args, "-nightShiftSlot");
                if (index >= 0) json = index + 1 < args.Length ? ForReview(args[index + 1]) : null;
#endif
                if (string.IsNullOrEmpty(json)) return;
                foreach (string slot in Sizes.Keys)
                {
                    int version = Version(json, slot);
                    if (version == 0) continue;
                    // Only one replacement per review, with all other slots at v0.
                    if (version != 1 || Selected != null) { Selected = null; return; }
                    Selected = slot;
                }
                if (Selected != null) ManifestJson = json;
            }
            catch (Exception) { Selected = null; }
        }

        public static GameObject Resolve(string slot, int version) =>
            version == 1 && Known(slot) ? Resources.Load<GameObject>("NightShift/v1/" + slot) : null;

        public static bool CanPlace(GameObject prefab, string slot, int layer)
        {
            if (!Known(slot) || prefab == null || prefab.scene.IsValid()) return false;
            int budget = slot == "home.tv" || slot == "home.shelves" ? 10000 : 25000;
            return Valid(prefab, Sizes[slot], layer, budget);
        }

        public static bool TryCreate(string slot, Transform parent, out GameObject model)
        {
            model = null;
            if (slot == null || Selected != slot || ManifestJson == null ||
                (parent != null && parent.lossyScale != Vector3.one)) return false;
            try
            {
                var prefab = Resolve(slot, 1);
                if (!CanPlace(prefab, slot, parent == null ? 0 : parent.gameObject.layer)) return false;
                model = UnityEngine.Object.Instantiate(prefab, parent, false);
                return model != null;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Night shift kept {slot} at version 0. {error.Message}");
                return false;
            }
        }

        private static bool Valid(GameObject prefab, Vector3 size, int layer, int budget)
        {
            var group = prefab.GetComponent<LODGroup>();
            if (group == null || !group.enabled || !(group.size > 0 && group.size < float.PositiveInfinity) ||
                prefab.transform.parent != null) return false;
            var pending = new HashSet<Renderer>();
            foreach (var part in prefab.GetComponentsInChildren<Component>(true))
            {
                // The finisher bakes all transforms into the vertices. Reject any
                // behaviour, collider, animator, missing script or nested LOD group.
                if (part == null || !part.gameObject.activeSelf || part.gameObject.layer != layer) return false;
                if (part.GetType() == typeof(Transform))
                {
                    var t = part.transform;
                    if (t.localPosition != Vector3.zero || t.localRotation != Quaternion.identity ||
                        t.localScale != Vector3.one) return false;
                }
                else if (part is MeshRenderer renderer) pending.Add(renderer);
                else if (!(part is MeshFilter) && part != group) return false;
            }

            var levels = group.GetLODs();
            if (levels.Length != 3 || levels[2].screenRelativeTransitionHeight != 0) return false;
            float last = 1;
            foreach (var level in levels)
            {
                float height = level.screenRelativeTransitionHeight;
                if (!(height >= 0 && height < last) || level.renderers == null || level.renderers.Length == 0) return false;
                last = height;
                Bounds bounds = default;
                int triangles = 0;
                bool first = true;
                foreach (var renderer in level.renderers)
                {
                    if (renderer == null || !pending.Remove(renderer) || !renderer.enabled || renderer.forceRenderingOff ||
                        renderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly ||
                        !renderer.TryGetComponent<MeshFilter>(out var filter)) return false;
                    var mesh = filter.sharedMesh;
                    if (mesh == null || mesh.vertexCount < 3 || mesh.subMeshCount == 0 || mesh.blendShapeCount != 0) return false;
                    var materials = renderer.sharedMaterials;
                    if (materials.Length != mesh.subMeshCount) return false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var material = materials[i];
                        uint count = mesh.GetIndexCount(i);
                        if (material == null || material.shader == null || !material.shader.isSupported ||
                            material.shader.name == "Hidden/InternalErrorShader" ||
                            mesh.GetTopology(i) != MeshTopology.Triangles || count == 0 || count % 3 != 0 ||
                            count / 3 > budget - triangles) return false;
                        triangles += (int)(count / 3);
                    }
                    if (first) bounds = mesh.bounds;
                    else bounds.Encapsulate(mesh.bounds);
                    first = false;
                }
                budget = triangles - 1;
                // All three levels must agree to within 5 mm, including the floor pivot.
                var centre = Vector3.up * (.5f * size.y);
                if (!((bounds.size - size).magnitude <= .005f && (bounds.center - centre).magnitude <= .005f)) return false;
            }
            return pending.Count == 0;
        }
    }
}
