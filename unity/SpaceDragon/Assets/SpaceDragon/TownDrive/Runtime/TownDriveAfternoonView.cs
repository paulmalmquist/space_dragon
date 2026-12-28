using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Fictional curbside sets and toy figures. There is no school
    /// model, human scan, photograph or character asset behind these shapes.</summary>
    internal sealed partial class TownDriveAfternoonView : IDisposable
    {
        const int Ink = 0x17354A, Cream = 0xFFF8DF, Gold = 0xFFC446, Glass = 0x426B79, Leaf = 0x33794D;
        readonly int[] colors = { 0xE9624F, 0x33AB85, 0x459BC6, 0xDE8840, 0x537BC9 };
        readonly int[] shirts = { 0x3FC4A1, 0xF6865A, 0x57A8EE };
        readonly Transform root, actor, parcels;
        readonly Transform[] sites = new Transform[4];
        readonly Figure[] kids = new Figure[3];
        readonly Figure carrier;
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
            for (int i = 0; i < 3; ++i) kids[i] = new Figure(this, shirts[i], 1, true);
            carrier = new Figure(this, 0x228A9E, 1.31f, false);
            parcels = Group(actor, "Trunk load", Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(parcels, 0xC69A68, side*.2f, 0, 0, .33f,.4f,.21f);
                Part(parcels, Leaf, side*.2f, .21f, 0, .26f,.22f,.18f,true);
                Part(parcels, 0xD64F35, side*.2f+.07f, .19f, .04f, .13f,.15f,.13f,true);
                Part(parcels, 0xFFD28A, side*.2f-.1f,.23f,0,.1f,.36f,.1f,true);
            }
        }

        void BuildSite(Transform site, int id)
        {
            int accent = colors[id];
            // The school apron meets a bend. Set its top at 45 mm, just
            // below the 50 mm road, so the asphalt defines the curved edge.
            float apron = id == 3 ? -.025f : 0;
            Part(site, 0x66686A, 4.4f,apron-.03f,0, 16,.06f,44);
            Part(site, 0xCFC7B3, 8,.025f,0, 7,.05f,34);
            for (int i = -2; i <= 2; ++i)
            {
                Part(site, Cream, 0,apron+.009f,i*7+3.5f, 3.4f,.015f,.105f);
                Part(site, Cream, 1.7f,apron+.009f,i*7, .105f,.015f,7);
            }
            for (int i = -1; i <= 1; i += 2)
                Part(site, Gold, 0,apron+.011f,3.25f*i, 2.9f,.014f,.15f);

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

        sealed class Figure
        {
            public readonly Transform body;
            readonly Transform[] arms = new Transform[2], legs = new Transform[2];
            readonly Transform belt, bag;
            readonly float size;
            public Figure(TownDriveAfternoonView stage, int color, float size, bool child)
            {
                this.size = size;
                body = Group(stage.actor, child ? "Rider" : "Shopper", Vector3.zero);
                body.localScale = Vector3.one*size;
                stage.Part(body, color, 0,.68f,0,.44f,.53f,.3f,true);
                stage.Part(body, Cream, 0,1.05f,0,.42f,.43f,.415f,true);
                stage.Part(body, color, 0,1.19f,-.02f,.448f,.23f,.445f,true);
                stage.Part(body, color, 0,1.185f,.117f,.423f,.034f,.308f,true);
                bag = stage.Part(body, Gold, 0,.705f,-.18f,.38f,.4f,.17f,true);
                belt = stage.Part(body, Ink, 0,.7f,.146f,.068f,.53f,.036f);
                belt.localRotation = Quaternion.Euler(0,0,-33);
                for (int i = 0; i < 2; ++i)
                {
                    float s = i*2-1;
                    stage.Part(body, Ink, s*.075f,1.055f,.191f,.036f,.055f,.025f,true);
                    stage.Part(body, Ink, s*.026f,.982f,.19f,.063f,.015f,.02f,true).localRotation = Quaternion.Euler(0,0,17*s);
                    arms[i] = Group(body,"Arm",new Vector3(.207f*s,.82f,0));
                    stage.Part(arms[i], color, 0,-.115f,0,.137f,.325f,.157f,true);
                    stage.Part(arms[i], Cream, 0,-.302f,0,.124f,.126f,.13f,true);
                    legs[i] = Group(body,"Leg",new Vector3(.1f*s,.5f,0));
                    stage.Part(legs[i], Ink, 0,-.208f,0,.163f,.49f,.18f,true);
                    stage.Part(legs[i], Cream, 0,-.436f,.036f,.17f,.136f,.259f,true);
                }
            }

            public void Pose(Vector3 position, float yaw, float cycle, float sitting, float cheer, bool buckled)
            {
                float step = Mathf.Sin(cycle);
                body.localPosition = position + Vector3.up * (size*.025f*Mathf.Abs(step) + .052f*cheer);
                body.localRotation = Quaternion.Euler(6 * Mathf.Sin(cycle*2), yaw, -8*cheer);
                bag.gameObject.SetActive(sitting < .5f);
                belt.gameObject.SetActive(buckled);
                for (int i = 0; i < 2; ++i)
                {
                    float side = i*2-1;
                    arms[i].localRotation = Quaternion.Euler(side*step*29 - sitting*32, 0, side*(9+125*cheer));
                    legs[i].localRotation = Quaternion.Euler(-side*step*32 - sitting*74,0,0);
                }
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
            carrier.body.gameObject.SetActive(shopping);
            parcels.gameObject.SetActive(shopping);
            if (shopping)
            {
                float walk = Mathf.Clamp01(time/5.4f), load = Ramp(5.4f,6.55f,time);
                Vector3 at = Vector3.Lerp(new Vector3(9.7f,.1f,-2),new Vector3(.03f,.075f,-3.32f),walk);
                at.x -= Ramp(6.5f,8,time)*1.5f;
                carrier.Pose(at, -98*(1-Ramp(4.5f,5.4f,time)) - 72*Ramp(6.4f,7.4f,time),
                    walk*14*Mathf.PI,0,0,false);
                var bags = at + Quaternion.Euler(0,-98*(1-Ramp(4.5f,5.4f,time)),0)*new Vector3(0,.81f,.4f);
                parcels.localPosition = Vector3.Lerp(bags,new Vector3(0,.74f,-2.14f),load);
                parcels.localScale = run.Stop == 0 ? Vector3.one : new Vector3(1.35f,.57f,1.47f);
                for (int i=0; i<parcels.childCount; ++i)
                    parcels.GetChild(i).gameObject.SetActive(run.Stop == 0 || i%4 == 0);
            }
            for (int i=0; i<kids.Length; ++i)
            {
                bool walk = boarding && (run.Stop == 2 ? i < 2 : i == 2);
                bool aboard = i < run.Progress.Aboard.Count;
                kids[i].body.gameObject.SetActive(walk || aboard);
                if (!walk && !aboard) continue;
                float delay = i == 1 ? .86f : 0;
                float amount = walk ? Mathf.Clamp01((time-delay)/4.1f) : 1;
                float climb = walk ? Ramp(4,5.08f,time-delay) : 1;
                float rise = walk ? Ramp(3.9f,4.5f,time-delay) : 1;
                Vector3 feet = Vector3.Lerp(new Vector3(9.6f,.11f,i==1 ? -.93f : .42f),
                    new Vector3(1.23f,.08f,-.54f), amount);
                feet.y += rise*.305f;
                feet = Vector3.Lerp(feet, new Vector3((i-1)*.51f,.287f,-.7f),climb);
                float wave = phase == AfternoonPhase.Reaction && run.Rider == i ?
                    Mathf.Abs(Mathf.Sin(time*(i+1)*2.02f)) : 0;
                kids[i].Pose(feet, -90 + climb*103, amount*16*Mathf.PI, climb, wave,
                    aboard && run.Progress.Belt(run.Progress.Aboard[i]).state == BeltState.Latched);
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
                float x = (run.Rider-1)*.51f;
                eye = new Vector3(x*.67f,1.4f,-.13f);
                target = new Vector3(x,1.17f,-.66f);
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
            guide.Dispose();
            foreach (var material in paint.Values) Object.Destroy(material);
            foreach (var icon in icons) Object.Destroy(icon);
            Object.Destroy(dot);
            Object.Destroy(root.gameObject);
        }
    }
}
