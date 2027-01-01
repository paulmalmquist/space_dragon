using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SpaceDragon.RealSlice
{
    /// <summary>
    /// SD-198 face check for bought or free people in the test yard. Finds blink, mouth-open and
    /// smile shapes by their usual names (ARKit, Reallusion, Daz, Rocketbox) and plays them:
    /// a blink every few seconds, talking in bursts with rests, a slow smile. Logs which shapes it
    /// found so the report can say what moved. Nothing here touches game state.
    /// </summary>
    public sealed class RealSliceFaceTest : MonoBehaviour
    {
        static readonly Regex Blink = new Regex(@"(eye_?blink|blink_?(l|r|left|right)?$|eyesclosed|eyes_closed)", RegexOptions.IgnoreCase);
        static readonly Regex Talk = new Regex(@"(jawopen|jaw_open|mouth_?open|v_open|viseme_?aa|^aa$|_aa$|v_aa)", RegexOptions.IgnoreCase);
        static readonly Regex Smile = new Regex(@"(mouth_?smile|smile_?(l|r|left|right)?$)", RegexOptions.IgnoreCase);

        struct Target { public SkinnedMeshRenderer skin; public int index; public float max; }

        readonly List<Target> blink = new List<Target>(), talk = new List<Target>(), smile = new List<Target>();
        float seed;

        public int BlinkShapes => blink.Count;
        public int TalkShapes => talk.Count;
        public int SmileShapes => smile.Count;

        void Start()
        {
            seed = Random.Range(0f, 10f);
            var found = new StringBuilder();
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = skin.sharedMesh;
                if (mesh == null) continue;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string shape = mesh.GetBlendShapeName(i);
                    // Frame weights are 100 in most exporters, 1 in a few; use the last frame's weight.
                    float max = mesh.GetBlendShapeFrameWeight(i, mesh.GetBlendShapeFrameCount(i) - 1);
                    var t = new Target { skin = skin, index = i, max = max };
                    if (Blink.IsMatch(shape)) { blink.Add(t); found.Append(" blink:").Append(shape); }
                    else if (Talk.IsMatch(shape)) { talk.Add(t); found.Append(" talk:").Append(shape); }
                    else if (Smile.IsMatch(shape)) { smile.Add(t); found.Append(" smile:").Append(shape); }
                }
            }
            Debug.Log($"[FaceTest] {gameObject.name}: {blink.Count} blink, {talk.Count} talk, {smile.Count} smile shapes.{found}");
        }

        void Update()
        {
            float t = Time.time + seed;
            // Blink: 0.16 s closing and opening every 3.4 s.
            float phase = t % 3.4f;
            float b = phase < .16f ? Mathf.Sin(phase / .16f * Mathf.PI) : 0f;
            // Talk: 3 s of speech-like jaw motion, then 1.6 s of rest.
            float cycle = t % 4.6f;
            float jaw = cycle < 3f ? Mathf.Clamp01(.35f + .35f * Mathf.Sin(t * 27f) + .3f * Mathf.Sin(t * 11f + 1.3f)) * .7f : 0f;
            float s = .25f + .25f * Mathf.Sin(t * .4f);
            Apply(blink, b);
            Apply(talk, jaw);
            Apply(smile, s);
        }

        static void Apply(List<Target> targets, float amount)
        {
            foreach (var x in targets) x.skin.SetBlendShapeWeight(x.index, amount * x.max);
        }
    }
}
