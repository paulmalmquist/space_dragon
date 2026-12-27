using System.IO;
using NUnit.Framework;
using SpaceDragon.TownDrive.UnityRuntime;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDrivePlantingTests
    {
        private GameObject host;
        private TownDrivePlanting plants;
        private DriveRoute route;

        [SetUp] public void Grow()
        {
            string path = Path.Combine(Application.dataPath,"SpaceDragon","TownDrive","Data","town-drive-v001.json");
            route = new DriveRoute(TownDriveJson.Parse(File.ReadAllText(path)).route);
            host = new GameObject("Understory test");
            plants = new TownDrivePlanting(host.transform,route);
        }

        [TearDown] public void Remove()
        {
            plants?.Dispose();
            if (host != null) Object.DestroyImmediate(host);
        }

        [Test] public void LiveMeshesStayInsideMediansOrClearOfTheRoad()
        {
            var patches = host.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(patches.Length,Is.InRange(45,60));
            Assert.That(host.GetComponentsInChildren<Collider>(true),Is.Empty);
            var finish = patches[0].GetComponent<MeshRenderer>().sharedMaterial;
            int triangles = 0, islands = 0, boxes = 0;
            foreach (var patch in patches)
            {
                var mesh = patch.sharedMesh;
                var centre = patch.transform.position;
                var road = route.Nearest(centre.x,centre.z);
                var section = route.Data.sections[road.sectionIndex];
                Assert.That(patch.GetComponent<MeshRenderer>().sharedMaterial,Is.SameAs(finish));
                Assert.That(mesh.vertexCount, Is.InRange(3,4096));
                triangles += (int)mesh.GetIndexCount(0)/3;
                var bounds = mesh.bounds;
                if (road.distance < .01)
                {
                    islands++;
                    // The median runs on straight sections of the survey.
                    float lateral = Mathf.Abs(Mathf.Cos((float)road.yaw)) * bounds.extents.x
                                  + Mathf.Abs(Mathf.Sin((float)road.yaw)) * bounds.extents.z;
                    Assert.That(centre.y, Is.EqualTo(.115f).Within(.001f));
                    Assert.That(lateral,Is.LessThan(section.medianWidth/2 - .4));
                }
                else
                {
                    Assert.That(road.distance - bounds.extents.magnitude,
                        Is.GreaterThan(DriveRoute.RoadHalfWidth(section) + 1));
                }
                if (centre.y < .4f) continue;
                boxes++;
                Assert.That(centre.x+bounds.min.x,Is.GreaterThan(11.45f));
                Assert.That(centre.x+bounds.max.x,Is.LessThan(12.91f));
                Assert.That(centre.z+bounds.max.z,Is.LessThan(-12.83f));
                Assert.That(centre.z+bounds.min.z,Is.GreaterThan(-19.64f));
            }
            Assert.That(boxes,Is.EqualTo(5));
            Assert.That(islands,Is.EqualTo(21));
            Assert.That(triangles,Is.InRange(10000,65000));
        }

        [Test] public void PorchTracksTheHouseAndPausingFreezesTheBreeze()
        {
            Vector3 eye = new Vector3(10,1.6f,-14);
            plants.Tick(eye,false,.1f);
            var box = System.Array.Find(host.GetComponentsInChildren<MeshFilter>(true), p=>p.transform.position.y>.4f);
            Assert.That(box,Is.Not.Null);
            Assert.That(box.gameObject.activeSelf,Is.False);
            plants.Tick(eye,true,.1f);
            Assert.That(box.gameObject.activeSelf,Is.True);
            var tilt = box.transform.localRotation;
            plants.Tick(eye,true,0);
            Assert.That(box.transform.localRotation,Is.EqualTo(tilt));
            plants.Tick(new Vector3(-604,1,344),true,.1f);
            Assert.That(host.GetComponentsInChildren<MeshFilter>(),Is.Empty);
            plants.Dispose();
            Assert.That(host.transform.childCount,Is.Zero);
        }
    }
}
