using System;
using System.Collections.Generic;
using System.Text;

namespace SpaceDragon.TownDrive
{
    /// <summary>The prologue drive as plain rules (Paul, December 27, 2026): Maria runs errands and
    /// picks the kids up from school before anyone can fly, and buckling each child in is a basic
    /// challenge. The schools are generic placeholders ("Use placeholders"): nothing here names a
    /// real school. Nobody can lose, nothing needs reading, and help always finishes a buckle.</summary>
    public enum PrologueStopKind { Errand, SchoolPickup, Home }

    public sealed class PrologueStop
    {
        public string id, label;
        public PrologueStopKind kind;
        public string[] riders = Array.Empty<string>();
    }

    public enum BeltState { Open, Latched }

    /// <summary>One buckle. The tongue slides back and forth across the buckle; a press while it's
    /// inside the window latches it. A miss costs nothing. After two misses or 6 s the window grows;
    /// after four misses or 12 s the tongue slows and settles in the window, so any press latches;
    /// with no press at all, Maria's hands click it at 15 s. Help is recorded, never mastery.</summary>
    public sealed class BuckleChallenge
    {
        public const double Period = 1.6, Window = 0.12, WiderWindow = 0.21, WidenAfter = 6, GuideAfter = 12, AutoAfter = 15;
        public const int WidenMisses = 2, GuideMisses = 4;

        public BeltState state = BeltState.Open;
        public double elapsed, phase;
        public int presses, misses;
        public bool assisted;

        public bool Guided => misses >= GuideMisses || elapsed >= GuideAfter;
        public double HalfWindow => Guided ? 0.5 : (misses >= WidenMisses || elapsed >= WidenAfter) ? WiderWindow : Window;

        /// <summary>Tongue position 0..1 across the buckle; the latch sits at 0.5.</summary>
        public double Tongue => Guided ? 0.5 : 0.5 - 0.5 * Math.Cos(2 * Math.PI * phase);

        /// <summary>Advance by dt seconds. Returns true on the step that latches.</summary>
        public bool Step(double dt, bool pressed)
        {
            if (state == BeltState.Latched || dt < 0 || double.IsNaN(dt)) return false;
            elapsed += dt;
            double speed = Guided ? 0 : 1 / Period;
            phase = (phase + dt * speed) % 1;
            if (pressed)
            {
                presses++;
                if (Math.Abs(Tongue - 0.5) <= HalfWindow) return Latch(misses >= WidenMisses || elapsed >= WidenAfter);
                misses++;
            }
            if (elapsed >= AutoAfter) return Latch(true);
            return false;
        }

        bool Latch(bool help) { state = BeltState.Latched; assisted = help; return true; }
    }

    public sealed class DrivePrologue
    {
        public static PrologueStop[] DefaultPlan() => new[]
        {
            new PrologueStop { id = "errand-groceries", label = "The grocery store", kind = PrologueStopKind.Errand },
            new PrologueStop { id = "errand-garden-center", label = "The Home Depot garden center", kind = PrologueStopKind.Errand },
            new PrologueStop { id = "school-girls", label = "The girls' school", kind = PrologueStopKind.SchoolPickup, riders = new[] { "Luna", "Lyla" } },
            new PrologueStop { id = "school-luke", label = "Luke's school", kind = PrologueStopKind.SchoolPickup, riders = new[] { "Luke" } },
            new PrologueStop { id = "home", label = "Home", kind = PrologueStopKind.Home },
        };

        readonly PrologueStop[] plan;
        readonly List<string> aboard = new List<string>();
        readonly Dictionary<string, BuckleChallenge> belts = new Dictionary<string, BuckleChallenge>();
        public int StopIndex { get; private set; }
        public int ArrivalsRecorded { get; private set; }

        public DrivePrologue(PrologueStop[] plan = null) { this.plan = plan ?? DefaultPlan(); }

        public PrologueStop Next => StopIndex < plan.Length ? plan[StopIndex] : null;
        public bool Finished => StopIndex >= plan.Length;
        public IReadOnlyList<string> Aboard => aboard;
        public BuckleChallenge Belt(string rider) => belts.TryGetValue(rider, out var b) ? b : null;

        /// <summary>The van leaves only when everyone aboard is buckled.</summary>
        public bool CanDrive
        {
            get { foreach (var r in aboard) if (belts[r].state != BeltState.Latched) return false; return true; }
        }

        /// <summary>Arrive at a stop. Only the next stop counts, and only once, so a repeated
        /// trigger or a reload can't skip ahead or board anyone twice. Pickups board their riders
        /// with open belts.</summary>
        public bool Arrive(string stopId)
        {
            var next = Next;
            if (next == null || next.id != stopId || !CanDrive) return false;
            foreach (var rider in next.riders)
                if (!aboard.Contains(rider)) { aboard.Add(rider); belts[rider] = new BuckleChallenge(); }
            StopIndex++;
            ArrivalsRecorded++;
            return true;
        }

        /// <summary>Save as "v1|stop|rider=L|rider=O". Optional help fields are
        /// ignored by old readers. Open belts restart their timer on reload.</summary>
        public string Save()
        {
            var sb = new StringBuilder("v1|").Append(StopIndex);
            foreach (var r in aboard) sb.Append('|').Append(r).Append('=').Append(belts[r].state == BeltState.Latched ? 'L' : 'O');
            foreach (var r in aboard) if (belts[r].assisted) sb.Append("|help=").Append(r);
            return sb.ToString();
        }

        public static DrivePrologue Load(string saved, PrologueStop[] plan = null)
        {
            var p = new DrivePrologue(plan);
            if (string.IsNullOrEmpty(saved)) return p;
            var parts = saved.Split('|');
            if (parts.Length < 2 || parts[0] != "v1" || !int.TryParse(parts[1], out int index)) return p;
            p.StopIndex = Math.Max(0, Math.Min(index, p.plan.Length));
            var allowed = new HashSet<string>();
            for (int i = 0; i < p.StopIndex; i++) foreach (var r in p.plan[i].riders) allowed.Add(r);
            for (int i = 2; i < parts.Length; i++)
            {
                var kv = parts[i].Split('=');
                if (kv.Length != 2 || !allowed.Contains(kv[0]) || p.aboard.Contains(kv[0])) continue;
                p.aboard.Add(kv[0]);
                p.belts[kv[0]] = new BuckleChallenge { state = kv[1] == "L" ? BeltState.Latched : BeltState.Open };
            }
            foreach (var r in allowed)
                if (!p.aboard.Contains(r)) { p.aboard.Add(r); p.belts[r] = new BuckleChallenge(); }
            for (int i = 2; i < parts.Length; ++i)
                if (parts[i].StartsWith("help=", StringComparison.Ordinal)
                    && p.belts.TryGetValue(parts[i].Substring(5), out var belt) && belt.state == BeltState.Latched)
                    belt.assisted = true;
            return p;
        }
    }
}
