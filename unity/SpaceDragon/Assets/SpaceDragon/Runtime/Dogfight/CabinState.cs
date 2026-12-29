using System;

namespace SpaceDragon.Dogfight
{
    public enum CabinResult { None, Click, Wrong, Hull, Engine, Weapon, Power, Jump }

    // One instance per encounter. Only a completed action emits a reward.
    // Navigation, cancelled placements and incoming hits never consume a repair.
    public sealed class CabinState
    {
        public int Station { get; private set; }
        public int Cursor { get; private set; }
        public bool Complete { get; private set; }
        public int Held { get; private set; }
        public int Power { get; private set; } // 0 balanced, 1 engine, 2 weapon, 3 shield
        public float Cooldown => (float)cooldown;
        public float Disruption => (float)Math.Max(0, hitGuard - 2.5);
        public bool Aligned => rings[0] == 0 && rings[1] == 0 && rings[2] == 0;

        readonly bool[] placed = new bool[3];
        readonly int[] pipes = new int[16], queue = new int[16];
        readonly bool[] lit = new bool[16];
        readonly int[] dials = new int[3], targets = new int[3], rings = new int[3];
        int slotOffset, lastRing;
        bool alternateFlow;
        double cooldown, hitGuard;

        public CabinState() => Reset();

        public void Reset()
        {
            Station = Cursor = Power = 0;
            Complete = alternateFlow = false;
            Held = -1;
            cooldown = 0;
            slotOffset = 2;
            Array.Clear(placed, 0, placed.Length);
            SetFlow();
            dials[0] = 0; dials[1] = 2; dials[2] = 6;
            SetTargets();
            SetRings();
        }

        // Cells 0..2 are loose tiles, 3..5 are sockets. The outline identifies
        // the matching pair so placing one tile fills both cells.
        public int Shape(int cell) => cell < 3 ? cell : (cell + slotOffset) % 3;
        public bool Placed(int cell) => placed[Shape(cell)];
        public int Pipe(int cell) => pipes[cell];
        public bool Lit(int cell) => lit[cell];
        public int Dial(int i) => dials[i];
        public int Target(int i) => targets[i];
        public int Ring(int i) => rings[i];
        public int Pips(int i) => Power == 0 ? 2 : Power == i + 1 ? 4 : 1;

        public void Select(int station)
        {
            if (station == Station || station < 0 || station > 6) return;
            if (Complete)
            {
                // Keep the solved display in place until the player leaves.
                if (Station == 1)
                {
                    Array.Clear(placed, 0, placed.Length);
                    slotOffset = 3 - slotOffset;
                }
                else if (Station == 2) SetFlow();
                else if (Station == 3) SetTargets();
                Complete = false;
            }
            Held = -1;
            Station = station;
            Cursor = 0;
            if (Station == 1) ChooseLoosePlate();
            if (Station == 5 && Aligned) Cursor = 3;
        }

        int Cells => Station == 1 ? 6 : Station == 2 ? 16 : Station == 5 ? 4 : Station == 0 || Station == 6 ? 0 : 3;

        public void Move(int dx, int dy)
        {
            if (Cells == 0 || Complete) return;
            if (Station <= 2)
            {
                int w = Station == 1 ? 3 : 4, h = Cells / w;
                int x = (Cursor % w + Math.Sign(dx) + w) % w;
                int y = (Cursor / w + Math.Sign(dy) + h) % h;
                Cursor = y * w + x;
            }
            else Cursor = (Cursor + Math.Sign(dx != 0 ? dx : dy) + Cells) % Cells;
        }

        public CabinResult Activate(int cell, int direction = 1)
        {
            if (cell < 0 || cell >= Cells || Complete || direction == 0) return CabinResult.None;
            Cursor = cell;
            int turn = Math.Sign(direction);
            switch (Station)
            {
                case 1:
                    return Plate(cell);
                case 2:
                    RotatePipe(cell, turn);
                    Flow();
                    Complete = lit[15] && (pipes[15] & 2) != 0;
                    return Complete ? CabinResult.Engine : CabinResult.Click;
                case 3:
                    dials[cell] = (dials[cell] + turn + 8) % 8;
                    if (dials[cell] != targets[cell]) return CabinResult.Click;
                    for (int i = 0; i < 3; i++)
                        if (dials[i] != targets[i]) { Cursor = i; return CabinResult.Click; }
                    Complete = true;
                    return CabinResult.Weapon;
                case 4:
                    Power = Power == cell + 1 ? 0 : cell + 1;
                    return CabinResult.Power;
                case 5:
                    if (cooldown > 0) return CabinResult.None;
                    if (cell == 3)
                    {
                        if (!Aligned)
                        {
                            FocusRing();
                            return CabinResult.Wrong;
                        }
                        cooldown = 60;
                        SetRings();
                        Cursor = 0;
                        return CabinResult.Jump;
                    }
                    lastRing = cell;
                    rings[cell] = (rings[cell] + turn + 8) % 8;
                    if (rings[cell] == 0) FocusRing();
                    return CabinResult.Click;
                default: return CabinResult.None;
            }
        }

