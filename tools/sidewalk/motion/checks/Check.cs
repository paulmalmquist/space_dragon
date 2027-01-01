// Local arithmetic check on the actual rig, clips and tread. No Unity, rendering,
// facial animation, muscle controller or floating point parity implied.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace UnityEngine
{
    public static class Application { public static string streamingAssetsPath; }

    public sealed class Transform
    {
        public string name;
        public Transform parent;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localPosition;

        public Vector3 position
        {
            get => parent == null ? localPosition : parent.position + parent.rotation * localPosition;
            set => localPosition = parent == null ? value :
                Quaternion.Inverse(parent.rotation) * (value - parent.position);
        }
        public Quaternion rotation
        {
            get => parent == null ? localRotation : parent.rotation * localRotation;
            set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value;
        }
        public void SetPositionAndRotation(Vector3 p, Quaternion q)
        {
            position = p;
            rotation = q;
        }
    }
}

public sealed class SidewalkChild
{
    public readonly Transform Root = new Transform();
    readonly Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
    readonly Transform[] bones;
    readonly Vector3[] position, idlePos, bind;
    readonly Quaternion[] rotation, idleRot;
    readonly Vector3[,] tread = new Vector3[2, 54];
    readonly float[,] weight = new float[2, 54];
    readonly int[] foot = new int[2], toe = new int[2];

    public Transform Bone(string name) => byName[name];
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    public SidewalkChild(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        if (new string(r.ReadChars(4)) != "SDC1") throw new InvalidDataException(path);
        int n = r.ReadInt32();
        if (n < 1 || n > 128) throw new InvalidDataException(path);
        bones = new Transform[n];
        position = new Vector3[n * 186];
        rotation = new Quaternion[n * 186];
        idlePos = new Vector3[n];
        idleRot = new Quaternion[n];
        bind = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            var name = r.ReadString();
            int p = r.ReadInt32();
            bones[i] = byName[name] = new Transform {
                name = name, parent = p < 0 ? Root : bones[p], localPosition = V(r)
            };
            bind[i] = bones[i].position;
        }
        for (int i = 0; i < position.Length; i++)
        {
            position[i] = V(r);
            rotation[i] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        }
        for (int j = 0; j < n; j++)
        {
            string name = bones[j].name;
            if (name.EndsWith("_thigh") || name.EndsWith("_shin")
                || name.EndsWith("_foot") || name.EndsWith("_toes"))
            {
                int i = (name[0] == 'l' ? 1 : 17) * n + j;
                idlePos[j] = position[i];
                idleRot[j] = rotation[i];
                continue;
            }
            idleRot[j] = rotation[j];
            for (int k = 0; k < 62; k++)
            {
                idlePos[j] += position[k*n+j] / 62;
                idleRot[j] = Quaternion.Slerp(idleRot[j], rotation[k*n+j], 1f / (k+1));
            }
        }
        // Skip every texture, mesh and expression. Read only sole markers and toe weights.
        r.BaseStream.Position = r.BaseStream.Length - 4 - 16*54*2;
        for (int s = 0; s < 2; s++)
        {
            string side = s == 0 ? "l_" : "r_";
            foot[s] = Array.IndexOf(bones, Bone(side + "foot"));
            toe[s] = Array.IndexOf(bones, Bone(side + "toes"));
            for (int i = 0; i < 54; i++)
            {
                tread[s,i] = V(r);
                weight[s,i] = r.ReadSingle();
            }
        }
        if (new string(r.ReadChars(4)) != "DONE") throw new InvalidDataException(path);
    }

    public void Pose(float walkFrame, float time, float idleBlend, float runWeight)
    {
        float gait = Mathf.Repeat(walkFrame, 62);
        int n = bones.Length, a = (int)gait, b = (a+1) % 62;
        for (int j = 0; j < n; j++)
        {
            var p = Vector3.Lerp(position[a*n+j], position[b*n+j], gait-a);
            var q = Quaternion.Slerp(rotation[a*n+j], rotation[b*n+j], gait-a);
            bones[j].localPosition = Vector3.Lerp(p, idlePos[j], idleBlend);
            bones[j].localRotation = Quaternion.Slerp(q, idleRot[j], idleBlend);
        }
    }

    public void FillTread(bool left, Vector3[] output)
    {
        int s = left ? 0 : 1, a = foot[s], b = toe[s];
        var ankle = bones[a].position;
        var ball = bones[b].position;
        var qa = bones[a].rotation;
        var qb = bones[b].rotation;
        for (int i = 0; i < 54; i++)
            output[i] = Vector3.Lerp(ankle + qa * (tread[s,i] - bind[a]),
                ball + qb * (tread[s,i] - bind[b]), weight[s,i]);
    }
}

