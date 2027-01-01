using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.TownDrive.Runtime;
using UnityEditor;
using UnityEngine;

namespace SpaceDragon.TownDrive.Editor.Tests
{
    public sealed partial class TownDriveSceneTests
    {
        [Test]
        public void SliceTrunkCollisionDataFollowsAuthoredPlantsAndPreservesEveryOtherObstacle()
        {
            var data = JsonUtility.FromJson<TownDriveData>(File.ReadAllText(TownDriveProject.DataPath));
            var closureIds = new HashSet<string>(data.closureObstacles.Select(item => item.id));
            var original = manifest.obstacles.Where(item => !closureIds.Contains(item.id)).ToList();
            foreach (var parked in manifest.parkedVehicles) foreach (double along in new[] { -1.1, 0, 1.1 })
                original.Add(new DriveObstacle { id = parked.id, x = parked.x + Math.Sin(parked.yaw) * along,
                    z = parked.z + Math.Cos(parked.yaw) * along, radius = .9 });
            var binding = new SerializedObject(Node("TownDriveRuntime").GetComponent<TownDriveExperience>()).FindProperty("sceneObstacles");
            Assert.That(binding, Is.Not.Null, "Inspect the actual serialized obstacle array consumed by the runtime.");
            var actual = new List<DriveObstacle>();
            for (int i = 0; i < binding.arraySize; i++)
            {
                var item = binding.GetArrayElementAtIndex(i);
                actual.Add(new DriveObstacle { id = item.FindPropertyRelative("id").stringValue, x = item.FindPropertyRelative("x").doubleValue,
                    z = item.FindPropertyRelative("z").doubleValue, radius = item.FindPropertyRelative("radius").doubleValue });
            }
            if (TownDriveProject.SliceStage < 3)
            {
                Assert.That(actual.Count, Is.EqualTo(original.Count));
                for (int i = 0; i < original.Count; i++) AssertSamePlantObstacle(actual[i], original[i]);
                return;
            }

            // This audited allowlist is independent of the generator and receipt.
            var removedIds = new HashSet<string>(new[] { "palm.49", "palm.119", "palm.145", "palm.167", "palm.4369", "tree.72.1", "tree.144.-1" });
            var spans = TownDriveProject.LoadSliceSpans();
            var art = JsonUtility.FromJson<TownDriveProject.SliceEvidence>(File.ReadAllText(TownDriveProject.SliceArtReceipt));
            var report = JsonUtility.FromJson<TownDriveProject.SlicePlantCollisionEvidence>(File.ReadAllText(TownDriveProject.SlicePlantCollisionReceipt));
            Assert.That(report.result, Is.EqualTo("Succeeded")); Assert.That(report.stage, Is.EqualTo(TownDriveProject.SliceStage));
            Assert.That(report.routeSha256, Is.EqualTo("4c5eba111e226ffd53daf5dfe7ca68274eb1b643d58fb4c6955e863e401c47ff"));
            Assert.That(TownDriveProject.HashFile(TownDriveProject.DataPath), Is.EqualTo(report.routeSha256));
            Assert.That(report.sourceManifestSha256, Is.EqualTo(TownDriveProject.HashFile(TownDriveProject.ManifestPath)));
            Assert.That(report.sliceArtReceiptSha256, Is.EqualTo(TownDriveProject.HashFile(TownDriveProject.SliceArtReceipt)));
            var removedRecords = report.changes.Where(change => change.beforePresent).ToArray();
            var addedRecords = report.changes.Where(change => change.afterPresent).ToArray();
            Assert.That(removedRecords.Length, Is.EqualTo(7));
            Assert.That(removedRecords.Select(change => change.sourceObstacleId), Is.EquivalentTo(removedIds));
            foreach (string id in removedIds)
            {
                var source = original.Single(item => item.id == id);
                AssertReferenceSlicePosition(new Vector3((float)source.x, 0, (float)source.z), data.route, spans, id);
                var asset = id.StartsWith("palm.", StringComparison.Ordinal) ? "vegetation-palm" : "vegetation-canopy";
                var parts = manifest.vegetationInstances.Where(part => part.assetId == asset &&
                    Math.Abs(part.position.x - source.x) < .0001 && Math.Abs(part.position.z - source.z) < .0001).ToArray();
                Assert.That(parts.Length, Is.EqualTo(asset == "vegetation-palm" ? 4 : 3));
                foreach (var part in parts)
                {
                    Assert.That(art.hiddenSourcePlantIds, Does.Contain(part.id));
                    Assert.That(Node("TownDrive.PlantPart." + part.id).gameObject.activeSelf, Is.False);
                }
                var recorded = removedRecords.Single(change => change.sourceObstacleId == id);
                Assert.That(recorded.afterPresent, Is.False); AssertSamePlantObstacle(recorded.beforeProxy, source);
                Assert.That(recorded.sourcePlantIds, Is.EquivalentTo(parts.Select(part => part.id)));
                Assert.That(actual.Any(item => item.id == id), Is.False, "An invisible original trunk must not block driving.");
            }

            var retained = original.Where(item => !removedIds.Contains(item.id)).ToArray();
            var plants = spans.SelectMany(span => span.plants ?? Array.Empty<TownDriveProject.SlicePlant>()).Where(plant => plant.collisionRadius > 0).ToArray();
            Assert.That(actual.Count, Is.EqualTo(retained.Length + plants.Length));
            Assert.That(report.beforeCount, Is.EqualTo(original.Count)); Assert.That(report.afterCount, Is.EqualTo(actual.Count));
            Assert.That(report.preservedCount, Is.EqualTo(retained.Length)); Assert.That(addedRecords.Length, Is.EqualTo(plants.Length));
            Assert.That(report.changes.Length, Is.EqualTo(7 + plants.Length));
            for (int i = 0; i < retained.Length; i++) AssertSamePlantObstacle(actual[i], retained[i]);
            for (int i = 0; i < plants.Length; i++)
            {
                var plant = plants[i]; var proxy = actual[retained.Length + i];
                var position = IndependentSlicePlantPosition(data.route, plant);
                float radius = plant.kind == "canopy" ? .5f : plant.kind == "royal-palm" ? .24f : plant.kind == "fan-palm" ? .28f : 0;
                Assert.That(radius, Is.GreaterThan(0), "Hedges and cards are not trunk obstacles.");
                Assert.That(plant.collisionRadius, Is.EqualTo(radius)); Assert.That(proxy.radius, Is.EqualTo((double)radius));
                Assert.That(proxy.id, Is.EqualTo("slice.plant." + plant.id));
                Assert.That(proxy.x, Is.EqualTo(position.x).Within(.0001)); Assert.That(proxy.z, Is.EqualTo(position.z).Within(.0001));
                AssertReferenceSlicePosition(position, data.route, spans, plant.id);
                var root = Node(plant.id);
                Assert.That(root.parent.parent.name, Is.EqualTo("TownDrive.SliceArt.Enclosure"));
                Assert.That(root.gameObject.activeSelf, Is.True);
                if (plant.kind == "canopy")
                {
                    // Reused source canopy parts carry the position; their
                    // grouping transform intentionally stays at identity.
                    var parts = root.GetComponentsInChildren<LODGroup>(true);
                    Assert.That(parts, Is.Not.Empty);
                    foreach (var part in parts) Assert.That(Vector3.Distance(part.transform.position, position), Is.LessThan(.0001f));
                }
                else Assert.That(Vector3.Distance(root.position, position), Is.LessThan(.0001f));
                var recorded = addedRecords.Single(change => change.plantId == plant.id);
                Assert.That(recorded.beforePresent, Is.False); Assert.That(recorded.sourcePlantIds, Is.Empty);
                AssertSamePlantObstacle(recorded.afterProxy, proxy);
            }
            Assert.That(receipt.sceneObstacles, Is.EqualTo(actual.Count));
        }

