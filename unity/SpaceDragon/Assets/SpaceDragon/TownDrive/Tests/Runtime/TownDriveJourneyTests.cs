using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using SpaceDragon.TownDrive.UnityRuntime;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveJourneyTests
    {
        [Serializable] public sealed class Street
        {
            public DriveObstacle[] obstacles = Array.Empty<DriveObstacle>();
            public DrivePose[] parkedVehicles = Array.Empty<DrivePose>();
        }

        private sealed class Memory : ITownDrivePreferences
        {
            private readonly Dictionary<string, string> values = new Dictionary<string, string>();
            public int PieceWrites;
            public string Read(string key) => values.TryGetValue(key, out var value) ? value : null;
            public void Write(string key, string value)
            {
                if (key == DriveGardenSave.Key) PieceWrites++;
                values[key] = value;
            }
            public void Flush() { }
            public DriveGardenSave Journal() => new DriveGardenSave(Read, Write, Flush);
        }

        private readonly DriveInput gas = new DriveInput { throttle = 1 };
        private TownDriveData data;
        private DriveObstacle[] obstacles;
        private TownDriveSession drive;
        private Memory memory;

        private TownDriveSession Load()
        {
            var save = new TownDriveSave(memory, new DriveSimulation(new DriveRoute(data.route)));
            var session = new TownDriveSession(data, save.Load(), obstacles, memory.Journal());
            if (save.ResumeGardenRoute) session.SetJourneyGuide(true);
            session.CheckpointChanged += state => save.Save(state, session.Guide?.Enabled == true);
            return session;
        }

        [SetUp] public void Import()
        {
            var root = Path.Combine(Application.dataPath, "SpaceDragon", "TownDrive");
            data = TownDriveJson.Parse(File.ReadAllText(Path.Combine(root, "Data", "town-drive-v001.json")));
            var scene = JsonUtility.FromJson<Street>(File.ReadAllText(Path.Combine(root,"Imported","town-drive-scene-v001.json")));
            Assert.That(scene.obstacles.Length, Is.Positive);
            Assert.That(scene.parkedVehicles.Length, Is.Positive);
            var closure = new HashSet<string>();
            foreach (var o in data.closureObstacles) closure.Add(o.id);
            var colliders = new List<DriveObstacle>();
            foreach (var o in scene.obstacles) if (!closure.Contains(o.id)) colliders.Add(o);
            foreach (var parked in scene.parkedVehicles)
                for (int i = -1; i <= 1; i++)
                    colliders.Add(new DriveObstacle { id = "parked", radius = .9,
                        x = parked.x + i * 1.1 * Math.Sin(parked.yaw), z = parked.z + i * 1.1 * Math.Cos(parked.yaw) });
            obstacles = colliders.ToArray();
            memory = new Memory();
            drive = Load();
        }

        private void RunTo(Func<bool> done, int seconds, DriveInput input, int step)
        {
            int frames = 0;
            while (!done() && frames++ * step < 60 * seconds)
            {
                drive.Advance(DriveSimulation.StepSeconds * step, input);
                if (drive.State.bonkSeconds > 0) Assert.Fail("Contact at " + drive.State.routeS);
            }
            Assert.That(done(), Is.True, "Stalled at " + drive.State.routeS + " m, " + drive.State.checkpointId);
        }

        [Test] public void VanStopsBeforeTheDriverStepsThroughTheOpenDoor()
        {
            var first = new DriveParking(0);
            Assert.That(first.EyeX, Is.EqualTo(DriveParking.VanX + DriveParking.SeatX));
            var last = first;
            for (int i = 1; i <= 552; i++)
            {
                var pose = new DriveParking(i / 120.0);
                Assert.That(pose.VanZ, Is.InRange(last.VanZ, DriveParking.ParkedZ));
                Assert.That(pose.Speed, Is.InRange(0d, last.Speed));
                double x = pose.EyeX - DriveParking.VanX, z = pose.EyeZ - pose.VanZ;
                if (x < -.8 && x > -1.12)
                {
                    Assert.That(pose.Speed, Is.Zero);
                    Assert.That(pose.Door, Is.EqualTo(1));
                    Assert.That(z, Is.InRange(.20, 1.20));
                    Assert.That(pose.EyeY, Is.LessThan(1.43));
                }
                // Closest point on the leaf, from hinge to trailing edge.
                double angle = pose.Door * 66 * Math.PI / 180;
                double dx = x + .99, dz = z - 1.34;
                double u = Math.Max(0, Math.Min(1.245, -dx * Math.Sin(angle) - dz * Math.Cos(angle)));
                double sx = dx + u * Math.Sin(angle), sz = dz + u * Math.Cos(angle);
                Assert.That(sx * sx + sz * sz, Is.GreaterThan(.18 * .18));
                Assert.That(Math.Abs(pose.EyeX - last.EyeX), Is.LessThan(.04));
                Assert.That(Math.Abs(pose.EyeZ - last.EyeZ), Is.LessThan(.05));
                last = pose;
            }
            Assert.That(last.Door, Is.Zero);
            Assert.That(last.EyeX, Is.Zero.Within(.0001));
            Assert.That(last.EyeZ, Is.EqualTo(DriveGarden.StartZ).Within(.0001));
        }

        [TestCase(1, false)]
        [TestCase(3, false)]
        [TestCase(3, true)]
        [TestCase(6, false)]
        public void FromFrontDoorToShelfWithRealTraffic(int step, bool reload)
        {
            Assert.That(drive.WalkFromHome(), Is.True);
            RunTo(() => drive.Departure.AtDoor, 6, gas, step);
            Assert.That(drive.Interact(), Is.True);
            RunTo(() => drive.Departure.AtVan, 22, gas, step);
            Assert.That(drive.Interact(), Is.True);
            RunTo(() => drive.Departure.Phase == DeparturePhase.Driveway, 4, gas, step);
            Assert.That(drive.State.speed, Is.Zero);
            drive.Advance(step * DriveSimulation.StepSeconds, default);
            RunTo(() => drive.Guide.AtStop, 20, gas, step);
            Assert.That(drive.Guide.WaitingForRelease, Is.True);
            if (reload) drive.Advance(.1, gas);
            Assert.That(drive.State.speed, Is.Zero);
            drive.Advance(step * DriveSimulation.StepSeconds, default);
            RunTo(() => drive.State.checkpointId == "leg-1", 130, gas, step);
            if (reload)
            {
                drive = Load();
                Assert.That(drive.State.checkpointId, Is.EqualTo("leg-1"));
                Assert.That(drive.Guide?.Enabled, Is.True);
            }
            RunTo(() => drive.Guide.Arrived, 210, gas, step);
            Assert.That(drive.State.visited, Is.EqualTo(new[]{"home","leg-1","leg-2"}));
            Assert.That(drive.State.speed, Is.Zero);
            Assert.That(drive.CanVisit, Is.True);
            var parked = drive.State.Clone();
            double trafficTime = drive.Traffic.ElapsedSeconds;
            Assert.That(drive.VisitGarden(), Is.True);
            RunTo(() => drive.OnStoreWalk, 6, default, step);
            Assert.That(drive.Garden.Z, Is.LessThan(-12.5));
            RunTo(() => drive.Garden.Close && drive.Garden.Z >= 31, 34, gas, step);
            Assert.That(memory.PieceWrites, Is.Zero);
            Assert.That(drive.Interact(), Is.True);
            Assert.That(drive.Interact(), Is.False);
            Assert.That(drive.Find.Saved, Is.True);
            RunTo(() => drive.Garden.CanBeginReturn, 3, default, step);
            Assert.That(drive.Interact(), Is.True);
            RunTo(() => drive.Garden.AtVan, 36, default, step);
            Assert.That(drive.Interact(), Is.True);
            Assert.That(drive.Reboarding, Is.True);
            Assert.That(drive.OnStoreWalk, Is.False);
            RunTo(() => drive.Parking.Door > .99, 2, default, step);
            drive.SetPaused(true);
            var board = drive.BoardSeconds;
            drive.Advance(.1, gas);
            Assert.That(drive.BoardSeconds, Is.EqualTo(board));
            drive.SetPaused(false);
            Assert.That(drive.Interact(), Is.False);
            RunTo(() => drive.ReadyForRoad, 4, gas, step);
            Assert.That(drive.Parking.Door, Is.Zero);
            Assert.That(drive.Parking.Speed, Is.Zero);
            Assert.That(drive.Parking.VanZ, Is.EqualTo(DriveParking.ParkedZ));
            Assert.That(drive.Parking.EyeX, Is.EqualTo(DriveParking.VanX + DriveParking.SeatX));
            Assert.That(drive.Parking.EyeZ, Is.EqualTo(DriveParking.ParkedZ + DriveParking.SeatZ));
            Assert.That(memory.PieceWrites, Is.EqualTo(1));
            Assert.That(drive.ReturnToVan(), Is.True);
            Assert.That(drive.Reboarding, Is.False);
            Assert.That(drive.Traffic.ElapsedSeconds, Is.EqualTo(trafficTime));
            Assert.That(drive.State.x, Is.EqualTo(parked.x));
            Assert.That(drive.State.z, Is.EqualTo(parked.z));
            Assert.That(drive.State.yaw, Is.EqualTo(parked.yaw));
            Assert.That(drive.State.elapsedSeconds, Is.EqualTo(parked.elapsedSeconds));
            Assert.That(drive.State.visited, Is.EqualTo(parked.visited));
            Assert.That(drive.VisitGarden(), Is.True);
            Assert.That(drive.Garden.PreviouslyFound, Is.True);
            RunTo(() => drive.OnStoreWalk, 6, default, step);
            drive.Interact();
            RunTo(() => drive.Garden.Close, 36, default, step);
            Assert.That(drive.Interact(), Is.True);
            Assert.That(memory.PieceWrites, Is.EqualTo(1));
            var restored = Load();
            Assert.That(restored.Find.Found, Is.True);
            Assert.That(restored.State.checkpointId, Is.EqualTo("leg-2"));
            TestContext.WriteLine($"Store at {parked.routeS:F2} m after {parked.elapsedSeconds:F1} s, {obstacles.Length} imported proxies, {drive.Traffic.Vehicles.Length} traffic, zero contacts, one saved piece.");
        }
    }
}
