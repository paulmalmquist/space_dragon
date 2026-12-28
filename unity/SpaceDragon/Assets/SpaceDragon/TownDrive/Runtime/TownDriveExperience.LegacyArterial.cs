using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // The home GLB also contains a straight, 262 m piece of old Hypoluxo
        // Road. Its curbs and footpath cross the new eastbound travel lanes.
        // Preserve the near-home portions of these shared meshes and leave
        // the imported originals intact for the original route.
        void TrimLegacyArterial(Transform home)
        {
            const float junctionZ = -275f;
            int removed = 0;
            foreach (var filter in home.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (!mesh || mesh.subMeshCount != 1) continue;
                string id = filter.name;
                if (!id.StartsWith("drive.home.authored.", StringComparison.Ordinal)) continue;
                if (!id.Contains("curb") && !id.Contains("concrete") && !id.Contains("median-grass") &&
                    !id.Contains("asphalt") && !id.Contains("paint-white")) continue;
                if (!mesh.isReadable)
                {
                    Debug.LogWarning($"Town Drive cannot trim unreadable home surface {id}", this);
                    continue;
                }

                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                var keep = new List<int>(indices.Length);
                var world = filter.transform.localToWorldMatrix;
                bool PastJunction(int i) => world.MultiplyPoint3x4(vertices[indices[i]]).z < junctionZ;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    if (PastJunction(i) && PastJunction(i+1) && PastJunction(i+2)) continue;
                    keep.Add(indices[i]); keep.Add(indices[i+1]); keep.Add(indices[i+2]);
                }
                if (keep.Count == indices.Length) continue;
                removed += (indices.Length - keep.Count) / 3;
                var retained = Instantiate(mesh);
                retained.SetTriangles(keep, 0);
                filter.sharedMesh = retained;
                mapAssets.Add(retained);
            }
            Debug.Log($"Town Drive mapped junction | removed {removed} legacy road triangles", this);
        }
    }
}
