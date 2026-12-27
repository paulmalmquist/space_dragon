// Unity 6 calls the 2021.3 reference modules don't have. Runtime/Story/StoryEngine.cs is the real one.
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    internal static class StoryEngine
    {
        public static System.Action SavePhysics() => () => { };
        public static void StepPhysicsOurselves() { }
        public static void Throw(Rigidbody body, Vector3 speed) { }
        public static void Reflect(Texture sky) { }
    }
}
