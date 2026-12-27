using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpaceDragon.Dogfight
{
    /// <summary>Offline evidence comes from resolved game events, never the keys the pilot requested.</summary>
    internal sealed class FlightFilmProgress
    {
        readonly Action<string> mark;
        readonly HashSet<string> seen = new HashSet<string>();
        bool awaitingReset;
        int restartFrame;

        internal FlightFilmProgress(Action<string> mark) { this.mark = mark; }

        internal void Once(string eventName)
        {
            if (seen.Add(eventName)) mark(eventName);
        }

        internal void Observe(WaveState waves, int shots, int hits, int rolls, bool dead)
        {
            if (shots > 0) Once("first-shot");
            if (hits > 0) Once("first-hit");
            if (rolls > 0) Once("first-roll");
            if (waves.Index == 1) Once("wave-two");
            if (waves.Index > 1 && waves.Index == waves.Count - 1) Once("final-wave");
            if (dead) Once("loss");
            if (!dead && waves.Won)
            {
                Once("victory");
                awaitingReset = true;
            }
        }

        internal void Restarted(WaveState waves, int frame)
        {
            if (!awaitingReset || waves.Won || waves.Index != 0) return;
            awaitingReset = false;
            restartFrame = frame;
            Once("restart");
        }

        // Prefer a cut back to fresh combat after a victory. If a later wave
        // runs long, finish in flight only if a complete loop was already seen.
        internal bool CanFinish(int frame) => frame >= 120 * 60 &&
            frame - restartFrame >= 120 && (frame - restartFrame == 120 || frame >= 170 * 60) &&
            seen.Contains("first-shot") && seen.Contains("first-hit") && seen.Contains("first-roll") &&
            seen.Contains("wave-two") && seen.Contains("final-wave") && seen.Contains("restart") &&
            seen.Contains("recorded-loops") && seen.Contains("recorded-roll") && seen.Contains("recorded-brake");
    }

    /// <summary>One captured frame of player input for the before-and-after build clip.</summary>
    public struct PathFrame : IEquatable<PathFrame>
    {
        /// <summary>-1 left, 0 none, 1 right (arrow keys).</summary>
        public sbyte Turn;
        /// <summary>-1 down, 0 none, 1 up (arrow keys).</summary>
        public sbyte Pitch;
        /// <summary>A single-frame press: -1 roll left (Q), 1 roll right (E).</summary>
        public sbyte Roll;
        public bool Boost, Brake, Fire;
        /// <summary>Single-frame presses: breath (Space), missile (Enter), wingman (T).</summary>
        public bool Breath, Missile, Wingman;
        /// <summary>Aim pointer in viewport units, -1..1 on each axis, stored in thousandths.</summary>
        public short AimX, AimY;

        public bool Equals(PathFrame o) => Turn == o.Turn && Pitch == o.Pitch && Roll == o.Roll && Boost == o.Boost &&
            Brake == o.Brake && Fire == o.Fire && Breath == o.Breath && Missile == o.Missile && Wingman == o.Wingman &&
            AimX == o.AimX && AimY == o.AimY;
        public override bool Equals(object obj) => obj is PathFrame f && Equals(f);
        public override int GetHashCode() => (Turn, Pitch, Roll, Boost, Brake, Fire, Breath, Missile, Wingman, AimX, AimY).GetHashCode();
        public bool Idle => Equals(default(PathFrame));
    }

    /// <summary>
    /// A fixed flight played back one frame at a time for the before-and-after clip. The
    /// same path, at the same fixed 30 fps step, goes into the old and the new build, so the
    /// two halves of the clip differ only by what changed in the game. Plain C#: no engine
    /// types, so the rules run outside Unity.
    /// </summary>
    public sealed class FlightPath
    {
        public const int FramesPerSecond = 30;
        public const string Header = "# space-dragon flight path v1: turn,pitch,roll,boost,brake,fire,breath,missile,wingman,aimx,aimy";
        readonly PathFrame[] frames;

        public FlightPath(IReadOnlyList<PathFrame> source)
        {
            if (source == null || source.Count == 0) throw new ArgumentException("A path needs at least one frame");
            frames = new PathFrame[source.Count];
            for (int i = 0; i < frames.Length; i++) frames[i] = source[i];
        }

        public int Length => frames.Length;
        public double Seconds => frames.Length / (double)FramesPerSecond;

        /// <summary>Frame by index. Past the end the dragon lets go of everything.</summary>
        public PathFrame At(int frame) => frame >= 0 && frame < frames.Length ? frames[frame] : default;

        /// <summary>
        /// The 30-second clip flight. The first half second holds nothing, because the
        /// encounter arms combat only after every button is released. It then shows a bank
        /// each way, both rolls, a boosted climb, braking, a hard turn, an S-curve, the
        /// breath, a missile and the wingman, with the weapons firing in between.
        /// </summary>
        public static FlightPath Choreography(int seconds = 30)
        {
            if (seconds < 1) throw new ArgumentOutOfRangeException(nameof(seconds));
            var list = new PathFrame[seconds * FramesPerSecond];
            for (int i = 0; i < list.Length; i++)
            {
                double t = i / (double)FramesPerSecond;
                var f = new PathFrame();
                // Phase repeats every 30 s so a longer clip loops the same moves.
                double s = t % 30;
                if (t >= .5)
                {
                    if (s < 3) f.Fire = true;
                    else if (s < 6) { f.Turn = 1; f.Fire = true; }
                    else if (s < 7) { if (Pulse(s, 6)) f.Roll = 1; }
                    else if (s < 10) { f.Pitch = 1; f.Boost = true; }
                    else if (s < 12) { f.Brake = true; f.Fire = true; }
                    else if (s < 15) { f.Turn = -1; f.Pitch = -1; f.Fire = true; }
                    else if (s < 16) { if (Pulse(s, 15)) f.Roll = -1; }
                    else if (s < 19) { f.Boost = true; f.Fire = true; }
                    else if (s < 20) { if (Pulse(s, 19)) f.Breath = true; }
                    else if (s < 23) { f.Turn = 1; f.Brake = true; }
                    else if (s < 24) { if (Pulse(s, 23)) f.Missile = true; f.Fire = true; }
                    else if (s < 27) { f.Turn = (sbyte)(((int)(s - 24)) % 2 == 0 ? -1 : 1); f.Fire = true; }
                    else { if (Pulse(s, 27)) f.Wingman = true; else f.Boost = true; }
                    // A slow figure of eight keeps the aim cross alive without chasing anything.
                    f.AimX = Thousandths(.25 * Math.Sin(2 * Math.PI * t / 10));
                    f.AimY = Thousandths(.12 * Math.Sin(2 * Math.PI * t / 7));
                }
                list[i] = f;
            }
            return new FlightPath(list);
        }

        // True on the first frame at or after the given second.
        static bool Pulse(double s, double at) => s >= at && s < at + 1.0 / FramesPerSecond - 1e-9;
        static short Thousandths(double v) => (short)Math.Round(Math.Max(-1, Math.Min(1, v)) * 1000);

        public string Serialize()
        {
            var text = new StringBuilder(frames.Length * 24);
            text.Append(Header).Append('\n');
            foreach (var f in frames)
            {
                text.Append(f.Turn).Append(',').Append(f.Pitch).Append(',').Append(f.Roll).Append(',')
                    .Append(B(f.Boost)).Append(',').Append(B(f.Brake)).Append(',').Append(B(f.Fire)).Append(',')
                    .Append(B(f.Breath)).Append(',').Append(B(f.Missile)).Append(',').Append(B(f.Wingman)).Append(',')
                    .Append(f.AimX.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(f.AimY.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }
            return text.ToString();
        }

        static char B(bool v) => v ? '1' : '0';

        public static FlightPath Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var list = new List<PathFrame>();
            int line = 0;
            foreach (var raw in text.Split('\n'))
            {
                line++;
                var row = raw.Trim();
                if (row.Length == 0 || row[0] == '#') continue;
                var cells = row.Split(',');
                if (cells.Length != 11) throw new FormatException("Line " + line + ": expected 11 values");
                list.Add(new PathFrame
                {
                    Turn = Axis(cells[0], line), Pitch = Axis(cells[1], line), Roll = Axis(cells[2], line),
                    Boost = Flag(cells[3], line), Brake = Flag(cells[4], line), Fire = Flag(cells[5], line),
                    Breath = Flag(cells[6], line), Missile = Flag(cells[7], line), Wingman = Flag(cells[8], line),
                    AimX = Aim(cells[9], line), AimY = Aim(cells[10], line),
                });
            }
            return new FlightPath(list);
        }

        static sbyte Axis(string s, int line)
        {
            if (s == "-1") return -1;
            if (s == "0") return 0;
            if (s == "1") return 1;
            throw new FormatException("Line " + line + ": axis must be -1, 0 or 1");
        }

        static bool Flag(string s, int line)
        {
            if (s == "0") return false;
            if (s == "1") return true;
            throw new FormatException("Line " + line + ": flag must be 0 or 1");
        }

        static short Aim(string s, int line)
        {
            if (!int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int v) || v < -1000 || v > 1000)
                throw new FormatException("Line " + line + ": aim must be -1000..1000");
            return (short)v;
        }

        /// <summary>A short name for this exact path, so a clip says which flight it shows.</summary>
        public string Fingerprint()
        {
            // FNV-1a over the serialized form: stable across runtimes, unlike string.GetHashCode.
            uint hash = 2166136261;
            foreach (char c in Serialize()) { hash ^= c; hash *= 16777619; }
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }
    }
}
