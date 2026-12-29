using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SpaceDragon.Family
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct Turn { public short x, y, z, w; }

    /// <summary>Recorded motion, shared by everyone in the family.</summary>
    public class FamilyClips
    {
        public sealed class Clip
        {
            public string name;
            public int frames;
            public float fps, leg;
            public Vector3[] root;
            public Turn[] turns;
            public Vector3 drift;
            public float Seconds => (frames - 1) / fps;
        }

        public readonly string[] bones;
        private readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();

        public FamilyClips(byte[] source)
        {
            var file = new FamilyFigure.Reader(source, false);
            if (file.Get<uint>() != 0x32414453) throw new System.IO.InvalidDataException("Expected SDA2");
            bones = new string[file.Get<int>()];
            for (int i = 0; i < bones.Length; i++) bones[i] = file.Text();
            int count = file.Get<int>();
            for (int i = 0; i < count; i++)
            {
                var clip = new Clip { name = file.Text() };
                clip.frames = file.Get<int>();
                clip.fps = file.Get<float>();
                clip.leg = file.Get<float>();
                clip.root = file.Array<Vector3>(clip.frames);
                clip.turns = file.Array<Turn>(clip.frames * bones.Length);
                // Walks travel. Take the travel out and let the actor carry it.
                var across = clip.root[clip.frames - 1] - clip.root[0];
                clip.drift = new Vector3(across.x, 0, across.z) / Mathf.Max(clip.Seconds, .01f);
                clips[clip.name] = clip;
            }
        }

        public Clip this[string name] => clips.TryGetValue(name, out var clip) ? clip
            : throw new KeyNotFoundException("No motion called " + name);
        public bool Has(string name) => clips.ContainsKey(name);

        /// <summary>One moment of a recording: a turn for each bone and where the hips are.</summary>
        public void Sample(Clip clip, float time, bool loop, Quaternion[] pose, out Vector3 hips)
        {
            float length = clip.Seconds;
            float t = loop ? Mathf.Repeat(time, length) : Mathf.Clamp(time, 0, length);
            float frame = t * clip.fps;
            int a = Mathf.Min((int)frame, clip.frames - 1), b = Mathf.Min(a + 1, clip.frames - 1);
            float blend = frame - a;
            int n = bones.Length;
            var turns = clip.turns;
            for (int i = 0; i < n; i++)
            {
                var p = turns[a * n + i];
                var q = turns[b * n + i];
                float sign = (p.x * (float)q.x + p.y * (float)q.y + p.z * (float)q.z + p.w * (float)q.w) < 0 ? -1 : 1;
                pose[i] = Quaternion.Normalize(new Quaternion(
                    p.x + (q.x * sign - p.x) * blend, p.y + (q.y * sign - p.y) * blend,
                    p.z + (q.z * sign - p.z) * blend, p.w + (q.w * sign - p.w) * blend));
            }
            hips = Vector3.Lerp(clip.root[a], clip.root[b], blend) - clip.drift * t;
        }
    }
}