        CabinResult Plate(int cell)
        {
            if (Placed(cell)) return CabinResult.None;
            if (cell < 3)
            {
                Held = Held == cell ? -1 : cell;
                if (Held >= 0) Cursor += 3;
                return CabinResult.Click;
            }
            if (Held < 0) return CabinResult.Wrong;
            Cursor = Held;
            Held = -1;
            if (Shape(cell) != Cursor) return CabinResult.Wrong;
            placed[Cursor] = true;
            Complete = placed[0] && placed[1] && placed[2];
            if (!Complete) ChooseLoosePlate();
            return Complete ? CabinResult.Hull : CabinResult.Click;
        }

        void ChooseLoosePlate()
        {
            Cursor = 0;
            while (Cursor < 2 && placed[Cursor]) Cursor++;
        }

        // North, east, south and west use bits 1, 2, 4 and 8 respectively.
        // The route from the west of 0 to the east of 15 always has a solution.
        static readonly int[] Connected =
        {
            10, 12,  6, 12,
             5,  3, 12,  5,
             3, 12,  5,  9,
             6,  9,  3, 10
        };

        void SetFlow()
        {
            Array.Copy(Connected, pipes, pipes.Length);
            RotatePipe(alternateFlow ? 0 : 1, -1);
            RotatePipe(alternateFlow ? 6 : 5, -1);
            RotatePipe(10, -1);
            RotatePipe(alternateFlow ? 15 : 14, -1);
            alternateFlow = !alternateFlow;
            Flow();
        }

        void RotatePipe(int cell, int turn)
        {
            int p = pipes[cell];
            pipes[cell] = turn > 0 ? ((p << 1) & 15) | (p >> 3) : (p >> 1) | ((p & 1) << 3);
        }

        void Flow()
        {
            Array.Clear(lit, 0, lit.Length);
            if ((pipes[0] & 8) == 0) return;
            lit[0] = true;
            queue[0] = 0;
            int count = 1;
            for (int i = 0; i < count; i++)
            {
                int cell = queue[i], p = pipes[cell];
                if (cell >= 4 && (p & 1) != 0) Connect(cell - 4, 4, ref count);
                if (cell % 4 < 3 && (p & 2) != 0) Connect(cell + 1, 8, ref count);
                if (cell < 12 && (p & 4) != 0) Connect(cell + 4, 1, ref count);
                if (cell % 4 > 0 && (p & 8) != 0) Connect(cell - 1, 2, ref count);
            }
        }

        void Connect(int cell, int port, ref int count)
        {
            if (lit[cell] || (pipes[cell] & port) == 0) return;
            lit[cell] = true;
            queue[count++] = cell;
        }

        void SetTargets()
        {
            targets[0] = (dials[0] + 2) % 8;
            targets[1] = (dials[1] + 3) % 8;
            targets[2] = (dials[2] + 1) % 8;
        }

        void SetRings()
        {
            rings[0] = 6; rings[1] = 5; rings[2] = 7;
            lastRing = -1;
            hitGuard = 0;
        }

        void FocusRing()
        {
            Cursor = 0;
            while (Cursor < 3 && rings[Cursor] == 0) Cursor++;
        }

        public void Tick(float dt)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return;
            cooldown = cooldown - dt > .00001 ? cooldown - dt : 0;
            hitGuard = hitGuard - dt > .00001 ? hitGuard - dt : 0;
        }

        public bool Hit()
        {
            if (Station != 5 || lastRing < 0 || hitGuard > 0 || Aligned) return false;
            // Knock the active ring a single step away from the beam, even
            // when turned backwards. Once aligned, the launch stays armed.
            int value = rings[lastRing];
            rings[lastRing] = value > 0 && value < 4 ? value + 1 : (value + 7) % 8;
            Cursor = lastRing;
            hitGuard = 3;
            return true;
        }
    }
}
