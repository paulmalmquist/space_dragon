using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveSurfacesTests
    {
        [Test]
        public void WeatherFieldIsRepeatableAndContinuousAcrossItsEdges()
        {
            var first = TownDriveSurfaces.Field();
            var second = TownDriveSurfaces.Field();
            Assert.That(first.Length, Is.EqualTo(256 * 256));
            Assert.That(second, Is.EqualTo(first));
            int wet = 0, dry = 0, largest = 0;
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                int k = x + y * 256;
                byte film = first[k].a;
                if (film > 170) wet++;
                if (film < 85) dry++;
                int across = first[((x + 1) & 255) + y * 256].a;
                int down = first[x + ((y + 1) & 255) * 256].a;
                largest = System.Math.Max(largest, System.Math.Max(System.Math.Abs(film - across), System.Math.Abs(film - down)));
            }
            Assert.That(wet, Is.GreaterThan(3000));
            Assert.That(dry, Is.GreaterThan(3000));
            Assert.That(largest, Is.InRange(1, 13), "The broad moisture field must also interpolate across the wrap seam.");
        }

        [Test]
        public void InactiveHallGetsOneSharedFinishAndRetainsLaterRepaint()
        {
            var template = Resources.Load<Material>("TownDriveSurfacesTile");
            Assert.That(template, Is.Not.Null);
            var basePaint = new Material(template.shader) { name = "Entry.205056" };
            var other = new Material(template.shader) { name = "Entry · contacts and glass" };
            var hall = new GameObject("TownDrive.EntryHall");
            try
            {
                hall.SetActive(false);
                using (var surfaces = new TownDriveSurfaces(hall.transform))
                {
                    var frame = hall.AddComponent<MeshRenderer>();
                    var leaf = new GameObject("Entry · brass hinge");
                    leaf.transform.SetParent(hall.transform, false);
                    var paint = leaf.AddComponent<MeshRenderer>();
                    frame.sharedMaterials = new[] { basePaint, other };
                    paint.sharedMaterial = basePaint;
                    surfaces.Apply(hall.transform);
                    var finish = paint.sharedMaterial;
                    surfaces.Apply(hall.transform);
                    Assert.That(frame.sharedMaterials[0], Is.SameAs(finish));
                    Assert.That(frame.sharedMaterials[1], Is.SameAs(other));
                    Assert.That(finish, Is.Not.SameAs(basePaint));
                    Assert.That(finish.GetTexture("_BumpMap"), Is.Not.Null);
                    Assert.That(finish.IsKeywordEnabled("_NORMALMAP"), Is.True);
                    Assert.That(basePaint.GetTexture("_BumpMap"), Is.Null);
                    paint.sharedMaterial = other;
                    surfaces.Dispose();
                    Assert.That(frame.sharedMaterials[0], Is.SameAs(basePaint));
                    Assert.That(paint.sharedMaterial, Is.SameAs(other));
                }
            }
            finally
            {
                Object.DestroyImmediate(hall);
                Object.DestroyImmediate(basePaint);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void LayerLeavesTheScanAndMovingSignalAloneAndUnbindsCleanly()
        {
            var shader = Resources.Load<Shader>("TownDriveSurfaces");
            Assert.That(shader, Is.Not.Null);
            var scan = new Material(shader) { name = "drive.pbr.asphalt.surface-art.after-rain" };
            var nursery = new Material(shader) { name = "Nursery finishes" };
            var road = new GameObject("Road");
            var mesh = new Mesh { subMeshCount = 1 };
            try
            {
                road.AddComponent<MeshFilter>().sharedMesh = mesh;
                var asphalt = road.AddComponent<MeshRenderer>();
                asphalt.sharedMaterial = scan;
                var piece = new GameObject("Scales");
                piece.transform.SetParent(road.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var scales = piece.AddComponent<MeshRenderer>();
                scales.sharedMaterial = nursery;
                using (var surfaces = new TownDriveSurfaces(road.transform))
                {
                    surfaces.Apply(road.transform);
                    Assert.That(asphalt.sharedMaterials[0], Is.SameAs(scan));
                    Assert.That(asphalt.sharedMaterials.Length, Is.EqualTo(shader.isSupported ? 2 : 1));
                    Assert.That(scales.sharedMaterials, Is.EqualTo(new[] { nursery }));
                }
                Assert.That(asphalt.sharedMaterials, Is.EqualTo(new[] { scan }));
                Assert.That(road.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(mesh));
            }
            finally
            {
                Object.DestroyImmediate(road);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(nursery);
                Object.DestroyImmediate(scan);
            }
        }
    }
}
