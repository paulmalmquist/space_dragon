using System;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpaceDragon.TownDrive.UnityRuntime;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveDepartureTests
    {
        private TownDriveSession drive;
        private static readonly DriveInput Forward = new DriveInput { throttle = 1 };
        private const double Dt = DriveSimulation.StepSeconds;

        [SetUp] public void Home()
        {
            var path = Path.Combine(Application.dataPath, "SpaceDragon", "TownDrive", "Data", "town-drive-v001.json");
            drive = new TownDriveSession(TownDriveJson.Parse(File.ReadAllText(path)));
        }

        private void Advance(int ticks, DriveInput input)
        {
            for (int i = 0; i < ticks; i++) drive.Advance(Dt, input);
        }

        [Test] public void QuickDriveKeepsNormalSpawnAndCannotEnterWhenMoving()
        {
            var source = drive.Data.route.spawn;
            Assert.That(drive.AtHome, Is.True);
            Assert.That(drive.State.x, Is.EqualTo(source.x));
            Assert.That(drive.WalkFromHome(), Is.True);
            Assert.That(drive.WalkFromHome(), Is.False);
            drive.QuickDrive();
            Assert.That(drive.Departure, Is.Null);
            Assert.That(drive.State.x, Is.EqualTo(source.x));
            Advance(20, Forward);
            Assert.That(drive.WalkFromHome(), Is.False);
        }

        [Test] public void WalkPauseReverseAndRecoveryRemainOnTheCorrectSideOfTheDoor()
        {
            drive.WalkFromHome();
            var walk = drive.Departure;
            Assert.That(walk.Walker().x, Is.EqualTo(19.8).Within(.0001));
            Assert.That(drive.Interact(), Is.False);
            Advance(300, Forward);
            Assert.That(walk.Walker().x, Is.EqualTo(DriveDeparture.DoorX + .57).Within(.001));
            Assert.That(drive.Interact(), Is.True);
            Assert.That(drive.Interact(), Is.False);
            drive.SetPaused(true);
            Advance(90, Forward);
            Assert.That(walk.Door, Is.Zero);
            Assert.That(drive.Interact(), Is.False);
            drive.SetPaused(false);
            Advance(200, Forward);
            Assert.That(walk.Door, Is.Zero);
            var back = new DriveInput { brake = 1 };
            Advance(270, back);
            Assert.That(walk.AtDoor, Is.True);
            Assert.That(walk.Walker().x, Is.LessThan(DriveDeparture.DoorX - 1.4));
            Assert.That(drive.Interact(), Is.True);
            Advance(450, back);
            Assert.That(walk.Distance, Is.Zero);
            drive.Reset();
            Assert.That(drive.Departure.Distance, Is.Zero);
            Assert.That(drive.Departure.Opening, Is.False);
        }

        [TestCase(-1)] [TestCase(0)] [TestCase(1)]
        public void BothEdgesClearThePalmPostsAndParkedVan(double side)
        {
            drive.WalkFromHome();
            var walk = drive.Departure;
            for (int i = 0; i < 930; i++)
            {
                if (walk.AtDoor) drive.Interact();
                drive.Advance(Dt, new DriveInput { throttle = 1, steer = side });
                var p = walk.Walker();
                if (p.z < -13) Assert.That(DriveDeparture.Floor(p.x, p.z), Is.EqualTo(.083).Within(.0001));
                if (p.x > 13) Assert.That(DriveDeparture.Floor(p.x, p.z), Is.EqualTo(.25).Within(.0001));
                double dx = p.x - DriveDeparture.VanX, dz = p.z - DriveDeparture.VanZ;
                double c = Math.Cos(DriveDeparture.VanYaw), s = Math.Sin(DriveDeparture.VanYaw);
                Assert.That(Math.Abs(c * dx - s * dz) > 1.27 || Math.Abs(s * dx + c * dz) > 2.81, Is.True, $"walk entered body at {i}");
                Assert.That(Math.Pow(p.x - 7, 2) + Math.Pow(p.z + 14, 2), Is.GreaterThan(1));
                foreach (double z in new[] { -9.48, -12.52 })
                    Assert.That(Math.Pow(p.x - 11.09, 2) + Math.Pow(p.z - z, 2), Is.GreaterThan(.165));
            }
            Assert.That(walk.AtVan, Is.True);
            Assert.That(walk.Walker().z, Is.LessThan(-25.9));
        }

        [Test] public void SlowAndFastFramesMatchWhenBoardingAndStoppingHalfwayDownTheDrive()
        {
            var slow = drive;
            var fast = new TownDriveSession(drive.Data);
            slow.WalkFromHome();
            fast.WalkFromHome();
            void Compare(int ticks, DriveInput input)
            {
                for (int i = 0; i < ticks / 3; i++) slow.Advance(3 * Dt, input);
                for (int i = 0; i < ticks * 2; i++) fast.Advance(.5 * Dt, input);
                Assert.That(slow.TickCount, Is.EqualTo(fast.TickCount));
                Assert.That(slow.Departure.Distance, Is.EqualTo(fast.Departure.Distance).Within(1e-9));
                Assert.That(slow.State.x, Is.EqualTo(fast.State.x).Within(1e-9));
                Assert.That(slow.State.z, Is.EqualTo(fast.State.z).Within(1e-9));
                Assert.That(slow.State.elapsedSeconds, Is.EqualTo(fast.State.elapsedSeconds).Within(1e-9));
            }
            Compare(210, Forward);
            Assert.That(slow.Interact() && fast.Interact(), Is.True);
            Compare(810, Forward);
            Assert.That(slow.Interact() && fast.Interact(), Is.True);
            Compare(180, default);
            Compare(150, Forward);
            Compare(60, new DriveInput { handbrake = true });
            Assert.That(slow.State.speed, Is.Zero);
            Assert.That(slow.State.x, Is.LessThan(DriveDeparture.VanX - 3));
            Assert.That(slow.Departure.Phase, Is.EqualTo(DeparturePhase.Driveway));
        }

        [Serializable] private sealed class ImportedCourt
        {
            public DriveObstacle[] obstacles = Array.Empty<DriveObstacle>();
            public DrivePose[] parkedVehicles = Array.Empty<DrivePose>();
        }

        [Test] public void AssistedTurnClearsTheImportedObstaclesParkedCarsAndMovingTraffic()
        {
            string file = Path.Combine(Application.dataPath, "SpaceDragon", "TownDrive", "Imported", "town-drive-scene-v001.json");
            var court = JsonUtility.FromJson<ImportedCourt>(File.ReadAllText(file));
            Assert.That(court.obstacles.Length, Is.GreaterThan(0));
            Assert.That(court.parkedVehicles.Length, Is.GreaterThan(0));
            var nearby = new List<DriveObstacle>();
            foreach (var o in court.obstacles)
                if (Math.Abs(o.x) < 30 && Math.Abs(o.z + 25) < 30) nearby.Add(o);
            foreach (var parked in court.parkedVehicles)
                for (int i = -1; i <= 1; i++)
                    nearby.Add(new DriveObstacle { id = "parked", radius = .9,
                        x = parked.x + i * 1.1 * Math.Sin(parked.yaw), z = parked.z + i * 1.1 * Math.Cos(parked.yaw) });
            drive = new TownDriveSession(drive.Data, sceneObstacles: nearby.ToArray());
            drive.WalkFromHome();
            Advance(240, Forward);
            drive.Interact();
            Advance(840, Forward);
            drive.Interact();
            Advance(180, default);
            Assert.That(drive.Departure.Phase, Is.EqualTo(DeparturePhase.Driveway));
            var moving = new List<DriveObstacle>();
            void Check(DriveObstacle o)
            {
                // Three discs span the van including both overhangs.
                for (int i = -1; i <= 1; i++)
                {
                    var pose = drive.State;
                    double dx = pose.x + i * 1.54 * Math.Sin(pose.yaw) - o.x;
                    double dz = pose.z + i * 1.54 * Math.Cos(pose.yaw) - o.z;
                    double radius = 1.11 + o.radius;
                    if (dx * dx + dz * dz < radius * radius)
                        Assert.Fail("Assisted turn overlaps " + o.id + " at tick " + drive.TickCount);
                }
            }
            for (int i = 0; i < 600 && drive.Departure != null; i++)
            {
                drive.Advance(Dt, Forward);
                moving.Clear();
                drive.Traffic.AppendCollisionProxies(moving, drive.State.x, drive.State.z);
                foreach (var o in nearby) Check(o);
                foreach (var o in moving) Check(o);
            }
            Assert.That(drive.Departure, Is.Null);
            Advance(12, Forward);
            Assert.That(drive.State.bonkSeconds, Is.Zero);
        }

        [Test] public void NoWalkingInputLeaksIntoTheEngineAndLaneJoinHasNoJumpOrCheckpointWrite()
        {
            int saves = 0;
            drive.CheckpointChanged += _ => saves++;
            drive.WalkFromHome();
            var walk = drive.Departure;
            Advance(250, Forward);
            drive.Interact();
            Advance(900, Forward);
            Assert.That(drive.Interact(), Is.True);
            Assert.That(drive.Interact(), Is.False);
            Advance(70, Forward);
            Assert.That(walk.DriverDoor, Is.EqualTo(1));
            Advance(130, Forward);
            Assert.That(walk.DriverDoor, Is.Zero);
            Assert.That(walk.Phase, Is.EqualTo(DeparturePhase.Driveway));
            Assert.That(drive.State.speed, Is.Zero);
            Advance(1, default);
            Advance(45, Forward);
            Advance(70, new DriveInput { brake = 1 });
            Assert.That(drive.State.speed, Is.Zero);
            for (int i = 0; i < 700 && drive.Departure != null; i++)
            {
                var old = drive.State;
                drive.Advance(Dt, Forward);
                var next = drive.State;
                Assert.That(Math.Pow(next.x - old.x, 2) + Math.Pow(next.z - old.z, 2), Is.LessThan(.065 * .065));
                Assert.That(Math.Abs(next.yaw - old.yaw), Is.LessThan(.04));
                if (next.x > -6.8)
                    Assert.That(next.z, Is.EqualTo(-25 + (13.95 - next.x) * 2 / 21.15).Within(.20));
            }
            Assert.That(drive.Departure, Is.Null);
            var lane = drive.Simulation.Route.LanePoseAt(DriveDeparture.JoinS);
            Assert.That(drive.State.x, Is.EqualTo(lane.x).Within(.001));
            Assert.That(drive.State.z, Is.EqualTo(lane.z).Within(.001));
            Assert.That(drive.State.yaw, Is.EqualTo(lane.yaw).Within(.001));
            Assert.That(drive.State.speed, Is.GreaterThan(3));
            Advance(5, Forward);
            Assert.That(drive.State.routeS, Is.GreaterThan(DriveDeparture.JoinS));
            Assert.That(drive.State.bonkSeconds, Is.Zero);
            Assert.That(drive.State.visited, Is.EqualTo(new[] { "home" }));
            Assert.That(saves, Is.Zero);
        }
    }
}
