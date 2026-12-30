using SpaceDragon.Family;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SpaceDragon.FirstContact.Tests")]

namespace SpaceDragon.FirstContact
{
    /// <summary>Locomotion and flat-screen shoulder camera. No reward or checkpoint ownership.</summary>
    internal sealed class FirstContactPlayer
    {
        // Full input matches the stand-in's authored run in metres per second.
        private const float RunSpeed = 2.275f;
        private const float Acceleration = 20f;
        private const float Braking = 30f;
        private const float BasePitch = 13f;
        private const float Reach = 2.61f;
        private const float Shoulder = .715f;
        private const float LensRadius = .14f;
        private readonly CharacterController body;
        private readonly Camera camera;
        private readonly bool smoothMotion;
        private float pendingSeconds, boomVelocity, sideVelocity;
        private Vector3 followPivot, followVelocity;
        private float lensYaw, lensPitch, yawRate, pitchRate;
        public bool SmoothFollow => smoothMotion && !ReducedMotion && !camera.stereoEnabled;
        private readonly Vector3 spawn;
        private readonly RaycastHit[] cameraHits = new RaycastHit[24];
        private readonly Renderer[] avatar;
        private readonly Bounds? podEnvelope;
        private Vector3 velocity;
        private float verticalSpeed;
        private float yaw;
        private float pitch = BasePitch;
        private float yawCorrection, pitchCorrection;
        private float turnProgress = 1, remainingTurn, turnDuration = .18f;
        private float pivotY;
        private float boom = Reach;
        private float side = Shoulder;
        private bool hidden;
        private Quaternion? objectiveFacing;
        private Vector3? previousEye;
        private Quaternion aimOffset = Quaternion.identity;
        public bool Moving { get; private set; }
        public bool ReducedMotion { get; set; }
        public float FollowHeight { get; set; } = 1.24f;

        public FirstContactPlayer(CharacterController character, Camera gameplayCamera, Transform pod = null,
            Behaviour follower = null, bool smoothMotion = false)
        {
            body = character;
            camera = gameplayCamera;
            this.smoothMotion = smoothMotion;
            spawn = character.transform.position;
            yaw = character.transform.eulerAngles.y;
            lensYaw = yaw;
            lensPitch = pitch;
            pivotY = spawn.y + 1.24f;
            followPivot = spawn + Vector3.up * 1.24f;
            avatar = character.GetComponentsInChildren<Renderer>(true);
            // The licensed follower has its own root. Include it as well as
            // the proxy so the active character always gets the same lens rule.
            if (follower != null)
            {
                var parts = follower.GetComponentsInChildren<Renderer>(true);
                var combined = new Renderer[avatar.Length + parts.Length];
                avatar.CopyTo(combined, 0);
                parts.CopyTo(combined, avatar.Length);
                avatar = combined;
            }
            if (pod != null)
            {
                // The walk collider ends below the opening lid. Reserve its full sweep
                // for the lens so the return view cannot look through the raised panel.
                var envelope = new Bounds(pod.position + Vector3.up * 1.12f, new Vector3(2.13f, 2.24f, 1.285f));
                envelope.Expand(2 * LensRadius);
                podEnvelope = envelope;
            }
        }

        public ContactPositionRestoreResult RestorePosition(Vector3 position)
        {
            var result = ContactSpawnValidation.TryPlace(body, position)
                ? ContactPositionRestoreResult.Restored
                : ContactSpawnValidation.TryPlace(body, spawn)
                    ? ContactPositionRestoreResult.RecoveredToSpawn
                    : ContactPositionRestoreResult.NoSafePosition;
            Stop();
            return result;
        }

        public void Stop()
        {
            pendingSeconds = 0;
            Moving = false;
            verticalSpeed = 0;
            velocity = Vector3.zero;
            HideAvatar(false);
        }

