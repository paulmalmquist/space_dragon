using SpaceDragon.Family;
using SpaceDragon.Traversal;
using UnityEngine;

namespace SpaceDragon.Playground
{
    /// <summary>
    /// A wall pose for the shared Luke rig. Distances are in metres. The
    /// fixed-step controller supplies the face and the moment of transfer
    /// to the roof. Only the render skeleton is moved here.
    /// </summary>
    internal sealed class ClimbPose
    {
        readonly Transform hips, shoulders, head;
        readonly Quaternion hipRest, chestRest, headRest;
        readonly Limb leftHand, rightHand, leftBoot, rightBoot;
        readonly float size;
        ClimbSurface face;
        Vector3 last, direction, lipHips;
        float phase, load, finishing;

        // The review meter compares the solved joint to its locked world
        // target. LH, RH, LF and RF are bits 0, 1, 2 and 3 respectively.
        public int Plants { get; private set; }
        public float Slip { get; private set; }
        public float MantlePhase { get; private set; }

        public ClimbPose(FamilyCivilian actor)
        {
            hips = actor.Bone("Pelvis");
            shoulders = actor.Bone("Spine1");
            head = actor.Bone("Head");
            var inverse = Quaternion.Inverse(actor.Root.rotation);
            hipRest = inverse * hips.rotation;
            chestRest = inverse * shoulders.rotation;
            headRest = inverse * head.rotation;
            leftHand = new Limb(actor, true, true, 1, 0);
            rightHand = new Limb(actor, false, true, 2, .5f);
            leftBoot = new Limb(actor, true, false, 4, .27f);
            rightBoot = new Limb(actor, false, false, 8, .77f);
            size = leftHand.Length / .38f;
        }

        public Quaternion BootOrientation(bool left) => (left ? leftBoot : rightBoot).Orientation;
        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        public void Apply(in PersonFrame frame, float dt, bool snap)
        {
            Plants = 0;
            Slip = MantlePhase = 0;
            bool onFace = frame.mode == HeroMode.Climb && frame.wall != null;
            bool reset = snap || (frame.position - last).sqrMagnitude > 4;
            if (reset) { face = null; finishing = 0; }

            if (onFace)
            {
                if (frame.wall != face || finishing > 0)
                {
                    leftHand.Clear(); rightHand.Clear(); leftBoot.Clear(); rightBoot.Clear();
                    face = frame.wall;
                    phase = finishing = 0;
                    direction = Vector3.up;
                    last = frame.position;
                    load = snap ? .12f : 0;
                }
                load += dt;
            }
            else
            {
                if (face == null) return;
                // The controller steps inward and up in one tick. Preserve
                // the last visible hips while the planted knee rolls over.
                if ((finishing <= 0 && (frame.events & HeroEvent.Mantle) == 0) ||
                    frame.mode != HeroMode.Ground)
                {
                    face = null;
                    return;
                }
                finishing += dt;
                if (finishing >= .19f) { face = null; return; }
            }

            Vector3 up = Vector3.up;
            var normal = (face.alongX ? Vector3.forward : Vector3.right) * (float)face.facing;
            var across = Vector3.Cross(up, -normal);
            var facing = Quaternion.LookRotation(-normal, up);
            var advance = Vector3.ProjectOnPlane(frame.position - last, normal);
            if (onFace && advance.sqrMagnitude > .000001f)
            {
                // Integrate actual wall travel, including a traverse or
                // descent. Stopping the stick leaves all four contacts still.
                direction = Vector3.RotateTowards(direction, advance.normalized, dt * 28, 0);
                direction = Vector3.ProjectOnPlane(direction, normal).normalized;
                if (direction.sqrMagnitude < .5f) direction = advance.normalized;
                phase = Mathf.Repeat(phase + advance.magnitude / Cycle, 1);
            }
            if (onFace) last = frame.position;
            float distance = (float)face.at * (float)face.facing;
            var wall = last + normal * (distance - Vector3.Dot(last, normal));
            float remaining = ((float)face.maxY - wall.y) / size;
            float pull = Ease(1.05f, .25f, remaining);
            float over = Ease(.67f, .25f, remaining);
            float stand = Ease(0, .19f, finishing);
            if (pull > 0 || !onFace) MantlePhase = onFace ? pull * .55f : .55f + stand * .45f;
            float weight = Ease(0, .11f, load) * (1 - stand);
            float lean = Mathf.Cos((phase - .11f) * Mathf.PI * 2) * (1 - pull);
            float drive = Mathf.Sin(phase * Mathf.PI * 4) * (1 - pull);

            if (onFace)
            {
                // Move the hips towards the loaded side before the free
                // hand reaches. Pull the chest in above each planted foot.
                var settle = wall + size * (normal * (.302f - .21f * over + .012f * drive)
                    + up * (.535f - .053f * pull + .014f * drive) - across * (.034f * lean));
                hips.position = Vector3.Lerp(hips.position, settle, weight);
                lipHips = hips.position;
            }
            else
            {
                var lift = Mathf.Sin(Mathf.PI * stand);
                hips.position = Vector3.Lerp(lipHips, hips.position, stand) + up * (.052f * size * lift);
            }

            hips.rotation = Quaternion.Slerp(hips.rotation, facing *
                Quaternion.Euler(9 + 28 * pull, lean * 7, -5 * lean) * hipRest, weight);
            shoulders.rotation = Quaternion.Slerp(shoulders.rotation, facing *
                Quaternion.Euler(13 + 34 * pull, -11 * lean, 5 * lean) * chestRest, weight);
            head.rotation = Quaternion.Slerp(head.rotation, facing *
                Quaternion.Euler(-24 + 40 * pull, -12 * lean, 2 * lean) * headRest, weight);

            leftHand.Pose(this, dt, wall, normal, across, facing, remaining, weight, stand);
            rightHand.Pose(this, dt, wall, normal, across, facing, remaining, weight, stand);
            leftBoot.Pose(this, dt, wall, normal, across, facing, remaining, weight, stand);
            rightBoot.Pose(this, dt, wall, normal, across, facing, remaining, weight, stand);
        }

