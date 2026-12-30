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
        readonly Transform root, chest, hips, head;
        readonly List<Object> owned = new List<Object>();
        readonly Limb[] limbs = new Limb[2];
        public readonly Transform[] Emitters = new Transform[2];
        public readonly Transform SwordMount;
        public readonly Material Glow;
        float stride, walk, run, ready, toss, stun, rest, wait;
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

        public void Present(SidekickMode mode, float speed, float time, float dt, bool snap, Vector3 luke, Vector3? target)
        {
            float rate = snap ? 1 : 1 - Mathf.Exp(-(mode == SidekickMode.Toss ? 26 : 13) * dt);
            float Ease(float last, SidekickMode pose) => Mathf.Lerp(last, mode == pose ? 1 : 0, rate);
            ready = Ease(ready, SidekickMode.Ready);
            toss = Ease(toss, SidekickMode.Toss);
            stun = Ease(stun, SidekickMode.Stun);
            rest = Ease(rest, SidekickMode.Rest);
            wait = Ease(wait, SidekickMode.Wait);
            walk = Mathf.Lerp(walk, Mathf.Clamp01(speed / 1.3f), rate);
            run = Mathf.Lerp(run, Mathf.InverseLerp(1.5f, 4, speed), rate);
            float cycle = Mathf.Lerp(actor.CycleDistance(member.Walk), actor.CycleDistance(member.Run), run);
            stride = Mathf.Repeat(stride + speed * dt / cycle, 1);
            actor.PoseTimed(member.Idle, time, 1);
            actor.Pose(member.Walk, stride, walk);
            actor.Pose(member.Run, stride, run);
            actor.Idle(time);
            Glow.SetColor("_EmissionColor", member.Light * (2.6f * FamilyMember.SeamPulse(time, false)));

            // Preserve both sampled ankle positions while sinking into a catch or recovering.
            var drop = root.rotation * new Vector3(0, -.14f * ready - .11f * rest, -.055f * (ready + rest));
            if (drop.sqrMagnitude > .000001f)
            {
                hips.position += drop;
                foreach (var limb in limbs) limb.Plant(root, drop);
            }
            var frame = root.rotation;
            chest.rotation = frame * Quaternion.Euler(14 * ready + 27 * rest - 10 * toss, -17 * stun, 0)
                * Quaternion.Inverse(frame) * chest.rotation;
            var aim = root.InverseTransformDirection((target ?? luke + Vector3.up * 1.12f) - head.position).normalized;
            float yaw = Mathf.Clamp(Mathf.Atan2(aim.x, Mathf.Max(.15f, aim.z)) * Mathf.Rad2Deg, -36, 36);
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(aim.y, -1, 1)) * Mathf.Rad2Deg, -24, 20);
            gaze = Quaternion.Slerp(gaze, Quaternion.Euler(pitch - 16 * toss, yaw, 0), rate);
            head.rotation = Quaternion.Slerp(head.rotation, frame * gaze * Quaternion.Inverse(helmet.Root.localRotation), .8f);
            float weight = ready + toss + stun + rest + wait;
            if (weight > .001f)
                foreach (var limb in limbs) limb.Gesture(this, target, weight);
        }

        sealed class Limb
        {
            readonly Transform arm, elbow, hand, thigh, knee, foot;
            readonly int side;
            public readonly Transform emitter;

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
            }

            public void Plant(Transform root, Vector3 drop)
            {
                var rotation = foot.rotation;
                Reach(thigh, knee, foot, foot.position - drop, root.forward + root.right * (.16f * side), 1);
                foot.rotation = rotation;
            }

            public void Gesture(ArenaSidekick pose, Vector3? target, float weight)
            {
                var frame = pose.root.rotation;
                var ray = target.HasValue ? (target.Value - arm.position).normalized : pose.root.forward;
                var fire = side > 0 ? arm.position + ray * .7f : arm.position + frame * new Vector3(-.1f, -.45f, .18f);
                var cup = pose.hips.position + frame * new Vector3(side * .13f, .12f, .38f);
                var lift = arm.position + frame * new Vector3(-side * .06f, .56f, .24f);
                var brace = knee.position + frame * new Vector3(0, .1f, .065f);
                var fold = pose.chest.position + frame * new Vector3(-side * .13f, -.09f + side * .045f, .235f);
                var point = (cup * pose.ready + lift * pose.toss + fire * pose.stun + brace * pose.rest + fold * pose.wait) / weight;
                Reach(arm, elbow, hand, point, frame * new Vector3(.65f * side, -1, -.4f), weight);
                var palm = frame * Quaternion.Euler(0, -side * 18, 0);
                if (pose.wait > .01f) palm = Quaternion.Slerp(palm, frame * Quaternion.LookRotation(-side * Vector3.right, Vector3.back), pose.wait);
                if (pose.rest > .01f) palm = Quaternion.Slerp(palm, frame * Quaternion.Euler(122, 0, 0), pose.rest);
                if (pose.stun > .01f && side > 0 && ray.sqrMagnitude > .001f)
                {
                    var axis = Mathf.Abs(Vector3.Dot(pose.root.up, ray)) < .98f ? pose.root.up : pose.root.forward;
                    palm = Quaternion.Slerp(palm, Quaternion.LookRotation(Vector3.ProjectOnPlane(axis, ray), ray), pose.stun);
                }
                if (side < 0) weight -= pose.stun;
                hand.rotation = Quaternion.Slerp(hand.rotation, palm * Quaternion.Inverse(emitter.localRotation), weight);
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
