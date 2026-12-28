#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        // Review-only. "-phase0Route clip" flies a fixed FlightPath, one path frame per game
        // frame, for the before-and-after build clip. With "-phase0Film" the probe fixes the
        // step at 30 fps, so the old and the new build get the same inputs at the same game
        // times. Input goes through the ordinary keyboard and mouse path, as in FlyPhaseZero.
        // "-phase0Path FILE" replays a recorded path instead of the built-in choreography.
        static FlightPath ClipPath(string[] args)
        {
            int index = Array.IndexOf(args, "-phase0Path");
            if (index < 0 || index + 1 >= args.Length) return FlightPath.Choreography();
            return FlightPath.Parse(File.ReadAllText(args[index + 1]));
        }

        // Fixed frame counts, never real-time waits, so the same frame starts the path.
        const int ClipSettleFrames = 23;
        bool filmBoarding;
        Keyboard boardingPilotKeys;
        float BoardingPilotDelta => filmBoarding ? 1f / 60 : Time.unscaledDeltaTime;

        // -phase0Route boarding. Run the same input pilot capped, uncapped or at
        // the film clock. No health, positioning, lock or enemy fixtures.
        IEnumerator FlyBoarding(bool uncapped)
        {
            bool film = Time.captureDeltaTime > 0;
            filmBoarding = film;
            Application.targetFrameRate = uncapped ? -1 : 60;
            var trace = new List<BoardingFrame>(film ? 3900 : 65536);
            var route = new BoardingClipRoute();
            InputSystem.RegisterLayout(@"{""name"":""BoardingKeyboard"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""BoardingMouse"",""extend"":""Mouse"",""runInBackground"":""enabled""}");
            var keyboard = (Keyboard)InputSystem.AddDevice("BoardingKeyboard");
            boardingPilotKeys = keyboard;
            var mouse = (Mouse)InputSystem.AddDevice("BoardingMouse");
            var deploy = new KeyboardState(Key.B);
            var work = new KeyboardState(Key.Space);
            var roll = new KeyboardState(Key.Q);
            var assist = new KeyboardState(Key.F1);
            try
            {
                SetSoundEnabled("true");
                yield return null;
                if (!MouseAimMode) SetMouseMode();
                // Establish the capture clock after the player window has opened.
                // Timed runs must stay on the ordinary, uncaptured player clock.
                if (film) Time.captureDeltaTime = Time.fixedDeltaTime = 1f / 60;
                for (float t = 0; t < .75f; t += BoardingPilotDelta) yield return null;
                Debug.Log("[P0] READY");
                Debug.Log("[P0] SEGMENT boarding");
                double time = 0, settled = 0, nextRoll = 0;
                bool helped = false;
                while (time < 61)
                {
                    if (Paused) TogglePause();
                    var enemy = boarding.Outside ? BoardingEnemy(boarding.TargetId) : null;
                    if (!boarding.Outside)
                        foreach (var candidate in enemies)
                            if (!candidate.Dead) { enemy = candidate; break; }
                    var pointer = new Vector2(.5f * Screen.width, .5f * Screen.height);
                    if (!boarding.Outside && enemy != null)
                    {
                        var p = gameCamera.WorldToViewportPoint(enemy.Position);
                        pointer = new Vector2(p.x * Screen.width, p.y * Screen.height);
                    }
                    bool locked = combatArmed && enemy != null && Tactics.HasConfirmedLock && Tactics.LockedTargetId == enemy.Id;
                    float gap = enemy != null ? Vector3.Distance(boarding.Position, enemy.Position) : 0;
                    var action = route.Next(boarding, locked, gap);
                    var state = default(KeyboardState);
                    if (comeback.Active) state = assist;
                    else if (action == BoardingClipAction.Deploy || action == BoardingClipAction.Recall) state = deploy;
                    // A focus loss disarms held inputs until a release. Honour it,
                    // then press again instead of waiting for auto-help.
                    else if (action == BoardingClipAction.Work && combatArmed) state = work;
                    else if (route.Complete && settled >= 1.5 && time >= nextRoll && Flight.EvasionEnergy >= 50)
                    {
                        // Defend the dragon through the rest of the timed minute.
                        state = roll;
                        nextRoll = time + 3;
                    }
                    InputSystem.QueueStateEvent(keyboard, state);
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                    yield return null;
                    trace.Add(new BoardingFrame(this, action));
                    helped |= boarding.Helped;
                    time += BoardingPilotDelta;
                    if (route.Complete) settled += BoardingPilotDelta;
                    if (film && settled >= 1.5) break;
                }
                Debug.Log("[P0] SEGMENT transition");
                Debug.Log($"[P0] BOARDING complete={route.Complete} recalled={route.Recalled} runs={boarding.Runs} " +
                    $"dismantles={boarding.Dismantles} kills={enemiesDestroyed} phase={boarding.Phase} cap={Application.targetFrameRate} " +
                    $"helped={helped} capture={Time.captureDeltaTime}");
                string folder = Environment.GetEnvironmentVariable("SD_PHASE0_OUTPUT");
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                    BoardingFrame.Save(Path.Combine(folder, "boarding.csv"), trace);
                Debug.Log("[P0] DONE");
            }
            finally
            {
                boardingPilotKeys = null;
                filmBoarding = false;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        // Store value types during measurement. Format rows and write once the
        // timed segment has ended. Film I/O is never active for a timed run.
        float boardingCameraStep;
        readonly struct BoardingFrame
        {
            readonly float dt, weight, progress;
            readonly Vector3 camera, rendered, viewport;
            readonly BoardingPhase phase;
            readonly BoardingClipAction action;
            readonly int runs, dismantles, kills;
            readonly bool active;

            public BoardingFrame(DogfightEncounter game, BoardingClipAction command)
            {
                dt = game.boardingCameraStep;
                camera = game.boardingCamera.Position;
                rendered = game.gameCamera.transform.position;
                viewport = game.gameCamera.WorldToViewportPoint(game.boardingSuit.position);
                weight = game.boardingCamera.Weight;
                progress = game.boarding.Progress;
                phase = game.boarding.Phase;
                runs = game.boarding.Runs;
                dismantles = game.boarding.Dismantles;
                kills = game.enemiesDestroyed;
                active = !game.Paused && !game.Dead && !game.Won && !game.Quiet;
                action = command;
            }

            public static void Save(string path, List<BoardingFrame> frames)
            {
                using var output = new StreamWriter(path, false);
                output.WriteLine("dt,x,y,z,weight,phase,progress,runs,dismantles,kills,active,command,renderX,renderY,renderZ,suitU,suitV,suitDepth");
                foreach (var f in frames)
                    output.WriteLine(FormattableString.Invariant(
                        $"{f.dt:R},{f.camera.x:R},{f.camera.y:R},{f.camera.z:R},{f.weight:R},{f.phase},{f.progress:R},{f.runs},{f.dismantles},{f.kills},{(f.active ? 1 : 0)},{f.action},{f.rendered.x:R},{f.rendered.y:R},{f.rendered.z:R},{f.viewport.x:R},{f.viewport.y:R},{f.viewport.z:R}"));
            }
        }

        IEnumerator FlyClipPath(FlightPath path)
        {
            InputSystem.RegisterLayout(@"{""name"":""Phase0ClipKeyboard"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""Phase0ClipMouse"",""extend"":""Mouse"",""runInBackground"":""enabled""}");
            var keyboard = (Keyboard)InputSystem.AddDevice("Phase0ClipKeyboard");
            var mouse = (Mouse)InputSystem.AddDevice("Phase0ClipMouse");
            var keys = new List<Key>(8);
            SetSoundEnabled("true");
            yield return null;
            if (!MouseAimMode) SetMouseMode();
            for (int i = 0; i < ClipSettleFrames; i++) yield return null;
            Debug.Log("[P0] READY");
            Debug.Log("[P0] SEGMENT clip");
            Debug.Log("[P0] CLIP path=" + path.Fingerprint() + " frames=" + path.Length + " fps=" + FlightPath.FramesPerSecond +
                      " step=" + Time.captureDeltaTime.ToString("F5", System.Globalization.CultureInfo.InvariantCulture));
            int restarts = 0;
            for (int frame = 0; frame < path.Length; frame++)
            {
                if (Paused) TogglePause();
                if (Dead || Won)
                {
                    // Keep filming: a crash is part of what changed between builds.
                    Debug.Log("[P0] CLIP restart frame=" + frame + " " + SnapshotJson());
                    RestartEncounter();
                    restarts++;
                }
                var p = path.At(frame);
                keys.Clear();
                if (p.Turn != 0) keys.Add(p.Turn > 0 ? Key.RightArrow : Key.LeftArrow);
                if (p.Pitch != 0) keys.Add(p.Pitch > 0 ? Key.UpArrow : Key.DownArrow);
                if (p.Roll != 0) keys.Add(p.Roll > 0 ? Key.E : Key.Q);
                if (p.Boost) keys.Add(Key.LeftShift);
                if (p.Brake) keys.Add(Key.B);
                if (p.Breath) keys.Add(Key.Space);
                if (p.Missile) keys.Add(Key.Enter);
                if (p.Wingman) keys.Add(Key.T);
                var pointer = new Vector2((p.AimX / 1000f + 1) * .5f * Screen.width, (p.AimY / 1000f + 1) * .5f * Screen.height);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = (ushort)(p.Fire ? 1 : 0) });
                yield return null;
                if (frame % (FlightPath.FramesPerSecond * 5) == 0)
                    Debug.Log($"[P0] CLIP frame={frame} runs={restarts + 1} wave={waveState.Index + 1} lasers={laserBeamsFired} " +
                              $"hits={ordinaryHits} rolls={Flight.RollSerial} boost={Flight.Boosting} kills={enemiesDestroyed}");
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(mouse, new MouseState());
            Debug.Log("[P0] SEGMENT transition");
            Debug.Log("[P0] CLIP final restarts=" + restarts + " " + SnapshotJson());
            yield return null;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            Debug.Log("[P0] DONE");
        }

        // "-phase0RecordPath FILE" with the ordinary "-phase0Route dogfight" pilot saves what
        // it pressed each frame, so a good reactive flight can become the next clip path.
        List<PathFrame> recordedPath;
        string recordPathFile;

        void BeginPathRecording(string[] args)
        {
            int index = Array.IndexOf(args, "-phase0RecordPath");
            if (index < 0 || index + 1 >= args.Length) return;
            recordPathFile = args[index + 1];
            recordedPath = new List<PathFrame>(64 * 60);
        }

        void RecordPathFrame(List<Key> keys, Vector2 pointer, bool fire)
        {
            if (recordedPath == null) return;
            recordedPath.Add(new PathFrame
            {
                Turn = (sbyte)(keys.Contains(Key.RightArrow) ? 1 : keys.Contains(Key.LeftArrow) ? -1 : 0),
                Pitch = (sbyte)(keys.Contains(Key.UpArrow) ? 1 : keys.Contains(Key.DownArrow) ? -1 : 0),
                Roll = (sbyte)(keys.Contains(Key.E) ? 1 : keys.Contains(Key.Q) ? -1 : 0),
                Boost = keys.Contains(Key.LeftShift),
                Brake = keys.Contains(Key.B),
                Fire = fire,
                Breath = keys.Contains(Key.Space),
                Missile = keys.Contains(Key.Enter),
                Wingman = keys.Contains(Key.T),
                AimX = (short)Mathf.RoundToInt(Mathf.Clamp(pointer.x / Screen.width * 2 - 1, -1, 1) * 1000),
                AimY = (short)Mathf.RoundToInt(Mathf.Clamp(pointer.y / Screen.height * 2 - 1, -1, 1) * 1000),
            });
        }

        void SaveRecordedPath()
        {
            if (recordedPath == null || recordedPath.Count == 0) return;
            File.WriteAllText(recordPathFile, new FlightPath(recordedPath).Serialize());
            Debug.Log("[P0] CLIP recorded frames=" + recordedPath.Count + " file=" + recordPathFile);
            recordedPath = null;
        }
    }
}
#endif
