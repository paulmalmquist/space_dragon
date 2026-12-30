using System;

namespace SpaceDragon.Traversal
{
    /// <summary>Seconds since the partner committed to a toss. This clock affects only the drawn pair.</summary>
    public readonly struct BoostPose
    {
        public const float CatchAt = .11f, ReleaseAt = .244f, FreeAt = .49f;
        public readonly float Gather, Drive, Push, Support, Carry, FollowThrough;
        public readonly bool Contact;

        public BoostPose(float age)
        {
            // Take the weight first. Drive from the adult's legs, then
            // straighten Luke's knees and let both hands follow him up.
            Gather = Ease(age / CatchAt);
            Drive = Ease((age - .126f) / .178f);
            Push = Ease((age - .14f) / .136f);
            FollowThrough = Math.Max(0, age - ReleaseAt);
            Support = Gather * (1 - Ease(FollowThrough / .11f));
            Carry = 1 - Ease(FollowThrough / (FreeAt - ReleaseAt));
            Contact = age >= CatchAt && age <= ReleaseAt;
        }

        private static float Ease(float amount)
        {
            float x = Math.Max(0, Math.Min(1, amount));
            return x * x * (3 - 2 * x);
        }
    }
}
