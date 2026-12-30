#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using SpaceDragon.Traversal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace SpaceDragon.Playground
{
    /// <summary>
    /// Opt-in Windows rehearsal. Only a virtual pad drives play. Game.Update still owns
    /// input, simulation, camera and sound. Use the store seam to leave real saves alone.
    /// </summary>
    public sealed class Phase0LukeReview : MonoBehaviour, IPlaygroundStore
    {
        readonly Dictionary<string, string> saves = new Dictionary<string, string>();
        public string Read(string key) => saves.TryGetValue(key, out var value) ? value : "";
        public void Write(string key, string value) => saves[key] = value;
        public void Flush() { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-phase0Luke") < 0) return;
            if (FindAnyObjectByType<Phase0LukeReview>() != null) return;
            var park = FindAnyObjectByType<PlaygroundGame>();
            var arena = FindAnyObjectByType<ArenaGame>();
            if (park == null && arena == null) return;
            if (arena != null ? arena.Session == null : park.Session == null)
            {
                Debug.LogError("[Phase0Luke] FAIL game session did not initialize in Awake");
                Application.Quit(1);
                return;
            }
            var driver = new GameObject("Phase 0 virtual pad").AddComponent<Phase0LukeReview>();
            driver.park = park;
            driver.arena = arena;
            driver.relay = FindAnyObjectByType<RelayRunDistrict>();
            if (arena != null) arena.UseStore(driver);
            else park.UseStore(driver);
            driver.view = Camera.main;
            var args = Environment.GetCommandLineArgs();
            int motion = Array.IndexOf(args, "-playgroundMotion");
            if (park != null && driver.relay == null && arena == null && motion >= 0)
            {
                var mode = motion + 1 < args.Length ? args[motion + 1] : "";
                if (mode != "on" && mode != "off")
                {
                    Debug.LogError("[Phase0Luke] FAIL expected -playgroundMotion on or off");
                    Application.Quit(1);
                    return;
                }
                driver.motionCheck = true;
                PlaygroundSession.SmoothSteps = PlaygroundSession.SmoothShown = mode == "on";
                if (Array.IndexOf(args, "-phase0Film") >= 0) park.MotionFilmStep = 1f / 30;
                Debug.Log($"[Phase0Luke] PG-03 smoothing={mode} filmStep={park.MotionFilmStep:R}");
            }
            // Keep just the virtual pad available if Windows changes focus during a run.
            InputSystem.RegisterLayout(@"{""name"":""Phase0LukePad"",""extend"":""Gamepad"",""runInBackground"":""enabled""}");
            driver.pad = (Gamepad)InputSystem.AddDevice("Phase0LukePad");
            driver.route = driver.Run().GetEnumerator();
        }

        PlaygroundGame park;
        ArenaGame arena;
        RelayRunDistrict relay;
        Camera view;
        Gamepad pad;
        IEnumerator<GamepadState> route;
        HeroState Hero => arena != null ? arena.Session.State.hero : park.Session.Hero;
        HeroEvent movement;
        ArenaEvent fight;
        double time;
        int failed;
        bool missed, sprint, walked, firstBridge, secondBridge;
        float minFov = 180, maxFov;
        string segment = "transition";
        bool testingPause;
        bool motionCheck;
        double nextPauseCheck, resumeWait;
        int resumeFrames;

        void OnApplicationFocus(bool focused)
        {
            if (!focused) nextPauseCheck = 0;
        }

        // Relay pauses itself on focus loss. Resume with a real button edge and re-send
        // the interrupted input before advancing the route or its waypoint deadlines.
        bool RecoverRelayPause()
        {
            if (relay == null || testingPause || (resumeFrames == 0 && time < nextPauseCheck)) return false;
            nextPauseCheck = time + .25;
            if (park.Snapshot().paused)
            {
                if (resumeFrames == 0)
                {
                    Debug.Log("[Phase0Luke] Resuming unexpected Relay pause during " + segment);
                    Debug.Log("[P0] SEGMENT pause");
                }
                resumeWait += Time.unscaledDeltaTime;
                if (resumeWait > 3)
                {
                    Check(false, "Relay remained paused after Start input");
                    Application.Quit(1);
                    return true;
                }
                var input = new GamepadState();
                if (resumeFrames++ % 2 == 0) input = input.WithButton(GamepadButton.Start);
                InputSystem.QueueStateEvent(pad, input);
                return true;
            }
            if (resumeFrames == 0) return false;
            resumeFrames = 0;
            resumeWait = 0;
            Segment(segment);
            InputSystem.QueueStateEvent(pad, route.Current);
            return true;
        }

        void LateUpdate()
        {
            if (route == null || RecoverRelayPause()) return;
            time += motionCheck && park.MotionFilmStep > 0 ? park.MotionFilmStep :
                Math.Min(Time.unscaledDeltaTime, TraversalTuning.MaxFrameSeconds);
            var hero = Hero;
            double speed = Math.Sqrt(hero.vx * hero.vx + hero.vz * hero.vz);
            walked |= hero.mode == HeroMode.Ground && !hero.powerHeld && speed > 1;
            sprint |= hero.mode == HeroMode.Ground && hero.powerHeld && speed > 6;
            if (arena == null)
                missed |= hero.mode == HeroMode.Air && hero.powerHeld && hero.airTime > .18 && park.Session.CandidateAnchorId == "";
            firstBridge |= hero.tetherId == "tram-1";
            secondBridge |= hero.tetherId == "tram-2";
            movement |= arena != null ? arena.Session.FrameHeroEvents : park.Session.FrameEvents;
            if (arena != null) fight |= arena.Session.FrameEvents;
            minFov = Mathf.Min(minFov, view.fieldOfView);
            maxFov = Mathf.Max(maxFov, view.fieldOfView);
            if (route.MoveNext()) InputSystem.QueueStateEvent(pad, route.Current);
            else
            {
                route.Dispose();
                route = null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                Debug.Log($"[Phase0Luke] failures={failed} movement={movement} arena={fight} fov={minFov:F1}..{maxFov:F1}");
                Debug.Log("[P0] DONE");
            }
        }

        // Restore via the real scene/load path, keeping only this pad and its isolated save across the cut.
        void SummitLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= SummitLoaded;
            park = FindAnyObjectByType<PlaygroundGame>();
            relay = FindAnyObjectByType<RelayRunDistrict>();
            park.UseStore(this);
            view = Camera.main;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= SummitLoaded;
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
        }

        void Check(bool ok, string name)
        {
            if (!ok) failed++;
            Debug.Log($"[Phase0Luke] {(ok ? "PASS" : "FAIL")} {name} t={time:F2} at={Hero.x:F1},{Hero.y:F1},{Hero.z:F1}");
        }

        void Segment(string name)
        {
            segment = name;
            Debug.Log("[P0] SEGMENT " + name);
        }
        bool Saw(HeroEvent events) => (movement & events) == events;
        bool Saw(ArenaEvent events) => (fight & events) == events;

        IEnumerable<GamepadState> Run()
        {
            while (time < .6) yield return default;
            Debug.Log("[P0] READY");
            Check(arena != null ? arena.Snapshot().avatarBound : park.Snapshot().avatarBound, "stand-in bound");
            var args = Environment.GetCommandLineArgs();
            int request = Array.IndexOf(args, "-arenaGuardCheck");
            if (arena != null && request >= 0 && request + 1 < args.Length)
            {
                foreach (var input in GuardChecks(args[request + 1])) yield return input;
                Application.Quit(failed == 0 ? 0 : 1);
                yield break;
            }
            var tour = arena != null ? Arena() : relay != null ? District() : Playground();
            foreach (var input in tour) yield return input;
            Check(maxFov - minFov > 2, "speed-dependent camera response");
        }

        // Convert a direction on the ground into a camera-relative stick. No camera or state writes.
        GamepadState Move(double dx, double dz, bool power = false, bool jump = false, double pace = 1)
        {
            var f = view.transform.forward;
            var axis = new Vector2((float)(dx * f.z - dz * f.x), (float)(dx * f.x + dz * f.z));
            var input = new GamepadState { leftStick = axis.normalized * (float)pace, rightTrigger = power ? 1 : 0 };
            return jump ? input.WithButton(GamepadButton.South) : input;
        }

        IEnumerable<GamepadState> Toward(double x, double z, double limit, bool power = false, double pace = 1)
        {
            double end = time + limit;
            while (time < end)
            {
                double dx = x - Hero.x, dz = z - Hero.z;
                double distance = Math.Sqrt(dx * dx + dz * dz);
                if (distance < .26) yield break;
                yield return Move(dx, dz, power && distance > 1.8 && Hero.mode == HeroMode.Ground, false, Math.Min(pace, .2 + distance * .6));
            }
            Check(false, $"waypoint {x},{z}");
        }

        // Turn with the right stick while standing still.
        IEnumerable<GamepadState> Face(double x, double z)
        {
            double end = time + 3;
            while (time < end)
            {
                var f = view.transform.forward;
                double error = Math.Atan2(x * f.z - z * f.x, x * f.x + z * f.z);
                if (Math.Abs(error) < .035) yield break;
                yield return new GamepadState { rightStick = new Vector2((float)(Math.Sign(error) * Math.Min(.78, .15 + Math.Abs(error))), 0) };
            }
        }

        // Match the axes used by ReadControls even when the camera boom
        // shortens near a wall. Drive the virtual pad, never the hero pose.
        GamepadState LawnStick(double x, double z, double pace, bool jump = false, bool power = false)
        {
            double c = Math.Cos(park.ReviewYaw), s = Math.Sin(park.ReviewYaw);
            var stick = new Vector2((float)(x * c - z * s), (float)(x * s + z * c));
            var input = new GamepadState { leftStick = stick.normalized * (float)pace, rightTrigger = power ? 1 : 0 };
            return jump ? input.WithButton(GamepadButton.South) : input;
        }

        IEnumerable<GamepadState> LawnWalk(double x, double z)
        {
            double stop = time + 6;
            while (time < stop)
            {
                double dx = x - Hero.x, dz = z - Hero.z;
                double gap = Math.Sqrt(dx * dx + dz * dz);
                if (gap < .05) break;
                yield return LawnStick(dx, dz, Math.Min(.72, .22 + gap * .45));
            }
            for (double until = time + .4; time < until;) yield return default;
            Check(Math.Abs(Hero.x - x) < .14 && Math.Abs(Hero.z - z) < .14, $"lawn waypoint {x},{z}");
        }

        IEnumerable<GamepadState> MotionTour()
        {
            double start = time;
            Segment("house");
            foreach (var target in new[] { (-2d, 0d), (1d, 0d), (1d, 2d), (6d, 2d) })
                foreach (var input in LawnWalk(target.Item1, target.Item2)) yield return input;
            Segment("kerb");
            foreach (double z in new[] { 4.0, .85, 4.0 })
            {
                bool step = false;
                foreach (var input in LawnWalk(6, z))
                {
                    step |= Hero.groundId == "trampoline-step";
                    yield return input;
                }
                Check(step, z > 2 ? "north across raised step" : "south across raised step");
            }
            foreach (var input in Face(0, -1)) yield return input;
            Segment("swing");
            bool nearPalm = false, farPalm = false;
            float grip = 0;
            for (double launch = time; time - launch < 4;)
            {
                double t = time - launch;
                yield return LawnStick(t >= 3.25 ? -1 : 0, t < 3.25 ? -1 : 0, 1,
                    t >= .75 && t < 1, t < .65 || (t >= .95 && t < 3.25));
                if (Hero.tetherId.Length == 0) continue;
                nearPalm |= Hero.tetherId == "palm-shore-south";
                farPalm |= nearPalm && Hero.tetherId == "palm-shore-far-south";
                grip = Mathf.Max(grip, park.GripError);
            }
            Check(nearPalm && farPalm && Saw(HeroEvent.Land) && !Saw(HeroEvent.Catch), "south palm to far palm and land");
            Check(grip < .001f, $"tether grip gap {grip:R} m");
            Segment("shore");
            foreach (var input in Toward(15, -10, 6)) yield return input;
            foreach (var input in Toward(14, .35, 6)) yield return input;
            Segment("dock");
            for (int lap = 0; time - start < 61; lap++)
            {
                int direction = lap % 2 == 0 ? 1 : -1;
                foreach (var input in Face(direction, 0)) yield return input;
                foreach (var input in Toward(direction == 1 ? 38 : 13, .35, 9, lap % 3 == 0))
                    yield return input;
            }
        }

        IEnumerable<GamepadState> Playground()
        {
            if (motionCheck)
            {
                foreach (var input in MotionTour()) yield return input;
                yield break;
            }
            Segment("house");
            foreach (var input in Toward(-2, -.4, 3, pace: .5)) yield return input;
            foreach (var input in Face(-1, .5)) yield return input;
            foreach (var input in Toward(-4, -.1, 3, pace: .54)) yield return input;
            // Try to tether under the living-room ceiling with no clear sight to a mast.
            for (double end = time + .75; time < end;) yield return Move(0, 0, true, true);
            Check(missed, "airborne tether input with no eligible anchor");
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(1, 0, 4, pace: .62)) yield return input;
            Segment("yard");
            foreach (var input in Face(0, -1)) yield return input;
            foreach (var input in Toward(.65, -4, 4)) yield return input;
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(3.5, -4, 4, pace: .65)) yield return input;
            foreach (var input in Toward(7.7, -4, 4)) yield return input;
            foreach (var input in Face(0, 1)) yield return input;
            foreach (var input in Toward(7.7, .4, 4)) yield return input;
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(12, .4, 4, true)) yield return input;
            Segment("dock");
            // Alternate held tethers with deliberate early releases; turn around on the pier.
            for (int lap = 0; lap < 2; lap++)
            {
                foreach (int dir in new[] { 1, -1 })
                {
                    foreach (var input in Face(dir, 0)) yield return input;
                    for (double start = time; time - start < 1.35;)
                        yield return Move(dir, -.07 * Hero.z, time - start < (lap == 0 ? .84 : 1.14), time - start > .13);
                    foreach (var input in Toward(dir == 1 ? 38 : 12, 0, 9, lap == 1)) yield return input;
                    if (dir == 1)
                    {
                        for (double start = time; time - start < 1.7;)
                            yield return Move(0, 0, false, time - start < .25 || time - start > .44 && time - start < .7);
                    }
                }
            }
            Check(walked && sprint, "walk and sprint");
            Check(Saw(HeroEvent.Jump | HeroEvent.Hop | HeroEvent.Attach | HeroEvent.Release | HeroEvent.Land), "jump, hop, swing, release and land");
            Segment("shore");
            foreach (var input in Face(0, -1)) yield return input;
            foreach (var input in Toward(12.2, -6, 4)) yield return input;
            foreach (var input in Toward(10, -23, 6, true)) yield return input;
            foreach (var input in Face(0, 1)) yield return input;
            for (double start = time; time - start < 1.5;) yield return Move(0, 1, time - start < 1.1, true);
            foreach (var input in Toward(11.7, .4, 9)) yield return input;
            foreach (var input in Toward(11.4, 11, 6, pace: .72)) yield return input;
            foreach (var input in Face(0, -1)) yield return input;
            foreach (var input in Toward(11.7, .4, 6)) yield return input;
            foreach (var input in Face(-1, 0)) yield return input;
            foreach (var input in Toward(7, .4, 5, pace: .65)) yield return input;
            foreach (var input in Toward(5.3, 1.65, 4)) yield return input;
            Segment("roof");
            for (double start = time; time - start < 1.6;) yield return Move(-1, .2, true, true);
            foreach (var input in Toward(-6, 3, 4)) yield return input;
            Check(Hero.groundId.StartsWith("home-roof", StringComparison.Ordinal) && park.Session.IsCollected("spark-04"), "landed on the house roof");
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(1.4, 1.65, 4)) yield return input;
            foreach (var input in Face(-1, 0)) yield return input;
            foreach (var input in Toward(1.4, 0, 3)) yield return input;
            foreach (var input in Toward(-2, 0, 4, pace: .6)) yield return input;
            Check(Hero.groundId == "home-floor" && park.Session.SparkCount > 0, $"home with {park.Session.SparkCount} sparks");
        }

        // Staged starts match ArenaSmoothnessTests. Use real gamepad input for every press and dodge.
        IEnumerable<GamepadState> GuardChecks(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            var game = arena.Session;
            Application.runInBackground = true;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            foreach (int hz in new[] { 30, 60, 240 })
            {
                arena.ReviewHz = hz;
                game.Restore("");
                for (int i = 0; i < hz / 2; ++i) yield return default;
                yield return new GamepadState().WithButton(GamepadButton.DpadRight);
                Check(arena.DomeVisible, "dome on dpad press, simulated " + hz + " Hz");
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "dome-" + hz + ".png"));
                int frames = 0;
                while (arena.DomeVisible && frames <= hz)
                {
                    ++frames;
                    yield return default;
                }
                Check(frames * 5 == hz * 3, $"dome {frames} frames at simulated {hz} Hz");
            }
            arena.ReviewHz = 0;
            foreach (int sync in new[] { 1, 0 })
            foreach (string action in new[] { "dodge", "stand", "block" })
            {
                QualitySettings.vSyncCount = sync;
                game.Restore("");
                for (double until = time + .7; time < until;) yield return default;
                game.State.hero = HeroSimulation.Create(game.Layout.world, -4, 8.4, 0);
                string label = $"vsync-{sync}-{action}";
                double elapsed = 0;
                int samples = 0;
                bool committed = false;
                for (double until = time + 6; time < until;)
                {
                    yield return default;
                    var robot = game.State.FindRobot("ring-iguana-a");
                    ++samples;
                    elapsed += Time.unscaledDeltaTime;
                    if (robot.mode == RobotMode.Windup && robot.timer <= game.Layout.Profile(RobotKind.Iguana).windup * .4)
                    {
                        committed = true;
                        break;
                    }
                }
                Check(committed, $"{label} committed, {samples / elapsed:F1} fps at {Screen.currentResolution.refreshRateRatio.value:F1} Hz");
                bool struck = false;
                double nextShot = 0;
                for (double start = time; time - start < 1;)
                {
                    var input = action == "dodge" && time - start < .5 ? Move(1, 0) : default;
                    if (action == "block" && time == start) input = input.WithButton(GamepadButton.DpadRight);
                    yield return input;
                    struck |= game.State.FindRobot("ring-iguana-a").mode == RobotMode.Strike;
                    if (time - start >= nextShot && nextShot < .65)
                    {
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, label + "-" + Mathf.RoundToInt((float)(time - start) * 1000).ToString("D4") + ".png"));
                        nextShot += .10;
                    }
                }
                Check(struck && game.State.ringHits == (action == "stand" ? 1 : 0) && (action != "block" || game.PartySaves > 0),
                    $"{label} strike={struck} hits={game.State.ringHits} saves={game.PartySaves}");
            }
            for (double until = time + .5; time < until;) yield return default;
        }

        IEnumerable<GamepadState> Arena()
        {
            var game = arena.Session;
            Segment("hub");
            foreach (var input in Face(-1, -.6)) yield return input;
            foreach (var input in Face(0, 1)) yield return input;
            yield return new GamepadState().WithButton(GamepadButton.East);
            for (double end = time + 2.4; time < end;) yield return default;
            Check(Saw(ArenaEvent.Toss), "nearby free throw");
            Segment("course");
            foreach (var input in Face(-1, .6)) yield return input;
            foreach (var input in Toward(-16, -4, 7, true)) yield return input;
            foreach (var input in Face(-1, 0)) yield return input;
            foreach (var input in Toward(-22, -4, 6)) yield return input;
            Check(game.State.trial == TrialId.Course && Saw(HeroEvent.Climb | HeroEvent.Mantle) && game.State.progress.course.Count >= 2,
                "tower climb, mantle and two course sparks");
            foreach (var input in Face(0, 1)) yield return input;
            for (double start = time; time - start < 1.6;) yield return Move(0, 1, true, time - start > .25);
            foreach (var input in Toward(-18, 12, 5)) yield return input;
            Check(game.State.progress.course.Count >= 3, "perch swing and third course spark");
            foreach (var input in Face(.6, -1)) yield return input;
            foreach (var input in Toward(-17.2, 1, 5)) yield return input;
            foreach (var input in Toward(-12, -8, 6)) yield return input;
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(0, -8, 5)) yield return input;
            foreach (var input in Face(0, 1)) yield return input;

            // Wait for the first wave at the line, then sprint away from Dad for a stun.
            foreach (var input in Toward(0, -2, 5)) yield return input;
            Segment("ring");
            for (double end = time + 3; time < end && game.State.wave == 0;) yield return default;
            for (double end = time + 1.4; time < end && !Saw(ArenaEvent.Stun);)
            {
                var input = Move(0, 1, true);
                yield return game.Sidekick == SidekickAsk.Stun ? input.WithButton(GamepadButton.East) : input;
            }
            Check(Saw(ArenaEvent.Stun), "distant sidekick stun");
            double nextAction = time + .7;
            for (double start = time; time - start < 36 && game.State.progress.ringStars == 0;)
            {
                var state = game.State;
                bool ask = game.Sidekick == SidekickAsk.Oop && state.wave > 0;
                var input = new GamepadState();
                if (ask) input = input.WithButton(GamepadButton.East);
                else if (game.Action != ActionKind.None && time >= nextAction)
                {
                    input = input.WithButton(GamepadButton.West);
                    nextAction = time + .54;
                }
                else if (state.targetId.Length == 0 && state.oop == OopPhase.None && state.pounceId.Length == 0)
                {
                    double dx = -Hero.x, dz = 6 - Hero.z;
                    if (dx * dx + dz * dz > 1) input = Move(dx, dz);
                }
                yield return input;
            }
            Check(Saw(ArenaEvent.Toss | ArenaEvent.Hang | ArenaEvent.Dive), "nearby throw, hang and dive");
            Check(Saw(ArenaEvent.Wave | ArenaEvent.Resolve) && game.State.progress.ringBest == game.Layout.waves, $"ring takedown, best wave {game.State.progress.ringBest}");
            Segment("crossing");
            foreach (var input in Toward(0, -9, 7, true)) yield return input;
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(18.5, -10, 7, true)) yield return input;
            foreach (var input in Face(0, 1)) yield return input;

            Segment("stealth");
            foreach (var input in Toward(18.5, -4, 5, pace: .64)) yield return input;
            for (double end = time + 3; time < end && game.State.sidekick.mode != SidekickMode.Wait;) yield return default;
            Check(game.State.trial == TrialId.Stealth && game.State.sidekick.mode == SidekickMode.Wait
                && game.State.sidekick.z < -8 && game.Sidekick == SidekickAsk.None, "Dad waits outside stealth");
            for (double end = time + 13; time < end && !Saw(ArenaEvent.Quiet);)
            {
                var guard = game.State.FindRobot("yard-guard-a");
                var input = Move(guard.x - Hero.x, guard.z - Hero.z, pace: .55);
                yield return game.Action == ActionKind.Quiet ? input.WithButton(GamepadButton.West) : input;
            }
            Check(Saw(ArenaEvent.Quiet) && game.State.progress.quiet > 0, "quiet takedown");
            foreach (var input in Toward(19, 5.5, 6, pace: .7)) yield return input;
            foreach (var input in Toward(19, 11.7, 6, pace: .7)) yield return input;
            foreach (var input in Toward(19, 18, 6, pace: .7)) yield return input;
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(27.4, 17.4, 6, pace: .7)) yield return input;
            Check(game.State.vaultTaken, "existing yard pickup");
        }

        IEnumerable<GamepadState> District()
        {
            var game = park.Session;
            Segment("street");
            foreach (var input in Face(1, 0)) yield return input;
            foreach (var input in Toward(10, 0, 7, pace: .45)) yield return input;
            foreach (var input in Face(-1, 0)) yield return input;
            foreach (var input in Toward(0, 0, 7, pace: .45)) yield return input;
            foreach (var input in Face(0, 1)) yield return input;
            int crossing = 0;
            foreach (var spot in game.World.sparks)
            {
                if (spot.id == RelayRunData.Receiver) Segment("rooftop");
                for (double end = time + 17; time < end && !game.IsCollected(spot.id);)
                {
                    if ((Hero.z > 7 && crossing == 0) || (Hero.z > 39 && crossing == 1))
                    {
                        crossing++;
                        for (double start = time; time - start < 1.55;)
                            yield return Move(-Hero.x * .08, 1, time - start < 1.14, time - start > .14);
                    }
                    else yield return Move(spot.x - Hero.x, spot.z - Hero.z, pace: .56);
                }
                Check(game.IsCollected(spot.id), "collected " + spot.id);
            }
            Check(firstBridge && secondBridge && Saw(HeroEvent.Attach | HeroEvent.Release | HeroEvent.Climb | HeroEvent.Mantle),
                "both bridge swings and tower climb");
            if (!game.IsCollected(RelayRunData.Receiver)) yield break;
            Segment("transition");
            for (double end = time + 1.5; time < end;) yield return default;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += SummitLoaded;
            SceneManager.LoadScene(park.gameObject.scene.buildIndex);
            for (double end = time + 2; time < end;) yield return default;
            bool restored = park.Session != game && park.Session.SparkCount == 4 && park.Session.IsCollected(RelayRunData.Receiver)
                && Hero.groundId == "tower" && !relay.Aboard;
            Check(restored, "summit scene reload with all signals");
            if (!restored) yield break;
            for (int lap = 0; lap < 3; lap++)
            {
                var previous = relay.Flight;
                yield return new GamepadState().WithButton(GamepadButton.South);
                var flight = relay.Flight;
                bool boarded = flight != null && flight != previous && !flight.Finished;
                Check(boarded, lap == 0 ? "board at roof" : "replay");
                if (!boarded) yield break;
                Segment("flight");
                bool paused = false;
                for (double end = time + 18; time < end && !flight.Finished;)
                {
                    if (lap == 0 && !paused && flight.Passed == 2)
                    {
                        paused = true;
                        testingPause = true;
                        Segment("pause");
                        yield return new GamepadState().WithButton(GamepadButton.Start);
                        double z = flight.Z;
                        for (double until = time + 1.5; time < until;) yield return default;
                        Check(park.Snapshot().paused && z == flight.Z, "flight paused");
                        yield return new GamepadState().WithButton(GamepadButton.Start);
                        for (double until = time + .1; time < until && flight.Z == z;) yield return default;
                        Check(!park.Snapshot().paused && flight.Z < z, "flight resumed");
                        testingPause = false;
                        Segment("flight");
                    }
                    var target = RelayRunData.Gates[Math.Min(flight.Passed, RelayRunData.Gates.Length - 1)];
                    // On the middle run steer consistently away from every ring.
                    double x = lap == 1 ? (target.x >= 0 ? -5.6 : 5.6) : target.x;
                    var stick = new Vector2((float)((flight.X - x) * .58), (float)((target.y - flight.Y) * .64));
                    yield return new GamepadState { leftStick = Vector2.ClampMagnitude(stick, 1), rightTrigger = lap == 2 ? 1 : 0 };
                }
                Check(flight.Finished && relay.Best == RelayRunData.Gates.Length &&
                    (lap == 2 ? flight.Speed > 12 : flight.Hits == (lap == 1 ? 0 : RelayRunData.Gates.Length)),
                    $"home {lap + 1} with {flight.Hits} rings, best {relay.Best}, z={flight.Z:F2}, speed={flight.Speed:F1}, paused={park.Snapshot().paused}");
                if (!flight.Finished) yield break;
                Segment("transition");
                for (double end = time + 1.5; time < end;) yield return default;
            }
            string text = Read("space-dragon.relay-run.v1");
            var save = PlaygroundSession.Decode(text, out var status);
            bool best = Array.IndexOf(text.Split('\n'), "gates=" + RelayRunData.Gates.Length) >= 0;
            bool playground = saves.ContainsKey(PlaygroundGame.SaveKey) || saves.ContainsKey(PlaygroundGame.BackupKey);
            bool arenaTouched = saves.ContainsKey(ArenaGame.SaveKey) || saves.ContainsKey(ArenaGame.BackupKey);
            Check(status == PlaygroundSaveStatus.Restored && save.world == game.World.id && save.collected.Length == 4
                && best && !playground && !arenaTouched,
                $"separate relay practice save status={status} world={save?.world} signals={save?.collected.Length} bestSaved={best} playgroundTouched={playground} arenaTouched={arenaTouched}");
        }
    }
}
#endif
