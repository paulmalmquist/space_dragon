using System;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Only the selected scene's validated static prefabs are serialized.
    /// No Resources lookup or runtime source-file dependency.</summary>
    [DisallowMultipleComponent]
    public sealed class NightShiftModels : MonoBehaviour
    {
        [SerializeField] private string manifest;
        [SerializeField] private GameObject[] prefabs;
        [NonSerialized] private readonly System.Collections.Generic.HashSet<string> logged = new();

#if UNITY_EDITOR
        public void Configure(string json, GameObject[] models)
        {
            manifest = json;
            prefabs = models;
        }
#endif

        private GameObject Resolve(string slot, int version)
        {
            if (version != 1 || prefabs == null) return null;
            string key = slot + ".v1";
            foreach (var model in prefabs)
                if (model != null && model.name == key) return model;
            return null;
        }

        public bool Has(string slot)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // A baseline SlotPhoto run must not inherit an all-on trial from scene generation.
            if (SlotPhoto.Active) return false;
#endif
            return NightShiftReview.Selected == null && Resolve(slot, 1) != null;
        }

        internal bool ApplyFurniture(string slot, Transform anchor, Renderer[] originals, ref NightShiftSlots.Swap swap) =>
            Has(slot) && NightShiftSlots.TryApply(manifest, slot, anchor, originals, Resolve, ref swap);

        // The caller supplies only the isolated furniture, stock NPC or fighter.
        // Existing LOD groups reference the renderers directly and survive a reparent.
        public NightShiftSlots.Swap Apply(string slot, Transform parent, Vector3 position, float yaw,
            MeshRenderer[] originals)
        {
            if (!Has(slot) || parent == null || originals == null || originals.Length == 0) return null;
            foreach (var renderer in originals)
                if (renderer == null || renderer.isPartOfStaticBatch || renderer.transform == parent ||
                    !renderer.transform.IsChildOf(parent) || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    return null;

            var anchor = new GameObject(slot) { layer = originals[0].gameObject.layer }.transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = position;
            anchor.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var renderer in originals)
            {
                renderer.transform.SetParent(anchor, true);
                renderer.name = slot + ".v0";
            }
            NightShiftSlots.Swap swap = null;
            bool applied = NightShiftSlots.TryApply(manifest, slot, anchor, originals, Resolve, ref swap);
            if (!applied)
                Debug.LogWarning("SPACE_DRAGON_MODEL_FALLBACK " + slot);
            else if (logged.Add(slot))
                Debug.Log("SPACE_DRAGON_MODEL_ACTIVE " + slot + ".v1");
            return swap;
        }
    }
}
