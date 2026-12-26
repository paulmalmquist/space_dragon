using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>The smoothness meter: flies one scripted run at several frame rates and on uneven frames.
    /// A jolt that grows with the frame rate is a snap; a camera trail that changes with the frame length is shake.</summary>
    public sealed class SmoothnessMeterTests
    {
        static readonly float[] Rates = { 30, 60, 144, 240 };

        // Hard right, a quick flick to hard left, then level: the steer reversal that snapped the bank.
        static Vector2 Steer(float t) => t < .9f ? new Vector2(1, 0) : t < 1.05f ? new Vector2(-1, 0) : t < 1.9f ? new Vector2(-1, 0) : Vector2.zero;

        /// <summary>Largest change in bank speed per second (rad/s²) over the script.</summary>
        static float PeakBankJolt(bool smooth, Func<int, float> frame)
        {
            var flight = new FlightState { SmoothBank = smooth };
            float t = 0, peak = 0, lastVelocity = 0; bool first = true;
            for (int i = 0; t < 2.6f; i++)
            {
                float dt = frame(i); flight.Tick(dt, new FlightInput(Steer(t))); t += dt;
                if (!first) peak = Math.Max(peak, Math.Abs(flight.BankVelocity - lastVelocity) / dt);
                lastVelocity = flight.BankVelocity; first = false;
            }
            return peak;
        }

        [Test] public void SmoothBankJoltDoesNotGrowWithFrameRate()
        {
            var peaks = new List<float>();
            foreach (float rate in Rates) peaks.Add(PeakBankJolt(true, _ => 1 / rate));
            Assert.That(peaks[3], Is.LessThan(peaks[1] * 1.25f), "240 Hz must not jolt harder than 60 Hz: " + string.Join(", ", peaks));
            Assert.That(peaks[3], Is.LessThan(PeakBankJolt(false, _ => 1 / 240f) * .2f), "a reversal should ease, not snap");
        }

        [Test] public void OldBankFilterSnapsAndTheMeterSeesIt()
        {
            float at60 = PeakBankJolt(false, _ => 1 / 60f), at240 = PeakBankJolt(false, _ => 1 / 240f);
            Assert.That(at240, Is.GreaterThan(at60 * 2.5f), "the meter must catch the old snap, or it proves nothing");
        }

        [Test] public void SmoothBankStillReachesFullTiltAndLevelsOut()
        {
            var flight = new FlightState();
            for (int i = 0; i < 240; i++) flight.Tick(1 / 120f, new FlightInput(new Vector2(1, 0)));
            Assert.That(flight.Bank, Is.EqualTo(-flight.Tuning.BankAngle).Within(.02f));
            float most = 0;
            for (int i = 0; i < 360; i++) { flight.Tick(1 / 120f, new FlightInput(Vector2.zero)); most = Math.Max(most, flight.Bank); }
            Assert.That(Math.Abs(flight.Bank), Is.LessThan(.01f), "settles level");
            Assert.That(most, Is.LessThan(.01f), "no overshoot past level");
        }

        [Test] public void SmoothBankEndsAtTheSamePlaceAtAnyFrameRate()
        {
            var ends = new List<float>();
            foreach (float rate in Rates)
            {
                var flight = new FlightState(); float t = 0;
                while (t < 1.2f - 1e-6f) { flight.Tick(1 / rate, new FlightInput(Steer(t))); t += 1 / rate; }
                ends.Add(flight.Bank);
            }
            Assert.That(Math.Abs(ends[0] - ends[3]), Is.LessThan(.06f), string.Join(", ", ends));
        }

        /// <summary>Spread of the camera's trail behind the ship, in the ship's own frame, through a steady turn.</summary>
        static float TrailSpread(bool exact, Func<int, float> frame)
        {
            var flight = new FlightState(); var camera = new ChaseCameraState { ExactFollow = exact, LeanEnabled = false };
            camera.Tick(0, flight, true);
            float min = float.MaxValue, max = float.MinValue, t = 0;
            for (int i = 0; t < 3; i++)
            {
                float dt = frame(i); flight.Tick(dt, new FlightInput(new Vector2(.8f, .2f))); camera.Tick(dt, flight); t += dt;
                if (t < 1.5f) continue; // let the turn settle
                Vector3 local = Quaternion.Inverse(flight.Rotation) * (camera.Position - camera.Anchor);
                float side = local.x; min = Math.Min(min, side); max = Math.Max(max, side);
            }
            return max - min;
        }

        static float Uneven(int i) => i % 2 == 0 ? 1 / 40f : 1 / 160f;

        [Test] public void ExactFollowHoldsItsTrailOnUnevenFrames()
        {
            float exact = TrailSpread(true, Uneven), older = TrailSpread(false, Uneven), steady = TrailSpread(true, _ => 1 / 64f);
            Assert.That(exact, Is.LessThan(older * .5f), $"exact {exact} vs older {older}");
            Assert.That(exact, Is.LessThan(steady + .02f), $"uneven {exact} vs steady {steady}");
        }

        [Test] public void FollowTwoHalfFramesEqualOneWholeFrame()
        {
            Vector3 from = new Vector3(0, 0, 0), to = new Vector3(4, 1, -2), start = new Vector3(-3, 2, 5);
            Vector3 whole = ChaseCameraState.Follow(start, from, to, 6, .1f);
            Vector3 half = ChaseCameraState.Follow(ChaseCameraState.Follow(start, from, (from + to) * .5f, 6, .05f), (from + to) * .5f, to, 6, .05f);
            Assert.That((whole - half).magnitude, Is.LessThan(1e-4f));
        }

        [Test] public void SwitchesAreOnByDefault()
        {
            var tuning = ScriptableObject.CreateInstance<DogfightTuning>();
            Assert.That(tuning.EnableSmoothBank && tuning.EnableExactCameraFollow, Is.True);
            Assert.That(new FlightState().SmoothBank && new ChaseCameraState().ExactFollow, Is.True);
        }
    }
}
