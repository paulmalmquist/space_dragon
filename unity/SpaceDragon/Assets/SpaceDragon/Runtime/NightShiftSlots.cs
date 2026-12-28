using System;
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
            if (string.IsNullOrEmpty(name) || !NightShiftReview.Known(name) ||
                anchor == null || !anchor.gameObject.activeInHierarchy || anchor.lossyScale != Vector3.one ||
                resolve == null || originals == null || originals.Length == 0) return false;
            try
            {
                int version = NightShiftReview.Version(json, name);
                if (version == 0) return false;
                foreach (var renderer in originals)
                    if (renderer == null || !(renderer is MeshRenderer) || renderer.transform.parent != anchor ||
                        renderer.gameObject.name != name + ".v0" || renderer.isPartOfStaticBatch ||
                        !renderer.enabled || !renderer.gameObject.activeInHierarchy) return false;

                var prefab = resolve(name, version);
                // Check before Instantiate, so a script cannot run Awake even on a rejected model.
                if (!NightShiftReview.CanPlace(prefab, name, anchor.gameObject.layer)) return false;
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
    }
}
