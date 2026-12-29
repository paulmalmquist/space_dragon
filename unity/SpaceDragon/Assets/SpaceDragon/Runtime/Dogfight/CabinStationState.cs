using System;

namespace SpaceDragon.Dogfight
{
    /// <summary>DF-28. PROPOSED balance, stored on the encounter's tuning asset. Section 7 sets board sizes.</summary>
    [Serializable]
    public sealed class CabinStationTuning
    {
        public int GentleHoles = 3, NormalHoles = 4, HardHoles = 6;
        public int GentleGrid = 3, NormalGrid = 4, HardGrid = 4;
        public int GentleDials = 1, NormalDials = 2, HardDials = 3, DialStops = 8;
        public float HullRepair = 35, PropulsionRepair = 40, WeaponsRepair = 40;
        public float GentleSolveSeconds = 8, NormalHintSeconds = 6, HardHintSeconds = 12;
        public int PowerPips = 6, PipsPerTap = 2;
        public float EngineSpeed = 1.25f, WeaponFireRate = 1.4f, ShieldRegen = 1.5f;
        public int RingCount = 3, HardFoldsPerWave = 1;
        public float RingSeconds = 2, FoldMinMetres = 2000, FoldMaxMetres = 4000,
            RegroupSeconds = 6, FoldCooldown = 60;
        public DogfightDifficulty KnockbackFrom = DogfightDifficulty.Ace;

        internal static void RequirePositive(params float[] values)
        {
            foreach (float value in values)
                if (!FlightState.Finite(value) || value <= 0)
                    throw new ArgumentException("Cabin tuning needs finite positive values.");
        }

        internal float HelpAfter(DogfightDifficulty level) => level switch
        {
            DogfightDifficulty.Gentle => GentleSolveSeconds,
            DogfightDifficulty.Normal => NormalHintSeconds,
            DogfightDifficulty.Hard => HardHintSeconds,
            _ => float.PositiveInfinity
        };
    }

    public sealed class PlatePuzzle
    {
        readonly bool[] fitted;
        public int Holes => fitted.Length;
        public int NextHole => Array.IndexOf(fitted, false);
        internal PlatePuzzle(int holes) { fitted = new bool[holes]; }
        public int Shape(int hole) => (uint)hole < Holes ? Holes - 1 - hole : -1;
        public bool Fitted(int hole) => (uint)hole < Holes && fitted[hole];
        internal bool Fit(int hole, int shape)
        {
            if (shape < 0 || shape != Shape(hole) || fitted[hole]) return false;
            fitted[hole] = true;
            return true;
        }
        internal void Solve() => Array.Fill(fitted, true);
    }

    public sealed class DialPuzzle
    {
        readonly int[] notes;
        public int Dials => notes.Length;
        public int Stops { get; }
        public int TargetNote => 0;
        public int NextDial => Array.FindIndex(notes, n => n != 0);
        internal DialPuzzle(int count, int stops)
        {
            Stops = stops;
            notes = new int[count];
            for (int i = 0; i < notes.Length; i++) notes[i] = 1 + i % (Stops - 1);
        }
        public int Note(int dial) => (uint)dial < Dials ? notes[dial] : -1;
        internal bool Turn(int dial, int direction)
        {
            if ((uint)dial >= Dials || (direction != 1 && direction != -1)) return false;
            notes[dial] = (notes[dial] + direction + Stops) % Stops;
            return true;
        }
        internal void Solve() => Array.Clear(notes, 0, notes.Length);
    }

    [Flags]
    public enum PipePorts { None = 0, North = 1, East = 2, South = 4, West = 8 }

