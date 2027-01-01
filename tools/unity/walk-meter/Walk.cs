using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>Chapter one, or part of it, played once and watched by one <see cref="Meter"/> for each person and scene.</summary>
    internal sealed class Walk
    {
        public sealed class Part
        {
            public string name; public Meter[] who; public double from, to;
            /// <summary>Where everyone was, and which way they faced, on the last frame of the scene.</summary>
            public Vector3[] place; public float[] facing;
        }

        public readonly List<Part> parts = new List<Part>();
        public int frames;

        /// <param name="old">What to switch back to how it was, as in -storyOldMotion. Nothing leaves everything on.</param>
        /// <param name="length">How long each frame takes.</param>
        public Walk(string old, int first, int last, Func<int, float> length)
        {
            StoryMoves.Old(old);
            try
            {
                var chapter = new Chapter(first); Part part = null;
                while (!chapter.Over && chapter.Beat <= last)
                {
                    chapter.Frame(length(frames++));
                    if (chapter.Over || chapter.Beat > last) break;
                    if (part == null || chapter.Scene_ != part.name)
                        parts.Add(part = new Part
                        {
                            name = chapter.Scene_, from = chapter.Clock, place = new Vector3[5], facing = new float[5],
                            who = chapter.family.Select((one, i) => new Meter(one, Chapter.Bodies[i], chapter.motion, p => chapter.Floor(one, p))).ToArray(),
                        });
                    part.to = chapter.Clock;
                    for (int i = 0; i < 5; i++)
                    {
                        var one = chapter.family[i]; part.place[i] = one.root.position; part.facing[i] = one.root.eulerAngles.y;
                        if (one.root.gameObject.activeSelf) part.who[i].Look(chapter.Step, chapter.Clock, part.name, chapter.Unseen);
                    }
                }
            }
            finally { StoryMoves.Old(null); }
        }

        private IEnumerable<Meter> All => parts.SelectMany(p => p.who);
        /// <summary>Metres that feet slid while they carried weight, everyone together.</summary>
        public float Slid => All.Sum(m => m.slid);
        public float Walked => All.Sum(m => m.walked);
        private static Meter.Fault Most(IEnumerable<Meter.Fault> all) => all.OrderByDescending(f => Math.Abs(f.size)).First();
        public Meter.Fault Slide => Most(All.Select(m => m.worstSlide));
        public Meter.Fault Pop => Most(All.Select(m => m.worstPop));
        public Meter.Fault Turn => Most(All.Select(m => m.worstTurn));
        public Meter.Fault Under => Most(All.Select(m => m.deepest));
        public Meter.Fault Over => Most(All.Select(m => m.highest));
        public Meter.Fault Shoulder => Most(All.Select(m => m.worstShoulder));
        public Meter.Fault Hand => Most(All.Select(m => m.worstHand));
        /// <summary>The fastest hand that nothing guides, and the elbow furthest out to the side at a walking pace, with the seconds anybody's was over 12 centimetres.</summary>
        public Meter.Fault Loose => Most(All.Select(m => m.worstLoose));
        public Meter.Fault Elbow => Most(All.Select(m => m.worstElbow));
        public float Wings => All.Sum(m => m.wings);
        /// <summary>What turned back most often within half a second, and the seconds anything trembled.</summary>
        public Meter.Fault Tremble => Most(All.Select(m => m.worstTremble));
        public float Trembling => All.Sum(m => m.trembling);
        /// <summary>How far somebody's hips came down on level ground to let a foot reach it, and the seconds anybody's were more than three centimetres down.</summary>
        public Meter.Fault Sink => Most(All.Select(m => m.worstSink));
        public float Sunk => All.Sum(m => m.sunk);
        /// <summary>The part of all walking with no foot standing still.</summary>
        public float Adrift => All.Sum(m => m.adrift) / Math.Max(.001f, All.Sum(m => m.walking));
        public int Steps => All.Sum(m => m.taken);
        /// <summary>The part of all planted feet that moved under two centimetres before they were lifted again.</summary>
        public float Held => 1 - All.Sum(m => m.slides.Count) / Math.Max(1f, All.Sum(m => m.plants));
        public int Stutters => All.Sum(m => m.stutters.Count);
        public int Turns => All.Sum(m => m.turns.Count);
        public int Pops => All.Sum(m => m.pops.Count);

        /// <summary>One line for each scene and person, then the worst moments, one for each person and quarter second.</summary>
        public IEnumerable<string> Report(int lines = 12)
        {
            foreach (var part in parts)
            {
                yield return $"--- {part.name} {part.from:F1} to {part.to:F1}";
                foreach (var m in part.who)
                    yield return $"  {m.Name,-6}{m.walked,5:F1} m slid {m.slid * 100,5:F0} worst{m.worstSlide.size,5:F1}@{m.worstSlide.at,5:F1} | pops {m.pops.Count,4} worst{m.worstPop.size,6:F2}@{m.worstPop.at,6:F2} {m.worstPop.what,-10} | turns {m.turns.Count,3} worst{m.worstTurn.size,4:F0}@{m.worstTurn.at,6:F2} | under{m.deepest.size,6:F1}@{m.deepest.at,5:F1} over{m.highest.size,5:F1}@{m.highest.at,5:F1} | hips{m.worstSink.size,5:F1}@{m.worstSink.at,5:F1} | shoulder {m.worstShoulder.size:F1} | hand {m.worstHand.size:F2}@{m.worstHand.at:F1} free {m.worstLoose.size:F2}@{m.worstLoose.at:F1} | elbow {m.worstElbow.size:F0} for {m.wings:F1} | trembles {m.trembling:F1} worst {m.worstTremble.size:F0}@{m.worstTremble.at:F1} {m.worstTremble.what}";
            }
            IEnumerable<string> Worst(string sign, Func<Meter, List<Meter.Fault>> which) => All.SelectMany(m => which(m).Select(f => (m.Name, f))).GroupBy(x => (x.Name, (int)(x.f.at * 4)))
                .Select(g => (f: g.OrderByDescending(x => x.f.size).First().f, n: g.Count())).OrderByDescending(x => x.f.size).Take(lines).Select(x => $"  {sign} {x.f.size,6:F2} at {x.f.at,7:F3} {x.f.scene,-10} {x.f.what,-10} x{x.n,-3} {x.f.during}");
            foreach (var line in Worst("P", m => m.pops)) yield return line;
            foreach (var line in Worst("T", m => m.turns)) yield return line;
            foreach (var line in Worst("S", m => m.slides)) yield return line;
            foreach (var line in Worst("J", m => m.stutters)) yield return line;
            yield return $"=== {frames} frames, walked {Walked:F1} m, slid {Slid:F1} m, worst slide {Slide.size:F2} cm, pop {Pop.size:F2} cm, turn {Turn.size:F0}, under {Under.size:F1} cm, over {Over.size:F1} cm, hips {Sink.size:F1} cm down and {Sunk:F1} s over 3, shoulder {Shoulder.size:F1} cm, hand {Hand.size:F2} m/s and free {Loose.size:F2}, elbows out {Wings:F1} s, trembling {Trembling:F1} s, adrift {Adrift * 100:F1}%, {Stutters} stutters in {Steps} steps, {All.Sum(m => m.slides.Count)} of {All.Sum(m => m.plants)} planted feet moved over 2 cm";
        }
    }
}
