using System;
using System.Collections.Generic;

namespace SpaceDragon.TownDrive
{
    /// <summary>Real Florida street signs and stop bars for the drive, sized and placed to the
    /// MUTCD (2009 edition with FDOT's adoption) instead of by eye. Plain C#, no engine: the Unity
    /// adapter turns each placement into a sign. Sizes are in metres; s is distance along the route.
    /// The ECHO review (December 27) measured the imported signs at two to three times real size.</summary>
    public static class DriveSignage
    {
        public const double Inch = 0.0254, Foot = 0.3048;

        // MUTCD Table 2B-1: R1-1 is 30 in on a single-lane approach, 36 in on a multi-lane one.
        public const double StopSingleLane = 30 * Inch, StopMultiLane = 36 * Inch;
        // Table 2B-1: R2-1 is 24 x 30 in on a single-lane road, 30 x 36 in on a multi-lane road.
        public const double SpeedSingleWidth = 24 * Inch, SpeedSingleHeight = 30 * Inch;
        public const double SpeedMultiWidth = 30 * Inch, SpeedMultiHeight = 36 * Inch;
        // Section 2A.18: the bottom of a sign is at least 7 ft up where people walk or park.
        public const double MountBottom = 7 * Foot;
        // Section 2A.19: at least 2 ft from the face of the curb to the sign's near edge.
        public const double CurbClearance = 2 * Foot;
        // Section 3B.16 allows 12 to 24 in; FDOT Standard Plans Index 711-001 uses 24 in,
        // set 4 ft back from the crossing edge.
        public const double StopBarWidth = 24 * Inch, StopBarSetback = 4 * Foot;
        // Section 2D.43: post-mounted name letters are 6 in, or 4 in on local roads of 25 mph or
        // less, and 8 in on multi-lane roads over 40 mph. Overhead names are 12 in.
        public const double LetterLocal = 4 * Inch, LetterStandard = 6 * Inch, LetterFast = 8 * Inch, LetterOverhead = 12 * Inch;
        /// <summary>Blades are the letter height plus 1 in above and below, rounded to the
        /// common stock sizes: 6, 8, 10 and 18 in.</summary>
        public static double BladeHeight(double letter) =>
            letter <= LetterLocal + 1e-9 ? 6 * Inch : letter <= LetterStandard + 1e-9 ? 8 * Inch :
            letter <= LetterFast + 1e-9 ? 10 * Inch : 18 * Inch;
        /// <summary>Highway Gothic mixed case averages about 0.62 of the letter height per
        /// character, plus a 2.5-letter margin. Stock blades come in 6 in steps.</summary>
        public static double BladeLength(string text, double letter)
        {
            double raw = (text?.Length ?? 0) * letter * 0.62 + 2.5 * letter;
            return Math.Ceiling(raw / (6 * Inch) - 1e-9) * (6 * Inch);
        }

        /// <summary>Street suffixes as Palm Beach County blades print them (MUTCD Table 1A-2).</summary>
        public static string Abbreviate(string label)
        {
            if (string.IsNullOrEmpty(label)) return label;
            var words = label.Split(' ');
            string last = words[words.Length - 1];
            string shortForm = last switch
            {
                "Court" => "Ct", "Boulevard" => "Blvd", "Road" => "Rd", "Street" => "St", "Avenue" => "Ave",
                "Terrace" => "Ter", "Lane" => "Ln", "Drive" => "Dr", "Circle" => "Cir", "Place" => "Pl", "Way" => "Way",
                "Trail" => "Trl", "Parkway" => "Pkwy", _ => last,
            };
            words[words.Length - 1] = shortForm;
            for (int i = 0; i < words.Length; i++)
                if (words.Length > 1 && (words[i] == "South" || words[i] == "North" || words[i] == "East" || words[i] == "West"))
                    words[i] = words[i].Substring(0, 1);
            return string.Join(" ", words);
        }

        /// <summary>Which street yields at a junction with no signal: the one of lower rank, or
        /// both on a tie. A court or lane ranks 1, a drive, way or trail 2, a boulevard, road,
        /// avenue or street 3. An invented connector ranks 0, so it always stops.</summary>
        public static int Rank(string label)
        {
            if (string.IsNullOrEmpty(label)) return 0;
            var words = label.Split(' ');
            int i = words.Length - 1;
            while (i > 0 && (words[i] == "South" || words[i] == "North" || words[i] == "East" || words[i] == "West")) i--;
            switch (words[i])
            {
                case "Court": case "Lane": case "Terrace": case "Circle": case "Place": return 1;
                case "Drive": case "Way": case "Trail": case "Trails": case "Parkway": return 2;
                default: return 3;
            }
        }

        public enum Kind { Stop, StopBar, SpeedLimit, StreetName, OverheadStreetName }

        public sealed class Placement
        {
            public Kind kind;
            public string code, text;
            public double s, side, lateral, width, height, bottom;
            public override string ToString() => $"{code} {text} at {s:0.0} m: {width:0.000} x {height:0.000} m, bottom {bottom:0.00} m";
        }