    /// <summary>Row-major. The Core enters the west side of tile 0. A snake route guarantees a
    /// solution, but any connected route wins. Power flows only through reciprocal ports.</summary>
    public sealed class FlowPuzzle
    {
        readonly PipePorts[] ports, solution;
        readonly bool[] lit;
        readonly int[] queue;
        public int Size { get; }
        public bool TwoEngines { get; }
        public int Leak { get; private set; }
        public int Outlet => ports.Length - (Size % 2 == 0 ? Size : 1);
        public PipePorts OutletSide => Size % 2 == 0 ? PipePorts.West : PipePorts.East;
        public bool Powered { get; private set; }
        public bool Complete => Powered && Leak < 0;
        public PipePorts Ports(int cell) => (uint)cell < ports.Length ? ports[cell] : PipePorts.None;
        public bool Lit(int cell) => (uint)cell < ports.Length && lit[cell];
        public int HintCell
        {
            get
            {
                if (!Powered)
                    for (int i = 0; i < ports.Length; i++)
                        if (ports[i] != solution[i]) return i;
                return Leak;
            }
        }

        internal FlowPuzzle(int size, bool twoEngines)
        {
            Size = size;
            TwoEngines = twoEngines;
            Leak = twoEngines ? Size + 1 : -1;
            ports = new PipePorts[Size * Size];
            solution = new PipePorts[ports.Length];
            lit = new bool[ports.Length];
            queue = new int[ports.Length];
            for (int i = 0; i < ports.Length; i++)
            {
                int y = i / Size, x = i % Size;
                bool right = y % 2 == 0;
                var entry = right ? PipePorts.West : PipePorts.East;
                var exit = right ? PipePorts.East : PipePorts.West;
                if (y > 0 && x == (right ? 0 : Size - 1)) entry = PipePorts.North;
                if (y < Size - 1 && x == (right ? Size - 1 : 0)) exit = PipePorts.South;
                solution[i] = entry | exit;
                if (twoEngines && i == Size - 1) solution[i] |= PipePorts.East;
                ports[i] = i % 3 == 0 ? Clockwise(solution[i]) : solution[i];
            }
            Trace();
        }

        static PipePorts Clockwise(PipePorts p) => (PipePorts)(((int)p << 1 & 15) | (int)p >> 3);
        internal bool Rotate(int cell)
        {
            if ((uint)cell >= ports.Length) return false;
            ports[cell] = Clockwise(ports[cell]);
            Trace();
            return true;
        }
        internal bool Seal(int cell)
        {
            if (cell < 0 || Leak != cell) return false;
            Leak = -1;
            return true;
        }
        internal void Solve()
        {
            solution.CopyTo(ports, 0);
            Leak = -1;
            Trace();
        }
        void Trace()
        {
            Array.Clear(lit, 0, lit.Length);
            int count = 0;
            void Connect(int cell, PipePorts incoming)
            {
                if (lit[cell] || (ports[cell] & incoming) == 0) return;
                lit[cell] = true;
                queue[count++] = cell;
            }
            Connect(0, PipePorts.West);
            for (int i = 0; i < count; i++)
            {
                int c = queue[i];
                PipePorts p = ports[c];
                if (c >= Size && (p & PipePorts.North) != 0) Connect(c - Size, PipePorts.South);
                if (c + Size < ports.Length && (p & PipePorts.South) != 0) Connect(c + Size, PipePorts.North);
                if (c % Size > 0 && (p & PipePorts.West) != 0) Connect(c - 1, PipePorts.East);
                if (c % Size < Size - 1 && (p & PipePorts.East) != 0) Connect(c + 1, PipePorts.West);
            }
            Powered = lit[Outlet] && (ports[Outlet] & OutletSide) != 0 &&
                (!TwoEngines || (lit[Size - 1] && (ports[Size - 1] & PipePorts.East) != 0));
        }
    }

    /// <summary>A single result for the encounter to apply, with no campaign or mastery writes.</summary>
    public readonly struct CabinRepair
    {
        public readonly DragonSystem System;
        public readonly float Amount;
        public readonly bool Assisted;
        public bool RefillBoost => System == DragonSystem.Propulsion;
        public bool ClearHeat => System == DragonSystem.Weapons;
        internal CabinRepair(DragonSystem system, float amount, bool assisted)
        { System = system; Amount = amount; Assisted = assisted; }
    }

