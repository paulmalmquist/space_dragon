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
