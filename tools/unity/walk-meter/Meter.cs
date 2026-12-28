using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// Watches one member of the family, a frame at a time, and adds up what an eye would catch:
    /// feet that slide while they carry weight, bodies that jump, turns that start or stop dead.
    /// </summary>
    internal sealed class Meter
    {
        public sealed class Fault { public string what; public float size; public double at; public string scene, during; public override string ToString() => $"{size,6:F2} at {at,6:F2} s in {scene} ({what}, {during})"; }

        private static readonly string[] Joints = { "Pelvis", "Head", "L Hand", "R Hand", "L Foot", "R Foot", "L Calf", "R Calf", "L Forearm", "R Forearm", "L Toe0", "R Toe0", "L Finger1", "R Finger1" };
        private static FieldInfo Own(string field) => typeof(StoryRig).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo Stack = Own("stack"), Gesture = Own("gestureWeight"), LastGesture = Own("lastGestureWeight");

        private readonly StoryRig rig; private readonly Footfalls steps; private readonly Soles soles; private readonly Func<Vector3, float> floor; private readonly StoryMotion motion; private readonly Quaternion[] spare;
        private readonly Transform[] joint;
        private Vector3[] now = new Vector3[2 * Soles.Points], last = new Vector3[2 * Soles.Points];
        private readonly Vector3[] was = new Vector3[Joints.Length], by = new Vector3[Joints.Length];
        private readonly Transform chest; private readonly Transform[] shoulder, arm; private readonly Vector3[] socket;      // where each collarbone belongs, seen from the chest
        private Vector3 lastRoot; private float lastYaw, turn; private int seen;
        private readonly float[] run = new float[2];
        private readonly Vector3[] palm = new Vector3[2];                                                              // each hand, seen from the chest

        /// <summary>Metres that weight-bearing feet slid, and metres walked or run.</summary>
        public float slid, walked;
        /// <summary>Seconds of foot time on the floor.</summary>
        public float planted;
        /// <summary>How often a foot was put down, carried weight and was lifted again. <see cref="slides"/> has the times it moved over two centimetres meanwhile.</summary>
        public int plants;
        private readonly float[] stood = new float[2];
        /// <summary>Whether each foot is on the floor and carries weight, on the last frame.</summary>
        public readonly bool[] bears = new bool[2];
        /// <summary>Seconds of walking, and the part of them with no foot standing still on the floor. A walk always has one; only a run has both feet in the air.</summary>
        public float walking, adrift;
        /// <summary>Steps taken while walking, and the ones among them that went forward only a little before the foot went back again.</summary>
        public int taken; public readonly List<Fault> stutters = new List<Fault>();
        private readonly float[] turnedAt = new float[2]; private readonly int[] going = new int[2]; private readonly float[] furthest = new float[2];
        /// <summary>
        /// The furthest the hips came down under where the recording carries them, walking on level ground, and the seconds they were more than three
        /// centimetres down. That is what a leg does to reach a foot it has left too far behind. For a grown-up's size, so that children count the same.
        /// </summary>
        public Fault worstSink = new Fault { what = "" }; public float sunk;
        /// <summary>
        /// Arms that nothing guides, with no gesture playing. The fastest such a hand went, seen from the chest: a swing keeps time with the square root of
        /// the leg, so that is what makes children count the same. And how far out to the side an elbow was at a walking pace, with the seconds it was over
        /// 12 centimetres, for a grown-up's size.
        /// </summary>
        public Fault worstLoose = new Fault { what = "" }, worstElbow = new Fault { what = "" }; public float wings;
        /// <summary>The most often anything turned back within half a second, and the seconds something trembled. Hands always count, the rest of the body while it isn't walking.</summary>
        public Fault worstTremble = new Fault { what = "" }; public float trembling;
        private static readonly int[] Shaken = { 2, 3, 0, 1, 6, 7 };                                                   // hands, hips, head and knees, then both heels and tips
        private readonly Trembles[] shaken = Enumerable.Range(0, Shaken.Length + 4).Select(_ => new Trembles()).ToArray(); private float rested;
        /// <summary>The furthest one foot slid while it stayed down.</summary>
        public Fault worstSlide = new Fault { what = "" }, worstPop = new Fault { what = "" }, worstTurn = new Fault { what = "" }, deepest = new Fault { what = "" }, highest = new Fault { what = "" }, worstShoulder = new Fault { what = "" }, worstHand = new Fault { what = "" };
        public readonly List<Fault> pops = new List<Fault>(), slides = new List<Fault>(), turns = new List<Fault>();

        public Meter(StoryRig rig, string body, StoryMotion motion, Func<Vector3, float> floor)
        {
            this.rig = rig; this.floor = floor; this.motion = motion; spare = new Quaternion[motion.bones.Length]; steps = new Footfalls(rig, body, motion); soles = new Soles(rig);
            joint = new Transform[Joints.Length]; for (int i = 0; i < joint.Length; i++) joint[i] = rig.Bone(Joints[i]);
            chest = rig.Bone("Spine2"); shoulder = new[] { rig.Bone("L Clavicle"), rig.Bone("R Clavicle") }; arm = new[] { rig.Bone("L UpperArm"), rig.Bone("R UpperArm") };
            socket = new[] { "L Clavicle", "R Clavicle" }.Select(part => Quaternion.Inverse(rig.RestTurn("Spine2")) * (rig.RestPlace(part) - rig.RestPlace("Spine2"))).ToArray();
        }

        public Footfalls Steps => steps;
        public string Name => rig.name;

        /// <summary>How much of the pose comes from recordings that have this foot on the floor right now.</summary>
        private float Weight(int foot)
        {
            float left = 1, sum = 0; var all = (IList)Stack.GetValue(rig);
            for (int k = all.Count - 1; k >= 0; k--)
            {
                var track = all[k]; var type = track.GetType();
                T Of<T>(string field) => (T)type.GetField(field).GetValue(track);
                float share = left * (k == 0 ? 1 : Mathf.SmoothStep(0, 1, Of<float>("weight")));
                if (share > 0 && steps.Down(Of<StoryMotion.Clip>("clip"), Of<float>("time"), Of<bool>("loop"), foot)) sum += share;
                left -= share;
            }
            return sum;
        }

        /// <summary>How high the recordings alone carry the hips now.</summary>
        private float Carried()
        {
            float high = 0; var all = (IList)Stack.GetValue(rig);
            for (int k = 0; k < all.Count; k++)
            {
                var track = all[k]; var type = track.GetType();
                T Of<T>(string field) => (T)type.GetField(field).GetValue(track);
                var clip = Of<StoryMotion.Clip>("clip"); motion.Sample(clip, Of<float>("time"), Of<bool>("loop"), spare, out var seat);
                high = Mathf.Lerp(high, seat.y * rig.leg / clip.leg, k == 0 ? 1 : Mathf.SmoothStep(0, 1, Of<float>("weight")));
            }
            return high;
        }

        /// <param name="cut">The camera cut or the screen was covered, so nobody could see a jump.</param>
        public void Look(float seconds, double at, string scene, bool cut)
        {
            soles.Read(now);
            Vector3 root = rig.root.position, ahead = rig.root.forward; float yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            bool moved = (root - lastRoot).magnitude > Mathf.Max(.25f, 14 * seconds);          // set down somewhere else
            if (cut || moved) seen = 0;
            bears[0] = bears[1] = false;
            if (seconds <= 0) return;
            Fault Make(string what, float size) => new Fault { what = what, size = size, at = at, scene = scene, during = $"{rig.name} {rig.Playing} {rig.speed:F1} m/s" };
            if (seen > 0)
            {
                bool goes = rig.speed > .25f * soles.scale && rig.leftFoot.weight <= 0 && rig.rightFoot.weight <= 0, walks = goes && rig.Playing != rig.gaitRun, stands = false;
                for (int foot = 0; foot < 2; foot++)
                {
                    // The scene itself puts this foot somewhere: a rung, a rail, out in front on a slippery slope.
                    if ((foot == 0 ? rig.leftFoot : rig.rightFoot).weight > 0) { run[foot] = 0; continue; }
                    float speed = soles.Still(now, last, foot, seconds, floor, out float low), weight = Weight(foot);
                    bool down = low < .025f * soles.scale; stands |= down && speed < .25f;
                    bears[foot] = down && weight >= .5f;
                    if (bears[foot]) stood[foot] += seconds;
                    else { if (stood[foot] > .1f) plants++; stood[foot] = 0; }
                    if (!down || weight < .5f) { if (run[foot] > .02f) slides.Add(Make(foot == 0 ? "left foot" : "right foot", run[foot] * 100)); run[foot] = 0; if (weight < .99f) continue; }
                    if (weight > .99f && low < .12f) { if (low * 100 < deepest.size) deepest = Make("sole under the floor", low * 100); if (low * 100 > highest.size) highest = Make("sole over the floor", low * 100); }
                    if (!down) continue;
                    slid += speed * weight * seconds; planted += weight * seconds;
                    if (speed > .02f) run[foot] += speed * seconds;                                // slower than two centimetres a second is somebody shifting their weight
                    if (run[foot] * 100 > worstSlide.size) worstSlide = Make(foot == 0 ? "left foot" : "right foot", run[foot] * 100);
                }
                if (walks) { walking += seconds; if (!stands) adrift += seconds; }
                // A step down needs lower hips. A level floor doesn't.
                bool level = rig.hipOffset == Vector3.zero && rig.root.up.y > .999f && new[] { root, joint[4].position, joint[5].position }.All(p => Mathf.Abs(floor(p) - root.y) < .015f);
                if (goes && level)
                {
                    float sink = (root.y + Carried() - joint[0].position.y) * 100 / soles.scale;
                    if (sink > 3) sunk += seconds; if (sink > worstSink.size) worstSink = Make("hips under the recording", sink);
                }
                for (int foot = 0; foot < 2; foot++)
                {
                    // How far this foot is ahead of the body. It turns round twice in every stride, a whole step apart.
                    float reach = Vector3.Dot(joint[foot == 0 ? 4 : 5].position - joint[0].position, ahead);
                    if (!walks || rig.speed < .5f * soles.scale) { going[foot] = 0; furthest[foot] = reach; continue; }
                    if (going[foot] == 0) { if (Mathf.Abs(reach - furthest[foot]) > .02f * soles.scale) { going[foot] = reach > furthest[foot] ? 1 : -1; turnedAt[foot] = float.NaN; furthest[foot] = reach; } continue; }
                    if ((reach - furthest[foot]) * going[foot] > 0) { furthest[foot] = reach; continue; }
                    if ((furthest[foot] - reach) * going[foot] < .01f * soles.scale) continue;
                    float swung = (furthest[foot] - turnedAt[foot]) * going[foot];
                    if (!float.IsNaN(swung)) { if (going[foot] > 0) taken++; if (swung < .14f * soles.scale) stutters.Add(Make(foot == 0 ? "left foot" : "right foot", swung * 100)); }
                    turnedAt[foot] = furthest[foot]; furthest[foot] = reach; going[foot] = -going[foot];
                }
                Vector3 along = root - lastRoot; along.y = 0; if (goes) walked += along.magnitude;
                float turning = Mathf.DeltaAngle(lastYaw, yaw) / seconds;
                if (seen > 1)
                {
                    float jolt = Mathf.Abs(turning - turn);
                    if (jolt > worstTurn.size) worstTurn = Make("turn", jolt);
                    if (jolt > 60) turns.Add(Make("turn", jolt));
                }
                turn = turning;
            }
            for (int k = 0; k < joint.Length; k++)
            {
                Vector3 p = joint[k].position, d = p - was[k];
                if (seen > 1) { float pop = (d - by[k]).magnitude * 100; if (pop > worstPop.size) worstPop = Make(Joints[k], pop); if (pop > .8f) pops.Add(Make(Joints[k], pop)); }
                was[k] = p; by[k] = d;
            }
            rested = rig.speed > .05f * soles.scale ? 0 : rested + seconds; int most = 0; string which = "";
            for (int k = 0; k < shaken.Length; k++)
            {
                if (seen == 0 || k > 1 && rested < .5f) { shaken[k].Forget(); if (k > 1 && rested < .5f) continue; }
                int often = shaken[k].Watch(k < Shaken.Length ? joint[Shaken[k]].position : now[(k - Shaken.Length) / 2 * Soles.Points + (k - Shaken.Length) % 2 * 3], at, soles.scale);
                if (often > most) { most = often; which = k < Shaken.Length ? Joints[Shaken[k]] : new[] { "left heel", "left tip", "right heel", "right tip" }[k - Shaken.Length]; }
            }
            if (most >= Trembles.Many) trembling += seconds; if (most > worstTremble.size) worstTremble = Make(which, most);
            for (int side = 0; side < 2; side++)
            {
                float off = (Quaternion.Inverse(chest.rotation) * (shoulder[side].position - chest.position) - socket[side]).magnitude * 100;
                if (off > worstShoulder.size) worstShoulder = Make("shoulder out of its socket", off);
            }
            bool gestures = (float)Gesture.GetValue(rig) > 0 || (float)LastGesture.GetValue(rig) > 0, strolls = rig.speed > .25f * soles.scale && rig.speed * rig.speed < .5f * 9.81f * rig.leg;
            for (int side = 0; side < 2; side++)
            {
                // A hand the scene guides (reaching, pointing, holding, carrying) goes no faster than a person's would. Fast for its size, seen from the chest.
                var p = Quaternion.Inverse(chest.rotation) * (joint[side == 0 ? 2 : 3].position - chest.position); var reach = side == 0 ? rig.left : rig.right;
                if (seen > 0 && (reach.weight > 0 || reach.goal > 0)) { float fast = (p - palm[side]).magnitude / seconds / (rig.leg / .8f); if (fast > worstHand.size) worstHand = Make(side == 0 ? "left hand" : "right hand", fast); }
                else if (seen > 0 && !gestures)
                {
                    float fast = (p - palm[side]).magnitude / seconds / Mathf.Sqrt(rig.leg / .8f); if (fast > worstLoose.size) worstLoose = Make(side == 0 ? "left hand" : "right hand", fast);
                    float wide = Vector3.Dot(joint[side == 0 ? 8 : 9].position - arm[side].position, side == 0 ? -rig.root.right : rig.root.right) * 100 / soles.scale;
                    if (strolls) { if (wide > 12) wings += seconds; if (wide > worstElbow.size) worstElbow = Make(side == 0 ? "left elbow" : "right elbow", wide); }
                }
                palm[side] = p;
            }
            if (seen == 0) run[0] = run[1] = stood[0] = stood[1] = 0;
            seen++;
            (now, last) = (last, now); lastRoot = root; lastYaw = yaw;
        }
    }
}