    public sealed class CabinStationState
    {
        readonly CabinStationTuning tuning;
        readonly bool[] helped = new bool[3];
        DogfightDifficulty level;
        double idle;
        public DragonSystem? Active { get; private set; }
        public PlatePuzzle Plates { get; private set; }
        public FlowPuzzle Flow { get; private set; }
        public DialPuzzle Tune { get; private set; }
        int Next => Active switch
        {
            DragonSystem.Hull => Plates.NextHole,
            DragonSystem.Propulsion => Flow.HintCell,
            DragonSystem.Weapons => Tune.NextDial,
            _ => -1
        };
        public bool Complete => Active.HasValue && Next < 0;
        public int HintIndex => idle + 1e-6 >= tuning.HelpAfter(level) ? Next : -1;

        public CabinStationState(CabinStationTuning tuning, DogfightDifficulty difficulty)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            CabinStationTuning.RequirePositive(tuning.HullRepair, tuning.PropulsionRepair, tuning.WeaponsRepair,
                tuning.GentleSolveSeconds, tuning.NormalHintSeconds, tuning.HardHintSeconds,
                tuning.GentleHoles, tuning.NormalHoles, tuning.HardHoles,
                tuning.GentleDials, tuning.NormalDials, tuning.HardDials);
            if (tuning.DialStops < 2 || tuning.GentleGrid < 2 || tuning.NormalGrid < 2 || tuning.HardGrid < 2)
                throw new ArgumentException("Cabin boards need at least two stops and two rows.", nameof(tuning));
            level = difficulty;
        }

        // Keep work already on the board. Help changes immediately. New boards use the new size.
        public void SetDifficulty(DogfightDifficulty difficulty)
        {
            level = difficulty;
            if (HintIndex >= 0) helped[(int)Active.Value] = true;
        }
        public bool Enter(DragonSystem system)
        {
            if (Complete || (uint)system >= helped.Length || system == Active) return false;
            int Size(int gentle, int normal, int hard) => level == DogfightDifficulty.Gentle ? gentle :
                level == DogfightDifficulty.Normal ? normal : hard;
            switch (system)
            {
                case DragonSystem.Hull:
                    Plates ??= new PlatePuzzle(Size(tuning.GentleHoles, tuning.NormalHoles, tuning.HardHoles));
                    break;
                case DragonSystem.Propulsion:
                    Flow ??= new FlowPuzzle(Size(tuning.GentleGrid, tuning.NormalGrid, tuning.HardGrid),
                        level == DogfightDifficulty.Hard || level == DogfightDifficulty.Ace);
                    break;
                case DragonSystem.Weapons:
                    Tune ??= new DialPuzzle(Size(tuning.GentleDials, tuning.NormalDials, tuning.HardDials), tuning.DialStops);
                    break;
            }
            Active = system;
            idle = 0;
            return true;
        }
        public void Leave() { if (!Complete) Active = null; }
        public void Reset()
        {
            Active = null;
            Plates = null; Flow = null; Tune = null;
            idle = 0;
            Array.Clear(helped, 0, helped.Length);
        }

