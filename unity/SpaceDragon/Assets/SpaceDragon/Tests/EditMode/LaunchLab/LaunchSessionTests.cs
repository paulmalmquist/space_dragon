using NUnit.Framework;

namespace SpaceDragon.LaunchLab.Tests
{
    public sealed class LaunchSessionTests
    {
#if UNITY_EDITOR
        [TestCase(null, true)]
        [TestCase("0", false)]
        [TestCase("1", true)]
        [NonParallelizable]
        public void LaunchAndOrbitShareOneDefaultAndRollback(string setting, bool expected)
        {
            const string key = "SD_LAUNCH_FIXES";
            string previous = System.Environment.GetEnvironmentVariable(key);
            try
            {
                System.Environment.SetEnvironmentVariable(key, setting);
                Assert.That(LaunchFlight.OrbitPresentation, Is.EqualTo(expected));
            }
            finally { System.Environment.SetEnvironmentVariable(key, previous); }
        }
#endif

        private static void Advance(LaunchSession session, double seconds)
        {
            for (int i = 0; i < seconds * 100; i++) session.Tick(0.01);
        }

        [Test]
        public void NormalAndSkippedRunsReachOneIdenticalReadyHandoff()
        {
            foreach (bool skip in new[] { false, true })
            {
                var state = new LaunchSession();
                int run = state.Begin(LaunchMode.InEngine);
                state.MarkLaunchReady(run);
                if (skip) { state.RequestSkip(); state.RequestSkip(); } else Advance(state, 12.1);
                Assert.That(state.TryCompleteHandoff(), Is.False, "Destination readiness is independent of completion.");
                state.MarkDestinationReady(run);
                Assert.That(state.TryCompleteHandoff(), Is.True);
                Assert.That(state.TryCompleteHandoff(), Is.False);
                Assert.That(state.HandoffCount, Is.EqualTo(1));
                Assert.That(state.SequenceTime, Is.EqualTo(12));
                Assert.That(state.ControlsReady, Is.False);
                state.ObserveNeutralInput(false);
                Assert.That(state.ControlsReady, Is.False);
                state.ObserveNeutralInput(true);
                Assert.That(state.ControlsReady, Is.True);
            }
        }

