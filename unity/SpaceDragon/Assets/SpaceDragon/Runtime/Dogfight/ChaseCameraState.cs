using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SpaceDragon.Dogfight.Tests")]

namespace SpaceDragon.Dogfight
{
    /// <summary>Follow the moving gameplay frame before damping; speed must not add trailing lag.</summary>
    public sealed class ChaseCameraState
    {
        // Ship framing: larger in view without scaling the actor or hit shapes.
        public const float CruiseDistance = 6.95f, CruiseHeight = 2.62f, Shoulder = .92f;
        public const float LookAhead = 42f, LookHeight = 1.2f;
        const float CruiseLens = 61f, AimLens = 40f, LensResponse = 7f;
        const float AimResponse = 12f, AimSetback = 4.5f;
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        public float FieldOfView { get; private set; } = CruiseLens;
        public Vector3 Anchor { get; private set; }
        /// <summary>Radians the camera leans about its view axis: part of the ship's bank,
        /// and a gentle sway through a barrel roll. The horizon stays mostly steady.</summary>
        public float Lean { get; private set; }
        // Presentation only (SD-155). The encounter copies these from DogfightTuning.
        public bool LeanEnabled = true;
        public float BankFollow = .3f, RollSway = .2f, LeanResponse = 7f;
        /// <summary>Presentation only. On: the follow solves the lag exactly for a target that moved in a
        /// straight line during the frame, so uneven frames don't change how far the camera trails and the
        /// view doesn't shake. Off: the older per-frame blend. Copied from DogfightTuning.EnableExactCameraFollow.</summary>
        public bool ExactFollow = true;
        public bool SmoothAimZoom = true;
        // Heavier follow on turns: the camera trails the ship's turn a little and catches up.
        public const float TurnResponse = 6f, LookResponse = 8f;
        Vector3 followPosition, look, up = Vector3.up, previousAnchor, previousSeat, previousAim;
        float leanVelocity, aimZoom, aimZoomVelocity, aimSetback, aimSetbackVelocity, speedLens = CruiseLens;
        bool hasAnchor;
        public void Tick(float dt, FlightState flight, bool snap=false, bool zoom=false, bool reducedMotion=false, Vector3? wreckAnchor=null)
        {
            if(flight==null||float.IsNaN(dt)||float.IsInfinity(dt)||dt<0)return;
            Anchor=wreckAnchor??(flight.Position-flight.RollOffset);
            snap|=!hasAnchor;
            if(!snap&&dt>0){Vector3 delta=Anchor-previousAnchor;followPosition+=delta;look+=delta;previousSeat+=delta;previousAim+=delta;}
            if(snap||dt>0){previousAnchor=Anchor;hasAnchor=true;}
            float normal=Mathf.InverseLerp(54,88,flight.Speed),boost=Mathf.InverseLerp(88,148,flight.Speed);
            float setback=reducedMotion?0:.4f*normal+.7f*boost;
            float response=snap?1:1-Mathf.Exp(-TurnResponse*dt);
            Vector3 seat=Anchor-flight.Forward*(CruiseDistance+setback)+flight.Up*CruiseHeight
                +flight.Rotation*Vector3.right*(wreckAnchor.HasValue ? 0 : Shoulder);
            Vector3 aim=Anchor+flight.Forward*LookAhead+flight.Up*LookHeight;
            if(snap){followPosition=seat;look=aim;}
            else if(ExactFollow&&dt>0){followPosition=Follow(followPosition,previousSeat,seat,TurnResponse,dt);look=Follow(look,previousAim,aim,LookResponse,dt);}
            else{followPosition=Vector3.Lerp(followPosition,seat,response);look=Vector3.Lerp(look,aim,1-Mathf.Exp(-LookResponse*dt));}
            if(snap||dt>0){previousSeat=seat;previousAim=aim;}
            up=Vector3.Lerp(up,flight.Up,response).normalized;
            UpdateLean(dt,flight,snap,reducedMotion||wreckAnchor.HasValue);
            Rotation=Quaternion.LookRotation(look-followPosition,up)*Quaternion.AngleAxis(Lean*Mathf.Rad2Deg,Vector3.forward);
            UpdateLens(dt, snap, zoom, reducedMotion, reducedMotion ? CruiseLens : CruiseLens + 5 * normal + 8 * boost);
        }

        void UpdateLens(float dt, bool snap, bool zoom, bool reducedMotion, float speedLensTarget)
        {
            Position = followPosition;
            float response = snap ? 1 : 1 - Mathf.Exp(-LensResponse * dt);
            speedLens = Mathf.Lerp(speedLens, speedLensTarget, response);
            float target = zoom ? 1 : 0;
            float setbackTarget = zoom && !reducedMotion ? AimSetback : 0;
            if (snap || !SmoothAimZoom)
            {
                aimZoom = target;
                aimSetback = SmoothAimZoom ? setbackTarget : 0;
                aimZoomVelocity = aimSetbackVelocity = 0;
            }
            if (!SmoothAimZoom)
            {
                FieldOfView = Mathf.Lerp(FieldOfView, zoom ? AimLens : speedLensTarget, response);
                return;
            }

            aimZoom = FlightState.Spring(aimZoom, ref aimZoomVelocity, target, AimResponse, dt);
            aimSetback = FlightState.Spring(aimSetback, ref aimSetbackVelocity, setbackTarget, AimResponse, dt);
            FieldOfView = Mathf.Lerp(speedLens, AimLens, aimZoom);
            // Move along the same sightline so zoom keeps more of the near ship in frame
            // without pointing the centered reticle somewhere else or changing chase lag.
            Position -= (Rotation * Vector3.forward) * aimSetback;
        }
        /// <summary>Exact first-order follow of a target that moved in a straight line from <paramref name="from"/>
        /// to <paramref name="to"/> over the frame. Two half frames land where one whole frame does.</summary>
        internal static Vector3 Follow(Vector3 current,Vector3 from,Vector3 to,float rate,float dt)
        {
            float decay=Mathf.Exp(-rate*dt),carry=(1-decay)/(rate*dt);
            return to+(current-from)*decay-(to-from)*carry;
        }
        void UpdateLean(float dt,FlightState flight,bool snap,bool still)
        {
            float bank=FlightState.Finite(flight.Bank)?flight.Bank:0,roll=FlightState.Finite(flight.RollAngle)?flight.RollAngle:0;
            // Sine of the roll, not the roll itself: the camera sways and returns, and never follows a full turn.
            float target=still||!LeanEnabled?0:Mathf.Clamp(BankFollow*bank+RollSway*Mathf.Sin(roll),-.5f,.5f);
            if(snap||dt<=0||LeanResponse<=0){if(snap){Lean=target;leanVelocity=0;}return;}
            // Critically damped spring: no overshoot, no wobble, and the same result at any frame rate.
            float offset=Lean-target,decay=Mathf.Exp(-LeanResponse*dt),carry=(leanVelocity+LeanResponse*offset)*dt;
            leanVelocity=(leanVelocity-LeanResponse*carry)*decay;
            Lean=target+(offset+carry)*decay;
        }
    }
}
