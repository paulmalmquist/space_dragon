using System;
using System.Collections.Generic;
using SpaceDragon.Family;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// One member of the family: a body, recorded motion, and the small things
    /// recordings can't know, such as where to look, whose hand to hold and what
    /// the mouth is saying.
    /// </summary>
    internal sealed partial class StoryRig
    {
        public sealed class Reach
        {
            public Vector3 target, pole;
            public Quaternion? hand;
            public float goal, weight, speed = 5;
            public float grip, gripGoal;
            /// <summary>1 takes the fingers from the recording, whatever they were doing, so a hold that fits once fits every time.</summary>
            public float still, stillGoal;
            /// <summary>How much quicker than a calm hand this one may go, for something practised that follows its own path.</summary>
            public float brisk = 1;
            /// <summary>1 ties this hand to somebody else's: it is where it's asked to be, however its own shoulder bounces.</summary>
            public float tied;
            // Seen from the shoulder: the last place asked for, where the hand was before that and how much of the way is left, the elbow, and the wrist.
            internal bool begun; internal Vector3 last, lastSpeed, shown, was, bend; internal float left, leftSpeed;
            internal Quaternion wrist = Quaternion.identity, wristLast = Quaternion.identity, wristWas = Quaternion.identity; internal float turned, wristLeft, wristSpeed;
            internal Quaternion hold = Quaternion.identity, after = Quaternion.identity; internal float eased, easedSpeed, gone, goneSpeed, swing, takes; internal Vector3 twirl;
            // Where the hand is shown, seen from the shoulder and the body's way round, how fast it goes there, where it was asked to be on the last frame, and how far behind it still is.
            internal bool calm; internal Vector3 calmAt, calmSpeed, calmWas; internal float behind, holding = 1;
            public void To(Vector3 place, float amount = 1) { target = place; goal = amount; }
            public void Rest() { goal = 0; hand = null; brisk = 1; stillGoal = 0; tied = 0; }
        }

        private sealed class Track
        {
            public StoryMotion.Clip clip;
            public float time, speed = 1, weight, fade, share;
            public bool loop;
            public Steps steps;                                // only while the feet carry the body somewhere
        }

        public readonly string name;
        public readonly Transform root;
        public readonly SkinnedMeshRenderer skin;
        public readonly float height, leg;
        public readonly Reach left = new Reach(), right = new Reach(), leftFoot = new Reach(), rightFoot = new Reach();
        public readonly List<SkinnedMeshRenderer> outfits = new List<SkinnedMeshRenderer>();

        private readonly StoryMotion motion;
        private readonly string[] names;
        private readonly Transform[] bone;
        private readonly Quaternion[] rest;       // each bone's own turn at rest
        private readonly Quaternion[] stand;      // each bone's turn at rest, seen from the feet
        private readonly Vector3[] place;         // and where it is
        private readonly int[] fromClip;
        private readonly float[] upper;
        private readonly Quaternion[] pose, mix, over;
        private readonly List<Track> stack = new List<Track>();
        private Track gesture, lastGesture;
        private float gestureWeight, gestureGoal, lastGestureWeight;
        private readonly Dictionary<string, int> shape = new Dictionary<string, int>();
        private readonly Dictionary<string, float> face = new Dictionary<string, float>(), feeling = new Dictionary<string, float>();
        private readonly System.Random dice;

        // Where the body goes. The script or the player sets these.
        public Vector3 hipOffset;
        public Quaternion hipTilt = Quaternion.identity;
        public Vector3 lean;                      // degrees through the back: nod, twist, tip
        private Vector3 seatNow, seatSpeed, leanNow, leanSpeed;
        public Vector3? gaze;
        public float gazeWeight = 1;
        public float headFollow = 1;
        public float mouthGain = 1;
        public bool asleep;
        private float gazeNow, blinkIn, blinkAge = 9, glanceIn;
        private Vector2 glance;
        private readonly float[] mouth = new float[StoryVoice.Shapes.Length];
        private readonly int[] mouthShape = new int[StoryVoice.Shapes.Length];

        // Walking.
        public float speed, turnSpeed = 520;
        public string gaitIdle, gaitWalk, gaitRun, gaitSlow;
        private string gait;
        public bool Walking => speed > .06f;

        public Transform Bone(string part) => bone[Array.IndexOf(names, "Bip01 " + part)];
        private readonly int hips, spine, spine1, spine2, neck, head, eyeL, eyeR;
        private readonly int[] armL, armR, legL, legR;
        private readonly int[][] fingersL, fingersR;

        public readonly string wardrobe;
        public readonly FamilyFigure figure;
        public readonly SkinnedMeshRenderer clothing;
        internal readonly StoryWardrobe costume;
        private readonly Material iris;
        public StoryRig(string name, string body, StoryMotion motion, Transform parent, Material[] looks, int seed, string wardrobe = null, StoryPaint paint = null)
        {
            this.wardrobe = wardrobe;
            breathPhase = seed * 2.39996f;
            breathRate = 1.26f + (seed % 7) * .09f;
            this.name = name; this.motion = motion; dice = new System.Random(seed);
            root = new GameObject("Story." + name).transform;
            root.SetParent(parent, false);
            if (wardrobe != null) figure = FamilyFigure.For(name.ToLowerInvariant());
            var file = figure == null ? new StoryFiles.Reader(StoryFiles.Bytes(body), "SDM3") : null;
            int count = figure != null ? figure.Joints.Count : file.One<int>();
            names = new string[count]; bone = new Transform[count]; rest = new Quaternion[count];
            stand = new Quaternion[count]; place = new Vector3[count]; home = new Vector3[count];
            var bind = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                var joint = figure == null ? default : figure.Joints[i];
                names[i] = file == null ? joint.Name : file.Text();
                int above = file == null ? joint.Parent : file.One<short>();
                var at = file == null ? joint.Position : file.One<Vector3>();
                var turn = file == null ? joint.Rotation : file.One<Quaternion>();
                bone[i] = new GameObject(names[i]).transform;
                bone[i].SetParent(above < 0 ? root : bone[above], false);
                bone[i].localPosition = at; bone[i].localRotation = turn;
                rest[i] = turn; home[i] = at;
                stand[i] = above < 0 ? turn : stand[above] * turn;
                place[i] = above < 0 ? at : place[above] + stand[above] * at;
                bind[i] = Matrix4x4.TRS(place[i], stand[i], Vector3.one).inverse;
            }
            if (figure == null)
            {
                skin = clothing = Wear(ReadSkin(file, name, bind, out _), looks);
                height = skin.sharedMesh.bounds.max.y;
            }
            else
            {
                costume = new StoryWardrobe(figure, wardrobe, bind, paint);
                var fabric = paint.Textured(name + ".clothes", costume.model.Maps, 0, .78f, .72f);
                clothing = Wear(costume.body, new[] { fabric });
                var portrait = paint.Portrait(figure, costume.model.Maps, fabric, out iris);
                skin = Wear(costume.model.Head, new[] { portrait, iris });
                height = figure.Height;
            }
            var mesh = skin.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++) shape[mesh.GetBlendShapeName(i)] = i;
            for (int i = 0; i < mouthShape.Length; i++) mouthShape[i] = shape.TryGetValue(StoryVoice.Shapes[i], out int s) ? s : -1;

            int Find(string part) => Array.IndexOf(names, "Bip01 " + part);
            hips = Find("Pelvis"); spine = Find("Spine"); spine1 = Find("Spine1"); spine2 = Find("Spine2");
            neck = Find("Neck"); head = Find("Head"); eyeL = Find("LEye"); eyeR = Find("REye");
            armL = new[] { Find("L UpperArm"), Find("L Forearm"), Find("L Hand"), Find("L Clavicle") };
            armR = new[] { Find("R UpperArm"), Find("R Forearm"), Find("R Hand"), Find("R Clavicle") };
            legL = new[] { Find("L Thigh"), Find("L Calf"), Find("L Foot") };
            legR = new[] { Find("R Thigh"), Find("R Calf"), Find("R Foot") };
            int[][] Fingers(string side)
            {
                var all = new int[5][];
                for (int f = 0; f < 5; f++) all[f] = new[] { Find($"{side} Finger{f}"), Find($"{side} Finger{f}1"), Find($"{side} Finger{f}2") };
                return all;
            }
            fingersL = Fingers("L"); fingersR = Fingers("R");
            leg = (place[legL[1]] - place[legL[0]]).magnitude + (place[legL[2]] - place[legL[1]]).magnitude;

            fromClip = new int[count]; upper = new float[count];
            for (int i = 0; i < count; i++)
            {
                fromClip[i] = Array.IndexOf(motion.bones, names[i]);
                string n = names[i];
                upper[i] = n.Contains("Thigh") || n.Contains("Calf") || n.Contains("Foot") || n.Contains("Toe") || i == hips ? 0
                    : i == spine ? .2f : i == spine1 ? .5f : i == spine2 ? .85f : 1;
            }
            FindFeet();
            pose = new Quaternion[motion.bones.Length]; mix = new Quaternion[motion.bones.Length]; over = new Quaternion[motion.bones.Length];
            blinkIn = 1 + 3 * (float)dice.NextDouble();
        }

        private static Mesh ReadSkin(StoryFiles.Reader file, string name, Matrix4x4[] bind, out int[] submeshes)
        {
            int count = file.One<int>(), parts = file.One<int>();
            var mesh = ReadVertices(file, name, bind, count);
            mesh.subMeshCount = parts;
            submeshes = new int[parts];
            for (int i = 0; i < parts; i++)
            {
                file.Text();
                submeshes[i] = file.One<int>();
                mesh.SetIndices(file.Many<ushort>(submeshes[i]), MeshTopology.Triangles, i, false);
            }
            mesh.RecalculateBounds();
            int shapes = file.One<int>();
            var moved = new Vector3[count];
            for (int i = 0; i < shapes; i++)
            {
                string label = file.Text();
                int hits = file.One<int>();
                var where = file.Many<ushort>(hits);
                var by = file.Many<Vector3>(hits);
                Array.Clear(moved, 0, count);
                for (int k = 0; k < hits; k++) moved[where[k]] = by[k];
                mesh.AddBlendShapeFrame(label, 100, moved, null, null);
            }
            return mesh;
        }

        internal static Mesh ReadVertices(StoryFiles.Reader file, string name, Matrix4x4[] bind, int count)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = file.Many<Vector3>(count);
            var small = file.Many<Small4>(count);
            var normals = new Vector3[count];
            for (int i = 0; i < count; i++) normals[i] = new Vector3(small[i].x, small[i].y, small[i].z).normalized;
            mesh.normals = normals;
            small = file.Many<Small4>(count);
            var tangents = new Vector4[count];
            for (int i = 0; i < count; i++)
            {
                var along = new Vector3(small[i].x, small[i].y, small[i].z).normalized;
                tangents[i] = new Vector4(along.x, along.y, along.z, small[i].w < 0 ? -1 : 1);
            }
            mesh.tangents = tangents;
            mesh.uv = file.Many<Vector2>(count);
            var who = file.Many<Byte4>(count);
            var how = file.Many<Byte4>(count);
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
                weights[i] = new BoneWeight
                {
                    boneIndex0 = who[i].x, boneIndex1 = who[i].y, boneIndex2 = who[i].z, boneIndex3 = who[i].w,
                    weight0 = how[i].x / 255f, weight1 = how[i].y / 255f, weight2 = how[i].z / 255f, weight3 = how[i].w / 255f
                };
            mesh.boneWeights = weights;
            mesh.bindposes = bind;
            return mesh;
        }

        private SkinnedMeshRenderer Wear(Mesh mesh, Material[] looks)
        {
            var layer = new GameObject(mesh.name + ".skin").AddComponent<SkinnedMeshRenderer>();
            layer.transform.SetParent(root, false);
            layer.sharedMesh = mesh;
            layer.bones = bone;
            layer.rootBone = bone[0];
            layer.sharedMaterials = looks;
            layer.quality = SkinQuality.Bone4;
            layer.updateWhenOffscreen = true;
            layer.shadowCastingMode = ShadowCastingMode.On;
            return layer;
        }

        /// <summary>A second skin over the first, made for this body and moved by the same bones.</summary>
        public SkinnedMeshRenderer Outfit(string file, Material[] looks)
        {
            var bind = new Matrix4x4[bone.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.TRS(place[i], stand[i], Vector3.one).inverse;
            var mesh = ReadSkin(new StoryFiles.Reader(StoryFiles.Bytes(file), "SDM3"), name + ".suit", bind, out _);
            var layer = Wear(mesh, looks);
            outfits.Add(layer);
            return layer;
        }

        public Transform[] Bones => bone;
        public Vector3 RestPlace(string part) => place[Array.IndexOf(names, "Bip01 " + part)];
        public Quaternion RestTurn(string part) => stand[Array.IndexOf(names, "Bip01 " + part)];

        // ---- motion ----------------------------------------------------------

        public void Play(string clip, float fade = .3f, float rate = 1, bool loop = true, float from = 0)
        {
            gait = null;
            Blend(clip, fade, rate, loop, from);
        }

        private Track Blend(string clip, float fade, float rate, bool loop, float from)
        {
            var track = new Track { clip = motion[clip], fade = fade, speed = rate, loop = loop, time = from, weight = fade <= 0 || stack.Count == 0 ? 1 : 0 };
            stack.Add(track);
            return track;
        }

        public string Playing => stack.Count == 0 ? "" : stack[stack.Count - 1].clip.name;
        public float PlayingTime { get => stack.Count == 0 ? 0 : stack[stack.Count - 1].time; set { if (stack.Count > 0) stack[stack.Count - 1].time = value; } }
        public bool Finished => stack.Count == 0 || !stack[stack.Count - 1].loop && stack[stack.Count - 1].time >= stack[stack.Count - 1].clip.Seconds;

        /// <summary>Arms, back and head follow another recording while the legs keep going.</summary>
        public void Gesture(string clip, float amount = 1, float from = 0, float rate = 1, bool loop = true)
        {
            if (StoryMoves.SoftChanges && gestureWeight > .001f) { lastGesture = gesture; lastGestureWeight = gestureWeight; gestureWeight = 0; }
            gesture = new Track { clip = motion[clip], loop = loop, time = from, speed = rate };
            gestureGoal = amount;
        }
        public void EndGesture() => gestureGoal = 0;

        public void Gaits(string idle, string slow, string walk, string run) 
        {
            gaitIdle = idle; gaitSlow = slow; gaitWalk = walk; gaitRun = run;
            foreach (string clip in new[] { slow, walk, run }) StrideOf(clip);
        }

        /// <summary>Carries the actor across the ground with feet that match the speed.</summary>
        public void Move(Vector3 wanted, float seconds, bool face = true)
        {
            wanted.y = 0;
            float goal = wanted.magnitude;
            if (StoryMoves.EasyTurns) { Head(wanted, seconds, face); return; }
            speed = Mathf.MoveTowards(speed, goal, seconds * (goal > speed ? 4.5f : 7f));
            if (goal > .01f && face) Face(wanted, seconds, turnSpeed);
            var way = goal > .01f ? wanted / goal : root.forward;
            drive = way * speed;
            root.position += way * (speed * seconds); walked += way * (speed * seconds);
            Step();
        }

        private void Step()
        {
            if (StoryMoves.EvenSteps) { StepEvenly(); return; }
            float scale = leg / motion[gaitWalk].leg;
            string next = speed < .06f ? gaitIdle : speed < 1.02f * scale ? gaitSlow : speed < 2.1f * scale ? gaitWalk : gaitRun;
            if (next != gait)
            {
                float phase = 0;
                bool stepping = gait != null && gait != gaitIdle && stack.Count > 0;
                if (stepping) { var old = stack[stack.Count - 1]; phase = Mathf.Repeat(old.time, old.clip.Seconds) / old.clip.Seconds; }
                var clip = motion[next];
                var track = Blend(next, next == gaitIdle ? .28f : .22f, 1, true, stepping && next != gaitIdle ? phase * clip.Seconds : next == gaitIdle ? (float)dice.NextDouble() * clip.Seconds : 0);
                if (next != gaitIdle) track.steps = StrideOf(next);
                gait = next;
            }
            if (next != gaitIdle) stack[stack.Count - 1].speed = Mathf.Clamp(speed / Mathf.Max(.2f, motion[next].drift.magnitude * scale), .35f, 2.2f);
        }

        public void Stand(float fade = .3f) { speed = 0; drive = Vector3.zero; gait = gaitIdle; Blend(gaitIdle, fade, 1, true, (float)dice.NextDouble() * motion[gaitIdle].Seconds); }

        // ---- feelings --------------------------------------------------------

        public void Feel(string what, float amount) => feeling[what] = amount;
        public void Calm() { foreach (var key in new List<string>(feeling.Keys)) feeling[key] = 0; }
        public void Speak(float[] shapes) { for (int i = 0; i < mouth.Length; i++) mouth[i] = shapes == null ? 0 : shapes[i]; }

        // ---- one moment ------------------------------------------------------

        public void Tick(float seconds)
        {
            Vector3 seat = Vector3.zero, top = Vector3.zero;
            if (StoryMoves.EasyTurns) Coast(seconds);
            if (StoryMoves.EvenSteps) Stride(seconds);
            for (int k = 0; k < stack.Count; k++)
            {
                var track = stack[k];
                if (track.steps == null || !StoryMoves.EvenSteps) track.time += seconds * track.speed;
                if (track.weight < 1) track.weight = Mathf.Min(1, track.weight + seconds / Mathf.Max(track.fade, .001f));
            }
            // A finished fade hides everything under it.
            for (int k = stack.Count - 1; k > 0; k--) if (stack[k].weight >= 1) { stack.RemoveRange(0, k); break; }
            for (int k = 0; k < stack.Count; k++)
            {
                var track = stack[k];
                motion.Sample(track.clip, track.time, track.loop, k == 0 ? pose : mix, out var at);
                at *= leg / track.clip.leg; top = at;
                if (k == 0) { seat = at; track.share = 1; continue; }
                float w = Mathf.SmoothStep(0, 1, track.weight);
                for (int under = 0; under < k; under++) stack[under].share *= 1 - w;
                track.share = w;
                seat = Vector3.Lerp(seat, at, w);
                for (int i = 0; i < pose.Length; i++) pose[i] = Quaternion.Slerp(pose[i], mix[i], w);
            }
            if (StoryMoves.HeldFeet && stack.Count > 0) Plan(seat, top, stack.Count > 1 ? mix : pose, seconds);
            if (lastGestureWeight > 0)
            {
                // The gesture before this one gives way as the new one comes in.
                lastGestureWeight = Mathf.MoveTowards(lastGestureWeight, 0, seconds * 3.2f); lastGesture.time += seconds * lastGesture.speed;
                motion.Sample(lastGesture.clip, lastGesture.time, lastGesture.loop, over, out _);
                float gone = Mathf.SmoothStep(0, 1, lastGestureWeight);
                for (int i = 0; i < bone.Length; i++) if (fromClip[i] >= 0 && upper[i] > 0) pose[fromClip[i]] = Quaternion.Slerp(pose[fromClip[i]], over[fromClip[i]], gone * upper[i]);
            }
            gestureWeight = Mathf.MoveTowards(gestureWeight, gesture == null ? 0 : gestureGoal, seconds * 3.2f);
            bool extra = gesture != null && gestureWeight > .001f;
            if (extra)
            {
                gesture.time += seconds * gesture.speed;
                motion.Sample(gesture.clip, gesture.time, gesture.loop, over, out _);
            }
            float g = Mathf.SmoothStep(0, 1, gestureWeight);
            for (int i = 0; i < bone.Length; i++)
            {
                int c = fromClip[i];
                if (c < 0 || stack.Count == 0) { bone[i].localRotation = rest[i]; continue; }
                var turn = pose[c];
                if (extra && upper[i] > 0) turn = Quaternion.Slerp(turn, over[c], g * upper[i]);
                bone[i].localRotation = turn;
            }
            if (StoryMoves.SteadyShoulders) { bone[armL[3]].localPosition = home[armL[3]]; bone[armR[3]].localPosition = home[armR[3]]; }
            if (StoryMoves.SoftChanges && !cut)
            {
                seatNow = Vector3.SmoothDamp(seatNow, hipOffset, ref seatSpeed, .07f, 99, seconds);
                leanNow = Vector3.SmoothDamp(leanNow, lean, ref leanSpeed, .07f, 9999, seconds);
            }
            else { seatNow = hipOffset; leanNow = lean; seatSpeed = leanSpeed = Vector3.zero; }
            if (stack.Count > 0) bone[hips].localPosition = seat + seatNow;
            if (hipTilt != Quaternion.identity) bone[hips].localRotation = hipTilt * bone[hips].localRotation;
            Vector3 posture = leanNow;
            if (wardrobe != null) posture += Bearing(seconds);
            if (posture != Vector3.zero)
            {
                var part = Quaternion.Euler(posture / 3f);
                foreach (int i in new[] { spine, spine1, spine2 })
                    bone[i].rotation = root.rotation * part * Quaternion.Inverse(root.rotation) * bone[i].rotation;
            }
            if (StoryMoves.HeldFeet && stack.Count > 0) Legs(seconds);
            cutNow = cut; cut = false;
            Look(seconds);
            Limb(armL, left, seconds, true, -1);
            Limb(armR, right, seconds, true, 1);
            Limb(legL, leftFoot, seconds, false, -1);
            Limb(legR, rightFoot, seconds, false, 1);
            Still(fingersL, left.still); Still(fingersR, right.still);
            Curl(fingersL, armL[2], left.grip, 1);
            Curl(fingersR, armR[2], right.grip, -1);
            Face(seconds);
        }

        public Vector3 Eyes => (bone[eyeL].position + bone[eyeR].position) * .5f;
        public Vector3 HeadForward => bone[head].rotation * Quaternion.Inverse(stand[head]) * Vector3.forward;
        private Vector3 HeadUp => bone[head].rotation * Quaternion.Inverse(stand[head]) * Vector3.up;
        public Vector3 ChestForward => bone[spine2].rotation * Quaternion.Inverse(stand[spine2]) * Vector3.forward;
        public Vector3 ChestUp => bone[spine2].rotation * Quaternion.Inverse(stand[spine2]) * Vector3.up;

        // Where the head and eyes are pointed now, in degrees from straight ahead.
        private Vector2 headTurn, headSpeed, eyeTurn, eyeSpeed;
        private readonly Quaternion[] nod = new Quaternion[2]; private bool nodding;      // neck and head as they were a moment ago

        /// <summary>The nearest a neck can get to looking that way. Something behind stays on the side it was on.</summary>
        private static Vector2 Limit(Vector3 aim, Quaternion frame, float side, float up, float down, float now)
        {
            var local = Quaternion.Inverse(frame) * aim;
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(yaw) > 120 && Mathf.Abs(now) > 5) yaw = Mathf.Abs(yaw) * Mathf.Sign(now);
            float pitch = Mathf.Asin(Mathf.Clamp(local.y / Mathf.Max(local.magnitude, 1e-5f), -1, 1)) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(yaw, -side, side), Mathf.Clamp(pitch, -down, up));
        }
        private static Vector2 Settle(Vector2 now, Vector2 goal, ref Vector2 speed, float time, float most, float seconds) =>
            seconds <= 0 ? now : new Vector2(Mathf.SmoothDamp(now.x, goal.x, ref speed.x, time, most, seconds), Mathf.SmoothDamp(now.y, goal.y, ref speed.y, time, most, seconds));

        private void Look(float seconds)
        {
            gazeNow = Mathf.MoveTowards(gazeNow, gaze.HasValue ? gazeWeight : 0, seconds * 2.6f);
            glanceIn -= seconds;
            if (glanceIn < 0)
            {
                glanceIn = .5f + 2.4f * (float)dice.NextDouble();
                glance = new Vector2((float)dice.NextDouble() - .5f, (float)dice.NextDouble() - .5f) * (gaze.HasValue ? 5 : 16);
            }
            var chest = Quaternion.LookRotation(ChestForward, ChestUp);
            var wish = gaze.HasValue ? (gaze.Value - Eyes).normalized : HeadForward;
            headTurn = Settle(headTurn, Limit(wish, chest, 72, 46, 42, headTurn.x), ref headSpeed, .17f, 420, seconds);
            if (gazeNow > .001f && headFollow > 0)
            {
                var aim = chest * (Quaternion.Euler(-headTurn.y + speechNod, headTurn.x, 0) * Vector3.forward);
                // The shoulders hang from the neck in this skeleton. They stay where they are when the head turns.
                Vector3 pl = bone[armL[3]].position, pr = bone[armR[3]].position; Quaternion ql = bone[armL[3]].rotation, qr = bone[armR[3]].rotation;
                float amount = Mathf.SmoothStep(0, 1, gazeNow) * headFollow;
                for (int part = 0; part < 2; part++)
                {
                    var now = Quaternion.LookRotation(HeadForward, HeadUp);
                    var want = Quaternion.LookRotation(aim, Vector3.Slerp(HeadUp, Vector3.up, .85f));
                    var by = Quaternion.Slerp(Quaternion.identity, want * Quaternion.Inverse(now), amount * (part == 0 ? .42f : .9f));
                    var joint = bone[part == 0 ? neck : head];
                    joint.rotation = by * joint.rotation;
                    if (StoryMoves.SoftChanges)
                    {
                        // There are two ways round to look straight behind. A neck changes over in its own time.
                        if (!cutNow && nodding) joint.localRotation = Quaternion.RotateTowards(nod[part], joint.localRotation, 480 * seconds);
                        nod[part] = joint.localRotation;
                    }
                    if (part == 0) { bone[armL[3]].SetPositionAndRotation(pl, ql); bone[armR[3]].SetPositionAndRotation(pr, qr); }
                }
                nodding = true;
            }
            else nodding = false;
            // Eyes arrive first. The head follows.
            var frame = Quaternion.LookRotation(HeadForward, HeadUp);
            var seen = gaze.HasValue ? Limit(wish, frame, 27, 17, 20, eyeTurn.x) * gazeNow : Vector2.zero;
            eyeTurn = Settle(eyeTurn, seen + glance * .55f, ref eyeSpeed, .035f, 900, seconds);
            var turn = frame * Quaternion.Euler(-eyeTurn.y, eyeTurn.x, 0) * Quaternion.Inverse(frame);
            foreach (int eye in new[] { eyeL, eyeR })
            {
                bone[eye].localRotation = rest[eye];
                bone[eye].rotation = turn * bone[eye].rotation;
            }
        }

        private void Limb(int[] chain, Reach reach, float seconds, bool arm, int side)
        {
            reach.weight = Mathf.MoveTowards(reach.weight, reach.goal, seconds * reach.speed);
            reach.grip = Mathf.MoveTowards(reach.grip, reach.gripGoal, seconds * 5);
            reach.still = Mathf.MoveTowards(reach.still, reach.stillGoal, seconds * 5);
            bool soft = StoryMoves.SoftChanges;
            float weight = Mathf.SmoothStep(0, 1, reach.weight), w = weight;
            if (soft)
            {
                // An arm that changes its mind half way slows down before it turns back. A long way takes longer.
                float way = Mathf.InverseLerp(.10f, .60f, (reach.target - bone[chain[2]].position).magnitude);
                reach.eased = cutNow ? w : Mathf.SmoothDamp(reach.eased, w, ref reach.easedSpeed, Mathf.Lerp(.035f, .085f, way), 99, seconds);
                if (cutNow) { reach.easedSpeed = 0; reach.gone = 0; }
                w = Mathf.Clamp01(reach.eased);
            }
            bool calm = arm && soft && StoryMoves.CalmHands;
            // A calm hand that has come home hands the arm back to the recording over a moment, elbow and all.
            bool home = soft && reach.weight <= .0001f && w < .001f;
            if (calm) reach.holding = home && reach.calm && reach.behind < .004f * Size ? Mathf.MoveTowards(reach.holding, 0, seconds / .15f) : 1;
            if (soft ? home && (!calm || !reach.calm || reach.holding <= 0) : reach.weight <= .0001f)
            {
                reach.calm = false; reach.holding = 1;
                if (reach.begun) { reach.gone = soft && !cutNow ? 1 : 0; reach.goneSpeed = 0; }
                reach.begun = false;
                if (reach.gone <= .001f) return;
                // The hand comes back to the recording a moment after the arm.
                reach.gone = Mathf.SmoothDamp(reach.gone, 0, ref reach.goneSpeed, .06f, 99, seconds);
                bone[chain[2]].localRotation *= Quaternion.Slerp(Quaternion.identity, reach.after, reach.gone);
                return;
            }
            Transform a = bone[chain[0]], b = bone[chain[1]], c = bone[chain[2]];
            Quaternion fromA = a.rotation, fromB = b.rotation, fromC = c.rotation;
            Vector3 s = a.position, elbow = b.position, wrist = c.position;
            var held = c.rotation;
            float upperLength = (elbow - s).magnitude, lower = (wrist - elbow).magnitude;
            var to = soft ? Round(wrist - s, Aim(reach, s, seconds) - s, root.rotation * new Vector3(arm ? side * .4f : 0, -.2f, 1), w) : Vector3.Lerp(wrist, reach.target, w) - s;
            if (soft && !arm && StoryMoves.HeldFeet && StoryMoves.SoftLandings)
            {
                // Tuck the foot on its way back from a guided pose, as in a
                // step. A foot already in place needs no extra clearance.
                float arc = Mathf.Min(.12f * Size, .22f * Flat(reach.target - wrist).magnitude);
                float returning = Mathf.SmoothStep(0, 1, (w - weight) / .025f);
                to += Flat(wrist - s - to) * (returning * Mathf.SmoothStep(0, 1, 1 - w / .15f));
                to.y += arc * (4 * w * (1 - w)) * returning;
            }
            if (calm) to = Calm(reach, to, seconds);
            float far = Mathf.Clamp(soft ? Mathf.Lerp(to.magnitude, Stretch(to.magnitude, upperLength + lower, .05f), arm ? 1 : w) : to.magnitude, Mathf.Abs(upperLength - lower) + .01f, (upperLength + lower) * .9985f);
            var along = to.normalized;
            Vector3 hint = reach.pole != Vector3.zero ? reach.pole
                : arm ? root.rotation * new Vector3(side * .55f, -1, -.45f) : root.rotation * new Vector3(side * .12f, .1f, 1);
            // Blend the bend from the recording so elbows don't pop.
            var was = soft ? Quaternion.FromToRotation(wrist - s, along) * Vector3.ProjectOnPlane(elbow - s, (wrist - s).normalized) : Vector3.ProjectOnPlane(elbow - s, along);
            var bend = soft ? Elbow(reach, was, Vector3.ProjectOnPlane(hint, along), along, w, seconds) : Vector3.Slerp(was.sqrMagnitude > 1e-6f ? was.normalized : hint, Vector3.ProjectOnPlane(hint, along).normalized, w);
            // When a guided foot returns to the floor, ease the knee back to
            // the supporting leg's bend before the reach stops driving it.
            if (soft && !arm && StoryMoves.HeldFeet && StoryMoves.SoftLandings &&
                reach.goal == 0 && w < .15f && was.sqrMagnitude > 1e-6f)
                bend = Vector3.Slerp(was.normalized, bend, Mathf.SmoothStep(0, 1, w / .15f));
            bend = Vector3.ProjectOnPlane(bend, along).normalized;
            float cos = Mathf.Clamp((upperLength * upperLength + far * far - lower * lower) / (2 * upperLength * far), -1, 1);
            var knee = s + along * (cos * upperLength) + bend * (Mathf.Sqrt(1 - cos * cos) * upperLength);
            a.rotation = Quaternion.FromToRotation(elbow - s, knee - s) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, s + along * far - b.position) * b.rotation;
            if (soft)
            {
                c.rotation = Wrist(reach, arm ? c.rotation : held, w, seconds); reach.begun = true;
                if (arm && StoryMoves.HeldThings) Forearm(b, c, chain[2], .5f * w * Mathf.SmoothStep(0, 1, reach.turned));
            }
            else c.rotation = reach.hand.HasValue ? Quaternion.Slerp(arm ? c.rotation : held, reach.hand.Value, w) : arm ? c.rotation : held;
            if (calm && reach.holding < 1)
            {
                float keep = Mathf.SmoothStep(0, 1, reach.holding);
                a.rotation = Quaternion.Slerp(fromA, a.rotation, keep); b.rotation = Quaternion.Slerp(fromB, b.rotation, keep); c.rotation = Quaternion.Slerp(fromC, c.rotation, keep);
            }
        }

        /// <summary>
        /// A hand goes where it's asked at the speed a person's would. It gathers speed, tops out and slows down to arrive,
        /// and a place that moves slowly, like a hand held while walking or a fence being lifted, is followed without falling behind.
        /// Before this a reach took a fifth of a second however far it went, and the hand flew out at up to five metres a second.
        /// </summary>
        private Vector3 Calm(Reach reach, Vector3 to, float seconds)
        {
            var wanted = Quaternion.Inverse(root.rotation) * to;
            if (!reach.calm || cutNow || seconds <= 0)
            {
                reach.calm = true; reach.calmAt = reach.calmWas = wanted; reach.calmSpeed = Vector3.zero; reach.behind = 0;
                return to;
            }
            float top = HandTop * Size * reach.brisk, push = HandPush * Size * reach.brisk;
            var moving = (wanted - reach.calmWas) / seconds; reach.calmWas = wanted;
            if (moving.magnitude > top) moving = Vector3.zero;                          // it jumped somewhere new: travel there
            var gap = wanted - reach.calmAt; float far = gap.magnitude;
            float close = Mathf.Min(top, Mathf.Sqrt(2 * push * far));
            if (reach.brisk > 1) close = Mathf.Min(close, 14 * far);                    // it follows a path of its own, so the last bit doesn't overshoot
            var go = moving + (far > 1e-5f ? gap / far * close : Vector3.zero);
            if (go.magnitude > top) go = go.normalized * top;
            reach.calmSpeed = Vector3.MoveTowards(reach.calmSpeed, go, push * 1.5f * seconds);
            var step = reach.calmSpeed * seconds;
            if (Vector3.Dot(step, gap) > 0 && step.sqrMagnitude >= gap.sqrMagnitude && moving == Vector3.zero) { reach.calmAt = wanted; reach.calmSpeed = Vector3.zero; }
            else reach.calmAt += step;
            if (reach.tied > 0) { reach.calmAt = Vector3.Lerp(reach.calmAt, wanted, reach.tied); reach.calmSpeed = Vector3.Lerp(reach.calmSpeed, moving, reach.tied); }
            reach.behind = (wanted - reach.calmAt).magnitude;
            return root.rotation * reach.calmAt;
        }

        /// <summary>The fastest a grown-up's hand goes when it reaches, in metres a second, and how quickly it gets up to that. Children scale down.</summary>
        private const float HandTop = 1.6f, HandPush = 7f;

        /// <summary>From one place to another round the joint, never through it. From behind or above, it goes past the front.</summary>
        private static Vector3 Round(Vector3 from, Vector3 to, Vector3 front, float t)
        {
            if (t <= 0) return from;
            if (t >= 1) return to;
            float far = Mathf.Lerp(from.magnitude, to.magnitude, t), wide = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(100, 150, Vector3.Angle(from, to)));
            Vector3 a = from.normalized, b = to.normalized, way = wide < 1 ? Vector3.Slerp(a, b, t) : Vector3.zero;
            if (wide > 0) { var c = front.normalized; way = Vector3.Slerp(wide < 1 ? way : c, Vector3.Slerp(Vector3.Slerp(a, c, t), Vector3.Slerp(c, b, t), t), wide); }
            return way.normalized * far;
        }

        /// <summary>Something new to reach for isn't where the last thing was. The hand travels there.</summary>
        private Vector3 Aim(Reach reach, Vector3 shoulder, float seconds)
        {
            var at = Quaternion.Inverse(root.rotation) * (reach.target - shoulder);
            if (!reach.begun || cutNow) { reach.left = 0; reach.lastSpeed = Vector3.zero; }
            else if (seconds > 0)
            {
                if ((at - reach.last - reach.lastSpeed * seconds).magnitude > .012f + seconds)
                {
                    reach.was = reach.shown; reach.left = 1; reach.leftSpeed = 0; reach.lastSpeed = Vector3.zero;
                    reach.takes = Mathf.Lerp(.13f, .30f, Mathf.InverseLerp(20, 130, Vector3.Angle(reach.was, at)));       // further round takes longer
                }
                else reach.lastSpeed = (at - reach.last) / seconds;
                reach.left = Mathf.SmoothDamp(reach.left, 0, ref reach.leftSpeed, reach.takes, 99, seconds);
            }
            reach.last = at;
            reach.shown = reach.left > .0005f ? Vector3.Slerp(at, reach.was, reach.left) : at;
            return shoulder + root.rotation * reach.shown;
        }

        /// <summary>Arms and legs get straight little by little. Locking and unlocking at full length is what makes a knee snap.</summary>
        internal static float Stretch(float far, float full, float part)
        {
            float give = full * part, from = full - give;
            return far <= from ? far : from + give * (1 - Mathf.Exp((from - far) / give));
        }

        /// <summary>Which way an elbow or a knee points. It swings round the arm, and never changes sides at once.</summary>
        private Vector3 Elbow(Reach reach, Vector3 was, Vector3 hint, Vector3 along, float w, float seconds)
        {
            if (was.sqrMagnitude < 1e-6f) was = hint;
            var bend = Quaternion.AngleAxis(Vector3.SignedAngle(was, hint, along) * w, along) * was.normalized;
            var last = Vector3.ProjectOnPlane(root.rotation * reach.bend, along);
            if (reach.begun && !cutNow && last.sqrMagnitude > .01f)
                bend = Quaternion.AngleAxis(Mathf.SmoothDamp(0, Vector3.SignedAngle(last, bend, along), ref reach.swing, .05f, 700, seconds), along) * last.normalized;
            else reach.swing = 0;
            reach.bend = Quaternion.Inverse(root.rotation) * bend;
            return bend;
        }

        /// <summary>A hand that lets go keeps its turn while the arm comes down.</summary>
        private Quaternion Wrist(Reach reach, Quaternion own, float w, float seconds)
        {
            bool turns = reach.hand.HasValue;
            if (turns)
            {
                var want = Quaternion.Inverse(root.rotation) * reach.hand.Value;
                if (!reach.begun || cutNow || reach.turned <= 0) reach.wristLeft = 0;
                else if (Quaternion.Angle(want, reach.wristLast) > 4 + 240 * seconds) { reach.wristWas = reach.wrist; reach.wristLeft = 1; reach.wristSpeed = 0; }
                reach.wristLeft = Mathf.SmoothDamp(reach.wristLeft, 0, ref reach.wristSpeed, .13f, 99, seconds);
                reach.wristLast = want;
                reach.wrist = reach.wristLeft > .0005f ? Quaternion.Slerp(want, reach.wristWas, reach.wristLeft) : want;
            }
            if (!reach.begun) reach.turned = turns ? 1 : 0;
            else if (turns || reach.goal > 0) reach.turned = Mathf.MoveTowards(reach.turned, turns ? 1 : 0, seconds * reach.speed);
            var now = Quaternion.Inverse(root.rotation) * (reach.turned <= 0 ? own : Quaternion.Slerp(own, root.rotation * reach.wrist, w * Mathf.SmoothStep(0, 1, reach.turned)));
            // Whatever turn the last reach left in the hand, this one starts from.
            if (!reach.begun || cutNow) { reach.hold = !cutNow && reach.gone > .001f ? Quaternion.Inverse(root.rotation) * own * Quaternion.Slerp(Quaternion.identity, reach.after, reach.gone) : now; reach.twirl = Vector3.zero; }
            (now * Quaternion.Inverse(reach.hold)).ToAngleAxis(out float round, out var axis);
            if (round > 180) round -= 360;
            var by = Mathf.Abs(round) < .001f ? Vector3.zero : Vector3.SmoothDamp(Vector3.zero, axis * round, ref reach.twirl, .04f / reach.brisk, 1200, seconds);
            if (by.sqrMagnitude > 1e-9f) reach.hold = Quaternion.AngleAxis(by.magnitude, by.normalized) * reach.hold;
            reach.after = Quaternion.Inverse(Quaternion.Inverse(root.rotation) * own) * reach.hold;
            return root.rotation * reach.hold;
        }

        /// <summary>
        /// A palm turns over with the whole forearm, not at the wrist alone. The forearm takes this share of how far the hand is
        /// rolled, so the wrist's skin doesn't wring itself thin. The elbow, the wrist and the hand stay where they are.
        /// </summary>
        private void Forearm(Transform fore, Transform hand, int which, float share)
        {
            if (share <= .001f) return;
            var along = (hand.position - fore.position).normalized; var keep = hand.rotation;
            var rolled = Quaternion.Inverse(fore.rotation) * keep * Quaternion.Inverse(rest[which]); var axis = Quaternion.Inverse(fore.rotation) * along;
            float roll = 2 * Mathf.Rad2Deg * Mathf.Atan2(rolled.x * axis.x + rolled.y * axis.y + rolled.z * axis.z, rolled.w);
            if (roll > 180) roll -= 360; else if (roll < -180) roll += 360;
            fore.rotation = Quaternion.AngleAxis(Mathf.Clamp(roll, -120, 120) * share, along) * fore.rotation;
            hand.rotation = keep;
        }

        /// <summary>A turn for the hand bone that points the fingers one way and the palm another.</summary>
        public Quaternion HandTurn(bool isLeft, Vector3 fingers, Vector3 palm)
        {
            int hand = (isLeft ? armL : armR)[2];
            HandAxes(isLeft, out var along, out var face);
            var from = Quaternion.LookRotation(along, face);
            var to = Quaternion.LookRotation(fingers, palm);
            return to * Quaternion.Inverse(from) * stand[hand];
        }

        private void HandAxes(bool isLeft, out Vector3 along, out Vector3 palm)
        {
            var arm = isLeft ? armL : armR;
            var fingers = isLeft ? fingersL : fingersR;
            along = (place[fingers[2][0]] - place[arm[2]]).normalized;
            var across = (place[fingers[1][0]] - place[fingers[4][0]]).normalized;   // toward the first finger
            palm = Vector3.Cross(along, across).normalized * (isLeft ? 1 : -1);
            if (Vector3.Dot(palm, Vector3.down) < 0) palm = -palm;                    // palms face down at rest
        }

        private void Still(int[][] fingers, float amount)
        {
            if (amount <= .001f) return;
            float w = Mathf.SmoothStep(0, 1, amount);
            foreach (var finger in fingers) foreach (int joint in finger) bone[joint].localRotation = Quaternion.Slerp(bone[joint].localRotation, rest[joint], w);
        }

        private void Curl(int[][] fingers, int hand, float amount, int side)
        {
            if (amount <= .001f) return;
            HandAxes(side > 0, out var along, out var palm);
            var turned = bone[hand].rotation * Quaternion.Inverse(stand[hand]);
            Vector3 l = turned * along, p = turned * palm;
            var axis = Vector3.Cross(l, p).normalized;
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                {
                    float angle = f == 0 ? (j == 0 ? 14 : 24) : j == 0 ? 52 : j == 1 ? 64 : 40;
                    var joint = bone[fingers[f][j]];
                    // Both thumbs come in across the palm. The left one used to turn the right one's way, and stuck out.
                    joint.rotation = Quaternion.AngleAxis(angle * amount, f == 0 ? Vector3.Slerp(axis, StoryMoves.HeldThings ? l * -side : l, .5f) : axis) * joint.rotation;
                }
        }

        private void Face(float seconds)
        {
            if (wardrobe != null) { AnimateFace(seconds); return; }
            blinkIn -= seconds; blinkAge += seconds;
            if (blinkIn < 0) { blinkAge = 0; blinkIn = 1.6f + 3.8f * (float)dice.NextDouble(); }
            float lid = asleep ? 1 : blinkAge < .07f ? blinkAge / .07f : blinkAge < .12f ? 1 : Mathf.Clamp01(1 - (blinkAge - .12f) / .12f);
            foreach (var pair in feeling)
            {
                face.TryGetValue(pair.Key, out float now);
                face[pair.Key] = Mathf.Lerp(now, pair.Value, 1 - Mathf.Exp(-7 * seconds));
            }
            foreach (var pair in face)
                if (shape.TryGetValue(pair.Key, out int s)) skin.SetBlendShapeWeight(s, Mathf.Clamp(pair.Value * 100, 0, 120));
            face.TryGetValue("blinkL", out float held);
            if (shape.TryGetValue("blinkL", out int bl)) skin.SetBlendShapeWeight(bl, Mathf.Max(lid, held) * 100);
            if (shape.TryGetValue("blinkR", out int br)) skin.SetBlendShapeWeight(br, Mathf.Max(lid, held) * 100);
            for (int i = 0; i < mouth.Length; i++)
                if (mouthShape[i] >= 0) skin.SetBlendShapeWeight(mouthShape[i], mouth[i] * 100 * mouthGain);
        }
    }
}
