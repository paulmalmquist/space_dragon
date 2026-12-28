using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// SD-164: the camera follows the family member out of the dragon and back. The dragon's chase camera keeps
    /// running the whole time; this blends from its view to a follow view behind the member and back again.
    /// The blend weight is a critically damped spring, and the member view uses the chase camera's exact
    /// follow, so the handoff never snaps at any frame rate. Presentation only: no game state lives here.
    /// </summary>
    public sealed class BoardingCameraState
    {
        public const float FollowDistance = 5.5f, FollowHeight = 1.8f, LookAhead = 14f, MemberLens = 58f;
        public const float FollowResponse = 6f, LookResponse = 8f;
        /// <summary>How quickly the view moves between the dragon and the member (1/s), per stage. About a second to settle.</summary>
        public float HandoffResponse = 8f;
        /// <summary>On: the spring above. Off: the old cut, kept only so the meter can show what a snap looks like.</summary>
        public bool SmoothHandoff = true;
        /// <summary>When the camera is given the visible suit to look at: how quickly the aim swings onto it as the member
        /// leaves (1/s), and how slowly it lets go of the hatch once they're back aboard. Both are two springs in a row,
        /// like the handoff, so the turn starts and stops gently. About 0.6 s out and 1.6 s home.</summary>
        public float AimOutResponse = 14f, AimHomeResponse = 5f;
        /// <summary>How quickly the aim moves from where the suit was to the hatch it just closed behind (1/s).</summary>
        public float FocusSettleResponse = 6f;
        /// <summary>With the aim above, the seat goes back to the dragon at this rate (1/s) instead of HandoffResponse.
        /// The camera circles the suit as it goes, so a slower seat is a slower turn.</summary>
        public float HomeResponse = 5f;
        /// <summary>On (PERIGEE, December 28): the aim above. Off: METEOR's aim, which held the suit until the
        /// last tenth of the handoff and then turned at up to 135°/s, and jumped when the suit snapped into the hatch.</summary>
        public bool CalmAim = true;

        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        public float FieldOfView { get; private set; } = 61f;
        /// <summary>0 shows the dragon's chase view, 1 the member's follow view.</summary>
        public float Weight { get; private set; }
        public bool OnMember => Weight > .5f;

        Vector3 seat, look, previousSeatTarget, previousLookTarget, aboardSeat, aboardLook;
        float lead, leadVelocity, weightVelocity, aim, aimVelocity, aimLead, aimLeadVelocity;
        Vector3 focusFromChase, focusFromChaseVelocity, focusCorrection, focusCorrectionVelocity;
        bool hasMember, hadFocus, wasOutside;
        /// <summary>How far the camera's aim has moved from the chase view to the member's, 0 to 1.</summary>
        public float Aim { get; private set; }

        public void Tick(float dt, ChaseCameraState chase, BoardingState boarding, bool snap = false, bool reducedMotion = false,
            Vector3? memberFocus = null)
        {
            if (chase == null || boarding == null || !FlightState.Finite(dt) || dt < 0) return;
            float target = boarding.FollowMember ? 1 : 0;
            if (boarding.Outside || (hasMember && Weight > 1e-6f))
            {
                // Outside: sit behind the member. Back aboard: the last member view rides along with the chase
                // camera while the blend finishes, so the end of the handoff can't jump.
                Vector3 facing = boarding.Facing, seatTarget = boarding.Position - facing * FollowDistance +
                    Vector3.up * (memberFocus.HasValue ? 5f : FollowHeight);
                Vector3 lookTarget = boarding.Position + facing * LookAhead;
                if (boarding.Outside) { aboardSeat = seatTarget - chase.Position; aboardLook = lookTarget - chase.Position; }
                else { seatTarget = chase.Position + aboardSeat; lookTarget = chase.Position + aboardLook; }
                if (!hasMember || snap) { seat = seatTarget; look = lookTarget; hasMember = true; }
                else if (dt > 0)
                {
                    seat = ChaseCameraState.Follow(seat, previousSeatTarget, seatTarget, FollowResponse, dt);
                    look = ChaseCameraState.Follow(look, previousLookTarget, lookTarget, LookResponse, dt);
                }
                previousSeatTarget = seatTarget; previousLookTarget = lookTarget;
            }
            else hasMember = false;

            if (snap || !SmoothHandoff || reducedMotion) { Weight = lead = target; weightVelocity = leadVelocity = 0; }
            else if (dt > 0)
            {
                // Two critically damped springs in a row: no overshoot past either view, the same path at any frame
                // rate, and the camera's acceleration eases in too, so the start of a handoff has no kick.
                float handoff = CalmAim && memberFocus.HasValue && target < Weight ? HomeResponse : HandoffResponse;
                lead = Spring(lead, ref leadVelocity, target, handoff, dt);
                Weight = Mathf.Clamp01(Spring(Weight, ref weightVelocity, lead, handoff, dt));
            }
            if (!hasMember) { Weight = lead = 0; weightVelocity = leadVelocity = 0; }

            Position = Vector3.Lerp(chase.Position, seat, Weight);
            if (memberFocus.HasValue && CalmAim)
            {
                // The suit jumps the last few tenths of a metre into the hatch in one frame when it's aboard. Carry
                // that jump as an offset that eases away, measured from the chase camera so the dragon's own speed
                // over the frame doesn't count as a jump.
                Vector3 focus = memberFocus.Value;
                if (hadFocus && wasOutside && !boarding.Outside && !snap)
                {
                    // Keep the aim's speed as well as its place: the suit was still closing on the hatch.
                    focusCorrection = chase.Position + focusFromChase + focusFromChaseVelocity * dt - focus;
                    focusCorrectionVelocity = focusFromChaseVelocity;
                }
                else if (snap || reducedMotion) { focusCorrection = focusCorrectionVelocity = Vector3.zero; }
                else if (dt > 0) focusCorrection = Spring(focusCorrection, ref focusCorrectionVelocity, Vector3.zero, FocusSettleResponse, dt);
                focus += focusCorrection;
                Vector3 fromChase = focus - chase.Position;
                focusFromChaseVelocity = hadFocus && dt > 0 && !snap ? (fromChase - focusFromChase) / dt : Vector3.zero;
                focusFromChase = fromChase; hadFocus = true;

                // Out: swing onto the suit a little ahead of the seat, so they're in frame as they leave. Home: keep
                // the suit in frame while the seat goes back, then let go of the hatch slowly once they're aboard.
                float aimTarget = boarding.Outside ? 1 : 0, rate = boarding.Outside ? AimOutResponse : AimHomeResponse;
                if (snap || reducedMotion || !SmoothHandoff) { aim = aimLead = aimTarget; aimVelocity = aimLeadVelocity = 0; }
                else if (dt > 0)
                {
                    aimLead = Spring(aimLead, ref aimLeadVelocity, aimTarget, rate, dt);
                    aim = Mathf.Clamp01(Spring(aim, ref aimVelocity, aimLead, rate, dt));
                }
                Aim = aim;
                Vector3 direction = focus - Position;
                Quaternion memberView = direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction, Vector3.up) : chase.Rotation;
                Rotation = Quaternion.Slerp(chase.Rotation, memberView, aim);
            }
            else
            {
                hadFocus = false; aim = aimLead = Weight; aimVelocity = aimLeadVelocity = 0;
                // During the return the camera is already moving towards the
                // dragon. Looking from the old seat loses the suit below frame.
                // Keep tracking from the blended seat until the hatch is close.
                Vector3 direction = memberFocus.HasValue ? memberFocus.Value - Position : look - seat;
                Quaternion memberView = direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction, Vector3.up) : chase.Rotation;
                // The hatch is underneath the dragon. Unwind the aim later than
                // the seat on the way in so the suit stays above the lower edge.
                bool comingHome = boarding.Phase == BoardingPhase.Boarding || !boarding.Outside;
                Aim = memberFocus.HasValue ? 1 - Mathf.Pow(1 - Weight, comingHome ? 20 : 4) : Weight;
                Rotation = Quaternion.Slerp(chase.Rotation, memberView, Aim);
            }
            wasOutside = boarding.Outside;
            FieldOfView = Mathf.Lerp(chase.FieldOfView, MemberLens, Weight);
        }

        static Vector3 Spring(Vector3 value, ref Vector3 velocity, Vector3 target, float rate, float dt)
        {
            float x = velocity.x, y = velocity.y, z = velocity.z;
            var result = new Vector3(Spring(value.x, ref x, target.x, rate, dt), Spring(value.y, ref y, target.y, rate, dt), Spring(value.z, ref z, target.z, rate, dt));
            velocity = new Vector3(x, y, z);
            return result;
        }

        static float Spring(float value, ref float velocity, float target, float rate, float dt)
        {
            float offset = value - target, decay = Mathf.Exp(-rate * dt), carry = (velocity + rate * offset) * dt;
            velocity = (velocity - rate * carry) * decay;
            return target + (offset + carry) * decay;
        }
    }
}