        // Change the steering frame immediately. Only the view eases through
        // the angle, so pressing forward after recenter always travels straight.
        private void Aim(float heading)
        {
            aimOffset = Quaternion.Slerp(Quaternion.identity, aimOffset, remainingTurn);
            if (SmoothFollow && remainingTurn == 0)
            {
                // Start recentering at the displayed angle, including any
                // residual look lag. Input adopts the requested heading below.
                yaw = lensYaw;
                pitch = lensPitch;
            }
            // The scanner frames the projection using its own view. Start
            // the orbit at that actual eye, including its off-axis aim.
            // The same collision sweeps still run throughout the handoff.
            var lens = camera.transform;
            if (previousEye.HasValue && (lens.position - previousEye.Value).sqrMagnitude > .0001f)
            {
                var pivot = body.transform.position;
                pivot.y = pivotY;
                var toPivot = pivot - lens.position;
                if (toPivot.sqrMagnitude > .0001f)
                {
                    var orbit = Quaternion.LookRotation(toPivot);
                    aimOffset = Quaternion.Inverse(orbit) * lens.rotation;
                    yaw = orbit.eulerAngles.y;
                    pitch = Mathf.DeltaAngle(0, orbit.eulerAngles.x);
                    remainingTurn = 0;
                    boom = toPivot.magnitude;
                    side = 0;
                    followPivot = pivot;
                    followVelocity = Vector3.zero;
                    boomVelocity = sideVelocity = 0;
                }
            }
            yawCorrection = Mathf.DeltaAngle(heading, yaw + yawCorrection * remainingTurn);
            pitchCorrection = pitchCorrection * remainingTurn + pitch - BasePitch;
            turnDuration = .18f + .14f * Mathf.Deg2Rad * Mathf.Max(Mathf.Abs(yawCorrection), Mathf.Abs(pitchCorrection));
            turnProgress = 0;
            remainingTurn = 1;
            yaw = heading;
            pitch = BasePitch;
        }

        public void Recenter() => Aim((objectiveFacing ?? body.transform.rotation).eulerAngles.y);

        public void FaceObjective(Vector3 target)
        {
            Stop();
            var direction = target - body.transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude < .0001f) return;
            var facing = Quaternion.LookRotation(direction);
            objectiveFacing = facing;
            Aim(facing.eulerAngles.y);
        }

