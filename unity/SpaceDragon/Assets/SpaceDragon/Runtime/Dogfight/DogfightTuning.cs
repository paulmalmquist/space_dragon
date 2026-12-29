using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>Encounter tuning only. No campaign rewards or saves are stored here.</summary>
    [CreateAssetMenu(menuName = "Space Dragon/Dogfight/Tactical tuning", fileName = "DogfightTuning")]
    public sealed class DogfightTuning : ScriptableObject
    {
        [Header("Combat upgrades — lab switches, all optional")]
        public bool EnablePerfectRoll = true, EnableEnemyRoles = true, EnableClawFinisher = true,
            EnableWingman = true, EnableRockWeapons = true, EnableMultiTargetBreath = true,
            EnableRepairCode = true, EnableComeback = true;
        [HideInInspector] public int CombatSchema;
        [Header("Independent bank — RMB plus existing Q/E keys")]
        public bool EnableIndependentBank = true;
        public float IndependentBankDegrees = 65f;

        [Header("Controller — PlayStation / standard gamepad")]
        public float ControllerStickDeadzone = .16f, ControllerTriggerThreshold = .2f,
            ControllerRepairHoldSeconds = .15f, ControllerAimRate = .9f;

        [Header("Perfect roll")]
        public float PerfectRollWindow = .4f, PerfectRollRadius = 3.3f,
            PerfectRollSlowSeconds = .35f, PerfectRollTimeScale = .4f;
        public float PerfectRollVisualSeconds = .35f, PerfectRollOpacity = .32f, PerfectRollFlareSpeed = 18f;
        public float PerfectRollOutlineWidth = .045f, PerfectRollFlareWidth = .035f, PerfectRollFlareLength = .65f;
        [Header("Enemy roles — placeholder rules")]
        public float FighterHealth = 216f, RacerHealth = 60f, GrapplerHealth = 180f, GunshipHealth = 300f;
        public float GunshipShieldHalfAngleDegrees = 70f, GrapplerLatchRange = 18f,
            GrapplerSpeedMultiplier = .7f, GrapplerStunSeconds = 2f;
        public float RacerStrafeWidth = 150f, RacerStrafeSpeed = 2.4f, RacerAssistMultiplier = .15f,
            RacerStationSpeed = 110f, GrapplerCloseSpeed = 95f, GunshipStationSpeed = 8f;
        public float WaveDelaySeconds = 2f;
        public Vector3 GrapplerLatchOffset = new Vector3(4,0,-1);
        public float GrapplerStunDriftSpeed = 35f;
        public EnemyWaveDefinition[] Waves = DogfightWaveList.CreateDefault();
        public float RoleVisualScale = 1f, RoleShieldOpacity = .28f, RoleCuePulseHz = 2f;
        [Header("Claw finisher")]
        public float FinisherHealthFraction = .25f, FinisherRange = 30f, FinisherConeDegrees = 40f,
            FinisherFreezeSeconds = .15f, FinisherEvasionReward = 15f;
        public float FinisherVisualSeconds = .45f, FinisherLungeDistance = .4f, FinisherShockwaveRadius = 18f,
            FinisherSlashLength = 10f, FinisherCueOpacity = .65f, FinisherLineWidth = .10f;
        [Header("Wingman")]
        public float WingmanRunSeconds = 4f, WingmanCooldownSeconds = 20f, WingmanDamagePerSecond = 18f,
            WingmanWarningRise = .22f, WingmanWarningCooldown = 8f, WingmanFormationDistance = 22f;
        public float WingmanShieldedHullFloor = 1f;
        public float WingmanWarningWindowSeconds = .6f;
        public float WingmanVisualScale = 1.25f, WingmanStrafeRadius = 32f, WingmanVisualSpeed = 180f, WingmanBeamWidth = .12f;
        [Header("Scenery weapons")]
        public int GasPocketCount = 4;
        public float RockShotNearRange = 160f, RockShotEvasionReward = 15f,
            GasEnemyRadius = 120f, GasPlayerRadius = 40f, GasEnemyDamage = 240f, GasPlayerDamage = 30f;
        public float GasImpactTolerance = .5f, GasHissRange = 220f, GasHissInterval = 3f;
        public float GasMarkerScale = 1.15f, GasMarkerOpacity = .55f, GasVentLength = .25f, GasVentPulseHz = 1.3f, GasHissGain = .16f;
        [Header("Word and repair upgrades")]
        public int BreathTargetCapacity = 3, RepairCodeLength = 3, RepairSumMaximum = 5;
        public int RepairDigitMaximum = 9;
        public float RepairBonusRemainingMultiplier = .5f;
        [Header("One comeback per encounter")]
        public float ComebackSeconds = 5f, ComebackHull = 30f, ComebackProtectionSeconds = 2f;
        public float ComebackDriftMultiplier=.35f, ComebackDriftDrag=.2f, ComebackPitchDegrees=15f, ComebackRollDegrees=55f;

        [Header("Feel and clarity pass — presentation only, all optional")]
        public bool EnableImpactCamera = true, EnableKillSequence = true, EnableHitConfirm = true, EnableHudClarity = true;
        [Header("Impact camera — shake and lens punch; reduced motion removes both")]
        public float ImpactCameraDecayPerSecond = 1.7f, ImpactCameraMaxMetres = .32f, ImpactCameraMaxDegrees = 1.4f,
            ImpactCameraMaxRollDegrees = 2f, ImpactCameraFrequency = 19f;
        public float ImpactCameraLensPunchMax = 5f, ImpactCameraLensRecovery = 7f;
        public float ImpactHitTrauma = .34f, ImpactHitTraumaPerDamage = .012f, ImpactKillTrauma = .5f,
            ImpactGasTrauma = .7f, ImpactMissileTrauma = .3f, ImpactFinisherTrauma = .6f, ImpactBeamRumble = .22f;
        public float ImpactNearMetres = 60f, ImpactFarMetres = 420f;
        public float ImpactPerfectRollLensPunch = 3f, ImpactFinisherLensPunch = -4f, ImpactBoostLensPunch = 2.5f;
        [Header("Kill sequence — shown after the rules have already disabled an enemy")]
        public float KillFlashSeconds = .08f, KillBreakupSeconds = .38f, KillBlastSeconds = .30f, KillEmberSeconds = .55f;
        public float KillHullSwell = 1.12f, KillHullShrink = .85f, KillDriftDrag = 1.4f, KillSpinDegreesPerSecond = 220f;
        public float KillFlashRadius = 9f, KillRingRadius = 30f, KillShardLength = 6f, KillShardReach = .75f;
        public float KillRingWidth = .5f, KillSpikeWidth = .28f, KillWidthPerMetre = .004f, KillEffectOpacity = .9f;
        public float KillReducedRingFraction = .3f;
        [Header("Hit confirmation — reticle marker only, no score")]
        public float HitConfirmSeconds = .12f, HitConfirmKillSeconds = .38f, HitConfirmBlockedSeconds = .22f;
        [Header("HUD clarity — how near the reticle an enemy must be to count as the one aimed at")]
        public float HudAimRadius = 140f;
        [Header("Smooth motion and sound pass (SD-155) — presentation only, all optional")]
        public bool EnableSmoothSlowMotion = true, EnableCameraLean = true, EnableRealisticAudio = true;
        [Tooltip("Boost, cruise and brake shown in the wing engines: ignition, shock rings, heat haze, retro jets and air brakes.")]
        public bool EnablePropulsionStates = true;
        [Tooltip("Armor panel seams, plate shading and a few glowing vents on the dragon's body and wings.")]
        public bool EnableMechaPanels = true;
        [Tooltip("The dragon's bank eases through a quick steer reversal on a spring instead of snapping its tilt speed.")]
        public bool EnableSmoothBank = true;
        [Tooltip("SD-157: recorded slow air, fast air and engine loops crossfaded by speed, and a recorded roll and air-brake rush. Off plays the code-made DogfightSynth layer.")]
        public bool EnableRecordedFlightSound = true;
        [Tooltip("The chase camera keeps the same trail on uneven frames, so it doesn't shake when the frame rate wobbles.")]
        public bool EnableExactCameraFollow = true;
        [Tooltip("Eases aim zoom in and out while moving back along the sightline to keep Oscar in frame. Reduced motion skips the camera movement.")]
        public bool EnableSmoothAimZoom = true;
        [Tooltip("The Earth as bright as it is from orbit: haze and a blue horizon over it, and its light on the dragon, enemies and rocks in place of one weak lamp. Off until it wins in a Windows player; -dogfightNewLooks earth tries it.")]
        public bool EnableEarthLight = false;
        [Tooltip("The ground passes below at the ship's own speed. Off, the Earth hangs still when flying straight. -dogfightNewLooks travel tries it.")]
        public bool EnableEarthPassing = false;
        [Tooltip("An enemy that breaks up beside the camera throws thin sparks, not planks, and its salvage waits inside until the hull is gone. -dogfightNewLooks breakup tries it.")]
        public bool EnableCloseBreakup = false;
        [Tooltip("SD-164: send a crew member to dismantle a locked fighter. The camera follows them out and back.")]
        public bool EnableBoarding = true;
        [Tooltip("SD-164 boarding numbers: hatch, flight, docking, dismantle time, help and return. PROPOSED.")]
        public BoardingTuning Boarding = new BoardingTuning();

        [Header("SD-185 PROPOSED rules — opt in on the command line")]
        public DogfightDifficulty RuleDifficulty = DogfightDifficulty.Normal;
        public MariaShieldTuning MariaShield = new MariaShieldTuning();
        public FlyerTuning Flyer = new FlyerTuning();
        public CabinStationTuning Cabin = new CabinStationTuning();
        public ViewSwitchTuning ViewSwitch = new ViewSwitchTuning();

        [Tooltip("SD-182: a large craft with parts to pick off: shields, turrets, an engine and an armoured weak spot a family member must sabotage before the dragon can finish it. Off until it is tried on the Lenovo; -largeCraft turns it on.")]
        public bool EnableLargeCraft = false;
        [Tooltip("SD-182 large craft numbers: speed, shield share, open window, scan, selection, lock and turrets. PROPOSED.")]
        public LargeCraftTuning LargeCraft = new LargeCraftTuning();
        [Tooltip("SD-182: a member sent to an agile racer is pulled toward it on a tether once in range, then takes it apart in one sabotage, at their own pace. Off until it is tried on the Lenovo; -largeCraft turns it on too.")]
        public bool EnableAgilePull = false;
        [Tooltip("SD-182: who aboard scans the large craft. Lyla scans quickly; anyone else leaves it to the dragon's slower sensors, recorded as help.")]
        public string LargeCraftScanner = "lyla";
        [Tooltip("SD-182: who leaves the dragon to sabotage the weak spot in the lab when no party is set. Luna is quickest (Paul, December 28).")]
        public string LargeCraftSaboteur = "luna";
        [Tooltip("Seconds to ease into and out of the perfect-roll slowdown instead of switching speed in one frame.")]
        public float PerfectRollEaseInSeconds = .06f, PerfectRollEaseOutSeconds = .16f;
        [Tooltip("Share of the ship's bank the chase camera follows, and its sway through a roll, in radians per radian.")]
        public float CameraBankFollow = .3f, CameraRollSway = .2f, CameraLeanResponse = 7f;

        /// <summary>Runs once for old serialized assets; subsequent setup preserves owner overrides.</summary>
        public bool EnsureCombatDefaults()
        {
            if (CombatSchema >= 1) return false;
            EnablePerfectRoll = EnableEnemyRoles = EnableClawFinisher = EnableWingman =
                EnableRockWeapons = EnableMultiTargetBreath = EnableRepairCode = EnableComeback = true;
            CombatSchema = 1;
            return true;
        }

        [Header("Systems and localized damage")]
        [Min(1)] public float MaxSystemHealth = 100f;
        [Range(0, 1)] public float LocalizedHullShare = .35f;
        [Range(.1f, 1)] public float MinimumBoostMultiplier = .65f;
        [Min(0)] public float CautionHealth = 65f;
        [Min(0)] public float CriticalHealth = 30f;
        [Min(0)] public float HullImminentHealth = 15f;

        [Header("Limited field repairs")]
        [Min(0)] public int MaximumRepairs = 3;
        [Min(0)] public int StartingSalvage = 1;
        [Min(1)] public int SalvageCapacity = 3;
        [Min(.01f)] public float RepairSeconds = 4f;
        [Min(0)] public float RepairAmount = 35f;
        [Min(.01f)] public float RepairInterruptDamage = 12f;

        [Header("Missile charges and tracking")]
        [Min(1)] public int MaximumMissileCharges = 2;
        [Min(.01f)] public float RechargeSecondsHealthy = 15f;
        [Min(.01f)] public float RechargeSecondsDamaged = 30f;
        [Min(.01f)] public float AcquireSecondsHealthy = 1.5f;
        [Min(.01f)] public float AcquireSecondsDamaged = 2.1f;
        [Min(0)] public float LockGraceSeconds = .2f;
        [Min(1)] public float LockRange = 850f;
        [Range(1, 90)] public float LockConeDegrees = 14f;

        [Header("Limited-turn missile motion")]
        [Min(1)] public float MissileSpeed = 220f;
        [Min(0)] public float MissileTurnDegreesPerSecond = 55f;
        [Min(.01f)] public float MissileLifetimeSeconds = 8f;
        [Min(0)] public float MissileDamage = 65f;
        [Min(0)] public float MissileTargetLeadSeconds = .25f;

        [Header("Recoverable salvage")]
        [Min(1)] public int MaximumActiveSalvage = 6;
        [Min(0)] public float SalvagePickupRadius = 18f;
        [Range(0, 1)] public float SalvageVelocityInheritance = .3f;
        [Min(0)] public float SalvageDrag = 1.1f;
        [Min(0)] public float SalvageDriftSpeed = 2f;
    }
}
