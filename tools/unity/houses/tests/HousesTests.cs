using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using SpaceDragon.TownDrive;

namespace SpaceDragon.TownDrive.Tests
{
    public class HousesTests
    {
        static string Repo => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../../.."));
        static string Drive => Path.Combine(Repo, "unity/SpaceDragon/Assets/SpaceDragon/TownDrive");

        static DriveHouses.Kit Kit()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, "assets/game/houses/v1/houses.json")));
            var r = doc.RootElement;
            var variants = r.GetProperty("variants").EnumerateArray().ToArray();
            var tints = r.GetProperty("roofTints").EnumerateArray().ToDictionary(t => t.GetProperty("roof").GetString(), t => t.GetProperty("colours").GetArrayLength() / 3);
            var sizes = r.GetProperty("sizes").EnumerateArray().ToArray();
            return new DriveHouses.Kit
            {
                names = variants.Select(v => v.GetProperty("name").GetString()).ToArray(),
                sizes = variants.Select(v => v.GetProperty("size").GetString()).ToArray(),
                roofs = variants.Select(v => v.GetProperty("roof").GetString()).ToArray(),
                roofTints = variants.Select(v => tints[v.GetProperty("roof").GetString()]).ToArray(),
                palettes = r.GetProperty("palettes").GetArrayLength(),
                sizeNames = sizes.Select(s => s.GetProperty("name").GetString()).ToArray(),
                widths = sizes.Select(s => s.GetProperty("width").GetDouble()).ToArray(),
                depths = sizes.Select(s => s.GetProperty("depth").GetDouble()).ToArray(),
            };
        }

        static List<DriveHouses.Lot> Lots()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Drive, "Data/town-drive-v001.json")));
            return doc.RootElement.GetProperty("context").GetProperty("lots").EnumerateArray().Select(l => new DriveHouses.Lot
            {
                x = l.GetProperty("x").GetDouble(), z = l.GetProperty("z").GetDouble(), yaw = l.GetProperty("yaw").GetDouble(),
                seed = l.GetProperty("seed").GetInt64(), compact = l.GetProperty("compact").GetBoolean()
            }).ToList();
        }

        [Test]
        public void EveryLotGetsTheHouseTheBlenderPreviewShowed()
        {
            var kit = Kit();
            var picks = DriveHouses.PickLots(kit, Lots());
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, "tools/unity/houses/lots-golden.json")));
            var golden = doc.RootElement.GetProperty("picks").EnumerateArray().ToArray();
            Assert.That(picks.Length, Is.EqualTo(83));
            Assert.That(golden.Length, Is.EqualTo(83));
            for (int i = 0; i < picks.Length; i++)
            {
                var g = golden[i];
                Assert.That(kit.names[picks[i].variant], Is.EqualTo(g.GetProperty("variant").GetString()), "variant at lot " + i);
                Assert.That(picks[i].palette, Is.EqualTo(g.GetProperty("palette").GetInt32()), "palette at lot " + i);
                Assert.That(picks[i].roofTint, Is.EqualTo(g.GetProperty("roofTint").GetInt32()), "roof at lot " + i);
                Assert.That(picks[i].scaleX, Is.EqualTo(g.GetProperty("scaleX").GetDouble()).Within(1e-4), "width at lot " + i);
                Assert.That(picks[i].scaleZ, Is.EqualTo(g.GetProperty("scaleZ").GetDouble()).Within(1e-4), "depth at lot " + i);
            }
        }

        [Test]
        public void NeighboursNeverShareAPlanOrAColour()
        {
            var lots = Lots();
            var picks = DriveHouses.PickLots(Kit(), lots);
            for (int i = 0; i < picks.Length; i++)
                for (int j = 0; j < i; j++)
                {
                    double d = Math.Sqrt(Math.Pow(lots[i].x - lots[j].x, 2) + Math.Pow(lots[i].z - lots[j].z, 2));
                    if (d >= DriveHouses.Near) continue;
                    Assert.That(picks[i].variant, Is.Not.EqualTo(picks[j].variant), $"lots {i} and {j}, {d:0.0} m apart");
                    Assert.That(picks[i].palette, Is.Not.EqualTo(picks[j].palette), $"lots {i} and {j}, {d:0.0} m apart");
                }
        }

        [Test]
        public void ScalesStayWithinEightPerCent()
        {
            foreach (var p in DriveHouses.PickLots(Kit(), Lots()))
            {
                Assert.That(p.scaleX, Is.InRange(.92, 1.08));
                Assert.That(p.scaleZ, Is.InRange(.92, 1.08));
            }
        }

        static double[][] Rect(double cx, double cz, double w, double d, double turn)
        {
            double c = Math.Cos(turn), s = Math.Sin(turn);
            return new[] { (-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2) }
                .Select(p => new[] { cx + c * p.Item1 - s * p.Item2, cz + s * p.Item1 + c * p.Item2 }).ToArray();
        }

        [Test]
        public void AFootprintFacesItsRoad()
        {
            var kit = Kit();
            var rules = new DriveHouses.FitRules();
            // A 16 x 12 house whose road runs along x, 14 m to its south (-z).
            var road = new[] { new[] { new[] { -100.0, -14.0 }, new[] { 100.0, -14.0 } } };
            var fit = DriveHouses.Fit(Rect(0, 0, 16, 12, 0), road, kit, rules);
            Assert.That(fit.ok, Is.True, fit.reason);
            Assert.That(fit.width, Is.EqualTo(16).Within(1e-6));
            Assert.That(fit.depth, Is.EqualTo(12).Within(1e-6));
            // The street side (-Z local) turns to (-sin yaw, -cos yaw), which must point at the road, -z.
            Assert.That(-Math.Sin(fit.yaw), Is.EqualTo(0).Within(1e-6));
            Assert.That(-Math.Cos(fit.yaw), Is.EqualTo(-1).Within(1e-6));
            // Same house turned 30 degrees with the road to its east: the long side still becomes the width only if it faces the road.
            var east = new[] { new[] { new[] { 15.0, -100.0 }, new[] { 15.0, 100.0 } } };
            var fit2 = DriveHouses.Fit(Rect(0, 0, 12, 16, 0), east, kit, rules);
            Assert.That(fit2.ok, Is.True, fit2.reason);
            Assert.That(-Math.Sin(fit2.yaw), Is.EqualTo(1).Within(1e-6));
            Assert.That(fit2.width, Is.EqualTo(16).Within(1e-6));
        }

        [Test]
        public void ShopsAndOddShapesKeepTheirBox()
        {
            var kit = Kit();
            var rules = new DriveHouses.FitRules();
            var road = new[] { new[] { new[] { -500.0, -30.0 }, new[] { 500.0, -30.0 } } };
            Assert.That(DriveHouses.Fit(Rect(0, 0, 60, 40, 0), road, kit, rules).reason, Is.EqualTo("not a house's area"));
            var ell = new[] { new[] { 0.0, 0 }, new[] { 18.0, 0 }, new[] { 18.0, 5 }, new[] { 5.0, 5 }, new[] { 5.0, 18 }, new[] { 0.0, 18 } };
            Assert.That(DriveHouses.Fit(ell, road, kit, rules).reason, Is.EqualTo("not rectangular enough"));
            var far = new[] { new[] { new[] { -500.0, -300.0 }, new[] { 500.0, -300.0 } } };
            Assert.That(DriveHouses.Fit(Rect(0, 0, 16, 12, 0), far, kit, rules).reason, Is.EqualTo("no road within reach"));
            Assert.That(DriveHouses.Fit(Rect(0, 0, 30, 6, 0), road, kit, rules).ok, Is.False);
        }

        [Test]
        public void HowManyMappedBuildingsBecomeHouses()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Drive, "Data/town-drive-v002.json")));
            var scenery = doc.RootElement.GetProperty("scenery");
            var buildings = scenery.GetProperty("buildings").EnumerateArray()
                .Select(b => (IList<double[]>)b.GetProperty("points").EnumerateArray().Select(p => new[] { p.GetProperty("x").GetDouble(), p.GetProperty("z").GetDouble() }).ToList()).ToList();
            var roads = scenery.GetProperty("roads").EnumerateArray()
                .Select(r => r.GetProperty("points").EnumerateArray().Select(p => new[] { p.GetProperty("x").GetDouble(), p.GetProperty("z").GetDouble() }).ToArray()).ToList();
            var picks = DriveHouses.PickFootprints(Kit(), buildings, roads, Lots(), new DriveHouses.FitRules(), out var refused);
            TestContext.WriteLine($"{buildings.Count} mapped buildings: {picks.Length} become houses; kept as boxes: " +
                string.Join(", ", refused.OrderByDescending(r => r.Value).Select(r => $"{r.Key} {r.Value}")));
            Assert.That(picks.Length, Is.GreaterThan(100), "Most of the drive's buildings are houses.");
            foreach (var p in picks)
            {
                Assert.That(p.scaleX, Is.InRange(.8, 1.35));
                Assert.That(p.scaleZ, Is.InRange(.8, 1.35));
            }
            // Determinism: a second pass picks the same.
            var again = DriveHouses.PickFootprints(Kit(), buildings, roads, Lots(), new DriveHouses.FitRules(), out _);
            Assert.That(again.Select(p => (p.index, p.variant, p.palette, p.mirror)), Is.EqualTo(picks.Select(p => (p.index, p.variant, p.palette, p.mirror))));
        }
    }
}
