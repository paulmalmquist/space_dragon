using System;

namespace SpaceDragon.Dogfight
{
    public enum ShieldArc { Front, Rear, Left, Right }
    public enum ShieldFocus { Balanced, Front, Rear }
    public enum MariaStationRole { Absent, Leader, Sidekick }

    /// <summary>PROPOSED DF-28 balance, serialized with the other encounter settings.</summary>
    [Serializable]
    public sealed class MariaShieldTuning
    {
        public float ArcCapacity = 100, FocusTransfer = 50, RegenPerSecond = 8, RegenDelay = 3;
        public float AugmentMultiplier = 2, AugmentSeconds = 6, AugmentCooldown = 30, HatchRadius = 40;
        public int BoltsPerReflection = 4, MendPoints = 5;
        public float MendSeconds = 3;
    }

    /// <summary>The caller applies only overflow to the hull, or returns a reflected bolt to its shooter.</summary>
    public readonly struct ShieldHit
    {
        public readonly float Absorbed, HullDamage;
        public readonly bool Reflected;

        internal ShieldHit(float absorbed, float hullDamage, bool reflected = false)
        { Absorbed = absorbed; HullDamage = hullDamage; Reflected = reflected; }
    }

    /// <summary>Encounter-local. The shield works without Maria. Only her cabin station can augment or mend.
    /// PROPOSED details include independent regen delays, regular reflection cadence and a full arc on mend.</summary>
    public sealed class MariaShieldState
    {
        readonly MariaShieldTuning tuning;
        // Store unaugmented charge so that turning the multiplier on and off preserves the fill fraction.
        readonly double[] charge = new double[4], delay = new double[4];
        double augment, cooldown, mendElapsed;
        int bolts, traced;
        bool aboard = true, atStation;
        MariaStationRole role;

        public ShieldFocus Focus { get; private set; }
        public bool Augmented => augment > 0;
        public float AugmentRemaining => (float)augment;
        public float CooldownRemaining => (float)cooldown;
        public bool SuitCharged { get; private set; } = true;
        public ShieldArc? Mending { get; private set; }
        public int NextMendPoint => Mending.HasValue && traced < tuning.MendPoints ? traced : -1;
        public float MendProgress => Mending.HasValue
            ? (float)Math.Min(mendElapsed / tuning.MendSeconds, (double)traced / tuning.MendPoints) : 0;
        float Multiplier => Augmented ? tuning.AugmentMultiplier : 1;

        public MariaShieldState(MariaShieldTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            if (!Positive(tuning.ArcCapacity) || !Nonnegative(tuning.FocusTransfer) ||
                tuning.FocusTransfer >= tuning.ArcCapacity || !Nonnegative(tuning.RegenPerSecond) ||
                !Nonnegative(tuning.RegenDelay) || !Positive(tuning.AugmentSeconds) ||
                !Nonnegative(tuning.AugmentCooldown) || !Positive(tuning.AugmentMultiplier) ||
                tuning.AugmentMultiplier < 1 || !Nonnegative(tuning.HatchRadius) ||
                tuning.BoltsPerReflection < 1 || tuning.MendPoints < 1 || !Positive(tuning.MendSeconds))
                throw new ArgumentException("Invalid shield settings.", nameof(tuning));
            for (int i = 0; i < charge.Length; i++) charge[i] = tuning.ArcCapacity;
        }

        static bool Nonnegative(float value) => value >= 0 && !float.IsInfinity(value);
        static bool Positive(float value) => value > 0 && !float.IsInfinity(value);

        /// <summary>Local direction from the dragon towards the shooter. Forward is +Z.</summary>
        public static ShieldArc ArcFor(float localX, float localZ) =>
            Math.Abs(localZ) >= Math.Abs(localX) ? (localZ >= 0 ? ShieldArc.Front : ShieldArc.Rear) :
            localX >= 0 ? ShieldArc.Right : ShieldArc.Left;

        float BaseCapacity(ShieldArc arc)
        {
            if (Focus == ShieldFocus.Balanced || arc == ShieldArc.Left || arc == ShieldArc.Right)
                return tuning.ArcCapacity;
            bool focused = (Focus == ShieldFocus.Front) == (arc == ShieldArc.Front);
            return tuning.ArcCapacity + (focused ? tuning.FocusTransfer : -tuning.FocusTransfer);
        }

        public float Points(ShieldArc arc) => (float)(charge[(int)arc] * Multiplier);
        public float Capacity(ShieldArc arc) => BaseCapacity(arc) * Multiplier;

        /// <summary>Chase/cockpit command. Only move surplus charge from the shrinking arc.</summary>
        public void SetFocus(ShieldFocus focus)
        {
            if ((uint)focus > (uint)ShieldFocus.Rear) throw new ArgumentOutOfRangeException(nameof(focus));
            Focus = focus;
            double total = charge[(int)ShieldArc.Front] + charge[(int)ShieldArc.Rear];
            double front = Math.Min(BaseCapacity(ShieldArc.Front), charge[(int)ShieldArc.Front]);
            double rear = Math.Min(BaseCapacity(ShieldArc.Rear), total - front);
            charge[(int)ShieldArc.Front] = total - rear;
            charge[(int)ShieldArc.Rear] = rear;
            CancelIfFull();
        }

