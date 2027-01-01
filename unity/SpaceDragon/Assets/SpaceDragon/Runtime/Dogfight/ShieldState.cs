using System;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public enum ShieldArc { Front, Back, Left, Right }
    public enum MariaRole { Leader, Sidekick, Absent }

    // Encounter-only shield charge. Health is stored in ordinary points so
    // switching Augment on or off cannot refill a wounded or broken arc.
    public sealed class ShieldState
    {
        const double StepSeconds = .6;
        const int TraceLength = 5;
        readonly double[] health = new double[4], delay = new double[4];
        readonly bool[] broken = new bool[4];
        double remaining, cooldown, stepTime;
        int intercepted;

        public MariaRole Role { get; private set; }
        public ShieldArc? Focused { get; private set; }
        public bool Inside { get; private set; }
        public bool Charged { get; private set; }
        public bool Augmented => remaining > 0;
        public float AugmentLeft => (float)remaining;
        public float Cooldown => (float)cooldown;
        public int Reflections { get; private set; }
        public int Mends { get; private set; }
        public ShieldArc? MendArc { get; private set; }
        public int Progress { get; private set; }
        public int NextVertex => MendArc.HasValue ? ((int)MendArc.Value + Progress) % 6 : -1;

        public ShieldState(MariaRole role = MariaRole.Leader) => Reset(role);

        public void Reset(MariaRole role = MariaRole.Leader)
        {
            Role = role;
            Inside = false;
            Charged = role != MariaRole.Absent;
            Focused = MendArc = null;
            Reflections = Mends = Progress = intercepted = 0;
            remaining = cooldown = stepTime = 0;
            for (int i = 0; i < 4; i++)
            {
                health[i] = 100;
                delay[i] = 0;
                broken[i] = false;
            }
        }

        public static ShieldArc Direction(Vector3 localSource)
        {
            if (Math.Abs(localSource.x) > Math.Abs(localSource.z))
                return localSource.x < 0 ? ShieldArc.Left : ShieldArc.Right;
            return localSource.z < 0 ? ShieldArc.Back : ShieldArc.Front;
        }

        int Limit(ShieldArc arc)
        {
            if (!Focused.HasValue || arc == ShieldArc.Left || arc == ShieldArc.Right) return 100;
            return Focused == arc ? 150 : 50;
        }

        public float Capacity(ShieldArc arc) => Limit(arc) * (Augmented ? 2 : 1);
        public float Health(ShieldArc arc) => (float)health[(int)arc] * (Augmented ? 2 : 1);

        public bool Focus(ShieldArc arc)
        {
            if (arc != ShieldArc.Front && arc != ShieldArc.Back) return false;
            Focused = Focused == arc ? (ShieldArc?)null : arc;
            // Move only the energy that would spill out of the shrinking arc.
            // Both limits always sum to 200, even when either side is depleted.
            double total = health[0] + health[1];
            health[0] = Math.Min(Limit(ShieldArc.Front), Math.Max(health[0], total - Limit(ShieldArc.Back)));
            health[1] = total - health[0];
            RefreshMend();
            return true;
        }

        // The caller applies only the overflow to the original subsystem.
        public float Absorb(ShieldArc arc, float damage, bool bolt, out bool reflected)
        {
            reflected = false;
            if (!(damage > 0) || float.IsInfinity(damage)) return 0;
            int i = (int)arc;
            // Count across uses so short bursts also earn one reflection per four bolts.
            if (bolt && Augmented && health[i] > 0 && ++intercepted % 4 == 0)
            {
                reflected = true;
                Reflections++;
                return 0;
            }
            int multiplier = Augmented ? 2 : 1;
            // Health() is the float value exposed to the damage system. An
            // exact hit on that value must not leave sub-float charge behind.
            double stopped = Math.Min(damage, Health(arc));
            health[i] = damage >= Health(arc) ? 0 : health[i] - stopped / multiplier;
            delay[i] = 3;
            if (health[i] == 0 && Role != MariaRole.Absent)
            {
                broken[i] = true;
                RefreshMend();
            }
            return (float)(damage - stopped);
        }

        // A returning suit recharges once. The emitter cooldown runs independently.
        public void RechargeOnReturn()
        {
            if (Role != MariaRole.Absent) Charged = true;
        }

        public void SetCabin(bool inside)
        {
            if (inside && !Inside) RechargeOnReturn();
            Inside = inside;
        }

        public bool TryAugment(bool sidekick = false)
        {
            if (!Charged || cooldown > 0) return false;
            if (sidekick ? Role != MariaRole.Sidekick : Role != MariaRole.Leader || !Inside) return false;
            Charged = false;
            remaining = 6;
            cooldown = 30;
            return true;
        }

        public bool CoversFlyer(float distance) => Augmented && distance >= 0 && distance <= 40;

        // Once broken, an arc stays available for mending even after it starts
        // regenerating. New damage does not interrupt another arc's trace.
        void RefreshMend()
        {
            for (int i = 0; i < 4; i++)
                if (health[i] >= Limit((ShieldArc)i)) broken[i] = false;
            if (MendArc.HasValue && broken[(int)MendArc.Value]) return;
            Progress = 0;
            stepTime = 0;
            MendArc = null;
            for (int i = 0; i < 4; i++)
                if (broken[i]) { MendArc = (ShieldArc)i; break; }
        }

        public bool Trace(int vertex)
        {
            if (!Inside || Role != MariaRole.Leader || !MendArc.HasValue || vertex != NextVertex) return false;
            AdvanceTrace();
            return true;
        }

        void AdvanceTrace()
        {
            if (++Progress < TraceLength) return;
            var arc = MendArc.Value;
            health[(int)arc] = Limit(arc);
            Mends++;
            RefreshMend();
        }

        public void Tick(float dt, bool powered = false, bool mariaAway = false)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return;
            double time = dt;
            // Split long frames at automatic trace steps and the end of Augment.
            // This also keeps the sidekick's three-second trace independent of fps.
            while (time > 0)
            {
                bool auto = !mariaAway && Role == MariaRole.Sidekick && MendArc.HasValue;
                double step = auto ? Math.Min(time, StepSeconds - stepTime) : time;
                if (Augmented) step = Math.Min(step, remaining);
                time -= step;
                if (auto) stepTime += step;
                for (int i = 0; i < 4; i++)
                {
                    double active = Augmented ? step * .5 : Math.Max(0, step - delay[i]);
                    delay[i] = Math.Max(0, delay[i] - step);
                    health[i] = Math.Min(Limit((ShieldArc)i), health[i] + active * (powered ? 12 : 8));
                }
                remaining = Math.Max(0, remaining - step);
                cooldown = Math.Max(0, cooldown - step);
                if (MendArc.HasValue) RefreshMend();
                if (auto && stepTime >= StepSeconds - .000001)
                {
                    stepTime = 0;
                    AdvanceTrace();
                }
            }
            if (remaining < .00001) remaining = 0;
            if (cooldown < .00001) cooldown = 0;
        }
    }
}
