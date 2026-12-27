using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// For looking at one moment by hand. These print and check nothing, so they only run when asked for by name:
    ///   OLD=all FIRST=2 LAST=2 RATE=240 dotnet test tools/unity/walk-meter -c Release --logger "console;verbosity=detailed" -- "NUnit.Where=method == 'Report'"
    /// OLD is a list for -storyOldMotion. FIRST and LAST are scenes, from 0 for the title to 10 for goodnight.
    /// RATE is frames a second, or "uneven". WHO is 0 to 4 for Paul, Maria, Luke, Luna and Lyla. FROM and TO are seconds.
    /// </summary>
    [Explicit]
    public sealed class Peek
    {
        private static string V(string key, string otherwise) => Environment.GetEnvironmentVariable(key) ?? otherwise;
        private static int N(string key, int otherwise) => int.Parse(V(key, otherwise.ToString()));
        private static double D(string key, double otherwise) => double.Parse(V(key, otherwise.ToString()), System.Globalization.CultureInfo.InvariantCulture);
        private static Func<int, float> Frames(string rate) => rate == "uneven" ? Rates.Uneven : Rates.Even(int.Parse(rate));

        /// <summary>Everybody in every scene, and the worst moments.</summary>
        [Test] public void Report()
        {
            foreach (var line in new Walk(Environment.GetEnvironmentVariable("OLD"), N("FIRST", 0), N("LAST", 10), Frames(V("RATE", "60"))).Report(N("LINES", 30))) TestContext.Out.WriteLine(line);
        }

        /// <summary>One joint of one person, and what its hand or foot reaches for.</summary>
        [Test] public void Joint()
        {
            StoryMoves.Old(Environment.GetEnvironmentVariable("OLD"));
            string joint = V("JOINT", "R Hand"); double from = D("FROM", 0), to = D("TO", 1); var frames = Frames(V("RATE", "60")); int frame = 0;
            var chapter = new Chapter(N("FIRST", 0)); var rig = chapter.family[N("WHO", 0)]; var bone = rig.Bone(joint);
            Vector3 was = default, by = default; bool left = joint.StartsWith("L"), leg = joint.Contains("Calf") || joint.Contains("Foot") || joint.Contains("Toe"); string side = left ? "L " : "R ";
            var reach = leg ? left ? rig.leftFoot : rig.rightFoot : left ? rig.left : rig.right; var arm = rig.Bone(side + (leg ? "Thigh" : "UpperArm")); var hand = rig.Bone(side + (leg ? "Foot" : "Hand"));
            while (!chapter.Over && chapter.Clock < to)
            {
                chapter.Frame(frames(frame++));
                Vector3 p = bone.position, d = p - was;
                Vector3 Seen(Vector3 v) => Quaternion.Inverse(rig.root.rotation) * v;
                if (chapter.Clock >= from) TestContext.Out.WriteLine($"{chapter.Clock:F3} root {rig.root.position} yaw {rig.root.eulerAngles.y:F1} {joint} {Seen(p - rig.root.position) * 100} move {d.magnitude * 100:F2} jolt {(d - by).magnitude * 100:F2} | target {Seen(reach.target - arm.position) * 100} hand {Seen(hand.position - arm.position) * 100} w {reach.weight:F2} left {reach.left:F2} bend {reach.bend} {rig.Playing} {(chapter.Unseen ? "CUT" : "")}");
                was = p; by = d;
            }
        }

        /// <summary>Both feet of one person: what the game thinks each is doing, and what its sole really does.</summary>
        [Test] public void Feet()
        {
            StoryMoves.Old(Environment.GetEnvironmentVariable("OLD"));
            double from = D("FROM", 0), to = D("TO", 1); var frames = Frames(V("RATE", "240")); int every = N("EVERY", 4), frame = 0, shown = 0;
            var chapter = new Chapter(N("FIRST", 0)); var rig = chapter.family[N("WHO", 0)];
            var feet = (Array)typeof(StoryRig).GetField("feet", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rig);
            var soles = new Soles(rig); var now = new Vector3[2 * Soles.Points]; var last = new Vector3[2 * Soles.Points];
            while (!chapter.Over && chapter.Clock < to)
            {
                float length = frames(frame++); chapter.Frame(length);
                (now, last) = (last, now); soles.Read(now);
                if (chapter.Clock < from || shown++ % every != 0) continue;
                string line = $"{chapter.Clock:F3} root {rig.root.position.x:F3} {rig.root.position.z:F3} yaw {rig.root.eulerAngles.y:F0} v {rig.speed:F2} {rig.Playing}";
                foreach (var foot in feet)
                {
                    T Of<T>(string name) => (T)foot.GetType().GetField(name).GetValue(foot);
                    float speed = soles.Still(now, last, Of<int>("side"), length, p => chapter.Floor(rig, p), out float low);
                    line += $" | {(Of<bool>("down") ? "DOWN" : Of<float>("step") >= 0 ? "step" : "air ")} low {Of<float>("low") * 100:F1} slip {Of<Vector3>("slip").magnitude * 100:F1} twist {Of<float>("twist"):F0} rise {Of<float>("rise") * 100:F1} lift {Of<float>("lift") * 100:F1} pt {Of<int>("point")} sole {low * 100:F1} at {speed * 100:F0} cm/s";
                }
                foreach (var track in (System.Collections.IEnumerable)typeof(StoryRig).GetField("stack", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rig))
                {
                    T Of<T>(string name) => (T)track.GetType().GetField(name).GetValue(track);
                    var steps = Of<object>("steps"); string Down(int side) => steps == null ? "" : (bool)steps.GetType().GetMethod("Down").Invoke(steps, new object[] { side, Of<float>("time") }) ? "D" : "-";
                    line += $" | {Of<StoryMotion.Clip>("clip").name} {Of<float>("share"):F2} {Down(0)}{Down(1)}";
                }
                TestContext.Out.WriteLine(line);
            }
        }
    }

    internal static class Rates
    {
        public static Func<int, float> Even(int rate) => _ => 1f / rate;
        /// <summary>A computer that stutters: long and short frames in turn.</summary>
        public static readonly Func<int, float> Uneven = i => i % 2 == 0 ? 1 / 40f : 1 / 160f;
    }
}
