using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// A seated Bip01 chain. Measure once in the actor's bind pose, then solve
    /// after the torso and clavicles have moved. Only rotations are changed.
    /// </summary>
    internal sealed class CabinLimb
    {
        readonly Transform root;
        readonly bool arm, left;
        readonly Quaternion upperBind, lowerBind, endBind, endInFrame;
        readonly Transform contactBone;
        readonly Vector3 contactPoint;
        readonly Digit[] digits;
        Vector3 lastAxis, lastBend;
        float lastRoll;

        public Transform Upper { get; }
        public Transform Lower { get; }
        public Transform End { get; }
        public float UpperLength { get; }
        public float LowerLength { get; }
        public float Reach => UpperLength + LowerLength;
        public Vector3 Contact => contactBone.TransformPoint(contactPoint);
        internal Transform FingerJoint(int digit, int segment) => digits[digit * 3 + segment].Joint;

        public CabinLimb(CabinActor actor, bool left, bool arm)
        {
            root = actor.Root;
            this.left = left;
            this.arm = arm;
            string side = left ? "L " : "R ";
            Upper = actor.Bone(side + (arm ? "UpperArm" : "Thigh"));
            Lower = actor.Bone(side + (arm ? "Forearm" : "Calf"));
            End = actor.Bone(side + (arm ? "Hand" : "Foot"));

            // Use local bone lengths even if the render room is kilometres
            // from the gameplay origin. Subtracting world positions loses mm.
            Vector3 first = Upper.TransformVector(Lower.localPosition);
            Vector3 second = Lower.TransformVector(End.localPosition);
            UpperLength = first.magnitude;
            LowerLength = second.magnitude;
            Vector3 hinge = Vector3.Cross(first.normalized, second.normalized);
            if (hinge.sqrMagnitude < 1e-8f)
                hinge = Vector3.Cross(Fallback(), first);
            upperBind = Quaternion.Inverse(Quaternion.LookRotation(first, hinge)) * Upper.rotation;
            lowerBind = Quaternion.Inverse(Quaternion.LookRotation(second, hinge)) * Lower.rotation;
            endBind = End.localRotation;

            if (!arm)
            {
                var toe = actor.Bone(side + "Toe0");
                Vector3 up = End.InverseTransformDirection(root.up);
                Vector3 ahead = Vector3.ProjectOnPlane(toe.localPosition, up);
                endInFrame = Quaternion.Inverse(Quaternion.LookRotation(ahead, up));
                contactBone = End;
                contactPoint = actor.Heel(left);
                return;
            }

            // The two palms are mirrored. The middle knuckle gives the
            // pointing axis, and index to little finger fixes palm roll.
            Vector3 along = actor.Bone(side + "Finger2").localPosition;
            Vector3 across = actor.Bone(side + "Finger1").localPosition
                - actor.Bone(side + "Finger4").localPosition;
            Vector3 back = Vector3.Cross(along, across) * (left ? 1 : -1);
            endInFrame = Quaternion.Inverse(Quaternion.LookRotation(along, back));
            digits = new Digit[15];
            for (int f = 0; f < 5; ++f)
            {
                Quaternion bind = endInFrame, open = endInFrame, pressed = endInFrame;
                for (int j = 0; j < 3; ++j)
                {
                    var joint = actor.Bone(side + "Finger" + f + (j == 0 ? "" : j.ToString()));
                    bind *= joint.localRotation;
                    int i = 3 * f + j;
                    Vector4 angles = Poses[i];
                    Quaternion a = Pose(bind, angles.x, angles.y);
                    Quaternion b = Pose(bind, angles.z, angles.w);
                    digits[i] = new Digit(joint, Quaternion.Inverse(open) * a, Quaternion.Inverse(pressed) * b);
                    open = a;
                    pressed = b;
                }
            }
            contactBone = digits[5].Joint;
            contactPoint = actor.FingerPad(left);
        }

        // Phalanx pitch and spread in the palm frame, poised then pressing.
        // Preserve the natural roll of each digit. All Bip01 fingers extend
        // down their local -X, including the thumb and the opposite glove.
        static readonly Vector4[] Poses =
        {
            new Vector4( 9, 33, 13, 26), new Vector4(15, 17, 20, 10), new Vector4(17,  4, 27, -3),
            new Vector4(20,  2, 34,  1), new Vector4(42,  2, 55,  1), new Vector4(59,  2, 65,  1),
            new Vector4( 8, -2, 19, -1), new Vector4(21, -2, 36, -1), new Vector4(33, -2, 49, -1),
            new Vector4(11, -5, 23, -4), new Vector4(26, -5, 43, -4), new Vector4(38, -5, 56, -4),
            new Vector4(15,-10, 28, -7), new Vector4(30,-10, 47, -7), new Vector4(42,-10, 61, -7)
        };

        Quaternion Pose(Quaternion bind, float pitch, float spread)
        {
            Vector3 direction = Quaternion.Euler(pitch, left ? spread : -spread, 0) * Vector3.forward;
            return Quaternion.FromToRotation(bind * Vector3.left, direction) * bind;
        }

        readonly struct Digit
        {
            public readonly Transform Joint;
            readonly Quaternion open, pressed;

            public Digit(Transform joint, Quaternion open, Quaternion pressed)
            {
                Joint = joint;
                this.open = open;
                this.pressed = pressed;
            }

            public Quaternion At(float curl) => Quaternion.Slerp(open, pressed, curl);
        }

        Quaternion Orient(Vector3 forward, Vector3 normal)
        {
            Vector3 up = normal.sqrMagnitude < 1e-8f ? root.up : -normal.normalized;
            var tangent = Vector3.ProjectOnPlane(forward, up);
            if (tangent.sqrMagnitude < 1e-8f) tangent = Vector3.ProjectOnPlane(root.forward, up);
            if (tangent.sqrMagnitude < 1e-8f) tangent = Vector3.ProjectOnPlane(root.up, up);
            return Quaternion.LookRotation(tangent, up) * endInFrame;
        }

        // Walk back through the index joints so curling the glove changes
        // wrist position while the contact stays on the same physical key.
        Vector3 LocalOffset(float curl)
        {
            Vector3 point = contactPoint;
            if (arm)
                for (int i = 5; i >= 3; --i)
                    point = digits[i].Joint.localPosition + digits[i].At(curl) * point;
            return Vector3.Scale(End.lossyScale, point);
        }

        /// <summary>World vector from wrist or ankle to its contact point, without posing the rig.</summary>
        public Vector3 Offset(Vector3 forward, Vector3 normal, float curl) =>
            Orient(forward, normal) * LocalOffset(curl);

        Vector3 Fallback()
        {
            float sign = left ? -1 : 1;
            return root.TransformDirection(arm ? new Vector3(sign * .55f, -1, -.45f)
                : new Vector3(sign * .12f, .1f, 1));
        }

        // Near the pole singularity, carry the bend around with the limb.
        // A millimetre of shoulder sway must not flip an elbow through the chest.
        Vector3 Bend(Vector3 axis, Vector3 hint)
        {
            var bend = Vector3.ProjectOnPlane(hint, axis);
            float weight = Mathf.InverseLerp(.025f, .16f, bend.magnitude / Reach);
            if (weight < 1)
            {
                Vector3 keep = Vector3.ProjectOnPlane(lastBend, axis);
                if (keep.sqrMagnitude < 1e-6f) keep = Vector3.ProjectOnPlane(Fallback(), axis);
                if (keep.sqrMagnitude < 1e-6f) keep = Vector3.ProjectOnPlane(root.right, axis);
                if (weight <= 0) bend = keep;
                else bend = Quaternion.AngleAxis(Vector3.SignedAngle(keep, bend, axis)
                    * Mathf.SmoothStep(0, 1, weight), axis) * keep;
            }
            lastAxis = axis;
            lastBend = bend.normalized;
            return lastBend;
        }

        // Ease into the last few degrees of extension. Even an unreachable
        // target cannot stretch a bone, invert the joint or lock it straight.
        float Length(float distance)
        {
            float start = .97f * Reach;
            float give = .028f * Reach;
            if (distance > start) return start + give * (1 - Mathf.Exp((start - distance) / give));
            float fold = arm ? .33f : .30f;
            return Mathf.Max(distance, Mathf.Max(fold * Reach, Mathf.Abs(UpperLength - LowerLength) + .001f));
        }

        /// <summary>
        /// World points for the index pad or boot heel and the elbow or knee
        /// pole. Forward runs along the surface, normal points into it.
        /// </summary>
        public void Place(Vector3 target, Vector3 pole, Vector3 forward, Vector3 normal, float curl)
        {
            Quaternion rotation = Orient(forward, normal);
            Vector3 start = Upper.position;
            Vector3 to = (target - start) - rotation * LocalOffset(curl);
            float requested = to.magnitude;
            Vector3 axis = requested > .0001f ? to / requested
                : lastAxis.sqrMagnitude > .5f ? lastAxis : root.forward;
            Vector3 bend = Bend(axis, pole - start);
            float length = Length(requested);
            float along = (UpperLength * UpperLength + length * length - LowerLength * LowerLength) / (2 * length);
            float perpendicular = Mathf.Sqrt(Mathf.Max(0, UpperLength * UpperLength - along * along));
            Vector3 first = axis * along + bend * perpendicular;
            Vector3 second = axis * length - first;
            Vector3 hinge = Vector3.Cross(bend, axis);
            Upper.rotation = Quaternion.LookRotation(first, hinge) * upperBind;
            Quaternion lower = Quaternion.LookRotation(second, hinge) * lowerBind;
            if (arm)
            {
                // Share pronation with the forearm. Twist about its own
                // long axis preserves the solved elbow and wrist positions.
                Quaternion delta = rotation * Quaternion.Inverse(lower * endBind);
                Vector3 direction = second.normalized;
                float spin = delta.x * direction.x + delta.y * direction.y + delta.z * direction.z;
                float angle = 2 * Mathf.Atan2(spin, delta.w) * Mathf.Rad2Deg;
                lastRoll += Mathf.DeltaAngle(lastRoll, angle);
                lower = Quaternion.AngleAxis(Mathf.Clamp(lastRoll * .65f, -100, 100), direction) * lower;
                for (int i = 0; i < digits.Length; ++i)
                    digits[i].Joint.localRotation = digits[i].At(curl);
            }
            Lower.rotation = lower;
            End.rotation = rotation;
        }
    }
}
