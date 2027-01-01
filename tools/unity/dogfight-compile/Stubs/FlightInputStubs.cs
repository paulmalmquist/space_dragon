// Shape-only low-level flight inputs for standalone Dogfight builds. JourneyCompile
// has separate Input System stubs and shares only InputSystemStubs.cs with us.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
namespace UnityEngine.InputSystem
{
    public enum Key { F1, LeftArrow, RightArrow, UpArrow, DownArrow, A, Tab, Digit1, Digit2, Digit3, LeftShift, Q, E, B, Space, Enter, T, R, F, RightBracket }

    namespace LowLevel
    {
        public struct KeyboardState { public KeyboardState(params Key[] pressedKeys) { } }
        public struct MouseState { public Vector2 position; public ushort buttons; }
    }

    public static class InputSystem
    {
        public static void RegisterLayout(string json, string name = null) { }
        public static InputDevice AddDevice(string layout, string name = null) => null;
        public static void RemoveDevice(InputDevice device) { }
        public static void QueueStateEvent<T>(InputDevice device, T state, double time = -1) where T : struct { }
    }
}
#endif
