using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Two feeding pairs on the connector. Only the road clock and
    /// horizontal proximity to the van can advance them. No colliders, timers
    /// or random state in the driving simulation.</summary>
    internal sealed partial class TownDriveWildlife : IDisposable
    {
        private readonly struct Verge
        {
            public readonly float X, Z, Yaw, Threshold, Delay;
            public Verge(float x, float z, float yaw, float threshold, float delay)
            { X=x; Z=z; Yaw=yaw; Threshold=threshold; Delay=delay; }
        }

        // Both sites sit on the original terrain, outside the raised ribbons
        // at the Starpass intersection and behind the sidewalk before the gate.
        private static readonly Verge[] Sites = {
            new Verge(-15.5f, -22.45f, -1.04f, 11.5f, .32f), // Clear the date palm on departure.
            new Verge(-148.4f, -187, -2.19f, 24, .47f)
        };
        private readonly double[] liftOff = { -1, -1 };
        private readonly Bird[] birds = new Bird[4];
        private double lastClock = -1;
        private readonly GameObject group;
        private readonly Mesh mesh;
        private readonly Material painted;
        private readonly Texture2D atlas;

        public TownDriveWildlife(Transform host, DriveRoute route)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            // Optional dressing. Ignore a future map revision that puts
            // the birds in the street, and never block a drive for a missing shader.
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) return;
            group = new GameObject("Town Drive · white ibis");
            group.transform.SetParent(host, false);
            group.SetActive(false);
            mesh = Plumage.Build();
            atlas = new Texture2D(8, 1, TextureFormat.RGBA32, false) {
                name = "Ibis · feather and skin", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            atlas.SetPixels32(new[] {
                new Color32(239,239,228,255), new Color32(211,213,209,255),
                new Color32(226,228,218,255), new Color32(32,36,43,255),
                new Color32(193,69,46,255), new Color32(226,99,66,255),
                new Color32(117,55,42,255), new Color32(144,191,202,255)
            });
            atlas.Apply(false,true);
            painted = new Material(shader) { name = "Ibis · matte feather" };
            painted.SetTexture("_BaseMap", atlas);
            painted.SetFloat("_Smoothness", .17f);
            for (int i = 0; i < birds.Length; i++)
            {
                var site = Sites[i / 2];
                var road = route.Nearest(site.X - (i % 2) * .9, site.Z - (i % 2) * .95);
                if (road.distance > DriveRoute.RoadHalfWidth(route.Data.sections[road.sectionIndex]) + .6)
                    birds[i] = new Bird(group.transform, mesh, painted, i);
            }
        }

        public void Tick(DrivePose player, double elapsedSeconds, bool visible)
        {
            if (!group) return;
            if (group.activeSelf != visible) group.SetActive(visible);
            if (!visible || elapsedSeconds < 0 || double.IsInfinity(elapsedSeconds) || double.IsNaN(elapsedSeconds)) return;
            for (int i = 0; i < Sites.Length; i++)
            {
                var site = Sites[i];
                double dx = player.x - site.X, dz = player.z - site.Z;
                double squared = dx*dx + dz*dz;
                if (elapsedSeconds < lastClock ||
                    (squared > 150*150 && elapsedSeconds - liftOff[i] > 55)) liftOff[i] = -1;
                if (liftOff[i] < 0 && squared < site.Threshold*site.Threshold && elapsedSeconds > lastClock)
                    liftOff[i] = elapsedSeconds;
                double t = liftOff[i] < 0 ? 0 : elapsedSeconds - liftOff[i];
                for (int n = 0; n < 2; n++)
                {
                    var bird = birds[2*i+n];
                    if (bird == null) continue;
                    bool near = liftOff[i] < 0 ? squared < 115*115 : t < 55;
                    if (!near) { bird.Show(false); continue; }
                    if (elapsedSeconds == lastClock && bird.Active) continue;
                    bird.Pose(site, (float)elapsedSeconds, Mathf.Max(0, (float)t - n*site.Delay), player);
                }
            }
            lastClock = elapsedSeconds;
        }

        public void Dispose()
        {
            if (group) Object.Destroy(group);
            if (mesh) Object.Destroy(mesh);
            if (painted) Object.Destroy(painted);
            if (atlas) Object.Destroy(atlas);
        }

        private enum Joint { Body, LowerNeck, UpperNeck, Head,
            LeftLeg, LeftShin, LeftArm, LeftWrist,
            RightLeg, RightShin, RightArm, RightWrist, Count }

        private sealed class Bird
        {
            private readonly Transform pivot;
            private readonly Transform[] joints = new Transform[(int)Joint.Count];
            private readonly int index;
            public bool Active => pivot.gameObject.activeSelf;
            public void Show(bool visible) { if (visible != Active) pivot.gameObject.SetActive(visible); }

            public Bird(Transform parent, Mesh mesh, Material paint, int number)
            {
                index = number;
                pivot = new GameObject("White ibis " + (number+1)).transform;
                pivot.SetParent(parent, false);
                for (int i = 0; i < joints.Length; i++)
                {
                    joints[i] = new GameObject(((Joint)i).ToString()).transform;
                    joints[i].SetParent(pivot, false);
                }
                var skin = pivot.gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = mesh;
                skin.sharedMaterial = paint;
                skin.rootBone = pivot;
                skin.bones = joints;
                skin.quality = SkinQuality.Bone1;
                skin.localBounds = mesh.bounds;
                skin.updateWhenOffscreen = false;
                Show(false);
            }

            private void Place(int i, Vector3 origin, Quaternion rotation)
            {
                var bone = joints[i];
                bone.localPosition = origin;
                bone.localRotation = rotation;
            }

            private static float Ease(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

            public void Pose(Verge site, float clock, float t, DrivePose player)
            {
                float phase = clock * (1.34f + index*.27f) + index*2.1f;
                float feed = Ease(Mathf.Sin(phase) + .3f*Mathf.Cos(phase*1.41f) + .15f);
                float alert = Ease(t/.28f), open = Ease(t/.38f), air = Mathf.Max(0,t-.22f);
                float stretch = Ease(air/.45f);
                float distance = air*(4+index*.27f) + 5.7f*(air+Mathf.Exp(-air)-1);
                float yaw = site.Yaw + .09f*(index%2);
                float x = site.X - .9f*(index%2) + distance*Mathf.Sin(yaw);
                float z = site.Z - .95f*(index%2) + distance*Mathf.Cos(yaw);
                double dx = x-player.x, dz=z-player.z;
                Show(dx*dx+dz*dz < 420*420);
                if (!Active) return;
                float glide = Ease((Mathf.Sin(air*1.64f+index)-.12f)*2)*Ease((air-2.2f)/1.3f);
                float wing = air*2*Mathf.PI*(3.55f+index*.047f);
                float climb = 16*(1-Mathf.Exp(-air*.33f));
                float heave = .038f*Mathf.Sin(wing+.65f)*stretch*(1-glide);
                pivot.SetPositionAndRotation(new Vector3(x,-.07f+climb+heave,z),
                    Quaternion.Euler(0, (yaw-(1-alert)*.43f*(index%2))*Mathf.Rad2Deg,0));

                float dip = feed*(1-alert);
                var body = new Vector3(0,.31f,0);
                Place((int)Joint.Body, body, Quaternion.Euler(-7*stretch*(1-glide),0,0));
                // Feed by curving the neck, leaving the feet planted and
                // the bill clear of the soil. In flight the neck stretches forward.
                var neck = body + new Vector3(0,.014f,.095f);
                var lower = Quaternion.Euler(Mathf.Lerp(4 + 110*dip,82,stretch),0,0);
                Place((int)Joint.LowerNeck,neck,lower);
                var joint = neck + lower * new Vector3(0,.135f,0);
                var upper = Quaternion.Euler(Mathf.Lerp(22 + 127*dip,88,stretch),0,0);
                Place((int)Joint.UpperNeck,joint,upper);
                Place((int)Joint.Head,joint + upper*new Vector3(0,.135f,0),
                    Quaternion.Euler(39*dip - 3*stretch, 14*Mathf.Sin(phase*.84f)*(1-alert),0));
                float trail = Ease((air-.02f)/.53f);
                float beat = 11+48*Mathf.Cos(wing)*(1-glide);
                float tip = 8+60*Mathf.Cos(wing-.56f)*(1-glide);
                for (int side = -1; side <= 1; side += 2)
                {
                    int j = (int)(side<0 ? Joint.LeftLeg : Joint.RightLeg);
                    // Flex one hock at a time between probes. The supporting
                    // foot stays planted until the bird pushes off.
                    float lift = Ease((side*Mathf.Sin(.63f*phase)-.73f)/.27f)*(1-feed)*(1-alert);
                    var hip = new Vector3(.034f*side,.245f,side*.023f);
                    var knee = Quaternion.Euler(14+16*lift+73*trail,0,0);
                    Place(j,hip,knee);
                    Place(j+1,hip+knee*new Vector3(0,-.123f,0),Quaternion.Euler(-14-26*lift+103*trail,0,0));

                    // Secondaries extend from the folded elbow. The outer
                    // primaries unfold from the wrist, lagging the downstroke.
                    var shoulder = new Vector3(side*.070f,.337f,Mathf.Lerp(-.105f,.025f,open));
                    var arm = Quaternion.Slerp(Quaternion.LookRotation(Vector3.up,Vector3.right*side),
                        Quaternion.Euler(0,-side*6,side*beat),open);
                    var wrist = Quaternion.Slerp(Quaternion.LookRotation(Vector3.up,-Vector3.right*side),
                        Quaternion.Euler(0,side*11,side*tip),Ease((t-.045f)/.36f));
                    Place(j+2,shoulder,arm);
                    var elbow = new Vector3(side*Mathf.Lerp(.155f,.185f,open),-.013f*(1-open),0);
                    Place(j+3,shoulder+arm*elbow,wrist);
                }
            }
        }
    }
}
