using System;

namespace SpaceDragon.Traversal
{
    // Invented habits, never profiles of real people. Only writes ordinary controller input.
    internal sealed class Mind
    {
        enum Style { Three, Five, Masher, Adult, Sneaker, Runner, Idle, Sharing }
        enum Button { None, Action, Jump, Dad, Power }
        const double Dt = TraversalTuning.Step;
        readonly Style style;
        readonly bool yard, removePiece;
        readonly double goalX, goalZ;
        uint seed;
        bool released = true;
        double x, z, rethink, pressAt, dodgeFrom, dodgeUntil, dodgeX, dodgeZ;
        int turn;

        public Mind(int profile, int seed, bool yard, bool removePiece)
        {
            style = (Style)profile;
            this.seed = unchecked((uint)seed);
            this.yard = yard;
            this.removePiece = removePiece;
            goalX = yard ? 27.4 : 0;
            goalZ = yard ? 17.4 : 10;
        }

        // Same 32-bit stream and draw order as players.mts for the young, masher and runner.
        double Roll()
        {
            unchecked
            {
                uint t = seed += 0x6d2b79f5u;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        static double Range(HeroState h, double tx, double tz)
        {
            double dx = tx - h.x, dz = tz - h.z;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        void Face(HeroState h, double tx, double tz, double error = 0)
        {
            double dx = tx - h.x, dz = tz - h.z;
            double length = Range(h, tx, tz);
            if (length == 0) length = 1;
            double c = Math.Cos(error), s = Math.Sin(error);
            x = (dx * c - dz * s) / length;
            z = (dx * s + dz * c) / length;
        }

        void Loose(HeroState h, double t, double tx, double tz, double wobble)
        {
            if (t < rethink) return;
            rethink = t + .35 + Roll() * .5;
            Face(h, tx, tz, (Roll() - .5) * wobble);
        }

        Button Wander(HeroState h, double t, double tx, double tz)
        {
            if (t >= rethink)
            {
                rethink = t + .6 + Roll() * 1.6;
                if (Roll() < .3) x = z = 0;
                else if (Roll() < .4) Face(h, tx, tz);
                else
                {
                    double angle = Roll() * 2 * Math.PI;
                    x = Math.Sin(angle);
                    z = Math.Cos(angle);
                }
            }
            if (Roll() >= Dt) return Button.None;
            switch ((int)(Roll() * 5))
            {
                case 1: return Button.Jump;
                case 2: return Button.Dad;
                case 4: return Button.Power;
                default: return Button.Action;
            }
        }

        // No prediction or exact frame counter. Follow the west lane, round the crate,
        // stop in its shadow, then pass behind the sweeping light. A stumble can interrupt.
        void Sneak(ArenaLayout layout, ArenaState s, double t)
        {
            if (t < rethink) return;
            rethink = t + .20 + .10 * Roll();
            double error = (Roll() - .5) * .15;
            var h = s.hero;
            if (h.z < 0) turn = 0;
            if (!removePiece)
            {
                var cover = layout.hides[1];
                if (turn == 0 && h.z > 10.1) turn++;
                if (turn == 0) { Face(h, 14.22, 11.3, error); return; }
                if (turn == 1)
                {
                    if (Range(h, cover.x, cover.z) < .91)
                    {
                        turn++;
                        x = z = 0;
                        rethink += .35;
                    }
                    else Face(h, cover.x, cover.z, error);
                    return;
                }
                if (h.z < 16.5) { Face(h, 15, 17.4, error); return; }
            }
            Face(h, goalX, goalZ, error);
        }

        // Look again a few times a second. A red lane takes an extra beat to react to.
        Button Careful(ArenaLayout layout, ArenaState s, double t, RobotState near,
                       double gap, RobotState windup, bool open)
        {
            if (t < rethink) return Button.None;
            rethink = t + .20 + .11 * Roll();
            var h = s.hero;
            x = z = 0;
            if (windup != null)
            {
                if (t > dodgeUntil)
                {
                    dodgeFrom = t + .45;
                    dodgeUntil = t + 1.1;
                    Face(h, windup.x, windup.z);
                    double side = Roll() < .5 ? 1 : -1;
                    dodgeX = -z * side;
                    dodgeZ = x * side;
                    x = z = 0;
                }
                if (t >= dodgeFrom) { x = dodgeX; z = dodgeZ; }
            }
            else if (near == null) Face(h, goalX, goalZ);
            else if (gap > 5 || (gap < 3 && !ArenaSimulation.IsVulnerable(near)))
            {
                Face(h, near.x, near.z);
                if (gap < 3) { x = -x; z = -z; }
            }

            if (t < pressAt || near == null || style == Style.Sharing) return Button.None;
            bool canAsk = style == Style.Adult && ArenaSimulation.SidekickFor(layout, s) != SidekickAsk.None;
            if (open || (gap < 7.5 && s.snareCooldown <= 0))
            {
                pressAt = t + .45 + Roll() * .25;
                return Button.Action;
            }
            if (!canAsk) return Button.None;
            pressAt = t + .60;
            return Button.Dad;
        }

        public ArenaInput Next(ArenaLayout layout, ArenaState s, double seconds)
        {
            if (style == Style.Idle) return default;
            var h = s.hero;
            RobotState near = null, windup = null;
            double gap = double.PositiveInfinity;
            bool open = false;
            for (int i = 0; i < s.robots.Length; ++i)
            {
                var r = s.robots[i];
                if (!r.InPlay || layout.robots[i].trial != s.trial) continue;
                double d = Range(h, r.x, r.z);
                if (d < gap) { near = r; gap = d; }
                if (windup == null && d < 9 && r.mode == RobotMode.Windup) windup = r;
                if (d < 8 && ArenaSimulation.IsVulnerable(r)) open = true;
            }

            double tx = near?.x ?? goalX, tz = near?.z ?? goalZ;
            Button button = Button.None;
            switch (style)
            {
                case Style.Three:
                    button = Wander(h, seconds, tx, tz);
                    break;
                case Style.Five:
                    Loose(h, seconds, tx, tz, .7);
                    if (gap < 8 && Roll() < Dt * 2) button = Button.Action;
                    else if (Roll() < Dt * .25) button = Button.Dad;
                    else if (Roll() < Dt * .2) button = Button.Jump;
                    break;
                case Style.Masher:
                    Loose(h, seconds, tx, tz, .9);
                    if (seconds >= pressAt)
                    {
                        pressAt = seconds + .25 + Roll() * .17;
                        button = Button.Action;
                    }
                    break;
                case Style.Runner:
                    Loose(h, seconds, goalX, goalZ, .9);
                    break;
                case Style.Sneaker:
                case Style.Adult:
                case Style.Sharing:
                    if (yard) Sneak(layout, s, seconds);
                    else button = Careful(layout, s, seconds, near, gap, windup, open);
                    if (style == Style.Sharing && Roll() < Dt) button = Button.Dad;
                    break;
            }
            // One clear release between presses, including a suppressed Dad call.
            if (!released) button = Button.None;
            released = button == Button.None;
            double speed = style == Style.Three ? .8 : 1;
            return new ArenaInput
            {
                moveX = speed * x, moveZ = speed * z,
                action = button == Button.Action, jump = button == Button.Jump,
                power = button == Button.Power, sidekick = button == Button.Dad && (yard || !removePiece)
            };
        }
    }
}
