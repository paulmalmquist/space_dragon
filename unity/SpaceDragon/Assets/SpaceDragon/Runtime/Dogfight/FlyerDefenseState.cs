using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>DF-29. Once per input edge, supply a targeted hostile shot and its predicted
    /// contact time. The adapter applies the displacement in the suit's lateral plane and
    /// chooses the camera and animation independently. No global time or transform writes.</summary>
    public sealed class FlyerDefenseState
    {
        readonly FlyerTuning tuning;
        readonly HashSet<int> harmless = new HashSet<int>();
        bool flying;
        double dashLeft, recharge, decoyLeft, slowLeft;

        public int DodgeCharges { get; private set; }
        public int FlareCharges { get; private set; }
        public int DecoyCharges { get; private set; }
        public bool DodgeActive => dashLeft > 0;
        public bool DecoyActive => decoyLeft > 0;
        public float TimeScale => slowLeft > 0 ? tuning.SlowScale : 1;
        /// <summary>The presentation can follow one barrel roll from 0 to 1, without rolling the camera.</summary>
        public float DodgeProgress { get; private set; }
        public Vector2 DodgeDirection { get; private set; }
        public Vector2 DodgeDelta { get; private set; }

        public FlyerDefenseState(FlyerTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            tuning.ValidateDefense();
            DodgeCharges = tuning.DodgeCharges;
            ReturnAboard();
        }

        public void BeginFlight() => flying = true;

        internal void StopFlight()
        {
            flying = false;
            dashLeft = slowLeft = decoyLeft = 0;
            DodgeProgress = 0;
            DodgeDirection = DodgeDelta = Vector2.zero;
        }

        public void ReturnAboard()
        {
            StopFlight();
            RefillCountermeasures();
        }

        internal void RefillCountermeasures()
        {
            FlareCharges = tuning.FlareCharges;
            DecoyCharges = tuning.DecoyCharges;
        }

        public bool IsHarmless(int projectileId) => harmless.Contains(projectileId);

        public bool TryDodge(Vector2 input, int projectileId, float secondsToImpact)
        {
            if (!flying || DodgeActive || DodgeCharges == 0 || projectileId < 0 || IsHarmless(projectileId) ||
                !FlightState.Finite(secondsToImpact) || secondsToImpact < 0 ||
                !FlightState.Finite(input.sqrMagnitude) || input.normalized == Vector2.zero) return false;
            DodgeDirection = input.normalized;
            DodgeProgress = 0;
            DodgeDelta = Vector2.zero;
            dashLeft = tuning.DodgeSeconds;
            DodgeCharges--;
            if (secondsToImpact <= tuning.PerfectWindow)
            {
                harmless.Add(projectileId);
                slowLeft = tuning.SlowSeconds;
                RefundDodge();
            }
            return true;
        }

        internal void RefundDodge()
        {
            if (DodgeCharges < tuning.DodgeCharges) DodgeCharges++;
            if (DodgeCharges == tuning.DodgeCharges) recharge = 0;
        }

        /// <summary>Only supply currently locked hostile missiles. Later launches can acquire normally.</summary>
        public bool TryFlare(IReadOnlyList<int> missileLocks)
        {
            if (!flying || FlareCharges == 0 || missileLocks == null) return false;
            bool released = false;
            for (int i = 0; i < missileLocks.Count; i++)
                if (missileLocks[i] >= 0 && harmless.Add(missileLocks[i])) released = true;
            if (released) FlareCharges--;
            return released;
        }

        public bool TryDecoy()
        {
            if (!flying || DecoyActive || DecoyCharges == 0) return false;
            DecoyCharges--;
            decoyLeft = tuning.DecoySeconds;
            return true;
        }

        static double Remaining(double left, float dt) => left - dt > 1e-6 ? left - dt : 0;
        float DashDistance => Mathf.SmoothStep(0, tuning.DodgeMetres, DodgeProgress);

        /// <summary>When paired, FlyerState calls this once. Supply real seconds for the slow-motion
        /// effect if the adapter scales simulation time. Travel is integrated over the frame.</summary>
        public Vector2 Tick(float dt, float? realDt = null)
        {
            DodgeDelta = Vector2.zero;
            if (!FlightState.Finite(dt) || dt <= 0) return DodgeDelta;
            if (DodgeCharges < tuning.DodgeCharges)
            {
                recharge += dt;
                while (DodgeCharges < tuning.DodgeCharges && recharge + 1e-6 >= tuning.DodgeRechargeSeconds)
                {
                    recharge = Math.Max(0, recharge - tuning.DodgeRechargeSeconds);
                    RefundDodge();
                }
            }
            float elapsed = realDt ?? dt;
            if (FlightState.Finite(elapsed) && elapsed > 0) slowLeft = Remaining(slowLeft, elapsed);
            decoyLeft = Remaining(decoyLeft, dt);
            if (DodgeActive)
            {
                float before = DashDistance;
                dashLeft = Remaining(dashLeft, dt);
                DodgeProgress = 1 - (float)dashLeft / tuning.DodgeSeconds;
                DodgeDelta = DodgeDirection * (DashDistance - before);
            }
            return DodgeDelta;
        }
    }
}
