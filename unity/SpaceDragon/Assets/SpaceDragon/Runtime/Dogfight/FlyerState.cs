using System;
using System.Collections.Generic;

namespace SpaceDragon.Dogfight
{
    /// <summary>DF-29. All balance values are PROPOSED. Difficulty scales the clock before applying its floor.</summary>
    [Serializable]
    public sealed class FlyerTuning
    {
        public float SwarmRadius = 300, BaseSeconds = 20, SecondsPerObserver = 2.5f, MinimumSeconds = 6;
        public float GentleScale = 1.8f, HardScale = .7f, AceScale = .6f;
        public float ScoutSeconds = 4, SwarmShotSeconds = 1.2f, SwarmMissileSeconds = 5;
        public int SuitCharge = 100, BoltCost = 12, MissileCost = 30, EarlySalvage = 1;
        public float TetherSeconds = 2.5f, LockoutSeconds = 25;
        public int DodgeCharges = 2, FlareCharges = 2, DecoyCharges = 1;
        public float DodgeMetres = 12, DodgeSeconds = .25f, DodgeRechargeSeconds = 2;
        public float PerfectWindow = .35f, SlowSeconds = .3f, SlowScale = .4f, DecoySeconds = 3;

        internal void ValidateSwarm()
        {
            RequirePositive(SwarmRadius, BaseSeconds, SecondsPerObserver, MinimumSeconds, GentleScale, HardScale,
                AceScale, ScoutSeconds, SwarmShotSeconds, SwarmMissileSeconds, TetherSeconds, LockoutSeconds,
                SuitCharge, BoltCost, MissileCost);
            if (EarlySalvage < 0) throw new ArgumentOutOfRangeException(nameof(EarlySalvage));
        }

        internal void ValidateDefense()
        {
            RequirePositive(DodgeMetres, DodgeSeconds, DodgeRechargeSeconds, PerfectWindow, SlowSeconds, SlowScale,
                DecoySeconds, DodgeCharges, FlareCharges, DecoyCharges);
            if (SlowScale > 1) throw new ArgumentOutOfRangeException(nameof(SlowScale));
        }

        static void RequirePositive(params float[] values)
        {
            foreach (float value in values)
                if (!FlightState.Finite(value) || value <= 0) throw new ArgumentException("Flyer tuning needs finite positive values.");
        }
    }

    public enum FlyerPhase { Aboard, Outside, Returning, Tethered }
    public enum FlyerHit { Bolt, Missile }
    public enum FlyerAttack { None, Bolt, Missile, Latch }

    /// <summary>One sample per living ship. Distance in metres relative to the suit.</summary>
    public readonly struct FlyerContact
    {
        public readonly int Id;
        public readonly EnemyRole Role;
        public readonly float Distance;
        public readonly bool HasSeenFlyer;

        public FlyerContact(int id, EnemyRole role, float distance, bool hasSeenFlyer)
        { Id = id; Role = role; Distance = distance; HasSeenFlyer = hasSeenFlyer; }
    }

    /// <summary>One encounter. BoardingState retains the work and owns physical motion.
    /// The adapter owns projectile movement, view changes and the salvage transaction.</summary>
    public sealed class FlyerState
    {
        readonly FlyerTuning tuning;
        readonly FlyerDefenseState defense;
        readonly MariaShieldState shield;
        readonly Dictionary<string, double> lockedUntil = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<int, double> nextAttack = new Dictionary<int, double>();
        readonly HashSet<int> hits = new HashSet<int>(), completions = new HashSet<int>();
        BoardingState boarding;
        DogfightDifficulty difficulty;
        double now, departed, deadline, homeAt;
        int mostSeen;

        public FlyerPhase Phase { get; private set; }
        public string Member { get; private set; }
        public int SuitCharge { get; private set; }
        bool InFlight => Phase == FlyerPhase.Outside || Phase == FlyerPhase.Returning;
        public bool Exposed => InFlight && (boarding == null || boarding.Outside && !boarding.InBay);
        public float SecondsLeft => Exposed ? Remaining(deadline) : 0;
        public float TetherLeft => Phase == FlyerPhase.Tethered ? Remaining(homeAt) : 0;
        public bool GroupTargeted => Exposed && SecondsLeft == 0 && difficulty != DogfightDifficulty.Gentle;
        public bool TargetsDecoy => Exposed && defense != null && defense.DecoyActive;

        public FlyerState(FlyerTuning tuning, DogfightDifficulty difficulty, FlyerDefenseState defense = null,
            MariaShieldState shield = null)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            tuning.ValidateSwarm();
            this.difficulty = difficulty;
            this.defense = defense;
            this.shield = shield;
            SuitCharge = tuning.SuitCharge;
        }

        float Remaining(double end) => end - now > 1e-6 ? (float)(end - now) : 0;
        bool Nearby(FlyerContact ship) => ship.Id >= 0 && ship.Distance >= 0 && ship.Distance <= tuning.SwarmRadius;

        public int CountObservers(IReadOnlyList<FlyerContact> ships)
        {
            int seen = 0;
            for (int i = 0; i < ships.Count; i++)
                if (ships[i].HasSeenFlyer && Nearby(ships[i])) seen++;
            return seen;
        }

        public float ClockSeconds(int seenNearby)
        {
            float scale = difficulty == DogfightDifficulty.Gentle ? tuning.GentleScale :
                difficulty == DogfightDifficulty.Hard ? tuning.HardScale :
                difficulty == DogfightDifficulty.Ace ? tuning.AceScale : 1;
            return Math.Max(tuning.MinimumSeconds, scale * (tuning.BaseSeconds - tuning.SecondsPerObserver * Math.Max(0, seenNearby)));
        }

