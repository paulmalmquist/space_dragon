using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class DogfightViewStateTests
    {
        [TestCase(false)] [TestCase(true)]
        public void InsideRemembersPilotViewAndEverySwitchSharesTheLock(bool cockpit)
        {
            var views = new DogfightViewState(new ViewSwitchTuning());
            views.Reset(cockpit);
            Assert.That(views.ToggleInside(), Is.True);
            Assert.That(views.Selected, Is.EqualTo(DogfightView.Inside));
            views.Step(.249f, 0);
            Assert.That(views.ToggleInside(), Is.False);
            Assert.That(views.TryDeploy(), Is.False);
            Assert.That(views.Inside, Is.InRange(.01f, .99f));
            views.Step(.351f, 0);
            Assert.That(views.Inside, Is.EqualTo(1));
            Assert.That(views.TogglePilot(), Is.False);
            Assert.That(views.ToggleInside(), Is.True);
            Assert.That(views.Selected, Is.EqualTo(cockpit ? DogfightView.Cockpit : DogfightView.Chase));
            views.Step(.49f, 0);
            Assert.That(views.Inside, Is.Positive);
            views.Step(.01f, 0);
            Assert.That(views.Inside, Is.Zero);
            Assert.That(cockpit ? views.Cockpit : views.Chase, Is.EqualTo(1));
        }

        [Test] public void TunedTimingsAndReducedMotionStillHonorTheInputGuard()
        {
            var views = new DogfightViewState(new ViewSwitchTuning {
                SwitchLock = .4f, SeatSeconds = .7f, EnterSeconds = .9f, ExitSeconds = .8f
            });
            Assert.That(views.TogglePilot(), Is.True);
            views.Step(.35f, 0);
            Assert.That(views.Cockpit, Is.InRange(.01f,.99f));
            Assert.That(views.ToggleInside(), Is.False);
            views.Step(.35f, 0);
            Assert.That(views.Cockpit, Is.EqualTo(1));
            Assert.That(views.ToggleInside(), Is.True);
            views.Step(.6f, 0);
            Assert.That(views.Inside, Is.LessThan(1));
            views.Step(.3f, 0);
            Assert.That(views.Inside, Is.EqualTo(1));
            Assert.That(views.ToggleInside(), Is.True);
            views.Step(.5f, 0);
            Assert.That(views.Inside, Is.Positive);
            views.Step(.3f, 0);
            Assert.That(views.TogglePilot(), Is.True);
            views.Step(.02f, 0, reducedMotion: true);
            Assert.That(views.Chase, Is.EqualTo(1));
            Assert.That(views.ToggleInside(), Is.False);
            views.Step(float.NaN, 0);
            views.Step(-1, 0);
            views.Step(0, 0);
            Assert.That(views.Locked, Is.True);
            views.Reset(false);
            Assert.That(views.Locked, Is.False);
        }

        [Test] public void BoardingOwnsTheHatchAndRecoveryCannotLeaveAPilotOutside()
        {
            var views = new DogfightViewState(new ViewSwitchTuning());
            views.Reset(true);
            Assert.That(views.TryDeploy(), Is.True);
            views.Step(.5f, .78f);
            Assert.That(views.Selected, Is.EqualTo(DogfightView.Flyer));
            Assert.That(views.Flyer, Is.EqualTo(.78f));
            Assert.That(views.ToggleInside() || views.TogglePilot() || views.TryDeploy(), Is.False);
            views.ArriveHome();
            views.Step(.1f, .3f);
            Assert.That(views.Selected, Is.EqualTo(DogfightView.Chase));
            Assert.That(views.Chase, Is.EqualTo(.7f).Within(.0001));
            Assert.That(views.ToggleInside(), Is.False);
            views.Step(.15f, 0);
            Assert.That(views.TogglePilot(), Is.True);
        }

        [TestCase(.2f, 1.5f)] [TestCase(1.5f, .2f)]
        public void UnbalancedCabinTimesKeepAReversalInsideTheRig(float enter, float exit)
        {
            var views = new DogfightViewState(new ViewSwitchTuning {
                SwitchLock = .05f, EnterSeconds = enter, ExitSeconds = exit
            });
            if (exit < enter)
            {
                views.ToggleInside();
                views.Step(enter, 0);
            }
            views.ToggleInside();
            views.Step(.1f, 0);
            float before = views.Inside;
            Assert.That(views.ToggleInside(), Is.True);
            Assert.That(views.Inside, Is.EqualTo(before));
            for (int i = 0; i < 360; i++)
            {
                views.Step(1f / 240, 0);
                Assert.That(views.Inside, Is.InRange(0f, 1f));
                Assert.That(views.Chase, Is.InRange(0f, 1f));
            }
            Assert.That(views.Inside, Is.EqualTo(exit < enter ? 1 : 0));
        }

        // M2 measures the largest change of blend velocity, including both endpoints.
        // The flyer path uses the real hatch spring with a moving dragon and target.
        public enum Route { PilotAndCabin, Cabin, ChaseToFlyer, CockpitToFlyer, CabinToFlyer }

        static float Peak(int hz, Route route)
        {
            var views = new DogfightViewState(new ViewSwitchTuning());
            var run = new BoardingStateTests.Run();
            bool flyer = route >= Route.ChaseToFlyer;
            views.Reset(route == Route.CockpitToFlyer);
            if (route == Route.CabinToFlyer)
            {
                views.ToggleInside();
                views.Step(1, 0);
            }
            float dt = 1f / hz, peak = 0;
            var last = new[] { views.Chase, views.Cockpit, views.Inside, views.Flyer };
            var velocity = new float[4];
            for (int i = 0; i < hz * (flyer ? 10 : 4); i++)
            {
                if (flyer)
                {
                    if (i == 0) Assert.That(run.Deploy() && views.TryDeploy(), Is.True);
                    run.Step(dt, new BoardingInput(Vector2.zero, recall: i == hz * 2));
                    if (!run.Boarding.Outside) views.ArriveHome();
                }
                else
                {
                    if (route == Route.PilotAndCabin && (i == 0 || i == hz * 3))
                        Assert.That(views.TogglePilot(), Is.True);
                    // Reverse in flight at 250 ms, then let both the entry and exit finish.
                    if (i == hz / 2 || i == hz * 3 / 4 || i == hz || i == hz * 2)
                        Assert.That(views.ToggleInside(), Is.True);
                }
                views.Step(dt, run.Camera.Weight);
                var next = new[] { views.Chase, views.Cockpit, views.Inside, views.Flyer };
                Assert.That(next[0] + next[1] + next[2] + next[3], Is.EqualTo(1).Within(.00001f));
                for (int j = 0; j < next.Length; j++)
                {
                    Assert.That(next[j], Is.InRange(0f, 1f));
                    float rate = (next[j] - last[j]) / dt;
                    peak = Mathf.Max(peak, Mathf.Abs(rate - velocity[j]) / dt);
                    velocity[j] = rate;
                    last[j] = next[j];
                }
            }
            Assert.That(views.Chase, Is.EqualTo(1).Within(.001));
            return peak;
        }

        [TestCase(Route.PilotAndCabin)] [TestCase(Route.Cabin)]
        [TestCase(Route.ChaseToFlyer)] [TestCase(Route.CockpitToFlyer)] [TestCase(Route.CabinToFlyer)]
        public void HandoffsDoNotJoltHarderAtHighRates(Route route)
        {
            float at60 = Peak(60, route), at240 = Peak(240, route);
            TestContext.WriteLine($"M2 {route}, peak 60/240 Hz {at60:F2}/{at240:F2}");
            Assert.That(at60, Is.Positive);
            Assert.That(at240, Is.LessThan(1.25f * at60));
        }
    }
}
