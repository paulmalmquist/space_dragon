using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// The skin of a hand, or of a whole body, where it really is: every point moved by its bones the way the graphics card
    /// moves it.
    /// </summary>
    internal sealed class Skin
    {
        public readonly StoryRig rig;
        /// <summary>Where each point is and which way the skin faces there.</summary>
        public readonly Vector3[] at, facing;
        /// <summary>Which part each point belongs to. For a hand: 0 for the palm and its back, 1 to 5 from the thumb to the little finger. For a body: the bone.</summary>
        public readonly int[] part;
        private readonly Vector3[] skin, normal; private readonly BoneWeight[] weight; private readonly Matrix4x4[] bind, now;

        /// <summary>`partOf` says which part a bone belongs to, or -1 for none.</summary>
        private Skin(StoryRig rig, Func<string, int, int> partOf, bool wholeBody = false)
        {
            // The shared actors wear a separate body on the same skeleton as the face.
            // Older actors have both parts in a single mesh.
            this.rig = rig;
            var mesh = (rig.clothing ?? rig.skin).sharedMesh;
            var all = mesh.vertices; var normals = mesh.normals; var weights = mesh.boneWeights;
            if (wholeBody && mesh != rig.skin.sharedMesh)
            {
                var head = rig.skin.sharedMesh;
                all = all.Concat(head.vertices).ToArray();
                normals = normals.Concat(head.normals).ToArray();
                weights = weights.Concat(head.boneWeights).ToArray();
            }
            bind = mesh.bindposes; now = new Matrix4x4[bind.Length];
            var of = rig.Bones.Select((bone, i) => partOf(bone.name, i)).ToArray(); var mine = new List<int>(); var parts = new List<int>();
            for (int i = 0; i < all.Length; i++)
            {
                var w = weights[i];
                var shares = new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) }
                    .Where(b => b.Item2 > 0 && of[b.Item1] >= 0).GroupBy(b => of[b.Item1]).Select(g => (part: g.Key, share: g.Sum(b => b.Item2))).OrderByDescending(g => g.share).ToArray();
                if (shares.Sum(g => g.share) < .5f) continue;
                mine.Add(i); parts.Add(shares[0].part);
            }
            skin = mine.Select(i => all[i]).ToArray(); normal = mine.Select(i => normals[i]).ToArray(); weight = mine.Select(i => weights[i]).ToArray(); part = parts.ToArray();
            at = new Vector3[skin.Length]; facing = new Vector3[skin.Length];
        }

        public static Skin Hand(StoryRig rig, bool left)
        {
            string side = left ? "Bip01 L " : "Bip01 R ", finger = side + "Finger";
            return new Skin(rig, (bone, _) => bone == side + "Hand" ? 0 : bone.StartsWith(finger, StringComparison.Ordinal) ? 1 + (bone[finger.Length] - '0') : -1);
        }
        public static Skin Body(StoryRig rig) => new Skin(rig, (_, i) => i, true);

        /// <summary>Puts every point where it is on this frame.</summary>
        public Skin Read()
        {
            for (int i = 0; i < now.Length; i++) now[i] = rig.Bones[i].localToWorldMatrix * bind[i];
            for (int i = 0; i < skin.Length; i++)
            {
                var w = weight[i]; Vector3 p = Vector3.zero, n = Vector3.zero;
                void Add(int bone, float much) { if (much <= 0) return; p += now[bone].MultiplyPoint3x4(skin[i]) * much; n += now[bone].MultiplyVector(normal[i]) * much; }
                Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
                at[i] = p; facing[i] = n.normalized;
            }
            return this;
        }

        /// <summary>How far each part's nearest skin is from a block, in metres. Below zero it's inside, by that much. Skin further than `within` from the block's middle doesn't count.</summary>
        public Dictionary<int, float> ToBlock(Transform block, float size, float within = 9)
        {
            var back = Quaternion.Inverse(block.rotation); var middle = block.position; float half = size / 2; var far = new Dictionary<int, float>();
            for (int i = 0; i < at.Length; i++)
            {
                var p = at[i] - middle; if (p.sqrMagnitude > within * within) continue;
                p = back * p; var q = new Vector3(Mathf.Abs(p.x) - half, Mathf.Abs(p.y) - half, Mathf.Abs(p.z) - half);
                float outside = new Vector3(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0), Mathf.Max(q.z, 0)).magnitude, inside = Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0);
                if (!far.TryGetValue(part[i], out float best) || outside + inside < best) far[part[i]] = outside + inside;
            }
            return far;
        }

        /// <summary>
        /// The smallest space from each part of this skin to the other one, and how deep the deepest of its points is in there, in
        /// metres. A point is inside when it's behind the other's nearest skin.
        /// </summary>
        public (float[] gap, float deep, float pressed) To(Skin other)
        {
            var gap = Enumerable.Repeat(9f, 6).ToArray(); float deep = 0, pressed = 0;
            for (int i = 0; i < at.Length; i++)
            {
                float best = float.MaxValue; int near = 0; var p = at[i];
                for (int k = 0; k < other.at.Length; k++) { float x = p.x - other.at[k].x, y = p.y - other.at[k].y, z = p.z - other.at[k].z, d = x * x + y * y + z * z; if (d < best) { best = d; near = k; } }
                best = Mathf.Sqrt(best); float behind = -Vector3.Dot(p - other.at[near], other.facing[near]);
                if (best < .03f && behind > 0) { deep = Mathf.Max(deep, behind); pressed += Mathf.Max(0, behind - .002f); best = 0; }
                gap[part[i]] = Mathf.Min(gap[part[i]], best);
            }
            return (gap, deep, pressed);
        }
    }

    /// <summary>Two people who hold hands, taken from the story's own list.</summary>
    internal readonly struct Pair
    {
        public readonly StoryRig big, small; public readonly bool left, joined; private readonly object clasp;
        private Pair(object clasp)
        {
            StoryRig a = Inside.Of<StoryRig>(clasp, "a"), b = Inside.Of<StoryRig>(clasp, "b"); bool first = a.height > b.height;
            this.clasp = clasp; big = first ? a : b; small = first ? b : a; left = Inside.Of<bool>(clasp, first ? "aLeft" : "bLeft"); joined = Inside.Of<float>(clasp, "near") >= 1;
        }
        public string Name => $"{big.name} and {small.name}";
        public static Pair[] Now(Chapter chapter) => Inside.Of<System.Collections.IEnumerable>(chapter.Stage, "clasps").Cast<object>().Select(one => new Pair(one)).ToArray();
        /// <summary>They take each other's hand anew, without easing.</summary>
        public void Afresh() => Inside.Find(clasp.GetType(), "begun").SetValue(clasp, false);
    }

    /// <summary>What the story keeps to itself.</summary>
    internal static class Inside
    {
        public const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        public static T Of<T>(object one, string name) => (T)Find(one.GetType(), name).GetValue(one);
        public static FieldInfo Find(Type type, string name)
        {
            for (var t = type; t != null; t = t.BaseType) { var one = t.GetField(name, Hidden | BindingFlags.DeclaredOnly); if (one != null) return one; }
            throw new MissingFieldException(type.Name, name);
        }
    }
}