        static void AssertSamePlantObstacle(DriveObstacle actual, DriveObstacle expected)
        {
            Assert.That(actual.id, Is.EqualTo(expected.id)); Assert.That(actual.x, Is.EqualTo(expected.x), expected.id);
            Assert.That(actual.z, Is.EqualTo(expected.z), expected.id); Assert.That(actual.radius, Is.EqualTo(expected.radius), expected.id);
        }

        static Vector3 IndependentSlicePlantPosition(DriveRouteData route, TownDriveProject.SlicePlant plant)
        {
            // Independent interpolation from immutable route samples, without
            // calling the renderer's SlicePosition or DriveRoute helpers.
            Assert.That(plant.s, Is.InRange(0, 175));
            int index = 0;
            while (index + 1 < route.samples.Length - 1 && route.samples[index + 1].s <= plant.s) index++;
            var a = route.samples[index]; var b = route.samples[index + 1];
            double t = (plant.s - a.s) / (b.s - a.s), dx = b.x - a.x, dz = b.z - a.z, length = Math.Sqrt(dx * dx + dz * dz);
            return new Vector3((float)(a.x + dx * t + dz / length * plant.offset + dx / length * plant.along), 0,
                (float)(a.z + dz * t - dx / length * plant.offset + dz / length * plant.along));
        }
    }
}
