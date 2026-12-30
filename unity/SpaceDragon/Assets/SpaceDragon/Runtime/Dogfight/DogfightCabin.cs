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
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        public int ActiveCrewCount => CabinActive ? cabinView.CrewCount : 0;
        public string CrewDiagnostics() => cabinView.CrewDiagnostics();
#endif
        public CabinWalk CabinWalk => cabinView?.Walk;
        internal int NearbyStation => cabinView.Nearby;
        internal bool Roaming => cabinView.Walking;
        internal bool ShowWalkHelp => !Roaming || cabinTime<6;
        bool tracing;
        int heldVertex = -1;

        bool leaving, foldSnap, draggingPlate;
        internal bool Dragging => draggingPlate && Cabin.Held >= 0;
        internal Vector2 DragPosition { get; private set; }
        float cabinTime, switchGuard;
        Vector3 foldTravel;
        FoldRuins ruins;

        void ResetCabin()
        {
            if (cabinView == null) cabinView = new CabinConsole(tripoHulls, interior.Switches);
            LeaveCabin();
            Cabin.Reset();
            foldSnap = false;
            FoldsCompleted = 0;
            ruins?.Reset();
            if (earth) earth.gameObject.SetActive(true);
            RegroupSeconds = FoldWake = switchGuard = 0;
        }

        void LeaveCabin()
        {
            if (!CabinActive) return;
            CabinActive = leaving = draggingPlate = false;
            Shield.SetCabin(false);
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
            Shield.SetCabin(true);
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
                station < 0 || station > 6 || station == Cabin.Station) return;
            tracing = false;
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
            // Oscar's charted ports already have their own planet and clearance.
            if (!PortAvailable)
            {
                if (earth) earth.gameObject.SetActive(false);
                ruins.Arrive(Flight);
            }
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

        void ReadWalk(Keyboard k, Mouse mouse, Gamepad pad, float dt)
        {
            if (!cabinView.Settled) return;
            Vector2 movement = Vector2.zero, look = Vector2.zero;
            bool use = false;
            if (k != null)
            {
                movement.x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
                movement.y = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
                look.x = (k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0);
                look.y = (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0);
                use = k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            }
            if (pad != null)
            {
                Vector2 left = pad.leftStick.ReadValue(), right = pad.rightStick.ReadValue();
                if (left.sqrMagnitude>.025f) movement += left;
                if (right.sqrMagnitude>.025f) look += right;
                use |= pad.buttonSouth.wasPressedThisFrame;
            }
            look = new Vector2(look.x*110,look.y*85)*dt;
            if (mouse != null && mouse.rightButton.isPressed) look += mouse.delta.ReadValue()*.15f;
            cabinView.WalkInput(movement, look, dt);
            if (use && NearbyStation>0) ChooseStation(NearbyStation);
        }

        static int NumberKey(Keyboard k)
        {
            if (k == null) return -1;
            if (k.digit0Key.wasPressedThisFrame) return 0;
            if (k.digit1Key.wasPressedThisFrame) return 1;
            if (k.digit2Key.wasPressedThisFrame) return 2;
            if (k.digit3Key.wasPressedThisFrame) return 3;
            if (k.digit4Key.wasPressedThisFrame) return 4;
            if (k.digit5Key.wasPressedThisFrame) return 5;
            if (k.digit6Key.wasPressedThisFrame) return 6;
            return -1;
        }

        bool ReadCabinCommand(Keyboard k, Mouse m, float dt)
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
            int number = NumberKey(k);
            if (number>0 && Cabin.Station==6 && CanTrace)
            {
                if (AtStation) MendPoint(number-1);
                return true;
            }
            if (number>=0) { ChooseStation(number); return true; }
            if (pad != null)
            {
                if (pad.rightShoulder.wasPressedThisFrame) ChooseStation(Cabin.Station % 6 + 1);
                if (pad.leftShoulder.wasPressedThisFrame) ChooseStation(Cabin.Station < 2 ? 6 : Cabin.Station - 1);
                if (pad.buttonEast.wasPressedThisFrame) { if (Cabin.Station == 0) ToggleCabin(); else ChooseStation(0); }
            }
            if (Cabin.Station == 0) ReadWalk(k,m,pad,dt);
            else if (AtStation)
            {
                bool use = (k!=null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                    || (pad!=null && pad.buttonSouth.wasPressedThisFrame);
                bool reverse = k!=null && k.leftBracketKey.wasPressedThisFrame || pad!=null && pad.buttonWest.wasPressedThisFrame;
                int dx=0,dy=0;
                if(k!=null)
                {
                    dx=(k.rightArrowKey.wasPressedThisFrame?1:0)-(k.leftArrowKey.wasPressedThisFrame?1:0);
                    dy=(k.downArrowKey.wasPressedThisFrame?1:0)-(k.upArrowKey.wasPressedThisFrame?1:0);
                }
                if(pad!=null)
                {
                    dx+=(pad.dpad.right.wasPressedThisFrame?1:0)-(pad.dpad.left.wasPressedThisFrame?1:0);
                    dy+=(pad.dpad.down.wasPressedThisFrame?1:0)-(pad.dpad.up.wasPressedThisFrame?1:0);
                }
                if (k!=null && k.eKey.wasPressedThisFrame) ChooseStation(0);
                else if (Cabin.Station==6)
                {
                    if (use) CallAugment();
                    if (CanTrace && (reverse || dx!=0 || dy!=0)) MendPoint(Shield.NextVertex);
                }
                else
                {
                    Cabin.Move(dx,dy);
                    if (use || reverse) OperateStation(Cabin.Cursor,reverse?-1:1);
                }
            }
            if (m != null) ReadCabinMouse(m);
            return true;
        }

        void ReadCabinMouse(Mouse m)
        {
            bool click = m.leftButton.wasPressedThisFrame;
            bool release = m.leftButton.wasReleasedThisFrame;
            bool reverse = m.rightButton.wasPressedThisFrame;
            if (!m.leftButton.isPressed && !release) draggingPlate = tracing = false;
            if (click || reverse || draggingPlate || tracing)
            {
                Vector2 pixel = m.position.ReadValue();
                var local = new Vector2(pixel.x - Screen.width * .5f, Screen.height * .5f - pixel.y) / CabinLayout.Scale;
                DragPosition = local;
                int nav = CabinLayout.Navigation(local);
                if (click && nav == 7) ToggleCabin();
                else if (click && nav >= 0) ChooseStation(nav);
                else if (Cabin.Station == 0 && click && cabinView.Settled) ChooseStation(cabinView.Pick(pixel));
                else if (AtStation && Cabin.Station==6)
                {
                    if (click && ShieldLayout.Augment.Contains(local)) CallAugment();
                    if (click) { tracing = CanTrace; heldVertex = -1; }
                    if (tracing && CanTrace)
                    {
                        int vertex = ShieldLayout.VertexAt(local);
                        if (vertex>=0 && vertex!=heldVertex) MendPoint(vertex);
                        heldVertex=vertex;
                    }
                }
                else if (AtStation)
                {
                    int cell = CabinLayout.Hit(Cabin.Station, local);
                    if (click || reverse || (release && cell >= 3))
                        OperateStation(cell, reverse ? -1 : 1);
                    if (click) draggingPlate = Cabin.Station == 1 && Cabin.Held >= 0;
                }
            }
            if (release) draggingPlate = tracing = false;
        }

        void RestoreFlightLens()
        {
            if (CabinActive) cabinView.Restore(gameCamera);
        }

        void PresentCabin(float dt)
        {
            if (!CabinActive) return;
            if (leaving && cabinView.Settled) { LeaveCabin(); return; }
            cabinView.Show(this,gameCamera, dt, cabinTime, CabinHit, ReducedMotion);
        }
    }
}
