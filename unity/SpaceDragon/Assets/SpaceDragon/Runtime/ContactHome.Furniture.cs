using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class ContactHome
    {
        private sealed class FurniturePart
        {
            public Transform Anchor;
            public Renderer[] Original;
            public NightShiftSlots.Swap Current;
        }

        private readonly List<FurniturePart> furniture = new List<FurniturePart>(5);

        // Floor pivots from tools/night_shift/briefs.json. glTFast keeps local +Z
        // facing forward. The original meshes use room coordinates, so reparent
        // without moving them. The live screen, room and colliders stay separate.
        internal GameObject AnchorFurniture(string slot, GameObject original, Transform parent = null, bool second = false)
        {
            Vector3 at, forward;
            switch (slot)
            {
                case "home.sofa":
                    at = new Vector3(-4.6f, .087f, -1.804f);
                    forward = Vector3.forward;
                    break;
                case "home.tv":
                    at = new Vector3(-7.2315f, .08f, -.35f);
                    forward = Vector3.right;
                    break;
                case "home.desk":
                    at = new Vector3(-4, .08f, 1);
                    forward = Vector3.back;
                    break;
                case "home.shelves":
                    at = new Vector3(second ? -1.95f : -6.05f, .08f, 2.75175f);
                    forward = Vector3.back;
                    break;
                default: throw new System.ArgumentOutOfRangeException(nameof(slot));
            }
            var anchor = new GameObject(slot).transform;
            anchor.SetParent(parent ?? transform, false);
            anchor.localPosition = at;
            anchor.localRotation = Quaternion.LookRotation(forward);
            original.transform.SetParent(anchor, true);
            furniture.Add(new FurniturePart { Anchor = anchor, Original = new[] { original.GetComponent<Renderer>() } });
            return anchor.gameObject;
        }

        // Retain the shared floor pivots and restore both shelves if either fails.
        internal void ApplyTrialFurniture(NightShiftModels models)
        {
            RestoreFurniture();
            foreach (var item in furniture)
            {
                if (item.Anchor == null || !models.Has(item.Anchor.name)) continue;
                if (!models.ApplyFurniture(item.Anchor.name, item.Anchor, item.Original, ref item.Current))
                {
                    RestoreFurniture();
                    Debug.LogWarning("SPACE_DRAGON_MODEL_FALLBACK " + item.Anchor.name);
                    return;
                }
            }
        }

        private void RestoreFurniture()
        {
            foreach (var item in furniture)
            {
                item.Current?.Restore();
                item.Current = null;
            }
        }

        // Only one slot is compared at a time. Both bookshelves must switch or
        // neither does. Never turn a hidden wall back on to force a replacement.
        internal bool TryReviewFurniture(string slot, string manifest, System.Func<string, int, GameObject> resolve)
        {
            RestoreFurniture();
            if (string.IsNullOrEmpty(manifest)) return false;
            LateUpdate(); // Refresh culling if the review camera just moved.
            int applied = 0;
            foreach (var item in furniture)
            {
                if (item.Anchor == null || item.Anchor.name != slot) continue;
                if (!NightShiftSlots.TryApply(manifest, slot, item.Anchor, item.Original, resolve, ref item.Current)) break;
                applied++;
            }
            if (applied == (slot == "home.shelves" ? 2 : 1)) return true;
            RestoreFurniture();
            return false;
        }

        // Identical 16:9 views for v0 and the candidate, using the gameplay lens.
        internal static bool TryFurnitureView(string slot, out Vector3 eye, out Vector3 target)
        {
            switch (slot)
            {
                case "home.sofa":
                    eye = new Vector3(-6.29f, 1.42f, 1.09f);
                    target = new Vector3(-4.6f, .56f, -1.804f);
                    return true;
                case "home.tv":
                    eye = new Vector3(-3.98f, 1.35f, -.74f);
                    target = new Vector3(-7.23f, 1.1f, -.35f);
                    return true;
                case "home.desk":
                    eye = new Vector3(-4.8f, 1.63f, -2.24f);
                    target = new Vector3(-4, .875f, 1);
                    return true;
                case "home.shelves":
                    eye = new Vector3(-4.58f, 2.05f, -2.18f);
                    target = new Vector3(-4, 1.27f, 2.75175f);
                    return true;
                default:
                    eye = target = default;
                    return false;
            }
        }
    }
}