        float Cycle => size * Mathf.Lerp(.88f, 1.48f, Mathf.Abs(direction.y));

        sealed class Limb
        {
            readonly Transform upper, middle, end;
            readonly Quaternion bind;
            readonly bool hand;
            readonly int side, bit;
            readonly float shift;
            readonly float near, far;
            Vector3 locked, correction;
            bool planted;
            public float Length => near + far;
            public Quaternion Orientation => end.rotation * Quaternion.Inverse(bind);

            public Limb(FamilyCivilian actor, bool left, bool hand, int bit, float shift)
            {
                this.hand = hand;
                this.bit = bit;
                this.shift = shift;
                side = left ? -1 : 1;
                Transform Joint(string suffix) => actor.Bone((left ? "L " : "R ") + suffix);
                upper = Joint(hand ? "UpperArm" : "Thigh");
                middle = Joint(hand ? "Forearm" : "Calf");
                end = Joint(hand ? "Hand" : "Foot");
                near = Vector3.Distance(upper.position, middle.position);
                far = Vector3.Distance(middle.position, end.position);
                Quaternion axes = actor.Root.rotation;
                if (hand)
                {
                    var fingers = Joint("Finger2").position - end.position;
                    var transverse = Joint("Finger1").position - Joint("Finger4").position;
                    var palm = Vector3.Cross(fingers, transverse);
                    if (Vector3.Dot(palm, actor.Root.up) > 0) palm = -palm;
                    axes = Quaternion.LookRotation(fingers, palm);
                }
                bind = Quaternion.Inverse(axes) * end.rotation;
            }

            public void Clear() { planted = false; correction = Vector3.zero; }

