using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class BoardingTransferTests
    {
        static BoardingStateTests.Run Bay(float height = 1.14f)
        {
            var run = new BoardingStateTests.Run(new BoardingTuning { HatchOffset = BoardingState.ChestPort });
            run.Boarding.UseHatch = true;
            run.Boarding.FitSuit(height);
            run.Deploy();
            return run;
        }

        [TestCase(30, .73f)]
        [TestCase(60, 1.14f)]
        [TestCase(144, 1.64f)]
        [TestCase(240, 1.85f)]
        public void OpenBeforeReleaseAndCatchBeforeSealing(int rate, float height)
        {
            var run = Bay(height);
            var b = run.Boarding;
            bool lowered = false, away = false, caught = false, hidden = false;
            int first = 0;
            for (int i = 0; i < rate * 18 && b.Outside; i++)
            {
                run.Step(1f / rate, new BoardingInput(Vector2.zero, work: true));
                if (b.Visible && b.InBay) Assert.That(b.Door, Is.GreaterThan(.93f));
                if (b.InBay && b.Visible && b.Extension > .9f && !b.Captured) lowered = true;
                if (b.Phase == BoardingPhase.Flying && b.Door == 0) away = true;
                if (b.Captured)
                {
                    Assert.That(b.FollowMember, Is.True, "keep the dragon coasting through the lift");
                    if (!caught) { first = i; Assert.That(b.Door, Is.GreaterThan(.99f)); }
                    if (b.Visible && b.Cradle == 1) caught = true;
                    if (caught && !b.Visible && b.Door < .5f) hidden = true;
                }
            }
            Assert.That(lowered && away && caught && hidden && first > 0, Is.True);
            Assert.That(b.Phase, Is.EqualTo(BoardingPhase.Aboard));
            Assert.That(b.Door + b.Cradle + b.Extension, Is.EqualTo(0));
            Assert.That(b.Velocity, Is.EqualTo(run.Dragon.Velocity));
            Assert.That(b.Dismantles, Is.EqualTo(1));
        }

        [TestCase(30, .73f)]
        [TestCase(60, 1.10f)]
        [TestCase(144, 1.53f)]
        [TestCase(240, 1.77f)]
        public void ProneSeatTracksTheSpineDuringTurnsAndSettlesAtThePort(int rate, float height)
        {
            var run = Bay(height);
            var b = run.Boarding;
            var camera = new BoardingCameraState { CloseFollow = true, CloseDistance = BoardingCameraState.FlightSeat(height) };
            Assert.That(camera.CloseDistance, Is.LessThan(Mathf.Clamp(height * 3.1f, 2.25f, 3.5f)));
            int behind = 0;
            float afterSeal = 0;
            float launchPeak = 0, catchPeak = 0;
            BoardingPhase lastPhase = BoardingPhase.Deploying;
            Quaternion lastAngle = run.Chase.Rotation;
            float dt = 1f / rate;
            for (int i = 0; i < rate * 14; i++)
            {
                bool free = !b.InBay && run.Time < 3.1f;
                var input = BoardingInput.Piloted(free ? new Vector2(.34f, .08f) : Vector2.zero,
                    free ? 1 : 0, false, run.Time >= 3.1f);
                run.Step(dt, input);
                var focus = b.Outside ? b.Position : BoardingDragon.From(run.Dragon).Hatch(b.Tuning);
                Vector3? seat = b.ShowTransfer
                    ? run.Dragon.Rotation * BoardingState.TransferSeat(height)
                    : (Vector3?)null;
                camera.Tick(dt, run.Chase, b, memberFocus: focus, workSeat: seat);
                if (b.Phase == BoardingPhase.Aboard && (afterSeal += dt) >= 1.5f)
                    Assert.That(camera.Weight, Is.LessThan(.01f), "chase restored before the next roll");
                var offset = focus - camera.Position;
                var angle = camera.Rotation * Quaternion.Inverse(lastAngle);
                float omega = 2 * Mathf.Atan2(new Vector3(angle.x, angle.y, angle.z).magnitude, Mathf.Abs(angle.w)) * Mathf.Rad2Deg / dt;
                if (b.Phase == BoardingPhase.Deploying) launchPeak = Mathf.Max(launchPeak, omega);
                if (lastPhase == BoardingPhase.Boarding || b.Phase == BoardingPhase.Aboard) catchPeak = Mathf.Max(catchPeak, omega);
                lastPhase = b.Phase;
                lastAngle = camera.Rotation;
                if (b.Visible)
                {
                    var v = Quaternion.Inverse(camera.Rotation) * offset;
                    Assert.That(v.z, Is.GreaterThan(.5f));
                    Assert.That(Mathf.Abs(v.y / v.z), Is.LessThan(.55f), "vertical frame at " + run.Time);
                    Assert.That(Mathf.Abs(v.x / v.z), Is.LessThan(.94f), "horizontal frame at " + run.Time);
                }
                if (b.Phase != BoardingPhase.Flying || b.PhaseTime < .45f) continue;
                behind++;
                Assert.That(Vector3.Dot(offset.normalized, b.Facing), Is.GreaterThan(.62f));
                Assert.That(offset.magnitude, Is.EqualTo(camera.CloseDistance).Within(.08f));
            }
            TestContext.WriteLine($"Bay at {rate} Hz. Peak turn during launch {launchPeak:F1}, during capture {catchPeak:F1} degrees/s");
            Assert.That(launchPeak, Is.LessThan(130), "no camera whip through the bay");
            Assert.That(catchPeak, Is.LessThan(110), "no snap while retracting");
            Assert.That(behind, Is.GreaterThan(10));
            Assert.That(b.Phase, Is.EqualTo(BoardingPhase.Aboard));
            Assert.That(Vector3.Distance(camera.Position, run.Chase.Position), Is.LessThan(.01f));
        }

        [TestCase(30, .73f)]
        [TestCase(60, 1.10f)]
        [TestCase(144, 1.53f)]
        [TestCase(240, 1.77f)]
        [TestCase(0, 1.10f)]
        public void HatchCameraKeepsTheOpenPortInTheFrame(int rate, float height)
        {
            var run = Bay(height);
            var b = run.Boarding;
            var camera = new BoardingCameraState { CloseFollow = true, CloseDistance = BoardingCameraState.FlightSeat(height) };
            var before = new BoardingCameraState { CloseFollow = true, CloseDistance = camera.CloseDistance };
            int watched = 0, visibleBefore = 0, visibleAfter = 0, missedSuit = 0;
            float peak = 0, launchPeak = 0;
            var prior = run.Chase.Rotation;
            for (int i = 0; run.Time < 14; i++)
            {
                float dt = rate == 0 ? (i % 2 == 0 ? 1 / 40f : 1 / 160f) : 1f / rate;
                bool away = !b.InBay && run.Time < 3.1f;
                run.Step(dt, BoardingInput.Piloted(away ? new Vector2(.34f, .08f) : Vector2.zero,
                    away ? 1 : 0, false, run.Time >= 3.1f));
                var dragon = BoardingDragon.From(run.Dragon);
                var hatch = dragon.Hatch(b.Tuning);
                var focus = b.Outside ? b.Position : hatch;
                Vector3? transfer = b.ShowTransfer ? dragon.Rotation * BoardingState.TransferSeat(height) : (Vector3?)null;
                before.Tick(dt, run.Chase, b, memberFocus: focus, workSeat: transfer);
                camera.Tick(dt, run.Chase, b, memberFocus: focus, workSeat: transfer, hatchDestination: hatch);

                Assert.That(camera.Position, Is.EqualTo(before.Position), "bay aim does not move the flight seat");
                Assert.That(camera.FieldOfView, Is.EqualTo(before.FieldOfView));
                var q = camera.Rotation * Quaternion.Inverse(prior);
                float speed = 2 * Mathf.Atan2(new Vector3(q.x, q.y, q.z).magnitude, Mathf.Abs(q.w)) * Mathf.Rad2Deg / dt;
                if (b.Phase == BoardingPhase.Deploying) launchPeak = Mathf.Max(launchPeak, speed);
                if (b.Captured || b.Phase == BoardingPhase.Aboard) peak = Mathf.Max(peak, speed);
                prior = camera.Rotation;
                if (b.Visible && !InTransferFrame(camera, focus)) missedSuit++;
                if (!b.Visible || !b.ShowTransfer || b.Door <= .93f) continue;
                // Count from below the threshold, with the open hatch close enough to share the frame.
                var suitLocal = Quaternion.Inverse(dragon.Rotation) * (focus - hatch);
                if (suitLocal.y > -.15f || suitLocal.magnitude > 3.5f) continue;
                watched++;
                if (OpeningInFrame(before, hatch, dragon.Rotation)) visibleBefore++;
                if (OpeningInFrame(camera, hatch, dragon.Rotation)) visibleAfter++;
            }
            TestContext.WriteLine($"{rate} Hz, rim {visibleBefore} → {visibleAfter}/{watched}; suit misses {missedSuit}; peak departure {launchPeak:F1}, capture {peak:F1}°/s");
            Assert.That(watched, Is.GreaterThan(0));
            Assert.That(visibleAfter, Is.GreaterThan(visibleBefore), "the older single-subject shot clips the aperture");
            Assert.That(visibleAfter, Is.GreaterThanOrEqualTo(watched * .95f));
            Assert.That(missedSuit, Is.Zero, "the new shot keeps the suit pivot inside the safe frame");
            Assert.That(launchPeak, Is.LessThan(130), "no whip on departure");
            Assert.That(peak, Is.LessThan(110), "no whip on capture");
            Assert.That(b.Phase, Is.EqualTo(BoardingPhase.Aboard));
            Assert.That(Quaternion.Angle(camera.Rotation, run.Chase.Rotation), Is.LessThan(.1f));
        }

        [Test]
        public void HatchCameraLeavesReducedMotionOnItsExistingPath()
        {
            const float dt = 1 / 60f;
            var run = Bay();
            var b = run.Boarding;
            var camera = new BoardingCameraState { CloseFollow = true };
            var before = new BoardingCameraState { CloseFollow = true };
            bool checkedOpenPort = false;
            for (int i = 0; i < 14 * 60; i++)
            {
                bool recall = i >= 20; // Reverse the cradle before the flyer leaves.
                run.Step(dt, new BoardingInput(Vector2.zero, recall: recall));
                var dragon = BoardingDragon.From(run.Dragon);
                var hatch = dragon.Hatch(b.Tuning);
                var focus = b.Outside ? b.Position : hatch;
                Vector3? seat = b.ShowTransfer ? dragon.Rotation * BoardingState.TransferSeat(1.14f) : (Vector3?)null;
                before.Tick(dt, run.Chase, b, reducedMotion: true, memberFocus: focus, workSeat: seat);
                camera.Tick(dt, run.Chase, b, reducedMotion: true, memberFocus: focus, workSeat: seat, hatchDestination: hatch);
                Assert.That(camera.Position, Is.EqualTo(before.Position));
                Assert.That(camera.Rotation, Is.EqualTo(before.Rotation));
                Assert.That(camera.FieldOfView, Is.EqualTo(before.FieldOfView));
                checkedOpenPort |= b.Visible && b.ShowTransfer;
            }
            Assert.That(checkedOpenPort, Is.True);
            Assert.That(b.Phase, Is.EqualTo(BoardingPhase.Aboard));
        }

        // The vertices of the inside edge of the authored octagonal sill.
        static readonly Vector3[] SillPoints =
        {
            new Vector3(-.58f, -.042f, -.58f), new Vector3(-.58f, -.042f, .58f),
            new Vector3(.58f, -.042f, -.58f), new Vector3(.58f, -.042f, .58f),
            new Vector3(-.43f, -.042f, -.73f), new Vector3(-.43f, -.042f, .73f),
            new Vector3(.43f, -.042f, -.73f), new Vector3(.43f, -.042f, .73f)
        };

        static bool OpeningInFrame(BoardingCameraState camera, Vector3 hatch, Quaternion rotation)
        {
            if ((Quaternion.Inverse(rotation) * (camera.Position - hatch)).y >= -.042f) return false;
            foreach (Vector3 point in SillPoints)
                if (!InTransferFrame(camera, hatch + rotation * point)) return false;
            return true;
        }

        static bool InTransferFrame(BoardingCameraState camera, Vector3 point)
        {
            Vector3 view = Quaternion.Inverse(camera.Rotation) * (point - camera.Position);
            float halfHeight = Mathf.Tan(camera.FieldOfView * Mathf.Deg2Rad * .5f);
            return view.z > 0 && Mathf.Abs(view.y) <= halfHeight * view.z * .9f &&
                Mathf.Abs(view.x) <= halfHeight * view.z * 4 / 3 * .9f;
        }

        [Test]
        public void DragonBleedsSpeedOnThePlateRunWithoutLosingThePilotsThrottle()
        {
            var carrier = new FlightState();
            for (int i = 0; i < 150; i++) carrier.Tick(1 / 60f, new FlightInput(Vector2.zero, 1));
            float command = carrier.CruiseSpeed;
            var b = new BoardingState { UseHatch = true };
            Assert.That(b.PickupLimit(carrier), Is.EqualTo(1));
            b.Deploy("luke", LargeCraftState.BoardingId("heart"), BoardingDragon.From(carrier));
            for (int i = 0; i < 90; i++)
                carrier.Tick(1 / 60f, default, speedMultiplier: b.PickupLimit(carrier));
            Assert.That(carrier.Speed, Is.EqualTo(carrier.Tuning.CruiseSpeed).Within(.01f));
            Assert.That(carrier.CruiseSpeed, Is.EqualTo(command));
            b.Recall();
            b.Tick(1 / 60f, BoardingDragon.From(carrier), null, default);
            Assert.That(b.PickupLimit(carrier), Is.EqualTo(1));
            b.Deploy("luke", "racer", BoardingDragon.From(carrier));
            Assert.That(b.PickupLimit(carrier), Is.EqualTo(1));
        }

        [Test]
        public void TakeUpSlackThenPullAndReleaseOnlyAsWorkAdvances()
        {
            var run = Bay();
            var b = run.Boarding;
            Assert.That(BoardingState.LineStroke(.2f), Is.Zero);
            Assert.That(BoardingState.LineStroke(.7f), Is.InRange(.2f, .3f));
            Assert.That(BoardingState.LineStroke(.93f), Is.EqualTo(1));
            Assert.That(BoardingState.LineStroke(1), Is.Zero);
            run.Until(r => b.Progress >= .83f, _ => 1 / 60f, _ => new BoardingInput(Vector2.zero, work: true), 12);
            float pull = BoardingState.LineStroke(b.Progress);
            Assert.That(pull, Is.InRange(.5f, .9f));
            for (int i = 0; i < 36; i++) run.Step(1 / 60f, default);
            Assert.That(BoardingState.LineStroke(b.Progress), Is.EqualTo(pull));
            Assert.That(b.Dismantles, Is.Zero);
            run.Step(1 / 60f, new BoardingInput(Vector2.zero, recall: true));
            Assert.That(b.Phase, Is.EqualTo(BoardingPhase.Returning));
            Assert.That(b.Dismantles, Is.Zero);
        }

        [Test]
        public void AHighRecallInterceptsBelowTheBellyBeforeTheLift()
        {
            foreach (float hz in new[] { 30f, 60f, 144f, 240f })
            foreach (float side in new[] { -.5f, 0f, .5f })
            {
                var run = Bay();
                var b = run.Boarding;
                run.EnemyPosition += run.Dragon.Forward * 300;
                float dt = 1 / hz;
                while (run.Time < 2.4f)
                    run.Step(dt, BoardingInput.Piloted(new Vector2(side, 1), 1, false, false));
                Assert.That(b.Position.y, Is.GreaterThan(run.Dragon.Position.y + 20));
                run.EnemyAlive = false;
                run.Boost = true;
                bool received = false;
                for (int i = 0; b.Outside && i < 15 * hz; i++)
                {
                    run.Step(dt, default);
                    if (!b.Outside) break;
                    var local = Quaternion.Inverse(run.Dragon.Rotation) * (b.Position - run.Dragon.Position);
                    // Passing high above a boosting dragon is safe. The
                    // approach must stay outside the volume occupied by its body.
                    if (!b.Captured && local.y < 3 && Mathf.Abs(local.x) < 2 && Mathf.Abs(local.z) < 3)
                        Assert.That(local.y, Is.LessThan(-1.5f), $"clear the body at {hz} Hz, yaw {side}");
                    received |= b.Captured;
                }
                Assert.That(received, Is.True);
                Assert.That(b.Phase, Is.EqualTo(BoardingPhase.Aboard));
                Assert.That(b.Dismantles, Is.Zero);
            }
        }

        [TestCase(0)]
        [TestCase(14)]
        [TestCase(35)]
        [TestCase(51)]
        [TestCase(96)]
        public void RecallReversesTheCradleOrCatchesTheSuitWithoutStrandingIt(int when)
        {
            var run = Bay();
            var b = run.Boarding;
            for (int i = 0; i < 720 && b.Outside; i++)
            {
                run.Boost = i >= when;
                run.Step(i % 2 == 0 ? .012f : .022f, new BoardingInput(Vector2.zero, recall: i == when));
                Assert.That(b.Door, Is.InRange(0f, 1f));
            }
            Assert.That(b.Outside, Is.False);
            Assert.That(b.Dismantles, Is.Zero);
            Assert.That(b.Door, Is.Zero);
            Assert.That(run.Deploy(), Is.True);
            Assert.That(b.Visible || b.Captured || b.Tethered, Is.False);
        }
    }
}
