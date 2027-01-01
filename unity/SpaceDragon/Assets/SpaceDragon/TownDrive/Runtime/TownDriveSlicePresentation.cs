using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Owned slice art only. Review ablations never restore archived
    /// v004 plants and never read or write simulation, progress or preferences.</summary>
    public sealed class TownDriveSlicePresentation : MonoBehaviour
    {
        [Serializable] sealed class Features
        {
            public bool canopy = true, backdrops = true, referencePlants = true, islands = true;
        }
        [Serializable] sealed class Evidence
        {
            public string scope = "New S0–175 enclosure presentation only. All-off is a stripped slice base, not v004: archived source plants and removed fences remain absent.";
            public bool canopy, backdrops, referencePlants, islands;
            public int canopyCount, canopyActiveCount, backdropsCount, backdropsActiveCount;
            public int referencePlantsCount, referencePlantsActiveCount, islandsCount, islandsActiveCount;
            public string[] canopyActiveRoots, backdropsActiveRoots, referencePlantsActiveRoots, islandsActiveRoots;
        }

        [SerializeField] GameObject[] canopy = Array.Empty<GameObject>();
        [SerializeField] GameObject[] backdrops = Array.Empty<GameObject>();
        [SerializeField] GameObject[] referencePlants = Array.Empty<GameObject>();
        [SerializeField] GameObject[] islands = Array.Empty<GameObject>();
        [SerializeField] Features features = new Features();

        public void Configure(GameObject[] canopyRoots, GameObject[] backdropRoots, GameObject[] referencePlantRoots, GameObject[] islandRoots)
        {
            var seen = new HashSet<GameObject>();
            foreach (var roots in new[] { canopyRoots, backdropRoots, referencePlantRoots, islandRoots })
            {
                if (roots == null) throw new ArgumentNullException(nameof(roots));
                foreach (var root in roots)
                {
                    if (root == null || root == gameObject || !root.transform.IsChildOf(transform) || !seen.Add(root))
                        throw new ArgumentException("Every art toggle must be a distinct owned descendant of TownDrive.SliceArt.Enclosure.");
                    if (root.GetComponentsInChildren<Collider>(true).Length != 0 || root.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                        throw new ArgumentException("Review art toggles may contain rendering only, never collision or runtime logic: " + root.name);
                }
            }
            foreach (var root in seen) foreach (var other in seen)
                if (root != other && root.transform.IsChildOf(other.transform))
                    throw new ArgumentException("Art toggle roots may not overlap: " + root.name);
            canopy = (GameObject[])canopyRoots.Clone(); backdrops = (GameObject[])backdropRoots.Clone();
            referencePlants = (GameObject[])referencePlantRoots.Clone(); islands = (GameObject[])islandRoots.Clone();
            features = new Features(); Apply();
        }

        void Awake() { Apply(); }

        static void Active(GameObject[] roots, bool active)
        {
            foreach (var root in roots) if (root != null) root.SetActive(active);
        }

        void Apply()
        {
            Active(canopy, features.canopy); Active(backdrops, features.backdrops);
            Active(referencePlants, features.referencePlants); Active(islands, features.islands);
        }

        string[] ActiveRoots(GameObject[] roots)
        {
            var names = new List<string>();
            foreach (var root in roots)
            {
                if (root == null || !root.activeInHierarchy) continue;
                var parts = new List<string>();
                for (var at = root.transform; at != transform; at = at.parent) parts.Add(at.name);
                parts.Reverse(); names.Add(string.Join("/", parts));
            }
            return names.ToArray();
        }

        [Preserve] public string FeatureStateJson()
        {
            var activeCanopy = ActiveRoots(canopy); var activeBackdrops = ActiveRoots(backdrops);
            var activePlants = ActiveRoots(referencePlants); var activeIslands = ActiveRoots(islands);
            return JsonUtility.ToJson(new Evidence {
                canopy = features.canopy, backdrops = features.backdrops, referencePlants = features.referencePlants, islands = features.islands,
                canopyCount = canopy.Length, canopyActiveCount = activeCanopy.Length, canopyActiveRoots = activeCanopy,
                backdropsCount = backdrops.Length, backdropsActiveCount = activeBackdrops.Length, backdropsActiveRoots = activeBackdrops,
                referencePlantsCount = referencePlants.Length, referencePlantsActiveCount = activePlants.Length, referencePlantsActiveRoots = activePlants,
                islandsCount = islands.Length, islandsActiveCount = activeIslands.Length, islandsActiveRoots = activeIslands
            });
        }

        [Preserve] public void ApplyReviewArtFeatures(string json)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var next = JsonUtility.FromJson<Features>(json);
            if (next == null) throw new ArgumentException("Expected canopy, backdrops, referencePlants and islands booleans.", nameof(json));
            features = next; Apply();
#endif
        }

        [Preserve] public void RestoreReviewArtFeatures()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            features = new Features(); Apply();
#endif
        }
    }
}
