using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        readonly CockpitViewState seat = new CockpitViewState();
        CockpitInterior interior;
        Renderer[] exterior;
        bool hidden, cockpitTag;
        int cockpitCycle;
        public bool CockpitActive => seat.Active;
        internal float LaserRecovery => laserTrigger.RecoveryFraction;
        public float CockpitBlend => seat.Blend;
        internal bool InstrumentsVisible => seat.Blend > .86f;
        internal float InstrumentScale => interior?.Magnification ?? 1;
        internal Vector2 InstrumentShift => interior?.Shift ?? Vector2.zero;
        bool SeatAvailable => !Dead && !comeback.Active && !(boarding?.Outside ?? false) && (boardingCamera == null || boardingCamera.Weight <= 0);

        void ResetCockpit()
        {
            bool start = false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            start = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cockpit") >= 0;
#endif
            start |= trial;
            seat.Reset(start);
            ResetCockpitTargets();
            SwitchCockpitTargets(start);
            // Prepare once during loading. Never disable the muzzle, animation, sockets or gameplay.
            if (interior == null)
            {
                exterior = visualMotion.GetComponentsInChildren<Renderer>(true);
                interior = new CockpitInterior(gameCamera.transform);
            }
        }

        // Return true when the brackets and wheel still belong to subsystem selection.
        bool ReadCockpitCommand(Keyboard keys, Mouse mouse)
        {
            cockpitCycle = 0;
            cockpitTag = false;
            if (!SeatAvailable || RepairSelectorOpen) return false;
            bool pad = ControllerArmed && ControllerConnected;
            bool key = combatArmed && keys != null;
            if (((key && keys.vKey.wasPressedThisFrame) ||
                 (pad && controllerActions.SwitchView)) && seat.Toggle())
            {
                if (!seat.Active) PauseOscar();
                SwitchCockpitTargets(seat.Active);
            }
            if (!seat.Active) return true;
            if (pad && controllerActions.Zoom && !controllerActions.RepairSelector)
            {
                cockpitCycle = controllerActions.CockpitCycle;
                cockpitTag = controllerActions.Breath;
            }
            if (key && largeCraft != null && (keys.leftAltKey.isPressed || keys.rightAltKey.isPressed)) return true;
            if (key)
            {
                if (keys.leftBracketKey.wasPressedThisFrame) --cockpitCycle;
                if (keys.rightBracketKey.wasPressedThisFrame) ++cockpitCycle;
                cockpitTag |= keys.yKey.wasPressedThisFrame;
            }
            if (combatArmed && mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) cockpitCycle = wheel > 0 ? -1 : 1;
            }
            return false;
        }

        void StepCockpitView(float dt)
        {
            bool was = seat.Active;
            seat.Step(dt, SeatAvailable, ReducedMotion);
            if (was && !seat.Active) SwitchCockpitTargets(false);
            if (!CabinActive && (was || seat.Active || seat.Blend > 0))
                sound.Combat?.CabinTone(seat.Active && sound.Realistic && sound.SoundEnabled);
            HideExterior(seat.Blend > .29f);
        }

        void HideExterior(bool hide)
        {
            if (hidden == hide || exterior == null) return;
            hidden = hide;
            foreach (var part in exterior)
                if (part != null) part.forceRenderingOff = hide;
        }

        void BlendCockpit(ref Vector3 position, ref Quaternion rotation, ref float lens)
        {
            float t = seat.Blend;
            if (t <= 0) return;
            // The eye is 1.25 m aft of the brow. Flight's attitude excludes
            // automatic bank and visual barrel roll. Never roll on a view switch.
            Vector3 eye = Flight.Position + Flight.Rotation * new Vector3(0, 1.2f, 2.41f);
            position = Vector3.Lerp(position, eye, t);
            Quaternion attitude = Flight.Rotation;
            if (!ReducedMotion && helm != null && helm.Active.Action == OscarAction.BarrelRoll)
                attitude *= Quaternion.AngleAxis(Flight.RollAngle * Mathf.Rad2Deg, Vector3.forward);
            rotation = Quaternion.Slerp(rotation, attitude, t);
            lens = Mathf.Lerp(lens, Mathf.Clamp(chaseCamera.FieldOfView - 8, 32, 65), t);
        }

        void PlaceCockpit(float lens)
        {
            if (interior == null) return;
            var pick = CockpitPick;
            Mesh hull = pick != null && !pick.Dead ? tripoHulls.ScannerMesh(pick.Combat.Role) : null;
            interior.Present(seat.Blend, lens, gameCamera.aspect, Flight, hull, ReducedMotion);
        }

        void DisposeCockpit()
        {
            HideExterior(false);
            interior?.Dispose();
            interior = null;
        }
    }
}
