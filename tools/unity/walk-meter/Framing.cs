using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// What the camera shows of each person, a frame at a time. It looks for the thing no film would leave in:
    /// somebody's chest in the picture and their eyes above it, cut off by the top edge or the black bar.
    /// </summary>
    internal sealed class Framing
    {
        /// <summary>One person in one shot.</summary>
        public sealed class Look
        {
            public string scene, who; public int shot; public double from, to;
            /// <summary>Seconds this one's chest was in the picture, and the seconds of those with no eyes to go with it.</summary>
            public float shown, headless;
            /// <summary>The furthest the eyes were above the picture, in parts of its height, and when.</summary>
            public float over; public double worst;
            /// <summary>Metres from the camera, at the worst moment.</summary>
            public float far;
            public override string ToString() => $"{scene,-10} shot {shot,3} {from,7:F2} to {to,7:F2}  {who,-6} chest in the picture {shown,5:F2} s, no eyes {headless,5:F2} s, {over * 100,4:F0}% over the top at {worst,7:F2}, {far:F1} m away";
        }

        /// <summary>How the camera itself moves during one shot.</summary>
        public sealed class Swing
        {
            public string scene; public int shot; public double from, to;
            /// <summary>The fastest turn in degrees a second, smoothed over a tenth of a second, and when.</summary>
            public float fastest; public double when;
            /// <summary>The nearest it comes to anybody's chest or eyes in metres, and who.</summary>
            public float near = 99; public string who; public double passed;
            public override string ToString() => $"{scene,-10} shot {shot,3} {from,7:F2} to {to,7:F2}  turns at up to {fastest,4:F0} degrees a second at {when,7:F2}, comes {near,5:F2} m from {who} at {passed,7:F2}";
        }

        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly FieldInfo Bar = typeof(StoryStage).GetField("bars", Hidden), Lens = typeof(StoryStage).GetField("lens", Hidden), Shot = typeof(StoryStage).GetField("shot", Hidden), Cover = typeof(StoryStage).GetField("cover", Hidden), Blend = typeof(StoryStage).GetField("blend", Hidden);
        public readonly List<Look> looks = new List<Look>();
        public readonly List<(int shot, string scene, double from)> shots = new List<(int, string, double)>();
        public readonly List<Swing> swings = new List<Swing>();
        private readonly Chapter chapter; private object last; private Look[] now; private Swing move; private Quaternion was; private float speed;

        public Framing(Chapter chapter) => this.chapter = chapter;

        /// <summary>Where a place lands in a wide picture: 0 to 1 across and up, and metres in front of the camera.</summary>
        public static Vector3 Seen(Camera lens, Vector3 at)
        {
            var p = Quaternion.Inverse(lens.transform.rotation) * (at - lens.transform.position);
            if (p.z < .05f) return new Vector3(0, 0, -1);
            float tall = p.z * Mathf.Tan(lens.fieldOfView * .5f * Mathf.Deg2Rad), wide = tall * 16 / 9f;
            return new Vector3(.5f + p.x / wide * .5f, .5f + p.y / tall * .5f, p.z);
        }

        public void Watch()
        {
            var lens = (Camera)Lens.GetValue(chapter.Stage); object shot = Shot.GetValue(chapter.Stage);
            if (shot != last || now == null)
            {
                last = shot; shots.Add((shots.Count, chapter.Scene_, chapter.Clock)); swings.Add(move = new Swing { scene = chapter.Scene_, shot = shots.Count - 1, from = chapter.Clock });
                bool glides = (float)Blend.GetValue(chapter.Stage) < 1; if (!glides) { was = lens.transform.rotation; speed = 0; }
                now = chapter.family.Select(one => new Look { scene = chapter.Scene_, who = one.name, shot = shots.Count - 1, from = chapter.Clock, over = -9 }).ToArray(); looks.AddRange(now);
            }
            float bar = Mathf.SmoothStep(0, 1, (float)Bar.GetValue(chapter.Stage)) * .085f; bool covered = (float)Cover.GetValue(chapter.Stage) > .5f;
            float turn = Quaternion.Angle(was, lens.transform.rotation) / Mathf.Max(1e-4f, chapter.Step); was = lens.transform.rotation; move.to = chapter.Clock;
            speed = Mathf.Lerp(speed, turn, Mathf.Min(1, chapter.Step / .1f)); if (!covered && speed > move.fastest) { move.fastest = speed; move.when = chapter.Clock; }
            foreach (var one in chapter.family)
            {
                if (covered || !one.root.gameObject.activeSelf) continue;
                float near = Mathf.Min((one.Bone("Spine2").position - lens.transform.position).magnitude, (one.Eyes - lens.transform.position).magnitude);
                if (near < move.near) { move.near = near; move.who = one.name; move.passed = chapter.Clock; }
            }
            for (int i = 0; i < now.Length; i++)
            {
                var one = chapter.family[i]; var look = now[i]; look.to = chapter.Clock;
                if (covered || !one.root.gameObject.activeSelf) continue;
                Vector3 chest = Seen(lens, one.Bone("Spine2").position), eyes = Seen(lens, one.Eyes);
                if (chest.z < .3f || chest.z > 9 || chest.x < .04f || chest.x > .96f || chest.y < bar + .02f || chest.y > 1 - bar - .02f) continue;
                look.shown += chapter.Step;
                float over = eyes.y - (1 - bar);
                if (over > look.over) { look.over = over; look.worst = chapter.Clock; look.far = chest.z; }
                if (over > 0) look.headless += chapter.Step;
            }
        }

        public IEnumerable<Look> Faults(float least = .3f) => looks.Where(l => l.headless >= least).OrderBy(l => l.from);
    }
}
