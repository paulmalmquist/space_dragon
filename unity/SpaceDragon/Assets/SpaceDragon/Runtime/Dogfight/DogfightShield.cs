using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        public ShieldState Shield { get; } = new ShieldState();
        public MariaRole CabinRole { get; set; } = MariaRole.Leader;
        internal bool CanTrace => Shield.Role==MariaRole.Leader && Shield.MendArc.HasValue;
        internal bool FlyerProtected => boarding!=null && boarding.Outside &&
            Shield.CoversFlyer(Vector3.Distance(boarding.Position,BoardingDragon.From(Flight).Hatch(boarding.Tuning)));
        internal float ShieldPulse { get; private set; }
        internal ShieldArc LastShieldHit { get; private set; }
        internal float MendGlow { get; private set; }
        ShieldDome shieldDome;
        ShieldEmitter emitter;
        float shieldCue;
        bool returningFlyer;

        void ResetShield()
        {
            MariaRole role = string.Equals(PartySidekickId,"maria",System.StringComparison.OrdinalIgnoreCase)
                ? MariaRole.Sidekick : CabinRole;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args,"-mariaSidekick")>=0) role=MariaRole.Sidekick;
            if (System.Array.IndexOf(args,"-noMaria")>=0) role=MariaRole.Absent;
#endif
            Shield.Reset(role);
            returningFlyer=false;
            ShieldPulse = MendGlow = shieldCue = 0;
            if (shieldDome==null) shieldDome = new ShieldDome(transform, model, gameCamera);
            shieldDome.Hide();
            if (emitter==null) emitter = new ShieldEmitter(cabinView.ShieldMount);
            emitter.Reset();
        }

        void ReadShieldFocus(Keyboard k)
        {
            if (!combatArmed || RepairSelectorOpen) return;
            // L2 reserves the directional pad for the shield. Without it the
            // existing throttle and boarding commands retain their meanings.
            var pad = ControllerArmed && controllerActions.Zoom && !controllerActions.RepairSelector
                ? Gamepad.current : null;
            bool front=k!=null && k.commaKey.wasPressedThisFrame;
            bool rear=k!=null && k.periodKey.wasPressedThisFrame;
            bool assist=k!=null && k.hKey.wasPressedThisFrame;
            if (pad!=null)
            {
                controllerActions.Throttle=0;
                front |= pad.dpad.left.wasPressedThisFrame;
                rear |= pad.dpad.right.wasPressedThisFrame;
                if (Shield.Role==MariaRole.Sidekick && pad.dpad.down.wasPressedThisFrame)
                {
                    assist=true;
                    controllerActions.Wingman=false;
                }
            }
            if (front!=rear)
            {
                Shield.Focus(front ? ShieldArc.Front : ShieldArc.Back);
                shieldDome.Impact(front ? Vector3.forward : -Vector3.forward,false,false);
                ShieldPulse=.5f;
                LastShieldHit=front ? ShieldArc.Front : ShieldArc.Back;
                sound.Combat?.RepairClick();
            }
            if (assist && Shield.Role==MariaRole.Sidekick) CallAugment();
        }

        void CallAugment()
        {
            bool away = boarding!=null && boarding.Outside &&
                string.Equals(boarding.Member,"maria",System.StringComparison.OrdinalIgnoreCase);
            if (away || !Shield.TryAugment(Shield.Role==MariaRole.Sidekick))
            {
                Rejection = .4f;
                sound.Combat?.RepairWrong();
                if (!CabinActive)
                    Message(away ? "Maria is outside" : Shield.Cooldown>0 ? "Shield recharging" : "Visit the cabin to recharge the suit");
                return;
            }
            sound.Combat?.ShieldUp();
            Rumble(RumbleState.Cue.HitTaken,.22f);
        }

        void MendPoint(int vertex)
        {
            int before=Shield.Mends;
            if (!Shield.Trace(vertex))
            {
                Rejection=.25f;
                sound.Combat?.RepairWrong();
                return;
            }
            Rejection=0;
            if (before!=Shield.Mends) CompleteMend();
            else sound.Combat?.TuneStep(Shield.Progress+1);
        }

        void CompleteMend()
        {
            MendGlow=1.25f;
            sound.Combat?.RepairDone();
        }

        void TickShield(float dt)
        {
            bool was=Shield.Augmented;
            int mends=Shield.Mends;
            bool outside=boarding!=null && boarding.Outside;
            if (returningFlyer && !outside && !CabinActive)
                Shield.RechargeOnReturn();
            returningFlyer=outside;
            Shield.Tick(dt,Cabin.Power==3,outside &&
                string.Equals(boarding.Member,"maria",System.StringComparison.OrdinalIgnoreCase));
            if (Shield.Mends!=mends) CompleteMend();
            if (was && !Shield.Augmented) sound.Combat?.ShieldDown();
            shieldCue=Mathf.Max(0,shieldCue-dt);
            MendGlow=Mathf.Max(0,MendGlow-dt);
            ShieldPulse=Mathf.Max(0,ShieldPulse-dt*1.65f);
            sound.Combat?.ShieldHum(Shield.Augmented ? Mathf.Min(1,Shield.AugmentLeft*2) : 0);
        }

        void PresentShield()
        {
            if (Dead || comeback.Active) { shieldDome.Hide(); return; }
            bool cover=FlyerProtected;
            shieldDome.Draw(Flight,Shield,ShieldPulse,elapsed,ReducedMotion,CabinActive,
                cover, cover ? boarding.Position : Vector3.zero,CockpitActive);
            emitter.Pose(AtStation && Cabin.Station==6 && Shield.Role!=MariaRole.Absent,
                Shield.AugmentLeft,MendGlow,elapsed,ReducedMotion);
        }

        bool FlyerIntercept(Vector3 from,Vector3 to,float before,out float t)
        {
            t=0;
            return FlyerProtected && SegmentSphere(from,to,boarding.Position,2.35f,out t) && t<before &&
                Shield.Health(ShieldState.Direction(Quaternion.Inverse(Flight.Rotation)*(Vector3.Lerp(from,to,t)-Flight.Position)))>0;
        }

        float AbsorbHit(Vector3 point,float damage,bool bolt,bool flyer,out bool reflected)
        {
            Vector3 local=Quaternion.Inverse(Flight.Rotation)*(point-Flight.Position);
            var arc=ShieldState.Direction(local);
            float remaining=Shield.Absorb(arc,damage,bolt,out reflected);
            if (remaining>=damage) return remaining;
            ShieldPulse=1;
            LastShieldHit=arc;
            shieldDome.Impact(local,reflected,flyer);
            if (Shield.Health(arc)<=0)
            {
                sound.Combat?.ShieldDown();
                if (CabinActive && remaining<=0) CabinImpact();
            }
            else if (reflected || shieldCue<=0)
            {
                sound.Combat?.ShieldHit(reflected ? 1 : Mathf.Clamp01(damage*.05f));
                shieldCue=.075f;
            }
            return remaining;
        }

        // Convert the intercepted projectile in place. It must travel back
        // through the same obstacles and hit geometry to damage its shooter.
        bool ShieldBolt(Bolt bolt, Vector3 point, bool flyer)
        {
            if (Dead || comeback.Active || comeback.Protected) return false;
            float remainder=AbsorbHit(point,bolt.Damage,true,flyer,out bool reflected);
            if (!reflected)
            {
                if (!flyer && remainder>0) HitPlayer(LocalSystem(point),remainder,point,true);
                return false;
            }
            Vector3 aimAt=bolt.Source;
            if (bolt.Shooter!=null && !bolt.Shooter.Dead)
            {
                aimAt=bolt.Shooter.Position;
                float travel=Vector3.Distance(aimAt,point)/285;
                aimAt+=bolt.Shooter.RolePilot.Velocity*travel;
            }
            Vector3 direction=(aimAt-point).normalized;
            if (direction.sqrMagnitude<.5f) direction=-bolt.Velocity.normalized;
            bolt.Hostile=false;
            bolt.Velocity=direction*285;
            bolt.Life=3;
            bolt.Visual.rotation=Quaternion.LookRotation(direction)*Quaternion.Euler(90,0,0);
            bolt.Visual.GetComponent<Renderer>().sharedMaterial=ProjectileMaterial;
            bolt.Visual.localScale=new Vector3(.31f,1.55f,.31f);
            return true;
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        bool ShieldFixture(string action)
        {
            if (action=="shield:break")
            {
                AbsorbHit(Flight.Position+Flight.Forward*5,Shield.Health(ShieldArc.Front),false,false,out _);
                return true;
            }
            if (action!="shield:volley") return false;
            // The normal bolt resolver owns interception, reflection and damage.
            for (int i=0;i<4;i++)
            {
                float interval=.32f+i*.083f;
                Vector3 delta=(Flight.Forward+Flight.Rotation*new Vector3((i-1.5f)*.13f,.15f,0)).normalized;
                Vector3 origin=Flight.Position+delta*(210*interval);
                SpawnBolt(origin,Flight.Velocity-delta*210,true,12);
            }
            return true;
        }
#endif
    }
}
