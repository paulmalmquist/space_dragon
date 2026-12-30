using System;
using System.Collections.Generic;
using SpaceDragon.Family;
using SpaceDragon.Traversal;
using UnityEngine;

namespace SpaceDragon.Playground
{
    /// <summary>What the avatar reads each frame. It never writes the hero.</summary>
    public struct PersonFrame
    {
        /// <summary>Interpolated feet position.</summary>
        public Vector3 position;
        /// <summary>Facing in radians; zero looks toward +z.</summary>
        public float yaw;
        public HeroMode mode;
        public ClimbSurface wall;
        public Vector3 velocity;
        internal bool contactMotion;
        internal bool traversalMotion;
        public HeroEvent events;
        public float impact;
        public bool hasAnchor;
        public Vector3 anchor;
        /// <summary>0 to 1: reeling after a bonk.</summary>
        public float dizzy;
        /// <summary>0 to 1: lifted off the ground and held still.</summary>
        public float lifted;
        /// <summary>A point the right hand reaches toward, such as a snared robot.</summary>
        public bool hasReach;
        public Vector3 reach;
        /// <summary>Presentation focus. A short interaction reaches toward this point.</summary>
        public bool hasFocus;
        public Vector3 focus;
        public float interaction;
    }

    /// <summary>
    /// Luke wears the shared civilian skin over the licensed motion rig
    /// (see Imported/Characters/PROVENANCE.json). Baked idle, walk, run and sprint loops are blended
    /// by ground speed; jumping, falling, swinging, landing, climbing and reeling from a bonk are
    /// procedural poses layered on top in world space. A port of src/game/hero/person-avatar.ts using the same numbers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PersonAvatar : MonoBehaviour
    {
        [SerializeField] private PersonClipLibrary library;
        [Tooltip("Leans and crouches; parent of the imported model.")]
        [SerializeField] private Transform body;
        [Tooltip("The transform the baked bone paths are relative to.")]
        [SerializeField] private Transform model;
        [SerializeField] private SkinnedMeshRenderer[] skins = Array.Empty<SkinnedMeshRenderer>();

        private struct Turn { public Transform bone; public char axis; public float degrees; public bool landLeg; }
        private struct Arm { public Transform bone, tip; public float weight; }
        private struct Shape { public SkinnedMeshRenderer skin; public int index; public float full; }

        private Transform[] bones = Array.Empty<Transform>();
        private Transform hips, grip, head, chest, leftAnkle, rightAnkle, leftToe, rightToe;
        // Natural arms: the upper arms, forearms and hands, then the thighs and knees they follow, and the chest's ends.
        private Transform upperL, upperR, foreL, foreR, handL, handR, thighL, thighR, kneeL, kneeR, pelvis, neck;
        private readonly ArmSwing armSwing = new ArmSwing();
        private bool naturalArms;

        /// <summary>
        /// On by default: the arms swing opposite the legs, by more at speed, with bent elbows and a
        /// little carry when he stops or lands (ArmSwing). <c>SpaceDragon.exe -oldArms</c> brings back
        /// the baked loops' arms for comparison.
        /// </summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool NaturalArms = true;
#else
        public static bool NaturalArms = Array.IndexOf(Environment.GetCommandLineArgs(), "-oldArms") < 0;
#endif
        /// <summary>Share of the pose the natural arms set this frame.</summary>
        public float ArmLayer { get; private set; }
        private Turn[][] poses = Array.Empty<Turn[]>();
        private Arm[] arms = Array.Empty<Arm>();
        private Shape[] blinkShapes, wideShapes, smileShapes, jawShapes, browShapes;
        private bool bound;
        private bool playLuke;
        private LukePose luke;

        private readonly double[] wanted = new double[PersonMotion.ClipCount];
        private readonly double[] weights = { 1, 0, 0, 0 };
        private float idleTime, stride, yaw, lastYaw, lean, roll;
        private float swing, airborne, rising, squash, joy, awe;
        private float climb, climbPhase, dizzy, lifted, reach, sway;
        private Vector3 reachPoint, interestPoint, webDirection;
        private float castArm, catchArm;
        private float glance, nod, gesture, shoulderLead, carriedSpeed, weightShift;
        private float blink, nextBlink = 2.2f;
        private uint blinkSeed = 7;
        private Transform plantedFoot;
        private Vector3 plantedAt, plantOffset;
        private float plantLift;

        public bool Bound => bound;
        public float Swing => swing;
        public float Airborne => airborne;
        public float Climb => climb;
        internal int ClimbPlants => luke?.Wall.Plants ?? 0;
        internal float ClimbSlip => luke?.Wall.Slip ?? 0;
        internal float MantlePhase => luke?.Wall.MantlePhase ?? 0;
        public float Dizzy => dizzy;
        /// <summary>Share of the pose coming from the moving loops rather than the standing one.</summary>
        public float Gait => (float)(1 - weights[0]);

        /// <summary>Called by the scene generator; play mode only reads these references.</summary>
        public void Configure(PersonClipLibrary clips, Transform bodyPivot, Transform modelRoot, SkinnedMeshRenderer[] renderers)
        {
            library = clips; body = bodyPivot; model = modelRoot; skins = renderers ?? Array.Empty<SkinnedMeshRenderer>();
        }

        /// <summary>World position of the right hand, where the tether is held.</summary>
        public Vector3 GripPosition => luke != null ? luke.Grip.position
            : grip != null ? grip.position : transform.position + Vector3.up * 1.2f;

        internal Transform BootBone(bool left) => luke != null
            ? (left ? luke.LeftFoot : luke.RightFoot) : (left ? leftAnkle : rightAnkle);

        // World-space sole frame, corrected for the ankle's bind axes.
        internal Quaternion BootOrientation(bool left) =>
            luke != null ? luke.Wall.BootOrientation(left) : transform.rotation;

        internal Vector3 BootPosition(bool left)
        {
            var foot = BootBone(left);
            return foot != null ? foot.position : transform.position;
        }

        /// <summary>A short smile, for example after collecting a practice spark.</summary>
        public void Celebrate() { joy = 1.6f; }

        private void Awake() { Bind(); }

        // The scene owner and this avatar can awaken in either order. Finish
        // binding before FirstContactPlayer caches its renderers in Start.
        internal void UseLuke()
        {
            if (playLuke) return;
            playLuke = true;
            if (bound) Bind();
        }

        private void OnDestroy()
        {
            luke?.Dispose();
            luke = null;
        }

        /// <summary>Resolves bones and blend shapes. Returns false, with a reason, when the rig is unusable.</summary>
        public bool Bind()
        {
            bound = false;
            if (library == null || model == null || body == null) { Debug.LogError("PersonAvatar is not configured; regenerate the Luke's Playground scene.", this); return false; }
            if (library.clips == null || library.clips.Length != PersonMotion.ClipCount) { Debug.LogError("PersonAvatar needs the four baked loops.", this); return false; }
            int boneCount = library.bonePaths.Length;
            bones = new Transform[boneCount];
            for (int index = 0; index < boneCount; index++)
            {
                bones[index] = model.Find(library.bonePaths[index]);
                if (bones[index] == null) { Debug.LogError("PersonAvatar cannot find bone " + library.bonePaths[index], this); return false; }
            }
            hips = model.Find(library.hipPath);
            if (hips == null) { Debug.LogError("PersonAvatar cannot find the hip joint " + library.hipPath, this); return false; }
            foreach (var clip in library.clips)
            {
                if (clip == null || clip.frames < 2 || clip.rotations == null || clip.rotations.Length != clip.frames * boneCount * 4 ||
                    clip.hipHeights == null || clip.hipHeights.Length != clip.frames)
                { Debug.LogError("PersonAvatar has a damaged baked loop; regenerate the scene.", this); return false; }
            }

            var named = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var node in model.GetComponentsInChildren<Transform>(true)) if (!named.ContainsKey(node.name)) named.Add(node.name, node);
            var poseList = new List<Turn[]>();
            foreach (var pose in PersonMotionData.Poses)
            {
                var turns = new List<Turn>();
                foreach (var turn in pose.turns)
                {
                    if (!named.TryGetValue(turn.bone, out var bone)) { Debug.LogError("PersonAvatar pose bone is missing: " + turn.bone, this); return false; }
                    turns.Add(new Turn { bone = bone, axis = turn.axis, degrees = (float)turn.degrees, landLeg = turn.landLeg });
                }
                poseList.Add(turns.ToArray());
            }
            poses = poseList.ToArray();
            var armList = new List<Arm>();
            foreach (var arm in PersonMotionData.TetherArms)
            {
                if (!named.TryGetValue(arm.bone, out var bone) || !named.TryGetValue(arm.tip, out var tip)) { Debug.LogError("PersonAvatar arm bone is missing: " + arm.bone, this); return false; }
                armList.Add(new Arm { bone = bone, tip = tip, weight = (float)arm.weight });
            }
            arms = armList.ToArray();
            named.TryGetValue(PersonMotionData.GripBone, out grip);
            named.TryGetValue(PersonMotionData.HeadBone, out head);
            named.TryGetValue("Bip01 Spine1", out chest);
            named.TryGetValue("Bip01 L Foot", out leftAnkle);
            named.TryGetValue("Bip01 R Foot", out rightAnkle);
            named.TryGetValue("Bip01 L Toe0", out leftToe);
            named.TryGetValue("Bip01 R Toe0", out rightToe);
            named.TryGetValue("Bip01 L UpperArm", out upperL); named.TryGetValue("Bip01 R UpperArm", out upperR);
            named.TryGetValue("Bip01 L Forearm", out foreL); named.TryGetValue("Bip01 R Forearm", out foreR);
            named.TryGetValue("Bip01 L Hand", out handL); named.TryGetValue("Bip01 R Hand", out handR);
            named.TryGetValue("Bip01 L Thigh", out thighL); named.TryGetValue("Bip01 R Thigh", out thighR);
            named.TryGetValue("Bip01 L Calf", out kneeL); named.TryGetValue("Bip01 R Calf", out kneeR);
            named.TryGetValue("Bip01 Pelvis", out pelvis); named.TryGetValue("Bip01 Neck", out neck);
            naturalArms = upperL && upperR && foreL && foreR && handL && handR && thighL && thighR && kneeL && kneeR && pelvis && neck;
            if (!naturalArms) Debug.LogWarning("PersonAvatar keeps the baked arms: a Bip01 arm, leg or chest bone is missing.", this);
            armSwing.Reset();

            if (playLuke && Application.isPlaying)
                luke ??= new LukePose(body, named, skins);
            else
            {
                blinkShapes = Shapes("EyeBlinkLeft", "EyeBlinkRight");
                wideShapes = Shapes("EyeWideLeft", "EyeWideRight");
                smileShapes = Shapes("MouthSmileLeft", "MouthSmileRight");
                jawShapes = Shapes("JawOpen");
                browShapes = Shapes("BrowInnerUp");
            }
            bound = true;
            return true;
        }

