using UnityEngine;

namespace SpaceDragon.Family
{
    /// <summary>Shared acting cues. A performance owns its local clock and targets.</summary>
    public sealed class FamilyMotion
    {
        public readonly float Phase, BreathRate, BlinkInterval;
        public const float HeadResponse = .17f, EyeResponse = .045f, NeckShare = .42f;
        public const float ShoulderFollow = .095f;
        readonly float firstBlink;

        internal FamilyMotion(int seed, float rate, float interval)
        {
            Phase = seed * 2.39996f;
            BreathRate = rate;
            BlinkInterval = interval;
            firstBlink = 1 + 3 * new System.Random(seed).Next(1000) / 1000f;
        }

        public float Breath(float time, float speechPhase = 0)
        {
            float angle = Phase + time * BreathRate + speechPhase;
            return Mathf.Sin(angle) + .15f * Mathf.Sin(2 * angle);
        }

        // Unequal intervals and a quicker closing stroke. Looking across
        // the room may prompt an earlier blink, sleep holds the lids shut.
        public float BlinkAge(float time)
        {
            float t = Mathf.Repeat(time - firstBlink, BlinkInterval * 2);
            return t < BlinkInterval * 1.09f ? t : t - BlinkInterval * 1.09f;
        }

        public float Glance(float time) => Mathf.Sin(time * 1.6f + Phase);
        public Vector2 RestingGaze(float time) => new Vector2(.23f * Glance(time), .03f);

        public static float Lid(float age) => Mathf.SmoothStep(0, 1, age / .067f)
            * (1 - Mathf.SmoothStep(0, 1, (age - .089f) / .123f));

        public static Vector2 EyeTarget(float yaw, float pitch) =>
            new Vector2(Mathf.Clamp(yaw / 17, -1, 1), Mathf.Clamp(pitch / 12, -1, 1));

        public static float Openness(float left, float right) => 1 - Mathf.Clamp01(Mathf.Max(left, right));

        public static float Squint(float open, float wide, float squint, float smile) =>
            open * (1 - Mathf.Clamp01(wide)) * Mathf.Clamp01(squint + .33f * smile);
    }
}
