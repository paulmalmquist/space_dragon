using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SpaceDragon.TownDrive.UnityRuntime;
using UnityEngine;
using Fit = SpaceDragon.TownDrive.Runtime.TownDriveFleet.Fitting;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveFleetTests
    {
        private static DriveTraffic Fleet()
        {
            string file = Path.Combine(Application.dataPath, "SpaceDragon", "TownDrive", "Data", "town-drive-v001.json");
            return new DriveTraffic(new DriveRoute(TownDriveJson.Parse(File.ReadAllText(file)).route));
        }

        [TestCase("sedan", "traffic.sedan", .009f)]
        [TestCase("suv", "traffic.suv", 0f)]
        [TestCase("van", "traffic.van", .009f)]
        [TestCase("minivan", null, 0f)]
        [TestCase("unknown", null, 0f)]
        public void ReviewUsesOnlyTheThreeStockTrafficAnchors(string kind, string slot, float forward)
        {
            Assert.That(TownDriveFleet.ReviewBody(kind), Is.EqualTo((slot, forward)));
        }

#if UNITY_EDITOR
        private static void AssertFinish(Color expected, Color actual)
        {
            // MaterialPropertyBlock converts between colour spaces on write/read.
            // Allow rounding in that float conversion, including on dark paint.
            for (int channel = 0; channel < 4; channel++)
                Assert.That(actual[channel], Is.EqualTo(expected[channel]).Within(1e-6f),
                    $"Traffic finish channel {channel}");
        }

        [Test] public void ReviewLodsSharePaintAndAlloyButOnlyBrakeEmittersSwitch()
        {
            var root = new GameObject("Pooled traffic fixture");
            var materials = new List<Material>();
            Renderer Part(string role)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.transform.SetParent(root.transform, false);
                var renderer = part.GetComponent<Renderer>();
                var material = new Material(renderer.sharedMaterial) { name = "drive.traffic." + role };
                materials.Add(material);
                renderer.sharedMaterial = material;
                return renderer;
            }

            try
            {
                var host = root.AddComponent<TownDriveExperience>();
                var car = System.Array.Find(Fleet().Vehicles, v => TownDriveFleet.Select(v).Equipment == Fit.Stock);
                var finish = TownDriveFleet.Select(car);
                ColorUtility.TryParseHtmlString(finish.Paint, out var paint);
                ColorUtility.TryParseHtmlString(finish.Alloy, out var alloy);
                var levels = new LOD[3];
                for (int i = 0; i < levels.Length; i++)
                    levels[i] = new LOD(.2f * (2-i), new[] { Part("paint"), Part("alloy"), Part("tail"), Part("brake") });
                root.AddComponent<LODGroup>().SetLODs(levels);
                var appearance = host.BindTrafficAppearance(root, car);
                Assert.AreEqual(3, appearance.brakes.Count);
                appearance.equipment = Part("rack");
                var block = new MaterialPropertyBlock();
                foreach (var level in levels)
                {
                    level.renderers[0].GetPropertyBlock(block, 0);
                    AssertFinish(paint.linear, block.GetColor("_BaseColor"));
                    level.renderers[1].GetPropertyBlock(block, 0);
                    AssertFinish(alloy.linear, block.GetColor("_BaseColor"));
                }
                foreach (bool braking in new[] { false, true, false })
                {
                    appearance.Present(braking, 10 * 10);
                    foreach (var level in levels)
                    {
                        Assert.IsTrue(level.renderers[2].enabled);
                        Assert.AreEqual(braking, level.renderers[3].enabled);
                    }
                    Assert.IsTrue(appearance.equipment.enabled);
                    appearance.Present(braking, 170 * 170);
                    Assert.IsFalse(appearance.equipment.enabled);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                foreach (var material in materials) Object.DestroyImmediate(material);
            }
        }
#endif

        [Test] public void BothDirectionsSeeVariedTrafficAndOnlyCompatibleGear()
        {
            var inbound = new HashSet<string>();
            var outbound = new HashSet<string>();
            var fittings = new HashSet<Fit>();
            var looks = new HashSet<string>();
            int stock = 0;
            foreach (var car in Fleet().Vehicles)
            {
                var look = TownDriveFleet.Select(car);
                (car.direction < 0 ? inbound : outbound).Add(look.Paint);
                looks.Add(car.kind + look.Paint + look.Alloy + look.Equipment);
                fittings.Add(look.Equipment);
                if (look.Equipment == Fit.Stock) stock++;
                else Assert.That(look.Equipment.ToString().ToLowerInvariant(), Does.StartWith(car.kind));
                Assert.That(look.Paint, Does.Match("^#[a-f0-9]{6}$"));
                Assert.That(look.Alloy, Does.Match("^#[a-f0-9]{6}$"));
            }
            Assert.That(inbound.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(outbound.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(looks.Count, Is.GreaterThanOrEqualTo(40));
            Assert.That(stock, Is.InRange(32, 54));
            Assert.That(fittings, Does.Contain(Fit.VanLadder));
            Assert.That(fittings, Does.Contain(Fit.SuvBoard));
            Assert.That(fittings, Does.Contain(Fit.SuvBox));
        }

        [Test] public void PoolReuseAndTrafficMotionCannotChangeIdentityOrPhysics()
        {
            var vehicles = Fleet().Vehicles;
            var first = new TownDriveFleet[vehicles.Length];
            for (int i = 0; i < vehicles.Length; i++)
            {
                var previous = vehicles[i].Clone();
                first[i] = TownDriveFleet.Select(vehicles[i]);
                Assert.That(vehicles[i].s, Is.EqualTo(previous.s));
                Assert.That(vehicles[i].speed, Is.EqualTo(previous.speed));
                Assert.That(vehicles[i].lane, Is.EqualTo(previous.lane));
                Assert.That(vehicles[i].kind, Is.EqualTo(previous.kind));
                Assert.That(vehicles[i].colorIndex, Is.EqualTo(previous.colorIndex));
                Assert.That(vehicles[i].braking, Is.EqualTo(previous.braking));
            }
            for (int i = vehicles.Length - 1; i >= 0; i--)
            {
                var car = vehicles[i].Clone();
                car.s += 165;
                car.speed = 0;
                car.braking = true;
                Assert.That(TownDriveFleet.Select(car), Is.EqualTo(first[i]));
                Assert.That(car.braking, Is.True);
            }
        }
    }
}