        // Transfer the finished pose, including planted feet and tether reaches.
        // The two Bip01 exports have different local axes, segment lengths and
        // hip parents. Map the change from the bind rotation in world space so
        // the civilian skeleton keeps its own proportions and skin weights.
        private sealed class LukePose : IDisposable
        {
            private readonly FamilyCivilian Actor;
            public readonly Transform Grip, LeftFoot, RightFoot;
            public readonly ClimbPose Wall;
            public float Time;

            private readonly List<SkinnedMeshRenderer> hidden = new List<SkinnedMeshRenderer>();
            private readonly Transform pivot, sourcePelvis, pelvis, head, leftEye, rightEye;
            private readonly Transform[] source, target;
            private readonly Quaternion[] offset;
            private readonly Quaternion headAxes;
            private readonly float hipRatio;
            private Vector2 gaze;

            public LukePose(Transform body, Dictionary<string, Transform> rig, SkinnedMeshRenderer[] original)
            {
                Actor = new FamilyCivilian(FamilyMember.Luke, body);
                try
                {
                    pivot = body;
                    sourcePelvis = rig["Bip01 Pelvis"];
                    pelvis = Actor.Bone("Pelvis");
                    head = Actor.Bone("Head");
                    leftEye = Actor.Bone("LEye");
                    rightEye = Actor.Bone("REye");
                    LeftFoot = Actor.Bone("L Foot");
                    RightFoot = Actor.Bone("R Foot");
                    Grip = Actor.Bone(PersonMotionData.GripBone.Substring("Bip01 ".Length));
                    headAxes = Quaternion.Inverse(head.rotation) * body.rotation;

                    // Use Luke's actual stature. The old rig supplies only motion.
                    float Height(Transform bone) => body.InverseTransformPoint(bone.position).y;
                    hipRatio = Height(pelvis) / Height(sourcePelvis);
                    Wall = new ClimbPose(Actor);
                    target = Actor.Face.bones; // SCC1 stores parents before children.
                    source = new Transform[target.Length];
                    offset = new Quaternion[target.Length];
                    for (int i = 0; i < target.Length; i++)
                    {
                        source[i] = rig[target[i].name];
                        offset[i] = Quaternion.Inverse(source[i].rotation) * target[i].rotation;
                    }
                    foreach (var skin in original)
                    {
                        if (skin == null || !skin.enabled) continue;
                        hidden.Add(skin);
                        skin.enabled = false;
                    }
                }
                catch { Dispose(); throw; }
            }

