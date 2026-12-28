#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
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
        IEnumerator offlinePilot;
        FlightFilmProgress flightFilm;
        bool flightStarted;
        (EnemyView enemy, bool replaced) photoFighter;

        // Step from Update so the capture clock and queued device input stay in
        // lockstep even if reading a frame takes much longer than 1/60 second.
        bool StepOfflineFlight()
        {
            try
            {
                if (!flightStarted)
                {
                    if (!HasRecordedFlightSound || rollAirClip == null || brakeAirClip == null)
                        throw new InvalidOperationException("Missing recorded flight sound.");
                    flightStarted = true;
                    OfflineFilm.Begin();
                    flightFilm.Once("flight");
                }
                if (Quiet) throw new InvalidOperationException("Combat fixture active.");
                if (OfflineFilm.Frame >= 179 * 60 || !offlinePilot.MoveNext())
                    throw new InvalidOperationException("No complete Dogfight victory and restart.");
                return true;
            }
            catch (Exception error)
            {
                (offlinePilot as IDisposable)?.Dispose();
                offlinePilot = null;
                OfflineFilm.Fail(error.Message);
                return false;
            }
        }

        // Observe the combat that the normal Update just resolved. The event
        // and the frame showing it get the same index, including the final step.
        void LateUpdate()
        {
            // Wait for the normal flight update to pose the hull and its role cues.
            var (enemy, replaced) = photoFighter;
            if (enemy != null)
            {
                photoFighter = default;
                SlotPhoto.Subject("dogfight.fighter", enemy.Id, enemy.Visual, gameCamera, replaced);
            }
            if (offlinePilot == null) return;
            flightFilm.Observe(waveState, shotsFired, ordinaryHits, Flight.RollSerial, Dead);
            if (sound.RecordedLoopsPlaying) flightFilm.Once("recorded-loops");
            if (sound.RecordedRollPlaying) flightFilm.Once("recorded-roll");
            if (sound.RecordedBrakePlaying) flightFilm.Once("recorded-brake");
            if (Flight.Boosting) flightFilm.Once("boost");
            if (Tactics.RepairsCompleted > 0) flightFilm.Once("repair");
            if (missileHits > 0) flightFilm.Once("missile-hit");
            if (Breath.BurstsResolved > 0) flightFilm.Once("breath");
            if (!flightFilm.CanFinish(OfflineFilm.Frame)) return;
            (offlinePilot as IDisposable)?.Dispose();
            offlinePilot = null;
            OfflineFilm.Complete();
        }

#if DEVELOPMENT_BUILD
        // Review-only pilot. Keyboard and mouse events go through Update and the
        // normal weapon/flight rules. There are no target, health or clock fixtures.
        void BeginPhaseZeroPilot()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-phase0Route");
            if (index < 0 || index + 1 >= args.Length) return;
            if (args[index + 1] == "racer" && largeCraft != null && boarding != null)
            {
                racerReview = true;
                filmBoarding = Time.captureDeltaTime > 0;
                if (filmBoarding) Time.captureDeltaTime = Time.fixedDeltaTime = 1f / 60;
                StartCoroutine(FlyPhaseZero());
                return;
            }
            if (args[index + 1] == "boarding")
            {
                StartCoroutine(FlyBoarding(Array.IndexOf(args, "-boardingUncapped") >= 0));
                return;
            }
            if (args[index + 1] == "sabotage" && largeCraft != null)
            {
                StartCoroutine(FlySabotage(Array.IndexOf(args, "-boardingUncapped") >= 0));
                return;
            }
            if (args[index + 1] == "clip") { StartCoroutine(FlyClipPath(ClipPath(args))); return; }
            if (args[index + 1] != "dogfight") return;
            BeginPathRecording(args);
            StartCoroutine(FlyPhaseZero());
        }
#endif

        bool racerReview = false;
