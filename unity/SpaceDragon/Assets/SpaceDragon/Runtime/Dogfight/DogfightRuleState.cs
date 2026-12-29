using System;

namespace SpaceDragon.Dogfight
{
    public enum DogfightDifficulty { Gentle, Normal, Hard, Ace }

    /// <summary>
    /// SD-185, step 2. A fresh set per encounter. The switches enable independent
    /// rule models only. The future scene adapter supplies semantic actions and simulation time.
    /// </summary>
    public sealed class DogfightRuleState
    {
        public MariaShieldState Shield { get; }
        public FlyerState Flyer { get; }
        public FlyerDefenseState Defense { get; }
        public CabinStationState Repairs { get; }
        public CabinPowerState Power { get; }
        public HyperspaceState Hyperspace { get; }
        public DogfightViewState Views { get; }

        public static DogfightRuleState FromCommandLine(DogfightTuning tuning)
        {
#if UNITY_STANDALONE || UNITY_STANDALONE_WIN || UNITY_EDITOR
            return FromArguments(tuning, Environment.GetCommandLineArgs());
#else
            return null;
#endif
        }

        public static DogfightRuleState FromArguments(DogfightTuning tuning, params string[] args)
        {
            if (args == null || args.Length == 0) return null;
            var rules = new DogfightRuleState(tuning, args);
            return rules.Shield == null && rules.Flyer == null && rules.Defense == null &&
                rules.Repairs == null && rules.Power == null && rules.Hyperspace == null && rules.Views == null
                ? null : rules;
        }

        DogfightRuleState(DogfightTuning tuning, string[] args)
        {
            bool Has(string flag) => Array.IndexOf(args, flag) >= 0;
            if (Has("-mariaShield")) Shield = new MariaShieldState(tuning.MariaShield);
            if (Has("-flyerDefense")) Defense = new FlyerDefenseState(tuning.Flyer);
            if (Has("-flyerSwarm")) Flyer = new FlyerState(tuning.Flyer, tuning.RuleDifficulty, Defense, Shield);
            if (Has("-cabinRepairs")) Repairs = new CabinStationState(tuning.Cabin, tuning.RuleDifficulty);
            if (Has("-cabinPower")) Power = new CabinPowerState(tuning.Cabin);
            if (Has("-hyperspaceRings")) Hyperspace = new HyperspaceState(tuning.Cabin, tuning.RuleDifficulty);
            if (Has("-dogfightViews"))
            {
                Views = new DogfightViewState(tuning.ViewSwitch);
                Views.Reset(Has("-cockpit"));
            }
        }

        public void SetDifficulty(DogfightDifficulty difficulty)
        {
            Flyer?.SetDifficulty(difficulty);
            Repairs?.SetDifficulty(difficulty);
            Hyperspace?.SetDifficulty(difficulty);
        }

        /// <summary>Preflight check for a swarm run. Reject a locked member before moving the camera or hatch.</summary>
        public bool CanDeploy(string member) => Views?.CanDeploy != false && Flyer?.CanDeploy(member) == true;

        /// <summary>At hatch exit, commit the swarm run and hand off the enabled cabin and view states together.</summary>
        public bool TryDeploy(string member, int seenNearby, BoardingState boarding = null)
        {
            if (!CanDeploy(member) || !Flyer.TryDeploy(member, seenNearby, boarding)) return false;
            Repairs?.Leave();
            Hyperspace?.Leave();
            Views?.TryDeploy();
            return true;
        }

        /// <summary>Advance each enabled clock once. realDt excludes time spent paused.</summary>
        public void Step(float dt, int seenNearby = 0, float boardingWeight = 0,
            bool reducedMotion = false, float? realDt = null)
        {
            if (dt <= 0 || !FlightState.Finite(dt)) return;
            Shield?.Step(dt, Power?.ShieldRegenMultiplier ?? 1);
            Repairs?.Step(dt);
            Hyperspace?.Step(dt);
            Views?.Step(dt, boardingWeight, reducedMotion);
            if (Flyer != null)
            {
                Flyer.Tick(dt, seenNearby, realDt);
                if (Flyer.Phase == FlyerPhase.Aboard) Views?.ArriveHome();
            }
            else Defense?.Tick(dt, realDt);
        }
    }
}