            public void Present(in PersonFrame frame, float dt, bool snap, float awe, float smile, float jaw, float dizzy)
            {
                var hip = pivot.InverseTransformPoint(sourcePelvis.position);
                hip.y *= hipRatio;
                pelvis.position = pivot.TransformPoint(hip);
                for (int i = 0; i < target.Length; i++)
                    target[i].rotation = source[i].rotation * offset[i];

                Wall.Apply(frame, dt, snap);
                var rhythm = FamilyMember.Luke.Motion;
                Actor.Blink(Time);
                float open = Actor.EyeOpenness;
                Actor.Shape("wide", awe * .6f * open);
                Actor.Shape("browUp", awe * .45f);
                Actor.Shape("smile", smile);
                Actor.Shape("jaw", jaw);
                Actor.Shape("squint", FamilyMotion.Squint(open, awe * .6f, .2f * dizzy, smile));

                // Look at the actual point of interest after the head has turned.
                var aim = rhythm.RestingGaze(Time);
                if (frame.hasReach || frame.hasAnchor || frame.hasFocus)
                {
                    var point = frame.hasReach ? frame.reach : frame.hasAnchor ? frame.anchor : frame.focus;
                    var eyes = (leftEye.position + rightEye.position) * .5f;
                    var ray = Quaternion.Inverse(head.rotation * headAxes) * (point - eyes);
                    if (ray.z > .001f)
                        aim = FamilyMotion.EyeTarget(Mathf.Atan2(ray.x, ray.z) * Mathf.Rad2Deg,
                            Mathf.Atan2(ray.y, new Vector2(ray.x, ray.z).magnitude) * Mathf.Rad2Deg);
                }
                gaze = snap ? aim : Vector2.Lerp(gaze, aim, 1 - Mathf.Exp(-dt / FamilyMotion.EyeResponse));
                Actor.Gaze(gaze * open);
            }