static class Check
{
    static void Require(bool pass, string reason)
    {
        if (!pass) throw new InvalidOperationException(reason);
    }

    static Vector3 Ground(float s, float x) => new Vector3(x - 91,
        x > 4.20f ? .014f : x > 3.96f ? .15f : x > 1f ?
        Mathf.Lerp(.08f, .025f, Mathf.InverseLerp(1, 1.55f, x)) : .125f, s - 150);

    static void Rehearse(int hz, SidewalkChild luke, SidewalkChild lyla)
    {
        var pair = new SidewalkPair(luke, lyla, Ground, 0, 120, 20);
        var first = new Vector3[216];
        var present = new bool[216];
        var sole = new Vector3[54];
        float independent = 0;
        int samples = 0;
        for (int i = 0; i < 40*hz; i++)
        {
            float t = (float)i / hz;
            float go = t switch {
                < .8f => 0, < 7 => 1, < 8 => 0, < 15 => 1, < 17 => -1, < 19 => 0,
                < 20 => -1, < 28 => 0, < 36 => 1, _ => 0
            };
            float side = t switch { < 20 => 0, < 24 => 1, < 25 => 0, < 28 => -1, _ => 0 };
            float run = t switch {
                < 3 => 0, < 4 => .5f, < 9 => 1, < 12 => .5f, < 20 => 0, < 25 => 1,
                < 28 => .5f, < 31 => 1, _ => 0
            };
            pair.Tick(1f / hz, go, side, run, i == 30*hz);
            Require(pair.LeadLyla == (i >= 30*hz), "Leader handover");
            Require(pair.Lateral >= -1.05f && pair.Lateral <= 4.65f, "Boundary");
            Require(float.IsFinite(pair.Leader.position.y) && float.IsFinite(pair.Follower.position.y),
                "Nonfinite coordinate");
            if (i == 24*hz) Require(pair.Lateral > 4.2f, "Did not cross curb");
            if (i == 28*hz) Require(pair.Lateral < 3.96f, "Did not return");
            // First twenty seconds are entirely on the level segment. Classify
            // contact independently by absolute height, without consulting the solver.
            if (i >= 20*hz) continue;
            for (int shoe = 0; shoe < 4; shoe++)
            {
                (shoe < 2 ? luke : lyla).FillTread(shoe % 2 == 0, sole);
                for (int j = 0; j < 54; j++)
                {
                    int id = shoe*54+j;
                    bool down = sole[j].y <= .12552f;
                    Require(sole[j].y >= .1248f, "Tread penetration");
                    if (down && present[id])
                    {
                        independent = Mathf.Max(independent, 1000f * (sole[j] - first[id]).magnitude);
                        samples++;
                    }
                    else if (down) first[id] = sole[j];
                    present[id] = down;
                }
            }
        }
        Console.WriteLine($"{hz} Hz   pair {pair.LukeSlideMm:F3} / {pair.LylaSlideMm:F3} mm   " +
            $"flat {independent:F3} mm   {samples} consecutive vertex pairs   {pair.CurbSteps} height changes");
        Require(pair.CurbSteps >= 4 && pair.PlantedSamples > hz*30 && samples > hz*120,
            "Missing contact coverage");
        Require(independent < 5 && pair.WorstSlideMm < 5, "Slide");
        Require(pair.Speed == 0 && pair.FollowerSpeed == 0, "Did not settle");
        pair.Reset(10);
        Require(!pair.LeadLyla && pair.WorstSlideMm == 0 && pair.PlantedSamples == 0, "Reset");
    }

