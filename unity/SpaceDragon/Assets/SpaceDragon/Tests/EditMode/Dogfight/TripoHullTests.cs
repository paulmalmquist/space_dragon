using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class TripoHullTests
    {
        [Test]
        public void FourRolesShareMeshesAndPaintWithoutSharingVisibilityOrColliders()
        {
            using var library = new TripoHullLibrary();
            library.Prepare();
            float[] targets = {12, 7, 10, 18};
            for (int i = 0; i < targets.Length; i++)
            {
                var first = library.Create((EnemyRole)i);
                var other = library.Create((EnemyRole)i);
                try
                {
                    first.transform.localScale = Vector3.one * 3;
                    var levels = first.GetComponent<LODGroup>().GetLODs();
                    Assert.AreEqual(3, levels.Length);
                    Assert.AreEqual(0, first.GetComponentsInChildren<Collider>(true).Length);
                    var near = levels[0].renderers[0];
                    Assert.That(near.bounds.size.z, Is.EqualTo(targets[i]).Within(.002f));
                    Assert.That(near.bounds.max.y, Is.EqualTo(1.05f).Within(.002f));
                    Assert.AreEqual(3, levels[0].renderers.Length);
                    Assert.That(levels[0].renderers[1].bounds.max.y, Is.EqualTo(1.29f).Within(.002f));
                    Assert.That(levels[0].renderers[2].bounds.max.y, Is.EqualTo(1.335f).Within(.002f));
                    Assert.AreEqual(1024, near.sharedMaterial.GetTexture("_BaseMap").width);
                    var others = other.GetComponent<LODGroup>().GetLODs();
                    uint previous = uint.MaxValue;
                    for (int l = 0; l < levels.Length; l++)
                    {
                        var renderer = levels[l].renderers[0];
                        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                        Assert.Less(mesh.GetIndexCount(0), previous);
                        previous = mesh.GetIndexCount(0);
                        Assert.AreSame(mesh, others[l].renderers[0].GetComponent<MeshFilter>().sharedMesh);
                        Assert.AreSame(near.sharedMaterial, renderer.sharedMaterial);
                        Assert.AreNotSame(renderer, others[l].renderers[0]);
                    }
                    Assert.AreEqual(0f, levels[2].screenRelativeTransitionHeight);
                }
                finally
                {
                    Object.DestroyImmediate(first);
                    Object.DestroyImmediate(other);
                }
            }
        }
    }
}
