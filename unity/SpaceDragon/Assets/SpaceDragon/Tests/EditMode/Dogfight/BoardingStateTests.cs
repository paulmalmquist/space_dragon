using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>SD-164: deploy a family member from the dragon, dock onto an enemy, dismantle it and fly back on demand.</summary>
    public sealed class BoardingStateTests
    {
        internal const string Enemy = "fighter-1";

        /// <summary>One scripted encounter: the dragon cruises, an enemy flies alongside ahead of it.</summary>
        internal sealed class Run
        {
            public readonly FlightState Dragon = new FlightState();
            public readonly BoardingState Boarding;
            public readonly ChaseCameraState Chase = new ChaseCameraState { LeanEnabled = false };
            public readonly BoardingCameraState Camera = new BoardingCameraState();
            public Vector3 EnemyPosition, EnemyVelocity;
            public bool EnemyAlive = true, Boost;
            public float Time;
            public readonly List<BoardingPhase> Phases = new List<BoardingPhase>();

            public Run(BoardingTuning tuning = null)
            {
                Boarding = new BoardingState(tuning);
                Dragon.Tick(1 / 60f, new FlightInput(Vector2.zero));
                Chase.Tick(0, Dragon, true); Camera.Tick(0, Chase, Boarding, true);
                EnemyPosition = Dragon.Position + Dragon.Forward * 90 + Dragon.Rotation * Vector3.right * 25;
                EnemyVelocity = Dragon.Velocity + Dragon.Rotation * Vector3.right * 4;
                Phases.Add(Boarding.Phase);
            }

            public BoardingTarget Target => new BoardingTarget(Enemy, EnemyPosition, EnemyVelocity, Quaternion.LookRotation(EnemyVelocity), EnemyAlive);
            public bool Deploy() => Boarding.Deploy("luke", Enemy, BoardingDragon.From(Dragon));

            public void Step(float dt, BoardingInput input)
            {
                Dragon.Tick(dt, new FlightInput(Vector2.zero, boost: Boost));
                EnemyPosition += EnemyVelocity * dt;
                Boarding.Tick(dt, BoardingDragon.From(Dragon), Target, input);
                Chase.Tick(dt, Dragon); Camera.Tick(dt, Chase, Boarding);
                Time += dt;
                if (Phases[Phases.Count - 1] != Boarding.Phase) Phases.Add(Boarding.Phase);
            }

            /// <summary>Steps until the member is home or the clock runs out. Returns seconds taken.</summary>
            public float Until(Func<Run, bool> done, Func<int, float> frame, Func<Run, BoardingInput> input, float limit = 40)
            {
                float start = Time;
                for (int i = 0; !done(this) && Time - start < limit; i++) Step(frame(i), input(this));
                return Time - start;
            }
        }

        static BoardingInput Working(Run _) => new BoardingInput(Vector2.zero, work: true);
        static BoardingInput Idle(Run _) => new BoardingInput(Vector2.zero);
        static float At60(int _) => 1 / 60f;
        static bool Home(Run r) => r.Boarding.Phase == BoardingPhase.Aboard;

        [Test]
        public void AWholeRunGoesOutDocksDismantlesAndComesHome()
        {
            var run = new Run();
            Assert.That(run.Deploy(), Is.True);
            float seconds = run.Until(Home, At60, Working);
            Assert.That(run.Phases, Is.EqualTo(new[] { BoardingPhase.Aboard, BoardingPhase.Deploying, BoardingPhase.Flying, BoardingPhase.Docking,
                BoardingPhase.Dismantling, BoardingPhase.Returning, BoardingPhase.Boarding, BoardingPhase.Aboard }));
            Assert.That(run.Boarding.Dismantles, Is.EqualTo(1));
            Assert.That(run.Boarding.LastDismantledId, Is.EqualTo(Enemy));
            Assert.That(run.Boarding.Helped, Is.False);
            Assert.That(seconds, Is.LessThan(12f), "a run should take seconds, not minutes");
        }

        [TestCase(BoardingPhase.Flying)]
        [TestCase(BoardingPhase.Docking)]
        [TestCase(BoardingPhase.Dismantling)]
        public void RecallAnyTimeBringsTheMemberHomeAndKeepsTheWork(BoardingPhase when)
        {
            var run = new Run();
            run.Deploy();
            run.Until(r => r.Boarding.Phase == when, At60, Working);
            if (when == BoardingPhase.Dismantling) run.Until(r => r.Boarding.Progress >= .5f, At60, Working);
            float kept = run.Boarding.Progress;
            run.Step(1 / 60f, new BoardingInput(Vector2.zero, recall: true));
            Assert.That(run.Boarding.Phase, Is.EqualTo(BoardingPhase.Returning).Or.EqualTo(BoardingPhase.Boarding), "heading home");
            run.Until(Home, At60, Idle);
            Assert.That(Home(run), Is.True);
            Assert.That(run.Boarding.Dismantles, Is.EqualTo(0));
            Assert.That(run.Deploy(), Is.True, "can go straight back out");
            Assert.That(run.Boarding.Progress, Is.EqualTo(kept).Within(1e-5f), "nothing is lost on a recall");
        }

        [Test]
        public void ALostTargetSendsTheMemberHome()
        {
            var run = new Run();
            run.Deploy();
            run.Until(r => r.Boarding.Phase == BoardingPhase.Flying, At60, Idle);
            run.EnemyAlive = false;
            run.Step(1 / 60f, Idle(run));
            Assert.That(run.Boarding.Phase, Is.EqualTo(BoardingPhase.Returning).Or.EqualTo(BoardingPhase.Boarding), "heading home");
            run.Until(Home, At60, Idle);
            Assert.That(Home(run) && run.Boarding.Dismantles == 0, Is.True);
        }

        [Test]
        public void AnIdleMemberGetsHelpAndStillFinishes()
        {
            var run = new Run();
            run.Deploy();
            run.Until(Home, At60, Idle);
            Assert.That(run.Boarding.Dismantles, Is.EqualTo(1));
            Assert.That(run.Boarding.Helped, Is.True, "help is recorded, so it never counts as mastery");
        }

        [Test]
        public void TheMemberCatchesTheDragonEvenAtFullBoost()
        {
            var run = new Run();
            run.Deploy();
            run.Until(r => r.Boarding.Phase == BoardingPhase.Dismantling, At60, Working);
            run.Boost = true;
            run.Step(1 / 60f, new BoardingInput(Vector2.zero, recall: true));
            float back = run.Until(Home, At60, Idle);
            Assert.That(Home(run), Is.True);
            Assert.That(back, Is.LessThan(8f));
        }

        [Test]
        public void ALongRunComesHomeByItself()
        {
            var tuning = new BoardingTuning { MaxRunSeconds = 3, HelpSeconds = 100 };
            var run = new Run(tuning);
            run.Deploy();
            run.Until(Home, At60, Idle);
            Assert.That(Home(run) && run.Boarding.Dismantles == 0, Is.True);
            Assert.That(run.Time, Is.LessThan(12f));
        }

        [Test]
        public void SteeringBendsTheWayOverButAlwaysArrives()
        {
            var straight = new Run(); straight.Deploy();
            float plain = straight.Until(r => r.Boarding.Phase == BoardingPhase.Docking, At60, Idle);
            var bent = new Run(); bent.Deploy();
            float wide = bent.Until(r => r.Boarding.Phase == BoardingPhase.Docking, At60, _ => new BoardingInput(new Vector2(1, .5f)));
            Assert.That(bent.Boarding.Phase, Is.EqualTo(BoardingPhase.Docking));
            Assert.That(wide, Is.GreaterThanOrEqualTo(plain - .05f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(240)]
        public void PilotCanSteerDuringTheDropTurnAwayAndReleaseToIntercept(int hz)
        {
            var left = new Run(); left.Deploy();
            var right = new Run(); right.Deploy();
            var guided = new Run(); guided.Deploy();
            float dt = 1f / hz;
            for (int i = 1; i <= 2 * hz; i++)
            {
                left.Step(dt, BoardingInput.Piloted(Vector2.left, 0, false, false));
                right.Step(dt, BoardingInput.Piloted(Vector2.right, 0, false, false));
                guided.Step(dt, Idle(guided));
                if (i != hz / 2) continue;
                Assert.That(left.Boarding.Phase, Is.EqualTo(BoardingPhase.Deploying));
                Assert.That(left.Boarding.Position.x, Is.LessThan(-1f));
                Assert.That(right.Boarding.Position.x, Is.GreaterThan(1f));
                Assert.That(right.Boarding.Position.y, Is.LessThan(right.Dragon.Position.y));
            }
            Assert.That(right.Boarding.Phase, Is.EqualTo(BoardingPhase.Flying));
            Assert.That(right.Boarding.Velocity.z, Is.LessThan(0f), "the pilot can turn away from a moving target");
            Assert.That(left.Boarding.Position.x, Is.LessThan(-30f));
            Assert.That(right.Boarding.Position.x, Is.GreaterThan(30f));
            Assert.That(right.Dragon.Position, Is.EqualTo(guided.Dragon.Position));
            right.Until(Home, _ => dt, _ => BoardingInput.Piloted(Vector2.zero, 0, true, false));
            Assert.That(right.Boarding.Dismantles, Is.EqualTo(1));
            Assert.That(right.Boarding.Helped, Is.False);
            Assert.That(Home(right), Is.True);
            left.Step(dt, BoardingInput.Piloted(Vector2.left, 1, false, true));
            left.Until(Home, _ => dt, _ => BoardingInput.Piloted(Vector2.left, 1, true, false));
            Assert.That(Home(left), Is.True, "recall takes priority even with the stick held");
            Assert.That(left.Boarding.Dismantles, Is.Zero);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(240)]
        public void HoldingClimbFromTheHatchClearsTheDragonBeforeRising(int hz)
        {
            var run = new Run(); run.Deploy();
            for (int i = 1; i <= 2 * hz; i++)
            {
                run.Step(1f / hz, BoardingInput.Piloted(Vector2.up, 0, false, false));
                Vector3 offset = run.Boarding.Position - run.Dragon.Position;
                if (run.Boarding.Phase == BoardingPhase.Deploying)
                    Assert.That(offset.y, Is.LessThan(0f));
                else
                    Assert.That(offset.magnitude, Is.GreaterThan(6f), $"clear of the dragon at {i / (float)hz:F3}s");
            }
            Assert.That(run.Boarding.Position.y, Is.GreaterThan(run.Dragon.Position.y + 20f));
        }

        [Test]
        public void PilotedPitchAndThrottleControlTheMemberBeforeDocking()
        {
            Run Fly(Vector2 steer, float throttle)
            {
                var run = new Run();
                run.EnemyPosition += Vector3.forward * 300;
                run.Deploy();
                for (int i = 0; i < 90; i++) run.Step(1f / 60, BoardingInput.Piloted(steer, throttle, false, false));
                return run;
            }
            var up = Fly(Vector2.up, 0); var down = Fly(Vector2.down, 0);
            Assert.That(up.Boarding.Position.y, Is.GreaterThan(up.Dragon.Position.y + 10f));
            Assert.That(down.Boarding.Position.y, Is.LessThan(down.Dragon.Position.y - 10f));
            var fast = Fly(Vector2.zero, 1); var slow = Fly(Vector2.zero, -1);
            var neutral = Fly(Vector2.zero, 0);
            Assert.That(fast.Boarding.Velocity.z, Is.GreaterThan(neutral.Boarding.Velocity.z + 10f));
            Assert.That(slow.Boarding.Velocity.z, Is.LessThan(neutral.Boarding.Velocity.z - 30f));
        }

        [Test]
        public void NeutralPilotMatchesGuidedFlightThroughWorkAndReturn()
        {
            var guided = new Run(); guided.Deploy();
            var pilot = new Run(); pilot.Deploy();
            for (int i = 0; i < 1200 && guided.Boarding.Outside; i++)
            {
                float dt = i % 2 == 0 ? 1f / 40 : 1f / 160;
                guided.Step(dt, Working(guided));
                pilot.Step(dt, BoardingInput.Piloted(Vector2.zero, 0, true, false));
                Assert.That(pilot.Boarding.Phase, Is.EqualTo(guided.Boarding.Phase));
                Assert.That(pilot.Boarding.Position, Is.EqualTo(guided.Boarding.Position));
                Assert.That(pilot.Boarding.Velocity, Is.EqualTo(guided.Boarding.Velocity));
            }
            Assert.That(Home(pilot), Is.True);
            Assert.That(pilot.Boarding.Dismantles, Is.EqualTo(1));
        }

        [Test]
        public void OnlyOneMemberAtATimeAndOnlyFromAboard()
        {
            var run = new Run();
            Assert.That(run.Boarding.Recall(), Is.False);
            Assert.That(run.Boarding.Deploy("", Enemy, BoardingDragon.From(run.Dragon)), Is.False);
            Assert.That(run.Boarding.Deploy("luna", " ", BoardingDragon.From(run.Dragon)), Is.False);
            Assert.That(run.Deploy(), Is.True);
            Assert.That(run.Boarding.Deploy("luna", Enemy, BoardingDragon.From(run.Dragon)), Is.False);
            Assert.That(run.Boarding.Member, Is.EqualTo("luke"));
            Assert.That(run.Boarding.Runs, Is.EqualTo(1));
        }

        [Test]
        public void TheMemberLeavesAtTheDragonsOwnSpeed()
        {
            var run = new Run();
            run.Deploy();
            Assert.That((run.Boarding.Velocity - run.Dragon.Velocity).magnitude, Is.LessThan(1e-4f), "no jump out of the hatch");
            Assert.That((run.Boarding.Position - BoardingDragon.From(run.Dragon).Hatch(run.Boarding.Tuning)).magnitude, Is.LessThan(1e-4f));
        }

        [Test]
        public void BadFramesAndBadTuningAreRefused()
        {
            Assert.Throws<ArgumentException>(() => new BoardingState(new BoardingTuning { DismantleSeconds = 0 }));
            Assert.Throws<ArgumentException>(() => new BoardingState(new BoardingTuning { LatchDistance = 20 }));
            Assert.Throws<ArgumentException>(() => new BoardingState(new BoardingTuning { FlySpeed = float.NaN }));
            var run = new Run(); run.Deploy();
            Vector3 before = run.Boarding.Position;
            run.Boarding.Tick(float.NaN, BoardingDragon.From(run.Dragon), run.Target, Idle(run));
            run.Boarding.Tick(-1, BoardingDragon.From(run.Dragon), run.Target, Idle(run));
            Assert.That(run.Boarding.Position, Is.EqualTo(before));
        }

        [Test]
        public void BoardingIsAvailableAfterTheLenovoPlayerRun()
        {
            var tuning = ScriptableObject.CreateInstance<DogfightTuning>();
            Assert.That(tuning.EnableBoarding, Is.True);
            Assert.That(tuning.Boarding, Is.Not.Null);
        }
    }
}
