using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class WorkshopHelmetTests
    {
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