        public void SetDifficulty(DogfightDifficulty level)
        {
            difficulty = level;
            if (Exposed) deadline = Math.Min(deadline, departed + ClockSeconds(mostSeen));
        }

        public float LockoutLeft(string member) =>
            member != null && lockedUntil.TryGetValue(member, out double end) ? Remaining(end) : 0;

        public bool CanDeploy(string member) =>
            Phase == FlyerPhase.Aboard && !string.IsNullOrWhiteSpace(member) && LockoutLeft(member) == 0;

        /// <summary>Check CanDeploy before launching. Start this clock on hatch exit.</summary>
        public bool TryDeploy(string member, int seenNearby, BoardingState boarding = null)
        {
            if (!CanDeploy(member) || seenNearby < 0) return false;
            if (boarding != null && (!boarding.Outside || boarding.InBay || boarding.Phase >= BoardingPhase.Returning || boarding.Member != member))
                return false;
            this.boarding = boarding;
            Member = member;
            SuitCharge = tuning.SuitCharge;
            mostSeen = seenNearby;
            departed = now;
            deadline = now + ClockSeconds(seenNearby);
            nextAttack.Clear();
            Phase = FlyerPhase.Outside;
            if (IsMaria) shield?.SetMariaAboard(false);
            defense?.BeginFlight();
            return true;
        }

        /// <summary>Advance once per unpaused simulation step, including while aboard. The forced
        /// return ends at its deadline even if an entire tether animation fits in one long frame.</summary>
        public void Tick(float dt, int seenNearby, float? realDt = null)
        {
            if (dt <= 0 || !FlightState.Finite(dt)) return;
            now += dt;
            defense?.Tick(dt, realDt);
            if (Phase == FlyerPhase.Tethered)
            {
                boarding?.StepRescue(dt, TetherLeft, tuning.TetherSeconds);
                if (TetherLeft == 0) FinishReturn();
                return;
            }
            if (!InFlight) return;
            if (seenNearby > mostSeen)
            {
                mostSeen = seenNearby;
                deadline = Math.Min(deadline, departed + ClockSeconds(mostSeen));
            }
            if (boarding == null) return;
            if (!boarding.Outside) FinishReturn();
            else if (boarding.Phase >= BoardingPhase.Returning)
            {
                Phase = FlyerPhase.Returning;
                if (boarding.InBay) defense?.StopFlight();
            }
        }

        /// <summary>Poll once per ship. Only successful attacks spend that ship's cooldown.
        /// In a swarm the adapter leads the target, substituting the hologram while TargetsDecoy.</summary>
        public FlyerAttack TryAttack(FlyerContact ship)
        {
            if (!Exposed || !Nearby(ship) || nextAttack.TryGetValue(ship.Id, out var ready) && Remaining(ready) > 0)
                return FlyerAttack.None;
            FlyerAttack attack = FlyerAttack.Bolt;
            float delay = tuning.SwarmShotSeconds;
            if (!GroupTargeted)
            {
                if (!ship.HasSeenFlyer || ship.Role != EnemyRole.Racer && ship.Role != EnemyRole.Grappler)
                    return FlyerAttack.None;
                delay = tuning.ScoutSeconds;
            }
            else if (ship.Role == EnemyRole.Gunship)
            {
                attack = FlyerAttack.Missile;
                delay = tuning.SwarmMissileSeconds;
            }
            else if (ship.Role == EnemyRole.Grappler) attack = FlyerAttack.Latch;
            nextAttack[ship.Id] = now + delay;
            return attack;
        }

        /// <summary>Projectile IDs are encounter-unique. A shot intercepted by the extended dome
        /// cannot hit the suit again when it exits cover. The encounter resolves arc damage separately.</summary>
        public bool TryHit(FlyerHit kind, int projectileId, float distanceToHatch = float.PositiveInfinity)
        {
            if (!Exposed || projectileId < 0 || (kind != FlyerHit.Bolt && kind != FlyerHit.Missile) ||
                defense?.IsHarmless(projectileId) == true || !hits.Add(projectileId)) return false;
            if (shield?.CoversFlyer(distanceToHatch) == true) return false;
            SuitCharge = Math.Max(0, SuitCharge - (kind == FlyerHit.Bolt ? tuning.BoltCost : tuning.MissileCost));
            if (SuitCharge > 0) return true;
            boarding?.BeginRescue();
            Phase = FlyerPhase.Tethered;
            homeAt = now + tuning.TetherSeconds;
            lockedUntil[Member] = homeAt + tuning.LockoutSeconds;
            defense?.StopFlight();
            return true;
        }

        /// <summary>Submit each successful sabotage's encounter serial. Return a bonus once,
        /// leaving the base reward and persisted idempotency with the existing salvage owner.</summary>
        public int CompleteWork(int sabotageId)
        {
            if (!Exposed || sabotageId < 0 || !completions.Add(sabotageId) || SecondsLeft == 0) return 0;
            defense?.RefundDodge();
            return tuning.EarlySalvage;
        }

        public bool Recall()
        {
            if (Phase != FlyerPhase.Outside) return false;
            if (boarding != null && !boarding.Recall()) return false;
            if (SecondsLeft > 0) defense?.RefillCountermeasures();
            Phase = FlyerPhase.Returning;
            return true;
        }

        public bool ArriveHome()
        {
            if (Phase != FlyerPhase.Returning || boarding?.Outside == true) return false;
            FinishReturn();
            return true;
        }

        bool IsMaria => string.Equals(Member, "maria", StringComparison.OrdinalIgnoreCase);

        void FinishReturn()
        {
            Phase = FlyerPhase.Aboard;
            boarding = null;
            if (IsMaria) shield?.SetMariaAboard(true);
            defense?.ReturnAboard();
        }
    }
}
