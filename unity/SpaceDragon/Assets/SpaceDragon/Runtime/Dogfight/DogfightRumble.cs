using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.Dogfight
{
    // SD-185 (Paul, December 28: "Add rumble"). Sends RumbleState to the pad in use. Rumble only: no adaptive
    // triggers, no light bar. The motors stop whenever the game pauses, loses focus, the pad isn't the controller
    // being used, or the scene unloads.
    public sealed partial class DogfightEncounter
    {
        readonly RumbleState rumble = new RumbleState { Setting = RequestedRumble() };
        Gamepad rumblePad; float sentLow = -1, sentHigh = -1; bool wasOutside;
        public string RumbleLabel => rumble.Setting.ToString().ToUpperInvariant();
        public float RumbleLow => rumble.Low;
        public float RumbleHigh => rumble.High;
        public void CycleRumble() { rumble.Setting = RumbleState.Next(rumble.Setting); if (rumble.Setting != RumbleState.Strength.Off) rumble.Pulse(RumbleState.Cue.HitTaken); }

        static RumbleState.Strength RequestedRumble()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            var args = System.Environment.GetCommandLineArgs();
#else
            var args = new string[0]; // the web player has no command line
#endif
            int i = System.Array.IndexOf(args, "-rumble");
            if (i < 0 || i + 1 >= args.Length) return RumbleState.Strength.Full;
            return args[i + 1] == "off" ? RumbleState.Strength.Off : args[i + 1] == "half" ? RumbleState.Strength.Half : RumbleState.Strength.Full;
        }

        void Rumble(RumbleState.Cue cue, float scale = 1) => rumble.Pulse(cue, scale);

        /// <summary>Once per rendered frame, after the simulation.</summary>
        void TickRumble(float realDt)
        {
            bool outside = boarding != null && boarding.Outside;
            if (outside && !wasOutside) Rumble(RumbleState.Cue.Deploy);
            else if (!outside && wasOutside) Rumble(RumbleState.Cue.Aboard);
            wasOutside = outside;
            rumble.Hold(!Dead && Flight.Boosting ? .12f : 0, lastBeam ? .30f : 0);
            rumble.Alarm(!Dead && Tactics.IncomingLockedMissile);
            bool silent = Paused || !ControllerConnected || !UsingController;
            rumble.Tick(realDt, silent);
            Send(rumble.Low, rumble.High);
        }

        void Send(float low, float high)
        {
            var pad = Gamepad.current;
            if (pad != rumblePad) { StopRumble(); rumblePad = pad; }
            if (pad == null || !pad.added) return;
            // Never coalesce the last step to silence, even after a very soft pulse.
            if (low == sentLow && high == sentHigh) return;
            if ((low > 0 || high > 0) && Mathf.Abs(low - sentLow) < .01f && Mathf.Abs(high - sentHigh) < .01f) return;
            if (low <= 0 && high <= 0) pad.ResetHaptics(); else pad.SetMotorSpeeds(low, high);
            sentLow = low; sentHigh = high;
        }

        void StopRumble()
        {
            rumble.Clear();
            if (rumblePad != null && rumblePad.added) rumblePad.ResetHaptics();
            sentLow = sentHigh = 0;
        }

        void OnDisable() => StopRumble();
    }
}