            public void Dispose()
            {
                foreach (var skin in hidden) if (skin != null) skin.enabled = true;
                Actor.Dispose();
            }
        }

        private Shape[] Shapes(params string[] suffixes)
        {
            var found = new List<Shape>();
            foreach (var skin in skins)
            {
                if (skin == null || skin.sharedMesh == null) continue;
                var mesh = skin.sharedMesh;
                for (int index = 0; index < mesh.blendShapeCount; index++)
                {
                    string shapeName = mesh.GetBlendShapeName(index);
                    foreach (string suffix in suffixes)
                    {
                        if (!shapeName.EndsWith(suffix, StringComparison.Ordinal)) continue;
                        int frames = mesh.GetBlendShapeFrameCount(index);
                        // Importers disagree on whether a full shape is 1 or 100; ask the mesh.
                        float full = frames > 0 ? mesh.GetBlendShapeFrameWeight(index, frames - 1) : 100f;
                        found.Add(new Shape { skin = skin, index = index, full = full });
                    }
                }
            }
            return found.ToArray();
        }

        private static void SetShapes(Shape[] shapes, float amount)
        {
            if (shapes == null) return;
            float value = Mathf.Clamp01(amount);
            foreach (var shape in shapes) shape.skin.SetBlendShapeWeight(shape.index, value * shape.full);
        }

        private static float Damp(float current, float target, double rate, float seconds) =>
            current + (target - current) * (1 - Mathf.Exp(-(float)rate * seconds));

