using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Two hands that hold each other. The big hand hangs with its palm to the back, the small one comes up behind it, palms
    /// meet and then the fingers close, each round the other. Before this both wrists went to the same place and nothing turned
    /// them, so fingers came out through the other hand.
    /// </summary>
    internal abstract partial class StoryStage
    {
        /// <summary>
        /// How a small hand lies in a grown-up's: its wrist, and which way its fingers and its palm point, all seen from the big
        /// hand (along the fingers, out of the palm, toward the thumb), and how far each one closes. Found on the family's own
        /// skin by HoldSearch in tools/unity/walk-meter, which puts others here to try them. TouchTests checks that they touch and
        /// don't sink in. New bodies need new holds.
        /// </summary>
        private readonly struct Grasp
        {
            public readonly Vector3 wrist, fingers, palm; public readonly float big, small;
            /// <summary>How far the big hand leans toward the small one and ahead, how far its palm turns toward the small one, where the small elbow points (0 beside, 1 ahead), and how far in front of their shoulders they hold hands.</summary>
            public readonly float lean, ahead, turn, elbow, front;
            public Grasp(Vector3 wrist, Vector3 fingers, Vector3 palm, float big, float small, float lean, float ahead, float turn, float elbow, float front) { this.wrist = wrist; this.fingers = fingers; this.palm = palm; this.big = big; this.small = small; this.lean = lean; this.ahead = ahead; this.turn = turn; this.elbow = elbow; this.front = front; }
            public static Grasp Mix(Grasp a, Grasp b, float t) => new Grasp(Vector3.Lerp(a.wrist, b.wrist, t), Vector3.Slerp(a.fingers, b.fingers, t), Vector3.Slerp(a.palm, b.palm, t), Mathf.Lerp(a.big, b.big, t), Mathf.Lerp(a.small, b.small, t),
                Mathf.Lerp(a.lean, b.lean, t), Mathf.Lerp(a.ahead, b.ahead, t), Mathf.Lerp(a.turn, b.turn, t), Mathf.Lerp(a.elbow, b.elbow, t), Mathf.Lerp(a.front, b.front, t));
        }
        private static Grasp LittleHand = new Grasp(new Vector3(.1198f, .0611f, -.0016f), new Vector3(-.9972f, -.0350f, -.0665f), new Vector3(.0237f, -.9863f, .1635f), .649f, .815f, -.111f, .459f, .681f, .490f, .021f);     // Lyla and Luna, .90 m tall
        private static Grasp BiggerHand = new Grasp(new Vector3(.1041f, .0850f, -.0390f), new Vector3(-.3012f, -.2263f, .9263f), new Vector3(-.0010f, -.9714f, -.2376f), .451f, .673f, -.350f, .675f, .274f, .994f, .146f);     // Luke, 1.24 m

        // The same for arms that stretch out to each other, before they fly and in the air.
        private static Grasp LittleOut = new Grasp(new Vector3(.1234f, .0699f, .0033f), new Vector3(-.9227f, -.3320f, .1962f), new Vector3(.3707f, -.9037f, .2143f), .240f, .842f, -.330f, .355f, .183f, .735f, .158f);
        private static Grasp BiggerOut = new Grasp(new Vector3(.1170f, .0850f, -.0385f), new Vector3(-.6303f, -.1375f, .7641f), new Vector3(.3299f, -.9383f, .1033f), .459f, .638f, .513f, -.102f, -.656f, .152f, -.012f);

        private static float ArmLength(StoryRig who, string side)
        {
            var elbow = who.Bone(side + "Forearm").position;
            return (who.Bone(side + "UpperArm").position - elbow).magnitude + (who.Bone(side + "Hand").position - elbow).magnitude;
        }

        /// <summary>For a scene that opens with hands already held: nobody is seen reaching.</summary>
        private void Joined(Clasp one)
        {
            // They stand as they were in the last scene until their first tick, with their shoulders somewhere else.
            foreach (var who in new[] { one.a, one.b }) { who.Tick(.001f); who.Cut(); }
            one.near = 1; Join(one);
            foreach (var reach in new[] { one.aLeft ? one.a.left : one.a.right, one.bLeft ? one.b.left : one.b.right }) { reach.weight = 1; reach.grip = reach.gripGoal; reach.still = 1; }
        }

        private void Join(Clasp one)
        {
            bool first = one.a.height > one.b.height;
            StoryRig big = first ? one.a : one.b, small = first ? one.b : one.a;
            bool left = first ? one.aLeft : one.bLeft;                                 // which hand the grown-up gives. The child gives the other
            StoryRig.Reach p = left ? big.left : big.right, q = left ? small.right : small.left;
            string l = left ? "L " : "R ", r = left ? "R " : "L ";
            Vector3 s = big.Bone(l + "UpperArm").position, t = small.Bone(r + "UpperArm").position;
            float up = flying ? flockTilt : 0;
            var side = t - s; side.y *= up; side = side.normalized;                    // from the big shoulder to the small one
            var ahead = Vector3.Cross(side, Vector3.up).normalized * (left ? -1 : 1);

            float reachBig = big.height * .315f, reachSmall = small.height * .315f;
            // Next to each other, or in a row with their arms stretched out.
            if (!one.begun) { one.beside = flying ? 0 : 1; one.besideSpeed = 0; }
            if (step > 0) one.beside = Mathf.SmoothDamp(one.beside, flying ? 0 : 1, ref one.besideSpeed, .30f, 99, step);
            float beside = Mathf.SmoothStep(0, 1, one.beside);
            float tall = Mathf.InverseLerp(.90f, 1.24f, small.height);
            var grasp = Grasp.Mix(Grasp.Mix(LittleOut, BiggerOut, tall), Grasp.Mix(LittleHand, BiggerHand, tall), beside);

            // Skipping along, or going down a step first, moves one shoulder and not the other. Both arms take some of that, the longer one more, and the hands settle after.
            float lower = t.y - s.y;
            if (!one.begun) { one.level = lower; one.levelSpeed = 0; }
            if (step > 0) one.level = Mathf.SmoothDamp(one.level, lower, ref one.levelSpeed, .45f, 99, step);
            // The longer arm hangs nearly straight, and a little less so beside somebody who skips along. Two arms as long as each other hang bent.
            float bigArm = ArmLength(big, l), smallArm = ArmLength(small, r), skips = Mathf.InverseLerp(.2f, .9f, small.speed);
            if (!one.begun) one.skips = skips;
            one.skips = Mathf.Lerp(one.skips, skips, 1 - Mathf.Exp(-step / (skips > one.skips ? .20f : .60f)));
            var middle = Vector3.Lerp(s, t, reachBig / (reachBig + reachSmall)) + ahead * (grasp.front * (1 - up));
            // An arm that also reaches out to somebody ahead doesn't hang as low.
            var off = middle - s; off.y = 0; float share = Mathf.Lerp(.92f, .80f, one.skips) * bigArm, out2 = Mathf.Min(off.sqrMagnitude, share * share * .85f);
            float bounce = (lower - one.level) * .85f, room = bigArm * .95f - share;
            if (bounce < 0) bounce = -room * (1 - Mathf.Exp(bounce / room));                    // it runs out of arm little by little
            float hang = Mathf.Max(-Mathf.Sqrt(share * share - out2), one.level - reachSmall * .74f) - Mathf.Abs(grasp.wrist.x) * .5f + bounce;
            middle.y = Mathf.Lerp(s.y + hang + .012f * Mathf.Sin((float)clock * 3.1f + one.swing), middle.y - .02f, up);

            // The hands lie along the arms: hanging beside a small one who reaches up, stretched out between people further apart.
            Vector3 mine = (middle - s).normalized, theirs = (middle - t).normalized;
            var fingers = ((mine - theirs).normalized + side * grasp.lean + ahead * grasp.ahead).normalized;
            var palm = Vector3.ProjectOnPlane(side * grasp.turn - ahead, fingers).normalized;
            // Both hands turn as one, and never faster than arms do.
            var turn = Quaternion.Inverse(big.root.rotation) * Quaternion.LookRotation(fingers, palm);
            one.turn = one.begun ? Quaternion.Slerp(one.turn, turn, 1 - Mathf.Exp(-step / .10f)) : turn; one.begun = true;
            fingers = big.root.rotation * one.turn * Vector3.forward; palm = big.root.rotation * one.turn * Vector3.up;
            var thumb = Vector3.Cross(fingers, palm) * (left ? 1 : -1);
            Vector3 Way(Vector3 v) => fingers * v.x + palm * v.y + thumb * v.z;

            // Palms meet first. The fingers close once both hands are there.
            // Compare wrists in the same moving frame. The world targets from
            // the previous tick can be several hand lengths behind in flight.
            var delta = small.Bone(r + "Hand").position - big.Bone(l + "Hand").position;
            bool together = (delta - (q.target - p.target)).sqrMagnitude < .0016f;
            bool there = p.weight > .90f && q.weight > .90f && together;
            one.near = Mathf.MoveTowards(one.near, there || one.near > .3f ? 1 : 0, step / .32f);
            float closed = Ease(one.near);
            // A few millimetres of clearance for the gloves. Keep the palms
            // opposed as the torso pitches through the banking turn.
            // Fit the palm in the moving hand frame. Lyla's knuckles
            // settle past Paul's thumb as the upright grip rolls to prone.
            // Both offsets are in metres (fingers, palm normal, thumb).
            float lining = big == paul && small == luke ? .0018f : 0;
            var between = Way(grasp.wrist) + palm * (.045f * (1 - closed) + (.006f + lining) * up);
            p.padWeight = q.padWeight = 1;
            if (big == paul && small == lyla)
            {
                var upright = new Vector3(.0036f, .0045f, -.0006f);
                var prone = new Vector3(.0064f, .0012f, .0015f);
                var fit = Vector3.Lerp(upright, prone, Mathf.SmoothStep(0, 1, up));
                between += Way(fit) * Mathf.SmoothStep(0, 1, closed);
                // The standing grasp already curls around the little hand.
                // Add distal flexion only as the load moves down the fingers.
                p.padWeight = q.padWeight = Mathf.SmoothStep(.08f, .84f, up);
            }
            Vector3 at = middle - between * .5f, other = middle + between * .5f;

            // Nobody's arm is longer than it is, so the place moves to where both can reach. The last bit goes little by little.
            // When both arms reach their limits, share the remaining separation
            // in proportion to reach instead of pulling the last wrist into place.
            bigArm *= .975f; smallArm *= .975f;
            var span = t - between - s;
            if (span.sqrMagnitude > (bigArm + smallArm) * (bigArm + smallArm))
            {
                at = s + span * (bigArm / (bigArm + smallArm));
                other = at + between;
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 far = at - s, back = far.normalized * (far.magnitude - (i == 0 ? StoryRig.Stretch(far.magnitude, bigArm, .12f) : Mathf.Min(far.magnitude, bigArm)));
                at -= back; other -= back;
                far = other - t; back = far.normalized * (far.magnitude - (i == 0 ? StoryRig.Stretch(far.magnitude, smallArm, .12f) : Mathf.Min(far.magnitude, smallArm)));
                at -= back; other -= back;
            }

            p.greeting = q.greeting = closed;
            p.To(at); p.hand = big.HandTurn(left, fingers, palm);
            q.To(other); q.hand = small.HandTurn(!left, Way(grasp.fingers), Way(grasp.palm));
            float wrap = Mathf.SmoothStep(0, 1, (closed - .09f) / .91f);
            p.gripGoal = Mathf.Lerp(.12f, grasp.big, wrap);
            q.gripGoal = Mathf.Lerp(.12f, grasp.small, closed);
            p.stillGoal = q.stillGoal = 1; p.speed = q.speed = 3.5f;
            // Going there is calm. A hand that's held goes where the other one goes, however much its own shoulder bounces.
            p.brisk = q.brisk = 1 + 2 * closed; p.tied = q.tied = closed * closed;
            // Elbows. The grown-up's points back, not out like a wing. A raised one bends forward, so the small wrist stays straight.
            p.pole = big.root.rotation * Vector3.Slerp(new Vector3(left ? -.55f : .55f, -1, -.45f).normalized, new Vector3(left ? -.25f : .25f, -.3f, -1).normalized, beside);
            q.pole = Vector3.Slerp(small.root.rotation * new Vector3(left ? .55f : -.55f, -1, -.45f).normalized, (Vector3.Slerp(-side, ahead, grasp.elbow) - small.root.up * .3f).normalized, beside);
        }
    }
}
