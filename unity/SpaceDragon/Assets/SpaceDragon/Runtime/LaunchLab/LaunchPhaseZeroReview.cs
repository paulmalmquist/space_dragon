#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceDragon.LaunchLab
{
    // Opt-in native review only. Drive the existing launch menu actions and Input System
    // keyboard. Never seed a pose, write session state or synthesize video callbacks.
    public sealed partial class LaunchLabExperience
    {
        Keyboard reviewKeyboard;
        int reviewFailures;
        string reviewSegment;

        void StartPhaseZeroReview()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-phase0Route");
            if (index < 0 || index + 1 >= args.Length || args[index + 1] != "launch") return;
            StartCoroutine(ReviewLaunchAndOrbit());
        }

        void Segment(string name)
        {
            if (name == reviewSegment) return;
            reviewSegment = name;
            Debug.Log("[P0] SEGMENT " + name);
        }

        void CheckReview(bool ok, string test)
        {
            if (!ok) reviewFailures++;
            Debug.Log("[P0] " + (ok ? "PASS " : "FAIL ") + test);
        }

        void Keys(params Key[] keys) => InputSystem.QueueStateEvent(reviewKeyboard, new KeyboardState(keys));

        IEnumerator ReviewLaunchAndOrbit()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 30;
            while (initialized && !reflectionReady && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            CheckReview(initialized && reflectionReady, "launch.reflectionReady");
            if (!initialized || !reflectionReady) { Debug.Log("[P0] DONE"); yield break; }

            // Only the review keyboard stays enabled if another window takes focus.
            InputSystem.RegisterLayout(@"{""name"":""Phase0LaunchKeyboard"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            reviewKeyboard = (Keyboard)InputSystem.AddDevice("Phase0LaunchKeyboard");
            Keys();
            SetInterfaceHidden("true");
            SetSoundEnabled("true");
            Debug.Log("[P0] READY");
            Segment("transition");
            yield return null;

            StartLaunch();
            yield return WatchLaunch("live");
            CheckReview(launchCueTriggered && launchCuePlayed, "launch.soundCue");
            if (session.Phase == LaunchPhase.Flight)
            {
                yield return new WaitForSecondsRealtime(1.25f);
                ReturnToMenu();
                StartBlenderVideo();
                yield return WatchLaunch("insert");
                CheckReview(session.VideoPrepared && session.VideoFirstFrame && !session.VideoFallback &&
                            session.MediaTime > 6, "launch.blenderPlayback");
            }
            if (session.Phase == LaunchPhase.Flight)
            {
                yield return ReviewOrbit();
                Segment("transition");
                var saved = flight.Capture();
                ReplayCinematic();
                yield return WatchLaunch("replay", skip: true);
                CheckReview(replayRestored && SamePose(handoffPose, saved), "orbit.replayRestored");
                yield return new WaitForSecondsRealtime(1);
            }
            ReturnToMenu();
            StartVideoUrl("videos/__phase0_intentionally_missing__.mp4");
            yield return WatchLaunch("fallback", pause: true);
            CheckReview(session.VideoFallback && !session.VideoFirstFrame && session.Phase == LaunchPhase.Flight,
                "launch.missingMediaLiveRecovery");

            InputSystem.RemoveDevice(reviewKeyboard);
            Debug.Log("[P0] launchAndOrbit failures=" + reviewFailures);
            Debug.Log("[P0] DONE");
        }

        IEnumerator WatchLaunch(string name, bool skip = false, bool pause = false)
        {
            bool pausedOnce = false, requestedSkip = false;
            double deadline = Time.realtimeSinceStartupAsDouble + 90;
            while (session.Phase != LaunchPhase.Flight && session.Phase != LaunchPhase.Failed &&
                   Time.realtimeSinceStartupAsDouble < deadline)
            {
                if (session.Phase == LaunchPhase.PlayingVideo) Segment("launchVideo");
                else if (session.Phase == LaunchPhase.Timeline)
                    Segment(name == "live" ? "launchLive" : name == "insert" ? "launchBookends" : "transition");
                else Segment("transition");

                if (pause && !pausedOnce && session.SequenceTime > 1.25)
                {
                    pausedOnce = true;
                    Segment("pause");
                    double held = session.SequenceTime;
                    SetPaused(true);
                    yield return new WaitForSecondsRealtime(.6f);
                    CheckReview(session.Paused && session.SequenceTime == held, "launch.pause");
                    SetPaused(false);
                    CheckReview(!session.Paused, "launch.resume");
                }
                if (skip && !requestedSkip && session.SequenceTime > 1)
                {
                    requestedSkip = true;
                    Keys(Key.Space);
                    yield return null;
                    Keys();
                    yield return null;
                    bool usedSpace = session.SequenceTime == LaunchSession.Duration;
                    if (!usedSpace)
                    {
                        Debug.LogWarning("[P0] Space did not skip the replay. Trying the regular menu action.");
                        SkipCinematic();
                        yield return null;
                    }
                    CheckReview(session.SequenceTime == LaunchSession.Duration,
                        usedSpace ? "launch.earlySkip.space" : "launch.earlySkip.menu");
                }
                if (session.Phase == LaunchPhase.Flight) break;
                yield return null;
            }

            Segment("transition");
            yield return null; // Control re-arms after a neutral input, never on the cut.
            yield return null;
            Debug.Log("[P0] HANDOFF " + name + " " + CaptureSnapshotJson());
            CheckReview(session.Phase == LaunchPhase.Flight && session.HandoffCount == 1 &&
                        session.SequenceTime == LaunchSession.Duration && session.DestinationReady &&
                        orbitLoaded && session.ControlsReady, "orbit.singleHandoff." + name);
            CheckReview(handoffPose != null && handoffPositionError <= .01f && handoffCameraError <= .05f &&
                        handoffRotationError <= .1f && handoffVelocityError <= .001f, "orbit.continuity." + name);
        }

        IEnumerator ReviewOrbit()
        {
            var start = flight.Capture();
            float maxSpeed = 0, maxBank = 0, minBank = 0;
            int previousStep = -1;
            Segment("orbitFlight");
            double began = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - began < 62)
            {
                double t = (Time.realtimeSinceStartupAsDouble - began) % 16;
                int step = t < 1.4 ? 0 : t < 3.2 ? 1 : t < 5 ? 2 : t < 6.4 ? 3 : t < 8.5 ? 4 :
                    t < 10 ? 5 : t < 12 ? 6 : t < 14 ? 7 : 8;
                if (step != previousStep)
                {
                    switch (step)
                    {
                        case 0: Keys(Key.D); break;
                        case 1: Keys(Key.LeftShift); break;
                        case 2: Keys(Key.D, Key.S); break;
                        case 3: Keys(); break;
                        case 4: Keys(Key.A); break;
                        case 5: Keys(Key.W, Key.LeftShift); break;
                        case 6: Keys(Key.A, Key.LeftShift); break;
                        case 7: Keys(Key.D); break;
                        default: Keys(); break;
                    }
                    previousStep = step;
                }
                maxSpeed = Mathf.Max(maxSpeed, flight.Velocity.magnitude);
                maxBank = Mathf.Max(maxBank, flight.Bank);
                minBank = Mathf.Min(minBank, flight.Bank);
                yield return null;
            }
            Keys();
            Segment("pause");
            Debug.Log($"[P0] ORBIT bank={minBank:F2}..{maxBank:F2} speed={maxSpeed:F2} recoveries={flight.CollisionRecoveries}");
            CheckReview(maxBank > 10 && minBank < -10 && Vector3.Distance(start.position, gameplayRoot.position) > 3,
                "orbit.steering");
            CheckReview(maxSpeed > 45, "orbit.boost");
            var held = flight.Capture();
            SetPaused(true);
            yield return new WaitForSecondsRealtime(.6f);
            CheckReview(session.Paused && SamePose(held, flight.Capture()), "orbit.pause");
            SetPaused(false);
            yield return null;
            yield return null;
            CheckReview(session.ControlsReady && flight.AnimationTime > held.animationTime, "orbit.resume");
        }

        static bool SamePose(LaunchFlightSnapshot a, LaunchFlightSnapshot b) =>
            a != null && b != null && Vector3.Distance(a.position, b.position) < .0001f &&
            Vector3.Distance(a.velocity, b.velocity) < .0001f && Vector3.Distance(a.cameraPosition, b.cameraPosition) < .0001f &&
            Quaternion.Angle(a.rotation, b.rotation) < .01f && Quaternion.Angle(a.cameraRotation, b.cameraRotation) < .01f &&
            Mathf.Abs(a.bank - b.bank) < .0001f && Mathf.Abs(a.cameraFov - b.cameraFov) < .0001f &&
            Mathf.Abs(a.animationTime - b.animationTime) < .0001f;
    }
}
#endif
