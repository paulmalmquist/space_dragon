using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// Finds a hold that two hands fit in, for when a body or a hand changes. It puts thousands of holds into the story, one
    /// after another, on the family's own arms and skin, and keeps the one that costs the least. Fingers that sink in cost
    /// most, then palms and fingers that don't touch, then wrists that bend further than they like.
    ///
    ///   HOLD=LittleHand SECONDS=60 SEED=1 dotnet test -c Release --logger "console;verbosity=detailed" -- "NUnit.Where=method == 'Search'"
    ///
    /// HOLD is one of the four names in StoryStage.Hands.cs, and CLOSED how far the big hand closes at the least. Run a few
    /// seeds side by side, put the best ones in the story, draw them with storyboard.mjs and choose by eye: the numbers can't
    /// tell a father's hand round his daughter's from a handshake.
    /// </summary>
    [Explicit]
    public sealed class HoldSearch
    {
        private static string V(string name, string otherwise) => Environment.GetEnvironmentVariable(name) is string s && s != "" ? s : otherwise;
        private static float N(string name, string otherwise) => float.Parse(V(name, otherwise), CultureInfo.InvariantCulture);

        // Small wrist (3), where its fingers point (round, up), its palm, both grips, then lean, ahead, turn, elbow and front.
        private static readonly float[] Least = { .04f, .03f, -.09f, -.2f, -.35f, -.35f, .15f, .05f, -.35f, -.35f, -.9f, 0, -.05f }, Most = { .16f, .085f, .04f, 2.1f, .35f, .35f, .8f, .85f, .55f, .75f, .9f, 1, .16f };

        [Test]
        public void Search()
        {
            string name = V("HOLD", "LittleHand"); bool air = name.EndsWith("Out", StringComparison.Ordinal), luke = name.StartsWith("Bigger", StringComparison.Ordinal);
            var chapter = new Chapter(air ? 8 : 2); while (chapter.Beat < (air ? 8 : 2)) chapter.Frame(1 / 60f);
            double from = chapter.Clock; while (chapter.Clock - from < N("AT", air ? "12" : "10.5")) chapter.Frame(1 / 60f);
            var hold = Inside.Find(typeof(StoryStage), name); var make = hold.FieldType.GetConstructors(Inside.Hidden).Single(c => c.GetParameters().Length == 10);
            var hands = typeof(StoryStage).GetMethod("Hands", Inside.Hidden); var pairs = Pair.Now(chapter).Where(p => p.small.name == "Luke" == luke).Select(p => (p, a: Skin.Hand(p.big, p.left), b: Skin.Hand(p.small, !p.left))).ToArray();
            var rigs = pairs.SelectMany(p => new[] { p.p.big, p.p.small }).Distinct().ToArray(); var dice = new System.Random((int)N("SEED", "1")); float[] least = (float[])Least.Clone(); least[6] = N("CLOSED", ".45");

            object Hold(float[] v)
            {
                var fingers = (new Vector3(-Mathf.Sin(v[3]), 0, Mathf.Cos(v[3])) * Mathf.Sqrt(1 - v[4] * v[4]) + Vector3.up * v[4]).normalized;
                var palm = Vector3.ProjectOnPlane(Vector3.down + Vector3.Cross(fingers, Vector3.up).normalized * v[5], fingers).normalized;
                return make.Invoke(new object[] { new Vector3(v[0], v[1], v[2]), fingers, palm, v[6], v[7], v[8], v[9], v[10], v[11], v[12] });
            }
            float Cost(object one, List<string> say = null)
            {
                hold.SetValue(null, one); foreach (var pair in pairs) pair.p.Afresh();
                for (int i = 0; i < 2; i++)
                {
                    hands.Invoke(chapter.Stage, null);
                    foreach (var rig in rigs) { foreach (var reach in new[] { rig.left, rig.right }) { reach.weight = reach.goal; reach.grip = reach.gripGoal; reach.still = reach.stillGoal; } rig.Cut(); rig.Tick(1 / 60f); }
                }
                float all = 0;
                foreach (var (p, a, b) in pairs)
                {
                    a.Read(); b.Read(); var big = a.To(b); var small = b.To(a); float deep = Mathf.Max(big.deep, small.deep);
                    var (bend, aside) = Wrist(p.big, p.left); var (bend2, aside2) = Wrist(p.small, !p.left); float Over(float angle, float free) => Mathf.Max(0, Mathf.Abs(angle) - free);
                    all += Mathf.Max(0, deep - .003f) * 11 + (big.pressed + small.pressed) * .1f + big.gap[0] * 1.5f + small.gap[0] * 1.2f + big.gap[1] * .8f + big.gap.Skip(2).Sum() * 1.4f + small.gap.Skip(1).Sum() * .12f
                        + (Over(bend, 25) + Over(bend2, 28) + 1.4f * Over(aside, 14) + 1.4f * Over(aside2, 18)) * .0016f;
                    say?.Add(FormattableString.Invariant($"{p.Name}: {deep * 1000:F1} mm in, gaps of the big hand {string.Join(" ", big.gap.Select(g => (g * 1000).ToString("F0")))} and the small one {string.Join(" ", small.gap.Select(g => (g * 1000).ToString("F0")))}, wrists bent {bend:F0}/{aside:F0} and {bend2:F0}/{aside2:F0}"));
                }
                return all / pairs.Length;
            }

            var before = hold.GetValue(null); var said = new List<string>(); float start = Cost(before, said); TestContext.Out.WriteLine(FormattableString.Invariant($"now {start:F4} | {string.Join(" | ", said)}"));
            var clock = System.Diagnostics.Stopwatch.StartNew(); float[] top = null; float best = 9; int tries = 0; float seconds = N("SECONDS", "45");
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                // The best of a handful of guesses, or the best so far, and then smaller and smaller steps from there.
                float[] at = null; float cost = 9;
                if (top != null && dice.NextDouble() < .35) { at = top; cost = best; }
                else for (int i = 0; i < 14; i++) { var guess = least.Zip(Most, (l, m) => l + (m - l) * (float)dice.NextDouble()).ToArray(); float c = Cost(Hold(guess)); tries++; if (c < cost) { cost = c; at = guess; } }
                float step = .10f; int bad = 0;
                while (bad < 60 && clock.Elapsed.TotalSeconds < seconds)
                {
                    var next = at.Select((x, i) => Mathf.Clamp(x + (float)(Math.Sqrt(-2 * Math.Log(1 - dice.NextDouble())) * Math.Cos(2 * Math.PI * dice.NextDouble())) * step * (Most[i] - least[i]), least[i], Most[i])).ToArray();
                    float c = Cost(Hold(next)); tries++; if (c < cost) { cost = c; at = next; bad = 0; step *= 1.15f; } else { bad++; step *= .96f; }
                }
                if (cost < best) { best = cost; top = at; }
            }
            said.Clear(); var found = Hold(top); Cost(found, said); hold.SetValue(null, before);
            string Way(string part) { var v = Inside.Of<Vector3>(found, part); return FormattableString.Invariant($"new Vector3({v.x:F4}f, {v.y:F4}f, {v.z:F4}f)"); }
            TestContext.Out.WriteLine(FormattableString.Invariant($"best {best:F4} of {tries} | {string.Join(" | ", said)}"));
            TestContext.Out.WriteLine($"{name} = new Grasp({Way("wrist")}, {Way("fingers")}, {Way("palm")}, {string.Join(", ", new[] { "big", "small", "lean", "ahead", "turn", "elbow", "front" }.Select(part => FormattableString.Invariant($"{Inside.Of<float>(found, part):F3}f")))});");
        }

        /// <summary>How far a wrist is bent toward the palm, and toward the thumb, in degrees.</summary>
        private static (float bend, float aside) Wrist(StoryRig who, bool left)
        {
            string side = left ? "L " : "R "; var hand = who.Bone(side + "Hand"); var fore = (hand.position - who.Bone(side + "Forearm").position).normalized;
            var axes = new object[] { left, null, null }; typeof(StoryRig).GetMethod("HandAxes", Inside.Hidden).Invoke(who, axes);
            var turned = hand.rotation * Quaternion.Inverse(who.RestTurn(side + "Hand")); Vector3 fingers = turned * (Vector3)axes[1], palm = turned * (Vector3)axes[2], thumb = Vector3.Cross(fingers, palm) * (left ? 1 : -1);
            return (Mathf.Atan2(-Vector3.Dot(fore, palm), Vector3.Dot(fore, fingers)) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(-Vector3.Dot(fore, thumb), -1, 1)) * Mathf.Rad2Deg);
        }
    }
}