        public void Tick(Vector2 movement, Vector2 lookDegrees, float seconds)
        {
            yaw = Mathf.DeltaAngle(0, yaw + lookDegrees.x);
            pitch = Mathf.Clamp(pitch - lookDegrees.y, -6, 45);
            var direction = Quaternion.Euler(0, yaw, 0) * new Vector3(movement.x, 0, movement.y);
            if (direction.sqrMagnitude > 1) direction.Normalize();
            var target = direction * RunSpeed;
            float acceleration = Vector3.Dot(velocity, target - velocity) < 0 ? Braking : Acceleration;
            var previous = velocity;
            velocity = Vector3.MoveTowards(previous, target, acceleration * seconds);
            // Integrate the ramp plus any remaining constant-speed fraction.
            // This keeps braking distance stable across display rates.
            var change = velocity - previous;
            var travel = velocity * seconds - change * (.5f * change.magnitude / acceleration);
            if (body.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
            verticalSpeed = Mathf.Max(-20, verticalSpeed - 18 * seconds);
            var before = body.transform.position;
            var flags = body.Move(travel + Vector3.up * (verticalSpeed * seconds));
            var planarTravel = body.transform.position - before;
            planarTravel.y = 0;
            Moving = planarTravel.sqrMagnitude > .000001f;
            // Forget momentum into a jamb. Releasing a key cannot launch the
            // player sideways when the wall ends.
            if ((flags & CollisionFlags.Sides) != 0 && seconds > 0)
                velocity = Vector3.ClampMagnitude(planarTravel / seconds, velocity.magnitude);
            if (direction.sqrMagnitude > .01f)
            {
                objectiveFacing = null;
                var facing = Moving && (flags & CollisionFlags.Sides) != 0 ? planarTravel : direction;
                body.transform.rotation = Quaternion.Slerp(body.transform.rotation, Quaternion.LookRotation(facing), 1 - Mathf.Exp(-16 * seconds));
            }
            bool recovery = body.transform.position.y < -2;
            if (recovery) RestorePosition(spawn);
            UpdateCamera(seconds, recovery && smoothMotion);
        }

        private void HideAvatar(bool value)
        {
            if (hidden == value) return;
            hidden = value;
            // Keep animation and the collision body running when the lens
            // is backed into the actor. Never enable a disabled fallback.
            foreach (var part in avatar) if (part != null) part.forceRenderingOff = value;
        }

        private float ClearFraction(Vector3 pivot, Vector3 arm)
        {
            float length = arm.magnitude;
            if (length < .0001f) return 1;
            var hits = cameraHits;
            int count = Physics.SphereCastNonAlloc(pivot, LensRadius, arm / length, hits,
                length, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length)
            {
                // A full nonalloc result can omit the nearest collider.
                hits = Physics.SphereCastAll(pivot, LensRadius, arm / length, length, ~0, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            float available = length;
            if (podEnvelope.HasValue && podEnvelope.Value.IntersectRay(new Ray(pivot, arm / length), out float lid))
                available = Mathf.Min(available, lid);
            for (int index = 0; index < count; index++)
            {
                var hit = hits[index];
                if (hit.collider == body || hit.transform.IsChildOf(body.transform)) continue;
                available = Mathf.Min(available, Mathf.Max(0, hit.distance - .02f));
            }
            return available / length;
        }

        public void UpdateCamera(float seconds, bool snap = false)
        {
            if (objectiveFacing.HasValue)
            {
                // A turn toward the next objective starts with the body. A
                // fresh movement input takes over on that same tick.
                var facing = objectiveFacing.Value;
                var orientationNow = body.transform.rotation;
                if (snap || ReducedMotion || Quaternion.Angle(orientationNow, facing) < .5f)
                {
                    body.transform.rotation = facing;
                    objectiveFacing = null;
                }
                else body.transform.rotation = Quaternion.Slerp(orientationNow, facing, 1 - Mathf.Exp(-14 * seconds));
            }
            // Keep steering and the character's turn in Update. Authored cuts
            // need their exact eye now (the arrival even reads it back).
            pendingSeconds = SmoothFollow && !snap ? seconds : 0;
            if (pendingSeconds <= 0) PresentCamera(seconds, snap);
        }

        public void LateUpdate()
        {
            if (pendingSeconds <= 0) return;
            PresentCamera(pendingSeconds, false);
            pendingSeconds = 0;
        }

        private void PresentCamera(float seconds, bool snap)
        {
            // Ease both ends of the view turn. A 180-degree handoff takes
            // 0.62 seconds, without a high initial angular velocity.
            turnProgress = snap || ReducedMotion ? 1 : Mathf.Min(1, turnProgress + seconds / turnDuration);
            remainingTurn = 1 - Mathf.SmoothStep(0, 1, turnProgress);
            bool spring = SmoothFollow && !snap && seconds > 0;
            float targetYaw = yaw + yawCorrection * remainingTurn;
            float targetPitch = pitch + pitchCorrection * remainingTurn;
            if (spring && remainingTurn == 0)
            {
                lensYaw = Mathf.SmoothDampAngle(lensYaw, targetYaw, ref yawRate, .055f, Mathf.Infinity, seconds);
                lensPitch = Mathf.SmoothDamp(lensPitch, targetPitch, ref pitchRate, .055f, Mathf.Infinity, seconds);
            }
            else
            {
                lensYaw = targetYaw;
                lensPitch = targetPitch;
                yawRate = pitchRate = 0;
            }
            var orientation = Quaternion.Euler(lensPitch, lensYaw, 0);
            var right = orientation * Vector3.right;
            var back = orientation * Vector3.back;
            var pivot = body.transform.position + Vector3.up * FollowHeight;
            if (spring)
            {
                // Spring the pivot, never the already-swept eye. Verify the
                // short trail as well so a jamb can't get between it and us.
                var next = Vector3.SmoothDamp(followPivot, pivot, ref followVelocity, .075f, Mathf.Infinity, seconds);
                var trail = next - pivot;
                float clearance = ClearFraction(pivot, trail);
                if (clearance < 1) followVelocity = Vector3.zero;
                pivot += trail * clearance;
            }
            else
            {
                followVelocity = Vector3.zero;
                boomVelocity = sideVelocity = 0;
                pivot.y = Mathf.Lerp(pivotY, pivot.y, snap ? 1 : 1 - Mathf.Exp(-16 * seconds));
            }
            followPivot = pivot;
            pivotY = pivot.y;

            // Retract immediately. Ease only the release, then sweep again
            // from the actor every frame. Interpolating the eye between two
            // valid poses could cut through the corner of the door frame.
            float recover = snap ? 1 : 1 - Mathf.Exp(-6 * seconds);
            boom = spring ? Mathf.SmoothDamp(boom, Reach, ref boomVelocity, .17f, Mathf.Infinity, seconds)
                : Mathf.Lerp(boom, Reach, recover);
            side = spring ? Mathf.SmoothDamp(side, Shoulder, ref sideVelocity, .17f, Mathf.Infinity, seconds)
                : Mathf.Lerp(side, Shoulder, recover);
            float clear = ClearFraction(pivot, back * boom + right * side);
            if (clear < 1)
            {
                float center = ClearFraction(pivot, back * boom);
                if (center >= clear)
                {
                    boom *= center;
                    side = Mathf.Min(side, boom * .63f);
                    // A doorway may fit a centered view but not a shoulder.
                    if (ClearFraction(pivot, back * boom + right * side) < 1)
                    {
                        float low = 0, high = side;
                        for (int i = 0; i < 5; i++)
                        {
                            float trial = (low + high) * .5f;
                            if (ClearFraction(pivot, back * boom + right * trial) < 1) high = trial;
                            else low = trial;
                        }
                        side = low;
                    }
                }
                else { boom *= clear; side *= clear; }
                // No stored spring energy when the obstruction ends.
                boomVelocity = sideVelocity = 0;
            }
            var displacement = back * boom + right * side;
            HideAvatar(displacement.magnitude < (hidden ? .50f : .38f));
            // Bias the aim over the right shoulder, keeping the signal just
            // clear of the silhouette without changing the input heading.
            var look = right * (side * .72f) - displacement;
            var rotation = look.sqrMagnitude > .00001f ? Quaternion.LookRotation(look) : orientation;
            if (remainingTurn > 0) rotation *= Quaternion.Slerp(Quaternion.identity, aimOffset, remainingTurn);
            previousEye = pivot + displacement;
            camera.transform.SetPositionAndRotation(previousEye.Value, rotation);
        }
    }

    /// <summary>Follows actual feet after collision resolution. Never moves the controller.</summary>
    internal sealed class ContactWalker : System.IDisposable
    {
        readonly FamilyCivilian actor;
        readonly FamilyMember member;
        readonly string idle, walk, run;
        readonly float walkDistance, runDistance;
        readonly Transform head, eyeL, eyeR;
        readonly Quaternion headBasis;
        Vector3 previous;
        Vector2 turn, turnRate, eyes, eyeRate;
        float clock, cycle, travel, sprint;
        bool started;

        public static ContactWalker TryCreate(FamilyMember member, Transform parent)
        {
            FamilyCivilian model = null;
            try
            {
                if (!Resources.Load<Shader>("CabinPortrait"))
                    throw new System.IO.FileNotFoundException("CabinPortrait");
                model = new FamilyCivilian(member, parent);
                return new ContactWalker(model);
            }
            catch (System.Exception error)
            {
                if (model != null) { model.Root.gameObject.SetActive(false); model.Dispose(); }
                Debug.LogWarning($"First Contact could not dress {member.Name}: {error.Message}");
                return null;
            }
        }

        ContactWalker(FamilyCivilian model)
        {
            actor = model;
            member = actor.Figure.Member;
            // The compact travel bank contains the regular walk and run for
            // each skeleton. The chapter's novelty walks are not in this bank.
            bool boy = member == FamilyMember.Luke;
            idle = boy ? "m.idle" : "f.idle";
            walk = boy ? "m.walk" : "f.walk";
            run = boy ? "m.run" : "f.run";
            walkDistance = actor.CycleDistance(walk);
            runDistance = actor.CycleDistance(run);
            head = actor.Bone("Head");
            eyeL = actor.Bone("LEye"); eyeR = actor.Bone("REye");
            headBasis = Quaternion.Inverse(head.rotation) * actor.Root.rotation;
            actor.PoseTimed(idle, 0, 1);
            Show(false);
        }

        public void Show(bool value)
        {
            if (actor.Root.gameObject.activeSelf != value) actor.Root.gameObject.SetActive(value);
            if (!value) started = false;
        }

        public void Present(Vector3 feet, Quaternion facing, float dt, Vector3? target = null, float reach = 0)
        {
            Show(true);
            var step = feet - previous;
            previous = feet;
            step.y = 0;
            // Room and floor changes cut to the destination. They are not strides.
            bool cut = !started || dt <= 0 || step.sqrMagnitude > .5f;
            if (cut)
            {
                travel = sprint = 0;
                cycle = member.Seed * .047f % 1;
                turnRate = eyeRate = Vector2.zero;
            }
            else
            {
                float distance = Mathf.Min(step.magnitude, 2.85f * dt);
                float speed = distance / dt;
                travel = Mathf.MoveTowards(travel, Mathf.Clamp01(speed / .42f), dt * 8);
                float running = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.94f, 1.83f, speed));
                sprint = Mathf.MoveTowards(sprint, running, 6 * dt);
                cycle = Mathf.Repeat(cycle + distance / Mathf.Lerp(walkDistance, runDistance, sprint), 1);
            }
            started = true;
            clock += dt;
            actor.Root.SetPositionAndRotation(feet, facing);
            if (travel > 0)
            {
                actor.Pose(walk, cycle, 1);
                // Match the leading foot in the two recordings.
                actor.Pose(run, cycle + .06f, sprint);
            }
            actor.PoseTimed(idle, clock, 1 - travel, member.Seed * .013f);
            actor.Idle(clock);
            Look(target, cut, dt);
            if (reach > 0 && target.HasValue)
            {
                var arm = actor.Bone("R UpperArm");
                var elbow = actor.Bone("R Forearm");
                var wrist = actor.Bone("R Hand");
                var aim = (target.Value - arm.position).normalized;
                var bend = aim + actor.Root.right * .36f - Vector3.up * .65f;
                arm.rotation = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(elbow.position - arm.position, bend), reach) * arm.rotation;
                elbow.rotation = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(wrist.position - elbow.position, target.Value - elbow.position), reach) * elbow.rotation;
            }
        }

        void Look(Vector3? target, bool cut, float dt)
        {
            var rest = member.Motion.RestingGaze(clock);
            Vector2 wish = Vector2.zero;
            float focus = 0;
            if (target.HasValue)
            {
                var direction = target.Value - (eyeL.position + eyeR.position) * .5f;
                var local = Quaternion.Inverse(head.rotation * headBasis) * direction.normalized;
                // Let go of a target as it passes behind the shoulder.
                focus = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.25f, .35f, local.z));
                wish = new Vector2(Mathf.Atan2(local.x, local.z), Mathf.Asin(Mathf.Clamp(local.y, -1, 1)))
                    * (Mathf.Rad2Deg * focus);
            }
            var aim = new Vector2(Mathf.Clamp(wish.x * .8f, -48, 48), Mathf.Clamp(wish.y * .8f, -26, 26));
            turn = cut ? aim : Vector2.SmoothDamp(turn, aim, ref turnRate, FamilyMotion.HeadResponse, 310, dt);
            var basis = head.rotation * headBasis;
            head.rotation = basis * Quaternion.Euler(-turn.y, turn.x, 0) * Quaternion.Inverse(headBasis);
            var gaze = FamilyMotion.EyeTarget(wish.x - turn.x, wish.y - turn.y) + rest * (1 - focus);
            eyes = cut ? gaze : Vector2.SmoothDamp(eyes, gaze, ref eyeRate, FamilyMotion.EyeResponse, 45, dt);
            actor.Gaze(eyes * actor.EyeOpenness);
        }

        public void Dispose() => actor.Dispose();
    }
}
