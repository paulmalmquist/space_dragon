using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>
    /// SD-182, Paul on December 28: "This can also be used on particularly agile smaller crafts and you can lock on and sort
    /// of pull towards them as a flyer, then board and destroy in one sabotage." A racer that jinks hard; the member who is
    /// pulled on a tether reaches it sooner and every time, lands gently, and takes it apart in one sabotage.
    /// </summary>
    public sealed class AgileCraftPullTests
    {
        static readonly float[] Rates = { 30, 60, 144, 240 };
        static float Uneven(int i) => i % 2 == 0 ? 1 / 40f : 1 / 160f;
        const string Racer = "racer-1";

        sealed class Trip
        {
            public readonly FlightState Dragon = new FlightState();
            public readonly BoardingState Boarding = new BoardingState();
            public Vector3 Position, Velocity;
            public float Time, DockedAt = -1, LandingSpeed = -1, Peak, PullStep, FirstTether = -1, TetherDistance = -1;
            public int Dismantles => Boarding.Dismantles;
            readonly bool pull; readonly float phase, jink;
            Vector3 last; bool have;

            /// <summary>A racer off to one side at <paramref name="bearing"/> degrees, flying faster than the dragon and jinking.</summary>
            public Trip(bool pull, float bearing, float phase = 0, float jink = 90, string member = "luna", bool useHatch = false)
            {
                this.pull = pull; this.phase = phase; this.jink = jink;
                Boarding.UseHatch = useHatch;
                if (useHatch) Boarding.Tuning.HatchOffset = BoardingState.ChestPort;
                Dragon.Tick(1 / 60f, new FlightInput(Vector2.zero));
                Position = Dragon.Position + Quaternion.Euler(0, bearing, 0) * Dragon.Forward * 130 + Vector3.up * 8;
                Velocity = Dragon.Velocity * 1.35f;
                Assert.That(Boarding.Deploy(member, Racer, BoardingDragon.From(Dragon), SabotageStyle.For(member).WorkScale), Is.True);
            }

            BoardingTarget Target
            {
                get
                {
                    var target = new BoardingTarget(Racer, Position, Velocity, Quaternion.LookRotation(Velocity), Boarding.Dismantles == 0);
                    return pull ? target.Pulled() : target;
                }
            }

            public void Step(float dt, BoardingInput? input = null)
            {
                Dragon.Tick(dt, new FlightInput(Vector2.zero));
                // Hard, quick jinks left and right with a little climb and dive: an agile craft.
                Velocity = Quaternion.Euler(jink * .35f * Mathf.Cos(Time * 2.9f + phase) * dt, jink * Mathf.Sin(Time * 2.3f + phase) * dt, 0) * Velocity;
                Position += Velocity * dt;
                var phaseBefore = Boarding.Phase; float pullBefore = Boarding.Pull;
                Boarding.Tick(dt, BoardingDragon.From(Dragon), Target, input ?? new BoardingInput(Vector2.zero, work: true));
                Time += dt;
                PullStep = Math.Max(PullStep, Math.Abs(Boarding.Pull - pullBefore) / dt);
                if (FirstTether < 0 && Boarding.Tethered) { FirstTether = Time; TetherDistance = (Position - Boarding.Position).magnitude; }
                if (phaseBefore == BoardingPhase.Docking && Boarding.Phase == BoardingPhase.Dismantling)
                { DockedAt = Time; LandingSpeed = (Boarding.Velocity - Velocity).magnitude; }
                if (have && Boarding.Outside) Peak = Math.Max(Peak, (Boarding.Velocity - last).magnitude / dt);
                last = Boarding.Velocity; have = true;
            }

            public Trip Run(Func<int, float> frame, float limit = 30)
            {
                for (int i = 0; Boarding.Outside && Time < limit; i++) Step(frame(i));
                return this;
            }
        }

        static IEnumerable<(float bearing, float phase)> Ways()
        {
            for (int b = -60; b <= 60; b += 20) for (int p = 0; p < 4; p++) yield return (b, p * 1.6f);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(240)]
        [TestCase(0)] // Uneven frames.
        public void TetherCameraKeepsMoreOfTheRacersDeckInTheFrame(int rate)
        {
            int deckBefore = 0, deckAfter = 0, flying = 0;
            float extraAngle = 0;
            foreach (var (bearing, phase) in Ways())
            {
                if (bearing == 0) continue;
                var trip = new Trip(true, bearing, phase, member: "luke", useHatch: true);
                var boarding = trip.Boarding;
                var chase = new ChaseCameraState();
                var before = new BoardingCameraState { CloseFollow = true, CloseDistance = BoardingCameraState.FlightSeat(1.06f) };
                var after = new BoardingCameraState { CloseFollow = true, CloseDistance = before.CloseDistance };
                var lastBias = Quaternion.identity;
                for (int i = 0; trip.Time < 15 && boarding.Outside; i++)
                {
                    float dt = rate == 0 ? Uneven(i) : 1f / rate;
                    // Start a dogleg the other way, then release the stick. The line can catch before the suit finishes turning.
                    var steer = trip.Time < 2.1f ? new Vector2(-.36f * Mathf.Sign(bearing), -.22f) : Vector2.zero;
                    trip.Step(dt, BoardingInput.Piloted(steer, 0, true, false));
                    chase.Tick(dt, trip.Dragon);
                    var focus = boarding.Position;
                    var deck = trip.Position + Quaternion.LookRotation(trip.Velocity) * boarding.Tuning.LatchOffset;
                    Vector3? seat = boarding.ShowTransfer ? trip.Dragon.Rotation * BoardingState.TransferSeat(1.06f) : (Vector3?)null;
                    before.Tick(dt, chase, boarding, memberFocus: focus, workSeat: seat);
                    after.Tick(dt, chase, boarding, memberFocus: focus, workSeat: seat, tetherDestination: deck);
                    Assert.That(after.Position, Is.EqualTo(before.Position));
                    Assert.That(after.FieldOfView, Is.EqualTo(before.FieldOfView));
                    var bias = after.Rotation * Quaternion.Inverse(before.Rotation);
                    var turn = bias * Quaternion.Inverse(lastBias);
                    extraAngle = Mathf.Max(extraAngle, 2 * Mathf.Atan2(new Vector3(turn.x, turn.y, turn.z).magnitude,
                        Mathf.Abs(turn.w)) * Mathf.Rad2Deg / dt);
                    lastBias = bias;
                    if (boarding.Phase != BoardingPhase.Flying || !boarding.Tethered) continue;
                    flying++;
                    if (InFrame(before, deck)) deckBefore++;
                    if (InFrame(after, deck)) deckAfter++;
                    Assert.That(InFrame(after, focus), Is.True, $"suit clipped at {trip.Time:F2} s / {bearing}°");
                }
            }
            TestContext.WriteLine($"{rate} Hz: deck {deckBefore} → {deckAfter} of {flying} tether frames; extra turn {extraAngle:F1}°/s");
            Assert.That(flying, Is.GreaterThan(100));
            Assert.That(deckAfter, Is.GreaterThan(deckBefore + flying * .15f));
            Assert.That(extraAngle, Is.LessThan(100), "ease the additional rotation into and out of the deck view");
        }

        [Test]
        public void TetherCameraLetsGoOnRecallAndRespectsReducedMotion()
        {
            var trip = new Trip(true, -40, useHatch: true);
            var boarding = trip.Boarding;
            var chase = new ChaseCameraState();
            var before = new BoardingCameraState { CloseFollow = true };
            var reduced = new BoardingCameraState { CloseFollow = true };
            var after = new BoardingCameraState { CloseFollow = true };
            const float dt = 1f / 60f;
            float cameraBias = 0;
            bool recalled = false;
            for (int i = 0; i < 900 && boarding.Outside; i++)
            {
                bool recall = !recalled && cameraBias > 4;
                recalled |= recall;
                trip.Step(dt, new BoardingInput(Vector2.zero, recall: recall));
                chase.Tick(dt, trip.Dragon);
                Vector3 focus = boarding.Position;
                Vector3? deck = boarding.Tethered && boarding.Phase == BoardingPhase.Flying ? trip.Position : (Vector3?)null;
                Vector3? seat = boarding.ShowTransfer ? trip.Dragon.Rotation * BoardingState.TransferSeat(1.2f) : (Vector3?)null;
                before.Tick(dt, chase, boarding, reducedMotion: true, memberFocus: focus, workSeat: seat);
                reduced.Tick(dt, chase, boarding, reducedMotion: true, memberFocus: focus, workSeat: seat, tetherDestination: deck);
                after.Tick(dt, chase, boarding, memberFocus: focus, workSeat: seat, tetherDestination: deck);
                Assert.That(reduced.Rotation, Is.EqualTo(before.Rotation));
                if (!recalled)
                {
                    // The normal seat looks directly at the suit horizontally. Wait for a visible lateral bias.
                    Vector3 view = Quaternion.Inverse(after.Rotation) * (focus - after.Position);
                    if (deck.HasValue) cameraBias = Mathf.Abs(Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg);
                }
                if (recall) Assert.That(boarding.Phase, Is.EqualTo(BoardingPhase.Returning));
            }
            Assert.That(recalled, Is.True, "exercise recall while the camera is looking toward the deck");
            Assert.That(boarding.Phase, Is.EqualTo(BoardingPhase.Aboard));
            Assert.That(boarding.Dismantles, Is.Zero);
            for (int i = 0; i < 90; i++)
            {
                trip.Step(dt);
                chase.Tick(dt, trip.Dragon);
                after.Tick(dt, chase, boarding, memberFocus: BoardingDragon.From(trip.Dragon).Hatch(boarding.Tuning));
            }
            Assert.That(after.Weight, Is.LessThan(.01f));
            Assert.That(Vector3.Angle(after.Rotation * Vector3.forward, chase.Rotation * Vector3.forward), Is.LessThan(1.5f));
        }

        static bool InFrame(BoardingCameraState camera, Vector3 point)
        {
            Vector3 view = Quaternion.Inverse(camera.Rotation) * (point - camera.Position);
            float halfHeight = view.z * Mathf.Tan(.5f * camera.FieldOfView * Mathf.Deg2Rad);
            // Verify the non-widescreen route too, with a small margin for the figure or the deck around the pivot.
            return view.z > 0 && Mathf.Abs(view.y) < halfHeight * .9f && Mathf.Abs(view.x) < halfHeight * 1.2f;
        }

        [Test]
        public void ThePulledFlyerReachesAJinkingRacerSoonerAndEveryTime()
        {
            int trips = 0, pulledDocks = 0, plainDocks = 0, quicker = 0;
            float pulledTotal = 0, plainTotal = 0, worstLanding = 0, plainWorstLanding = 0;
            foreach (var (bearing, phase) in Ways())
            {
                trips++;
                var pulled = new Trip(true, bearing, phase).Run(_ => 1 / 60f);
                var plain = new Trip(false, bearing, phase).Run(_ => 1 / 60f);
                if (pulled.DockedAt > 0) { pulledDocks++; pulledTotal += pulled.DockedAt; worstLanding = Math.Max(worstLanding, pulled.LandingSpeed); }
                if (plain.DockedAt > 0) { plainDocks++; plainTotal += plain.DockedAt; plainWorstLanding = Math.Max(plainWorstLanding, plain.LandingSpeed); }
                if (pulled.DockedAt > 0 && (plain.DockedAt < 0 || pulled.DockedAt < plain.DockedAt)) quicker++;
                Assert.That(pulled.Boarding.Phase, Is.EqualTo(BoardingPhase.Aboard), "every pulled trip ends aboard");
            }
            TestContext.WriteLine($"Pulled docked {pulledDocks}/{trips}, mean {pulledTotal / Math.Max(1, pulledDocks):F2} s; plain {plainDocks}/{trips}, mean {plainTotal / Math.Max(1, plainDocks):F2} s; worst landing {worstLanding:F2} m/s (plain {plainWorstLanding:F2})");
            Assert.That(pulledDocks, Is.EqualTo(trips), "the tether never lets a racer shake the flyer");
            Assert.That(pulledDocks, Is.GreaterThanOrEqualTo(plainDocks));
            Assert.That(quicker, Is.GreaterThanOrEqualTo(trips * 3 / 5), "the pull is a real pull: most trips arrive sooner");
            Assert.That(pulledTotal / pulledDocks, Is.LessThan(plainTotal / Math.Max(1, plainDocks)));
            Assert.That(worstLanding, Is.LessThan(5.5f), "pulled in fast, but landed gently");
            Assert.That(worstLanding, Is.LessThan(plainWorstLanding), "the tether lands softer than chasing without it");
        }

        [Test]
        public void OneSabotageTakesTheRacerApart()
        {
            var trip = new Trip(true, 30).Run(_ => 1 / 60f);
            Assert.That(trip.Dismantles, Is.EqualTo(1));
            Assert.That(trip.Boarding.LastDismantledId, Is.EqualTo(Racer));
            Assert.That(trip.Boarding.Phase, Is.EqualTo(BoardingPhase.Aboard));
            Assert.That(trip.Boarding.Pull, Is.Zero, "the tether lets go on the way home");
        }

        [Test]
        public void TheTetherTakesHoldOnlyInRangeAndEasesIn()
        {
            var trip = new Trip(true, 0, jink: 0);
            Assert.That(trip.Boarding.Tethered, Is.False, "130 m out is beyond the tether");
            trip.Run(_ => 1 / 60f);
            Assert.That(trip.TetherDistance, Is.LessThanOrEqualTo(70.5f));
            Assert.That(trip.PullStep, Is.LessThanOrEqualTo(1 / .35f + .01f), "the pull never takes hold in one frame");
            var plain = new Trip(false, 0).Run(_ => 1 / 60f);
            Assert.That(plain.Boarding.Tethered, Is.False, "an ordinary fighter has no tether");
        }

        [Test]
        public void TheCatchAddsClosingSpeedBeforeBrakingToAWalk()
        {
            // Measure along the line to the moving latch. World speed alone could come from the racer.
            foreach (float hz in Rates)
            {
                var trip = new Trip(true, 0, jink: 0);
                float entry = 0, peak = 0, peakAt = 0;
                while (trip.Time < 8 && trip.DockedAt < 0)
                {
                    trip.Step(1 / hz);
                    if (!trip.Boarding.Tethered) continue;
                    Vector3 latch = trip.Position + Quaternion.LookRotation(trip.Velocity) * trip.Boarding.Tuning.LatchOffset;
                    float closing = Vector3.Dot(trip.Boarding.Velocity - trip.Velocity, (latch - trip.Boarding.Position).normalized);
                    if (trip.Time == trip.FirstTether) entry = closing;
                    if (closing > peak) { peak = closing; peakAt = trip.Time - trip.FirstTether; }
                }
                TestContext.WriteLine($"{hz} Hz catch {entry:F2} to {peak:F2} m/s in {peakAt:F3} s, landed {trip.LandingSpeed:F2} m/s");
                Assert.That(peak - entry, Is.InRange(28f, 37f), "a distinct, bounded surge after the line catches");
                Assert.That(peakAt, Is.InRange(.2f, .5f));
                Assert.That(trip.LandingSpeed, Is.InRange(0f, 3f));
            }
        }

        [Test]
        public void EveryJinkingApproachStillBrakesAcrossFrameRates()
        {
            foreach (float hz in Rates)
            {
                float worst = 0;
                foreach (var (bearing, phase) in Ways())
                {
                    var trip = new Trip(true, bearing, phase);
                    while (trip.DockedAt < 0 && trip.Time < 10) trip.Step(1 / hz);
                    Assert.That(trip.DockedAt, Is.Positive, $"miss at {hz} Hz, bearing {bearing}, phase {phase}");
                    worst = Math.Max(worst, trip.LandingSpeed);
                }
                TestContext.WriteLine($"{hz} Hz worst landing {worst:F2} m/s");
                Assert.That(worst, Is.LessThan(5.5f));
            }
        }

        [Test]
        public void OnlyTheCatchLoadsTheLineAndRecallCannotRepeatIt()
        {
            var pulled = new Trip(true, 0, jink: 0);
            var plain = new Trip(false, 0, jink: 0);
            const float dt = 1 / 60f;
            float peak = 0, last = 0;
            while (pulled.Time < 8 && pulled.DockedAt < 0)
            {
                pulled.Step(dt);
                plain.Step(dt);
                Assert.That(plain.Boarding.Yank, Is.Zero);
                if (!pulled.Boarding.Tethered) continue;
                float load = pulled.Boarding.Yank;
                Assert.That(Math.Abs(load - last), Is.LessThan(.16f), "the catch is spread over frames");
                peak = Math.Max(peak, load);
                last = load;
                if (peak > .98f && load == 0) break;
            }
            Assert.That(peak, Is.InRange(.98f, 1f));
            Assert.That(last, Is.Zero);
            Assert.That(pulled.Boarding.Pull, Is.EqualTo(1f));
            Assert.That(pulled.Boarding.Recall(), Is.True);
            while (pulled.Boarding.Outside && pulled.Time < 20)
            {
                pulled.Step(dt);
                Assert.That(pulled.Boarding.Yank, Is.Zero, "paying the line back out cannot trigger another tug");
            }
            Assert.That(pulled.Boarding.Phase, Is.EqualTo(BoardingPhase.Aboard));
        }

        [Test]
        public void ThePullFeelsTheSameAtAnyFrameRate()
        {
            var at60 = new Trip(true, 40, 1).Run(_ => 1 / 60f);
            foreach (float hz in Rates)
            {
                var trip = new Trip(true, 40, 1).Run(_ => 1 / hz);
                Assert.That(trip.DockedAt, Is.EqualTo(at60.DockedAt).Within(.1f), hz + " Hz docks at the same moment");
                TestContext.WriteLine($"Pulled {hz} Hz: docked {trip.DockedAt:F2}, peak {trip.Peak:F1}");
                if (hz > 60) Assert.That(trip.Peak, Is.LessThan(at60.Peak * 1.25f), hz + " Hz: no snap");
            }
            TestContext.WriteLine($"Pulled at 60 Hz: docked {at60.DockedAt:F2} s, peak {at60.Peak:F1} m/s2");
            var uneven = new Trip(true, 40, 1).Run(Uneven);
            TestContext.WriteLine($"Uneven: docked {uneven.DockedAt:F2} s, peak {uneven.Peak:F1}");
            Assert.That(uneven.Peak, Is.LessThan(at60.Peak * 1.5f));
            Assert.That(uneven.DockedAt, Is.EqualTo(at60.DockedAt).Within(.12f));
        }
    }
}
