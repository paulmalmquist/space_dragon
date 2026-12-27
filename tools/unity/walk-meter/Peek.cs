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

        /// <summary>Everybody's bones on every frame, and the ground they stand on, into the file FILM names. film.mjs draws it.</summary>
        [Test] public void Film()
        {
            StoryMoves.Old(Environment.GetEnvironmentVariable("OLD"));
            double from = D("FROM", 0), to = D("TO", 1); int rate = N("RATE", 60), every = N("EVERY", 2), shown = 0, frames = 0;
            var chapter = new Chapter(N("FIRST", 0)); var body = new System.IO.MemoryStream(); var data = new System.IO.BinaryWriter(body);
            void Put(Vector3 v) { data.Write(v.x); data.Write(v.y); data.Write(v.z); }
            void Turn(Quaternion q) { data.Write(q.x); data.Write(q.y); data.Write(q.z); data.Write(q.w); }
            var people = chapter.family.Select(rig =>
            {
                var mesh = rig.skin.sharedMesh; long at = body.Position; int[] parts = { mesh.GetTriangles(0).Length, mesh.GetTriangles(1).Length };
                foreach (var v in mesh.vertices) Put(v);
                foreach (var v in mesh.normals) Put(v);
                foreach (var v in mesh.uv) { data.Write(v.x); data.Write(v.y); }
                foreach (var w in mesh.boneWeights) { data.Write((float)w.boneIndex0); data.Write((float)w.boneIndex1); data.Write((float)w.boneIndex2); data.Write((float)w.boneIndex3); data.Write(w.weight0); data.Write(w.weight1); data.Write(w.weight2); data.Write(w.weight3); }
                foreach (var bone in rig.Bones) { string label = bone.name.Replace("Bip01 ", ""); Put(rig.RestPlace(label)); Turn(rig.RestTurn(label)); }
                for (int part = 0; part < 2; part++) foreach (int i in mesh.GetTriangles(part)) data.Write((float)i);
                return new { rig.name, at, points = mesh.vertexCount, parts, bones = rig.Bones.Length };
            }).ToArray();
            float low = -20, step = .125f; int wide = 321; long ground = -1, film = -1;
            while (!chapter.Over && chapter.Clock < to)
            {
                chapter.Frame(1f / rate);
                if (chapter.Clock < from || shown++ % every != 0) continue;
                if (ground < 0)
                {
                    ground = body.Position; for (int i = 0; i < wide * wide; i++) data.Write(chapter.Ground(new Vector3(low + i % wide * step, 0, low + i / wide * step)));
                    film = body.Position;
                }
                frames++; data.Write((float)chapter.Clock); Put(chapter.Lens.position); Turn(chapter.Lens.rotation);
                foreach (var rig in chapter.family) { data.Write(rig.root.gameObject.activeSelf ? 1f : 0); foreach (var bone in rig.Bones) { Put(bone.position); Turn(bone.rotation); } }
            }
            var head = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { people, ground = new { at = ground, low, step, wide }, film = new { at = film, frames, seconds = (float)every / rate } });
            using var file = System.IO.File.Create(V("FILM", "film.bin")); var all = new System.IO.BinaryWriter(file);
            all.Write(head.Length); all.Write(head); all.Write(new byte[(4 - head.Length % 4) % 4]); body.Position = 0; body.CopyTo(file);
            TestContext.Out.WriteLine($"{frames} frames from {from} to {chapter.Clock:F2} s, {file.Length / 1e6:F1} MB");
        }

        /// <summary>Where every foot that carries weight touches the floor, a frame a line, into the file PRINTS names. prints.mjs draws it.</summary>
        [Test] public void Prints()
        {
            StoryMoves.Old(Environment.GetEnvironmentVariable("OLD"));
            double from = D("FROM", 0), to = D("TO", 1); var frames = Frames(V("RATE", "60")); int frame = 0;
            var chapter = new Chapter(N("FIRST", 0)); using var file = new System.IO.StreamWriter(V("PRINTS", "prints.txt"));
            var meters = chapter.family.Select((rig, i) => new Meter(rig, Chapter.Bodies[i], chapter.motion, p => chapter.Floor(rig, p))).ToArray();
            var soles = chapter.family.Select(rig => new Soles(rig)).ToArray(); var at = new Vector3[2 * Soles.Points];
            while (!chapter.Over && chapter.Clock < to)
            {
                chapter.Frame(frames(frame++));
                for (int i = 0; i < 5; i++)
                {
                    if (!chapter.family[i].root.gameObject.activeSelf) continue;
                    meters[i].Look(chapter.Step, chapter.Clock, "", chapter.Unseen); if (chapter.Clock < from) continue;
                    soles[i].Read(at);
                    for (int foot = 0; foot < 2; foot++)
                        if (meters[i].bears[foot]) file.WriteLine(FormattableString.Invariant($"{frame} {chapter.family[i].name} {foot} {string.Join(" ", at.Skip(foot * Soles.Points).Take(Soles.Points).Select(p => FormattableString.Invariant($"{p.x:F4} {p.z:F4}")))}"));
                }
            }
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
