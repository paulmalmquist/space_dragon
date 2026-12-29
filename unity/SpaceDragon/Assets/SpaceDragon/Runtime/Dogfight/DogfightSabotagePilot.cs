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
        // Review-only. "-phase0Route sabotage" with "-largeCraft" (SD-182): through the ordinary keyboard and mouse, the
        // pilot tucks the dragon in below and behind the large craft, cycles the pick to the weak spot once Lyla's scan
        // has marked it, sends the saboteur with B, holds Space while they work, then taps fire on the opened weak spot
        // until it falls. No health, lock or position fixtures. Writes sabotage.csv for the feel check.
        IEnumerator FlySabotage(bool uncapped)
        {
            bool film = Time.captureDeltaTime > 0;
            filmBoarding = film;
            Application.targetFrameRate = uncapped ? -1 : 60;
            bool steer = Array.IndexOf(Environment.GetCommandLineArgs(), "-boardingSteer") >= 0;
            var trace = new List<SabotageFrame>(film ? 6000 : 65536);
            InputSystem.RegisterLayout(@"{""name"":""SabotageKeyboard"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""SabotageMouse"",""extend"":""Mouse"",""runInBackground"":""enabled""}");
            var keyboard = (Keyboard)InputSystem.AddDevice("SabotageKeyboard");
            boardingPilotKeys = keyboard;
            var mouse = (Mouse)InputSystem.AddDevice("SabotageMouse");
            var keys = new List<Key>(8);
            try
            {
                SetSoundEnabled("true");
                yield return null;
                if (!MouseAimMode) SetMouseMode();
                if (film) Time.captureDeltaTime = Time.fixedDeltaTime = 1f / 60;
                for (float t = 0; t < .75f; t += BoardingPilotDelta) yield return null;
                Debug.Log("[P0] READY");
                Debug.Log("[P0] SEGMENT sabotage");
                double time = 0, settled = 0;
                bool sent = false, cycleHeld = false, deployHeld = false, helped = false;
                float landedAt = -1, sabotagedAt = -1;
                while (time < 90 && largeCraft != null)
                {
                    if (Paused) TogglePause();
                    keys.Clear();
                    bool fire = false;
                    var craft = largeCraft;
                    var weak = craft.WeakSpot;
                    Vector3 aimAt = weak != null && !craft.Defeated ? craft.World(weak) : craft.Position;
                    if (comeback.Active) keys.Add(Key.F1);
                    else if (!craft.Defeated && !FollowingMember)
                    {
                        // Tuck in 60 m behind and 35 m below, where the belly and its weak spot are in plain sight.
                        Vector3 goal = craft.Position + craft.Rotation * new Vector3(0, -35, -60);
                        Vector3 local = Quaternion.Inverse(Flight.Rotation) * (goal + craft.Velocity * 1.5f - Flight.Position);
                        float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                        if (yaw > 3) keys.Add(Key.RightArrow); else if (yaw < -3) keys.Add(Key.LeftArrow);
                        if (pitch > 3) keys.Add(Key.UpArrow); else if (pitch < -3) keys.Add(Key.DownArrow);
                        if (local.z > 140) keys.Add(Key.R); else if (local.z < 40) keys.Add(Key.F);
                        // Walk the pick to the weak spot once it is marked; one press, then a release.
                        if (cycleHeld) cycleHeld = false;
                        else if (weak != null && weak.Targetable && craft.SelectedId != weak.Id) { keys.Add(Key.RightBracket); cycleHeld = true; }
                        // Send the saboteur once, then finish the opened weak spot.
                        if (deployHeld) deployHeld = false;
                        else if (!sent && CraftSabotageReady && craft.Locked) { keys.Add(Key.B); deployHeld = sent = true; }
                        fire = weak != null && weak.Exposed && craft.Locked && Time.frameCount % 10 < 5; // SD-185: tap, not hold
                    }
                    // Optional repeatable handoff check. Fly a short dogleg through the same keyboard
                    // as the dragon, then let go. Leave the ordinary timing route unchanged.
                    if (steer && CraftRun)
                    {
                        float t = boarding.PhaseTime;
                        if (boarding.Phase == BoardingPhase.Deploying && t < .4f) keys.Add(Key.D);
                        if (boarding.Phase == BoardingPhase.Flying)
                        {
                            if (t < .35f) { keys.Add(Key.LeftArrow); keys.Add(Key.R); }
                            else if (t < .65f) { keys.Add(Key.W); keys.Add(Key.F); }
                        }
                    }
                    if (CraftRun && boarding.Phase == BoardingPhase.Dismantling) keys.Add(Key.Space);
                    var p = gameCamera.WorldToViewportPoint(aimAt);
                    var pointer = new Vector2(Mathf.Clamp01(p.x) * Screen.width, Mathf.Clamp01(p.y) * Screen.height);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = (ushort)(fire ? 1 : 0) });
                    var phaseBefore = boarding.Phase;
                    yield return null;
                    if (phaseBefore == BoardingPhase.Docking && boarding.Phase == BoardingPhase.Dismantling) landedAt = (float)time;
                    if (sabotagedAt < 0 && craft.Sabotages > 0) sabotagedAt = (float)time;
                    helped |= boarding.Helped || craft.Helped;
                    trace.Add(new SabotageFrame(this, (float)time));
                    time += BoardingPilotDelta;
                    if (craft.Defeated) settled += BoardingPilotDelta;
                    if (settled >= 2) break;
                }
                Debug.Log("[P0] SEGMENT transition");
                var c = largeCraft;
                Debug.Log(FormattableString.Invariant($"[P0] SABOTAGE complete={c != null && c.Defeated} scanned={c?.Scanned} lyla={c?.ScannedByLyla} sabotages={c?.Sabotages} closedWindows={c?.ClosedWindows} member={boarding.Member} landedAt={landedAt:F2} sabotagedAt={sabotagedAt:F2} phase={boarding.Phase} helped={helped} cap={Application.targetFrameRate} capture={Time.captureDeltaTime}"));
                string folder = Environment.GetEnvironmentVariable("SD_PHASE0_OUTPUT");
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                    SabotageFrame.Save(Path.Combine(folder, "sabotage.csv"), trace);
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

        /// <summary>One frame of the sabotage run, kept as values and written once the run ends.</summary>
        readonly struct SabotageFrame
        {
            readonly float time, dt, cling, pull, fly, crouch, work, heart, exposedLeft, lockProgress;
            readonly Vector3 member, suit, reticleViewport, suitViewport, steering;
            readonly float cameraDistance, suitSpeed;
            readonly BoardingPhase phase;
            readonly SabotageBeat beat;
            readonly string selected;

            public SabotageFrame(DogfightEncounter game, float at)
            {
                time = at; dt = Time.deltaTime;
                var b = game.boarding; var c = game.largeCraft;
                phase = b.Phase; member = b.Position; suit = game.boardingSuit.position; pull = b.Pull;
                suitViewport = game.gameCamera.WorldToViewportPoint(suit);
                cameraDistance = (game.gameCamera.transform.position - suit).magnitude;
                suitSpeed = b.Velocity.magnitude;
                steering = b.FollowMember ? new Vector3(game.boardingInput.Steer.x, game.boardingInput.Steer.y, game.boardingInput.Throttle) : Vector3.zero;
                beat = game.sabotageBeats.Beat; fly = game.sabotageBeats.Fly; crouch = game.sabotageBeats.Crouch; work = game.sabotageBeats.Work;
                cling = game.CraftLatch(out Vector3 latch, out _) ? (b.Position - latch).magnitude : -1;
                heart = c?.WeakSpot?.HealthFraction ?? 0; exposedLeft = c?.WeakSpot?.ExposedLeft ?? 0;
                lockProgress = c?.LockProgress ?? 0; selected = c?.SelectedId ?? "";
                reticleViewport = c != null && c.Selected != null ? game.gameCamera.WorldToViewportPoint(c.Reticle) : Vector3.zero;
            }

            public static void Save(string path, List<SabotageFrame> frames)
            {
                using var output = new StreamWriter(path, false);
                output.WriteLine("time,dt,phase,beat,memberX,memberY,memberZ,suitX,suitY,suitZ,cling,pull,fly,crouch,work,selected,lock,heart,exposedLeft,reticleU,reticleV,reticleDepth,suitU,suitV,suitDepth,cameraDistance,suitSpeed,steerX,steerY,throttle");
                foreach (var f in frames)
                    output.WriteLine(FormattableString.Invariant(
                        $"{f.time:R},{f.dt:R},{f.phase},{f.beat},{f.member.x:R},{f.member.y:R},{f.member.z:R},{f.suit.x:R},{f.suit.y:R},{f.suit.z:R},{f.cling:R},{f.pull:R},{f.fly:R},{f.crouch:R},{f.work:R},{f.selected},{f.lockProgress:R},{f.heart:R},{f.exposedLeft:R},{f.reticleViewport.x:R},{f.reticleViewport.y:R},{f.reticleViewport.z:R},{f.suitViewport.x:R},{f.suitViewport.y:R},{f.suitViewport.z:R},{f.cameraDistance:R},{f.suitSpeed:R},{f.steering.x:R},{f.steering.y:R},{f.steering.z:R}"));
            }
        }
    }
}
#endif