            public void Pose(ClimbPose motion, float dt, Vector3 wall, Vector3 normal, Vector3 across,
                Quaternion facing, float remaining, float weight, float stand)
            {
                float size = motion.size;
                var stroke = new ClimbStroke(motion.phase, shift);
                float clear = (float)stroke.Clearance;
                float stride = motion.Cycle * (float)stroke.Offset;
                var aim = wall + motion.direction * stride + size *
                    (across * (side * ((hand ? .185f : .148f) + clear * .05f))
                    + Vector3.up * (hand ? .931f : .302f)
                    + normal * ((hand ? .022f : .11f) + clear * (hand ? .077f : .105f)));
                var turn = hand
                    ? Quaternion.LookRotation(Vector3.up + across * (side * .16f), -normal)
                    : facing * Quaternion.Euler(4 - 12 * clear, side * 9, 0);
                var edge = wall + Vector3.up * (size * remaining);
                float lip;
                if (hand)
                {
                    lip = Ease(1.35f, .99f - side * .04f, remaining);
                    aim.y = Mathf.Min(aim.y, edge.y + .014f * size);
                    var palm = edge + size * (across * (.178f * side) + normal * .022f + Vector3.up * .018f);
                    aim = Vector3.Lerp(aim, palm, lip);
                    turn = Quaternion.Slerp(turn, Quaternion.LookRotation(-normal, Vector3.down), lip);
                    // First press down on the edge, then let go as the
                    // shoulders pass the hands and the knee takes the load.
                    weight *= 1 - Ease(.68f, .26f, remaining);
                }
                else
                {
                    bool lead = side < 0;
                    lip = lead ? Ease(.83f, .34f, remaining) : Ease(0, .70f, stand);
                    var boot = edge + size * (across * (.14f * side) + Vector3.up * .069f - normal * .115f);
                    float arc = Mathf.Sin(Mathf.PI * lip);
                    // Lift over the corner before the foot swings in.
                    aim = Vector3.Lerp(aim, boot, lip) + size * arc * (normal * .20f + Vector3.up * .11f);
                    turn = Quaternion.Slerp(turn, facing, lip);
                }

                bool plant = weight >= .999f && stand == 0 &&
                    (lip >= .999f || (stroke.Planted && lip <= .001f));
                if (plant && !planted) locked = aim;
                if (plant)
                {
                    correction = locked - aim;
                    aim = locked;
                }
                else
                {
                    // Let go continuously when reversing or entering a lip.
                    correction = Vector3.MoveTowards(correction, Vector3.zero, 1.44f * size * dt);
                    aim += correction;
                }
                planted = plant;
                var pole = hand
                    ? across * (.64f * side) - Vector3.up + normal * .38f
                    : across * (1.12f * side) - normal * .27f + Vector3.up * .28f;
                Solve(aim, pole, turn * bind, weight);
                if (plant)
                {
                    motion.Plants |= bit;
                    motion.Slip = Mathf.Max(motion.Slip, Vector3.Distance(locked, end.position));
                }
            }

            void Solve(Vector3 goal, Vector3 pole, Quaternion orientation, float weight)
            {
                if (weight <= 0) return;
                var a = upper.localRotation;
                var b = middle.localRotation;
                var c = end.localRotation;
                var offset = goal - upper.position;
                if (offset.sqrMagnitude < .000001f) return;
                float d = Mathf.Clamp(offset.magnitude, Mathf.Abs(near - far) + .001f, Length - .001f);
                var axis = offset.normalized;
                float along = (near * near - far * far + d * d) / (2 * d);
                var bend = Vector3.ProjectOnPlane(pole, axis).normalized;
                var joint = axis * along + bend * Mathf.Sqrt(Mathf.Max(0, near * near - along * along));
                upper.rotation = Quaternion.FromToRotation(middle.position - upper.position, joint) * upper.rotation;
                middle.rotation = Quaternion.FromToRotation(end.position - middle.position, axis * d - joint) * middle.rotation;
                end.rotation = orientation;
                if (weight >= 1) return;
                upper.localRotation = Quaternion.Slerp(a, upper.localRotation, weight);
                middle.localRotation = Quaternion.Slerp(b, middle.localRotation, weight);
                end.localRotation = Quaternion.Slerp(c, end.localRotation, weight);
            }
        }
    }
}
