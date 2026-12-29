using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// The undersides of one person's feet, found on the body they really wear: heel and ball ride
    /// on the foot bone, toe and tip on the toe bone.
    /// </summary>
    internal sealed class Soles
    {
        public const int Points = 4;
        private readonly Transform[] bone = new Transform[2 * Points];
        private readonly Vector3[] local = new Vector3[2 * Points];
        /// <summary>Body size against a grown-up's, so one set of limits fits everyone.</summary>
        public readonly float scale;

        public Soles(StoryRig rig)
        {
            scale = rig.leg / .8f;
            var mesh = (rig.clothing ?? rig.skin).sharedMesh; var skin = mesh.vertices; var weights = mesh.boneWeights;
            for (int foot = 0; foot < 2; foot++)
                for (int part = 0; part < 2; part++)
                {
                    string label = (foot == 0 ? "L " : "R ") + (part == 0 ? "Foot" : "Toe0");
                    int b = Array.FindIndex(rig.Bones, t => t.name == "Bip01 " + label);
                    Vector3 at = rig.RestPlace(label); var back = Quaternion.Inverse(rig.RestTurn(label));
                    var under = new List<Vector3>();
                    for (int i = 0; i < skin.Length; i++) if (weights[i].boneIndex0 == b && weights[i].weight0 > .6f && skin[i].y < .02f) under.Add(skin[i]);
                    if (under.Count == 0) under.Add(new Vector3(at.x, 0, at.z));
                    float rear = under.Min(v => v.z), front = under.Max(v => v.z), middle = under.Average(v => v.x), low = under.Min(v => v.y);
                    for (int end = 0; end < 2; end++)
                    {
                        float z = end == 1 ? front - .01f : part == 0 ? rear + .01f : at.z;
                        int k = foot * Points + part * 2 + end;
                        bone[k] = rig.Bones[b]; local[k] = back * (new Vector3(middle, low, z) - at);
                    }
                }
        }

        public void Read(Vector3[] into) { for (int k = 0; k < into.Length; k++) into[k] = bone[k].position + bone[k].rotation * local[k]; }

        /// <summary>How fast the stillest part of a foot that is down moves along the floor, and how high its lowest part is.</summary>
        public float Still(Vector3[] now, Vector3[] last, int foot, float seconds, Func<Vector3, float> floor, out float low)
        {
            low = float.MaxValue; float best = float.MaxValue;
            for (int k = foot * Points; k < (foot + 1) * Points; k++) low = Math.Min(low, now[k].y - floor(now[k]));
            for (int k = foot * Points; k < (foot + 1) * Points; k++)
            {
                if (now[k].y - floor(now[k]) > low + .015f * scale) continue;
                Vector3 by = now[k] - last[k]; by.y = 0;
                best = Math.Min(best, by.magnitude / seconds);
            }
            return best;
        }
    }

    /// <summary>
    /// When each recording has each foot on the floor, worked out from the recording alone on this
    /// person's body. The game's own idea of it is never asked, so the meter can disagree with it.
    /// </summary>
    internal sealed class Footfalls
    {
        private const int Rate = 120;
        private readonly string name;
        private readonly StoryMotion motion;
        private readonly Dictionary<string, bool[][]> down = new Dictionary<string, bool[][]>();
        /// <summary>How far a planted foot slips in the recording itself, in metres a step.</summary>
        public readonly Dictionary<string, float> own = new Dictionary<string, float>();

        public Footfalls(StoryRig like, string body, StoryMotion motion) { name = like.name; this.motion = motion; }

        public bool Down(StoryMotion.Clip clip, float time, bool loop, int foot)
        {
            if (!down.TryGetValue(clip.name, out var all)) down[clip.name] = all = Learn(clip);
            float at = loop ? Mathf.Repeat(time, clip.Seconds) : Mathf.Clamp(time, 0, clip.Seconds);
            return all[foot][Mathf.Clamp((int)(at / clip.Seconds * all[foot].Length), 0, all[foot].Length - 1)];
        }

        private bool[][] Learn(StoryMotion.Clip clip)
        {
            var stage = new GameObject("ruler").transform;
            var rig = new StoryRig(SpaceDragon.Family.FamilyMember.ById[name], motion, stage, new StoryPaint(stage, stage));
            var soles = new Soles(rig);
            float scale = rig.leg / clip.leg, natural = clip.drift.magnitude * scale;
            var from = new int[rig.Bones.Length]; for (int i = 0; i < from.Length; i++) from[i] = Array.IndexOf(motion.bones, rig.Bones[i].name);
            var rest = rig.Bones.Select(b => b.localRotation).ToArray();
            var pose = new Quaternion[motion.bones.Length];
            int count = Math.Max(8, (int)(clip.Seconds * Rate)); float each = clip.Seconds / count;
            var now = new Vector3[2 * Soles.Points]; var last = new Vector3[2 * Soles.Points];
            void Pose(int i)
            {
                motion.Sample(clip, i * each, true, pose, out Vector3 seat);
                for (int b = 0; b < from.Length; b++) rig.Bones[b].localRotation = from[b] < 0 ? rest[b] : pose[from[b]];
                rig.Bones[0].localPosition = seat * scale;
                rig.root.position = clip.drift * (scale * i * each);
                soles.Read(now);
            }
            var found = new[] { new bool[count], new bool[count] }; float slip = 0;
            Pose(-1); Array.Copy(now, last, now.Length);
            for (int i = 0; i < count; i++)
            {
                Pose(i);
                for (int foot = 0; foot < 2; foot++)
                {
                    float speed = soles.Still(now, last, foot, each, p => 0, out float low);
                    found[foot][i] = low < .03f * soles.scale && speed < Math.Max(.35f * natural, .12f);
                    if (found[foot][i]) slip += speed * each / 2;
                }
                Array.Copy(now, last, now.Length);
            }
            own[clip.name] = slip;
            return found;
        }
    }
}
