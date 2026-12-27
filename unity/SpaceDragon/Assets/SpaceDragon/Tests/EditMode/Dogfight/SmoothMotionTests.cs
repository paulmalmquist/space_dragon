using System;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>SD-155: the barrel roll, its slowdown, the chase camera and the realistic sound layer.</summary>
    public sealed class SmoothMotionTests
    {
        static DogfightTuning Tuning(bool smooth)
        {
            var tuning = ScriptableObject.CreateInstance<DogfightTuning>();
            tuning.PerfectRollSlowSeconds = .35f; tuning.PerfectRollTimeScale = .4f;
            tuning.EnableSmoothSlowMotion = smooth;
            return tuning;
        }

        static PerfectRollState Slowed(DogfightTuning tuning)
        {
            var state = new PerfectRollState(tuning); var flight = new FlightState();
            var threat = new PerfectRollThreat(1, flight.Position + flight.Forward * 3, -flight.Forward * 40, 2);
            Assert.That(state.TryRoll(flight, 1, new[] { threat }), Is.True);
            Assert.That(state.SlowRemaining, Is.EqualTo(.35f).Within(1e-5));
            return state;
        }

        [Test] public void PerfectRollSlowdownEasesInsteadOfSwitchingInOneFrame()
        {
            var state = Slowed(Tuning(true));
            float previous = 1, largestStep = 0, lowest = 1;
            for (int i = 0; i < 48; i++)
            {
                float scale = state.TimeScale;
                largestStep = Math.Max(largestStep, Math.Abs(scale - previous)); lowest = Math.Min(lowest, scale);
                previous = scale; state.Tick(1f / 120);
            }
            largestStep = Math.Max(largestStep, Math.Abs(state.TimeScale - previous));
            Assert.That(state.TimeScale, Is.EqualTo(1));
            Assert.That(lowest, Is.EqualTo(.4f).Within(.01f), "still reaches the full slowdown");
            Assert.That(largestStep, Is.LessThan(.2f), "no frame jumps more than a fifth of the way");
        }

        [Test] public void SwitchOffKeepsTheEarlierStep()
        {
            var state = Slowed(Tuning(false));
            Assert.That(state.TimeScale, Is.EqualTo(.4f));
            Assert.That(state.CombatSeconds(.1f), Is.EqualTo(.04f).Within(1e-6));
            Assert.That(state.CombatSeconds(.5f), Is.EqualTo(.35f * .4f + .15f).Within(1e-6));
        }

        [Test] public void CombatSecondsIntegrateTheEaseAndNeverRunFast()
        {
            var state = Slowed(Tuning(true));
            double total = 0;
            for (int i = 0; i < 60; i++) { float step = state.CombatSeconds(1f / 120); total += step; Assert.That(step, Is.LessThanOrEqualTo(1f / 120 + 1e-6)); state.Tick(1f / 120); }
            // Less slowed overall than the old hard step (.14 s of combat time in .35 s), more than none.
            double slowedCombat = total - (60 / 120.0 - .35);
            Assert.That(slowedCombat, Is.GreaterThan(.14).And.LessThan(.35));
            Assert.That(state.CombatSeconds(float.NaN), Is.Zero); Assert.That(state.CombatSeconds(-1), Is.Zero);
        }

        [Test] public void CameraLeansPartlyWithBankAndKeepsTheHorizonThroughARoll()
        {
            var flight = new FlightState(); var camera = new ChaseCameraState(); camera.Tick(0, flight, true);
            for (int i = 0; i < 120; i++) { flight.Tick(1f / 60, new FlightInput(new Vector2(1, 0), 0, false)); camera.Tick(1f / 60, flight); }
            Assert.That(Math.Abs(flight.Bank), Is.GreaterThan(.1f));
            Assert.That(camera.Lean, Is.EqualTo(camera.BankFollow * flight.Bank).Within(.02f), "follows part of the bank");
            Assert.That(Math.Abs(camera.Lean), Is.LessThan(Math.Abs(flight.Bank)));

            flight = new FlightState(); camera = new ChaseCameraState(); camera.Tick(0, flight, true);
            Assert.That(flight.RequestRoll(1), Is.True);
            float widest = 0, previous = 0, largestStep = 0;
            for (int i = 0; i < 150; i++)
            {
                flight.Tick(1f / 60, new FlightInput()); camera.Tick(1f / 60, flight);
                widest = Math.Max(widest, Math.Abs(camera.Lean)); largestStep = Math.Max(largestStep, Math.Abs(camera.Lean - previous)); previous = camera.Lean;
            }
            Assert.That(widest, Is.GreaterThan(.03f).And.LessThan(.25f), "sways a little, never turns over");
            Assert.That(largestStep, Is.LessThan(.02f), "no jump when the roll angle wraps back to zero");
            Assert.That(Math.Abs(camera.Lean), Is.LessThan(.01f), "settles after the roll");
        }

        [Test] public void ReducedMotionAndSwitchOffRemoveTheLean()
        {
            var flight = new FlightState(); var camera = new ChaseCameraState(); camera.Tick(0, flight, true);
            for (int i = 0; i < 120; i++) { flight.Tick(1f / 60, new FlightInput(new Vector2(1, 0), 0, false)); camera.Tick(1f / 60, flight, false, false, true); }
            Assert.That(camera.Lean, Is.Zero.Within(1e-4));
            camera.LeanEnabled = false;
            for (int i = 0; i < 60; i++) { flight.Tick(1f / 60, new FlightInput(new Vector2(1, 0), 0, false)); camera.Tick(1f / 60, flight); }
            Assert.That(camera.Lean, Is.Zero.Within(1e-4));
        }

        [Test] public void FlightBedLoopsWithoutAClick()
        {
            var bed = DogfightSynth.FlightBed();
            Assert.That(bed.Length, Is.EqualTo(4 * DogfightSynth.Rate));
            float peak = 0, step = 0;
            for (int i = 0; i < bed.Length; i++) { Assert.That(float.IsNaN(bed[i]), Is.False); peak = Math.Max(peak, Math.Abs(bed[i])); if (i > 0) step = Math.Max(step, Math.Abs(bed[i] - bed[i - 1])); }
            Assert.That(peak, Is.EqualTo(.5f).Within(1e-4));
            Assert.That(Math.Abs(bed[0] - bed[bed.Length - 1]), Is.LessThan(step * 1.5f + 1e-4), "the seam is no bigger than an ordinary step");
            Assert.That(DogfightSynth.FlightBed()[12345], Is.EqualTo(bed[12345]), "same seed, same sound");
        }

        [Test] public void RollWhooshSwellsInTheMiddleAndIsSilentAtTheEnds()
        {
            var whoosh = DogfightSynth.RollWhoosh();
            int length = whoosh.Length, tenth = length / 10;
            double Energy(int from, int count) { double sum = 0; for (int i = from; i < from + count; i++) sum += whoosh[i] * whoosh[i]; return sum / count; }
            Assert.That(Math.Abs(whoosh[0]), Is.LessThan(1e-3)); Assert.That(Math.Abs(whoosh[length - 1]), Is.LessThan(1e-3));
            Assert.That(Energy(length / 2 - tenth / 2, tenth), Is.GreaterThan(Energy(0, tenth / 2) * 4));
            Assert.That(Energy(length / 2 - tenth / 2, tenth), Is.GreaterThan(Energy(length - tenth / 2, tenth / 2) * 4));
            Assert.That(DogfightSynth.RollSpeed(.5), Is.EqualTo(1)); Assert.That(DogfightSynth.RollSpeed(0), Is.Zero); Assert.That(DogfightSynth.RollSpeed(1), Is.Zero);
        }

        [Test] public void ChimesAreRoundedNotSquare()
        {
            var chime = DogfightSynth.Chime(.34f, 988, 880, 3, .46f);
            float peak = 0, step = 0;
            for (int i = 1; i < chime.Length; i++) { peak = Math.Max(peak, Math.Abs(chime[i])); step = Math.Max(step, Math.Abs(chime[i] - chime[i - 1])); }
            Assert.That(peak, Is.EqualTo(.46f).Within(1e-4));
            // A square-gated beep jumps by most of its height in one sample. A rounded one moves by a small fraction.
            Assert.That(step, Is.LessThan(peak * .25f));
            Assert.That(Math.Abs(chime[chime.Length - 1]), Is.LessThan(1e-4), "ends in silence");
            var thump = DogfightSynth.Thump(.27f, 210, 70, 7121, DogfightSynth.Rate, 1);
            Assert.That(thump.Length, Is.EqualTo((int)Math.Round(.27 * DogfightSynth.Rate)));
            Assert.That(Math.Abs(thump[thump.Length - 1]), Is.LessThan(.05f));
        }
    }
}