        bool Accept(bool changed) { if (changed) idle = 0; return changed; }
        public bool FitPlate(int hole, int shape) => Active == DragonSystem.Hull && !Complete && Accept(Plates.Fit(hole, shape));
        public bool TurnPipe(int cell) => Active == DragonSystem.Propulsion && !Complete && Accept(Flow.Rotate(cell));
        public bool SealLeak(int cell) => Active == DragonSystem.Propulsion && !Complete && Accept(Flow.Seal(cell));
        public bool TurnDial(int dial, int direction) => Active == DragonSystem.Weapons && !Complete && Accept(Tune.Turn(dial, direction));
        public void Step(float dt)
        {
            if (!Active.HasValue || Complete || !(dt > 0) || float.IsInfinity(dt)) return;
            idle += dt;
            if (idle + 1e-6 < tuning.HelpAfter(level)) return;
            helped[(int)Active.Value] = true;
            if (level != DogfightDifficulty.Gentle) return;
            switch (Active)
            {
                case DragonSystem.Hull: Plates.Solve(); break;
                case DragonSystem.Propulsion: Flow.Solve(); break;
                case DragonSystem.Weapons: Tune.Solve(); break;
            }
        }
        public bool TryTakeRepair(out CabinRepair repair)
        {
            repair = default;
            if (!Complete) return false;
            DragonSystem system = Active.Value;
            float amount;
            switch (system)
            {
                case DragonSystem.Hull: amount = tuning.HullRepair; Plates = null; break;
                case DragonSystem.Propulsion: amount = tuning.PropulsionRepair; Flow = null; break;
                default: amount = tuning.WeaponsRepair; Tune = null; break;
            }
            repair = new CabinRepair(system, amount, helped[(int)system]);
            helped[(int)system] = false;
            Active = null;
            return true;
        }
    }

    public enum PowerBar { Engines, Weapons, Shields }

    /// <summary>PROPOSED. Feed the requested bar from the fullest other bar first so one tap
    /// on a balanced panel draws one pip from each. Only a completely focused bar boosts.</summary>
    public sealed class CabinPowerState
    {
        readonly CabinStationTuning tuning;
        readonly int[] pips = new int[3];
        public int Total { get; private set; }
        public int Engines => pips[0];
        public int Weapons => pips[1];
        public int Shields => pips[2];
        public float SpeedMultiplier => Engines == Total ? tuning.EngineSpeed : 1;
        public float FireRateMultiplier => Weapons == Total ? tuning.WeaponFireRate : 1;
        public float ShieldRegenMultiplier => Shields == Total ? tuning.ShieldRegen : 1;

        public CabinPowerState(CabinStationTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            CabinStationTuning.RequirePositive(tuning.EngineSpeed, tuning.WeaponFireRate, tuning.ShieldRegen);
            if (tuning.PowerPips < 3 || tuning.PipsPerTap < 1)
                throw new ArgumentException("Power bars need at least one pip each and a positive transfer.", nameof(tuning));
            Reset();
        }
        public void Reset()
        {
            Total = tuning.PowerPips;
            for (int i = 0; i < pips.Length; i++) pips[i] = Total / 3 + (i < Total % 3 ? 1 : 0);
        }
        public bool Tap(PowerBar bar)
        {
            int target = (int)bar;
            if ((uint)target >= pips.Length) return false;
            int a = (target + 1) % 3, b = (target + 2) % 3;
            int count = Math.Min(tuning.PipsPerTap, Total - pips[target]);
            for (int i = 0; i < count; i++) pips[pips[a] >= pips[b] ? a : b]--;
            pips[target] += count;
            return count > 0;
        }
    }

    public readonly struct HyperspaceFold
    {
        public readonly float ForwardMetres, RegroupSeconds;
        public readonly bool BreakLocks, ShedMissiles, Assisted;
        internal HyperspaceFold(float distance, float regroup, bool assisted)
        {
            ForwardMetres = distance; RegroupSeconds = regroup;
            BreakLocks = ShedMissiles = true;
            Assisted = assisted;
        }
    }

    /// <summary>PROPOSED short combat fold. Select and hold a ring to rotate its glyph toward
    /// the beam. Releasing or leaving preserves alignment. The encounter applies the fold once.</summary>
    public sealed class HyperspaceState
    {
        readonly CabinStationTuning tuning;
        DogfightDifficulty level;
        double[] turns;
        double cooldown, idle;
        int wave, folds;
        bool assisted;
        HyperspaceFold? pending;
        public int RingCount => turns.Length;
        public int Turning { get; private set; }
        public bool Active { get; private set; }
        public float Cooldown => (float)cooldown;
        public float Alignment(int ring) => (uint)ring < RingCount ? (float)turns[ring] : 0;
        bool HasWaveCharge => level < DogfightDifficulty.Hard || folds < tuning.HardFoldsPerWave;
        public bool CanStart => !Active && !pending.HasValue && cooldown == 0 && HasWaveCharge;
        public int HintRing => Active && idle + 1e-6 >= tuning.HelpAfter(level) ? Array.FindIndex(turns, t => t < 1) : -1;

        public HyperspaceState(CabinStationTuning tuning, DogfightDifficulty difficulty)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            CabinStationTuning.RequirePositive(tuning.GentleSolveSeconds, tuning.NormalHintSeconds, tuning.HardHintSeconds,
                tuning.RingCount, tuning.RingSeconds, tuning.FoldMinMetres, tuning.FoldMaxMetres, tuning.FoldCooldown,
                tuning.RegroupSeconds, tuning.HardFoldsPerWave);
            if (tuning.FoldMinMetres > tuning.FoldMaxMetres)
                throw new ArgumentException("Empty fold distance range.", nameof(tuning));
            level = difficulty;
            Reset();
        }
        public void SetDifficulty(DogfightDifficulty difficulty)
        {
            level = difficulty;
            if (Active && !HasWaveCharge) Leave();
            if (HintRing >= 0) assisted = true;
        }
        public void Reset()
        {
            turns = new double[tuning.RingCount];
            Active = assisted = false;
            Turning = -1; pending = null;
            cooldown = idle = 0;
            wave = folds = 0;
        }
        public void BeginWave(int number)
        {
            if (number <= wave) return;
            wave = number;
            folds = 0;
        }
        public bool Start()
        {
            if (!CanStart) return false;
            Active = true;
            idle = 0;
            return true;
        }
        public void Leave() { Active = false; Turning = -1; }
        public bool SelectRing(int ring)
        {
            if (!Active || (uint)ring >= RingCount || turns[ring] >= 1) return false;
            Turning = ring;
            return true;
        }
        public void Release() { Turning = -1; }
        public void Hit()
        {
            if (!Active || (int)level < (int)tuning.KnockbackFrom) return;
            int ring = Array.FindLastIndex(turns, t => t >= 1);
            if (ring >= 0) turns[ring] = 0;
            else if (Turning >= 0) turns[Turning] = 0;
        }
        public void Step(float dt)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return;
            cooldown = Math.Max(0, cooldown - dt);
            if (cooldown < 1e-6) cooldown = 0;
            if (!Active) return;
            double overshoot;
            if (Turning >= 0)
            {
                idle = 0;
                double seconds = tuning.RingSeconds;
                overshoot = dt - (1 - turns[Turning]) * seconds;
                turns[Turning] = Math.Min(1, turns[Turning] + dt / seconds);
                if (overshoot < -1e-6) return;
                turns[Turning] = 1;
                Release();
                if (Array.Exists(turns, t => t < 1)) return;
            }
            else
            {
                idle += dt;
                overshoot = idle - tuning.HelpAfter(level);
                if (overshoot < -1e-6) return;
                assisted = true;
                if (level != DogfightDifficulty.Gentle) return;
                Array.Fill(turns, 1d);
            }
            pending = new HyperspaceFold((tuning.FoldMinMetres + tuning.FoldMaxMetres) / 2,
                tuning.RegroupSeconds, assisted);
            folds++;
            cooldown = Math.Max(0, tuning.FoldCooldown - Math.Max(0, overshoot));
            Leave();
        }
        public bool TryTakeFold(out HyperspaceFold fold)
        {
            fold = pending.GetValueOrDefault();
            if (!pending.HasValue) return false;
            pending = null;
            assisted = false;
            Array.Clear(turns, 0, turns.Length);
            return true;
        }
    }
}
