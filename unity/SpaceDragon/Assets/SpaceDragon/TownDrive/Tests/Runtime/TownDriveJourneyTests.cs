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
            public int PieceWrites, Writes, Flushes;
            public int FailFlushAt;
            public string DropKey, UnreadableKey;
            public string Read(string key)
            {
                if (key == UnreadableKey) throw new InvalidOperationException("Synthetic read failure");
                return values.TryGetValue(key, out var value) ? value : null;
            }
            public void Write(string key, string value)
            {
                Writes++;
                if (key == DropKey) return;
                if (key == DriveGardenSave.Key) PieceWrites++;
                values[key] = value;
            }
            public void Flush()
            {
                if (++Flushes == FailFlushAt) throw new IOException("Interrupted flush");
            }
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

        private DriveState AtLeg(int index)
        {
            var state = drive.Simulation.CreateState();
            state.visited = Array.ConvertAll(data.route.checkpoints, point => point.id);
            Array.Resize(ref state.visited, index + 1);
            state.checkpointId = state.visited[index];
            return drive.Simulation.Reset(state);
        }

        [Test]
        public void UnreadableBackupProtectsWritesButAllowsTheGoodRoadCheckpoint()
        {
            var writer = new TownDriveSave(memory, drive.Simulation);
            Assert.That(writer.Save(AtLeg(2), true), Is.True);
            int writes = memory.Writes;
            memory.UnreadableKey = TownDriveSave.BackupKey;
            var restored = new TownDriveSave(memory, drive.Simulation);
            Assert.That(restored.Load().checkpointId, Is.EqualTo("leg-2"));
            Assert.That(restored.ResumeGardenRoute, Is.True);
            Assert.That(restored.WritesProtected, Is.True);
            Assert.That(restored.Save(AtLeg(3)), Is.False);
            Assert.That(memory.Writes, Is.EqualTo(writes));
        }

        [TestCase(2)]
        [TestCase(1)]
        public void StaleSessionCannotRollBackALaterRoadCheckpoint(int oldLeg)
        {
            var writer = new TownDriveSave(memory, drive.Simulation);
            Assert.That(writer.Save(AtLeg(2)), Is.True);
            var older = new TownDriveSave(memory, drive.Simulation);
            Assert.That(older.Load().checkpointId, Is.EqualTo("leg-2"));
            Assert.That(writer.Save(AtLeg(3)), Is.True);
            var main = memory.Read(TownDriveSave.Key);
            var backup = memory.Read(TownDriveSave.BackupKey);
            int writes = memory.Writes;
            Assert.That(older.Save(AtLeg(oldLeg)), Is.False);
            Assert.That(older.WritesProtected, Is.True);
            Assert.That(memory.Writes, Is.EqualTo(writes));
            Assert.That(memory.Read(TownDriveSave.Key), Is.EqualTo(main));
            Assert.That(memory.Read(TownDriveSave.BackupKey), Is.EqualTo(backup));
            Assert.That(Load().State.checkpointId, Is.EqualTo("leg-3"));
        }

        [TestCase(TownDriveSave.Key)]
        [TestCase(TownDriveSave.BackupKey)]
        public void DroppedRoadWriteKeepsPreviousCheckpointAndAllowsRetry(string dropped)
        {
            var save = new TownDriveSave(memory, drive.Simulation);
            Assert.That(save.Save(AtLeg(2), true), Is.True);
            string previous = memory.Read(TownDriveSave.Key);
            memory.DropKey = dropped;
            Assert.That(save.Save(AtLeg(3)), Is.False);
            Assert.That(memory.Read(TownDriveSave.Key), Is.EqualTo(previous));
            var recovered = Load();
            Assert.That(recovered.State.checkpointId, Is.EqualTo("leg-2"));
            Assert.That(recovered.Guide?.Enabled, Is.True);

            memory.DropKey = null;
            Assert.That(save.Save(AtLeg(3)), Is.True);
            Assert.That(memory.Read(TownDriveSave.BackupKey), Is.EqualTo(previous));
            int writes = memory.Writes;
            Assert.That(save.Save(AtLeg(3)), Is.True);
            Assert.That(memory.Writes, Is.EqualTo(writes));
            Assert.That(Load().State.checkpointId, Is.EqualTo("leg-3"));
        }

        [TestCase(TownDriveSave.Key)]
        [TestCase(TownDriveSave.BackupKey)]
        public void FailedReturnCannotReplaceAnotherSessionsProgress(string slot)
        {
            var writer = new TownDriveSave(memory, drive.Simulation);
            Assert.That(writer.Save(AtLeg(2), true), Is.True);
            memory.DropKey = TownDriveSave.Key;
            Assert.That(writer.Save(AtLeg(2)), Is.False);
            memory.DropKey = null;
            var other = new Memory();
            Assert.That(new TownDriveSave(other, drive.Simulation).Save(AtLeg(3)), Is.True);
            memory.Write(slot, other.Read(TownDriveSave.Key));
            string primary = memory.Read(TownDriveSave.Key), backup = memory.Read(TownDriveSave.BackupKey);
            int writes = memory.Writes;
            Assert.That(writer.RetryPending(), Is.False);
            Assert.That(writer.WritesProtected, Is.True);
            Assert.That(writer.RetryPending(), Is.False);
            Assert.That(memory.Writes, Is.EqualTo(writes));
            Assert.That(memory.Read(TownDriveSave.Key), Is.EqualTo(primary));
            Assert.That(memory.Read(TownDriveSave.BackupKey), Is.EqualTo(backup));
        }

        [TestCase("read")]
        [TestCase("primary")]
        [TestCase("backup")]
        [TestCase("backup flush")]
        [TestCase("primary flush")]
        public void OnlyFailedRoadSavesRetryWithTheirOriginalGuideAndCheckpoint(string fault)
        {
            var writer = new TownDriveSave(memory, drive.Simulation);
            Assert.That(writer.RetryPending(), Is.False);
            Assert.That(memory.Writes, Is.Zero);
            Assert.That(writer.Save(AtLeg(1)), Is.True);
            var previous = memory.Read(TownDriveSave.Key);
            if (fault == "read") memory.UnreadableKey = TownDriveSave.Key;
            if (fault == "primary") memory.DropKey = TownDriveSave.Key;
            if (fault == "backup") memory.DropKey = TownDriveSave.BackupKey;
            if (fault == "backup flush") memory.FailFlushAt = memory.Flushes + 1;
            if (fault == "primary flush") memory.FailFlushAt = memory.Flushes + 2;
            var target = AtLeg(2);
            Assert.That(writer.Save(target, true), Is.False);
            target.checkpointId = target.visited[2] = "invalidated";
            memory.DropKey = memory.UnreadableKey = null;
            int attempts = memory.Writes;
            Assert.That(writer.RetryPending(), Is.True);
            if (fault == "primary")
                Assert.That(memory.Writes, Is.EqualTo(attempts + 1), "Do not rotate a verified backup twice.");
            int writes = memory.Writes, flushes = memory.Flushes;
            Assert.That(writer.RetryPending(), Is.False);
            Assert.That(memory.Writes, Is.EqualTo(writes));
            Assert.That(memory.Flushes, Is.EqualTo(flushes));
            Assert.That(memory.Read(TownDriveSave.BackupKey), Is.EqualTo(previous));
            var restored = Load();
            Assert.That(restored.State.checkpointId, Is.EqualTo("leg-2"));
            Assert.That(restored.Guide?.Enabled, Is.True);
        }

        [Test]
        public void ANewRoadSaveSupersedesTheFailedSnapshot()
        {
            var writer = new TownDriveSave(memory, drive.Simulation);
            memory.DropKey = TownDriveSave.Key;
            Assert.That(writer.Save(AtLeg(2), true), Is.False);
            memory.DropKey = null;
            Assert.That(writer.Save(AtLeg(3)), Is.True);
            Assert.That(writer.RetryPending(), Is.False);
            Assert.That(Load().State.checkpointId, Is.EqualTo("leg-3"));
        }

        [Test]
        public void RoadActionsStayBelowNavigationAndClearOfTheSaveNotice()
        {
            foreach (int width in new[] { 320, 360, 390, 498, 505, 506, 640, 1280, 1920 })
            foreach (int height in new[] { 180, 200, 239, 240, 260, 299, 300, 360, 720, 844 })
            foreach (bool notice in new[] { false, true })
            {
                var hud = new TownDriveHudLayout(width, height, notice);
                Assert.That(hud.NavX + hud.NavWidth + 6, Is.LessThanOrEqualTo(hud.PauseX));
                Assert.That(hud.PauseX + hud.PauseWidth, Is.LessThanOrEqualTo(width - 6f));
                float bottom = hud.NavY + hud.NavHeight;
                Assert.That(bottom + 34, Is.LessThanOrEqualTo(hud.RoadTop));
                Assert.That(bottom + 34, Is.LessThanOrEqualTo(hud.HomeTop));
                float limit = notice ? hud.FooterTop - 4 : height - 6;
                Assert.That(hud.RoadTop + hud.RoadHeight, Is.LessThanOrEqualTo(limit));
                Assert.That(hud.HomeTop + (hud.SideBySide ? 38 : 58), Is.LessThanOrEqualTo(limit));
                Assert.That(hud.FooterTop + hud.FooterHeight, Is.LessThanOrEqualTo(height - 6));
            }
        }

        [Test]
        public void PauseMenuSeparatesResumeAndActionsEvenInShortWindows()
        {
            foreach (int width in new[] { 320, 360, 390, 408, 640, 1280 })
            foreach (int height in new[] { 180, 200, 240, 270, 292, 320, 360, 720, 844 })
            {
                var box = new TownDrivePauseLayout(width, height);
                Assert.That(box.Left, Is.GreaterThanOrEqualTo(8f));
                Assert.That(box.Left + box.Width, Is.LessThanOrEqualTo(width - 8f));
                Assert.That(box.Top, Is.GreaterThanOrEqualTo(4f));
                Assert.That(box.Top + box.Height, Is.LessThanOrEqualTo(height - 4f));
                Assert.That(box.Inner - box.ResumeWidth - 8, Is.GreaterThanOrEqualTo(180f));
                Assert.That(box.Header + box.ButtonHeight, Is.LessThanOrEqualTo(box.StatusTop));
                Assert.That(box.StatusHeight, Is.GreaterThanOrEqualTo(30f));
                Assert.That(box.StatusTop + box.StatusHeight, Is.LessThanOrEqualTo(box.Row(0)));
                Assert.That(box.Half, Is.GreaterThanOrEqualTo(138f));
                Assert.That(box.X + box.Half, Is.LessThan(box.RightX));
                Assert.That(box.RightX + box.Half, Is.EqualTo(box.X + box.Inner));
                Assert.That(box.ButtonHeight, Is.GreaterThanOrEqualTo(24f));
                for (int i = 0; i < 3; i++)
                    Assert.That(box.Row(i) + box.ButtonHeight, Is.LessThan(box.Row(i + 1)));
                Assert.That(box.Row(3) + 28, Is.LessThanOrEqualTo(box.Top + box.Height - 2));
            }
        }

        private void BeginParking()
        {
            var pose = drive.Simulation.Route.LanePoseAt(1356.85);
            var parked = AtLeg(2);
            parked.routeS = pose.s;
            parked.x = pose.x;
            parked.z = pose.z;
            parked.yaw = pose.yaw;
            drive = new TownDriveSession(data, parked, obstacles, memory.Journal());
            Assert.That(drive.VisitGarden(), Is.True);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(6)]
        public void LateMovementDuringParkingWaitsForReleaseEvenAcrossASingleFrame(int ticks)
        {
            BeginParking();
            var latch = new TownDriveInputLatch();
            latch.Clear();
            latch.FilterFor(drive, default);
            double step = DriveSimulation.StepSeconds;
            double end = drive.ApproachDuration + TownDriveSession.ParkAndExitSeconds;
            RunTo(() => end - drive.ArrivalSeconds <= step, 50, default, 1);
            Assert.That(drive.OnStoreWalk, Is.False);
            drive.Advance(step * ticks, latch.FilterFor(drive, gas, true));
            Assert.That(drive.OnStoreWalk, Is.True);
            Assert.That(latch.WaitingForRelease, Is.True);
            Assert.That(drive.Garden.Z, Is.EqualTo(DriveGarden.StartZ));
            // Opposite keys can cancel the axis while both are still down.
            drive.Advance(step, latch.FilterFor(drive, default, true));
            drive.Advance(step, latch.FilterFor(drive, new DriveInput { steer = 1 }, true));
            Assert.That(drive.Garden.X, Is.Zero);
            Assert.That(drive.Garden.Stride, Is.Zero);
            drive.Advance(step, latch.FilterFor(drive, default));
            Assert.That(latch.WaitingForRelease, Is.False);
            drive.Advance(step, latch.FilterFor(drive, gas, true));
            Assert.That(drive.Garden.Z, Is.GreaterThan(DriveGarden.StartZ));
            Assert.That(memory.PieceWrites, Is.Zero);
        }

        [Test]
        public void FinalNeutralParkingFrameAllowsImmediateWalking()
        {
            BeginParking();
            var latch = new TownDriveInputLatch();
            double step = DriveSimulation.StepSeconds;
            double end = drive.ApproachDuration + TownDriveSession.ParkAndExitSeconds;
            RunTo(() => end - drive.ArrivalSeconds <= 3 * step, 50, default, 1);
            drive.Advance(step, latch.FilterFor(drive, gas));
            Assert.That(latch.WaitingForRelease, Is.True);
            drive.Advance(3 * step, latch.FilterFor(drive, default));
            Assert.That(drive.OnStoreWalk, Is.True);
            Assert.That(latch.WaitingForRelease, Is.False);
            drive.Advance(step, latch.FilterFor(drive, gas, true));
            Assert.That(drive.Garden.Walking, Is.True);
        }

        [Test]
        public void OpposingLookKeysCancelAndEitherSideStillWorksAlone()
        {
            Assert.That(TownDriveInputLatch.LookAxis(true, true), Is.Zero);
            Assert.That(TownDriveInputLatch.LookAxis(false, false), Is.Zero);
            Assert.That(TownDriveInputLatch.LookAxis(true, false), Is.EqualTo(-1));
            Assert.That(TownDriveInputLatch.LookAxis(false, true), Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StartingGardenFollowWaitsForReleaseWithoutTakingThePiece(bool space)
        {
            BeginParking();
            RunTo(() => drive.OnStoreWalk, 50, default, 3);
            var latch = new TownDriveInputLatch();
            void Step(DriveInput raw, bool use = false)
            {
                if (use && drive.Interact()) latch.Clear();
                drive.Advance(DriveSimulation.StepSeconds, latch.FilterFor(drive, raw));
            }
            Step(gas);
            Step(new DriveInput { throttle = 1, handbrake = space }, true);
            double start = drive.Garden.Z;
            for (int i = 0; i < 30; i++) Step(gas);
            for (int i = 0; i < 90; i++) Step(default);
            Assert.That(drive.Garden.Automatic, Is.True);
            Assert.That(drive.Garden.Z, Is.GreaterThan(start + 3));
            Assert.That(memory.PieceWrites, Is.Zero);
            Step(gas);
            Assert.That(drive.Garden.Automatic, Is.False, "A fresh press takes over");
            Step(default);
            Step(default, true);
            Step(default);
            Step(gas, true);
            Assert.That(drive.Garden.Automatic, Is.False, "Stop also consumes held movement");
            double stopped = drive.Garden.Z;
            Step(gas);
            Assert.That(drive.Garden.Z, Is.EqualTo(stopped));
            Step(default);
            Step(default, true);
            RunTo(() => drive.Garden.Close, 34, default, 3);
            Assert.That(drive.Garden.Automatic || drive.Garden.Collected, Is.False);
            Assert.That(memory.PieceWrites, Is.Zero);
            Assert.That(drive.Interact(), Is.True);
            Assert.That(drive.Interact(), Is.False);
            Assert.That(memory.PieceWrites, Is.EqualTo(1));
        }

        [Test] public void RetryReturnToRoadClearsGuideWithoutAwardingTheFindTwice()
        {
            var save = new TownDriveSave(memory, drive.Simulation);
            Assert.That(save.Save(AtLeg(2), true), Is.True);
            drive = Load();
            RunTo(() => drive.Guide.Arrived, 210, gas, 3);
            Assert.That(drive.VisitGarden(), Is.True);
            RunTo(() => drive.OnStoreWalk, 50, default, 3);
            RunTo(() => drive.Garden.Close, 34, gas, 3);
            Assert.That(drive.Interact(), Is.True);
            RunTo(() => drive.Garden.CanBeginReturn, 3, default, 3);
            Assert.That(drive.Interact(), Is.True);
            RunTo(() => drive.Garden.AtVan, 36, default, 3);
            Assert.That(drive.Interact(), Is.True);
            RunTo(() => drive.ReadyForRoad, 50, default, 3);
            Assert.That(drive.ReturnToVan(), Is.True);
            // LeaveStore saves the guide change while the road checkpoint is still leg-2.
            memory.DropKey = TownDriveSave.Key;
            Assert.That(save.Save(drive.State, drive.Guide?.Enabled == true), Is.False);
            memory.DropKey = null;
            Assert.That(save.Save(drive.State, drive.Guide?.Enabled == true), Is.True);
            var restored = Load();
            Assert.That(restored.Guide, Is.Null);
            Assert.That(restored.State.checkpointId, Is.EqualTo("leg-2"));
            Assert.That(restored.Find.Saved, Is.True);
            Assert.That(restored.Find.Record(), Is.True);
            Assert.That(memory.PieceWrites, Is.EqualTo(1));
        }

        [TestCase(TownDriveSave.Key, "larger")]
        [TestCase(TownDriveSave.BackupKey, "larger")]
        [TestCase(TownDriveSave.Key, "future")]
        [TestCase(TownDriveSave.BackupKey, "future")]
        public void UnknownRoadDataPreventsRotationEvenOnRepeatedSave(string slot, string format)
        {
            var save = new TownDriveSave(memory, drive.Simulation);
            var leg = AtLeg(2);
            Assert.That(save.Save(AtLeg(1)), Is.True);
            Assert.That(save.Save(leg), Is.True);
            string payload = format == "larger"
                ? "{\"version\":1,\"extra\":\"" + new string('x', 16384) + "\"}"
                : "{\"version\":42,\"visited\":{\"new\":true}}";
            memory.Write(slot, payload);
            int writes = memory.Writes;
            Assert.That(save.Save(leg), Is.False);
            Assert.That(save.WritesProtected, Is.True);
            var reopened = new TownDriveSave(memory, drive.Simulation);
            reopened.Load();
            Assert.That(reopened.WritesProtected, Is.True);
            Assert.That(reopened.Save(AtLeg(3)), Is.False);
            Assert.That(memory.Writes, Is.EqualTo(writes));
            Assert.That(memory.Read(slot), Is.EqualTo(payload));
        }

        [Test] public void TruncatedPrimaryFallsBackToGuidedCheckpointAndKeepsTheBackupOnRepair()
        {
            var save = new TownDriveSave(memory, drive.Simulation);
            Assert.That(save.Save(AtLeg(2), true), Is.True);
            Assert.That(save.Save(AtLeg(3)), Is.True);
            string backup = memory.Read(TownDriveSave.BackupKey);
            memory.Write(TownDriveSave.Key, "{corrupt");
            var restored = Load();
            Assert.That(restored.State.checkpointId, Is.EqualTo("leg-2"));
            Assert.That(restored.Guide?.Enabled, Is.True);
            restored.SetAssist(true);
            Assert.That(memory.Read(TownDriveSave.BackupKey), Is.EqualTo(backup));
            Assert.That(Load().State.assist, Is.True);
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

        [TestCase(false)] [TestCase(true)]
        public void BothForecourtLanesClearTheBarricadesAndImportedStaticBodies(bool returning)
        {
            var road = new DrivePose { x = -648.616, z = 180.47, yaw = 0 };
            var lane = new DrivePlazaLane(road, returning);
            Assert.That(lane.Connected, Is.True);
            Assert.That(lane.Duration, Is.InRange(20d, 45d));
            var bay = new DriveParking(0);
            var first = lane.At(0, out _);
            var last = lane.At(lane.Duration, out _);
            var gate = returning ? last : first;
            var stall = returning ? first : last;
            Assert.That(gate.x, Is.EqualTo(road.x));
            Assert.That(gate.z, Is.EqualTo(road.z));
            Assert.That(gate.yaw, Is.EqualTo(road.yaw));
            Assert.That(gate.speed, Is.Zero);
            Assert.That(stall.x, Is.EqualTo(DrivePlazaLane.InX));
            Assert.That(stall.z, Is.EqualTo(DrivePlazaLane.OriginZ + (returning ? DriveParking.ParkedZ : bay.VanZ)));
            Assert.That(stall.yaw, Is.Zero);
            Assert.That(stall.speed, Is.EqualTo(returning ? 0 : bay.Speed));
            var bodies = new List<DriveObstacle>();
            foreach (var o in data.closureObstacles) if (o.z>145 && o.x < -565) bodies.Add(o);
            foreach (var o in obstacles) if (o.z>145 && o.x < -565) bodies.Add(o);
            double previousHeight = 0;
            var previous = first;
            double clearance = double.PositiveInfinity;
            bool crossing=false;
            for (int i=1;i<=Math.Ceiling(60*lane.Duration);i++)
            {
                var p = lane.At(i/60d, out double steer);
                double dx=p.x-previous.x,dz=p.z-previous.z;
                double turn = Math.Atan2(Math.Sin(p.yaw-previous.yaw),Math.Cos(p.yaw-previous.yaw));
                double height = DrivePlazaLane.Height(p.x,p.z);
                if (p.z>234 && p.z<237)
                {
                    crossing=true;
                    if (p.x < -616 || height < .2) Assert.Fail("Not on the raised crossing");
                }
                if (!(dx*dx+dz*dz < .13*.13 && Math.Abs(steer)<=1 && Math.Abs(turn)<.025 &&
                      Math.Abs(p.speed-previous.speed)<.048 && Math.Abs(height-previousHeight)<.021))
                    Assert.Fail("Discontinuity at tick "+i+" ("+p.x+", "+p.z+")");
                // Swept minivan footprint, including extra clearance at the mirrors.
                double c=Math.Cos(p.yaw),s=Math.Sin(p.yaw);
                foreach (var o in bodies)
                {
                    double u=o.x-p.x,v=o.z-p.z;
                    double side=Math.Max(0,Math.Abs(u*c-v*s)-1.13);
                    double end=Math.Max(0,Math.Abs(u*s+v*c)-2.606);
                    clearance=Math.Min(clearance,Math.Sqrt(side*side+end*end)-o.radius);
                }
                previousHeight = height;
                previous=p;
            }
            Assert.That(crossing,Is.True);
            Assert.That(clearance,Is.GreaterThan(.15));
            TestContext.WriteLine($"Lane {lane.Duration:F2}s, minimum imported proxy clearance {clearance:F2}m");
        }

        [Test] public void LateOrWrongWayStopsJoinTheApronWithoutCrossingTheClosure()
        {
            foreach(var point in new[] { new DrivePose{x=-699,z=241,yaw=-1.57},new DrivePose{x=-648,z=180,yaw=Math.PI} })
            {
                var arrival=new DrivePlazaLane(point,false);
                var exit=new DrivePlazaLane(point,true);
                Assert.That(arrival.Connected || exit.Connected,Is.False);
                Assert.That(arrival.At(0,out _).z,Is.EqualTo(DrivePlazaLane.InCut));
                Assert.That(exit.At(exit.Duration,out _).z,Is.EqualTo(DrivePlazaLane.OutCut));
            }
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

        [Test]
        public void OfflineLoopWithRealTraffic()
        {
            int frame = 0, recorded = 0, cuts = 0;
            bool filming = true;
            var latch = new TownDriveInputLatch();
            // ReadJourneyPedals accounts for the current frame before sampling input.
            double time = 1f / 60;
            void To(Func<bool> done, DriveInput input = default)
            {
                while (!done())
                {
                    if (++frame > 60 * 460) Assert.Fail("Trip timed out.");
                    time += 1f / 60;
                    bool include = TownDriveRoadFilm.Include(drive.State.routeS);
                    if (filming && !include) cuts++;
                    filming = include;
                    if (filming) recorded++;
                    var control = latch.FilterFor(drive, input);
                    drive.Advance(1f / 60, control);
                    if (drive.State.bonkSeconds > 0) Assert.Fail("Road contact.");
                }
                Assert.That(TownDriveRoadFilm.Include(drive.State.routeS), Is.True,
                    $"Omitted milestone at {drive.State.routeS:F1} m");
            }
            Assert.That(drive.WalkFromHome(), Is.True);
            latch.Clear();
            To(() => time >= .8);
            var path = drive.Departure;
            To(() => path.AtDoor, gas);
            Assert.That(drive.Interact(), Is.True);
            To(() => path.AtVan, gas);
            Assert.That(drive.Interact(), Is.True);
            To(() => path.Phase != DeparturePhase.Boarding, gas);
            To(() => !path.WaitingForPedals);
            To(() => path.Phase == DeparturePhase.Street, gas);
            To(() => drive.Guide.WaitingForRelease, gas);
            To(() => !drive.Guide.WaitingForRelease);
            To(() => drive.State.checkpointId == "leg-1", gas);
            To(() => drive.State.checkpointId == "leg-2", gas);
            To(() => drive.Guide.Arrived, gas);
            var road = drive.State.Clone();
            Assert.That(drive.VisitGarden(), Is.True);
            latch.Clear();
            To(() => drive.OnStoreWalk);
            var garden = drive.Garden;
            To(() => garden.Z >= 31.4, gas);
            double wait = time + 1.3;
            To(() => time >= wait);
            Assert.That(drive.Interact(), Is.True);
            latch.Clear();
            To(() => garden.Time - garden.FoundAt >= 1.8);
            Assert.That(drive.Interact(), Is.True);
            latch.Clear();
            To(() => garden.AtVan);
            Assert.That(drive.Interact(), Is.True);
            latch.Clear();
            To(() => drive.ReadyForRoad);
            Assert.That(drive.ReturnToVan(), Is.True);
            Assert.That(drive.State.elapsedSeconds, Is.EqualTo(road.elapsedSeconds));
            Assert.That(memory.PieceWrites, Is.EqualTo(1));
            wait = time + 1.5;
            To(() => time >= wait);
            Assert.That(cuts, Is.EqualTo(3));
            Assert.That(recorded, Is.InRange(7201, 10799)); // Complete also records its final frame.
            Assert.That(drive.DroppedSeconds, Is.Zero);
            TestContext.WriteLine($"Recorded {recorded} of {frame} ticks before the end frame.");
        }

        [TestCase(1, false)]
        [TestCase(2, false)] // 30 Hz player capture, two simulation steps per frame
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
            RunTo(() => drive.Departure.SeatTime > 1.12, 2, gas, step);
            Assert.That(drive.CabinPowered, Is.False);
            RunTo(() => drive.Departure.Phase == DeparturePhase.Driveway, 4, gas, step);
            Assert.That(drive.State.speed, Is.Zero);
            drive.Advance(step * DriveSimulation.StepSeconds, default);
            Assert.That(drive.CabinPowered, Is.True);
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
            Assert.That(drive.LotDrive, Is.True);
            if (!reload) Assert.That(drive.LotConnected, Is.True);
            RunTo(() => drive.OnStoreWalk, 50, default, step);
            Assert.That(drive.LotDrive, Is.False);
            Assert.That(drive.CabinPowered, Is.False);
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
            Assert.That(drive.CabinPowered, Is.False);
            var board = drive.BoardSeconds;
            drive.Advance(.1, gas);
            Assert.That(drive.BoardSeconds, Is.EqualTo(board));
            drive.SetPaused(false);
            Assert.That(drive.Interact(), Is.False);
            RunTo(() => drive.LotDrive, 4, gas, step);
            if (!reload) Assert.That(drive.LotConnected, Is.True);
            Assert.That(drive.CabinPowered, Is.True);
            var laneStart = drive.LotPose;
            drive.SetPaused(true);
            drive.Advance(.1, gas);
            Assert.That(drive.LotPose, Is.EqualTo(laneStart));
            drive.SetPaused(false);
            RunTo(() => drive.ReadyForRoad, 50, gas, step);
            if (drive.LotConnected)
            {
                Assert.That(drive.LotPose.x, Is.EqualTo(parked.x));
                Assert.That(drive.LotPose.z, Is.EqualTo(parked.z));
                Assert.That(drive.LotPose.yaw, Is.EqualTo(parked.yaw));
            }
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
            RunTo(() => drive.OnStoreWalk, 50, default, step);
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
