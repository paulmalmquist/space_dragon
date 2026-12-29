using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Tier = SpaceDragon.Dogfight.AsteroidDetail.Tier;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class AsteroidDetailTests
    {
        [Test] public void SizeBandsHaveSeparateApproachAndRetreatThresholds()
        {
            Assert.AreEqual(Tier.Near, AsteroidDetail.Choose(.20f, Tier.Far));
            Assert.AreEqual(Tier.Middle, AsteroidDetail.Choose(.05f, Tier.Near));
            Assert.AreEqual(Tier.Far, AsteroidDetail.Choose(.01f, Tier.Near));
            Assert.AreEqual(Tier.Middle, AsteroidDetail.Choose(.025f, Tier.Middle));
            Assert.AreEqual(Tier.Far, AsteroidDetail.Choose(.025f, Tier.Far));
            Assert.AreEqual(Tier.Middle, AsteroidDetail.Choose(.08f, Tier.Middle));
            Assert.AreEqual(Tier.Near, AsteroidDetail.Choose(.08f, Tier.Near));
        }

        [Test] public void EveryTierKeepsTheSameMajorFracturesAndHasOneSurface()
        {
            var coarse = AsteroidDetail.Build(3, AsteroidDetail.Tier.Far);
            var medium = AsteroidDetail.Build(3, AsteroidDetail.Tier.Middle);
            var fine = AsteroidDetail.Build(3, AsteroidDetail.Tier.Near);
            try
            {
                Check(coarse, 168);
                Check(medium, 720);
                Check(fine, 2976);
                var vertices = new HashSet<Vector3>(fine.vertices);
                Assert.That(vertices.IsSupersetOf(medium.vertices));
                Assert.That(vertices.IsSupersetOf(coarse.vertices));
            }
            finally
            {
                Object.DestroyImmediate(coarse);
                Object.DestroyImmediate(medium);
                Object.DestroyImmediate(fine);
            }
        }

        [Test] public void MovingTheCameraSwapsOnlyTheRenderMesh()
        {
            var host = new GameObject("Rock test camera");
            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var meshes = new List<Mesh>();
            try
            {
                var camera = host.AddComponent<Camera>();
                camera.fieldOfView = 60;
                rock.transform.position = Vector3.forward * 100;
                var filter = rock.GetComponent<MeshFilter>();
                var renderer = rock.GetComponent<Renderer>();
                var material = renderer.sharedMaterial;
                var collider = rock.GetComponent<SphereCollider>();
                AsteroidDetail.Install(new List<GameObject> { rock }, camera, meshes);
                var detail = host.GetComponent<AsteroidDetail>();
                Assert.AreEqual(1, detail.FarCount);
                var far = filter.sharedMesh;
                host.transform.position = Vector3.forward * 80;
                detail.Refresh();
                Assert.AreEqual(1, detail.MiddleCount);
                var middle = filter.sharedMesh;
                host.transform.position = Vector3.forward * 96;
                detail.Refresh();
                Assert.AreEqual(1, detail.NearCount);
                Assert.AreEqual(2, detail.Switches);
                Assert.AreNotSame(far, middle);
                Assert.AreNotSame(middle, filter.sharedMesh);
                host.transform.position = Vector3.zero;
                detail.Refresh();
                Assert.AreSame(far, filter.sharedMesh);
                camera.fieldOfView = 18;
                detail.Refresh();
                Assert.AreSame(middle, filter.sharedMesh);
                Assert.AreEqual(4, detail.Switches);
                Assert.AreEqual(1, rock.GetComponentsInChildren<Renderer>().Length);
                Assert.AreSame(material, renderer.sharedMaterial);
                Assert.AreSame(collider, rock.GetComponent<Collider>());
                Assert.AreEqual(.5f, collider.radius);
                Assert.AreEqual(Vector3.forward * 100, rock.transform.position);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(rock);
                foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            }
        }

        static void Check(Mesh mesh, int triangles)
        {
            Assert.AreEqual(1, mesh.subMeshCount);
            var indices = mesh.triangles;
            var positions = mesh.vertices;
            Assert.AreEqual(3 * triangles, indices.Length);
            Assert.AreEqual(positions.Length, mesh.tangents.Length);
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = positions[indices[i]], b = positions[indices[i+1]], c = positions[indices[i+2]];
                Assert.That(Vector3.Dot(a, Vector3.Cross(b - a, c - a)), Is.Positive);
                Assert.That(a.magnitude, Is.InRange(.25f,.526f));
            }
        }
    }
}
