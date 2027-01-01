using System;
using System.IO;
using UnityEngine;

// Local review only. Coordinates are metres across and along the existing walk.
// The scene owns its surface sampler and input. No colliders or save changes.
public sealed class SidewalkPair
{
    readonly Func<float, float, Vector3> ground;
    readonly float min, max;
    readonly Walker luke, lyla;
    readonly float[] curves = new float[8 * 97 * 19];

    public bool LeadLyla { get; private set; }
    Walker A => LeadLyla ? lyla : luke;
    Walker B => LeadLyla ? luke : lyla;
    public float Distance => A.pos.y;
    public float Lateral => A.pos.x;
    public float Heading => A.heading;
    public float Speed => A.speed;
    public Transform Leader => A.root;
    public Transform Follower => B.root;
    public float LukeSlideMm => luke.worst;
    public float LylaSlideMm => lyla.worst;
    public int LukeSamples => luke.samples;
    public int LylaSamples => lyla.samples;
    public float WorstSlideMm => Mathf.Max(LukeSlideMm, LylaSlideMm);
    public int PlantedSamples => LukeSamples + LylaSamples;
    public int CurbSteps => luke.steps + lyla.steps;
    // When a sidewalk patrol is ahead, tuck in behind the leader.
    // The caller supplies the local width available to pass.
    public float SingleFile { get; set; }
    public float FollowerSpeed => B.speed;

    public SidewalkPair(SidewalkChild luke, SidewalkChild lyla, Func<float, float, Vector3> ground,
        float minDistance, float maxDistance, float startDistance, bool leadLyla = false)
    {
        this.ground = ground;
        min = minDistance;
        max = maxDistance;
        var path = Path.Combine(Application.streamingAssetsPath, "TownDriveLocal", "gaits.bin");
        byte[] data = File.ReadAllBytes(path);
        if (data.Length != curves.Length * 4 + 4 || BitConverter.ToInt32(data, 0) != 0x31474453)
            throw new InvalidDataException("Expected SDG1 walking and running curves");
        Buffer.BlockCopy(data, 4, curves, 0, curves.Length * 4);
        this.luke = new Walker(this, luke, true);
        this.lyla = new Walker(this, lyla, false);
        Reset(startDistance, leadLyla);
    }

    public void Reset(float startDistance, bool leadLyla = false)
    {
        LeadLyla = leadLyla;
        SingleFile = 0f;
        var at = Mathf.Clamp(startDistance, min, max);
        float side = leadLyla ? .31f : -.31f;
        A.Place(new Vector2(side, at));
        B.Place(new Vector2(-side, Mathf.Clamp(at - .88f, min, max)));
        ResetMetrics();
    }

    public void ResetMetrics()
    {
        luke.worst = lyla.worst = 0;
        luke.samples = lyla.samples = luke.steps = lyla.steps = 0;
    }

