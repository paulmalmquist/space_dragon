using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// One member of the family: a body, recorded motion, and the small things
    /// recordings can't know, such as where to look, whose hand to hold and what
    /// the mouth is saying.
    /// </summary>
    internal sealed class StoryRig
    {
        public sealed class Reach
        {
            public Vector3 target, pole;
            public Quaternion? hand;
            public float goal, weight, speed = 5;
            public float grip, gripGoal;
            public void To(Vector3 place, float amount = 1) { target = place; goal = amount; }
            public void Rest() { goal = 0; hand = null; }
        }

        private sealed class Track
        {
            public StoryMotion.Clip clip;
            public float time, speed = 1, weight, fade;
            public bool loop;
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
        private Track gesture;
        private float gestureWeight, gestureGoal;
        private readonly Dictionary<string, int> shape = new Dictionary<string, int>();
        private readonly Dictionary<string, float> face = new Dictionary<string, float>(), feeling = new Dictionary<string, float>();
        private readonly System.Random dice;

        // Where the body goes. The script or the player sets these.
        public Vector3 hipOffset;
        public Quaternion hipTilt = Quaternion.identity;
        public Vector3 lean;                      // degrees through the back: nod, twist, tip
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

        public StoryRig(string name, string body, StoryMotion motion, Transform parent, Material[] looks, int seed)
        {
            this.name = name; this.motion = motion; dice = new System.Random(seed);
            root = new GameObject("Story." + name).transform;
            root.SetParent(parent, false);
            var file = new StoryFiles.Reader(StoryFiles.Bytes(body), "SDM3");
            int count = file.One<int>();
            names = new string[count]; bone = new Transform[count]; rest = new Quaternion[count];
            stand = new Quaternion[count]; place = new Vector3[count];
            var bind = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                names[i] = file.Text();
                int above = file.One<short>();
                var at = file.One<Vector3>();
                var turn = file.One<Quaternion>();
                bone[i] = new GameObject(names[i]).transform;
                bone[i].SetParent(above < 0 ? root : bone[above], false);
                bone[i].localPosition = at; bone[i].localRotation = turn;
                rest[i] = turn;
                stand[i] = above < 0 ? turn : stand[above] * turn;
                place[i] = above < 0 ? at : place[above] + stand[above] * at;
                bind[i] = Matrix4x4.TRS(place[i], stand[i], Vector3.one).inverse;
            }
            var mesh = ReadSkin(file, name, bind, out int[] order);
            skin = Wear(mesh, looks);
            height = mesh.bounds.max.y;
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
            pose = new Quaternion[motion.bones.Length]; mix = new Quaternion[motion.bones.Length]; over = new Quaternion[motion.bones.Length];
            blinkIn = 1 + 3 * (float)dice.NextDouble();
        }

        private static Mesh ReadSkin(StoryFiles.Reader file, string name, Matrix4x4[] bind, out int[] submeshes)
        {
            int count = file.One<int>(), parts = file.One<int>();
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
            gesture = new Track { clip = motion[clip], loop = loop, time = from, speed = rate };
            gestureGoal = amount;
        }
        public void EndGesture() => gestureGoal = 0;

        public void Gaits(string idle, string slow, string walk, string run) { gaitIdle = idle; gaitSlow = slow; gaitWalk = walk; gaitRun = run; }

        /// <summary>Carries the actor across the ground with feet that match the speed.</summary>
        public void Move(Vector3 wanted, float seconds, bool face = true)
        {
            wanted.y = 0;
            float goal = wanted.magnitude;
            speed = Mathf.MoveTowards(speed, goal, seconds * (goal > speed ? 4.5f : 7f));
            if (goal > .01f && face)
                root.rotation = Quaternion.RotateTowards(root.rotation, Quaternion.LookRotation(wanted), turnSpeed * seconds);
            var way = goal > .01f ? wanted / goal : root.forward;
            root.position += way * (speed * seconds);
            Step();
        }

        private void Step()
        {
            float scale = leg / motion[gaitWalk].leg;
            string next = speed < .06f ? gaitIdle : speed < 1.02f * scale ? gaitSlow : speed < 2.1f * scale ? gaitWalk : gaitRun;
            if (next != gait)
            {
                float phase = 0;
                bool stepping = gait != null && gait != gaitIdle && stack.Count > 0;
                if (stepping) { var old = stack[stack.Count - 1]; phase = Mathf.Repeat(old.time, old.clip.Seconds) / old.clip.Seconds; }
                var clip = motion[next];
                Blend(next, next == gaitIdle ? .28f : .22f, 1, true, stepping && next != gaitIdle ? phase * clip.Seconds : next == gaitIdle ? (float)dice.NextDouble() * clip.Seconds : 0);
                gait = next;
            }
            if (next != gaitIdle) stack[stack.Count - 1].speed = Mathf.Clamp(speed / Mathf.Max(.2f, motion[next].drift.magnitude * scale), .35f, 2.2f);
        }

        public void Stand(float fade = .3f) { speed = 0; gait = gaitIdle; Blend(gaitIdle, fade, 1, true, (float)dice.NextDouble() * motion[gaitIdle].Seconds); }

        // ---- feelings --------------------------------------------------------

        public void Feel(string what, float amount) => feeling[what] = amount;
        public void Calm() { foreach (var key in new List<string>(feeling.Keys)) feeling[key] = 0; }
        public void Speak(float[] shapes) { for (int i = 0; i < mouth.Length; i++) mouth[i] = shapes == null ? 0 : shapes[i]; }

        // ---- one moment ------------------------------------------------------

        public void Tick(float seconds)
        {
            Vector3 seat = Vector3.zero;
            for (int k = 0; k < stack.Count; k++)
            {
                var track = stack[k];
                track.time += seconds * track.speed;
                if (track.weight < 1) track.weight = Mathf.Min(1, track.weight + seconds / Mathf.Max(track.fade, .001f));
            }
            // A finished fade hides everything under it.
            for (int k = stack.Count - 1; k > 0; k--) if (stack[k].weight >= 1) { stack.RemoveRange(0, k); break; }
            for (int k = 0; k < stack.Count; k++)
            {
                var track = stack[k];
                motion.Sample(track.clip, track.time, track.loop, k == 0 ? pose : mix, out var at);
                at *= leg / track.clip.leg;
                if (k == 0) { seat = at; continue; }
                float w = Mathf.SmoothStep(0, 1, track.weight);
                seat = Vector3.Lerp(seat, at, w);
                for (int i = 0; i < pose.Length; i++) pose[i] = Quaternion.Slerp(pose[i], mix[i], w);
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
            if (stack.Count > 0) bone[hips].localPosition = seat + hipOffset;
            if (hipTilt != Quaternion.identity) bone[hips].localRotation = hipTilt * bone[hips].localRotation;
            if (lean != Vector3.zero)
            {
                var part = Quaternion.Euler(lean / 3f);
                foreach (int i in new[] { spine, spine1, spine2 })
                    bone[i].rotation = root.rotation * part * Quaternion.Inverse(root.rotation) * bone[i].rotation;
            }
            Look(seconds);
            Limb(armL, left, seconds, true, -1);
            Limb(armR, right, seconds, true, 1);
            Limb(legL, leftFoot, seconds, false, -1);
            Limb(legR, rightFoot, seconds, false, 1);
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
                var aim = chest * (Quaternion.Euler(-headTurn.y, headTurn.x, 0) * Vector3.forward);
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
                    if (part == 0) { bone[armL[3]].SetPositionAndRotation(pl, ql); bone[armR[3]].SetPositionAndRotation(pr, qr); }
                }
            }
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
            if (reach.weight <= .0001f) return;
            float w = Mathf.SmoothStep(0, 1, reach.weight);
            Transform a = bone[chain[0]], b = bone[chain[1]], c = bone[chain[2]];
            Vector3 s = a.position, elbow = b.position, wrist = c.position;
            var held = c.rotation;
            float upperLength = (elbow - s).magnitude, lower = (wrist - elbow).magnitude;
            var goal = Vector3.Lerp(wrist, reach.target, w);
            var to = goal - s;
            float far = Mathf.Clamp(to.magnitude, Mathf.Abs(upperLength - lower) + .01f, (upperLength + lower) * .9985f);
            var along = to.normalized;
            Vector3 hint = reach.pole != Vector3.zero ? reach.pole
                : arm ? root.rotation * new Vector3(side * .55f, -1, -.45f) : root.rotation * new Vector3(side * .12f, .1f, 1);
            // Blend the bend from the recording so elbows don't pop.
            var was = Vector3.ProjectOnPlane(elbow - s, along);
            var bend = Vector3.Slerp(was.sqrMagnitude > 1e-6f ? was.normalized : hint, Vector3.ProjectOnPlane(hint, along).normalized, w);
            bend = Vector3.ProjectOnPlane(bend, along).normalized;
            float cos = Mathf.Clamp((upperLength * upperLength + far * far - lower * lower) / (2 * upperLength * far), -1, 1);
            var knee = s + along * (cos * upperLength) + bend * (Mathf.Sqrt(1 - cos * cos) * upperLength);
            a.rotation = Quaternion.FromToRotation(elbow - s, knee - s) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, s + along * far - b.position) * b.rotation;
            c.rotation = reach.hand.HasValue ? Quaternion.Slerp(arm ? c.rotation : held, reach.hand.Value, w) : arm ? c.rotation : held;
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
                    joint.rotation = Quaternion.AngleAxis(angle * amount, f == 0 ? Vector3.Slerp(axis, l, .5f) : axis) * joint.rotation;
                }
        }

        private void Face(float seconds)
        {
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
