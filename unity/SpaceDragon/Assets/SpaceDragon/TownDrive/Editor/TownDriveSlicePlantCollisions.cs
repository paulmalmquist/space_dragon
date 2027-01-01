using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SpaceDragon.TownDrive.Editor
{
    public static partial class TownDriveProject
    {
        public const string SlicePlantCollisionReceipt = "Builds/town-drive-slice-plant-collisions-receipt.json";
        static readonly string[] SliceRemovedTrunkIds = {
            "palm.49", "palm.119", "palm.145", "palm.167", "palm.4369", "tree.72.1", "tree.144.-1"
        };
        [Serializable] public sealed class SlicePlantCollisionChange
        {
            public string sourceObstacleId, plantId;
            public string[] sourcePlantIds;
            public bool beforePresent, afterPresent;
            public DriveObstacle beforeProxy, afterProxy;
        }
        [Serializable] public sealed class SlicePlantCollisionEvidence
        {
            public string result = "Succeeded", scope, routeSha256, sourceManifestSha256, sliceArtReceiptSha256;
            public int stage, beforeCount, afterCount, preservedCount;
            public SlicePlantCollisionChange[] changes;
        }

        // This replaces art-owned obstacle DATA in Editor Setup only. The
        // simulation, vehicle parameters, route, closure and traffic logic are
        // untouched. Unlisted obstacle values and relative order stay exact.
        public static void ApplySlicePlantCollisions(List<DriveObstacle> obstacles)
        {
            if (SliceStage < 3) return;
            if (obstacles == null) throw new ArgumentNullException(nameof(obstacles));
            var manifest = LoadManifest(); var spans = LoadSliceSpans();
            var route = new DriveRoute(JsonUtility.FromJson<TownDriveData>(File.ReadAllText(DataPath)).route);
            var art = JsonUtility.FromJson<SliceEvidence>(File.ReadAllText(SliceArtReceipt));
            string routeHash = HashFile(DataPath), manifestHash = HashFile(ManifestPath);
            if (art.result != "Succeeded" || art.stage != SliceStage || art.routeSha256 != routeHash || art.sourceManifestSha256 != manifestHash)
                throw new InvalidDataException("Plant collision reconciliation requires the current slice enclosure receipt.");
            var hidden = new HashSet<string>(art.hiddenSourcePlantIds);
            var removals = new List<SlicePlantCollisionChange>();
            foreach (var obstacle in manifest.obstacles)
            {
                bool palm = obstacle.id.StartsWith("palm.", StringComparison.Ordinal), tree = obstacle.id.StartsWith("tree.", StringComparison.Ordinal);
                if (!palm && !tree) continue;
                if (!SliceOverridesPlant(route, new Vector3((float)obstacle.x, 0, (float)obstacle.z), spans)) continue;
                var parts = manifest.vegetationInstances.Where(part => part.assetId == (palm ? "vegetation-palm" : "vegetation-canopy") &&
                    Math.Abs(part.position.x - obstacle.x) < .0001 && Math.Abs(part.position.z - obstacle.z) < .0001).ToArray();
                if (parts.Length == 0 || parts.Any(part => !hidden.Contains(part.id)))
                    throw new InvalidDataException("Scoped trunk proxy lacks a fully hidden original plant: " + obstacle.id);
                var original = obstacles.Where(item => item.id == obstacle.id).ToArray();
                if (original.Length != 1 || original[0].x != obstacle.x || original[0].z != obstacle.z || original[0].radius != obstacle.radius)
                    throw new InvalidDataException("Original trunk obstacle data changed before reconciliation: " + obstacle.id);
                removals.Add(new SlicePlantCollisionChange { sourceObstacleId = obstacle.id, sourcePlantIds = parts.Select(part => part.id).ToArray(),
                    beforePresent = true, beforeProxy = obstacle, afterPresent = false });
            }
            if (removals.Count != 7 || !new HashSet<string>(removals.Select(item => item.sourceObstacleId)).SetEquals(SliceRemovedTrunkIds))
                throw new InvalidDataException("Only the independently audited seven hidden source trunks may be replaced.");
            var removedIds = new HashSet<string>(SliceRemovedTrunkIds);
            var retained = obstacles.Where(item => !removedIds.Contains(item.id)).ToList();
            var additions = new List<SlicePlantCollisionChange>();
            var usedIds = new HashSet<string>(obstacles.Select(item => item.id));
            foreach (var span in spans) foreach (var plant in span.plants ?? Array.Empty<SlicePlant>())
            {
                float radius = plant.collisionRadius;
                if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0) throw new InvalidDataException("Invalid trunk radius: " + plant.id);
                if (radius == 0) continue;
                float allowed = plant.kind == "canopy" ? .5f : plant.kind == "royal-palm" ? .24f : plant.kind == "fan-palm" ? .28f : 0;
                if (allowed == 0 || Math.Abs(radius - allowed) > .000001) throw new InvalidDataException("Unapproved art trunk radius: " + plant.id);
                var position = SlicePosition(route, plant.s, plant.offset, plant.along);
                if (!SliceOverridesPlant(route, position, spans)) throw new InvalidDataException("New trunk proxy escaped the slice: " + plant.id);
                string id = "slice.plant." + plant.id;
                if (!usedIds.Add(id)) throw new InvalidDataException("Repeated slice plant obstacle identity: " + id);
                additions.Add(new SlicePlantCollisionChange { plantId = plant.id, sourcePlantIds = Array.Empty<string>(), beforePresent = false,
                    afterPresent = true, afterProxy = new DriveObstacle { id = id, x = position.x, z = position.z, radius = radius } });
            }
            var report = new SlicePlantCollisionEvidence { stage = SliceStage, routeSha256 = routeHash, sourceManifestSha256 = manifestHash,
                sliceArtReceiptSha256 = HashFile(SliceArtReceipt), beforeCount = obstacles.Count, preservedCount = retained.Count,
                afterCount = retained.Count + additions.Count, changes = removals.Concat(additions).ToArray(),
                scope = "SD-088 art/collision accompaniment only: remove exactly seven audited invisible original trunk circles, then append explicitly authored nonzero-radius new trunks. Removal and addition records are separate, not an invented one-to-one plant correspondence. All other obstacle values and relative order remain exact; route, source manifest, closures, houses, vehicle/traffic/pedestrian logic and saves are unchanged." };
            retained.AddRange(additions.Select(change => change.afterProxy));
            obstacles.Clear(); obstacles.AddRange(retained);
            Directory.CreateDirectory("Builds"); File.WriteAllText(SlicePlantCollisionReceipt, JsonUtility.ToJson(report, true));
        }
    }
}
