using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor.Tests
{
    public sealed class TownDriveSliceFenceTests
    {
        [Test]
        public void BatchedFenceRemovalKeepsOutsideAndBoundaryCrossingBoxesAndHouseTrim()
        {
            var source = Fixture(new[] {
                (0, new Vector3(0, .43f, 100), new Vector3(.10f, .12f, 12)),
                (0, new Vector3(0, .94f, 190), new Vector3(.10f, .12f, 8)),
                (0, new Vector3(0, .43f, 173), new Vector3(.10f, .12f, 8)),
                (0, new Vector3(5, 2.8f, 110), new Vector3(.10f, .12f, 10)),
                (0, new Vector3(5, .43f, 120), new Vector3(.40f, .12f, 10)),
                (1, new Vector3(1, .62f, 105), new Vector3(.14f, 1.24f, .14f)),
                (1, new Vector3(2, .20f, 105), new Vector3(.14f, .40f, .14f)),
                (1, new Vector3(1, .62f, 175.1f), new Vector3(.14f, 1.24f, .14f))
            });
            Mesh result = null;
            try
            {
                string original = TownDriveProject.SliceFenceGeometryFingerprint(source);
                var removed = TownDriveProject.FindSliceFenceComponents(source, Matrix4x4.identity,
                    new[] { "drive.pbr.paint-white", "drive.pbr.curb.surface-art" }, point => point.z >= 0 && point.z <= 175);
                Assert.That(removed.Select(item => item.kind), Is.EquivalentTo(new[] { "rail", "post" }));
                foreach (var item in removed) Assert.That(item.triangleOffsets, Is.EqualTo(Enumerable.Range(0, 12).Select(index => index * 3)));
                result = TownDriveProject.BuildSliceFenceDerivative(source, removed);
                Assert.That(TownDriveProject.SliceFenceTriangleCount(source) - TownDriveProject.SliceFenceTriangleCount(result), Is.EqualTo(24));
                // The intentionally wrong-height/width trim, z190 fence and z173
                // boundary-straddling fence stay byte-for-byte in original order.
                for (int sub = 0; sub < 2; sub++) Assert.That(result.GetTriangles(sub), Is.EqualTo(source.GetTriangles(sub).Skip(36).ToArray()));
                Assert.That(result.vertices, Is.EqualTo(source.vertices));
                Assert.That(result.normals, Is.EqualTo(source.normals));
                Assert.That(result.tangents, Is.EqualTo(source.tangents));
                Assert.That(result.colors, Is.EqualTo(source.colors));
                for (int channel = 0; channel < 8; channel++)
                {
                    var before = new List<Vector4>(); var after = new List<Vector4>();
                    source.GetUVs(channel, before); result.GetUVs(channel, after);
                    Assert.That(after, Is.EqualTo(before), "UV channel " + channel);
                }
                Assert.That(result.bounds, Is.EqualTo(source.bounds));
                Assert.That(TownDriveProject.SliceFenceGeometryFingerprint(source), Is.EqualTo(original), "Source must remain recoverable.");
            }
            finally { Object.DestroyImmediate(source); if (result != null) Object.DestroyImmediate(result); }
        }

        [Test]
        public void IncompleteRailPairKeepsItsMatchingPostsAcrossTheBoundary()
        {
            var source = Fixture(new[] {
                (0, new Vector3(0, .43f, 100), new Vector3(.10f, .12f, 12)),
                (0, new Vector3(0, .94f, 100), new Vector3(.10f, .12f, 12)),
                (0, new Vector3(3, .43f, 173), new Vector3(.10f, .12f, 8)),
                (0, new Vector3(3, .94f, 173), new Vector3(.10f, .12f, 8)),
                (1, new Vector3(0, .62f, 94), new Vector3(.14f, 1.24f, .14f)),
                (1, new Vector3(0, .62f, 100), new Vector3(.14f, 1.24f, .14f)),
                (1, new Vector3(0, .62f, 106), new Vector3(.14f, 1.24f, .14f)),
                (1, new Vector3(3, .62f, 169), new Vector3(.14f, 1.24f, .14f)),
                (1, new Vector3(3, .62f, 172), new Vector3(.14f, 1.24f, .14f)),
                (1, new Vector3(3, .62f, 176), new Vector3(.14f, 1.24f, .14f))
            });
            Mesh result = null;
            try
            {
                var all = TownDriveProject.FindSliceFenceComponents(source, Matrix4x4.identity,
                    new[] { "drive.pbr.paint-white", "drive.pbr.curb" }, point => point.z <= 175, true);
                Assert.That(all.Length, Is.EqualTo(10));
                var selected = TownDriveProject.SelectCompleteSliceFenceComponents(all);
                Assert.That(selected.Length, Is.EqualTo(5));
                Assert.That(selected.Count(item => item.kind == "rail"), Is.EqualTo(2));
                Assert.That(selected.Select(item => item.fenceGroup).Distinct().Count(), Is.EqualTo(1));
                result = TownDriveProject.BuildSliceFenceDerivative(source, selected);
                Assert.That(result.GetTriangles(0), Is.EqualTo(source.GetTriangles(0).Skip(72)));
                Assert.That(result.GetTriangles(1), Is.EqualTo(source.GetTriangles(1).Skip(108)),
                    "Even the in-scope posts of the retained straddling rail pair must remain.");
            }
            finally { Object.DestroyImmediate(source); if (result != null) Object.DestroyImmediate(result); }
        }

        [Test]
        public void ClassificationUsesRotatedWorldBoxDimensionsAndRequiresEveryCornerInScope()
        {
            var source = Fixture(new[] {
                (0, new Vector3(0, .94f, 0), new Vector3(.10f, .12f, 19)),
                (1, new Vector3(1, .62f, 0), new Vector3(.14f, 1.24f, .14f))
            });
            try
            {
                var matrix = Matrix4x4.TRS(new Vector3(-51, 0, 70), Quaternion.Euler(0, 37, 0), Vector3.one);
                var materials = new[] { "drive.pbr.paint-white.surface-art", "drive.pbr.curb" };
                var inside = TownDriveProject.FindSliceFenceComponents(source, matrix, materials, point => point.z < 90);
                Assert.That(inside.Length, Is.EqualTo(2));
                Assert.That(inside.Single(item => item.kind == "rail").worldBounds.center.x, Is.EqualTo(-51).Within(.001f));
                var crossing = TownDriveProject.FindSliceFenceComponents(source, matrix, materials, point => point.z < 75);
                Assert.That(crossing.Select(item => item.kind), Is.EqualTo(new[] { "post" }), "Rail center is in scope but its far end is outside.");
                Assert.That(TownDriveProject.FindSliceFenceComponents(source, matrix,
                    new[] { "TownDrive.Art.Stucco", "drive.pbr.concrete" }, point => true), Is.Empty);
            }
            finally { Object.DestroyImmediate(source); }
        }

        static Mesh Fixture((int sub, Vector3 center, Vector3 size)[] boxes)
        {
            var vertices = new List<Vector3>(); var indices = new[] { new List<int>(), new List<int>() };
            // Six disconnected quad faces intentionally reproduce source export
            // hard-normal/UV seams; index-only connectivity would miss the box.
            int[][] faces = {
                new[] {0, 2, 3, 1}, new[] {4, 5, 7, 6}, new[] {0, 4, 6, 2},
                new[] {1, 3, 7, 5}, new[] {2, 6, 7, 3}, new[] {0, 1, 5, 4}
            };
            foreach (var box in boxes)
            {
                var corners = Enumerable.Range(0, 8).Select(index => box.center + Vector3.Scale(box.size * .5f,
                    new Vector3((index & 1) == 0 ? -1 : 1, (index & 2) == 0 ? -1 : 1, (index & 4) == 0 ? -1 : 1))).ToArray();
                foreach (var face in faces)
                {
                    int first = vertices.Count; vertices.AddRange(face.Select(index => corners[index]));
                    indices[box.sub].AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
            }
            var mesh = new Mesh { name = "mapped-lot-fence-fixture", subMeshCount = 2 };
            mesh.SetVertices(vertices); for (int sub = 0; sub < 2; sub++) mesh.SetTriangles(indices[sub], sub);
            mesh.RecalculateNormals(); mesh.colors = vertices.Select(point => new Color(point.x * .01f, .2f, .3f, 1)).ToArray();
            for (int channel = 0; channel < 8; channel++) mesh.SetUVs(channel, vertices.Select(point => new Vector4(point.x, point.z, channel, 1)).ToList());
            mesh.tangents = vertices.Select(_ => new Vector4(1, 0, 0, -1)).ToArray(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
