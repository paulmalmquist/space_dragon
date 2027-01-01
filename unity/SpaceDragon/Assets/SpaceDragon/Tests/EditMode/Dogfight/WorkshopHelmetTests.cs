using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class WorkshopHelmetTests
    {
        [Test]
        public void LukePlantsBothGlovesAndClearsTheRaisedDronePanelsThroughABank()
        {
            var hull = new GameObject("Moving drone");
            var pivot = new GameObject("Lean").transform;
            pivot.SetParent(hull.transform, false);
            pivot.localPosition = new BoardingTuning().LatchOffset - Vector3.up * .05f;
            pivot.localRotation = Quaternion.Euler(BoardingSuitFigure.DeckLean, 0, 0);
            var paint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var mesh = new Mesh();
            BoardingSuitFigure suit = null;
            try
            {
                suit = new BoardingSuitFigure("luke", pivot, paint);
                suit.root.localPosition = -suit.Middle;
                suit.Pose(true, false, .5f, false);
                foreach (float bank in new[] { 0f, 63f, -49f })
                {
                    hull.transform.SetPositionAndRotation(new Vector3(125, 20, -310), Quaternion.Euler(20, 135, bank));
                    suit.Pose(false, true, .16f, false, deck: 1);
                    suit.layer.BakeMesh(mesh);
                    var local = hull.transform.worldToLocalMatrix * suit.layer.localToWorldMatrix;
                    var vertices = mesh.vertices.Select(v => local.MultiplyPoint3x4(v)).ToArray();
                    // Contact points on drone.glb at the lab's 3x scale, in hull metres.
                    foreach (int side in new[] { -1, 1 })
                    {
                        var glove = new Vector3(side * .161f, 1.2683f, -.651f);
                        Assert.Less(vertices.Min(v => Vector3.Distance(glove, v)), .002f, "Thumb lost contact");
                        var half = vertices.Where(v => v.x * side > 0).ToArray();
                        Assert.That(half.Where(v => v.z < -1.225f).Min(v => v.y), Is.InRange(1.332f, 1.336f), "Boot");
                        Assert.That(half.Where(v => v.z >= -1.225f && v.z < -.92f).Min(v => v.y),
                            Is.InRange(1.303f, 1.306f), "Shin");
                    }
                }
            }
            finally
            {
                suit?.Release();
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(hull);
                Object.DestroyImmediate(paint);
            }
        }

        [TestCase("luna", "pod.left", 8744)]
        [TestCase("luke", "jaw", 9128)]
        [TestCase("paul", "brow", 8560)]
        [TestCase("maria", "collar", 8456)]
        [TestCase("lyla", "brow", 8560)]
        public void ClosedHelmetFitsTheHeadPivot(string member, string detail, int triangles)
        {
            string file = member + ".helmet";
            CollectionAssert.Contains(BoardingSuitFigure.Files, file);
            var bytes = File.ReadAllBytes(Path.Combine(Application.dataPath, "..", "StoryData", file));
            var parent = new GameObject("Helmet test");
            var paint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            BoardingHelmet helmet = null;
            try
            {
                helmet = new BoardingHelmet(member, parent.transform, paint, bytes);
                var root = helmet.Root;
                Assert.AreEqual(parent.transform, root.parent);
                Assert.AreEqual(Vector3.zero, root.localPosition);
                Assert.IsNotNull(root.Find(member + "." + detail));
                var shell = root.Find(member + ".shell").GetComponent<MeshFilter>().sharedMesh;
                Assert.That(shell.bounds.size.x, Is.InRange(.19f, .26f));
                var visor = root.Find(member + ".visor");
                Assert.Greater(visor.GetComponent<MeshFilter>().sharedMesh.bounds.center.z, 0);
                var glass = visor.GetComponent<Renderer>().sharedMaterial;
                Assert.AreEqual(0, glass.GetFloat("_Surface"));
                Assert.AreEqual(1, glass.GetColor("_BaseColor").a);
                Assert.AreEqual(triangles, root.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3));
            }
            finally
            {
                helmet?.Release();
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(paint);
            }
        }
    }
}
