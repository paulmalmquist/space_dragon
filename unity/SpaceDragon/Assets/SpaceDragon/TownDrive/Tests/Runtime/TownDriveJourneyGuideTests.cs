using System;
using System.IO;
using NUnit.Framework;
using SpaceDragon.TownDrive.UnityRuntime;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveJourneyGuideTests
    {
        private static readonly DriveInput Gas = new DriveInput { throttle = 1 };
        private TownDriveData data;
        private DriveSimulation sim;
        private DriveJourneyGuide guide;

        [SetUp] public void LoadTown()
        {
            var path = Path.Combine(Application.dataPath, "SpaceDragon", "TownDrive", "Data", "town-drive-v001.json");
            data = TownDriveJson.Parse(File.ReadAllText(path));
            sim = new DriveSimulation(new DriveRoute(data.route));
            guide = new DriveJourneyGuide(sim, data.config);
        }

        private DriveState Lane(double s, double speed)
        {
            var p = sim.Route.LanePoseAt(s);
            var state = sim.CreateState();
            state.x = p.x; state.z = p.z; state.yaw = p.yaw;
            state.routeS = p.s; state.speed = speed;
            state.velocityX = speed * Math.Sin(p.yaw);
            state.velocityZ = speed * Math.Cos(p.yaw);
            return state;
        }

        [Test] public void StoreGuidancePrecedesLantanaAndYieldsToManualDriving()
        {
            var jog = Lane(guide.ArrivalS - 100, 11);
            var cue = new DriveGuidance(sim.Route, jog, null, guide);
            Assert.That(cue.ToStore, Is.True);
            Assert.That(cue.Direction, Is.Empty);
            Assert.That(cue.Metres, Is.EqualTo(100).Within(.001));
            Assert.That(cue.Progress, Is.EqualTo(jog.routeS / guide.ArrivalS).Within(.001));
            Assert.That(new DriveGuidance(sim.Route, Lane(760, 10), null, guide).TurnId, Is.EqualTo("hypoluxo-jog"));
            var queue = new TownDriveSession(data, Lane(guide.ArrivalS - 18, 0));
            queue.SetJourneyGuide(true);
            Assert.That(queue.ByStore, Is.True);
            Assert.That(queue.CanVisit, Is.False, "A traffic stop is not the parking prompt.");
            queue.Guide.Enabled = false;
            Assert.That(queue.CanVisit, Is.True);
            guide.Enabled = false;
            var normal = new DriveGuidance(sim.Route, jog, null, guide);
            Assert.That(normal.ToStore, Is.False);
            Assert.That(normal.TurnId, Is.EqualTo("jog-lantana"));
        }

        [Test]
        public void TrafficAndStopCuesYieldToManualDrivingAndTheEndOfTheGuide()
        {
            var state = Lane(DriveDeparture.JoinS, 3.45);
            for (int i = 0; i < 120; i++) state = guide.Step(state, Gas, null, null);
            DriveGuidance Cue() => new DriveGuidance(sim.Route, state, null, guide);
            Assert.That(Cue().Guided, Is.True);
            Assert.That(Cue().HoldPrompt, Is.EqualTo("Stop sign"));
            guide.Enabled = false;
            Assert.That(Cue().Guided, Is.False);
            Assert.That(Cue().HoldPrompt, Is.Empty);
            guide.Enabled = true;
            state = guide.Step(state, default, null, null);
            Assert.That(Cue().HoldPrompt, Is.EqualTo("Stop sign"));
            var traffic = new DriveTraffic(sim.Route, 1);
            traffic.Vehicles[0].s = data.route.trafficBridge.toS - 4;
            state = guide.Step(state, Gas, traffic, null);
            Assert.That(Cue().HoldPrompt, Is.EqualTo("Wait for traffic"));
            traffic.Vehicles[0].s += 24;
            state = guide.Step(state, Gas, traffic, null);
            Assert.That(Cue().HoldPrompt, Is.Empty);
            state = Lane(guide.ArrivalS + 8, 0);
            Assert.That(Cue().Guided, Is.True);
            state = Lane(guide.ArrivalS + 8.1, 0);
            Assert.That(Cue().Guided || Cue().ToStore, Is.False);
            Assert.That(Cue().Progress, Is.EqualTo(state.routeS / sim.Route.Length).Within(.001));
        }

        [Test]
        public void RestoringGuidanceBesideAQueueKeepsReverseVisible()
        {
            var session = new TownDriveSession(data, Lane(760, 0));
            session.SetJourneyGuide(true);
            session.Guide.Enabled = false;
            for (int i = 0; i < 15; i++)
                session.Advance(DriveSimulation.StepSeconds, new DriveInput { brake = 1 });
            var lead = session.Traffic.Vehicles[0];
            lead.s = session.State.routeS + 7.5;
            lead.speed = 0;
            session.Guide.Enabled = true;
            for (int i = 0; i < 5; i++)
            {
                session.Advance(DriveSimulation.StepSeconds, default);
                var cue = new DriveGuidance(sim.Route, session.State, session.Traffic, session.Guide);
                Assert.That(cue.HoldPrompt, Is.EqualTo("Wait for traffic"));
                Assert.That(TownDriveHudLayout.Reversing(session.Presentation().speed), Is.True);
            }
            session.Guide.Enabled = false;
            session.Advance(DriveSimulation.StepSeconds, default);
            Assert.That(session.Guide.WaitingForTraffic, Is.False);
            Assert.That(TownDriveHudLayout.Reversing(session.Presentation().speed), Is.True);
            Assert.That(TownDriveHudLayout.Reversing(0), Is.False);
        }

        [Test] public void HeldPedalStopsAtStarpassAndPauseCannotReleaseIt()
        {
            var state = Lane(DriveDeparture.JoinS, 3.45);
            for (int tick = 0; tick < 120; tick++) state = guide.Step(state, Gas, null, null);
            Assert.That(guide.AtStop && guide.WaitingForRelease, Is.True);
            Assert.That(state.speed, Is.Zero);
            Assert.That(state.routeS, Is.EqualTo(data.route.turns[0].approachS).Within(.25));
            Assert.That(guide.Step(state, new DriveInput { paused = true }, null, null), Is.SameAs(state));
            Assert.That(guide.WaitingForRelease, Is.True);
            for (int tick = 0; tick < 6; tick++) state = guide.Step(state, default, null, null);
            Assert.That(guide.WaitingForRelease, Is.False);
            Assert.That(guide.AtStop, Is.True);
            Assert.That(state.speed, Is.Zero);
            // Through traffic crossing in front of the court has priority.
            var traffic = new DriveTraffic(sim.Route, 1);
            traffic.Vehicles[0].s = data.route.trafficBridge.toS - 4;
            state = guide.Step(state, Gas, traffic, null);
            Assert.That(guide.WaitingForTraffic, Is.True);
            Assert.That(state.speed, Is.Zero);
            traffic.Vehicles[0].s = data.route.trafficBridge.toS + 20;
            state = guide.Step(state, Gas, traffic, null);
            Assert.That(guide.AtStop || guide.WaitingForTraffic, Is.False);
            Assert.That(state.speed, Is.GreaterThan(0));
        }

        [Test] public void AutomaticRecoveryAtHomeRequiresAnotherStopBeforeMerging()
        {
            // The first checkpoint is after the court. Getting stuck before it
            // brings the van back to the driveway with the guide still active.
            var state = Lane(75, 0);
            var blocked = new[] { new DriveObstacle {
                x = state.x + 2 * Math.Sin(state.yaw), z = state.z + 2 * Math.Cos(state.yaw), radius = 1
            } };
            for (int i = 0; i < 180 && state.routeS > 5; ++i)
                state = guide.Step(state, Gas, null, blocked);
            Assert.That(state.routeS, Is.Zero, "A blocked van must return to its home checkpoint.");
            Assert.That(state.checkpointId, Is.EqualTo("home"));

            for (int i = 0; i < 300; ++i) state = guide.Step(state, Gas, null, null);
            Assert.That(state.routeS, Is.EqualTo(data.route.turns[0].approachS).Within(.25));
            Assert.That(guide.AtStop && guide.WaitingForRelease, Is.True);
            Assert.That(state.speed, Is.Zero);
            state = guide.Step(state, default, null, null);
            state = guide.Step(state, Gas, null, null);
            Assert.That(state.speed, Is.GreaterThan(0));
        }

        [Test] public void GuideOffIsIdenticalToNormalDrivingAndManualSteeringHasPriority()
        {
            var state = Lane(75, 6);
            state.assist = true;
            var left = new DriveInput { steer = -1, throttle = 1 };
            guide.Enabled = false;
            var ordinary = sim.Step(state, left, data.config);
            var actual = guide.Step(state, left, null, null);
            Assert.That(actual.x, Is.EqualTo(ordinary.x));
            Assert.That(actual.z, Is.EqualTo(ordinary.z));
            Assert.That(actual.yaw, Is.EqualTo(ordinary.yaw));
            guide.Enabled = true;
            var manual = guide.Step(state, left, null, null);
            Assert.That(guide.Steering, Is.EqualTo(-1));
            Assert.That(manual.yaw, Is.LessThan(state.yaw));
            Assert.That(manual.assist && state.assist, Is.True);
            double peak = manual.speed;
            for (int i = 0; i < 60; ++i) manual = guide.Step(manual, default, null, null);
            Assert.That(manual.speed, Is.LessThan(peak));
        }

        [Test] public void RedLightAndStoppedLeaderHoldTheVanUntilClear()
        {
            var traffic = new DriveTraffic(sim.Route, 0, 24);
            var light = traffic.Signals[0];
            Assert.That(DriveTraffic.Phase(light, traffic.ElapsedSeconds), Is.EqualTo("red"));
            var state = Lane(light.s - 26, 8);
            for (int i = 0; i < 300; ++i) state = guide.Step(state, Gas, traffic, null);
            Assert.That(guide.WaitingForTraffic, Is.True);
            Assert.That(state.speed, Is.Zero);
            Assert.That(state.routeS, Is.EqualTo(light.s - 12).Within(.35));
            var green = new DriveTraffic(sim.Route, 1);
            green.Vehicles[0].s = state.routeS + 7.7;
            green.Vehicles[0].speed = 0;
            state = guide.Step(state, Gas, green, null);
            Assert.That(guide.WaitingForTraffic, Is.True);
            Assert.That(state.speed, Is.Zero);
            green.Vehicles[0].s += 40;
            state = guide.Step(state, default, green, null);
            Assert.That(state.speed, Is.Zero);
            state = guide.Step(state, Gas, green, null);
            Assert.That(state.speed, Is.GreaterThan(0));
        }

        [Test] public void HoldingTheBrakeAtRestOnlyEngagesReverseInManualMode()
        {
            var state = Lane(84, 4);
            var brake = new DriveInput { brake = 1 };
            for (int i = 0; i < 120; i++) state = guide.Step(state, brake, null, null);
            Assert.That(state.speed, Is.Zero);
            guide.Enabled = false;
            state = guide.Step(state, brake, null, null);
            Assert.That(state.speed, Is.LessThan(0));
        }

        [Test] public void ReplayingTheWalkKeepsTheCompletedLapAndTheFirstStop()
        {
            var state = Lane(DriveDeparture.JoinS, 3.45);
            string[] earned = Array.ConvertAll(data.route.checkpoints, checkpoint => checkpoint.id);
            state.completed = true;
            state.visited = earned;
            for (int i = 0; i < 100; ++i) state = guide.Step(state, Gas, null, null);
            Assert.That(guide.AtStop, Is.True);
            Assert.That(state.completed, Is.True);
            Assert.That(state.visited, Is.EqualTo(earned));
            Assert.That(state.checkpointId, Is.EqualTo("home"));
        }

        [Test] public void JogCheckpointResumeAndStoreStopDoNotRequireRepeatingTheCourt()
        {
            var state = sim.CreateState();
            state.checkpointId = "leg-2";
            state.visited = new[] { "home", "leg-1", "leg-2" };
            state = sim.Reset(state);
            for (int i = 0; i < 10; i++) state = guide.Step(state, Gas, null, null);
            Assert.That(guide.AtStop, Is.False);
            Assert.That(state.speed, Is.GreaterThan(0));
            state = Lane(guide.ArrivalS - 60, 15);
            for (int i = 0; i < 600; i++) state = guide.Step(state, Gas, null, null);
            Assert.That(state.speed, Is.Zero);
            Assert.That(guide.Arrived, Is.True);
            Assert.That(state.routeS, Is.EqualTo(guide.ArrivalS).Within(.1));
            Assert.That(DriveGarden.CanEnter(sim.Route, state), Is.True);
        }
    }
}
