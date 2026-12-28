using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    [Explicit]
    public sealed class ArmProbe
    {
        [Test] public void Arms()
        {
            StoryMoves.Old(Environment.GetEnvironmentVariable("OLD"));
            var chapter = new Chapter(0); float dt = 1f / 60;
            var hands = chapter.family.Select(r => new[] { r.Bone("L Hand"), r.Bone("R Hand") }).ToArray();
            var chest = chapter.family.Select(r => r.Bone("Spine2")).ToArray();
            var last = new Vector3[5, 2]; var have = new bool[5];
            var rows = new Dictionary<string, float[]>(); // key -> secs, travel, fast secs, max speed
            int frames = 0; var peaks = new List<string>();
            while (!chapter.Over && frames < 60 * 600)
            {
                chapter.Frame(dt); frames++;
                for (int i = 0; i < 5; i++)
                {
                    var rig = chapter.family[i];
                    if (!rig.root.gameObject.activeSelf || chapter.Unseen) { have[i] = false; continue; }
                    for (int h = 0; h < 2; h++)
                    {
                        var local = Quaternion.Inverse(chest[i].rotation) * (hands[i][h].position - chest[i].position);
                        if (have[i])
                        {
                            float v = (local - last[i, h]).magnitude / dt;
                            var reach = h == 0 ? rig.left : rig.right; bool guided = reach.weight > 0 || reach.goal > 0;
                            string key = $"{chapter.Scene_,-10} {rig.name,-6} {(h == 0 ? "L" : "R")} {(guided ? "REACH" : "clip ")} {rig.Playing}";
                            if (v > 1.8f && peaks.Count < 400 && !System.Text.RegularExpressions.Regex.IsMatch(rig.Playing, "walk|run|stroll|jog")) peaks.Add($"{chapter.Clock,7:F2} {key} {v:F2}");
                            if (!rows.TryGetValue(key, out var r)) rows[key] = r = new float[4];
                            r[0] += dt; r[1] += v * dt; if (v > 1.2f) r[2] += dt; r[3] = Math.Max(r[3], v);
                        }
                        last[i, h] = local;
                    }
                    have[i] = true;
                }
            }
            TestContext.Out.WriteLine($"{frames} frames, {chapter.Clock:F1} s");
            if (Environment.GetEnvironmentVariable("PEAKS") != null) foreach (var p in peaks) TestContext.Out.WriteLine(p);
            foreach (var kv in rows.OrderByDescending(k => k.Value[3]).Take(int.Parse(Environment.GetEnvironmentVariable("LINES") ?? "40")))
                TestContext.Out.WriteLine($"{kv.Key,-48} {kv.Value[0],6:F1}s  {kv.Value[1] / kv.Value[0],5:F2} m/s avg  {kv.Value[2],5:F1}s fast  peak {kv.Value[3],5:F2}");
        }
    }
}