#if DEVELOPMENT_BUILD
        IEnumerator FlyRacerReview(Keyboard keyboard, Mouse mouse)
        {
            var target = enemies.Find(e => !e.Dead && e.Combat.Role == EnemyRole.Racer);
            if (target == null) { Debug.Log("[P0] RACER complete=False reason=no-racer"); yield break; }
            var keys = new List<Key>(4);
            int prior = boarding.Dismantles;
            bool direct = Array.IndexOf(Environment.GetCommandLineArgs(), "-racerDirect") >= 0;
            string folder = Environment.GetEnvironmentVariable("SD_PHASE0_OUTPUT");
            bool lockNoted = false, notedWork = false;
            float peak = 0, home = 0;
            bool sent = false, tether = false, landed = false, done = false;
            Debug.Log($"[P0] RACER chase wave={waveState.Index+1} id={target.Id} role={target.Combat.Role} range={boarding.Tuning.PullRange}");
            for (float t = 0; t < 35; t += BoardingPilotDelta)
            {
                if (Paused) TogglePause();
                if (Dead || (!sent && target.Dead)) break;
                keys.Clear();
                Vector2 pointer = new Vector2(Screen.width * .5f, Screen.height * .5f);
                if (comeback.Active) keys.Add(Key.F1);
                else if (!sent)
                {
                    var p = gameCamera.WorldToViewportPoint(target.Position);
                    pointer = new Vector2(Mathf.Clamp(p.x, .04f, .96f) * Screen.width, Mathf.Clamp(p.y, .07f, .93f) * Screen.height);
                    var local = Quaternion.Inverse(Flight.Rotation) * (target.Position - Flight.Position);
                    if (local.z <= 0 || Mathf.Abs(local.x) > .48f * local.z) keys.Add(local.x > 0 ? Key.RightArrow : Key.LeftArrow);
                    if (local.z > 0 && Mathf.Abs(local.y) > .28f * local.z) keys.Add(local.y > 0 ? Key.UpArrow : Key.DownArrow);
                    if (CraftSabotageReady) keys.Add(Key.RightBracket);
                    else if (combatArmed && Tactics.HasConfirmedLock && Tactics.LockedTargetId == target.Id)
                    {
                        if (!lockNoted) Debug.Log($"[P0] RACER lock t={t:F3} id={target.Id} direct={direct}");
                        lockNoted = true;
                        if (!direct || System.IO.File.Exists(System.IO.Path.Combine(folder, "B.input")))
                        {
                            keys.Clear();
                            keys.Add(Key.B);
                            Debug.Log($"[P0] RACER B t={t:F3} locked={Tactics.LockedTargetId}");
                        }
                    }
                }
                else if (combatArmed && boarding.Phase == BoardingPhase.Dismantling &&
                         (!direct || System.IO.File.Exists(System.IO.Path.Combine(folder, "Space.input"))))
                {
                    if (!notedWork) Debug.Log($"[P0] RACER work t={t:F3}");
                    notedWork = true;
                    keys.Add(Key.Space);
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                yield return null;
                if (!sent && boarding.Outside)
                {
                    Debug.Log($"[P0] RACER deploy id={boarding.TargetId} member={boarding.Member}");
                    if (boarding.TargetId != target.Id) break;
                    sent = true;
                }
                if (!sent) continue;
                peak = Mathf.Max(peak, boarding.Pull);
                Vector3 latch = target.Position + target.RolePilot.Rotation * boarding.Tuning.LatchOffset;
                float gap = Vector3.Distance(boarding.Position, latch);
                float relative = (boarding.Velocity - target.RolePilot.Velocity).magnitude;
                if (!tether && boarding.Tethered)
                {
                    tether = true;
                    Debug.Log($"[P0] RACER tether t={t:F3} postStepGap={gap:F3} relative={relative:F3}");
                }
                if (!landed && boarding.Phase == BoardingPhase.Dismantling)
                {
                    landed = true;
                    Debug.Log($"[P0] RACER landed t={t:F3} gap={gap:F3} relative={relative:F3}");
                }
                if (!done && boarding.LastDismantledId == target.Id && target.Dead)
                {
                    done = true;
                    Debug.Log($"[P0] RACER dismantled t={t:F3} id={target.Id}");
                }
                if (!boarding.Outside && (home += BoardingPilotDelta) >= 1.5f) break;
            }
            int count = boarding.Dismantles - prior;
            bool complete = sent && tether && peak > 0 && landed && done && count == 1 && !boarding.Outside && !boarding.Helped;
            Debug.Log($"[P0] RACER complete={complete} id={target.Id} peakPull={peak:F3} dismantles={count} helped={boarding.Helped} phase={boarding.Phase} dead={Dead}");
        }
#endif

        IEnumerator FlyPhaseZero(bool offline = false)
        {
            InputSystem.RegisterLayout(@"{""name"":""Phase0FlightKeyboard"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""Phase0FlightMouse"",""extend"":""Mouse"",""runInBackground"":""enabled""}");
            var keyboard = (Keyboard)InputSystem.AddDevice("Phase0FlightKeyboard");
            Mouse mouse = null;
            try
            {
                mouse = (Mouse)InputSystem.AddDevice("Phase0FlightMouse");
#if DEVELOPMENT_BUILD
                if (racerReview) boardingPilotKeys = keyboard;
#endif
                var inputs = FlightInputs(keyboard, mouse, offline);
                while (inputs.MoveNext()) yield return inputs.Current;
            }
            finally
            {
#if DEVELOPMENT_BUILD
                if (racerReview) { boardingPilotKeys = null; filmBoarding = false; }
#endif
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        IEnumerator FlightInputs(Keyboard keyboard, Mouse mouse, bool offline)
        {
            var keys = new List<Key>(8);
            SetSoundEnabled("true");
            yield return null;
            if (!MouseAimMode) SetMouseMode();
            if (offline || racerReview)
            {
                for (int i = 0; i < 45; i++) yield return null;
            }
            else yield return new WaitForSecondsRealtime(.75f);
            if (!racerReview) Debug.Log("[P0] READY");
            Debug.Log("[P0] SEGMENT combat");
            float time = 0, nextRoll = 3, nextSpell = .35f, nextRepair = 4, nextMissile = 0, nextLog = 3;
            int restarts = 0;
            while (offline || time < (racerReview ? 120 : 64))
            {
#if DEVELOPMENT_BUILD
                if (racerReview && waveState.Index == 2)
                {
                    Debug.Log("[P0] READY");
                    Debug.Log("[P0] SEGMENT racer");
                    var chase = FlyRacerReview(keyboard, mouse);
                    while (chase.MoveNext()) yield return chase.Current;
                    Debug.Log("[P0] SEGMENT transition");
                    Debug.Log("[P0] DONE");
                    yield break;
                }
#endif
                keys.Clear();
                bool fire = false;
                Vector2 pointer = new Vector2(Screen.width * .5f, Screen.height * .5f);
                if (Paused) TogglePause();
                else if (Dead || Won)
                {
                    Debug.Log("[P0] SEGMENT transition");
                    Debug.Log("[P0] DOGFIGHT restart " + SnapshotJson());
                    if (offline)
                    {
                        // Release the buttons, show the victory or crash, then
                        // use the same restart as the player's menu.
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                        int hold = Dead ? 270 : 120;
                        for (int i = 0; i < hold; i++) yield return null;
                    }
                    RestartEncounter();
                    if (offline) flightFilm.Restarted(waveState, OfflineFilm.Frame);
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
                    // Even one ordinary hit can be repaired. Wait for the actual selector
                    // before choosing the most damaged system, at either playback rate.
                    float low = Mathf.Min(Tactics.Hull, Mathf.Min(Tactics.Weapons, Tactics.Propulsion));
                    if (time >= nextRepair && low < tuning.MaxSystemHealth && !Tactics.IsRepairing &&
                        Tactics.RepairsRemaining > 0 && Tactics.Salvage > 0)
                    {
                        keys.Add(Key.Tab);
                        if (RepairSelectorOpen)
                        {
                            keys.Add(low == Tactics.Hull ? Key.Digit1 : low == Tactics.Propulsion ? Key.Digit2 : Key.Digit3);
                            nextRepair = time + .5f; // Release Tab before retrying an interrupted repair.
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
                        // Give the recording a short brake even with no incoming missile.
                        else if ((offline && time >= 1.5f && time < 2.1f) ||
                            (Tactics.IncomingLockedMissile && Mathf.Abs(turn) > .21f)) { if (!racerReview) keys.Add(Key.B); }
                        if (Breath.Phase == BreathPhase.Ready && Breath.LockedIds.Length > 0) keys.Add(Key.Space);
                        else if (Tactics.HasConfirmedLock && Tactics.MissileCharges > 0 && time >= nextMissile)
                        {
                            keys.Add(Key.Enter);
                            nextMissile = time + 1;
                        }
                        if (elapsed > 4 && wingman.CooldownRemaining == 0 && !wingman.Running) keys.Add(Key.T);
                    }
                }
                int repairsBefore = Tactics.RepairsCompleted;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = (ushort)(fire ? 1 : 0) });
#if DEVELOPMENT_BUILD
                if (!offline) RecordPathFrame(keys, pointer, fire);
#endif
                yield return null;
                time += offline || (racerReview && Time.captureDeltaTime > 0) ? 1f / 60 : Time.unscaledDeltaTime;
                // A win can reset the encounter before the next five-second sample.
                if (time >= nextLog || Tactics.RepairsCompleted > repairsBefore)
                {
                    Debug.Log($"[P0] DOGFIGHT t={time:F1} runs={restarts + 1} wave={waveState.Index + 1} " +
                              $"lasers={laserBeamsFired} hits={ordinaryHits} rolls={Flight.RollSerial} breath={Breath.BurstsResolved} " +
                              $"missiles={missileHits} damage={damageHits} repaired={Tactics.RepairsCompleted} " +
                              $"boost={Flight.Boosting} camera={cameraImpact.Serial} kills={enemiesDestroyed}");
                    if (time >= nextLog) nextLog += 5;
                }
            }
            Debug.Log("[P0] SEGMENT transition");
            if (racerReview)
            {
                Debug.Log("[P0] READY");
                Debug.Log("[P0] RACER complete=False reason=no-wave-3");
            }
            Debug.Log("[P0] DOGFIGHT final " + SnapshotJson());
#if DEVELOPMENT_BUILD
            SaveRecordedPath();
#endif
            Debug.Log("[P0] DONE");
        }
    }
}
#endif
