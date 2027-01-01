// Compile-only shapes of the Input System members the Dogfight, Town Drive and launch read. Not shipped.
// They return nothing useful: this project checks that the code compiles, it never runs it.
using System.Collections.Generic;

namespace UnityEngine.InputSystem
{
    namespace Controls
    {
        public class ButtonControl
        {
            public string name => "";
            public bool isPressed => false;
            public bool wasPressedThisFrame => false;
            public bool wasReleasedThisFrame => false;
            public float ReadValue() => 0;
        }
        public class KeyControl : ButtonControl { }
        public class AnyKeyControl : ButtonControl { }
        public class Vector2Control { public Vector2 ReadValue() => default; public Vector2 ReadUnprocessedValue() => default; }
        public class StickControl : Vector2Control { }
        public class DeltaControl : Vector2Control { }
        public class DpadControl : Vector2Control { public ButtonControl up, down, left, right; }
    }

    public class InputDevice
    {
        public bool added => false;
        public int deviceId => 0;
        public string displayName => "";
    }

    public class Keyboard : InputDevice
    {
        public static Keyboard current => null;
        public event System.Action<char> onTextInput { add { } remove { } }
        public Controls.KeyControl slashKey, backspaceKey, minusKey, equalsKey, leftCtrlKey, f6Key, f8Key;
        public Controls.AnyKeyControl anyKey;
        public IEnumerable<Controls.KeyControl> allKeys => new Controls.KeyControl[0];
        public Controls.KeyControl aKey, bKey, cKey, dKey, eKey, fKey, mKey, pKey, qKey, rKey, sKey, tKey, wKey, xKey, zKey;
        public Controls.KeyControl digit1Key, digit2Key, digit3Key, digit0Key, digit4Key, digit5Key, digit6Key, commaKey, periodKey, hKey, gKey, f4Key, f1Key, f3Key;
        public Controls.KeyControl spaceKey, enterKey, escapeKey, tabKey, leftShiftKey, rightShiftKey;
        public Controls.KeyControl leftBracketKey, rightBracketKey, vKey, yKey, leftAltKey, rightAltKey;
        public Controls.KeyControl leftArrowKey, rightArrowKey, upArrowKey, downArrowKey;
    }

    public class Gamepad : InputDevice
    {
        public static Gamepad current => null;
        public Controls.StickControl leftStick, rightStick;
        public Controls.DpadControl dpad;
        public Controls.ButtonControl buttonSouth, buttonWest, buttonEast, buttonNorth, startButton, selectButton,
            leftStickButton, rightStickButton, rightTrigger, leftTrigger, leftShoulder, rightShoulder;
        // IDualMotorRumble / IHaptics, as the Input System package declares them.
        public virtual void SetMotorSpeeds(float lowFrequency, float highFrequency) { }
        public virtual void PauseHaptics() { }
        public virtual void ResumeHaptics() { }
        public virtual void ResetHaptics() { }
    }

    public class Mouse : InputDevice
    {
        public static Mouse current => null;
        public Controls.ButtonControl leftButton, rightButton, middleButton;
        public Controls.DeltaControl delta;
        public Controls.Vector2Control position, scroll;
    }
}
