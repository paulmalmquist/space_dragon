using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class CockpitViewStateTests
    {
        // M2 on the camera blend, with a stationary chase point and pilot eye.
        // Include the first step and the return to rest after the transition.
        static float PeakAcceleration(int hz, bool startInCockpit)
        {
            var seat = new CockpitViewState();
            seat.Reset(startInCockpit);
            Assert.That(seat.Toggle(), Is.True);
            float dt = 1f / hz, peak = 0, previousRate = 0;
            int end = Mathf.RoundToInt(.35f * hz);
            for (int i = 1; i <= end + 2; i++)
            {
                float before = seat.Blend;
                seat.Step(dt, true, false);
                float rate = (seat.Blend - before) / dt;
                peak = Mathf.Max(peak, Mathf.Abs(rate - previousRate) / dt);
                previousRate = rate;
                Assert.That(startInCockpit ? -rate : rate, Is.GreaterThanOrEqualTo(0));
                if (i < end) Assert.That(seat.Blend, Is.GreaterThan(0).And.LessThan(1));
                else Assert.That(seat.Blend, Is.EqualTo(startInCockpit ? 0 : 1));
            }
            return peak;
        }

        [TestCase(false)] [TestCase(true)]
        public void SwitchReachesRestAt350msWithoutGrowingFrameRateJolt(bool startInCockpit)
        {
            float at60 = PeakAcceleration(60, startInCockpit);
            float at240 = PeakAcceleration(240, startInCockpit);
            TestContext.WriteLine($"Cockpit blend M2 at 60/240 Hz: {at60:F2}/{at240:F2} per second squared");
            Assert.That(at240, Is.LessThan(1.25f * at60));
        }

        static float PeakReversal(int hz, bool startInCockpit)
        {
            var seat = new CockpitViewState();
            seat.Reset(startInCockpit);
            float dt = 1f / hz, peak = 0, previousRate = 0;
            int guard = hz / 4;
            for (int i = 0; i < hz * 2; i++)
            {
                float before = seat.Blend;
                if (i < 6 * guard)
                    Assert.That(seat.Toggle(), Is.EqualTo(i % guard == 0), "frame " + i);
                Assert.That(seat.Blend, Is.EqualTo(before));
                seat.Step(dt, true, false);
                Assert.That(seat.Blend, Is.InRange(0f, 1f));
                float rate = (seat.Blend - before) / dt;
                peak = Mathf.Max(peak, Mathf.Abs(rate - previousRate) / dt);
                previousRate = rate;
            }
            Assert.That(seat.Blend, Is.EqualTo(startInCockpit ? 1 : 0));
            return peak;
        }

        [TestCase(false)] [TestCase(true)]
        public void ReversingEvery250msKeepsVelocityContinuousAndNeverOvershoots(bool startInCockpit)
        {
            float at60 = PeakReversal(60, startInCockpit);
            float at240 = PeakReversal(240, startInCockpit);
            TestContext.WriteLine($"Cockpit reversal M2 at 60/240 Hz: {at60:F2}/{at240:F2} per second squared");
            Assert.That(at240, Is.LessThan(1.25f * at60));
        }

        [Test] public void GuardPreventsStutterThenAllowsReversalFromCurrentPosition()
        {
            var seat = new CockpitViewState();
            seat.Reset(false);
            Assert.That(seat.Toggle(), Is.True);
            seat.Step(.24f, true, false);
            Assert.That(seat.Toggle(), Is.False);
            Assert.That(seat.Active, Is.True);
            seat.Step(.011f, true, false);
            float before = seat.Blend;
            Assert.That(before, Is.GreaterThan(0).And.LessThan(1));
            Assert.That(seat.Toggle(), Is.True);
            Assert.That(seat.Blend, Is.EqualTo(before));
            seat.Step(.35f, true, false);
            Assert.That(seat.Blend, Is.Zero);
        }

        [Test] public void LosingTheSeatMidSwitchOverridesGuardAndNeverReentersByItself()
        {
            var seat = new CockpitViewState();
            seat.Reset(false);
            seat.Toggle();
            seat.Step(.1f, true, false);
            float before = seat.Blend;
            seat.Step(0, false, false);
            Assert.That(seat.Active, Is.False);
            Assert.That(seat.Blend, Is.EqualTo(before));
            seat.Step(.25f, false, false);
            Assert.That(seat.Blend, Is.GreaterThan(0).And.LessThan(before));
            seat.Step(.35f, false, false);
            seat.Step(.35f, true, false);
            Assert.That(seat.Blend, Is.Zero);
            Assert.That(seat.Active, Is.False);
        }

        [Test] public void ForcedExitDuringReversalCannotCarryTheEyePastChase()
        {
            var seat = new CockpitViewState();
            seat.Reset(true);
            seat.Toggle();
            seat.Step(.25f, true, false);
            Assert.That(seat.Toggle(), Is.True);
            seat.Step(1f / 240, true, false);
            for (int i = 0; i < 90; i++)
            {
                float before = seat.Blend;
                seat.Step(1f / 240, false, false);
                Assert.That(seat.Blend, Is.InRange(0f, before));
            }
            Assert.That(seat.Blend, Is.Zero);
        }

        [Test] public void ReducedMotionSettlesImmediatelyButStillGuardsRepeatedPresses()
        {
            var seat = new CockpitViewState();
            seat.Reset(false);
            seat.Toggle();
            seat.Step(.01f, true, true);
            Assert.That(seat.Blend, Is.EqualTo(1));
            Assert.That(seat.Toggle(), Is.False);
            seat.Step(.01f, false, true);
            Assert.That(seat.Blend, Is.Zero);
            seat.Reset(true);
            Assert.That(seat.Toggle(), Is.True);
            seat.Step(.01f, true, true);
            Assert.That(seat.Blend, Is.Zero);
        }

        [TestCase(-1)] [TestCase(1)]
        public void CockpitCycleRequiresZoomAndAFreshSingleShoulderEdge(int direction)
        {
            var pad = new ControllerInputState(.15f, .5f, .2f);
            ControllerActions Read(float zoom, bool shoulder, bool both = false)
            {
                var sample = new ControllerSample { Connected = true, DeviceId = 1, LeftTrigger = zoom,
                    LeftShoulder = both || shoulder && direction < 0, RightShoulder = both || shoulder && direction > 0 };
                return pad.Read(sample, 1f / 60, ControllerContext.Flight);
            }
            Assert.That(Read(1, true).CockpitCycle, Is.Zero);
            Assert.That(Read(1, true).CockpitCycle, Is.Zero);
            Read(0, false);
            Assert.That(Read(.49f, true).CockpitCycle, Is.Zero);
            Assert.That(Read(1, true).CockpitCycle, Is.Zero, "Zooming with a shoulder already held");
            Read(1, false);
            Assert.That(Read(.5f, true).CockpitCycle, Is.EqualTo(direction));
            Assert.That(Read(1, true).CockpitCycle, Is.Zero);
            Read(1, false);
            Assert.That(Read(1, true, true).CockpitCycle, Is.Zero);
            Assert.That(Read(1, true).CockpitCycle, Is.Zero);
            Read(1, false);
            Assert.That(Read(1, true).CockpitCycle, Is.EqualTo(direction));
            pad.RequireRelease();
            Assert.That(Read(1, true).CockpitCycle, Is.Zero);
        }
    }
}