    // Replay the two handovers and both reversals in the pair camera take.
    static void Passing(int hz, SidewalkChild luke, SidewalkChild lyla, bool curb = false)
    {
        var pair = new SidewalkPair(luke, lyla, Ground, 1, 36.26886f, 6);
        float dt = 1f/hz;
        var knees = new[] { luke.Bone("l_shin"), luke.Bone("r_shin"), lyla.Bone("l_shin"), lyla.Bone("r_shin") };
        var feet = new[] { luke.Bone("l_foot"), luke.Bone("r_foot"), lyla.Bone("l_foot"), lyla.Bone("r_foot") };
        var before = new Vector3[4];
        var last = new Vector3[4];
        float worst = 0, minBend = 180;
        float[] closest = { 5,5,5 };
        for (int i = 0; i < hz*3/2; i++) pair.Tick(dt, 0, 0, 0, false);
        pair.ResetMetrics();
        for (int i = 0; i < 30*hz; i++)
        {
            float t=(float)i/hz;
            float w=t<1.3f?0:t<15.3f?1:t<17.3f?0:t<24.6f?-1:t<26?0:t<29.2f?1:0;
            float run=t<7?0:t<9.5f?.5f:t<14.5f?1:t<19?0:t<22.8f?1:t<25?.5f:0;
            bool swap=i==7*hz || i==18*hz;
            float d=0;
            if (curb)
            {
                w=t<1?0:t<4?1:t<17.5f?0:t<25?1:t<26.4f?0:t<29?-1:0;
                d=t>=4 && t<10?1:t>=10 && t<17.5f && pair.Lateral>.1f?-1:0;
                run=t<4?0:t<16?1:t<18?0:t<20?.5f:t<24?1:0;
                swap=i==2*hz || i==17*hz;
            }
            float pass=Mathf.Min(Mathf.InverseLerp(7.2f,11.9f,pair.Distance),
                Mathf.InverseLerp(26.1f,22.3f,pair.Distance));
            if(Mathf.Abs(d)>.02f || pair.Lateral>1.02f)pass=0;
            pair.SingleFile=Mathf.MoveTowards(pair.SingleFile,pass,dt*2);
            if(Mathf.Abs(w)>.1f && pass>0)
                d=Mathf.Clamp((.815f-pair.Lateral)*1.46f,-.55f,.55f)*pass;
            pair.Tick(dt,w,d,run,swap);
            for (int j=0; j<4; j++)
            {
                var hip=knees[j].parent.position;
                var knee=knees[j].position;
                var foot=feet[j].position;
                var axis=(foot-hip).normalized;
                var forward=(j<2 ? luke : lyla).Root.rotation * Vector3.forward;
                Require(Vector3.Dot(knee-hip, forward-axis*Vector3.Dot(forward,axis))>0, "Knee inversion");
                minBend=Mathf.Min(minBend, Vector3.Angle(knee-hip,foot-knee));
                // The departure from linear motion varies with sample rate. Compare at matching Hz.
                if(i>1) worst=Mathf.Max(worst, ((knee-last[j])-(last[j]-before[j])).magnitude*500);
                before[j]=last[j];
                last[j]=knee;
            }
            int k=t<14?0:t<25?1:2;
            float gap=Vector3.Distance(pair.Leader.position,pair.Follower.position);
            closest[k]=Mathf.Min(closest[k],gap);
        }
        string script = curb ? "Curb" : "Together";
        Console.WriteLine($"{hz} Hz   {script} min bend {minBend:F2} deg   peak knee midpoint deviation {worst:F2} mm");
        if (curb) Require(pair.CurbSteps>=4, "Missing curb crossings");
        Console.WriteLine($"{hz} Hz   minimum root gap {closest[0]:F3} / {closest[1]:F3} / {closest[2]:F3} m   slide {pair.WorstSlideMm:F3} mm");
        foreach (var gap in closest) Require(gap >= .50f, "Passing clearance");
        Require(pair.WorstSlideMm < 5, "Slide while passing");
    }

    static void Main(string[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Supply the private StreamingAssets directory");
        Application.streamingAssetsPath = args[0];
        string folder = Path.Combine(args[0], "TownDriveLocal");
        foreach (int hz in new[] { 30, 60, 120 })
        {
            Passing(hz, new SidewalkChild(Path.Combine(folder, "luke.bin")),
                new SidewalkChild(Path.Combine(folder, "lyla.bin")));
            if (hz <= 60) Passing(hz, new SidewalkChild(Path.Combine(folder, "luke.bin")),
                new SidewalkChild(Path.Combine(folder, "lyla.bin")), true);
            Rehearse(hz, new SidewalkChild(Path.Combine(folder, "luke.bin")),
                new SidewalkChild(Path.Combine(folder, "lyla.bin")));
        }
    }
}
