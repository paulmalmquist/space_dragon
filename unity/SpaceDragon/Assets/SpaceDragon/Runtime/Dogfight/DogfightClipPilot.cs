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
