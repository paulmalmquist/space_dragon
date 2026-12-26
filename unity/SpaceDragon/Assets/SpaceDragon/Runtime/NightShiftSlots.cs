using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Opt-in presentation only. No implicit asset lookup or game state.
    /// Give each instance its own handle, even when two anchors share a slot.
    /// </summary>
    public static class NightShiftSlots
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

        private static int Version(string json, string name)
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

        public sealed class Swap : IDisposable
        {
            private GameObject model;
            public GameObject Model => model;
            private readonly Renderer[] originals;

            internal Swap(GameObject model, Renderer[] originals)
            {
                this.model = model;
                this.originals = (Renderer[])originals.Clone();
            }

            private bool restored;
            public void Restore()
            {
                if (restored) return;
                restored = true;
                foreach (var renderer in originals)
                    if (renderer != null) renderer.enabled = true;
                if (model == null) return;
                model.SetActive(false);
                if (Application.isPlaying) Object.Destroy(model);
                else Object.DestroyImmediate(model);
                model = null;
            }

            public void Dispose() => Restore();
        }

        /// <summary>
        /// Reapplying always restores version zero first. Only pass deliberately
        /// split MeshRenderer children named "&lt;slot&gt;.v0", never a room batch.
        /// Resolve an imported prefab asset, with orientation owned by the anchor.
        /// </summary>
        public static bool TryApply(string json, string name, Transform anchor, Renderer[] originals,
            Func<string, int, GameObject> resolve, ref Swap current)
        {
            current?.Restore();
            current = null;
            if (string.IsNullOrEmpty(name) || !Sizes.TryGetValue(name, out var size) ||
                anchor == null || !anchor.gameObject.activeInHierarchy || anchor.lossyScale != Vector3.one ||
                resolve == null || originals == null || originals.Length == 0) return false;
            try
            {
                int version = Version(json, name);
                if (version == 0) return false;
                foreach (var renderer in originals)
                    if (renderer == null || !(renderer is MeshRenderer) || renderer.transform.parent != anchor ||
                        renderer.gameObject.name != name + ".v0" || renderer.isPartOfStaticBatch ||
                        !renderer.enabled || !renderer.gameObject.activeInHierarchy) return false;

                var prefab = resolve(name, version);
                // Check before Instantiate, so a script cannot run Awake even on a rejected model.
                int budget = name == "home.tv" || name == "home.shelves" ? 10000 : 25000;
                if (prefab == null || prefab.scene.IsValid() || !Valid(prefab, size, anchor.gameObject.layer, budget)) return false;
                var model = Object.Instantiate(prefab, anchor, false);
                if (model == null) return false;
                current = new Swap(model, originals);
                foreach (var renderer in originals) renderer.enabled = false;
                return true;
            }
            catch (Exception error)
            {
                current?.Restore();
                current = null;
                Debug.LogWarning($"Night shift kept {name} at version 0. {error.Message}");
                return false;
            }
        }

        private static bool SupportsShader(Shader shader)
        {
            if (shader == null || shader.name == "Hidden/InternalErrorShader") return false;
#if UNITY_EDITOR
            // Setup runs with -nographics. Only a graphics device can answer this
            // query. Every actual swap in play (Editor or player) must still pass it.
            if (!Application.isPlaying && SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return true;
#endif
            return shader.isSupported;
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
                        if (material == null || !SupportsShader(material.shader) ||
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
