using System;
using System.Collections.Generic;
using SpaceDragon.Family;
using SpaceDragon.Traversal;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.Playground
{
    /// <summary>Retain each adult's fitted suit and locomotion. Layer arena gestures over the sampled pose.</summary>
    internal sealed class ArenaSidekick : IDisposable
    {
        readonly FamilyCivilian actor;
        readonly FamilyMember member;
        readonly FamilyHelmet helmet;
        readonly Transform root, chest, hips, neck, head;
        readonly List<Object> owned = new List<Object>();
        readonly Limb[] limbs = new Limb[2];
        public readonly Transform[] Emitters = new Transform[2];
        public readonly Transform SwordMount;
        public readonly Material Glow;
        float stride, walk, run, ready, toss, stun, rest, wait, drive, twist;
        Quaternion gaze = Quaternion.identity;

        static Transform Socket(string name, Transform bone, Vector3 point, Quaternion rotation)
        {
            var socket = new GameObject(name).transform;
            socket.SetParent(bone, false);
            socket.SetPositionAndRotation(point, rotation);
            return socket;
        }

        public ArenaSidekick(Transform parent, FamilyMember member, Material lit)
        {
            this.member = member;
            actor = new FamilyCivilian(member, parent, true);
            try
            {
                root = actor.Root;
                chest = actor.Bone("Spine2");
                neck = actor.Bone("Neck");
                head = actor.Bone("Head");
                hips = actor.Bone("Pelvis");
                actor.Face.gameObject.SetActive(false);
                actor.Clothing.gameObject.SetActive(false);
                var maps = FamilyFigure.SuitMaps(owned.Add);
                Material Paint(string name, Color color, int map)
                {
                    var mat = new Material(lit) { name = member.Id + "." + name };
                    owned.Add(mat);
                    mat.SetColor("_BaseColor", FamilyFigure.SuitTint(color));
                    if (map < 0) return mat;
                    mat.SetTexture("_BaseMap", maps[map]);
                    mat.SetTexture("_BumpMap", maps[map + 1]);
                    mat.SetTexture("_MetallicGlossMap", maps[map + 2]);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Metallic", 1);
                    mat.SetFloat("_Smoothness", map == 0 ? .8f : 1);
                    FamilyFigure.FitFabric(mat, member, map == 3);
                    return mat;
                }
                var weave = Paint("weave", member.Cloth, 0);
                weave.SetTextureScale("_BaseMap", Vector2.one * 3.2f);
                var plate = Paint("plate", member.Plate, 3);
                Glow = Paint("seams", Color.black, -1);
                Glow.EnableKeyword("_EMISSION");
                Glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                var suit = new GameObject(member.Id + ".suit").AddComponent<SkinnedMeshRenderer>();
                suit.transform.SetParent(root, false);
                suit.sharedMesh = actor.Costume.model.Suit;
                suit.bones = actor.Face.bones;
                suit.rootBone = actor.Face.rootBone;
                suit.quality = SkinQuality.Bone4;
                suit.updateWhenOffscreen = true;
                suit.sharedMaterials = new[] { weave, plate, Glow };

                // Capture the anatomical axes before sampling any clip.
                helmet = new FamilyHelmet(member.Id, head, lit, FamilyFigure.ReadAsset(member.Id + ".helmet"));
                helmet.Root.SetPositionAndRotation(head.position + root.up * .07f, root.rotation);
                SwordMount = Socket("harness", chest, chest.position, root.rotation);
                for (int i = 0; i < 2; i++)
                {
                    limbs[i] = new Limb(actor, i == 0);
                    Emitters[i] = limbs[i].emitter;
                }
            }
            catch { Dispose(); throw; }
        }

        public void Present(SidekickMode mode, Vector3 velocity, float time, float dt, bool snap,
            Vector3 luke, Vector3? target, PersonAvatar avatar, float tossAge)
        {
            float speed = velocity.magnitude;
            float rate = snap ? 1 : 1 - Mathf.Exp(-(mode == SidekickMode.Toss ? 20 : 11) * dt);
            float Ease(float last, SidekickMode pose, float amount = 1) => Mathf.Lerp(last, mode == pose ? amount : 0, rate);
            // Keep the recorded arm swing while travelling to a mark. Settle
            // into a catch or fold the arms only once the runner has stopped.
            float planted = 1 - Mathf.SmoothStep(0, 1, speed / 2);
            ready = Ease(ready, SidekickMode.Ready, planted);
            toss = Ease(toss, SidekickMode.Toss);
            stun = Ease(stun, SidekickMode.Stun);
            rest = Ease(rest, SidekickMode.Rest);
            wait = Ease(wait, SidekickMode.Wait, planted);
            walk = Mathf.Lerp(walk, Mathf.Clamp01(speed / 1.3f), rate);
            run = Mathf.Lerp(run, Mathf.InverseLerp(1.5f, 4, speed), rate);
            float cycle = Mathf.Lerp(actor.CycleDistance(member.Walk), actor.CycleDistance(member.Run), run);
            // A step back to give Luke room reverses the gait. At pursuit
            // speed lengthen the stride instead of spinning the legs faster.
            float forward = Vector3.Dot(velocity, root.forward);
            float cadence = Mathf.Min(speed / cycle, 2.05f);
            stride = Mathf.Repeat(stride + (forward < -.25f ? -cadence : cadence) * dt, 1);
            actor.PoseTimed(member.Idle, time, 1);
            actor.Pose(member.Walk, stride, walk);
            actor.Pose(member.Run, stride, run);
            actor.Idle(time);
            float reach = Mathf.Clamp(speed / cycle - cadence, 0, 1) * run;
            if (reach > .001f) foreach (var limb in limbs) limb.Lengthen(root, reach);
            float pulse = mode == SidekickMode.Toss ? Mathf.Sin(Mathf.Clamp01(tossAge / .31f) * Mathf.PI) : 0;
            Glow.SetColor("_EmissionColor", member.Light * ((2.6f + 1.4f * pulse) * FamilyMember.SeamPulse(time, false)));

            // The legs start the push before the hands extend. Settle to
            // one side while recovering rather than hinging at the neck.
            if (mode == SidekickMode.Toss) drive = Mathf.SmoothStep(0, 1, (tossAge - .035f) / .21f);
            float brace = ready + toss * (1 - drive);
            float extend = toss * drive;
            float breath = member.Motion.Breath(time);
            var frame = root.rotation;
            var drop = frame * new Vector3(.03f * rest, -.125f * brace - (.085f + .008f * breath) * rest,
                -.052f * (brace + rest) + .03f * extend);
            float load = brace + extend + rest;
            if (load > .001f)
            {
                hips.position += drop;
                foreach (var limb in limbs) limb.Plant(root, drop, load);
            }
            twist = Mathf.Lerp(twist, Mathf.Clamp(Vector3.Dot(velocity, root.right) * 3, -13, 13), rate);
            chest.rotation = frame * Quaternion.Euler(12 * brace + 24 * rest - 8 * extend + 4 * run,
                -17 * stun + twist + 5 * rest, 3 * rest - twist * .24f)
                * Quaternion.Inverse(frame) * chest.rotation;
            var aim = root.InverseTransformDirection((target ?? luke + Vector3.up * 1.12f) - head.position).normalized;
            float yaw = Mathf.Clamp(Mathf.Atan2(aim.x, Mathf.Max(.15f, aim.z)) * Mathf.Rad2Deg, -36, 36);
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(aim.y, -1, 1)) * Mathf.Rad2Deg, -24, 20);
            float look = snap ? 1 : 1 - Mathf.Exp(-dt / FamilyMotion.HeadResponse);
            gaze = Quaternion.Slerp(gaze, Quaternion.Euler(pitch - 8 * extend, yaw, 0), look);
            var turn = frame * gaze * Quaternion.Inverse(helmet.Root.rotation);
            neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, FamilyMotion.NeckShare) * neck.rotation;
            head.rotation = Quaternion.Slerp(head.rotation, frame * gaze * Quaternion.Inverse(helmet.Root.localRotation), .72f);
            float weight = ready + toss + stun + rest + wait;
            if (weight > .001f)
                foreach (var limb in limbs) limb.Gesture(this, target, avatar, weight, brace, extend);
        }

        sealed class Limb
        {
            readonly Transform arm, elbow, hand, thigh, knee, foot;
            readonly int side;
            public readonly Transform emitter;
            readonly FingerJoint[] fingers = new FingerJoint[12];

            readonly struct FingerJoint
            {
                readonly Transform joint;
                readonly Quaternion open, cupped;

                public FingerJoint(Transform bone, Vector3 palm, float angle)
                {
                    joint = bone;
                    open = bone.localRotation;
                    var axis = bone.InverseTransformDirection(Vector3.Cross(-bone.right, palm));
                    cupped = open * Quaternion.AngleAxis(angle, axis);
                }

                public void Curl(float curl, float amount)
                {
                    joint.localRotation = Quaternion.Slerp(joint.localRotation,
                        Quaternion.Slerp(open, cupped, curl), amount);
                }
            }

            public Limb(FamilyCivilian actor, bool left)
            {
                side = left ? -1 : 1;
                Transform Bone(string suffix) => actor.Bone((left ? "L " : "R ") + suffix);
                arm = Bone("UpperArm"); elbow = Bone("Forearm"); hand = Bone("Hand");
                thigh = Bone("Thigh"); knee = Bone("Calf"); foot = Bone("Foot");
                var along = (Bone("Finger2").position - hand.position).normalized;
                var across = Bone("Finger1").position - Bone("Finger4").position;
                var palm = Vector3.Cross(along, across).normalized;
                if (Vector3.Dot(palm, actor.Root.up) > 0) palm = -palm;
                emitter = Socket("palm", hand, hand.position + along * .075f + palm * .026f, Quaternion.LookRotation(along, palm));
                for (int finger = 1; finger <= 4; finger++)
                    for (int j = 0; j < 3; j++)
                    {
                        var bone = Bone("Finger" + finger + (j == 0 ? "" : j.ToString()));
                        float angle = (j == 1 ? 21 : 11) + finger * 2;
                        fingers[(finger - 1) * 3 + j] = new FingerJoint(bone, palm, angle);
                    }
            }

            public void Lengthen(Transform root, float pursuit)
            {
                var rotation = foot.rotation;
                float arc = Vector3.Dot(foot.position - thigh.position, root.forward);
                var stride = root.forward * Mathf.Clamp(arc * .24f, -.075f, .075f);
                Reach(thigh, knee, foot, foot.position + stride, root.forward, pursuit);
                foot.rotation = rotation;
            }

            public void Plant(Transform root, Vector3 drop, float load)
            {
                var rotation = foot.rotation;
                Reach(thigh, knee, foot, foot.position - drop, root.forward + root.right * (.16f * side), load);
                foot.rotation = rotation;
            }

            public void Gesture(ArenaSidekick pose, Vector3? target, PersonAvatar avatar, float weight, float braceWeight, float extend)
            {
                var frame = pose.root.rotation;
                var ray = target.HasValue ? (target.Value - arm.position).normalized : pose.root.forward;
                var fire = side > 0 ? arm.position + ray * .7f : arm.position + frame * new Vector3(-.1f, -.45f, .18f);
                var cup = pose.hips.position + frame * new Vector3(side * .14f, .115f + side * .014f, .38f);
                // Push toward the moving boot, keeping the elbow slightly
                // bent and the two hands on their own side of the chest.
                var boot = avatar != null ? avatar.BootPosition(side < 0) : arm.position + pose.root.forward;
                var local = pose.root.InverseTransformDirection(boot - arm.position);
                var push = new Vector3(Mathf.Clamp(local.x, -.15f, .15f), Mathf.Max(.08f, local.y), Mathf.Max(.38f, local.z)).normalized;
                var lift = arm.position + frame * push * .54f;
                var brace = knee.position + frame * new Vector3(0, .1f, .065f);
                var fold = pose.chest.position + frame * new Vector3(-side * .13f, -.09f + side * .045f, .235f);
                var point = (cup * braceWeight + lift * extend + fire * pose.stun + brace * pose.rest + fold * pose.wait) / weight;
                Reach(arm, elbow, hand, point, frame * new Vector3(.65f * side, -1, -.4f), weight);
                var palm = frame * Quaternion.Euler(25, -side * 15, side * 9);
                if (extend > .001f)
                {
                    var normal = (push + Vector3.up * .26f).normalized;
                    var fingers = Vector3.ProjectOnPlane(new Vector3(side * .24f, 0, 1), normal);
                    palm = Quaternion.Slerp(palm, frame * Quaternion.LookRotation(fingers, normal), extend);
                }
                if (pose.wait > .01f) palm = Quaternion.Slerp(palm, frame * Quaternion.LookRotation(-side * Vector3.right, Vector3.back), pose.wait);
                if (pose.rest > .01f) palm = Quaternion.Slerp(palm, frame * Quaternion.Euler(122, 0, 0), pose.rest);
                if (pose.stun > .01f && side > 0 && ray.sqrMagnitude > .001f)
                {
                    var axis = Mathf.Abs(Vector3.Dot(pose.root.up, ray)) < .98f ? pose.root.up : pose.root.forward;
                    palm = Quaternion.Slerp(palm, Quaternion.LookRotation(Vector3.ProjectOnPlane(axis, ray), ray), pose.stun);
                }
                if (side < 0) weight -= pose.stun;
                // Share palm roll with the forearm about the elbow-to-wrist
                // axis. This leaves the solved hand position unchanged.
                var desired = Quaternion.Slerp(hand.rotation, palm * Quaternion.Inverse(emitter.localRotation), weight);
                var delta = desired * Quaternion.Inverse(hand.rotation);
                var axisOfArm = (hand.position - elbow.position).normalized;
                float spin = Vector3.Dot(new Vector3(delta.x, delta.y, delta.z), axisOfArm);
                float angle = Mathf.DeltaAngle(0, 2 * Mathf.Atan2(spin, delta.w) * Mathf.Rad2Deg);
                elbow.rotation = Quaternion.AngleAxis(Mathf.Clamp(angle * .55f, -76, 76), axisOfArm) * elbow.rotation;
                hand.rotation = desired;
                float curl = braceWeight + pose.wait * .8f + pose.rest * .5f;
                foreach (var finger in fingers) finger.Curl(curl, weight);
            }

            // Solve at the fitted actor's bone lengths without stretching the suit.
            static void Reach(Transform a, Transform b, Transform c, Vector3 point, Vector3 pole, float blend)
            {
                var beforeA = a.localRotation;
                var beforeB = b.localRotation;
                float upper = Vector3.Distance(a.position, b.position), lower = Vector3.Distance(b.position, c.position);
                var delta = point - a.position;
                float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
                var axis = delta.normalized;
                float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
                var middle = axis * along + Vector3.ProjectOnPlane(pole, axis).normalized * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
                a.rotation = Quaternion.FromToRotation(b.position - a.position, middle) * a.rotation;
                b.rotation = Quaternion.FromToRotation(c.position - b.position, axis * distance - middle) * b.rotation;
                a.localRotation = Quaternion.Slerp(beforeA, a.localRotation, blend);
                b.localRotation = Quaternion.Slerp(beforeB, b.localRotation, blend);
            }
        }

        public void Dispose()
        {
            helmet?.Release();
            actor.Dispose();
            foreach (var item in owned) if (item) Object.Destroy(item);
            owned.Clear();
        }
    }
}
