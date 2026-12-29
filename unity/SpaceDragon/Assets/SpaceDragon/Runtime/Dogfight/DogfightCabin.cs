using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        public CabinState Cabin { get; } = new CabinState();
        public bool CabinActive { get; private set; }
        public int FoldsCompleted { get; private set; }
        public float RegroupSeconds { get; private set; }
        internal float FoldWake { get; private set; }
        internal float CabinHit { get; private set; }
        internal float Spool { get; private set; }
        internal float Rejection { get; private set; }
        internal bool AtStation => CabinActive && Cabin.Station != 0 && cabinView.Settled && !leaving;
        internal float CabinFade => cabinView.Fade;
        internal int RepairGain { get; private set; }

        CabinConsole cabinView;
        bool leaving, foldSnap, draggingPlate;
        internal bool Dragging => draggingPlate && Cabin.Held >= 0;
        internal Vector2 DragPosition { get; private set; }
        float cabinTime, switchGuard;
        Vector3 foldTravel;

        void ResetCabin()
        {
            if (cabinView == null) cabinView = new CabinConsole(tripoHulls, interior.Switches);
            LeaveCabin();
            Cabin.Reset();
            foldSnap = false;
            FoldsCompleted = 0;
            RegroupSeconds = FoldWake = switchGuard = 0;
        }

        void LeaveCabin()
        {
            if (!CabinActive) return;
            CabinActive = leaving = draggingPlate = false;
            Cabin.Select(0);
            Spool = CabinHit = Rejection = 0;
            cabinView.Close(gameCamera);
            switchGuard = .25f;
            combatArmed = pointerActive = false;
            previousPointer = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            BlockControllerUntilRelease();
            sound.Combat?.CabinTone(CockpitActive && sound.Realistic && sound.SoundEnabled);
        }

        public bool ToggleCabin()
        {
            if (Paused || !SeatAvailable || leaving || switchGuard > 0 || Spool > 0) return false;
            if (CabinActive)
            {
                leaving = true;
                cabinView.Return(ReducedMotion);
                return true;
            }
            if (RepairSelectorOpen || Tactics.IsRepairing)
            {
                Message("Finish the field repair before leaving the seat");
                return false;
            }
            if (seat.Blend > 0 && seat.Blend < 1) return false;
            CabinActive = true;
            cabinTime = independentBankInput = repairHold = 0;
            pendingMissile = pendingBreath = pointerActive = false;
            switchGuard = .25f;
            Flight.CancelHeldBreak();
            Tactics.DropTarget();
            laserTrigger.CancelPress();
            CancelCockpitRipple();
            cabinView.Open(gameCamera, ReducedMotion);
            sound.Combat?.CabinTone(sound.SoundEnabled);
            return true;
        }

        public void ChooseStation(int station)
        {
            if (!CabinActive || Paused || leaving || Spool > 0 || switchGuard > 0 ||
                station < 0 || station > 5 || station == Cabin.Station) return;
            Cabin.Select(station);
            switchGuard = .25f;
            Rejection = 0;
            RepairGain = 0;
            draggingPlate = false;
            cabinView.Focus(station, ReducedMotion);
            sound.Combat?.RepairClick();
        }

        public void OperateStation(int cell, int direction = 1)
        {
            if (Paused || !AtStation || Spool > 0) return;
            Rejection = 0;
            CabinResult result = Cabin.Activate(cell, direction);
            switch (result)
            {
                case CabinResult.Wrong:
                    Rejection = .38f;
                    sound.Combat?.RepairWrong();
                    break;
                case CabinResult.Hull:
                case CabinResult.Engine:
                case CabinResult.Weapon:
                    var system = (DragonSystem)(Cabin.Station - 1);
                    float before = Tactics.GetHealth(system);
                    if (Tactics.RestoreAtStation(system))
                        damageVfx.CompleteRepair(system.ToString().ToLowerInvariant(), Tactics.PatchCount(system));
                    RepairGain = Mathf.RoundToInt(Tactics.GetHealth(system) - before);
                    if (result == CabinResult.Engine) Flight.RefillBoost();
                    if (result == CabinResult.Weapon) laserTrigger.CoolDown();
                    sound.PlayRepair();
                    break;
                case CabinResult.Power:
                    Flight.EnginePriority = Cabin.Power == 1;
                    sound.Combat?.RepairDone();
                    break;
                case CabinResult.Click:
                    if (Cabin.Station == 3) sound.Combat?.TuneStep(Cabin.Dial(cell));
                    else sound.Combat?.RepairClick();
                    break;
                case CabinResult.Jump:
                    Spool = .8f;
                    sound.Combat?.HyperspaceSpool();
                    break;
            }
        }

        void CabinImpact()
        {
            CabinHit = 1;
            if (!leaving && Spool <= 0 && Cabin.Hit()) sound.Combat?.RepairWrong();
        }

        void TickCabin(float dt)
        {
            Cabin.Tick(dt);
            FoldWake = Mathf.Max(0, FoldWake - dt);
            switchGuard = Mathf.Max(0, switchGuard - dt);
            if (RegroupSeconds > 0)
            {
                Vector3 delta = foldTravel * (Mathf.Min(dt, RegroupSeconds) / 6);
                foreach (var enemy in enemies)
                    if (!enemy.Dead) enemy.RolePilot.PursueFold(delta);
                RegroupSeconds = Mathf.Max(0, RegroupSeconds - dt);
            }
            if (!CabinActive) return;
            cabinTime += dt;
            Rejection = Mathf.Max(0, Rejection - dt);
            CabinHit = Mathf.Max(0, CabinHit - dt * 2.8f);
            if (Spool <= 0) return;
            Spool -= dt;
            if (Spool > 0) return;
            LeaveCabin();
            Vector3 start = Flight.Position;
            Flight.FoldForward();
            foldTravel = Flight.Position - start;
            foldSnap = true;
            FoldWake = 1;
            FoldsCompleted++;
            RegroupSeconds = 6;
            foreach (var enemy in enemies)
            {
                enemy.Pilot.BreakLock();
                enemy.Combat.ShakeOff();
                enemy.TargetProgress = 0;
                enemy.Locked = false;
            }
            foreach (var missile in missiles) if (missile.Hostile) missile.Seeker = false;
            IncomingThreatWorld = null;
            Tactics.IncomingLockedMissile = false;
            Tactics.DropTarget();
            missileClock = Mathf.Max(7, missileClock);
            sound.Combat?.HyperspaceJump();
        }

        FlightInput CabinCourse()
        {
            // Evenfall weaves gently in yaw. No targeting, collision avoidance or immunity.
            var t = Flight.Tuning;
            float throttle = Mathf.Clamp((t.MaxSpeed * .6f - Flight.CruiseSpeed) * .4f, -1, 1);
            float yaw = .44f * Mathf.Cos(cabinTime * (Mathf.PI * 2 / 3)) / t.TurnRate;
            return new FlightInput(new Vector2(yaw, 0), throttle);
        }

        bool ReadCabinCommand(Keyboard k, Mouse m)
        {
            Gamepad pad = ControllerArmed && ControllerConnected ? Gamepad.current : null;
            bool toggle = (k != null && (k.f4Key.wasPressedThisFrame ||
                (k.gKey.wasPressedThisFrame && (CabinActive || Breath.ExpectedLetter != 'G')))) ||
                (pad != null && pad.leftStickButton.wasPressedThisFrame);
            if (toggle && (CabinActive || combatArmed) && ToggleCabin())
            {
                if (pad != null && pad.leftStickButton.wasPressedThisFrame) UsingController = true;
                return true;
            }
            if (!CabinActive) return false;
            if (leaving || Spool > 0) return true;
            if (k != null)
            {
                if (k.digit0Key.wasPressedThisFrame) ChooseStation(0);
                if (k.digit1Key.wasPressedThisFrame) ChooseStation(1);
                if (k.digit2Key.wasPressedThisFrame) ChooseStation(2);
                if (k.digit3Key.wasPressedThisFrame) ChooseStation(3);
                if (k.digit4Key.wasPressedThisFrame) ChooseStation(4);
                if (k.digit5Key.wasPressedThisFrame) ChooseStation(5);
                Cabin.Move((k.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame ? 1 : 0),
                    (k.downArrowKey.wasPressedThisFrame ? 1 : 0) - (k.upArrowKey.wasPressedThisFrame ? 1 : 0));
                if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) OperateStation(Cabin.Cursor);
                if (k.leftBracketKey.wasPressedThisFrame) OperateStation(Cabin.Cursor, -1);
            }
            if (pad != null)
            {
                if (pad.rightShoulder.wasPressedThisFrame) ChooseStation(Cabin.Station % 5 + 1);
                if (pad.leftShoulder.wasPressedThisFrame) ChooseStation(Cabin.Station < 2 ? 5 : Cabin.Station - 1);
                if (pad.buttonEast.wasPressedThisFrame) { if (Cabin.Station == 0) ToggleCabin(); else ChooseStation(0); }
                Cabin.Move((pad.dpad.right.wasPressedThisFrame ? 1 : 0) - (pad.dpad.left.wasPressedThisFrame ? 1 : 0),
                    (pad.dpad.down.wasPressedThisFrame ? 1 : 0) - (pad.dpad.up.wasPressedThisFrame ? 1 : 0));
                if (pad.buttonSouth.wasPressedThisFrame) OperateStation(Cabin.Cursor);
                if (pad.buttonWest.wasPressedThisFrame) OperateStation(Cabin.Cursor, -1);
            }
            if (m != null)
            {
                bool click = m.leftButton.wasPressedThisFrame;
                bool release = m.leftButton.wasReleasedThisFrame;
                bool reverse = m.rightButton.wasPressedThisFrame;
                if (click || reverse || draggingPlate)
                {
                    Vector2 pointer = m.position.ReadValue();
                    var local = new Vector2(pointer.x - Screen.width * .5f, Screen.height * .5f - pointer.y) / CabinLayout.Scale;
                    DragPosition = local;
                    int nav = CabinLayout.Navigation(local);
                    if (click && nav == 6) ToggleCabin();
                    else if (click && nav >= 0) ChooseStation(nav);
                    else if (Cabin.Station == 0 && click) ChooseStation(cabinView.Pick(pointer));
                    else if (AtStation)
                    {
                        int cell = CabinLayout.Hit(Cabin.Station, local);
                        if (click || reverse || (release && cell >= 3))
                            OperateStation(cell, reverse ? -1 : 1);
                        if (click) draggingPlate = Cabin.Station == 1 && Cabin.Held >= 0;
                    }
                }
                if (release) draggingPlate = false;
            }
            return true;
        }

        void RestoreFlightLens()
        {
            if (CabinActive) cabinView.Restore(gameCamera);
        }

        void PresentCabin(float dt)
        {
            if (!CabinActive) return;
            if (leaving && cabinView.Settled) { LeaveCabin(); return; }
            cabinView.Show(gameCamera, dt, cabinTime, CabinHit, ReducedMotion);
        }
    }
}