        public ShieldHit Hit(ShieldArc arc, float damage, bool bolt = false)
        {
            if (!Positive(damage)) return default;
            int i = (int)arc;
            if (Augmented && bolt && charge[i] > 0 && ++bolts == tuning.BoltsPerReflection)
            {
                bolts = 0;
                return new ShieldHit(0, 0, true);
            }
            delay[i] = tuning.RegenDelay;
            double absorbed = Math.Min(charge[i] * Multiplier, damage);
            charge[i] = Math.Max(0, charge[i] - absorbed / Multiplier);
            return new ShieldHit((float)absorbed, (float)(damage - absorbed));
        }

        public void SetMaria(MariaStationRole role, bool atStation)
        {
            if (this.role != role || !atStation) Mending = null;
            this.role = role;
            this.atStation = aboard && role != MariaStationRole.Absent && atStation;
        }

        /// <summary>SU-04. Only an actual return can restore the suit, and it cannot reset cooldown.</summary>
        public void SetMariaAboard(bool aboard)
        {
            if (this.aboard == aboard) return;
            this.aboard = aboard;
            if (aboard) SuitCharged = true;
            else SetMaria(role, false);
        }

        public bool TryAugment(bool sidekickButton = false)
        {
            if (!atStation || !SuitCharged || cooldown > 0 || Augmented ||
                role != (sidekickButton ? MariaStationRole.Sidekick : MariaStationRole.Leader)) return false;
            SuitCharged = false;
            augment = tuning.AugmentSeconds;
            cooldown = tuning.AugmentCooldown;
            bolts = 0;
            return true;
        }

        public bool CoversFlyer(float distanceToHatch) =>
            Augmented && distanceToHatch >= 0 && distanceToHatch <= tuning.HatchRadius;

        public bool TryBeginMend(ShieldArc arc)
        {
            if (!atStation || role != MariaStationRole.Leader || Mending.HasValue || Points(arc) > 0)
                return false;
            BeginMend(arc);
            return true;
        }

        void BeginMend(ShieldArc arc)
        {
            Mending = arc;
            traced = 0;
            mendElapsed = 0;
        }

        /// <summary>Trace the lit points in order. A miss leaves all previous points intact.</summary>
        public bool TraceMendPoint(int point)
        {
            if (role != MariaStationRole.Leader || point < 0 || point != NextMendPoint) return false;
            ++traced;
            FinishIfReady();
            return true;
        }

        void FinishIfReady()
        {
            if (traced < tuning.MendPoints || mendElapsed < tuning.MendSeconds) return;
            var arc = Mending.Value;
            charge[(int)arc] = BaseCapacity(arc);
            Mending = null;
        }

        // Don't bank an unfinished repair against a future hit if power routing or regen fixed the breach.
        void CancelIfFull()
        {
            if (Mending.HasValue && charge[(int)Mending.Value] >= BaseCapacity(Mending.Value)) Mending = null;
        }

        static double Countdown(double timer, double dt) => timer - dt < 1e-6 ? 0 : timer - dt;

        /// <summary>Simulation time only. The optional power-panel multiplier affects regeneration, never the delay.</summary>
        public void Step(float dt, float regenerationMultiplier = 1f)
        {
            if (!Positive(dt) || !Nonnegative(regenerationMultiplier)) return;
            double remaining = dt;
            while (remaining > 0)
            {
                bool automatic = atStation && role == MariaStationRole.Sidekick;
                if (automatic && !Mending.HasValue)
                    for (int i = 0; i < charge.Length; i++)
                        if (charge[i] == 0) { BeginMend((ShieldArc)i); break; }

                // Split at automatic completions so a long step can start the next broken arc.
                double span = automatic && Mending.HasValue
                    ? Math.Min(remaining, tuning.MendSeconds - mendElapsed) : remaining;
                double boosted = Math.Min(augment, span);
                for (int i = 0; i < charge.Length; i++)
                {
                    // Augment bypasses the hit delay. A hit near expiry can still delay normal regeneration.
                    double normal = Math.Max(0, span - Math.Max(boosted, delay[i]));
                    double gain = (boosted / tuning.AugmentMultiplier + normal) * tuning.RegenPerSecond * regenerationMultiplier;
                    charge[i] = Math.Min(BaseCapacity((ShieldArc)i), charge[i] + gain);
                    delay[i] = Countdown(delay[i], span);
                }
                augment = Countdown(augment, span);
                cooldown = Countdown(cooldown, span);
                CancelIfFull();
                if (Mending.HasValue)
                {
                    mendElapsed = tuning.MendSeconds - Countdown(tuning.MendSeconds - mendElapsed, span);
                    if (automatic) traced = (int)(tuning.MendPoints * mendElapsed / tuning.MendSeconds);
                    FinishIfReady();
                }
                remaining -= span;
            }
        }
    }
}
