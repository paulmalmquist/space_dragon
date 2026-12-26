// Signatures only. This file stays outside the Unity project and must never handle real input.
namespace UnityEngine.InputSystem
{
    namespace Controls
    {
        public class ButtonControl
        {
            public bool isPressed => false;
            public bool wasPressedThisFrame => false;
        }
        public class KeyControl : ButtonControl { }
        public class Vector2Control { public Vector2 ReadValue() => default; }
        public class StickControl : Vector2Control { }
        public class DeltaControl : Vector2Control { }
    }

    public class Keyboard
    {
        public static Keyboard current => null;
        public Controls.KeyControl aKey, cKey, dKey, wKey, sKey, qKey, eKey, rKey, mKey;
        public Controls.KeyControl leftArrowKey, rightArrowKey, upArrowKey, downArrowKey;
        public Controls.KeyControl spaceKey, enterKey, numpadEnterKey, escapeKey, f3Key;
    }

    public class Gamepad
    {
        public static Gamepad current => null;
        public string displayName => "";
        public Controls.StickControl leftStick, rightStick;
        public Controls.Vector2Control dpad;
        public Controls.ButtonControl buttonSouth, startButton, rightStickButton, rightTrigger;
    }

    public class Mouse
    {
        public static Mouse current => null;
        public Controls.ButtonControl leftButton, rightButton;
        public Controls.DeltaControl delta;
    }
}
