using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveSurfacesTests
    {
        [Test]
        public void StoryAndStandaloneShareDefaultsAndIndependentRollbacks()
        {
            var normal = new TownDriveRoadLook(null, null, null);
            Assert.That(normal.Ground && normal.Facades && normal.Contrast, Is.True);
            var skylight = new TownDriveRoadLook(null, "1", "0");
            Assert.That(skylight.Ground && skylight.Facades && !skylight.Contrast, Is.True);
            var flat = new TownDriveRoadLook("0", "0", null);
            Assert.That(!flat.Ground && !flat.Facades && flat.Contrast, Is.True);
        }

        [TestCase(true, .8f)]
        [TestCase(false, 0f)]
        public void DrainKeepsSomeGlintsAndRespectsTheRoadRollback(bool contrast, float strength)
        {
            var shader = Resources.Load<Shader>("TownDriveSurfaces");
            var source = new Material(shader) { name = "drive.pbr.concrete.surface-art.after-rain" };
            var strip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            try
            {
                var concrete = strip.GetComponent<Renderer>();
                concrete.sharedMaterial = source;
                using (var surfaces = new TownDriveSurfaces(strip.transform, contrast))
                {
                    if (shader.isSupported)
                        Assert.That(concrete.sharedMaterials[1].GetFloat("_RoadContrast"), Is.EqualTo(strength));
                }
                Assert.That(concrete.sharedMaterials, Is.EqualTo(new[] { source }));
            }
            finally
            {
                Object.DestroyImmediate(strip);
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void BothLaneColorsRemainMatteAndLit()
        {
            var paint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try
            {
                TownDriveAfterRain.LanePaint(paint, false);
                Color white = paint.GetColor("_BaseColor");
                TownDriveAfterRain.LanePaint(paint, true);
                Color yellow = paint.GetColor("_BaseColor");
                Assert.That(Mathf.Min(white.r, white.g, white.b), Is.GreaterThan(.90f));
                Assert.That(yellow.r, Is.GreaterThan(.96f));
                Assert.That(yellow.g, Is.GreaterThan(.78f));
                Assert.That(yellow.b, Is.LessThan(.25f));
                Assert.That(paint.GetFloat("_Smoothness"), Is.LessThan(.1f));
                Assert.That(paint.IsKeywordEnabled("_EMISSION"), Is.False);
            }
            finally { Object.DestroyImmediate(paint); }
        }

        [Test]
        public void MappedRoadTexelsStayAlignedAcrossTurnsAndTileBoundaries()
        {
            var first = new TownDriveExperience.RoadTile();
            var next = new TownDriveExperience.RoadTile();
            Vector3 a = new Vector3(-179, .05f, 9), b = new Vector3(-181, .05f, 12);
            Vector3 c = new Vector3(-176, .05f, 14), d = new Vector3(-174, .05f, 10);
            first.GroundQuad(true,a,b,c,d);
            next.GroundQuad(true,b,b+Vector3.forward*8,c+Vector3.forward*9,c);
            var left = first.Mesh();
            var right = next.Mesh();
            try
            {
                Assert.That(left.uv[1], Is.EqualTo(right.uv[0]));
                Assert.That(left.uv[2], Is.EqualTo(right.uv[3]));
                Assert.That((left.uv[0]-left.uv[1]).magnitude * 2.08f,
                    Is.EqualTo(Vector3.Distance(a,b)).Within(.0001f));
                Assert.That(left.normals[0].y, Is.GreaterThan(.999f));
            }
            finally { Object.DestroyImmediate(left); Object.DestroyImmediate(right); }
        }

        [Test]
        public void WindowSheetUsesPaddedCellsAndReleasesItsCpuCopy()
        {
            var sheet = TownDriveExperience.MakePaneSheet();
            try
            {
                Assert.That(sheet.width, Is.EqualTo(sheet.height*4));
                Assert.That(sheet.isReadable, Is.False);
                Assert.That(sheet.mipmapCount, Is.GreaterThan(4));
                Assert.That(sheet.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                for (int i = 0; i < 4; i++)
                {
                    var rect = TownDriveExperience.PaneRect(i);
                    Assert.That(rect.xMin * sheet.width, Is.GreaterThan(i*sheet.height + 6));
                    Assert.That(rect.xMax * sheet.width, Is.LessThan((i+1)*sheet.height - 6));
                    Assert.That(rect, Is.EqualTo(TownDriveExperience.PaneRect(i+4)));
                }
            }
            finally { Object.DestroyImmediate(sheet); }
        }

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
                    if (shader.isSupported)
                        Assert.That(asphalt.sharedMaterials[1].GetFloat("_RoadContrast"), Is.EqualTo(1f));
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
