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

        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        public float FieldOfView { get; private set; } = 61f;
        /// <summary>0 shows the dragon's chase view, 1 the member's follow view.</summary>
        public float Weight { get; private set; }
        public bool OnMember => Weight > .5f;

        Vector3 seat, look, previousSeatTarget, previousLookTarget, aboardSeat, aboardLook;
        float lead, leadVelocity, weightVelocity;
        bool hasMember;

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
                lead = Spring(lead, ref leadVelocity, target, HandoffResponse, dt);
                Weight = Mathf.Clamp01(Spring(Weight, ref weightVelocity, lead, HandoffResponse, dt));
            }
            if (!hasMember) { Weight = lead = 0; weightVelocity = leadVelocity = 0; }

            Position = Vector3.Lerp(chase.Position, seat, Weight);
            // During the return the camera is already moving towards the
            // dragon. Looking from the old seat loses the suit below frame.
            // Keep tracking from the blended seat until the hatch is close.
            Vector3 direction = memberFocus.HasValue ? memberFocus.Value - Position : look - seat;
            Quaternion memberView = direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction, Vector3.up) : chase.Rotation;
            // The hatch is underneath the dragon. Unwind the aim later than
            // the seat on the way in so the suit stays above the lower edge.
            bool comingHome = boarding.Phase == BoardingPhase.Boarding || !boarding.Outside;
            float aimWeight = memberFocus.HasValue ? 1 - Mathf.Pow(1 - Weight, comingHome ? 20 : 4) : Weight;
            Rotation = Quaternion.Slerp(chase.Rotation, memberView, aimWeight);
            FieldOfView = Mathf.Lerp(chase.FieldOfView, MemberLens, Weight);
        }

        static float Spring(float value, ref float velocity, float target, float rate, float dt)
        {
            float offset = value - target, decay = Mathf.Exp(-rate * dt), carry = (velocity + rate * offset) * dt;
            velocity = (velocity - rate * carry) * decay;
            return target + (offset + carry) * decay;
        }
    }
}