        /// <summary>Places and poses the stand-in for this frame.</summary>
        public void Present(in PersonFrame frame, float seconds, bool snap = false)
        {
            float dt = Mathf.Max(0, seconds);
            float planar = new Vector2(frame.velocity.x, frame.velocity.z).magnitude;
            bool grounded = frame.mode == HeroMode.Ground;
            if (snap)
            {
                yaw = lastYaw = frame.yaw; lean = roll = swing = airborne = rising = squash = climb = dizzy = lifted = reach = 0;
                weights[0] = 1; weights[1] = weights[2] = weights[3] = 0;
            }
            float turnRate = dt > 0 ? Mathf.DeltaAngle(lastYaw * Mathf.Rad2Deg, frame.yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad / dt : 0;
            lastYaw = frame.yaw;
            yaw += Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, frame.yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * (snap ? 1 : 1 - Mathf.Exp(-18 * dt));
            Quaternion heading = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            transform.SetPositionAndRotation(frame.position, heading);
            if (!bound) return;
            if (luke != null) luke.Time += dt;

            // Loop weights follow ground speed; in the air the legs settle to the standing loop.
            if (grounded) PersonMotion.LocomotionWeights(planar, wanted);
            else { wanted[0] = 1; wanted[1] = wanted[2] = wanted[3] = 0; }
            // The house stand-in reaches 95% of the next pose in 0.20 seconds.
            double blendRate = !grounded ? PersonMotionData.AirBlendRate : frame.contactMotion ? 15 : PersonMotionData.BlendRate;
            double total = 0;
            for (int index = 0; index < weights.Length; index++)
            {
                weights[index] = snap ? wanted[index] : PersonMotion.Damp(weights[index], wanted[index], blendRate, dt);
                total += weights[index];
            }
            for (int index = 0; index < weights.Length; index++) weights[index] /= total;
            float idleDuration = library.clips[0].duration;
            idleTime = Mathf.Repeat(idleTime + dt, idleDuration);
            if (grounded)
            {
                double cycles = frame.contactMotion ? PersonMotion.ContactCyclesPerSecond(weights, planar)
                    : PersonMotion.StrideCyclesPerSecond(weights, planar);
                stride = Mathf.Repeat(stride + dt * (float)cycles, 1);
            }

            if ((frame.events & HeroEvent.Land) != 0) squash = Mathf.Min(1, 0.4f + frame.impact / 20);
            squash = Mathf.Max(0, squash - dt * (float)PersonMotionData.LandRecover);
            swing = Damp(swing, frame.mode == HeroMode.Swing ? 1 : 0, PersonMotionData.SwingBlendRate, dt);
            airborne = Damp(airborne, frame.mode == HeroMode.Air || frame.mode == HeroMode.Catch ? 1 : 0, PersonMotionData.AirBlendRate, dt);
            rising = Damp(rising, frame.velocity.y > 0.5f ? 1 : 0, 9, dt);
            climb = Damp(climb, frame.mode == HeroMode.Climb ? 1 : 0, PersonMotionData.ClimbBlendRate, dt);
            if (frame.mode == HeroMode.Climb && (luke == null || frame.wall == null)) climbPhase = Mathf.Repeat(climbPhase + dt * (float)PersonMotionData.ClimbCyclesPerMetre * frame.velocity.magnitude, 1);
            dizzy = Damp(dizzy, Mathf.Clamp01(frame.dizzy), PersonMotionData.StanceBlendRate, dt);
            lifted = Damp(lifted, Mathf.Clamp01(frame.lifted), PersonMotionData.StanceBlendRate, dt);
            reach = Damp(reach, frame.hasReach ? 1 : 0, PersonMotionData.StanceBlendRate, dt);
            if (frame.hasReach) reachPoint = frame.reach;
            sway = Mathf.Repeat(sway + dt * (float)PersonMotionData.DizzyRate, 1);
            float land = Mathf.Max(Mathf.Sin(Mathf.Min(1, squash) * Mathf.PI * 0.5f), dizzy * (float)PersonMotionData.DizzyCrouch);

            // Base pose: a weighted blend of the baked loops.
            int boneCount = bones.Length;
            float height = 0;
            for (int clipIndex = 0; clipIndex < library.clips.Length; clipIndex++)
            {
                var clip = library.clips[clipIndex];
                float weight = (float)weights[clipIndex];
                if (weight <= 0.001f) continue;
                float position = Mathf.Clamp01(clipIndex == 0 ? idleTime / idleDuration : stride) * (clip.frames - 1);
                int index = Mathf.Min(clip.frames - 2, (int)position);
                height += weight * Mathf.Lerp(clip.hipHeights[index], clip.hipHeights[index + 1], position - index);
            }
            for (int boneIndex = 0; boneIndex < boneCount; boneIndex++)
            {
                float sx = 0, sy = 0, sz = 0, sw = 0;
                bool first = true;
                for (int clipIndex = 0; clipIndex < library.clips.Length; clipIndex++)
                {
                    float weight = (float)weights[clipIndex];
                    if (weight <= 0.001f) continue;
                    var clip = library.clips[clipIndex];
                    float[] values = clip.rotations;
                    float position = Mathf.Clamp01(clipIndex == 0 ? idleTime / idleDuration : stride) * (clip.frames - 1);
                    int index = Mathf.Min(clip.frames - 2, (int)position);
                    float blend = position - index;
                    int a = (index * boneCount + boneIndex) * 4, b = a + boneCount * 4;
                    float sign = values[a] * values[b] + values[a + 1] * values[b + 1] + values[a + 2] * values[b + 2] + values[a + 3] * values[b + 3] < 0 ? -1 : 1;
                    float x = values[a] + (values[b] * sign - values[a]) * blend, y = values[a + 1] + (values[b + 1] * sign - values[a + 1]) * blend;
                    float z = values[a + 2] + (values[b + 2] * sign - values[a + 2]) * blend, w = values[a + 3] + (values[b + 3] * sign - values[a + 3]) * blend;
                    float scale = first || sx * x + sy * y + sz * z + sw * w >= 0 ? weight : -weight;
                    sx += x * scale; sy += y * scale; sz += z * scale; sw += w * scale;
                    first = false;
                }
                float length = Mathf.Sqrt(sx * sx + sy * sy + sz * sz + sw * sw);
                if (length > 1e-6f) bones[boneIndex].localRotation = new Quaternion(sx / length, sy / length, sz / length, sw / length);
            }
            hips.localPosition = new Vector3(library.hipRest.x, height > 0 ? height : library.hipRest.y, library.hipRest.z);

            // Whole-body attitude: bank into turns, follow the rope while swinging.
            float sprint = (float)TraversalTuning.Default.sprintSpeed;
            float gait = grounded ? Mathf.Min(1, planar / sprint) : 0;
            float pitch = gait * 0.05f;
            float bank = Mathf.Clamp(-turnRate * 0.03f, -0.3f, 0.3f) * (grounded ? gait : 0.4f);
            if (frame.hasAnchor && swing > 0.01f)
            {
                float dx = frame.anchor.x - frame.position.x, dz = frame.anchor.z - frame.position.z;
                float dy = frame.anchor.y - (frame.position.y + (float)TraversalTuning.Default.handHeight);
                float forward = dx * Mathf.Sin(yaw) + dz * Mathf.Cos(yaw), side = dx * Mathf.Cos(yaw) - dz * Mathf.Sin(yaw), up = Mathf.Max(0.5f, dy);
                pitch += (Mathf.Atan2(forward, up) * 0.75f - pitch) * swing;
                bank += (-Mathf.Atan2(side, up) * 0.6f - bank) * swing;
            }
            if (airborne > 0.01f) pitch += airborne * (1 - lifted) * Mathf.Clamp(-frame.velocity.y * 0.014f + planar * 0.01f, -0.25f, 0.3f);
            lean = snap ? pitch : Damp(lean, pitch, 10, dt);
            roll = snap ? bank : Damp(roll, bank, 9, dt);
            body.localRotation = Quaternion.Euler(lean * Mathf.Rad2Deg, 0, roll * Mathf.Rad2Deg);
            body.localPosition = new Vector3(0, -(float)PersonMotion.CrouchDrop(land), 0);
            if (snap) armSwing.Reset();
            PresentArms(frame, planar, dt);

            // Procedural poses: jump and fall, the tucked swing, the landing crouch, the two climbing reaches, the bonk.
            Vector3 right = heading * Vector3.right, ahead = heading * Vector3.forward;
            float loopClimb = luke == null || frame.wall == null && frame.mode == HeroMode.Climb ? climb : 0;
            float reachLeft = (float)PersonMotion.ClimbLeftWeight(climbPhase);
            float aloft = Mathf.Max(airborne, lifted), upward = rising * (1 - lifted);
            for (int poseIndex = 0; poseIndex < poses.Length; poseIndex++)
            {
                float weight;
                switch (PersonMotionData.Poses[poseIndex].id)
                {
                    case "rise": weight = aloft * upward * (1 - swing); break;
                    case "fall": weight = aloft * (1 - upward) * (1 - swing); break;
                    case "swing": weight = swing; break;
                    case "land": weight = land; break;
                    case "climbLeft": weight = loopClimb * reachLeft; break;
                    case "climbRight": weight = loopClimb * (1 - reachLeft); break;
                    case "dizzy": weight = dizzy; break;
                    // A pose this build does not know is left out rather than guessed at.
                    default: weight = 0; break;
                }
                if (weight <= 0.002f) continue;
                foreach (var turn in poses[poseIndex])
                {
                    float degrees = (turn.landLeg ? turn.degrees * (float)PersonMotionData.LandBend : turn.degrees) * weight;
                    Vector3 axis = turn.axis == 'x' ? right : turn.axis == 'z' ? ahead : Vector3.up;
                    turn.bone.rotation = Quaternion.AngleAxis(degrees, axis) * turn.bone.rotation;
                }
            }
            if (grounded && airborne < 0.1f && climb < 0.1f && lifted < 0.1f &&
                leftAnkle != null && rightAnkle != null && leftToe != null && rightToe != null)
            {
                // Same support plane as contact-pose.ts. Only adjust the mesh.
                float heel = Mathf.Min(leftAnkle.position.y, rightAnkle.position.y) - 0.0803f;
                float sole = Mathf.Min(heel, Mathf.Min(leftToe.position.y, rightToe.position.y)) - frame.position.y;
                float support = 1 - (float)(weights[2] + weights[3]) * Mathf.SmoothStep(0, 1, (sole - 0.025f) / 0.055f);
                body.localPosition -= Vector3.up * (Mathf.Clamp(sole, -0.045f, 0.035f) * support);
                if (frame.contactMotion) PlantShoe(frame.position, snap, dt);
            }
            PresentAttention(frame, right, ahead, planar, dt, snap, grounded, idleDuration);

            // The casting arm leads. The other hand comes up as the line takes
            // weight. Let both arms swing out along the last pull on release,
            // even after the simulation has forgotten the anchor.
            if (snap) castArm = catchArm = 0;
            if (frame.hasAnchor)
                webDirection = (frame.anchor - hips.position).normalized;
            castArm = Damp(castArm, frame.hasAnchor ? 1 : 0, frame.hasAnchor ? 30 : 12, dt);
            catchArm = Damp(catchArm, frame.hasAnchor ? Mathf.InverseLerp(.6f, 1, castArm) : 0,
                frame.hasAnchor ? 10 : 16, dt);
            if (castArm > .002f)
            {
                for (int i = 0; i < arms.Length; i++)
                {
                    var arm = arms[i];
                    Vector3 from = arm.tip.position - arm.bone.position;
                    Vector3 to = frame.hasAnchor ? frame.anchor - arm.bone.position : webDirection;
                    if (from.sqrMagnitude < 1e-10f || to.sqrMagnitude < 1e-10f) continue;
                    float load = i < 2 ? castArm : catchArm;
                    // Keep the elbows soft as the shoulders take the load.
                    float give = (i & 1) == 0 ? .91f : 1;
                    float share = arm.weight * load * give * (1 - climb);
                    arm.bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), share) * arm.bone.rotation;
                }
            }
            // The right arm points along a snare line; the left stays free for balance.
            float pointing = reach * (1 - swing) * (1 - climb);
            if (pointing > 0.02f)
            {
                for (int index = 0; index < Mathf.Min(2, arms.Length); index++)
                {
                    Vector3 origin = arms[index].bone.position;
                    Vector3 from = arms[index].tip.position - origin, to = reachPoint - origin;
                    if (from.sqrMagnitude < 1e-10f || to.sqrMagnitude < 1e-10f) continue;
                    arms[index].bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), arms[index].weight * pointing) * arms[index].bone.rotation;
                }
            }
            if (dizzy > 0.02f && head != null)
                head.rotation = Quaternion.AngleAxis(Mathf.Sin(sway * Mathf.PI * 2) * (float)PersonMotionData.DizzySway * dizzy, ahead) * head.rotation;

            // Face: blinking, a wide-eyed look at speed, a smile after a pickup.
            awe = Damp(awe, frame.mode == HeroMode.Swing || lifted > 0.5f || (frame.mode == HeroMode.Air && Mathf.Abs(frame.velocity.y) > 6) ? 1 : gesture * 0.65f, 6, dt);
            joy = Mathf.Max(0, joy - dt * 0.45f);
            float smile = Mathf.Min(1, joy) * 0.8f + awe * 0.25f;
            float jaw = awe * 0.16f + Mathf.Min(1, joy) * 0.1f;
            if (luke != null)
            {
                luke.Present(frame, dt, snap, awe, smile, jaw, dizzy);
                return;
            }
            nextBlink -= dt;
            if (nextBlink <= 0)
            {
                blink = (float)PersonMotionData.BlinkSeconds;
                blinkSeed = unchecked(blinkSeed * 1103515245u + 12345u) & 0x7fffffffu;
                nextBlink = (float)(PersonMotionData.BlinkEveryMin + blinkSeed / 2147483648.0 * (PersonMotionData.BlinkEveryMax - PersonMotionData.BlinkEveryMin));
            }
            blink = Mathf.Max(0, blink - dt);
            float lid = Mathf.Sin(Mathf.Min(1, blink / (float)PersonMotionData.BlinkSeconds) * Mathf.PI);
            SetShapes(blinkShapes, lid);
            SetShapes(wideShapes, awe * 0.6f * (1 - lid));
            SetShapes(browShapes, awe * 0.45f);
            SetShapes(jawShapes, jaw);
            SetShapes(smileShapes, smile);
        }

        /// <summary>
        /// Sets the upper arms and forearms from the legs the loops just posed, so the swing can't
        /// drift out of step with the stride. Grounded walking and running only: the jump, fall,
        /// swing, climb, dizzy and lifted poses take the arms over as their own shares grow.
        /// </summary>
        private void PresentArms(in PersonFrame frame, float planar, float dt)
        {
            ArmLayer = 0;
            if (!naturalArms || !NaturalArms) return;
            Vector3 up = neck.position - pelvis.position;
            Vector3 side = upperL.position - upperR.position;
            if (up.sqrMagnitude < 1e-8f || side.sqrMagnitude < 1e-8f) return;
            up.Normalize();
            side = Vector3.ProjectOnPlane(side, up).normalized;
            Vector3 ahead = Vector3.Cross(side, up).normalized;
            if (Vector3.Dot(ahead, transform.forward) < 0) ahead = -ahead;
            float Thigh(Transform hip, Transform knee)
            {
                Vector3 along = knee.position - hip.position;
                return Mathf.Atan2(Vector3.Dot(along, ahead), -Vector3.Dot(along, up)) * Mathf.Rad2Deg;
            }
            float landing = (frame.events & HeroEvent.Land) != 0 ? Mathf.Clamp01(0.3f + frame.impact / 14) : 0;
            // Ground speed carries on through a jump, so only a real stop or a landing swings the arms on.
            armSwing.Step(Thigh(thighL, kneeL), Thigh(thighR, kneeR), planar, dt, landing);
            float share = (1 - airborne) * (1 - swing) * (1 - climb) * (1 - lifted) * (1 - dizzy);
            ArmLayer = Mathf.Clamp01(share);
            if (ArmLayer <= 0.002f) return;
            PoseArm(upperL, foreL, handL, armSwing.Left, side, up, ahead, ArmLayer);
            PoseArm(upperR, foreR, handR, armSwing.Right, -side, up, ahead, ArmLayer);
        }

        private static void PoseArm(Transform upper, Transform fore, Transform hand, ArmAngles angles,
            Vector3 outward, Vector3 up, Vector3 ahead, float weight)
        {
            float forward = (float)angles.forward * Mathf.Deg2Rad, wide = (float)angles.outward * Mathf.Deg2Rad;
            Vector3 aim = (-up * (Mathf.Cos(forward) * Mathf.Cos(wide)) + ahead * (Mathf.Sin(forward) * Mathf.Cos(wide)) + outward * Mathf.Sin(wide)).normalized;
            Vector3 now = fore.position - upper.position;
            if (now.sqrMagnitude < 1e-10f) return;
            upper.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, aim), weight) * upper.rotation;
            // The elbow folds forward and a little in, toward the middle of the body.
            Vector3 arm = (fore.position - upper.position).normalized;
            Vector3 fold = Vector3.ProjectOnPlane(ahead * 0.93f - outward * 0.36f, arm);
            if (fold.sqrMagnitude < 1e-8f) return;
            float bend = (float)angles.elbow * Mathf.Deg2Rad;
            Vector3 forearmAim = arm * Mathf.Cos(bend) + fold.normalized * Mathf.Sin(bend);
            Vector3 forearm = hand.position - fore.position;
            if (forearm.sqrMagnitude < 1e-10f) return;
            fore.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(forearm, forearmAim), weight) * fore.rotation;
        }

        // Match the angular limits and peripheral falloff in contact-pose.ts.
        // Hold the lower shoe through weight transfer. Hysteresis keeps
        // nearly level feet from trading support every frame. Corrections
        // are limited to the visual body, never the controller or its yaw.
        private void PlantShoe(Vector3 feet, bool snap, float dt)
        {
            if (snap) { plantedFoot = null; plantOffset = Vector3.zero; }
            float left = Mathf.Min(leftAnkle.position.y - .0803f, leftToe.position.y);
            float right = Mathf.Min(rightAnkle.position.y - .0803f, rightToe.position.y);
            bool useLeft = left < right + (plantedFoot == leftToe ? .014f : plantedFoot == rightToe ? -.014f : 0);
            var foot = useLeft ? leftToe : rightToe;
            float height = useLeft ? left : right;
            float lift = 0;
            if (height > feet.y + .045f)
            {
                // The run includes a short airborne interval.
                plantedFoot = null;
                plantOffset *= Mathf.Exp(-18 * dt);
            }
            else
            {
                if (plantedFoot != foot)
                {
                    plantedFoot = foot;
                    plantedAt = foot.position + plantOffset;
                }
                Vector3 error = plantedAt - foot.position;
                error.y = 0;
                plantOffset = Vector3.ClampMagnitude(error, .05f);
                // Probe only a shallow patch around the support foot. The
                // existing controller floor remains the fallback on a lift.
                var origin = foot.position + plantOffset;
                origin.y = feet.y + .16f;
                if (Physics.Raycast(origin, Vector3.down, out var hit, .32f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > .7f && !(hit.collider is CharacterController))
                {
                    lift = Mathf.Clamp(hit.point.y - height, -.045f, .045f);
                }
            }
            plantLift = snap ? lift : Damp(plantLift, lift, 24, dt);
            body.position += plantOffset + Vector3.up * plantLift;
        }

        private void PresentAttention(in PersonFrame frame, Vector3 right, Vector3 ahead, float speed,
            float dt, bool snap, bool grounded, float idleDuration)
        {
            float turn = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, frame.yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float x = grounded ? Mathf.Clamp(turn * 0.45f, -0.22f, 0.22f) : 0, y = 0, touch = 0;
            if (grounded && frame.hasFocus && !frame.hasReach && frame.dizzy <= 0 && frame.lifted <= 0)
            {
                interestPoint = frame.focus;
                Vector3 delta = frame.focus - frame.position;
                float bearing = Mathf.Atan2(Vector3.Dot(delta, right), Vector3.Dot(delta, ahead));
                float distance = new Vector2(delta.x, delta.z).magnitude;
                // Luke can glance toward a tether candidate while sprinting.
                // A close interaction with a prop still needs a slower approach.
                float interest = frame.traversalMotion ? .58f : 1 - Mathf.SmoothStep(0, 1, (speed - 1.2f) / 3.4f);
                float attention = (1 - Mathf.SmoothStep(0, 1, (Mathf.Abs(bearing) - 1.05f) / 1.2f))
                    * Mathf.SmoothStep(0, 1, distance / 0.28f) * interest;
                x = Mathf.Clamp(bearing, -0.85f, 0.85f) * attention;
                y = Mathf.Clamp(Mathf.Atan2(1.32f - delta.y, distance), -0.52f, 0.42f) * attention;
                touch = Mathf.Clamp01(frame.interaction) * attention * (1 - Mathf.SmoothStep(0, 1, (Mathf.Abs(bearing) - 0.62f) / 0.65f));
            }
            glance = snap ? x : Damp(glance, x, 12, dt);
            nod = snap ? y : Damp(nod, y, 10, dt);
            gesture = snap ? touch : Damp(gesture, touch, 14, dt);
            float inhale = luke == null ? Mathf.Sin(idleTime / idleDuration * Mathf.PI * 6)
                                        : FamilyMember.Luke.Motion.Breath(luke.Time);
            float breath = inhale * 0.013f * (float)weights[0];
            float shoulders = glance * .24f;
            if (frame.traversalMotion)
            {
                // The eyes pick up the next target first. Let the head lead
                // the shoulders through the turn. Carry the last bit of
                // momentum through a stop without moving either planted shoe.
                bool free = grounded && !frame.hasReach && frame.dizzy <= 0 && frame.lifted <= 0;
                carriedSpeed = snap || !free ? speed : Damp(carriedSpeed, speed, 8, dt);
                float push = Mathf.Clamp((speed - carriedSpeed) * .036f, -.07f, .105f);
                weightShift = snap ? 0 : Damp(weightShift, push, 14, dt);
                shoulderLead = snap ? shoulders : Damp(shoulderLead, shoulders, 1 / FamilyMotion.ShoulderFollow, dt);
                shoulders = shoulderLead;
            }
            float pitch = frame.traversalMotion ? weightShift : 0;
            ApplyAttentionTurn(chest, shoulders, nod * .2f + gesture * .085f - breath + pitch, right);
            ApplyAttentionTurn(head, glance - shoulders, nod * .8f - gesture * .085f + breath * .6f - pitch * .7f, right);
            if (gesture <= 0.01f || frame.hasReach || !grounded) return;
            for (int index = 0; index < Mathf.Min(2, arms.Length); index++)
            {
                var arm = arms[index];
                Vector3 from = arm.tip.position - arm.bone.position, to = interestPoint - arm.bone.position;
                if (from.sqrMagnitude < 1e-10f || to.sqrMagnitude < 1e-10f) continue;
                var aim = Quaternion.FromToRotation(from, to);
                float weight = index == 0 ? gesture * 0.76f : gesture;
                arm.bone.rotation = Quaternion.Slerp(Quaternion.identity, aim, weight) * arm.bone.rotation;
            }
        }

        private static void ApplyAttentionTurn(Transform joint, float horizontal, float vertical, Vector3 right)
        {
            if (joint == null) return;
            joint.rotation = Quaternion.AngleAxis(horizontal * Mathf.Rad2Deg, Vector3.up)
                * Quaternion.AngleAxis(vertical * Mathf.Rad2Deg, right) * joint.rotation;
        }
    }
}
