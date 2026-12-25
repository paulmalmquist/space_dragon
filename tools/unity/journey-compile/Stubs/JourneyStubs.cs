// Compile-only shapes of the members that Town Drive and the launch use. Not shipped.
namespace Unity.Cinemachine
{
    public class CinemachineBrain : UnityEngine.MonoBehaviour
    {
        public enum UpdateMethods { FixedUpdate, LateUpdate, SmartUpdate, ManualUpdate }
        public UpdateMethods UpdateMethod;
        public void ResetState() { }
        public void ManualUpdate(int currentFrame, float deltaTime) { }
    }
}

namespace UnityEngine.InputSystem
{
    public enum Key { None, Space, A, D, S, W, LeftShift }
    public static class InputSystem
    {
        public static void RegisterLayout(string json, string name = null) { }
        public static InputDevice AddDevice(string layout, string name = null) => null;
        public static void RemoveDevice(InputDevice device) { }
        public static void QueueStateEvent<T>(InputDevice device, T state, double time = -1) where T : struct { }
    }
    namespace LowLevel
    {
        public struct KeyboardState { public KeyboardState(params Key[] pressedKeys) { } }
    }
}

namespace SpaceDragon.TownDrive.Runtime
{
    // Unity 2022 added these two calls. The public reference is 2021, so this nearer name stands in.
    internal static class RenderPipeline
    {
        public static bool SupportsRenderRequest<T>(UnityEngine.Camera camera, T request) => false;
        public static void SubmitRenderRequest<T>(UnityEngine.Camera camera, T request) { }
    }
}
