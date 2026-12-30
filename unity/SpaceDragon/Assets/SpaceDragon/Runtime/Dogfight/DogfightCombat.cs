using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // Adapter hooks for SD-090. State classes own rules; these hooks supply scene facts.
    public sealed partial class DogfightEncounter
    {
        PerfectRollState perfectRoll;
        CombatFeedbackVfx combatFeedback;
        ClawFinisherState finisher;
        FinisherFeedbackVfx finisherFeedback;
        WingmanState wingman;
        WingmanVisual wingmanVisual;
        Vector3? wingmanBeamEndpoint;
        readonly List<WingmanCandidate> wingmanCandidates=new List<WingmanCandidate>();
        readonly List<Vector3> breathBeamEnds=new List<Vector3>();
        public WingmanState Wingman => wingman;
        readonly List<PerfectRollThreat> rollThreats = new List<PerfectRollThreat>();
        int projectileSequence;
        WaveState waveState;
        int enemySequence;
        readonly TripoHullLibrary tripoHulls = new TripoHullLibrary();
        bool useTripoHulls;
        public bool HasGrappler { get { foreach(var e in enemies)if(!e.Dead&&e.Combat.Latched)return true;return false; } }
        string qaCondition = "natural";
        float independentBankInput;
        bool pendingMissile,pendingBreath;
        public float CurrentCombatTimeScale => !ReducedMotion && finisher != null && finisher.IsFrozen ? 0 :
            !ReducedMotion && perfectRoll != null && perfectRoll.SlowRemaining > 0 ? perfectRoll.TimeScale : 1f;
        public string CombatFlags => $"perfectRoll={tuning.EnablePerfectRoll};enemyRoles={tuning.EnableEnemyRoles};clawFinisher={tuning.EnableClawFinisher};wingman={tuning.EnableWingman};rockWeapons={tuning.EnableRockWeapons};multiTargetBreath={tuning.EnableMultiTargetBreath};repairCode={tuning.EnableRepairCode};comeback={tuning.EnableComeback};independentBank={tuning.EnableIndependentBank}";

        void InitializeCombatUpgrades()
        {
            useTripoHulls = !OrbitDetail.Legacy && NightShiftReview.Selected == null;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            useTripoHulls &= !SlotPhoto.Active;
#endif
            if (useTripoHulls) tripoHulls.Prepare();
            perfectRoll = new PerfectRollState(tuning);
            rockWeapons=new RocksWeaponState(tuning);
            repairCode=new RepairCodeState(tuning);
            comeback=new ComebackState(tuning);
            finisher = new ClawFinisherState(tuning);
            finisherFeedback = gameObject.AddComponent<FinisherFeedbackVfx>();finisherFeedback.Setup(visualMotion,tuning);
            waveState = new WaveState(tuning);
            wingman=new WingmanState(tuning);wingmanVisual=new WingmanVisual();wingmanVisual.Setup(tuning);
            combatFeedback = gameObject.AddComponent<CombatFeedbackVfx>();
            combatFeedback.Setup(visualMotion,tuning);
        }
        void ResetCombatUpgrades()
        {
            perfectRoll.Reset(); combatFeedback.Clear(); projectileSequence = 0; qaCondition = "natural";
            independentBankInput=0;
            pendingMissile=pendingBreath=false;
            finisher.Reset();finisherFeedback.Clear();
            repairCode.Reset();
            comeback.Reset();disabledHandled=false;comebackSuccessObserved=0;
            waveState.Reset();enemySequence=0;
            Breath.SetCapacity(tuning.EnableMultiTargetBreath?Mathf.Max(1,tuning.BreathTargetCapacity):1);
            wingman.Reset();wingmanVisual.Clear();wingmanBeamEndpoint=null;
        }
        float CombatDelta(float realDt)
        {
            float frozen=!ReducedMotion?Mathf.Min(realDt,finisher.FreezeRemaining):0;
            finisher.Tick(realDt);
            realDt-=frozen;
            float scaled = realDt;
            if (!ReducedMotion && perfectRoll.SlowRemaining > 0) scaled = perfectRoll.CombatSeconds(realDt);
            perfectRoll.Tick(realDt);
            return scaled;
        }

        void TryFinishers()
        {
            foreach(var enemy in enemies)
            {
                if(!finisher.TryFinish(enemy.Id,!enemy.Dead,enemy.Combat.ShieldIntact,enemy.Health,enemy.Combat.MaximumHealth,
                    Flight.Position,Flight.Forward,enemy.Position,Flight.Boosting,ReducedMotion))continue;
                DamageEnemy(enemy,enemy.Health,WeaponKind.Finisher);
                Flight.RefillBoost();Flight.AddEvasion(tuning.FinisherEvasionReward);
                finisherFeedback.Trigger(enemy.Position);FeelFinisher();sound.PlayHit();sound.PlayExplosion();
                Message("CLAW FINISH — boost full, evasion restored");
                break;
            }
        }

        void SendWingman()
        {
            if (FollowingMember) return;
            wingmanCandidates.Clear();foreach(var e in enemies)wingmanCandidates.Add(new WingmanCandidate(e.Id,e.Position,!e.Dead));
            string target=WingmanState.SelectTarget(Tactics.LockedTargetId,wingmanCandidates,Flight.Position);
            if(wingman.TrySend(target)){sound.PlayLaunch();Message("WINGMAN — strafing run (lab placeholder)");}
            else Message(string.IsNullOrEmpty(target)?"No wingman target":"Wingman recharging");
        }
        void TickWingman(float dt)
        {
            if(!FlightState.Finite(dt)||dt<=0)return;
            var target=enemies.Find(e=>e.Id==wingman.TargetId&&!e.Dead);
            var hit=wingman.Tick(dt,target!=null);
            wingmanBeamEndpoint=null;
            if(hit.HasValue&&target!=null)
            {
                var pose=WingmanAttackPose.Sample(Flight,target.Position,wingman.RunRemaining,tuning);
                // Read authoritative trajectory geometry, never the lagged rendered ally.
                // A weapon stopped by a gas asteroid detonates it just like player fire.
                if(Physics.CheckSphere(pose.BeamOrigin,Mathf.Max(.001f,tuning.WingmanBeamWidth*.5f),EnvironmentMask,QueryTriggerInteraction.Ignore))
                {wingmanBeamEndpoint=pose.BeamOrigin;DetonateGasAt(pose.BeamOrigin);}
                else if(Physics.Linecast(pose.BeamOrigin,target.Position,out RaycastHit blocker,EnvironmentMask,QueryTriggerInteraction.Ignore))
                {wingmanBeamEndpoint=blocker.point;DetonateGasAt(blocker.point);}
                else
                {wingmanBeamEndpoint=target.Position;DamageEnemy(target,hit.Value.Damage,WeaponKind.Wingman,pose.BeamOrigin);}
            }
            float tracking=0;foreach(var enemy in enemies)if(!enemy.Dead)tracking=Mathf.Max(tracking,enemy.TargetProgress);
            if(wingman.ObserveTracking(tracking,dt)){Message("WINGMAN: On your tail!");sound.PlayLockStart();}
        }
        void RequestCombatRoll(int direction)
        {
            if (FollowingMember) return;
            // Release the delegated flight before starting a paid native roll.
            TakeManualHelm();
            rollThreats.Clear();
            foreach (var bolt in bolts) if (bolt.Hostile)
                rollThreats.Add(new PerfectRollThreat(bolt.Id,bolt.Position,bolt.Velocity,bolt.Life));
            foreach (var missile in missiles) if (missile.Hostile && missile.Seeker && missile.State.Alive)
                rollThreats.Add(new PerfectRollThreat(missile.Id,missile.State.Position,missile.State.Velocity,
                    tuning.MissileLifetimeSeconds-missile.State.Age));
            int before = perfectRoll.Serial;
            if (!perfectRoll.TryRoll(Flight,direction,rollThreats)) return;
            sound.PlayRoll();Rumble(RumbleState.Cue.Roll);
            foreach(var enemy in enemies)if(enemy.Combat.ShakeOff()){Message("Grappler shaken off — stunned");enemy.Pilot.BreakLock();}
            if (perfectRoll.Serial != before)
            {
                combatFeedback.PerfectRoll(); FeelPerfectRoll(); sound.PlayPerfectRoll(); Message("PERFECT ROLL — evasion restored");
            }
        }

        // The gold fighter is authored from its lowest point. Restore the drone's
        // centre before scaling, so the pilot, role cues and wreck all share one pivot.
        internal static GameObject MountFighter(GameObject fighter)
        {
            var hull = new GameObject("Fighter hull") { layer = fighter.layer };
            fighter.transform.SetParent(hull.transform, false);
            fighter.transform.localPosition = new Vector3(0, -.43f, .03f);
            return hull;
        }

        void SpawnWave(EnemyRole[] specifiedRoles=null)
        {
            foldTravel = Vector3.zero;
            cockpitTargets.ClearWave();
            ReleaseBlastHulls();
            foreach(var enemy in enemies){enemy.RoleVisual?.Dispose();Destroy(enemy.Visual.gameObject);}
            enemies.Clear();
            TryGetComponent<FirstContact.NightShiftModels>(out var night);
            var roles=specifiedRoles??waveState.CurrentRoles;
            for(int i=0;i<roles.Length;i++)
            {
                bool replaced = NightShiftReview.TryCreate("dogfight.fighter", null, out var fighter);
                var state = new EnemyRoleState(roles[i], tuning);
                bool tripo = useTripoHulls && !replaced &&
                    !(state.Role == EnemyRole.Fighter && night != null && night.Has("dogfight.fighter"));
                var obj = tripo ? tripoHulls.Create(state.Role) : replaced
                    ? MountFighter(fighter)
                    : dronePrefab != null ? Instantiate(dronePrefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
                // All hulls face -Z at the same pilot pivot and retain the 3x visual scale.
                if (!tripo && !replaced && night != null && dronePrefab != null && roles[i] == EnemyRole.Fighter)
                    night.Apply("dogfight.fighter", obj.transform, new Vector3(0, -.43f, .03f),
                        0, obj.GetComponentsInChildren<MeshRenderer>(true));
                obj.name=(tripo ? "TRIPO " : "LAB PLACEHOLDER ")+roles[i]+" "+(enemySequence+1);obj.transform.localScale=Vector3.one*3;
                foreach(var collider in obj.GetComponentsInChildren<Collider>())Destroy(collider);
                var pilot=new RolePilotState(i,state,tuning);pilot.Reset(Flight.Position);
                if (specifiedRoles == null && (state.Role == EnemyRole.Fighter || state.Role == EnemyRole.Racer))
                    pilot.Pilot.StartAttackRun(Flight, state.Role == EnemyRole.Racer);
                var view=new EnemyView{Id="wraith-"+enemySequence,CombatId=enemySequence++,Combat=state,
                    Pilot=pilot.Pilot,RolePilot=pilot,Position=pilot.Position,Visual=obj.transform};
                view.Visual.SetPositionAndRotation(view.Position,pilot.Rotation*Quaternion.Euler(0,180,0));
                view.RoleVisual=new EnemyRoleVisual();view.RoleVisual.Setup(view.Visual,state.Role,tuning,tripo);
                enemies.Add(view);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (view.CombatId == 0 && (replaced || dronePrefab != null) && SlotPhoto.Wants("dogfight.fighter"))
                    photoFighter = (view, replaced);
#endif
            }
            if(tuning.EnableEnemyRoles)
            {
                var role=roles[roles.Length-1];if(waveState.Index==waveState.Count-1)role=roles[0];
                Message("WAVE "+(waveState.Index+1)+" / "+waveState.Count+" — "+enemies.Find(e=>e.Combat.Role==role).Combat.Hint);
                sound.PlayEnemyRole(role);
            }
        }

        bool CombatQaFixture(string action)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(action=="comeback"){fixtureQuiet=true;ClearProjectiles();HitPlayer(DragonSystem.Hull,tuning.MaxSystemHealth,Flight.Position);return true;}
            if(action=="multi"||action=="wave:targets")
            {
                fixtureQuiet=true;fixtureTarget=false;fixtureWaveTargets=true;ClearProjectiles();MouseAimMode=true;aim=Vector2.zero;pointerActive=false;
                if(action=="multi")SpawnWave(new[]{EnemyRole.Fighter,EnemyRole.Fighter,EnemyRole.Fighter});
                return true;
            }
            if(SceneryQaFixture(action))return true;
            if(action=="finisher")
            {
                fixtureQuiet=fixtureTarget=true;SpawnWave(new[]{EnemyRole.Fighter});ClearProjectiles();
                enemies[0].Combat.ApplyDamage(WeaponKind.Environment,enemies[0].Health*(1-tuning.FinisherHealthFraction*.8f));
                return true;
            }
            if(action.StartsWith("role:"))
            {
                if(System.Enum.TryParse<EnemyRole>(action.Substring(5),out var role))
                {fixtureQuiet=true;fixtureTarget=role!=EnemyRole.Grappler;SpawnWave(new[]{role});ClearProjectiles();MouseAimMode=true;aim=Vector2.zero;pointerActive=false;}
                return true;
            }
            if (action == "upgrades:off" || action == "upgrades:on")
            {
                bool enabled = action.EndsWith(":on");
                tuning.EnablePerfectRoll=tuning.EnableEnemyRoles=tuning.EnableClawFinisher=tuning.EnableWingman=
                    tuning.EnableRockWeapons=tuning.EnableMultiTargetBreath=tuning.EnableRepairCode=tuning.EnableComeback=enabled;
                tuning.EnableIndependentBank=enabled;
                // All off must still be the encounter as it played before any of this work.
                SetFeelSwitches(enabled);
                RestartEncounter(); qaCondition=action; return true;
            }
            if (action == "feel:off" || action == "feel:on")
            {
                SetFeelSwitches(action.EndsWith(":on"));
                RestartEncounter(); qaCondition=action; return true;
            }
            if (action == "perfect:bolt" || action == "perfect:early" || action == "perfect:missile")
            {
                fixtureQuiet=true; ClearProjectiles();
                float seconds=action=="perfect:early"?tuning.PerfectRollWindow*3:tuning.PerfectRollWindow*.85f;
                float speed=action=="perfect:missile"?tuning.MissileSpeed:210f;
                Vector3 origin=Flight.Position+Flight.Forward*(speed+Flight.Speed)*seconds;
                if(action=="perfect:missile")AddMissile(origin,-Flight.Forward,"dragon",true);
                else SpawnBolt(origin,-Flight.Forward*speed,true,18);
                return true;
            }
#endif
            return false;
        }
    }
}
