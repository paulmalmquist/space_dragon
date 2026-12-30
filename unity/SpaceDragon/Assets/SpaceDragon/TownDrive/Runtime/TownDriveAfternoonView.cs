using System;
using System.Collections.Generic;
using SpaceDragon.Family;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Fictional curbside sets and the family's shared civilian rigs.</summary>
    internal sealed partial class TownDriveAfternoonView : IDisposable
    {
        const int Ink = 0x17354A, Cream = 0xFFF8DF, Gold = 0xFFC446, Glass = 0x426B79, Leaf = 0x33794D;
        readonly int[] colors = { 0xE9624F, 0x33AB85, 0x459BC6, 0xDE8840, 0x537BC9 };
        readonly int[] shirts = { 0xED6CA9, 0xFFE588, 0x4C75BE };
        readonly Transform root, actor, parcels;
        readonly Transform[] sites = new Transform[4];
        readonly Figure[] kids = new Figure[3];
        readonly Dictionary<FamilyMember, Figure> cast = new Dictionary<FamilyMember, Figure>();
        Figure carrier;
        readonly TownDriveAfternoonAudio guide;
        readonly Dictionary<int, Material> paint = new Dictionary<int, Material>();
        readonly Shader shader;
        TownDriveVanHinge hatch, side;
        public bool HasVoice => guide.Ready;

        static Color Tint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static Transform Group(Transform parent, string name, Vector3 origin)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = origin;
            return t;
        }

        Transform Part(Transform parent, int color, float x,float y,float z, float w,float h,float d, bool oval = false)
        {
            if (!paint.TryGetValue(color, out var material))
            {
                material = new Material(shader);
                material.SetColor("_BaseColor", Tint(color));
                material.SetFloat("_Smoothness", color == Glass ? .68f : .23f);
                paint.Add(color, material);
            }
            var obj = GameObject.CreatePrimitive(oval ? PrimitiveType.Sphere : PrimitiveType.Cube);
            var col = obj.GetComponent<Collider>();
            if (col) { col.enabled = false; Object.Destroy(col); }
            var t = obj.transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x,y,z);
            t.localScale = new Vector3(w,h,d);
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return t;
        }

        public TownDriveAfternoonView(Transform host, DriveAfternoon run, RouteCheckpoint[] stops)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
            root = Group(host, "Afternoon", Vector3.zero);
            guide = new TownDriveAfternoonAudio(root);
            MakeIcons();
            for (int i = 0; i < sites.Length; ++i)
            {
                var at = run.Point(stops[i].s);
                var site = sites[i] = Group(root, "Curb " + i, Vector3.zero);
                site.SetPositionAndRotation(new Vector3((float)at.x, .07f, (float)at.z),
                    Quaternion.Euler(0, (float)at.yaw * Mathf.Rad2Deg, 0));
                BuildSite(site, i);
                site.gameObject.SetActive(false);
            }
            actor = Group(root, "Passengers", Vector3.zero);
            // Decode the shared actors and motion while the route loads. Doing
            // this at the curb used to freeze the first step out of school.
            try
            {
                Prepare(FamilyMember.Maria);
                foreach (var stop in DrivePrologue.DefaultPlan())
                    foreach (var id in stop.riders) Prepare(FamilyMember.ById[id]);
            }
            catch { Dispose(); throw; }
            parcels = Group(actor, "Trunk load", Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                var bag = Part(parcels, 0xC69A68, side*.2f, 0, 0, .33f,.4f,.21f);
                // Attach the handles to the package so they follow the
                // handoff into the hatch, including the flatter cartons.
                var handle = Group(bag, "Carry loop", Vector3.zero);
                handle.localScale = new Vector3(1/.33f, 1/.4f, 1/.21f);
                for (int end = -1; end <= 1; end += 2)
                {
                    var tie = Part(handle,0x75432B, end*.068f,.195f,-.124f, .019f,.124f,.012f);
                    tie.localRotation = Quaternion.Euler(-21,0,0);
                }
                Part(handle,0x75432B, 0,.25f,-.145f, .153f,.022f,.023f);
                Part(parcels, Leaf, side*.2f, .21f, 0, .26f,.22f,.18f,true);
                Part(parcels, 0xD64F35, side*.2f+.07f, .19f, .04f, .13f,.15f,.13f,true);
                Part(parcels, 0xFFD28A, side*.2f-.1f,.23f,0,.1f,.36f,.1f,true);
            }
        }

        void BuildSite(Transform site, int id)
        {
            int accent = colors[id];
            Part(site, 0x66686A, 4.4f,-.03f,0, 16,.06f,44);
            Part(site, 0xCFC7B3, 8,.025f,0, 7,.05f,34);
            for (int i = -2; i <= 2; ++i)
            {
                Part(site, Cream, 0,.009f,i*7+3.5f, 3.4f,.015f,.105f);
                Part(site, Cream, 1.7f,.009f,i*7, .105f,.015f,7);
            }
            for (int i = -1; i <= 1; i += 2)
                Part(site, Gold, 0,.011f,3.25f*i, 2.9f,.014f,.15f);

            // A low canopy, striped store awning or a clock, a pair of
            // entrance doors and a picture repeated from the dashboard.
            Part(site, 0xDEC69F, 14,2.65f,0, 7,5.3f,32);
            Part(site, accent, 13.95f,5.25f,0, 7.25f,.34f,32.4f);
            Part(site, Ink, 10.42f,1.48f,0, .22f,2.96f,3.85f);
            for (int p = -1; p <= 1; p += 2)
            {
                Part(site, Glass, 10.28f,1.47f,p*.91f, .12f,2.72f,1.73f);
                Part(site, Cream, 10.16f,1.3f,p*.2f, .09f,.62f,.05f);
                for (int i = 0; i < 5; ++i)
                {
                    float z = p*(3.9f+2.5f*i);
                    Part(site, Cream, 10.44f,2,z, .19f,2.42f,2.28f);
                    Part(site, Glass, 10.31f,2,z, .13f,2.19f,2.1f);
                    Part(site, Cream, 10.22f,2,z, .06f,2.23f,.065f);
                    Part(site, 0x7B5848, 8,.38f,z, 1.2f,.7f,1.8f);
                    Part(site, i%2 == 0 ? Leaf : 0x60A657, 8,.86f,z, 1.3f,.87f,1.96f,true);
                }
                Part(site, accent, 6,1.75f,p*3, .25f,3.5f,.25f);
            }
            Part(site, accent, 8,3.42f,0, 5.3f,.23f,7.6f);
            if (id < 2)
                for (int i = -4; i <= 4; ++i) Part(site, Cream, 8,3.55f,i*.8f, 5.3f,.08f,.35f);
            else
            {
                Part(site, Cream, 10.33f,4.38f,0, .3f,1.43f,1.43f,true);
                Part(site, Ink, 10.14f,4.59f,0, .05f,.47f,.065f);
                Part(site, Ink, 10.14f,4.38f,.19f, .05f,.065f,.4f);
            }
            Part(site, Ink, 3.35f,1.19f,4.65f, .12f,2.38f,.12f);
            var sign = Part(site, 0xFFFFFF, 3.35f,2.65f,4.65f, 1.7f,1.7f,.11f);
            sign.localRotation = Quaternion.Euler(0,24,0);
            var image = new Material(shader);
            image.SetTexture("_BaseMap", icons[id]);
            paint.Add(-id-1, image);
            sign.GetComponent<Renderer>().sharedMaterial = image;
        }

        void Prepare(FamilyMember member)
        {
            if (cast.ContainsKey(member)) return;
            var figure = new Figure(this, member);
            cast.Add(member, figure);
            figure.Show(false);
            _ = figure.RunStride;
        }

        // The seat index locates a passenger in the van. Identity comes from
        // the current pickup or the persisted passenger list, even on resume.
        void Assign(ref Figure slot, FamilyMember member)
        {
            if (slot?.Member == member) return;
            slot?.Show(false);
            slot = member == null ? null : cast[member];
            slot?.Show(true);
        }

        sealed class Figure : IDisposable
        {
            public readonly FamilyMember Member;
            readonly FamilyCivilian person;
            readonly Transform body, hips, chest, neck, eye, bag, sash, lap, latch;
            readonly Arm left, right;
            readonly float height;

            public Figure(TownDriveAfternoonView stage, FamilyMember member)
            {
                Member = member;
                person = new FamilyCivilian(member, stage.actor);
                body = person.Root;
                height = person.Height;
                // The driving camera usually looks away from the back seat.
                // Allow culling with room for the full reach about the hips.
                foreach (var skin in new[] { person.Face, person.Clothing })
                {
                    skin.updateWhenOffscreen = false;
                    skin.localBounds = new Bounds(Vector3.zero, Vector3.one * (height * 2.1f));
                }
                hips = person.Bone("Pelvis");
                chest = person.Bone("Spine2");
                neck = person.Bone("Neck");
                eye = person.Bone("LEye");
                left = new Arm(person, "L", member == FamilyMember.Maria);
                right = new Arm(person, "R", member == FamilyMember.Maria);
                if (member == FamilyMember.Maria) return;

                bag = Group(body, "School bag", Vector3.zero);
                stage.Part(bag, Gold, 0,0,0, .218f,.27f,.12f, true);
                stage.Part(bag, 0xB96B28, 0,-.037f,-.048f, .178f,.142f,.064f, true);
                stage.Part(bag, Cream, 0,-.018f,-.081f, .12f,.011f,.008f);
                sash = stage.Part(body, Ink, 0,0,0, 1,1,1);
                lap = stage.Part(body, Ink, 0,0,0, 1,1,1);
                latch = stage.Part(body, 0xD3523D, 0,0,0, .05f,.038f,.033f);
            }

            // Use the existing clip's elbow and wrist as the starting pose.
            // Only redirect the reach while holding parcels or celebrating.
            sealed class Arm
            {
                readonly Transform shoulder, elbow, wrist;
                readonly float upper, lower;
                readonly Quaternion grip;
                readonly Transform[] digits;
                readonly Quaternion[] closed;

                public Arm(FamilyCivilian person, string side, bool carry)
                {
                    shoulder = person.Bone(side + " UpperArm");
                    elbow = person.Bone(side + " Forearm");
                    wrist = person.Bone(side + " Hand");
                    upper = elbow.localPosition.magnitude;
                    lower = wrist.localPosition.magnitude;
                    var fingers = person.Bone(side + " Finger2").localPosition;
                    var across = person.Bone(side + " Finger1").localPosition
                               - person.Bone(side + " Finger4").localPosition;
                    var palm = Vector3.Cross(fingers, across) * (side == "L" ? -1 : 1);
                    grip = Quaternion.Inverse(Quaternion.LookRotation(fingers, palm));
                    if (!carry) return;
                    // Bip01 fingers point down local -X. Preserve their roll
                    // while curling around the loop, opposite the thumb.
                    digits = new Transform[12];
                    closed = new Quaternion[12];
                    for (int f = 1; f <= 4; f++)
                    {
                        Quaternion bind = grip, previous = grip;
                        for (int j = 0; j < 3; ++j)
                        {
                            int index = (f - 1)*3 + j;
                            var bone = digits[index] = person.Bone(side + " Finger" + f + (j == 0 ? "" : j.ToString()));
                            bind *= bone.localRotation;
                            float curl = j == 0 ? 30 : j == 1 ? 103 : 155;
                            var direction = Quaternion.Euler(-curl, 0, 0) * Vector3.forward;
                            var target = Quaternion.FromToRotation(bind * Vector3.left, direction) * bind;
                            closed[index] = Quaternion.Inverse(previous) * target;
                            previous = target;
                        }
                    }
                }

                public void Reach(Vector3 target, Vector3 bend, Quaternion palm, float amount)
                {
                    Vector3 to = target - shoulder.position;
                    float reach = Mathf.Clamp(to.magnitude, Mathf.Abs(upper-lower)+.001f, upper+lower-.001f);
                    float along = (upper*upper - lower*lower + reach*reach)/(2*reach);
                    Vector3 axis = to.normalized;
                    Vector3 offset = Vector3.ProjectOnPlane(bend, axis).normalized;
                    Vector3 joint = axis*along + offset*Mathf.Sqrt(Mathf.Max(0, upper*upper - along*along));
                    var a = shoulder.localRotation;
                    var b = elbow.localRotation;
                    var c = wrist.localRotation;
                    shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position, joint) * shoulder.rotation;
                    elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, axis*reach - joint) * elbow.rotation;
                    wrist.rotation = palm * grip;
                    shoulder.localRotation = Quaternion.Slerp(a, shoulder.localRotation, amount);
                    elbow.localRotation = Quaternion.Slerp(b, elbow.localRotation, amount);
                    wrist.localRotation = Quaternion.Slerp(c, wrist.localRotation, amount);
                    if (digits != null)
                        for (int i = 0; i < digits.Length; ++i)
                            digits[i].localRotation = Quaternion.Slerp(digits[i].localRotation, closed[i], amount);
                }
            }

            public void Carry(Vector3 feet, float yaw, float cycle, float clock, float rest, Transform parcels, float load)
            {
                body.localPosition = feet;
                body.localRotation = Quaternion.Euler(0, yaw, 0);
                person.Pose(Member.Walk, Mathf.Repeat(cycle, 1), 1);
                if (rest > 0) person.PoseTimed(Member.Idle, clock, rest);
                person.Idle(clock);
                float hold = 1 - Ramp(.28f, .72f, load);
                if (hold <= 0) return;
                // Lay the knuckles over the grip and point the fingers down
                // the inside of the loop, clear of the fruit and the carton.
                var turn = Quaternion.LookRotation(parcels.forward - .63f*body.up, -body.up);
                var bend = -body.up - .3f*body.forward;
                var grip = parcels.TransformPoint(0,.25f,-.145f) + body.up*.062f - parcels.forward*.067f;
                var span = parcels.right * (.2f * parcels.localScale.x);
                left.Reach(grip - span, bend - .42f*body.right, turn, hold);
                right.Reach(grip + span, bend + .42f*body.right, turn, hold);
            }

            void Strap(Transform strap, Vector3 a, Vector3 b)
            {
                strap.localPosition = (a + b) * .5f;
                strap.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                strap.localScale = new Vector3(height*.037f, (b - a).magnitude, .012f);
            }

            public void Ride(Vector3 feet, float seat, float cycle, float clock, float turn, float sit, float cheer, bool buckled)
            {
                bool luke = Member == FamilyMember.Luke;
                body.localRotation = Quaternion.Euler(0, -90 + turn*96, 0);
                if (sit < 1) person.Pose(Member.Run, Mathf.Repeat(cycle, 1), 1);
                // The second pickup waits at the curb for her sister.
                if (Member == FamilyMember.Lyla && cycle < .5f)
                    person.PoseTimed(Member.Idle, clock, 1-Ramp(0,.5f,cycle));
                if (sit > 0)
                {
                    person.PoseTimed(luke ? "m.sittable" : "f.sit2", clock, sit, Member.Seed*.013f);
                }
                person.Idle(clock);
                // Cushion top .763 m, front edge -.46 m. Sit the shorter
                // thighs nearer the edge and lift the hips before scooting
                // back, so the shins never have to cross the cushion.
                Vector3 anchor = new Vector3(seat, luke ? .865f : .835f, luke ? -.664f : -.603f);
                var walking = feet + body.localRotation * hips.localPosition;
                var pelvis = Vector3.Lerp(walking, anchor, sit);
                pelvis.y += Mathf.Sin(sit * Mathf.PI) * (luke ? .027f : .085f);
                body.localPosition = pelvis - body.localRotation * hips.localPosition;
                bag.gameObject.SetActive(turn < .7f);
                bag.localPosition = body.InverseTransformPoint(chest.position) + new Vector3(0, -.035f, -.12f)*height;
                bag.localScale = Vector3.one * (height * (1 - Ramp(.4f, .7f, turn)));
                sash.gameObject.SetActive(buckled);
                lap.gameObject.SetActive(buckled);
                latch.gameObject.SetActive(buckled);
                if (buckled)
                {
                    float side = seat > 0 ? -1 : 1;
                    var hip = hips.localPosition + new Vector3(.085f*side, .038f, .09f)*height;
                    var shoulder = body.InverseTransformPoint(neck.position) + new Vector3(-.065f*side, -.026f, .064f)*height;
                    Strap(sash, shoulder, hip);
                    Strap(lap, hips.localPosition + new Vector3(-.085f*side, .025f, .09f)*height, hip);
                    latch.localPosition = hip;
                }
                person.Shape("smile", .12f + .78f*cheer);
                person.Shape("jaw", .16f*cheer);
                if (sit > 0)
                {
                    float glance = Member.Motion.Glance(clock);
                    float open = person.EyeOpenness;
                    person.Gaze(new Vector2(-.6f*seat + .14f*glance, .28f*sit) * open);
                }
                if (cheer <= 0) return;
                var palms = Quaternion.LookRotation(body.up, body.forward);
                var above = neck.position + (body.forward*.12f + body.up*.025f)*height;
                var span = body.right * (.155f * height);
                left.Reach(above - span, -body.right - body.up, palms, cheer);
                right.Reach(above + span, body.right - body.up, palms, cheer);
            }

            public float RunStride => person.CycleDistance(Member.Run);
            public float WalkStride => person.CycleDistance(Member.Walk);
            public Vector3 Eye => eye.position;
            public void Show(bool shown) => body.gameObject.SetActive(shown);

            public void Dispose()
            {
                if (body) body.gameObject.SetActive(false);
                person.Dispose();
            }
        }

        static float Ramp(float a, float b, float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        public void Present(TownDriveSession session, Transform van, ref TownDriveCameraFrame frame)
        {
            var run = session.Afternoon;
            guide.Tick(session);
            foreach (var site in sites)
            {
                bool near = (site.position - van.position).sqrMagnitude < 300*300;
                if (site.gameObject.activeSelf != near) site.gameObject.SetActive(near);
            }
            actor.SetPositionAndRotation(van.position, van.rotation);
            float time = (float)run.Seconds;
            var phase = run.Phase;
            bool shopping = phase == AfternoonPhase.Loading;
            bool boarding = phase == AfternoonPhase.Boarding;
            bool belt = phase == AfternoonPhase.Buckling || phase == AfternoonPhase.Reaction;
            if (run.Parked && hatch == null)
            {
                hatch = new TownDriveVanHinge(van, TownDriveVanHinge.Access.Hatch);
                side = new TownDriveVanHinge(van, TownDriveVanHinge.Access.Slider);
            }
            hatch?.Pose(shopping ? Ramp(.8f,2,time)*(1-Ramp(6.8f,8,time)) : 0);
            side?.Pose(boarding ? Ramp(.3f,1.2f,time) : belt ? 1 :
                phase == AfternoonPhase.Departing && run.ParkedAt >= 2 ? 1-Ramp(0,1,time) : 0);
            float clock = (float)session.State.elapsedSeconds;
            Assign(ref carrier, shopping ? FamilyMember.Maria : null);
            parcels.gameObject.SetActive(shopping);
            if (shopping)
            {
                float walk = Mathf.Clamp01(time/5.4f), load = Ramp(5.4f,6.55f,time);
                float leave = Ramp(6.5f,8,time);
                var store = new Vector3(9.7f,.1f,-2);
                var hatchPoint = new Vector3(.03f,.075f,-3.32f);
                Vector3 at = Vector3.Lerp(store, hatchPoint, walk);
                at.x -= leave*1.5f;
                float yaw = -98*(1-Ramp(4.5f,5.4f,time)) - 72*Ramp(6.4f,7.4f,time);
                parcels.localRotation = Quaternion.Euler(0, yaw*(1-load), 0);
                var bags = at + parcels.localRotation*new Vector3(0,.92f,.37f);
                parcels.localPosition = Vector3.Lerp(bags,new Vector3(0,.74f,-2.14f),load)
                    + Vector3.up * (.16f * Mathf.Sin(load * Mathf.PI));
                parcels.localScale = run.Stop == 0 ? Vector3.one : new Vector3(1.35f,.57f,1.47f);
                for (int i=0; i<parcels.childCount; ++i)
                    parcels.GetChild(i).gameObject.SetActive(run.Stop == 0 || i%4 == 0);
                float rest = Ramp(5.08f,5.4f,time) * (1 - Ramp(6.47f,6.86f,time));
                float distance = walk*Vector3.Distance(store, hatchPoint) + leave*1.5f;
                carrier.Carry(at, yaw, distance / carrier.WalkStride, clock, rest, parcels, load);
            }
            var passengers = run.Progress.Aboard;
            var arriving = boarding ? run.Progress.Next.riders : Array.Empty<string>();
            for (int i=0; i<kids.Length; ++i)
            {
                int next = i - passengers.Count;
                bool aboard = next < 0;
                string id = aboard ? passengers[i] : next < arriving.Length ? arriving[next] : null;
                Assign(ref kids[i], id == null ? null : FamilyMember.ById[id]);
                if (kids[i] == null) continue;
                float delay = next == 1 ? .86f : 0;
                float amount = aboard ? 1 : Mathf.Clamp01((time-delay)/4.1f);
                // Continue the same stride through the open slider. The
                // nearest seat needs less time crossing the footwell.
                float seat = (i - 1) * .55f;
                float entry = time - delay;
                float cross = aboard ? 1 : Ramp(4.01f,4.88f - .24f*seat,entry);
                float turn = aboard ? 1 : Ramp(4.44f - .28f*seat,4.94f,entry);
                float sit = aboard ? 1 : Ramp(4.63f - .22f*seat,5.08f,entry);
                float rise = aboard ? 1 : Ramp(3.94f,4.38f,entry);
                var curb = new Vector3(9.6f,.11f,next==1 ? -.93f : .42f);
                var step = new Vector3(1.23f,.08f,-.306f);
                var aisle = new Vector3(seat,.08f,-.286f);
                Vector3 feet = Vector3.Lerp(Vector3.Lerp(curb, step, amount), aisle, cross);
                feet.y += rise*.305f;
                float wave = phase == AfternoonPhase.Reaction && run.Rider == i ?
                    Mathf.Abs(Mathf.Sin(time*(i+1)*2.02f)) * (1-Ramp(1.18f,1.55f,time)) : 0;
                float distance = amount*Vector3.Distance(curb, step) + cross*Vector3.Distance(step, aisle);
                kids[i].Ride(feet, seat, distance / kids[i].RunStride, clock, turn, sit, wave,
                    aboard && run.Progress.Belt(id).state == BeltState.Latched);
            }
            if (!run.Parked) return;
            Vector3 eye, target;
            if (phase == AfternoonPhase.Home)
            {
                eye = new Vector3(5,2.35f,6.2f);
                target = new Vector3(0,1.1f,0);
            }
            else if (belt)
            {
                float x = (run.Rider-1)*.55f;
                float face = van.InverseTransformPoint(kids[run.Rider].Eye).y;
                eye = new Vector3(x*.67f,face + .16f,-.025f);
                target = new Vector3(x,face - .07f,-.55f);
            }
            else if (run.ParkedAt <= 1)
            {
                eye = new Vector3(2.2f,2.2f,-7.65f);
                target = new Vector3(1.8f,1.14f,-1.94f);
            }
            else
            {
                eye = new Vector3(3.68f,1.65f,4.6f);
                target = new Vector3(2.38f,.97f,-.5f);
            }
            frame.position = van.TransformPoint(eye);
            frame.rotation = Quaternion.LookRotation(van.TransformPoint(target)-frame.position);
            frame.fieldOfView = belt ? 64 : 57;
        }

        public void Dispose()
        {
            hatch?.Dispose();
            side?.Dispose();
            foreach (var figure in cast.Values) figure.Dispose();
            cast.Clear();
            guide.Dispose();
            foreach (var material in paint.Values) Object.Destroy(material);
            foreach (var icon in icons) Object.Destroy(icon);
            Object.Destroy(dot);
            Object.Destroy(root.gameObject);
        }
    }
}
