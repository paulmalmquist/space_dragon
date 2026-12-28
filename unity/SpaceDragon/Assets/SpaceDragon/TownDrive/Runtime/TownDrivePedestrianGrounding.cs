using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>One bounded 60-pose shoe-floor profile per imported rig, shared by every actor.</summary>
    internal sealed class TownDrivePedestrianGrounding
    {
        public const int FrameCount=60;
        public const float SidewalkHeight=.12f;
        private readonly float[] floors=new float[FrameCount];
        private float cycleMetres = 1.5f;
        public float Floor(int frame)=>floors[Math.Max(0,Math.Min(FrameCount-1,frame))];
        public float FloorBetween(int frame, double phase) =>
            Mathf.Lerp(floors[frame], floors[(frame + 1) % FrameCount], (float)(phase * FrameCount - frame));

        public double Phase(DrivePedestrian person, double time) =>
            ((person.phaseDistance + time * person.speed) / (cycleMetres * person.heightScale)) % 1;

        // Estimate the distance covered in one loop from the backwards
        // travel of the planted toes. The two walk clips have different
        // stride lengths despite their matching durations.
        internal static float MeasuredStride(Vector3[] left, Vector3[] right)
        {
            var strides = new List<float>(FrameCount * 2);
            void Collect(Vector3[] samples)
            {
                float low = float.PositiveInfinity;
                foreach (var toe in samples) low = Mathf.Min(low, toe.y);
                for (int i = 0; i < samples.Length; ++i)
                {
                    var a = samples[i];
                    var b = samples[(i + 1) % samples.Length];
                    if (Mathf.Max(a.y, b.y) > low + .025f) continue;
                    float distance = Mathf.Abs(b.z - a.z) * samples.Length;
                    if (distance > .7f && distance < 2.2f) strides.Add(distance);
                }
            }
            Collect(left);
            Collect(right);
            if (strides.Count < 12) return 1.5f;
            strides.Sort();
            return strides[strides.Count / 2];
        }
        public static int Frame(double phase,double distance)
        {
            int stride=distance<60?1:3;
            return Math.Max(0,Math.Min(FrameCount-1,(int)Math.Floor(phase*FrameCount/stride)*stride));
        }
        public static TownDrivePedestrianGrounding Bake(GameObject template,AnimationClip clip, bool measureStride = false)
        {
            if(template==null||clip==null||clip.length<=0)throw new ArgumentException("Pedestrian grounding requires an imported rig and walk clip.");
            var profile=new TownDrivePedestrianGrounding();
            var probe=UnityEngine.Object.Instantiate(template);probe.name="TownDrive grounding probe";probe.SetActive(false);
            probe.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);probe.transform.localScale=Vector3.one;
            foreach(var animator in probe.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            foreach(var animation in probe.GetComponentsInChildren<Animation>(true))animation.enabled=false;
            var mesh=new Mesh{name="TownDrive grounding sample"};var vertices=new List<Vector3>(10000);
            try
            {
                var skins=probe.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(skins.Length==0)throw new InvalidOperationException("Pedestrian template has no skinned geometry.");
                Transform left = null, right = null;
                if (measureStride)
                {
                    foreach (var bone in skins[0].bones)
                    {
                        if (bone.name == "Bip01 L Toe0") left = bone;
                        if (bone.name == "Bip01 R Toe0") right = bone;
                    }
                }
                var leftSteps = left && right ? new Vector3[FrameCount] : null;
                var rightSteps = left && right ? new Vector3[FrameCount] : null;
                for(int frame=0;frame<FrameCount;frame++)
                {
                    clip.SampleAnimation(probe,clip.length*frame/FrameCount);float floor=float.PositiveInfinity;
                    if (leftSteps != null)
                    {
                        leftSteps[frame] = probe.transform.InverseTransformPoint(left.position);
                        rightSteps[frame] = probe.transform.InverseTransformPoint(right.position);
                    }
                    foreach(var skin in skins)
                    {
                        // BakeMesh(false) produces skin-local vertices. Apply the
                        // complete skin-to-root transform once, including scale.
                        skin.BakeMesh(mesh,false);mesh.GetVertices(vertices);
                        var toRoot=probe.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                        foreach(var vertex in vertices)floor=Math.Min(floor,toRoot.MultiplyPoint3x4(vertex).y);
                    }
                    if(float.IsNaN(floor)||float.IsInfinity(floor))throw new InvalidOperationException("Pedestrian walk has no finite planted-shoe floor.");
                    profile.floors[frame]=floor;
                }
                if (leftSteps != null) profile.cycleMetres = MeasuredStride(leftSteps, rightSteps);
                return profile;
            }
            finally{UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(probe);}
        }
    }
}
