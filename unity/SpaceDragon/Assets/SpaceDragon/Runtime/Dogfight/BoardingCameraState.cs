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
        /// <summary>On, with CalmAim: the camera goes round the suit no faster than SwingLimit, on the way out, back and
        /// over to the dragon. Off: PERIGEE's seat, which cut straight across when the suit turned back at the enemy and
        /// whipped the view round at 350°/s and more.</summary>
        public bool CalmSwing = true;
        /// <summary>Keep the player-controlled flyer close, with the flight path visible over their shoulders.</summary>
        public bool CloseFollow;
        public float CloseDistance = 3.5f;
        public static float FlightSeat(float height) => Mathf.Clamp(1.82f * height, 1.38f, 3.14f);
        const float CloseHandoffResponse = 12f, ClosePitch = 7f;
        const float TetherAimResponse = 12f, TetherFrameLimit = 20f * Mathf.Deg2Rad;
        const float HatchDepartureDegreesPerSecond = 125f;
        const float HatchAimResponse = 13f, HatchFrameLimit = 17f * Mathf.Deg2Rad;
        /// <summary>The fastest the camera circles the suit (deg/s), and how firmly it starts and stops (1/s).</summary>
        public float SwingLimit = 100f, SwingResponse = 6f;
        const float SteepestView = 70f;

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
        Vector3 riding, coast; // the seat from the chase camera, and how fast it was moving
        Vector2 way, wayVelocity; // degrees round the suit and above it
        float reach, reachVelocity, flightFraming, framingVelocity;
        Vector3 tetherLook, tetherLookVelocity;
        Vector3 hatchLook, hatchLookVelocity;
        /// <summary>How far the camera's aim has moved from the chase view to the member's, 0 to 1.</summary>
        public float Aim { get; private set; }

        public void Tick(float dt, ChaseCameraState chase, BoardingState boarding, bool snap = false, bool reducedMotion = false,
            Vector3? memberFocus = null, Vector3? workSeat = null, Vector3? tetherDestination = null,
            Vector3? hatchDestination = null)
        {
            if (chase == null || boarding == null || !FlightState.Finite(dt) || dt < 0) return;
            // Stay on the receiving rails until the suit has cleared the doors.
            bool transfer = boarding.UseHatch && CloseFollow;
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
                bool newcomer = !hasMember;
                if (!hasMember || snap) { seat = seatTarget; look = lookTarget; hasMember = true; }
                else if (dt > 0)
                {
                    seat = ChaseCameraState.Follow(seat, previousSeatTarget, seatTarget, FollowResponse, dt);
                    look = ChaseCameraState.Follow(look, previousLookTarget, lookTarget, LookResponse, dt);
                }
                previousSeatTarget = seatTarget; previousLookTarget = lookTarget;
                if (Circles(memberFocus)) Circle(dt, chase, boarding, newcomer || snap, memberFocus.Value, workSeat, reducedMotion);
            }
            else hasMember = false;

            if (snap || !SmoothHandoff || reducedMotion) { Weight = lead = target; weightVelocity = leadVelocity = 0; }
            else if (dt > 0)
            {
                // Two critically damped springs in a row: no overshoot past either view, the same path at any frame
                // rate, and the camera's acceleration eases in too, so the start of a handoff has no kick.
                float handoff = CalmAim && memberFocus.HasValue && target < Weight ? HomeResponse : HandoffResponse;
                // The new cradle holds the seat until the shutters seal. Speed
                // up only the empty return so chase settles before the next roll.
                if (transfer && target == 0) handoff *= 1.4f;
                if (CloseFollow && Circles(memberFocus) && target > 0) handoff = transfer ? 12.5f : CloseHandoffResponse;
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
                float aimTarget = boarding.Outside ? 1 : 0, rate = boarding.Outside ? (transfer ? 14f : AimOutResponse) : AimHomeResponse;
                if (snap || reducedMotion || !SmoothHandoff) { aim = aimLead = aimTarget; aimVelocity = aimLeadVelocity = 0; }
                else if (dt > 0)
                {
                    aimLead = Spring(aimLead, ref aimLeadVelocity, aimTarget, rate, dt);
                    aim = Mathf.Clamp01(Spring(aim, ref aimVelocity, aimLead, rate, dt));
                }
                Aim = aim;
                // Round the suit, not straight across, so the handoff can't pass close by it or through the dragon.
                if (CalmSwing && Weight > 0)
                {
                    Position = focus + Round(chase.Position - focus, seat - focus, Weight);
                    // A dragon that comes up from behind passes under this seat. Give it about eight metres.
                    Vector3 clear = Position - chase.Anchor;
                    float metres = clear.magnitude, near = Mathf.Max(0, 1 - metres / 12);
                    Vector3 clearance = metres > 1e-3f ? clear / metres * (9 * near * near * Weight) : Vector3.zero;
                    if (CloseFollow)
                    {
                        // A close seat can cross directly under the hatch at speed. Arc below it as
                        // the camera drops, instead of swinging the view around the dragon's centre.
                        Vector3 behind = (Position - focus).normalized - chase.Rotation * Vector3.up * (2 * Weight);
                        clearance = Vector3.Lerp(clearance, behind * (9 * Weight * (1 - Weight)), flightFraming);
                    }
                    if (transfer)
                    {
                        // Pass beside and below the tail for a clear look into the bay.
                        // Close-up camera offsets are already outside the hull.
                        float around = 4 * Weight * (1 - Weight);
                        clearance = chase.Rotation * new Vector3(1.05f, -1.75f, 0) * (around * (1 - Weight));
                    }
                    Position += clearance;
                }
                Vector3 direction = focus - Position;
                Quaternion memberView = direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction, Vector3.up) : chase.Rotation;
                // Lift the view slightly over the helmet in flight. Ease back onto the hands at the latch.
                if (CloseFollow && CalmSwing) memberView *= Quaternion.AngleAxis(-ClosePitch * flightFraming * Weight, Vector3.right);
                if (transfer && CalmSwing)
                {
                    memberView = FrameTether(dt, boarding, memberView, direction, tetherDestination, snap, reducedMotion);
                    memberView = FrameHatch(dt, boarding, memberView, direction, hatchDestination, snap, reducedMotion);
                }
                Quaternion framed = Quaternion.Slerp(chase.Rotation, memberView, aim);
                // As the hatch and suit separate, the shared aim can turn faster
                // than either subject alone. Bound that final turn in real time.
                bool leavingBay = transfer && wasOutside && hatchDestination.HasValue &&
                    boarding.Phase == BoardingPhase.Deploying && !snap && !reducedMotion && CalmSwing;
                Rotation = leavingBay
                    ? Quaternion.RotateTowards(Rotation, framed, HatchDepartureDegreesPerSecond * dt)
                    : framed;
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

        Quaternion FrameTether(float dt, BoardingState boarding, Quaternion memberView, Vector3 toSuit,
            Vector3? destination, bool snap, bool reducedMotion)
        {
            Vector3 forward = memberView * Vector3.forward;
            Vector3 correction = Vector3.zero;
            if (!reducedMotion && boarding.Phase == BoardingPhase.Flying && boarding.Tethered && destination.HasValue)
            {
                // Share the frame with the deck as the line tightens, with a fixed angular margin for the suit.
                // Pull already eases in; the camera also filters the moving endpoint and the handoff to the deck view.
                Vector3 suit = toSuit.normalized, deck = (destination.Value - Position).normalized;
                Vector3 aimAt = Vector3.RotateTowards(suit, deck, TetherFrameLimit, 0);
                correction = (aimAt - forward) * Mathf.SmoothStep(0, 1, boarding.Pull);
            }
            if (reducedMotion || snap) { tetherLook = correction; tetherLookVelocity = Vector3.zero; }
            else if (dt > 0) tetherLook = Spring(tetherLook, ref tetherLookVelocity, correction, TetherAimResponse, dt);
            if (tetherLook.sqrMagnitude < 1e-8f || toSuit.sqrMagnitude < 1e-6f) return memberView;
            Vector3 view = Vector3.RotateTowards(toSuit.normalized, (forward + tetherLook).normalized, TetherFrameLimit, 0);
            return Quaternion.LookRotation(view, Vector3.up);
        }

        Quaternion FrameHatch(float dt, BoardingState boarding, Quaternion memberView, Vector3 toSuit,
            Vector3? hatch, bool snap, bool reducedMotion)
        {
            Vector3 correction = Vector3.zero;
            if (!reducedMotion && hatch.HasValue && boarding.ShowTransfer && toSuit.sqrMagnitude > 1e-6f)
            {
                // Start before the doors have finished opening and keep half of the frame for the flyer.
                // As the two subjects come together, their angular separation closes on its own.
                Vector3 toHatch = hatch.Value - Position;
                float near = BoardingState.Ramp(7, 3, (toHatch - toSuit).magnitude);
                float weight = near * Mathf.Lerp(.35f, 1, boarding.Door);
                Vector3 suitView = toSuit.normalized, portView = toHatch.normalized;
                Vector3 shared = Vector3.RotateTowards(suitView, (suitView + portView).normalized, HatchFrameLimit, 0);
                correction = (shared - memberView * Vector3.forward) * weight;
            }
            if (reducedMotion || snap) { hatchLook = correction; hatchLookVelocity = Vector3.zero; }
            else if (dt > 0) hatchLook = Spring(hatchLook, ref hatchLookVelocity, correction, HatchAimResponse, dt);
            if (hatchLook.sqrMagnitude < 1e-8f || toSuit.sqrMagnitude < 1e-6f) return memberView;
            Vector3 view = Vector3.RotateTowards(toSuit.normalized,
                (memberView * Vector3.forward + hatchLook).normalized, HatchFrameLimit, 0);
            return Quaternion.LookRotation(view, Vector3.up);
        }

        bool Circles(Vector3? memberFocus) => CalmSwing && CalmAim && memberFocus.HasValue;

        /// <summary>The seat behind the suit, kept as a direction from the suit and a distance, so its speed round the suit can be limited.</summary>
        void Circle(float dt, ChaseCameraState chase, BoardingState boarding, bool snap, Vector3 focus, Vector3? workSeat, bool reducedSeat)
        {
            if (!boarding.Outside)
            {
                // Aboard: the last seat rides along with the chase camera and comes to rest there.
                coast *= Mathf.Exp(-FollowResponse * dt); riding += coast * dt;
                seat = chase.Position + riding;
                return;
            }
            // Coming home, lean towards the dragon's own course. A suit that waits for a dragon coming up from behind
            // hardly moves, so its own course says nothing, and this is the way the chase view looks anyway.
            bool home = boarding.Phase == BoardingPhase.Returning || boarding.Phase == BoardingPhase.Boarding;
            Vector3 course = home ? boarding.Velocity + chase.Rotation * Vector3.forward * 15 : boarding.Facing;
            course = course.sqrMagnitude > 1e-4f ? course.normalized : boarding.Facing;
            // Keep a constant distance even at return speed. Only widen when the suit reaches the hatch.
            bool following = CloseFollow && boarding.Phase != BoardingPhase.Boarding && !workSeat.HasValue;
            // Look down the line of the suit, raised just enough to see past
            // the boots. The camera trails a taut line without rolling the horizon.
            bool prone = CloseFollow && boarding.UseHatch;
            Vector3 above = prone ? Vector3.up - course * course.y : Vector3.up;
            if (prone) above = above * .74f + Vector3.Cross(Vector3.up, course) * .57f;
            float trail = prone && !reducedSeat ? 1 + .13f * boarding.Yank : 1;
            Vector3 place = following ? (above - course * (prone ? 2.05f : 3.4f)).normalized * (CloseDistance * trail) :
                workSeat ?? (Vector3.up * 5 - course * FollowDistance - boarding.Velocity / FollowResponse);
            if (CloseFollow)
            {
                float framing = following && boarding.Phase != BoardingPhase.Dismantling ? 1 : 0;
                if (home) framing *= Mathf.Clamp01(((focus - chase.Anchor).magnitude - boarding.Tuning.BoardRange) / 24f);
                if (snap) { flightFraming = framing; framingVelocity = 0; }
                else flightFraming = Spring(flightFraming, ref framingVelocity, framing, SwingResponse, dt);
            }
            float level = Mathf.Sqrt(place.x * place.x + place.z * place.z);
            // Flying straight up or down, stay on the side the camera is on already.
            var to = new Vector2(level > (prone ? .12f : 1f) || snap ? Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg : way.x,
                Mathf.Clamp(Mathf.Atan2(place.y, level) * Mathf.Rad2Deg, -SteepestView, SteepestView));
            if (snap) { way = to; reach = place.magnitude; wayVelocity = Vector2.zero; reachVelocity = 0; }
            else if (dt > 0)
            {
                var left = new Vector2(Mathf.DeltaAngle(way.x, to.x), to.y - way.y);
                // Almost opposite, either way round is as short. Keep going the way it already goes.
                if (Mathf.Abs(left.x) > 135 && Mathf.Abs(wayVelocity.x) > 5 && left.x * wayVelocity.x < 0) left.x -= 360 * Mathf.Sign(left.x);
                // A critically damped spring pulled from this far runs at exactly the limit.
                Vector2 from = Vector2.ClampMagnitude(left, 2 * SwingLimit / SwingResponse) * -1;
                float x = wayVelocity.x, y = wayVelocity.y;
                way += new Vector2(Spring(from.x, ref x, 0, SwingResponse, dt), Spring(from.y, ref y, 0, SwingResponse, dt)) - from;
                wayVelocity = new Vector2(x, y);
                reach = Spring(reach, ref reachVelocity, place.magnitude, SwingResponse, dt);
            }
            seat = (CloseFollow ? focus : boarding.Position) + Quaternion.Euler(-way.y, way.x, 0) * Vector3.forward * reach;
            Vector3 fromChase = seat - chase.Position;
            coast = !snap && dt > 0 ? (fromChase - riding) / dt : Vector3.zero;
            riding = fromChase;
        }

        /// <summary>Part of the way round the suit, from the chase camera's place to the member's seat. When the two are
        /// nearly opposite the way leans over the top, so it can't flip from one side of the suit to the other.</summary>
        static Vector3 Round(Vector3 chase, Vector3 member, float weight)
        {
            float a = chase.magnitude, b = member.magnitude, rest = 1 - weight;
            if (a < 1e-3f || b < 1e-3f) return Vector3.Lerp(chase, member, weight);
            Vector3 from = chase / a, to = member / b;
            float opposite = Mathf.Max(0, -Vector3.Dot(from, to));
            Vector3 middle = (from + to + Vector3.up * (opposite * opposite)).normalized;
            return (from * (rest * rest) + middle * (2 * weight * rest) + to * (weight * weight)).normalized * Mathf.Lerp(a, b, weight);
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
