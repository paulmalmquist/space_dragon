using System;
using System.Linq;
using NUnit.Framework;
using V = System.Numerics.Vector3;
#if UNITY_EDITOR
using UnityEngine;
#endif

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveCockpitTests
    {
        [Test] public void BothMeshesFitTheAtlasAndHaveValidSingleColourFaces()
        {
            var cabin = TownDriveCockpitGeometry.Cabin();
            var wheel = TownDriveCockpitGeometry.Wheel();
            Assert.That(cabin.Paint.Union(wheel.Paint).Count(),Is.LessThanOrEqualTo(32));
            Assert.That((cabin.Indices.Count+wheel.Indices.Count)/3,Is.LessThan(10000));
            foreach (var mesh in new[]{cabin,wheel})
            {
                Assert.That(mesh.Points.Count,Is.InRange(1,65535));
                Assert.That(mesh.Paint.Count,Is.EqualTo(mesh.Points.Count));
                Assert.That(mesh.Indices.Count%3,Is.Zero);
                for (int i=0;i<mesh.Indices.Count;i+=3)
                {
                    int a=mesh.Indices[i], b=mesh.Indices[i+1], c=mesh.Indices[i+2];
                    var cross=V.Cross(mesh.Points[b]-mesh.Points[a],mesh.Points[c]-mesh.Points[a]);
                    float area=cross.LengthSquared();
                    if (!(area>1e-18f && area<10) || mesh.Paint[a]!=mesh.Paint[b] || mesh.Paint[a]!=mesh.Paint[c])
                        Assert.Fail("Invalid face or paint seam at triangle "+i/3);
                }
            }
        }

        [Test] public void KeepsakeSitsOnPadBelowSightlineAndClearOfBothDisplays()
        {
            var points=TownDriveCockpitGeometry.Cabin().Points;
            var toy=points.Where(p=>p.Z>1.24f).ToArray();
            Assert.That(toy.Length,Is.GreaterThan(100));
            Assert.That(toy.Min(p=>p.Y),Is.EqualTo(1.1565f).Within(.0001f));
            Assert.That(toy.Max(p=>p.Z),Is.LessThan(1.35f));
            Assert.That(toy.Min(p=>p.X),Is.GreaterThan(-.20f));
            Assert.That(points.Max(p=>p.Y),Is.LessThan(DriveParking.SeatY-.17));
            // Project each forward detail between the eye and either screen.
            // A ray to the keepsake itself must clear the hood and the bezel.
            foreach (var p in points)
            {
                if (p.Z<=DriveParking.SeatZ || p.Z>=1.083) continue;
                double scale=(1.083-DriveParking.SeatZ)/(p.Z-DriveParking.SeatZ);
                double x=DriveParking.SeatX+(p.X-DriveParking.SeatX)*scale;
                double y=DriveParking.SeatY+(p.Y-DriveParking.SeatY)*scale;
                if (x>-.068 && x<.218 && y>1.147 && y<1.311) Assert.Fail("Map obstruction");
                if (p.Z<1.073 && x>-.67 && x<-.25 && y>1.088 && y<1.233) Assert.Fail("Instrument obstruction");
            }
            double rayX=DriveParking.SeatX+(-.082-DriveParking.SeatX)*(1.105-DriveParking.SeatZ)/(1.30-DriveParking.SeatZ);
            Assert.That(rayX,Is.InRange(-.20,-.088));
        }

        [Test] public void BottleFitsFrontSocketAndLeavesRearSocketEmpty()
        {
            var bottle=TownDriveCockpitGeometry.Cabin().Points.Where(p=>p.Z<.47f).ToArray();
            Assert.That(bottle.Min(p=>p.Y),Is.EqualTo(.8485f).Within(.0001f));
            Assert.That(bottle.Max(p=>p.Y),Is.InRange(1.04f,1.08f));
            Assert.That(bottle.Min(p=>p.Z),Is.GreaterThan(.31f));
            Assert.That(bottle.Max(p=>Math.Abs(p.X)),Is.LessThan(.14f));
            foreach (var p in bottle.Where(p=>p.Y<=.86f))
                Assert.That(p.X*p.X+(p.Z-.42f)*(p.Z-.42f),Is.LessThan(.047f*.047f));
        }

        [Test] public void WheelControlsStayInsideTheRimAtEverySteeringAngle()
        {
            // Rotation around local Z preserves radial clearance and axial depth.
            var wheel=TownDriveCockpitGeometry.Wheel().Points;
            Assert.That(wheel.Max(p=>Math.Sqrt(p.X*p.X+p.Y*p.Y)),Is.InRange(.14,.167));
            Assert.That(wheel.All(p=>p.Z>-.045f && p.Z<-.018f),Is.True);
        }

#if UNITY_EDITOR
        [Test] public void OpenDoorShowsTrimBeforePowerAndDisposalKeepsImportedObjects()
        {
            var van=new GameObject("Van");
            GameObject Child(string name)
            {
                var node=new GameObject("drive.car."+name);
                node.transform.SetParent(van.transform,false);
                return node;
            }
            try
            {
                var wheel=Child("steering-wheel");
                var details=Child("cabin-detail");
                var map=Child("navigation-screen");
                var speed=Child("live-speed");
                var climate=Child("climate-display");
                var cluster=Child("digital-instruments");
                int original=van.transform.childCount;
                using (var cockpit=new TownDriveCockpit(van.transform,wheel.transform,speed))
                {
                    Assert.That(cockpit.Ready,Is.True);
                    cockpit.Show(true,false);
                    Assert.That(details.activeSelf,Is.True);
                    Assert.That(speed.activeSelf || map.activeSelf || climate.activeSelf || cluster.activeSelf,Is.False);
                    Assert.That(wheel.GetComponentsInChildren<MeshRenderer>().Length,Is.EqualTo(1));
                    var parts=van.GetComponentsInChildren<MeshRenderer>();
                    Assert.That(parts.Length,Is.EqualTo(2));
                    Assert.That(parts[0].sharedMaterial,Is.SameAs(parts[1].sharedMaterial));
                    Assert.That(van.GetComponentsInChildren<Collider>(),Is.Empty);
                    cockpit.Show(true,true);
                    Assert.That(speed.activeSelf && map.activeSelf && climate.activeSelf && cluster.activeSelf,Is.True);
                    cockpit.Show(false,true);
                    Assert.That(van.GetComponentsInChildren<MeshRenderer>(),Is.Empty);
                    Assert.That(map.activeSelf || speed.activeSelf || details.activeSelf,Is.False);
                }
                Assert.That(van.transform.childCount,Is.EqualTo(original));
                Assert.That(wheel.transform.childCount,Is.Zero);
            }
            finally { UnityEngine.Object.DestroyImmediate(van); }
        }
#endif
    }
}
