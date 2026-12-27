// The few extra math members chapter one needs, added to the shared stand-in in
// ../../dogfight-statetest/Shim/UnityMathShim.cs so that file can stay small.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public static partial class Mathf
    {
        /// <summary>A critically damped spring that never passes its target.</summary>
        public static float SmoothDamp(float current, float target, ref float currentVelocity, float smoothTime, float maxSpeed, float deltaTime)
        {
            smoothTime = Max(.0001f, smoothTime);
            float omega = 2f / smoothTime, x = omega * deltaTime;
            float decay = 1f / (1f + x + .48f * x * x + .235f * x * x * x);
            float furthest = maxSpeed * smoothTime, change = Clamp(current - target, -furthest, furthest), goal = current - change;
            float push = (currentVelocity + omega * change) * deltaTime;
            currentVelocity = (currentVelocity - omega * push) * decay;
            float next = goal + (change + push) * decay;
            if (target - current > 0f == next > target) { next = target; currentVelocity = 0f; }
            return next;
        }
        /// <summary>
        /// Smooth noise between 0 and 1. Ken Perlin's usual version: it moves the way Unity's does,
        /// though not through the same values, so nothing here may depend on an exact one.
        /// </summary>
        public static float PerlinNoise(float x, float y)
        {
            int Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return (int)((h ^ (h >> 16)) & 7); } }
            float Slope(int a, int b, float u, float v)
            {
                float angle = Hash(a, b) * PI / 4;
                return Cos(angle) * u + Sin(angle) * v;
            }
            float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
            int i = FloorToInt(x), j = FloorToInt(y);
            float p = x - i, q = y - j, u = Fade(p), v = Fade(q);
            float low = Lerp(Slope(i, j, p, q), Slope(i + 1, j, p - 1, q), u);
            float high = Lerp(Slope(i, j + 1, p, q - 1), Slope(i + 1, j + 1, p - 1, q - 1), u);
            return Clamp01(.5f + .7f * Lerp(low, high, v));
        }
        public static float GammaToLinearSpace(float value) => Pow(value, 2.2f);
        public static ushort FloatToHalf(float value) => 0;      // only ever a picture's brightness
    }

    public partial struct Vector3
    {
        /// <summary>Along the arc between two directions, with the length blended in a straight line.</summary>
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t)
        {
            t = Mathf.Clamp01(t);
            float from = a.magnitude, to = b.magnitude;
            if (from <= kEpsilon || to <= kEpsilon) return Lerp(a, b, t);
            Quaternion arc = Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.FromToRotation(a, b), t);
            return arc * (a / from) * Mathf.Lerp(from, to, t);
        }
        /// <summary>The same spring as Mathf.SmoothDamp, along whatever line is left to go.</summary>
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, float smoothTime, float maxSpeed, float deltaTime)
        {
            smoothTime = Mathf.Max(.0001f, smoothTime);
            float omega = 2f / smoothTime, x = omega * deltaTime;
            float decay = 1f / (1f + x + .48f * x * x + .235f * x * x * x);
            Vector3 change = ClampMagnitude(current - target, maxSpeed * smoothTime), goal = current - change;
            Vector3 push = (currentVelocity + omega * change) * deltaTime;
            currentVelocity = (currentVelocity - omega * push) * decay;
            Vector3 next = goal + (change + push) * decay;
            if (Dot(target - current, next - target) > 0f) { next = target; currentVelocity = zero; }
            return next;
        }
        public static float SignedAngle(Vector3 from, Vector3 to, Vector3 axis) => Angle(from, to) * Mathf.Sign(Dot(axis, Cross(from, to)));
    }

    public partial class Object
    {
        /// <summary>Looks through what the scene held before the story opened.</summary>
        public static T[] FindObjectsByType<T>(FindObjectsInactive hidden, FindObjectsSortMode order) where T : class
        {
            var all = new List<T>();
            foreach (var root in Scene.Roots) all.AddRange(root.transform.GetComponentsInChildren<T>(true));
            return all.ToArray();
        }
        public static T FindFirstObjectByType<T>(FindObjectsInactive hidden) where T : class
        {
            var all = FindObjectsByType<T>(hidden, FindObjectsSortMode.None);
            return all.Length > 0 ? all[0] : null;
        }
    }
}
