#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        // Review-only pilot. Keyboard and mouse events go through Update and the
        // normal weapon/flight rules. There are no target, health or clock fixtures.
        void BeginPhaseZeroPilot()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-phase0Route");
            if (index < 0 || index + 1 >= args.Length || args[index + 1] != "dogfight") return;
            StartCoroutine(FlyPhaseZero());
        }

        IEnumerator FlyPhaseZero()
        {
            InputSystem.RegisterLayout(@"{""name"":""Phase0FlightKeyboard"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""Phase0FlightMouse"",""extend"":""Mouse"",""runInBackground"":""enabled""}");
            var keyboard = (Keyboard)InputSystem.AddDevice("Phase0FlightKeyboard");
            var mouse = (Mouse)InputSystem.AddDevice("Phase0FlightMouse");
            var keys = new List<Key>(8);
            SetSoundEnabled("true");
            yield return null;
            if (!MouseAimMode) SetMouseMode();
            yield return new WaitForSecondsRealtime(.75f);
            Debug.Log("[P0] READY");
            Debug.Log("[P0] SEGMENT combat");
            float time = 0, nextRoll = 3, nextSpell = .35f, nextRepair = 4, nextMissile = 0, nextLog = 3;
            int restarts = 0;
            while (time < 64)
            {
                keys.Clear();
                bool fire = false;
                Vector2 pointer = new Vector2(Screen.width * .5f, Screen.height * .5f);
                if (Paused) TogglePause();
                else if (Dead || Won)
                {
                    Debug.Log("[P0] SEGMENT transition");
                    Debug.Log("[P0] DOGFIGHT restart " + SnapshotJson());
                    RestartEncounter();
                    restarts++;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                    yield return null;
                    yield return null;
                    Debug.Log("[P0] SEGMENT combat");
                    continue;
                }
                else if (comeback.Active)
                {
                    keys.Add(Key.F1);
                }
                else
                {
                    float best = float.PositiveInfinity;
                    foreach (var enemy in enemies)
                    {
                        if (enemy.Dead) continue;
                        var p = gameCamera.WorldToViewportPoint(enemy.Position);
                        if (p.z < 1 || p.x < .04f || p.x > .96f || p.y < .07f || p.y > .93f) continue;
                        float score = Mathf.Abs(p.x - .5f) + Mathf.Abs(p.y - .5f) + p.z / 2000;
                        if (score >= best) continue;
                        best = score;
                        pointer = new Vector2(p.x * Screen.width, p.y * Screen.height);
                    }
                    float turn = float.IsPositiveInfinity(best) ? ((int)(time / 14) % 2 == 0 ? 1 : -1)
                        : pointer.x / Screen.width - .5f;
                    if (Mathf.Abs(turn) > .21f) keys.Add(turn > 0 ? Key.RightArrow : Key.LeftArrow);
                    float pitch = pointer.y / Screen.height - .5f;
                    if (Mathf.Abs(pitch) > .22f) keys.Add(pitch > 0 ? Key.UpArrow : Key.DownArrow);
                    if (Breath.Phase == BreathPhase.Charging && Breath.ExpectedLetter.HasValue && time >= nextSpell)
                    {
                        keys.Add((Key)((int)Key.A + Breath.ExpectedLetter.Value - 'A'));
                        nextSpell = time + .37f;
                    }
                    if (time >= nextRepair && !Tactics.IsRepairing && Tactics.RepairsRemaining > 0 &&
                        Tactics.Salvage > 0 && Mathf.Min(Tactics.Hull, Mathf.Min(Tactics.Weapons, Tactics.Propulsion)) < 76)
                    {
                        keys.Add(Key.Tab);
                        if (RepairSelectorOpen)
                        {
                            float low = Mathf.Min(Tactics.Hull, Mathf.Min(Tactics.Weapons, Tactics.Propulsion));
                            keys.Add(low == Tactics.Hull ? Key.Digit1 : low == Tactics.Propulsion ? Key.Digit2 : Key.Digit3);
                            nextRepair = time + 12;
                        }
                    }
                    else if (combatArmed)
                    {
                        fire = true;
                        if (time % 9 > 7.5f) keys.Add(Key.LeftShift);
                        if (time >= nextRoll && Flight.EvasionEnergy >= 50 && !Flight.RollActive)
                        {
                            keys.Add(Flight.RollSerial % 2 == 0 ? Key.Q : Key.E);
                            nextRoll = time + 6;
                        }
                        else if (Tactics.IncomingLockedMissile && Mathf.Abs(turn) > .21f) keys.Add(Key.B);
                        if (Breath.Phase == BreathPhase.Ready && Breath.LockedIds.Length > 0) keys.Add(Key.Space);
                        else if (Tactics.HasConfirmedLock && Tactics.MissileCharges > 0 && time >= nextMissile)
                        {
                            keys.Add(Key.Enter);
                            nextMissile = time + 1;
                        }
                        if (elapsed > 4 && wingman.CooldownRemaining == 0 && !wingman.Running) keys.Add(Key.T);
                    }
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = (ushort)(fire ? 1 : 0) });
                yield return null;
                time += Time.unscaledDeltaTime;
                if (time >= nextLog)
                {
                    Debug.Log($"[P0] DOGFIGHT t={time:F1} runs={restarts + 1} wave={waveState.Index + 1} " +
                              $"lasers={laserBeamsFired} hits={ordinaryHits} rolls={Flight.RollSerial} breath={Breath.BurstsResolved} " +
                              $"missiles={missileHits} damage={damageHits} repaired={Tactics.RepairsCompleted} " +
                              $"boost={Flight.Boosting} camera={cameraImpact.Serial} kills={enemiesDestroyed}");
                    nextLog += 5;
                }
            }
            Debug.Log("[P0] SEGMENT transition");
            Debug.Log("[P0] DOGFIGHT final " + SnapshotJson());
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            Debug.Log("[P0] DONE");
        }
    }
}
#endif
