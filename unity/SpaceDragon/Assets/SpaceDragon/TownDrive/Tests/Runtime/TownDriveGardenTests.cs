using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SpaceDragon.TownDrive.UnityRuntime;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveGardenTests
    {
        private static void Walk(DriveGarden garden, int ticks, DriveInput input = default)
        {
            for (int i = 0; i < ticks; i++) garden.Step(input);
        }

        private static TownDriveData LoadRoute()
        {
            string file = Path.Combine(Application.dataPath, "SpaceDragon", "TownDrive", "Data", "town-drive-v001.json");
            return TownDriveJson.Parse(File.ReadAllText(file));
        }

        [Test] public void JogApproachAndFirstLantanaBlockRequireTheVanOnSiteAtRest()
        {
            var route = new DriveRoute(LoadRoute().route);
            var state = new DriveSimulation(route).CreateState();
            Assert.That(DriveGarden.Nearby(route, state), Is.False);
            state.routeS = 1329.83;
            Assert.That(DriveGarden.Nearby(route, state), Is.False, "Progress alone cannot teleport the van from home.");
            state.x = -648.616;
            state.z = 153.48;
            Assert.That(DriveGarden.CanEnter(route, state), Is.True);
            foreach (double speed in new[] { 3, -.151, .151, double.NaN })
            {
                state.speed = speed;
                Assert.That(DriveGarden.Nearby(route, state), Is.True);
                Assert.That(DriveGarden.CanEnter(route, state), Is.False);
            }
            state.speed = -.15;
            double turn = Array.Find(route.Data.checkpoints, p => p.id == "leg-3").s;
            foreach (double s in new[] { turn - 155.1, turn - 155, 1356.85, 1372, turn, turn + 95, turn + 95.1 })
            {
                var p = route.LanePoseAt(s);
                state.routeS = s;
                state.x = p.x;
                state.z = p.z;
                Assert.That(DriveGarden.CanEnter(route, state), Is.EqualTo(s >= turn - 155 && s <= turn + 95), $"s = {s}");
            }
            state.routeS = double.NaN;
            Assert.That(DriveGarden.Nearby(route, state), Is.False);
        }

        [Test] public void ForecourtRendersBetweenTicksWithoutChangingTheLaneOrItsClock()
        {
            var data = LoadRoute();
            var p = new DriveRoute(data.route).LanePoseAt(1356.85);
            var visit = new TownDriveSession(data, new DriveState {
                routeS = p.s, x = p.x, z = p.z, yaw = p.yaw, checkpointId = "leg-2"
            });
            Assert.That(visit.VisitGarden(), Is.True);
            const double tick = DriveSimulation.StepSeconds;
            for (int i = 0; i < 120; i++) visit.Advance(tick, default);
            var previous = visit.LotPose;
            visit.Advance(tick, default);
            double time = visit.ArrivalSeconds;
            var current = visit.LotPose;
            visit.Advance(tick * .5, default);
            var middle = visit.PresentLot(out _);
            Assert.That(visit.ArrivalSeconds, Is.EqualTo(time));
            Assert.That(visit.LotPose.x, Is.EqualTo(current.x));
            double Travel(DrivePose a, DrivePose b) => Math.Sqrt((a.x-b.x)*(a.x-b.x) + (a.z-b.z)*(a.z-b.z));
            Assert.That(Travel(previous, middle) / Travel(previous, current), Is.InRange(.45, .55));
            visit.SetPaused(true);
            Assert.That(Travel(visit.PresentLot(out _), current), Is.Zero);
        }

        [Test] public void InterruptedArrivalAndFindWithBlockedStorageKeepRoadAndTrafficFrozen()
        {
            var data = LoadRoute();
            var p = new DriveRoute(data.route).LanePoseAt(1356.85);
            var parked = new DriveState {
                routeS = p.s, x = p.x, z = p.z, yaw = p.yaw, elapsedSeconds = 123,
                checkpointId = "leg-2", visited = new[] { "home", "leg-1", "leg-2" }
            };
            var save = new DriveGardenSave(_ => null, (k, v) => throw new IOException(), () => { });
            var session = new TownDriveSession(data, parked, find: save);
            int checkpoints = 0;
            session.CheckpointChanged += _ => checkpoints++;
            void Advance(int ticks)
            {
                for (int i = 0; i < ticks; i++) session.Advance(DriveSimulation.StepSeconds, default);
            }
            Assert.That(session.VisitGarden(), Is.True);
            Assert.That(session.VisitGarden(), Is.False);
            Advance(90);
            Assert.That(session.Interact(), Is.False, "Cannot begin walking during parking.");
            Assert.That(session.Garden.Automatic, Is.False);
            double arrival = session.ArrivalSeconds;
            session.SetPaused(true);
            Advance(300);
            Assert.That(session.ArrivalSeconds, Is.EqualTo(arrival));
            session.SetPaused(false);
            for (int ticks=0; ticks<3000 && !session.OnStoreWalk; ticks++) Advance(1);
            Assert.That(session.OnStoreWalk, Is.True);
            session.Interact();
            Advance(360);
            double z = session.Garden.Z;
            session.SetPaused(true);
            session.SetPaused(false);
            Advance(60);
            Assert.That(session.Garden.Z, Is.EqualTo(z));
            session.Interact();
            Advance(1600);
            Assert.That(session.Garden.Close, Is.True);
            session.SetPaused(true);
            Assert.That(session.Interact(), Is.False);
            Assert.That(save.Found, Is.False);
            session.SetPaused(false);
            Assert.That(session.Interact(), Is.True);
            Assert.That(save.Found, Is.True);
            Assert.That(save.Saved, Is.False);
            Assert.That(session.ReturnToVan(), Is.True);
            Assert.That(session.Traffic.ElapsedSeconds, Is.EqualTo(parked.elapsedSeconds));
            Assert.That(session.State.elapsedSeconds, Is.EqualTo(parked.elapsedSeconds));
            Assert.That(session.State.visited, Is.EqualTo(parked.visited));
            Assert.That(session.State.x, Is.EqualTo(p.x));
            Assert.That(session.State.z, Is.EqualTo(p.z));
            Assert.That(session.State.yaw, Is.EqualTo(p.yaw));
            Assert.That(checkpoints, Is.Zero);
            Assert.That(session.VisitGarden(), Is.True);
            Assert.That(session.Garden.PreviouslyFound, Is.True);
        }

        [TestCase(-1)] [TestCase(0)] [TestCase(1)]
        public void EveryPathReachesTheLowShelfWithoutWalkingThroughItOrAutoCollecting(double side)
        {
            var visit = new DriveGarden();
            Assert.That(visit.Z, Is.EqualTo(-13));
            var forward = new DriveInput { throttle = 1, steer = side };
            Walk(visit, 2100, forward);
            Assert.That(visit.X, Is.EqualTo(side * DriveGarden.AisleHalfWidth));
            Assert.That(visit.Z, Is.LessThan(DriveGarden.FragmentZ));
            Assert.That(visit.Focus, Is.EqualTo(1));
            Assert.That(visit.Close, Is.True);
            Assert.That(visit.Collected, Is.False);
            Assert.That(visit.Walking, Is.False);
            double stride = visit.Stride;
            Walk(visit, 60, forward);
            Assert.That(visit.Stride, Is.EqualTo(stride), "No steps into a wall.");
            double foundAt = visit.Time;
            Assert.That(visit.Use(), Is.True);
            Assert.That(visit.Collected, Is.True);
            Assert.That(visit.Close, Is.False);
            Assert.That(visit.Signal, Is.Zero);
            Walk(visit, 350, forward);
            Assert.That(visit.Z, Is.EqualTo(DriveGarden.EndZ));
            Assert.That(visit.Use(), Is.False);
            Assert.That(visit.FoundAt, Is.EqualTo(foundAt), "Repeated use cannot restart pickup feedback.");
            Walk(visit, 1900, new DriveInput { brake = 1 });
            Assert.That(visit.Z, Is.EqualTo(DriveGarden.StartZ));
            Assert.That(visit.Collected, Is.True);
        }

        [Test] public void GuidedWalkPassesTheFlowersAndStopsForAnExplicitPickup()
        {
            var visit = new DriveGarden();
            Assert.That(visit.Use(), Is.False);
            Assert.That(visit.Automatic, Is.True);
            Walk(visit, 300);
            Assert.That(visit.Z, Is.LessThan(0));
            double parking = visit.Signal;
            Walk(visit, 300);
            Assert.That(visit.Z, Is.InRange(0d, 9d));
            Assert.That(visit.Signal, Is.GreaterThan(parking));
            double flowers = visit.Signal;
            Walk(visit, 400);
            Assert.That(visit.Z, Is.InRange(20d, 24d));
            Assert.That(visit.Signal, Is.GreaterThan(flowers));
            Assert.That(visit.Focus, Is.Zero);
            Walk(visit, 600);
            Assert.That(visit.Signal, Is.EqualTo(1));
            Assert.That(visit.Automatic, Is.False);
            Assert.That(visit.Walking, Is.False);
            Assert.That(visit.Collected, Is.False);
            Assert.That(visit.Stride, Is.EqualTo((visit.Z - DriveGarden.StartZ) / .76).Within(1e-8));
            Assert.That(visit.Use(), Is.True);
        }

        [Test] public void ManualOverridePauseAndCancelStopAssistanceWithoutQueuedMovement()
        {
            var visit = new DriveGarden();
            visit.Use();
            Walk(visit, 110);
            double z = visit.Z;
            visit.Step(new DriveInput { brake = 1 });
            Assert.That(visit.Automatic, Is.False);
            Assert.That(visit.Z, Is.LessThan(z));
            z = visit.Z;
            double time = visit.Time;
            visit.Use();
            Walk(visit, 210, new DriveInput { paused = true, throttle = 1 });
            Assert.That(visit.Automatic, Is.False);
            Assert.That(visit.Time, Is.EqualTo(time));
            Walk(visit, 30);
            Assert.That(visit.Z, Is.EqualTo(z));
            visit.Use();
            visit.Use();
            Walk(visit, 15);
            Assert.That(visit.Z, Is.EqualTo(z));
            visit.Step(new DriveInput { throttle = double.NaN, steer = double.NegativeInfinity });
            Assert.That(visit.Z, Is.EqualTo(z));
            Assert.That(visit.X, Is.Zero);
        }

        [Test] public void OnlyAnExplicitReturnAfterThePickupCelebrationTurnsInPlace()
        {
            var visit = new DriveGarden();
            Assert.That(visit.BeginReturn(), Is.False);
            visit.ToggleReturnAssist();
            Assert.That(visit.Automatic || visit.AtVan, Is.False);
            visit.Use();
            Walk(visit, 1600);
            Assert.That(visit.BeginReturn(), Is.False);
            Assert.That(visit.Use(), Is.True);
            double found = visit.FoundAt, z = visit.Z, stride = visit.Stride;
            Walk(visit, 59);
            Assert.That(visit.BeginReturn(), Is.False);
            Assert.That(visit.Hint, Is.EqualTo("Dragon piece recovered"));
            visit.Step(default);
            Assert.That(visit.CanBeginReturn, Is.True);
            Assert.That(visit.Hint, Is.EqualTo("Walk to van"));
            Assert.That(visit.Use(), Is.False, "Pickup must not start a return.");
            Assert.That(visit.Returning, Is.False);
            Assert.That(visit.BeginReturn(), Is.True);
            Assert.That(visit.Automatic, Is.True);
            Assert.That(visit.ReturnTurn, Is.Zero);
            Walk(visit, 15);
            Assert.That(visit.ReturnTurn, Is.InRange(.07, .08));
            Assert.That(visit.BeginReturn(), Is.False, "Cannot restart a turn.");
            Walk(visit, 30);
            Assert.That(visit.ReturnTurn, Is.EqualTo(.5).Within(1e-9));
            Walk(visit, 45);
            Assert.That(visit.ReturnTurn, Is.EqualTo(1));
            Assert.That(visit.Stride, Is.EqualTo(stride));
            Assert.That(visit.Z, Is.EqualTo(z));
            Assert.That(visit.Walking, Is.False);
            visit.Step(default);
            Assert.That(visit.Z, Is.LessThan(z));
            Assert.That(visit.Use(), Is.False);
            Assert.That(visit.FoundAt, Is.EqualTo(found));
        }

        [TestCase(-1)] [TestCase(1)]
        public void GuidedReturnFromEitherEdgeWalksToTheExactDoorApproach(double side)
        {
            var visit = new DriveGarden();
            var alongEdge = new DriveInput { throttle = 1, steer = side };
            Walk(visit, 2100, alongEdge);
            Assert.That(visit.Use(), Is.True);
            Walk(visit, 350, alongEdge);
            Assert.That(visit.Z, Is.EqualTo(DriveGarden.EndZ));
            Assert.That(visit.BeginReturn(), Is.True);
            double longestStep = 0, walked = 0, stride = visit.Stride;
            for (int i = 0; i < 1800 && !visit.AtVan; i++)
            {
                double x = visit.X, z = visit.Z;
                visit.Step(default);
                double dx = visit.X - x, dz = visit.Z - z;
                double distance = Math.Sqrt(dx * dx + dz * dz);
                walked += distance;
                longestStep = Math.Max(longestStep, distance);
            }
            Assert.That(longestStep, Is.LessThanOrEqualTo(2.04 * DriveSimulation.StepSeconds + 1e-9));
            Assert.That(visit.Stride - stride, Is.EqualTo(walked / .76).Within(1e-8));
            Assert.That(visit.AtVan, Is.True);
            var parked = new DriveParking(DriveParking.Duration);
            Assert.That(visit.X, Is.EqualTo(parked.EyeX));
            Assert.That(visit.Z, Is.EqualTo(parked.EyeZ));
            Assert.That(visit.Hint, Is.EqualTo("Get in van"));
            visit.ToggleReturnAssist();
            Assert.That(visit.Automatic || visit.Walking, Is.False);
            Assert.That(visit.Use() || visit.Close, Is.False);
            Assert.That(visit.Signal, Is.Zero);
        }

        [Test] public void PauseAndManualOverrideKeepTheReturnHeadingAndReverseBothAxes()
        {
            var visit = new DriveGarden();
            visit.Use();
            Walk(visit, 1600);
            Assert.That(visit.Use(), Is.True);
            Walk(visit, 60);
            Assert.That(visit.BeginReturn(), Is.True);
            Walk(visit, 30);
            double turn = visit.ReturnTurn, z = visit.Z;
            Walk(visit, 100, new DriveInput { paused = true, throttle = 1 });
            Assert.That(visit.ReturnTurn, Is.EqualTo(turn));
            Assert.That(visit.Returning, Is.True);
            Assert.That(visit.Automatic, Is.False);
            Walk(visit, 120);
            Assert.That(visit.Z, Is.EqualTo(z), "No queued steps after pause.");
            Assert.That(visit.ReturnTurn, Is.EqualTo(1));
            visit.ToggleReturnAssist();
            Walk(visit, 120);
            Assert.That(visit.Z, Is.LessThan(z));
            z = visit.Z;
            visit.Step(new DriveInput { steer = 1 });
            Assert.That(visit.Automatic, Is.False);
            Assert.That(visit.X, Is.LessThan(0));
            Walk(visit, 2, new DriveInput { steer = -1 });
            Assert.That(visit.X, Is.GreaterThan(0));
            Assert.That(visit.Z, Is.EqualTo(z));
            visit.Step(new DriveInput { brake = 1 });
            Assert.That(visit.Z, Is.GreaterThan(z));
            visit.ToggleReturnAssist();
            visit.ToggleReturnAssist();
            Assert.That(visit.Automatic || visit.Walking, Is.False);
            Walk(visit, 2100, new DriveInput { throttle = 1, steer = 1 });
            Assert.That(visit.AtVan, Is.True);
            Assert.That(visit.Walking, Is.False);
        }

        [Test] public void BackingToTheParkingLineBeforeTurningCanStillReachTheDoor()
        {
            var visit = new DriveGarden(previouslyFound: true);
            visit.Use();
            Walk(visit, 1600);
            Assert.That(visit.Use(), Is.True);
            Walk(visit, 2100, new DriveInput { brake = 1, steer = -1 });
            Assert.That(visit.Z, Is.EqualTo(DriveGarden.StartZ));
            Assert.That(visit.X, Is.EqualTo(-DriveGarden.AisleHalfWidth));
            Assert.That(visit.AtVan, Is.False);
            Assert.That(visit.BeginReturn(), Is.True);
            double stride = visit.Stride;
            Walk(visit, 91);
            Assert.That(visit.X, Is.InRange(-1.33, -1.32));
            Assert.That(visit.AtVan, Is.False);
            Walk(visit, 45);
            Assert.That(visit.AtVan, Is.True);
            Assert.That(visit.Stride - stride, Is.EqualTo(DriveGarden.AisleHalfWidth / .76).Within(1e-8));
            Assert.That(visit.Collected, Is.True);
            Assert.That(visit.Use(), Is.False);
        }

        [Test] public void ReloadAndReplayKeepExactlyOneFindWithNoCampaignOrRoadWrites()
        {
            var store = new Dictionary<string, string>();
            int writes = 0, flushes = 0;
            DriveGardenSave Open() => new DriveGardenSave(
                key => store.TryGetValue(key, out string v) ? v : null,
                (key, value) => { store[key] = value; writes++; },
                () => flushes++);
            var save = Open();
            var concurrent = Open();
            Assert.That(save.Found, Is.False);
            var first = new DriveGarden(save.Found);
            first.Use();
            Walk(first, 1600);
            Assert.That(first.Use(), Is.True);
            Assert.That(save.Record(), Is.True);
            Assert.That(save.Record(), Is.True);
            Assert.That(concurrent.Record(), Is.True);
            var reloaded = Open();
            Assert.That(reloaded.Saved, Is.True);
            var replay = new DriveGarden(reloaded.Found);
            Assert.That(replay.PreviouslyFound, Is.True);
            Assert.That(replay.Collected, Is.False);
            Walk(replay, 1600, new DriveInput { throttle = 1 });
            Assert.That(replay.Use(), Is.True);
            Assert.That(reloaded.Record(), Is.True);
            Assert.That(writes, Is.EqualTo(1));
            Assert.That(flushes, Is.EqualTo(1));
            Assert.That(store.Keys, Is.EquivalentTo(new[] { "space-dragon.unity.drive.garden.v1" }));
        }

        [TestCase("future format")] [TestCase("")]
        public void UnknownDataIsPreservedAndTheFindStaysInMemory(string existing)
        {
            bool wrote = false;
            var save = new DriveGardenSave(_ => existing, (key, value) => wrote = true, () => { });
            Assert.That(save.Found, Is.False);
            Assert.That(save.Record(), Is.False);
            Assert.That(save.Found, Is.True);
            Assert.That(save.Saved, Is.False);
            Assert.That(wrote, Is.False);
        }

        [TestCase("read")] [TestCase("write")] [TestCase("flush")] [TestCase("dropped")]
        public void PendingPickupSurvivesAnInterruptionWithoutAnotherAward(string fault)
        {
            string memory = null, disk = null;
            int accepted = 0, flushes = 0;
            string touched = null;
            var journal = new DriveGardenSave(
                _ => fault == "read" ? throw new IOException() : memory,
                (key, value) =>
                {
                    touched = key;
                    if (fault == "write") throw new IOException();
                    if (fault == "dropped") return;
                    memory = value;
                    accepted++;
                },
                () =>
                {
                    if (fault == "flush") throw new IOException();
                    disk = memory;
                    flushes++;
                });
            Assert.That(journal.RetryPending(), Is.False);
            Assert.That(journal.Record(), Is.False);
            Assert.That(journal.Found, Is.True);
            Assert.That(journal.Saved, Is.False);
            Assert.That(disk, Is.Null);
            fault = null;
            Assert.That(journal.RetryPending(), Is.True);
            int confirmed = flushes;
            Assert.That(journal.Record(), Is.True);
            Assert.That(journal.RetryPending(), Is.False);
            Assert.That(touched, Is.EqualTo(DriveGardenSave.Key));
            Assert.That(accepted, Is.EqualTo(1));
            Assert.That(flushes, Is.EqualTo(confirmed));
            Assert.That(new DriveGardenSave(_ => disk, null, null).Saved, Is.True);
        }

        [TestCase("")]
        [TestCase("future format")]
        public void AReplacedMarkerStopsThePendingPickup(string replacement)
        {
            string current = null;
            int attempts = 0;
            var journal = new DriveGardenSave(_ => current, (key, value) => attempts++, () => { });
            Assert.That(journal.Record(), Is.False);
            current = replacement;
            Assert.That(journal.RetryPending(), Is.False);
            current = null;
            Assert.That(journal.RetryPending(), Is.False);
            Assert.That(attempts, Is.EqualTo(1));
            Assert.That(journal.Found, Is.True);
            Assert.That(journal.Saved, Is.False);
        }

        [TestCase("read")] [TestCase("write")] [TestCase("flush")] [TestCase("dropped")]
        public void StorageFailuresNeverClaimDurabilityOrBlockRecovery(string failure)
        {
            int attempts = 0;
            string memory = null;
            var save = new DriveGardenSave(
                _ => failure == "read" ? throw new IOException() : memory,
                (key, value) =>
                {
                    attempts++;
                    if (failure == "write") throw new IOException();
                    if (failure != "dropped") memory = value;
                },
                () => { if (failure == "flush") throw new IOException(); });
            Assert.That(save.Record(), Is.False);
            Assert.That(save.Record(), Is.False);
            Assert.That(save.Found, Is.True);
            Assert.That(save.Saved, Is.False);
            Assert.That(attempts, Is.EqualTo(failure == "read" ? 0 : 1));
        }
    }
}