        /// <summary>Posted limit for a route section. Mapped OpenStreetMap limits win; until the map
        /// layout is wired in, neighborhood streets read 25 and arterials 45 (PROPOSED).</summary>
        public static double PostedMph(RouteSection section, IDictionary<string, double> mapped = null)
        {
            if (section == null) return 25;
            if (mapped != null && section.label != null && mapped.TryGetValue(section.label, out double mph)) return mph;
            if (section.postedMph > 0) return section.postedMph;
            return section.character == "neighborhood" || section.lanes <= 1 ? 25 : 45;
        }

        static RouteSection SectionAt(RouteSection[] sections, double s)
        {
            foreach (var section in sections) if (s >= section.startS && s <= section.endS) return section;
            return sections.Length > 0 ? sections[sections.Length - 1] : null;
        }

        static string StreetAt(RouteStreetSpan[] spans, double s)
        {
            foreach (var span in spans) if (s >= span.fromS && s < span.toS) return span.invented ? null : span.label;
            return null;
        }

        /// <summary>Every sign and stop bar the route needs. A turn onto another street with no
        /// signal within 40 m, from a street of the same or lower rank, gets a stop sign, a stop bar
        /// and the cross street's blade on the same post; a signalled turn gets the overhead name on the mast arm; every street the
        /// route enters gets a speed limit sign 60 m in, if it runs at least 150 m.</summary>
        /// <param name="mappedStops">Turn ids where the map shows a stop sign on the route's
        /// approach. When given, it replaces the rank rule.</param>
        public static List<Placement> Plan(DriveRouteData route, double[] signalS, IDictionary<string, double> mappedMph = null,
            ICollection<string> mappedStops = null)
        {
            var list = new List<Placement>();
            if (route?.sections == null || route.turns == null) return list;
            var spans = route.streetSpans ?? Array.Empty<RouteStreetSpan>();
            signalS ??= Array.Empty<double>();
            foreach (var turn in route.turns)
            {
                string from = StreetAt(spans, turn.approachS), to = StreetAt(spans, turn.exitS);
                if (to == null || from == to) continue;
                var approach = SectionAt(route.sections, turn.approachS);
                var cross = SectionAt(route.sections, turn.exitS);
                bool signal = false;
                foreach (double s in signalS) if (Math.Abs(s - turn.approachS) <= 40) signal = true;
                double crossMph = PostedMph(cross, mappedMph);
                double crossLetters = crossMph > 40 && cross.lanes > 1 ? LetterFast : crossMph <= 25 ? LetterLocal : LetterStandard;
                double curb = DriveRoute.RoadHalfWidth(approach) + approach.curbWidth;
                if (signal)
                {
                    list.Add(new Placement { kind = Kind.OverheadStreetName, code = "D3-1 overhead", text = Abbreviate(to), s = turn.approachS,
                        side = 0, lateral = 0, width = BladeLength(Abbreviate(to), LetterOverhead), height = BladeHeight(LetterOverhead), bottom = 17 * Foot });
                    continue;
                }
                bool yields = mappedStops != null ? mappedStops.Contains(turn.id) : Rank(from) <= Rank(to);
                if (!yields) continue;
                double stop = approach.lanes > 1 ? StopMultiLane : StopSingleLane;
                list.Add(new Placement { kind = Kind.StopBar, code = "Stop bar", text = "", s = turn.approachS - StopBarSetback,
                    side = 0, lateral = 0, width = approach.lanes * approach.laneWidth, height = StopBarWidth, bottom = 0 });
                list.Add(new Placement { kind = Kind.Stop, code = "R1-1", text = "STOP", s = turn.approachS - StopBarSetback,
                    side = 1, lateral = curb + CurbClearance + stop / 2, width = stop, height = stop, bottom = MountBottom });
                double blade = BladeHeight(crossLetters);
                list.Add(new Placement { kind = Kind.StreetName, code = "D3-1", text = Abbreviate(to), s = turn.approachS - StopBarSetback,
                    side = 1, lateral = curb + CurbClearance + stop / 2, width = BladeLength(Abbreviate(to), crossLetters), height = blade,
                    bottom = MountBottom + stop + 3 * Inch });
            }
            for (int i = 0; i < spans.Length; i++)
            {
                var span = spans[i];
                if (span.invented || span.toS - span.fromS < 150) continue;
                if (i > 0 && spans[i - 1].label == span.label) continue;
                var section = SectionAt(route.sections, span.fromS + 60);
                double mph = PostedMph(section, mappedMph);
                bool multi = section.lanes > 1;
                double curb = DriveRoute.RoadHalfWidth(section) + section.curbWidth;
                double w = multi ? SpeedMultiWidth : SpeedSingleWidth;
                list.Add(new Placement { kind = Kind.SpeedLimit, code = "R2-1", text = $"SPEED LIMIT {mph:0}", s = span.fromS + 60,
                    side = 1, lateral = curb + CurbClearance + w / 2, width = w, height = multi ? SpeedMultiHeight : SpeedSingleHeight,
                    bottom = MountBottom });
            }
            list.Sort((a, b) => a.s.CompareTo(b.s));
            return list;
        }
    }
}