    public void Tick(float dt, float forward, float sideways, float run, bool swap)
    {
        if (swap) LeadLyla = !LeadLyla;
        if (dt <= 0) return;
        dt = Mathf.Min(.08f, dt);
        Vector2 axes = Vector2.ClampMagnitude(new Vector2(sideways, forward), 1f);
        float pace = LeadLyla ? Mathf.Lerp(.852f, 2.32f, run) : Mathf.Lerp(.93f, 2.59f, run);
        A.Move(axes * pace, dt);
        // Follow the actual heading through bends. A short lead keeps the companion
        // alongside a running child without continually accelerating past them.
        var drag = A.forward;
        float gap = LeadLyla ? .93f : .76f;
        Vector2 normal = new Vector2(drag.y, -drag.x);
        float offset = Vector2.Dot(B.pos - A.pos, normal);
        // Keep the companion on the clear side when reversing direction.
        float flankSign = Mathf.Abs(offset) > .12f ? Mathf.Sign(offset) : (LeadLyla ? -1 : 1);
        Vector2 flank = normal * (.61f * flankSign);
        var target = Clamp(A.pos - drag * gap + flank);
        if(SingleFile > 0f)
        {
            var behind = A.pos - drag * .99f;
            behind.x = Mathf.Max(behind.x, .79f);
            target = Clamp(target + (behind-target)*SingleFile);
        }
        if ((target - A.pos).sqrMagnitude < .3f)
            target = Clamp(A.pos - drag * gap - flank);
        Vector2 error = target - B.pos;
        float n = error.magnitude;
        if (A.speed < .06f && (A.pos - B.pos).magnitude < 1.4f &&
            (A.pos - B.pos).magnitude > .54f) error = Vector2.zero;
        Vector2 follow = error * 2.05f + drag * A.speed;
        if (A.speed < .06f && (error.sqrMagnitude == 0 || n < .075f)) follow = Vector2.zero;
        var away = B.pos - A.pos;
        // A reversal or a lead change in single file puts the companion
        // directly in the player's new path. Step clear before closing the gap.
        // Use input intent while the lead foot is still planted for the turn.
        if (Mathf.Abs(axes.y)>.5f && Mathf.Abs(axes.x)<.65f)
        {
            float direction=Mathf.Sign(axes.y);
            float ahead=away.y*direction;
            if(ahead>-.51f && ahead<1.76f && Mathf.Abs(away.x)<.85f)
            {
                float side=A.pos.x>.38f ? -1 : (A.pos.x<-.38f ? 1 :
                    (Mathf.Abs(away.x)>.16f ? Mathf.Sign(away.x) : -1));
                float across=A.pos.x+side*.69f-B.pos.x;
                follow.x=Mathf.Clamp(across*4.1f,-1.79f,1.79f);
                follow.y=direction*Mathf.Lerp(.04f,A.speed*.45f, Ease((Mathf.Abs(away.x)-.24f)/.38f));
            }
        }
        if (away.magnitude < .58f)
        {
            var outwards = away.sqrMagnitude > .001f ? away.normalized : flank.normalized;
            follow += outwards * (3.2f * (.58f - away.magnitude));
        }
        B.Move(Vector2.ClampMagnitude(follow, LeadLyla ? 2.78f : 2.70f), dt);
    }

    Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -1.05f, 4.65f), Mathf.Clamp(p.y, min, max));
    Vector3 At(Vector2 p) => ground(p.y, p.x);

    // Output order in capture.py. Normalized time starts at left heel contact.
    enum Take { Jog, Run, Stand, Start, Stop, Turn, Up, Down }

    float Read(Take take, float t, int col)
    {
        float f = 96f * Mathf.Clamp01(t);
        int i = Mathf.Min(95, (int)f);
        int j = ((int)take * 97 + i) * 19 + col;
        return Mathf.LerpUnclamped(curves[j], curves[j + 19], f - i);
    }

    static float Ease(float x)
    {
        float t = Mathf.Clamp01(x);
        return t * t * (3 - 2 * t);
    }

    sealed class Walker
    {
        readonly SidewalkPair pair;
        readonly SidewalkChild model;
        readonly bool quick;
        public readonly Transform root;
        readonly Transform hip, spine, neck;
        readonly Leg left, right;
        public Vector2 pos, forward;
        public float speed, heading, worst;
        public int samples, steps;
        float time, phase, stride, running, sprint, activity, turning, turnTime, height, hipHeight;
        float starting, braking, settle;
        bool wantsMove, moving;
        Quaternion facing;

        public Walker(SidewalkPair pair, SidewalkChild child, bool quick)
        {
            this.pair = pair;
            this.quick = quick;
            root = child.Root;
            model = child;
            hip = model.Bone("hip");
            spine = model.Bone("spine1");
            neck = model.Bone("neck1");
            left = new Leg(this, -1);
            right = new Leg(this, 1);
        }

        public void Place(Vector2 at)
        {
            pos = at;
            forward = Vector2.up;
            speed = heading = time = activity = turning = running = sprint = settle = stride = 0f;
            starting = braking = turnTime = 1;
            phase = quick ? .5f : 0f;
            height = pair.At(pos).y;
            hipHeight = height + .596f;
            wantsMove = moving = false;
            left.Reset();
            right.Reset();
            Animate(0f);
        }

        public void Move(Vector2 desire, float dt)
        {
            // Don't walk in place against the ends of this isolated stretch.
            // Approach a raised curb with shorter steps, even when coming out of a run.
            float approach = Mathf.Abs(desire.x);
            if (approach > .01f && pos.x > 2.25f)
            {
                float lead = desire.x > 0 ? 3.96f - pos.x : pos.x - 4.2f;
                float speedLimit = Mathf.Lerp(.57f, 2.9f, Ease((lead - .33f) / 1.32f));
                desire.x = Mathf.Clamp(desire.x, -speedLimit, speedLimit);
            }
            desire = (pair.Clamp(pos + desire * .16f) - pos) / .16f;
            if (pos.x > 3.32f && pos.x < 4.45f && approach > .1f)
                desire = Vector2.ClampMagnitude(desire, 1.08f);
            bool input = desire.sqrMagnitude > .0025f;
            if (input != wantsMove)
            {
                if (input)
                {
                    if (speed < .08f)
                    {
                        starting = 0f;
                        // The first step begins from two feet under the hips.
                        if (settle <= 0) phase = quick ? .30f : .80f;
                    }
                    braking = 1;
                }
                else
                {
                    braking = 0f;
                    starting = 1;
                }
                wantsMove = input;
            }
            time += dt;
            starting = Mathf.Min(1, starting + dt / (quick ? .47f : .57f));
            braking = Mathf.Min(1, braking + dt / (quick ? .56f : .65f));
            float angle = input ? Mathf.Atan2(desire.x, desire.y) * Mathf.Rad2Deg : heading;
            float diff = Mathf.DeltaAngle(heading, angle);
            float anticipation = Ease((starting - .22f) * 4);
            float pace = desire.magnitude * Ease((85 - Mathf.Abs(diff)) / 60) * anticipation;
            speed = Mathf.MoveTowards(speed, pace, (pace > speed ? (quick ? 4.5f : 3.7f) : 5.85f) * dt);
            float rate = Mathf.Lerp(305, 140, speed / 2.6f);
            float delta = Mathf.Clamp(diff, -rate * dt, rate * dt) * anticipation;
            heading = Mathf.DeltaAngle(0, heading + delta);
            if (Mathf.Abs(diff) > 18 && turnTime >= 1f) turnTime = 0;
            turnTime = Mathf.Min(1, turnTime + dt * 2.2f);
            turning = Mathf.Lerp(turning, delta / (rate * dt), 1f - Mathf.Exp(-dt * 14));
            float rad = heading * Mathf.Deg2Rad;
            forward = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            pos = pair.Clamp(pos + forward * (dt * speed));

            bool stepping = speed > .012f || Mathf.Abs(delta) > .03f;
            if (moving && !stepping) settle = 1.01f;
            if (stepping) settle = 0f;
            moving = stepping;
            running = Mathf.Lerp(running, Ease((speed - .98f) / .65f), 1 - Mathf.Exp(-dt * 11));
            sprint = Ease((speed - 1.68f) / .81f);
            float frequency = Mathf.Lerp(1.04f, 1.23f, speed / .96f);
            frequency = Mathf.Lerp(frequency, Mathf.Lerp(1.56f, 1.94f, sprint), running);
            frequency *= quick ? .994f : 1.045f;
            frequency += Mathf.Abs(turning) * .33f;
            stride = speed / frequency;
            activity = Mathf.Lerp(activity, Mathf.Clamp01(speed / .78f + .48f * Mathf.Abs(turning)),
                1 - Mathf.Exp(-dt * 16));
            if (moving || settle > 0)
            {
                float advance = frequency * dt;
                phase = Mathf.Repeat(phase + advance, 2f);
                settle = Mathf.Max(0, settle - advance);
            }
            Animate(dt);
        }

        float Clip(int col)
        {
            float t = Mathf.Repeat(phase, 1);
            return Mathf.Lerp(pair.Read(Take.Jog, t, col), pair.Read(Take.Run, t, col), sprint);
        }

        void Animate(float dt)
        {
            var point = pair.At(pos);
            // Elevation follows the supporting feet, while each ankle sees the actual curb.
            height = Mathf.MoveTowards(height, point.y, dt * .70f);
            point.y = height;
            var axis = pair.At(new Vector2(pos.x, Mathf.Min(pos.y + .09f, pair.max)))
                     - pair.At(new Vector2(pos.x, Mathf.Max(pos.y - .09f, pair.min)));
            axis.y = 0;
            facing = Quaternion.LookRotation(axis) * Quaternion.Euler(0, heading, 0);
            root.SetPositionAndRotation(point, facing);
            float frame = Mathf.Repeat(phase * 31f + 25f, 62f);
            float clock = (quick ? 1.08f : .95f) * time + (quick ? 0f : 1.3f);
            model.Pose(frame, clock, 1 - activity, running);

            float idle = 1f - activity;
            float still = Mathf.Repeat(clock * .119f, 1);
            float kick = Mathf.Sin(Mathf.PI * starting);
            float brake = Mathf.Sin(Mathf.PI * braking);
            var offset = new Vector3(
                idle * .21f * pair.Read(Take.Stand, still, 0) + running * .56f * Clip(0)
                + kick * (quick ? -.014f : .014f) + .4f * kick * pair.Read(Take.Start, starting, 0),
                running * (.51f * Clip(1) - .013f) + .32f * idle * pair.Read(Take.Stand, still, 1)
                + kick * (.26f * pair.Read(Take.Start, starting, 1) - .012f)
                + brake * .23f * pair.Read(Take.Stop, braking, 1)
                + Mathf.Abs(turning) * .17f * pair.Read(Take.Turn, turnTime, 1),
                kick * .015f - brake * .012f);
            hip.position += facing * offset;
            left.Plan(Mathf.Repeat(phase, 1));
            right.Plan(Mathf.Repeat(phase + .5f, 1));
            // Round the top of the extension envelope. Reserving a few mm of
            // flex keeps the bend direction stable through double support.
            float lower = SoftMin(0f, SoftMin(left.Allowance(), right.Allowance()));
            hipHeight = Mathf.Min(hip.position.y + lower, hipHeight + dt * .64f);
            hip.position += Vector3.up * (hipHeight - hip.position.y);
            float pitch = running * (Clip(2) + (quick ? .027f : -.008f)) + idle * .21f * pair.Read(Take.Stand, still, 2)
                + kick * .34f * pair.Read(Take.Start, starting, 2)
                + brake * .62f * pair.Read(Take.Stop, braking, 2)
                + left.stepLean + right.stepLean;
            float lean = .49f * running * Clip(3) + .20f * idle * pair.Read(Take.Stand, still, 3)
                + turning * .68f * pair.Read(Take.Turn, turnTime, 3);
            float twist = .64f * running * Clip(4) + .30f * idle * pair.Read(Take.Stand, still, 4)
                - turning * .33f * pair.Read(Take.Turn, turnTime, 4);
            spine.localRotation = Quaternion.Euler(pitch * 57.3f, twist * 57.3f, -lean * 57.3f)
                * spine.localRotation;
            // Short downward looks for Luke, longer shoulder checks for Lyla.
            float focus = Mathf.Pow(Mathf.Max(0, Mathf.Cos(clock * (quick ? 1.45f : 1.03f) - 2.2f)), quick ? 7 : 3);
            neck.localRotation = Quaternion.Euler(-pitch * 31f + focus * (quick ? 10f : 3f),
                turning * 13f + focus * (quick ? -6f : 12f), lean * 19f)
                * neck.localRotation;
            left.Solve();
            right.Solve();
        }

        static float SoftMin(float a, float b)
        {
            float blend = Mathf.Max(0, .024f - Mathf.Abs(a - b));
            return Mathf.Min(a, b) - blend * blend / .096f;
        }

        sealed class Leg
        {
            readonly Walker w;
            readonly int side;
            readonly bool left;
            readonly Transform thigh, knee, foot, toes, humerus, elbow;
            readonly Vector3 upper, lower, arm, forearm;
            readonly Quaternion flat;
            readonly float a, b;
            readonly Vector3[] tread = new Vector3[54];
            readonly Vector3[] previous = new Vector3[54];
            readonly Vector3[] first = new Vector3[54];
            readonly bool[] touching = new bool[54];
            bool placed, holding, grounded;
            Vector3 anchor, target, lastAnkle;
            bool committed;
            float plannedX;
            Quaternion plantYaw, rotation, toeRotation, lastYaw;
            float lastPhase, release, surface;
            public float stepLean;

            public Leg(Walker w, int side)
            {
                this.w = w;
                this.side = side;
                left = side < 0;
                string prefix = left ? "l_" : "r_";
                thigh = w.model.Bone(prefix + "thigh");
                knee = w.model.Bone(prefix + "shin");
                foot = w.model.Bone(prefix + "foot");
                toes = w.model.Bone(prefix + "toes");
                humerus = w.model.Bone(prefix + "upperarm");
                elbow = w.model.Bone(prefix + "forearm");
                // Exported rest axes are identity. Measure the actual segment lengths.
                upper = knee.localPosition;
                lower = foot.localPosition;
                arm = elbow.localPosition;
                forearm = w.model.Bone(prefix + "hand").localPosition;
                a = upper.magnitude;
                b = lower.magnitude;
                flat = new Quaternion(0f, -.09445908f * side, 0f, .99552876f);
            }

            public void Reset()
            {
                placed = committed = grounded = false;
                Array.Clear(touching, 0, touching.Length);
            }

            Vector3 Landing(float advance, bool clearEdge = false)
            {
                var f = w.forward;
                float spread = side * Mathf.Lerp(.054f, .03443f, w.activity);
                var p = w.pos + f * advance + new Vector2(f.y, -f.x) * spread;
                // Preserve the actual world offset even if the path sampler is clamped
                // near an endpoint. Only the vertical coordinate comes from the surface.
                var at = w.root.position + w.facing * new Vector3(spread, 0, advance);
                if (clearEdge)
                {
                    // Place the length of the shoe on one level of the curb.
                    float toe = Mathf.Lerp(.043f, .139f, Mathf.Max(0, f.x));
                    float heel = Mathf.Lerp(.043f, .139f, Mathf.Max(0, -f.x));
                    float zone = committed ? plannedX : p.x;
                    float x = zone < 3.96f ? Mathf.Min(p.x, 3.96f - toe) :
                              zone > 4.20f ? Mathf.Max(p.x, 4.20f + heel) :
                              Mathf.Clamp(p.x, 3.96f + heel, 4.20f - toe);
                    at += w.facing * new Vector3(f.y, 0, f.x) * (x - p.x);
                    p.x = x;
                    plannedX = x;
                }
                at.y = w.pair.At(w.pair.Clamp(p)).y;
                return at;
            }

            Vector3 Placement(float advance)
            {
                return Landing(advance, committed);
            }

            public void Plan(float p)
            {
                // Read the fitted two-stride walk before applying this foot's IK.
                var raw = Quaternion.Inverse(w.facing) * (foot.position - w.root.position);
                var rawRot = Quaternion.Inverse(w.facing) * foot.rotation * Quaternion.Inverse(flat);
                float pitch = Mathf.Atan2(-(rawRot * Vector3.forward).y, (rawRot * Vector3.forward).z);
                float swingPitch = w.Clip(left ? 15 : 18);
                pitch = Mathf.Lerp(pitch, swingPitch * .86f, w.running);
                var rawToes = flat * toes.localRotation * Quaternion.Inverse(flat);
                float toeBend = Mathf.Asin(Mathf.Clamp((rawToes * Vector3.forward).y, -1, 1));
                toeBend = Mathf.Lerp(toeBend, Mathf.Max(0f, pitch) * (1 - Ease((p-.24f)/.20f)), w.running);
                float heel = Mathf.Lerp(.174f, Mathf.Lerp(.101f, .110f, w.sprint), w.running)
                    * Mathf.Clamp01(w.stride / .74494f);
                bool newPlant = !placed || (lastPhase > .72f && p < .23f && !holding);
                var idleMark = Landing(0);
                if (newPlant)
                {
                    Vector3 next = Placement(heel - p * w.stride);
                    committed = false;
                    if (placed && Mathf.Abs(next.y - anchor.y) > .045f) w.steps++;
                    anchor = next;
                    plantYaw = grounded ? lastYaw : w.facing;
                    holding = placed = true;
                }
                float end = Mathf.Lerp(.545f, Mathf.Lerp(.316f, .278f, w.sprint), w.running);
                bool needsStep = (idleMark - anchor).sqrMagnitude > .0025f ||
                    Quaternion.Angle(w.facing, plantYaw) > 19;
                float reach = Vector3.Distance(w.root.position, lastAnkle);
                if (holding && (p >= end || (!newPlant && p > .14f && reach > .196f)) && p < .88f &&
                    (w.moving || (w.settle > 1.01f - p && needsStep)))
                {
                    release = Mathf.Clamp(end, p - .055f, p);
                    // Decide whether this is a curb step at toe release, not in the air.
                    Landing(heel + (1f-p) * w.stride, true);
                    committed = w.pos.x > 3.12f;
                    holding = false;
                }
                lastPhase = p;
                float u = holding ? 0f : Mathf.InverseLerp(release, 1f, p);
                float lift = Mathf.Sin(Mathf.PI * u);
                float motion = Mathf.Clamp01(w.speed / .8f);
                float shape = Mathf.Lerp(motion, 1f, w.running);
                if (holding && p > end) shape = 0f;
                pitch *= shape;
                toeBend *= shape;
                // The toe and the ankle pivot in different spaces on this rig.
                var yaw = grounded && u > .95f ? lastYaw :
                    Quaternion.Slerp(plantYaw, w.facing, Ease(u * 1.5f));
                lastYaw = yaw;
                rotation = yaw * Quaternion.Euler(pitch * Mathf.Rad2Deg, 0, 0) * flat;
                toeRotation = Quaternion.Inverse(flat) *
                    Quaternion.Euler(-toeBend * Mathf.Rad2Deg, 0, 0) * flat;
                foot.rotation = rotation;
                toes.localRotation = toeRotation;
                w.model.FillTread(left, tread);
                Vector3 origin = foot.position;
                int low = 0;
                for (int i = 1; i < tread.Length; i++)
                    if (tread[i].y < tread[low].y) low = i;
                float sole = origin.y - tread[low].y;
                // During transfer between a heel and a flat sole the very
                // lowest vertex can change before its neighbour has released.
                if (grounded && !touching[low])
                {
                    int next = -1;
                    for (int i = 0; i < touching.Length; ++i)
                        if (touching[i] && (next < 0 || tread[i].y < tread[next].y)) next = i;
                    if (next >= 0) low = next;
                }
                stepLean = 0f;
                surface = anchor.y;
                if (holding)
                {
                    // Roll around a material point on the sole. Lock each new low
                    // point to the position it already occupied on the last frame.
                    target = newPlant && !touching[low] ? anchor : previous[low] - (tread[low] - origin);
                    target.y = surface + sole + .0001f;
                    lastAnkle = target;
                    return;
                }

                var future = Placement(heel + (1f-p) * w.stride);
                var offset = new Vector3(
                    Mathf.Lerp(side * .054f, raw.x, w.activity) + side * .009f * lift,
                    0, Mathf.Lerp(raw.z * Mathf.Clamp01(w.stride/.745f),
                        w.Clip(left ? 14 : 17) * .54f, w.running));
                var arc = w.root.position + w.facing * offset;
                // The captured middle of swing is free. Blend to the measured
                // contact and forecast landing, including in-place pivot steps.
                float free = Ease(u / .32f) * Ease((1f-u) / .35f);
                var bridge = Vector3.Lerp(lastAnkle, future, Ease(u));
                target = Vector3.Lerp(bridge, arc, free * Mathf.Clamp01(w.speed / .72f) * (committed ? .30f : .65f));
                var runHeight = .054f + w.Clip(left ? 13 : 16) * .465f;
                float clearance = Mathf.Lerp(raw.y, runHeight, w.running) - sole;
                float rise = future.y - anchor.y;
                float floor = anchor.y + Ease(u) * rise;
                clearance = Mathf.Max(Mathf.Lerp(.035f, .009f, motion) * lift, clearance * free);
                if (Mathf.Abs(rise) > .02f)
                {
                    Take step = rise > 0 ? Take.Up : Take.Down;
                    float curve = w.pair.Read(step, u, 13);
                    float expected = Mathf.Sign(rise) * Ease(u);
                    float excess = Mathf.Clamp(curve - expected, 0, 1.1f);
                    floor = anchor.y + Ease(rise > 0 ? u * 1.95f : (u-.49f) * 1.96f) * rise;
                    clearance = Mathf.Max(clearance, excess * .038f * Ease(u/.25f));
                    stepLean = lift * .42f * w.pair.Read(step, u, 2);
                }
                // Keep rolling about the last touching lug until the toe is
                // genuinely clear. This also handles a sub-frame release on
                // the boundary of a captured sample.
                if (u < .17f)
                {
                    var pivot = previous[low] - (tread[low] - origin);
                    target = Vector3.Lerp(pivot, target, Ease((u - .025f) / .145f));
                }
                if (clearance < .00042f && touching[low]) target = previous[low] - (tread[low] - origin);
                surface = floor;
                target.y = floor + sole + clearance + .0001f;
            }

            public float Allowance()
            {
                Vector3 delta = target - thigh.position;
                float d = a + b - Mathf.Lerp(.004f, .012f, w.running);
                float y = Mathf.Sqrt(Mathf.Max(.001f, d*d - delta.x*delta.x - delta.z*delta.z));
                return y + delta.y;
            }

            public void Solve()
            {
                Vector3 line = target - thigh.position;
                float distance = Mathf.Clamp(line.magnitude, Mathf.Abs(a-b)+.001f, a+b-.0003f);
                float along = (a*a-b*b+distance*distance)/(2*distance);
                Vector3 axis = line.normalized;
                Vector3 pole = w.facing * new Vector3(.084f * side, 0, 1);
                Vector3 bend = (pole - axis * Vector3.Dot(pole, axis)).normalized;
                Vector3 firstBone = axis * along + bend * Mathf.Sqrt(Mathf.Max(0, a*a-along*along));
                // Solve using the actual rest axes, independent of the previous frame.
                thigh.rotation = w.facing * Quaternion.FromToRotation(upper,
                    Quaternion.Inverse(w.facing) * firstBone);
                knee.rotation = w.facing * Quaternion.FromToRotation(lower,
                    Quaternion.Inverse(w.facing) * (line - firstBone));
                foot.rotation = rotation;
                toes.localRotation = toeRotation;
                SwingArms();
                MeasureContact();
            }

            void SwingArms()
            {
                if (w.running < .001f) return;
                int col = left ? 5 : 9;
                float alpha = w.Clip(col) * (w.quick ? 1.12f : 1.01f) + (w.quick ? .12f : .06f);
                float beta = Mathf.Clamp(w.Clip(col+2) * .84f, .37f, alpha + 2.04f);
                // Widen the elbow only enough to clear the fitted clothes.
                float outArm = side * .19f + Mathf.Clamp(w.Clip(col+1) * .44f, -.09f, .09f);
                float outHand = Mathf.Clamp(w.Clip(col+3) * .64f, -.31f, .31f);
                var u = new Vector3(outArm, -Mathf.Cos(alpha), Mathf.Sin(alpha));
                var f = new Vector3(outHand, -Mathf.Cos(beta), Mathf.Sin(beta));
                var upperArm = w.facing * Quaternion.FromToRotation(arm, u);
                var lowerArm = w.facing * Quaternion.FromToRotation(forearm, f);
                // Both blends begin at the sampled angles, including wrist lag.
                var from = elbow.rotation;
                humerus.rotation = Quaternion.Slerp(humerus.rotation, upperArm, w.running);
                elbow.rotation = Quaternion.Slerp(from, lowerArm, w.running);
            }

            void MeasureContact()
            {
                w.model.FillTread(left, previous);
                bool continuous = false;
                grounded = false;
                // Actual weighted shoe vertices after the solve. Compare with the
                // first position of every uninterrupted support, never the IK goal.
                for (int i = 0; i < previous.Length; i++)
                {
                    bool down = previous[i].y <= surface + .00052f;
                    if (down && touching[i])
                    {
                        var motion = previous[i] - first[i];
                        w.worst = Mathf.Max(w.worst, motion.magnitude * 1000f);
                        continuous = true;
                    }
                    else if (down) first[i] = previous[i];
                    grounded |= down;
                    touching[i] = down;
                }
                if (continuous) w.samples++;
            }
        }
    }
}
