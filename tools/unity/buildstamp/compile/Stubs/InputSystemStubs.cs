// Compile-only shape of the one Input System member the build stamp reads. Not shipped.
namespace UnityEngine.InputSystem
{
    namespace Controls
    {
        public class KeyControl { public bool wasPressedThisFrame => false; }
    }

    public class Keyboard
    {
        public static Keyboard current => null;
        public Controls.KeyControl f2Key;
    }
}