        [Test]
        public void SkipDuringPreparationAndPauseWaitsForReadinessAndDeliberateResume()
        {
            var state = new LaunchSession();
            int run = state.Begin(LaunchMode.BlenderURL);
            state.SetPaused(true);
            state.RequestSkip();
            state.MarkDestinationReady(run);
            state.MarkLaunchReady(run);
            Advance(state, 60);
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Handoff));
            Assert.That(state.TryCompleteHandoff(), Is.False);
            state.SetPaused(false);
            Assert.That(state.TryCompleteHandoff(), Is.True);
        }

        [Test]
        public void OpposedControlsRequireFullReleaseAtHandoffAndAfterPause()
        {
            foreach (bool vertical in new[] { false, true })
            foreach (bool mixed in new[] { false, true })
            {
                var session = new LaunchSession();
                int run = session.Begin(LaunchMode.InEngine);
                session.MarkDestinationReady(run);
                session.RequestSkip();
                Assert.That(session.TryCompleteHandoff(), Is.True);
                for (int pass = 0; pass < 2; pass++)
                {
                    if (pass > 0)
                    {
                        session.SetPaused(true);
                        session.ObserveNeutralInput(true);
                        session.SetPaused(false);
                    }

                    var opposed = new LaunchSteering();
                    opposed.AddDirections(!vertical, !vertical && !mixed, vertical, vertical && !mixed);
                    if (mixed) opposed.AddStick(vertical ? 0 : -1, vertical ? -1 : 0);
                    Assert.That(opposed.X, Is.Zero);
                    Assert.That(opposed.Y, Is.Zero);
                    session.ObserveNeutralInput(!opposed.Held);
                    var single = new LaunchSteering();
                    single.AddDirections(!vertical, false, vertical, false);
                    session.ObserveNeutralInput(!single.Held);
                    Assert.That(session.ControlsReady, Is.False, "Letting go of one control is not a fresh press.");
                    Assert.That(new LaunchPanel(session, 640, 360).Waiting, Is.True);
                    Assert.That(session.Notice, Does.Contain("Release"));

                    session.ObserveNeutralInput(!new LaunchSteering().Held);
                    session.ObserveNeutralInput(!single.Held);
                    Assert.That(session.ControlsReady, Is.True, "Turning after release should stay enabled.");
                    Assert.That(new LaunchPanel(session, 640, 360).Waiting, Is.False);
                    Assert.That(session.Notice, Does.Not.Contain("Release"));
                    Assert.That(session.HandoffCount, Is.EqualTo(1));
                }
            }
        }

        [Test]
        public void StickSamplesThatReleaseSteeringCannotAlsoTurnTheDragon()
        {
            var steering = new LaunchSteering();
            steering.AddStick(0.1f, 0.09f);
            Assert.That(steering.Held, Is.False);
            Assert.That(steering.X, Is.Zero);
            Assert.That(steering.Y, Is.Zero);
            steering.AddStick(0.1f, -0.11f);
            Assert.That(steering.Held, Is.True);
            Assert.That(steering.X, Is.EqualTo(0.1f));
            Assert.That(steering.Y, Is.EqualTo(-0.11f));
        }

        [Test]
        public void SkipDisappearsWhileWaitingForOrbitAndNeverReturnsInFlight()
        {
            var session = new LaunchSession();
            int run = session.Begin(LaunchMode.BlenderURL);
            session.MarkLaunchReady(run);
            session.FailVideo(run, "test");
            session.SetPaused(true);
            Assert.That(session.CanSkip, Is.True);
            session.RequestSkip();
            var waiting = new LaunchPanel(session, 800, 600);
            Assert.That(waiting.Skip || waiting.Replay, Is.False);
            Advance(session, 1);
            Assert.That(session.TryCompleteHandoff(), Is.False);
            session.MarkDestinationReady(run);
            session.SetPaused(false);
            Assert.That(session.TryCompleteHandoff(), Is.True);
            Assert.That(new LaunchPanel(session, 800, 600).Replay, Is.True);
            session.SetPaused(true);
            Assert.That(session.CanSkip, Is.False);
            session.RequestSkip();
            Assert.That(session.Phase, Is.EqualTo(LaunchPhase.Flight));
            Assert.That(session.Paused, Is.True);
        }

        [Test]
        public void ActiveControlsAndStatsLeaveTheFlightPathOpen()
        {
            var session = new LaunchSession();
            session.Begin(LaunchMode.InEngine);
            foreach (int width in new[] { 320, 390, 640, 800, 1280, 1920 })
            foreach (int height in new[] { 180, 360, 600, 844, 1080 })
            {
                var p = new LaunchPanel(session, width, height);
                Assert.That(p.Margin + p.Width, Is.LessThanOrEqualTo(width));
                Assert.That(p.Margin + LaunchPanel.Height, Is.LessThan(height * 0.5));
                // At 50 degrees vertical FOV the steady camera places the root near 59.1% height.
                Assert.That(p.StatsTop, Is.GreaterThan(height * 0.60));
                Assert.That(p.StatsTop + LaunchPanel.StatsHeight, Is.LessThanOrEqualTo(height));
                Assert.That(p.ButtonWidth, Is.GreaterThanOrEqualTo(72));
                for (int i = 0; i < 4; i++)
                {
                    int end = p.ButtonLeft(i) + p.ButtonWidth;
                    Assert.That(end, Is.LessThan(i == 3 ? p.Margin + p.Width : p.ButtonLeft(i + 1)));
                }
            }
        }

        [Test]
        public void HybridRequiresFirstFrameThenUsesLiveEnding()
        {
            var state = new LaunchSession();
            int run = state.Begin(LaunchMode.BlenderURL);
            state.MarkLaunchReady(run); state.MarkDestinationReady(run); state.MarkVideoPrepared(run);
            Advance(state, 3.1);
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.PreparingVideo));
            Assert.That(state.WantsVideoPlayback, Is.True);
            state.ObserveVideoFrame(run, 0.1);
            state.ObserveVideoTime(run, 6.9);
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.PlayingVideo));
            state.CompleteVideo(run);
            Assert.That(state.SequenceTime, Is.EqualTo(10));
            Assert.That(state.TryCompleteHandoff(), Is.False);
            Advance(state, 2.1);
            Assert.That(state.TryCompleteHandoff(), Is.True);
        }

        [Test]
        public void FrequentMediaSamplesStillCountAsProgressUntilPlaybackReallyStalls()
        {
            var state = new LaunchSession();
            foreach (bool stall in new[] { false, true })
            {
                int run = state.Begin(LaunchMode.BlenderURL);
                state.MarkLaunchReady(run);
                state.MarkVideoPrepared(run);
                Advance(state, 3.1);
                state.ObserveVideoFrame(run, 0);
                const int hz = 240;
                for (int i = 1; i <= 7 * hz; i++)
                {
                    state.Tick(1d / hz);
                    state.ObserveVideoTime(run, stall && i > hz / 2 ? 0.5 : (double)i / hz);
                    if (i == 6 * hz + hz / 4) Assert.That(state.VideoFallback, Is.False);
                }
                Assert.That(state.VideoFallback, Is.EqualTo(stall));
                Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Timeline));
                if (!stall) Assert.That(state.SequenceTime, Is.EqualTo(LaunchSession.VideoEnd));
                Assert.That(state.HandoffCount, Is.Zero);
            }
        }

        [Test]
        public void FailedAndStalledVideosFallBackWithoutUnlockingFlight()
        {
            foreach (bool began in new[] { false, true })
            {
                var state = new LaunchSession();
                int run = state.Begin(LaunchMode.AIURL);
                state.MarkLaunchReady(run); state.MarkVideoPrepared(run);
                Advance(state, 3.1);
                if (began) state.ObserveVideoFrame(run, 1);
                Advance(state, 6.1);
                Assert.That(state.VideoFallback, Is.True);
                Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Timeline));
                Assert.That(state.HandoffCount, Is.Zero);
            }
        }

        [Test]
        public void OldCallbacksAndPausedMediaCannotAdvanceANewRun()
        {
            var state = new LaunchSession();
            int old = state.Begin(LaunchMode.BlenderURL);
            int current = state.Begin(LaunchMode.AIURL);
            state.MarkLaunchReady(old); state.MarkDestinationReady(old); state.FailVideo(old, "late");
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Preparing));
            Assert.That(state.DestinationReady, Is.False);
            Assert.That(state.VideoFallback, Is.False);
            state.MarkLaunchReady(current); state.MarkVideoPrepared(current);
            Advance(state, 3.1);
            state.SetPaused(true);
            state.ObserveVideoFrame(current, 6);
            Advance(state, 60);
            Assert.That(state.SequenceTime, Is.EqualTo(3));
            Assert.That(state.VideoFirstFrame, Is.False);
            state.SetPaused(false);
            state.ObserveVideoFrame(current, 0);
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.PlayingVideo));
            state.Exit();
            state.CompleteVideo(current);
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Exited));
        }

        [Test]
        public void MissingDestinationHasBoundedRecoveryAndReloadIsNewSession()
        {
            var state = new LaunchSession();
            state.Begin(LaunchMode.InEngine); state.RequestSkip();
            Advance(state, 20.2);
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Failed));
            Assert.That(state.ControlsReady, Is.False);
            var reloaded = new LaunchSession();
            Assert.That(reloaded.Phase, Is.EqualTo(LaunchPhase.Idle));
            Assert.That(reloaded.HandoffCount, Is.Zero);
        }

        [Test]
        public void OrbitTimeoutStillAcceptsLaunchAfterFocusLoss()
        {
            var state = new LaunchSession();
            int failed = state.Begin(LaunchMode.InEngine);
            state.RequestSkip();
            Advance(state, LaunchSession.PrepareTimeout + 0.1);
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Failed));
            state.SetPaused(true);
            Assert.That(state.AtLaunchMenu, Is.True);
            Assert.That(state.Paused, Is.False, "The retry menu has no Resume button.");

            int retry = state.Begin(LaunchMode.InEngine);
            Assert.That(state.AtLaunchMenu, Is.False);
            state.MarkDestinationReady(failed);
            state.RequestSkip();
            Assert.That(state.TryCompleteHandoff(), Is.False);
            state.MarkDestinationReady(retry);
            Assert.That(state.TryCompleteHandoff(), Is.True);
            Assert.That(state.HandoffCount, Is.EqualTo(1));
        }

        [Test]
        public void EndCallbackDuringPauseWaitsAndRepeatedCompletionCannotRepeatHandoff()
        {
            var state = new LaunchSession();
            int run = state.Begin(LaunchMode.BlenderURL);
            state.MarkLaunchReady(run); state.MarkDestinationReady(run); state.MarkVideoPrepared(run);
            Advance(state, 3.1);
            state.ObserveVideoFrame(run, 2);
            state.SetPaused(true);
            state.CompleteVideo(run);
            Assert.That(state.SequenceTime, Is.EqualTo(5));
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.PlayingVideo));
            state.SetPaused(false);
            state.Tick(0.01);
            Assert.That(state.SequenceTime, Is.GreaterThanOrEqualTo(10));
            state.RequestSkip();
            Assert.That(state.TryCompleteHandoff(), Is.True);
            state.CompleteVideo(run); state.MarkVideoPrepared(run); state.RequestSkip();
            Assert.That(state.HandoffCount, Is.EqualTo(1));
            Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Flight));
        }

        [Test]
        public void MediaClockAtOrBeyondEndEntersLiveEndingBeforeLateEndCallback()
        {
            foreach (double mediaEnd in new[] { 7.0, 7.2 })
            {
                var state = new LaunchSession();
                int run = state.Begin(LaunchMode.BlenderURL);
                state.MarkLaunchReady(run); state.MarkDestinationReady(run); state.MarkVideoPrepared(run);
                Advance(state, 3.1);
                state.ObserveVideoFrame(run, 0.1);
                state.ObserveVideoTime(run, 6.9);
                state.ObserveVideoTime(run, mediaEnd);
                Assert.That(state.Phase, Is.EqualTo(LaunchPhase.Timeline), "Media polling can reach the end before loopPointReached.");
                Assert.That(state.SequenceTime, Is.EqualTo(10));
                Assert.That(state.VideoFallback, Is.False);
                state.CompleteVideo(run);
                Assert.That(state.TryCompleteHandoff(), Is.False, "The protected live ending must still run.");
                Advance(state, 2.1);
                Assert.That(state.TryCompleteHandoff(), Is.True);
                state.CompleteVideo(run);
                Assert.That(state.TryCompleteHandoff(), Is.False);
                Assert.That(state.HandoffCount, Is.EqualTo(1));
            }
        }
    }
}
