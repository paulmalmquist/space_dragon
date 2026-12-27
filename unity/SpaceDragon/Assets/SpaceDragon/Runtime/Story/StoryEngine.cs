using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>The few calls that only exist in this Unity version, kept together so the rest compiles anywhere.</summary>
    internal static class StoryEngine
    {
        public static System.Action SavePhysics()
        {
            var previous = Physics.simulationMode;
            return () => Physics.simulationMode = previous;
        }
        public static void StepPhysicsOurselves() => Physics.simulationMode = SimulationMode.Script;
        public static void Throw(Rigidbody body, Vector3 speed) => body.linearVelocity = speed;
        public static void Reflect(Texture sky) => RenderSettings.customReflectionTexture = sky;
    }
}
