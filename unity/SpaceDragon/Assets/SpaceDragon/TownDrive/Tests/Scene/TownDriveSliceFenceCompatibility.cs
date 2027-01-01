using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SpaceDragon.TownDrive.Editor.Tests
{
    public sealed partial class TownDriveSceneTests
    {
        // Intentionally deserialize an independent test contract. A producer's
        // claimed count alone must never waive the original geometry inventory.
        [Serializable] sealed class FenceInventoryReceipt
        {
            public string result, routeSha256, sourceManifestSha256, sourceAssetId;
            public int stage, changedRenderers, removedRailBoxes, removedPosts, removedTriangles;
            public FenceInventoryMesh[] meshes;
        }
        [Serializable] sealed class FenceInventoryMesh
        {
            public string rendererPath, archivePath, sourceAsset, sourceGuid, sourceMeshName, derivativeAsset, derivativeGuid;
            public long sourceFileId, derivativeFileId;
            public int sourceVertices, sourceTriangles, derivedTriangles;
            public float[] worldMatrix;
            public string vertexDataSha256, beforeGeometrySha256, afterGeometrySha256, outsideBeforeSha256, outsideAfterSha256;
            public FenceInventoryComponent[] removed;
        }
        [Serializable] sealed class FenceInventoryComponent
        {
            public string kind;
            public int subMesh;
            public int[] triangleOffsets;
            public Bounds worldBounds;
            public float centerS, distance;
        }

        int ValidateSliceFenceTriangleRemovalForLegacyInventory()
        {
            const string path = "Builds/town-drive-slice-fences-receipt.json";
            Assert.That(File.Exists(path), Is.True, "Stage3+ fence removal needs a separate, current receipt.");
            var report = JsonUtility.FromJson<FenceInventoryReceipt>(File.ReadAllText(path));
            Assert.That(report.result, Is.EqualTo("Succeeded")); Assert.That(report.stage, Is.EqualTo(TownDriveProject.SliceStage));
            Assert.That(report.sourceAssetId, Is.EqualTo("home-neighborhood"), "No other imported asset may use this count adjustment.");
            Assert.That(report.routeSha256, Is.EqualTo("4c5eba111e226ffd53daf5dfe7ca68274eb1b643d58fb4c6955e863e401c47ff"));
            Assert.That(report.sourceManifestSha256, Is.EqualTo(TownDriveProject.HashFile(TownDriveProject.ManifestPath)));
            Assert.That(report.meshes, Is.Not.Null);
            Assert.That(report.changedRenderers, Is.EqualTo(report.meshes.Length));
            Assert.That(report.changedRenderers, Is.GreaterThan(0), "This slice contains recognizable rail fences; an empty receipt cannot waive the removal check.");
            Assert.That(report.meshes.Select(mesh => mesh.rendererPath).Distinct().Count(), Is.EqualTo(report.meshes.Length));
            Assert.That(report.meshes.Select(mesh => mesh.archivePath).Distinct().Count(), Is.EqualTo(report.meshes.Length));
            var world = Node("TownDrive.World"); var sourceRoot = Node("TownDrive.Asset.home-neighborhood");
            var archiveRoot = Node("TownDrive.SliceFenceRollback");
            Assert.That(archiveRoot.parent, Is.EqualTo(world)); Assert.That(archiveRoot.CompareTag("EditorOnly"), Is.True);
            Assert.That(archiveRoot.gameObject.activeSelf, Is.False);
            Assert.That(archiveRoot.GetComponentsInChildren<Component>(true).All(component => component is Transform || component is MeshFilter || component is MeshRenderer), Is.True,
                "Fence rollback may contain presentation data only, never collision or runtime behavior.");
            var route = JsonUtility.FromJson<ReferenceSliceRouteEnvelope>(File.ReadAllText(TownDriveProject.DataPath)).route;
            var spans = TownDriveProject.LoadSliceSpans(); int removedTriangles = 0, rails = 0, posts = 0;
            foreach (var change in report.meshes)
            {
                Assert.That(change.rendererPath, Does.StartWith("TownDrive.Asset.home-neighborhood/"));
                var node = world.Find(change.rendererPath); Assert.That(node, Is.Not.Null); Assert.That(node.IsChildOf(sourceRoot), Is.True);
                Assert.That(node.name, Does.StartWith("drive.development."));
                bool mappedLot = false;
                for (var ancestor = node; ancestor != sourceRoot; ancestor = ancestor.parent)
                {
                    Assert.That(ancestor.CompareTag("EditorOnly"), Is.False);
                    mappedLot |= ancestor.name.StartsWith("drive.home.mapped-lots.", StringComparison.Ordinal);
                }
                Assert.That(mappedLot, Is.True, "Only source mapped-lot fence geometry qualifies.");
                var renderer = node.GetComponent<MeshRenderer>(); var filter = node.GetComponent<MeshFilter>();
                Assert.That(renderer, Is.Not.Null); Assert.That(filter, Is.Not.Null);
                Assert.That(node.GetComponent<Collider>(), Is.Null);
                var archive = world.Find(change.archivePath); Assert.That(archive, Is.Not.Null); Assert.That(archive.IsChildOf(archiveRoot), Is.True);
                Assert.That(archive.CompareTag("EditorOnly"), Is.True); Assert.That(archive.gameObject.activeSelf, Is.False);
                var source = FenceInventoryMeshAt(change.sourceAsset, change.sourceGuid, change.sourceFileId);
                var derived = FenceInventoryMeshAt(change.derivativeAsset, change.derivativeGuid, change.derivativeFileId);
                Assert.That(source, Is.Not.Null); Assert.That(derived, Is.Not.Null); Assert.That(derived, Is.Not.SameAs(source));
                Assert.That(archive.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(source)); Assert.That(filter.sharedMesh, Is.SameAs(derived));
                CollectionAssert.AreEqual(archive.GetComponent<MeshRenderer>().sharedMaterials, renderer.sharedMaterials);
                Assert.That(source.name, Is.EqualTo(change.sourceMeshName));
                AssertFenceMeshIdentity(source, change.sourceGuid, change.sourceFileId); AssertFenceMeshIdentity(derived, change.derivativeGuid, change.derivativeFileId);
                Assert.That(change.worldMatrix.Length, Is.EqualTo(16));
                for (int index = 0; index < 16; index++)
                    Assert.That(node.localToWorldMatrix[index], Is.EqualTo(change.worldMatrix[index]).Within(.0001f), "Fence owner transform must stay unchanged.");
                Assert.That(source.vertexCount, Is.EqualTo(change.sourceVertices)); Assert.That(derived.vertexCount, Is.EqualTo(source.vertexCount));
                var originalVertices = source.vertices;
                CollectionAssert.AreEqual(originalVertices, derived.vertices); CollectionAssert.AreEqual(source.normals, derived.normals);
                CollectionAssert.AreEqual(source.GetVertexAttributes(), derived.GetVertexAttributes());
                CollectionAssert.AreEqual(source.tangents, derived.tangents); CollectionAssert.AreEqual(source.colors, derived.colors);
                CollectionAssert.AreEqual(source.boneWeights, derived.boneWeights); CollectionAssert.AreEqual(source.bindposes, derived.bindposes);
                Assert.That(source.blendShapeCount, Is.Zero); Assert.That(derived.blendShapeCount, Is.Zero);
                Assert.That(derived.indexFormat, Is.EqualTo(source.indexFormat)); Assert.That(derived.subMeshCount, Is.EqualTo(source.subMeshCount));
                for (int channel = 0; channel < 8; channel++)
                {
                    var originalUvs = new List<Vector4>(); var resultUvs = new List<Vector4>();
                    source.GetUVs(channel, originalUvs); derived.GetUVs(channel, resultUvs); CollectionAssert.AreEqual(originalUvs, resultUvs, "Only fence triangle indices may change, never UV" + channel);
                }
                Assert.That(change.outsideAfterSha256, Is.EqualTo(change.outsideBeforeSha256));
                var offsets = Enumerable.Range(0, source.subMeshCount).ToDictionary(index => index, _ => new HashSet<int>());
                int perMeshRemoval = 0;
                Assert.That(change.removed, Is.Not.Null.And.Not.Empty);
                foreach (var component in change.removed)
                {
                    Assert.That(component.subMesh, Is.InRange(0, source.subMeshCount - 1));
                    Assert.That(component.triangleOffsets.Length, Is.EqualTo(12)); Assert.That(component.triangleOffsets.Distinct().Count(), Is.EqualTo(12));
                    var triangles = source.GetTriangles(component.subMesh); var points = new List<Vector3>();
                    foreach (int offset in component.triangleOffsets)
                    {
                        Assert.That(offset % 3, Is.Zero); Assert.That(offset, Is.InRange(0, triangles.Length - 3));
                        Assert.That(offsets[component.subMesh].Add(offset), Is.True, "No source triangle may be counted twice.");
                        for (int corner = 0; corner < 3; corner++)
                        {
                            Vector3 point = node.TransformPoint(originalVertices[triangles[offset + corner]]);
                            if (!points.Any(existing => Vector3.Distance(existing, point) < .0001f)) points.Add(point);
                        }
                    }
                    Assert.That(points.Count, Is.EqualTo(8), "Each removal must be a complete twelve-triangle box, not an arbitrary surface subset.");
                    foreach (var point in points) AssertReferenceSlicePosition(point, route, spans, change.rendererPath);
                    var bounds = new Bounds(points[0], Vector3.zero); foreach (var point in points) bounds.Encapsulate(point);
                    Assert.That(Vector3.Distance(bounds.center, component.worldBounds.center), Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(bounds.size, component.worldBounds.size), Is.LessThan(.001f));
                    Assert.That(points.All(point => Math.Abs(point.y - bounds.min.y) < .002f || Math.Abs(point.y - bounds.max.y) < .002f), Is.True);
                    var bottom = points.Where(point => Math.Abs(point.y - bounds.min.y) < .001f).ToArray(); Assert.That(bottom.Length, Is.EqualTo(4));
                    var lengths = new List<float>();
                    for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) lengths.Add(Vector3.Distance(bottom[a], bottom[b]));
                    lengths.Sort();
                    Assert.That(lengths[0], Is.EqualTo(lengths[1]).Within(.003f)); Assert.That(lengths[2], Is.EqualTo(lengths[3]).Within(.003f));
                    Assert.That(lengths[4], Is.EqualTo(lengths[5]).Within(.003f));
                    Assert.That(lengths[4] * lengths[4], Is.EqualTo(lengths[0] * lengths[0] + lengths[2] * lengths[2]).Within(.02f));
                    var material = renderer.sharedMaterials[component.subMesh]; Assert.That(material, Is.Not.Null);
                    if (component.kind == "rail")
                    {
                        Assert.That(material.name, Does.StartWith("drive.pbr.paint-white"));
                        rails++; Assert.That(bounds.size.y, Is.EqualTo(.12f).Within(.015f)); Assert.That(lengths[0], Is.EqualTo(.10f).Within(.015f));
                        Assert.That(lengths[2], Is.GreaterThanOrEqualTo(2f - .015f));
                        Assert.That(Math.Min(Math.Abs(bounds.center.y - .43f), Math.Abs(bounds.center.y - .94f)), Is.LessThan(.015f));
                    }
                    else
                    {
                        Assert.That(component.kind, Is.EqualTo("post")); posts++;
                        Assert.That(material.name, Does.StartWith("drive.pbr.curb"));
                        Assert.That(bounds.size.y, Is.EqualTo(1.24f).Within(.015f)); Assert.That(bounds.center.y, Is.EqualTo(.62f).Within(.015f));
                        Assert.That(lengths[0], Is.EqualTo(.14f).Within(.015f)); Assert.That(lengths[2], Is.EqualTo(.14f).Within(.015f));
                    }
                    perMeshRemoval += 12;
                }
                int beforeTriangles = 0, afterTriangles = 0;
                for (int submesh = 0; submesh < source.subMeshCount; submesh++)
                {
                    Assert.That(source.GetTopology(submesh), Is.EqualTo(MeshTopology.Triangles)); Assert.That(derived.GetTopology(submesh), Is.EqualTo(MeshTopology.Triangles));
                    var before = source.GetTriangles(submesh); var expected = new List<int>();
                    for (int offset = 0; offset < before.Length; offset += 3)
                        if (!offsets[submesh].Contains(offset)) { expected.Add(before[offset]); expected.Add(before[offset + 1]); expected.Add(before[offset + 2]); }
                    CollectionAssert.AreEqual(expected, derived.GetTriangles(submesh), "Every unlisted triangle, including all outside-slice geometry, must remain byte-for-byte in index order.");
                    beforeTriangles += before.Length / 3; afterTriangles += derived.GetTriangles(submesh).Length / 3;
                }
                Assert.That(beforeTriangles, Is.EqualTo(change.sourceTriangles)); Assert.That(afterTriangles, Is.EqualTo(change.derivedTriangles));
                Assert.That(beforeTriangles - afterTriangles, Is.EqualTo(perMeshRemoval)); removedTriangles += perMeshRemoval;
            }
            Assert.That(rails, Is.EqualTo(report.removedRailBoxes)); Assert.That(posts, Is.EqualTo(report.removedPosts));
            Assert.That(removedTriangles, Is.EqualTo(report.removedTriangles));
            return removedTriangles;
        }

        static void AssertFenceMeshIdentity(Mesh mesh, string expectedGuid, long expectedFileId)
        {
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long fileId), Is.True);
            Assert.That(guid, Is.EqualTo(expectedGuid)); Assert.That(fileId, Is.EqualTo(expectedFileId));
        }

        static Mesh FenceInventoryMeshAt(string path, string expectedGuid, long expectedFileId)
        {
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(expectedGuid));
            // Imported source files may contain several Mesh subassets. Resolve
            // the exact persisted object, never merely the first Mesh at a path.
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().SingleOrDefault(mesh =>
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long fileId) && guid == expectedGuid && fileId == expectedFileId);
        }
    }
}
