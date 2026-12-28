using System;
using UnityEngine;
using SpaceDragon.FirstContact;
using Bone=UnityEngine.HumanBodyBones;
using Object=UnityEngine.Object;

// The source recordings are the Story's biped rotations, not Unity .anim files.
// Bake them through the imported Humanoid, never copying the biped's local axes.
[Serializable]
public class FamilyMotion {
    public string recording;
    public float length;
    public int steps;
    public float[] values;
    const int Width=102;
    public void Sample(float seconds,ref HumanPose pose){
        float frame=Mathf.Repeat(seconds,length)*steps/length;
        int a=Math.Min((int)frame,steps-1)*Width, b=a+Width;
        float u=frame-a/Width;
        float Read(int i)=>Mathf.Lerp(values[a+i],values[b+i],u);
        pose.bodyPosition=new Vector3(Read(0),Read(1),Read(2));
        pose.bodyRotation=Quaternion.Slerp(Q(a),Q(b),u);
        for(int j=0;j<pose.muscles.Length;j++)pose.muscles[j]=Read(j+7);
    }
    Quaternion Q(int i)=>new Quaternion(values[i+3],values[i+4],values[i+5],values[i+6]);
#if UNITY_EDITOR
    public static FamilyMotion Bake(Animator anim,string clip){
        var origin=new GameObject("Reference");
        var motion=new StoryMotion();
        var female=clip.StartsWith("f.");
        var r=new StoryRig("Study",female?"maria.sdm":"paul.sdm",motion,origin.transform,new Material[2],11);
        var source=motion[clip];
        var data=new FamilyMotion{recording=clip,length=source.Seconds,steps=Mathf.RoundToInt(source.Seconds*30)};
        data.values=new float[(data.steps+1)*Width];
        using var handler=new HumanPoseHandler(anim.avatar,anim.transform);
        var pose=new HumanPose{muscles=new float[HumanTrait.MuscleCount]};
        if(HumanTrait.MuscleCount!=Width-7)throw new Exception("Unexpected muscle count");
        handler.GetHumanPose(ref pose);
        var rest=anim.GetComponentsInChildren<Transform>();
        var rotations=Array.ConvertAll(rest,t=>t.localRotation);
        var positions=Array.ConvertAll(rest,t=>t.localPosition);
        void Reset(){
            for(int j=0;j<rest.Length;j++)rest[j].SetLocalPositionAndRotation(positions[j],rotations[j]);
        }
        Transform T(Bone b)=>anim.GetBoneTransform(b);
        var turn=new Quaternion[(int)Bone.LastBone];
        for(int i=0;i<turn.Length;i++)if(T((Bone)i))turn[i]=T((Bone)i).rotation;
        var hip=T(Bone.Hips);
        var home=hip.position;
        var leg=Vector3.Distance(T(Bone.LeftUpperLeg).position,T(Bone.LeftLowerLeg).position)+Vector3.Distance(T(Bone.LeftLowerLeg).position,T(Bone.LeftFoot).position);
        var skin=anim.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked=new Mesh(); var points=new System.Collections.Generic.List<Vector3>();
        var input=new Quaternion[motion.bones.Length];
        var indexes=Array.ConvertAll(r.Bones,b=>Array.IndexOf(motion.bones,b.name));
        void Copy(Bone id,string part){
            T(id).rotation=r.Bone(part).rotation*Quaternion.Inverse(r.RestTurn(part))*turn[(int)id];
        }
        void Point(Bone id,Bone next,string a,string b,float open=0){
            var dir=(r.Bone(b).position-r.Bone(a).position).normalized;
            dir.x+=open;
            var t=T(id);
            t.rotation=Quaternion.FromToRotation((T(next).position-t.position).normalized,dir)*t.rotation;
        }
        for(int k=0;k<=data.steps;k++){
            Reset();
            motion.Sample(source,source.Seconds*k/data.steps,false,input,out var seat);
            for(int i=0;i<indexes.Length;i++)if(indexes[i]>=0)r.Bones[i].localRotation=input[indexes[i]];
            hip.position=home+(seat-r.RestPlace("Pelvis")*(source.leg/r.leg))*(leg/source.leg);
            Copy(Bone.Hips,"Pelvis");Copy(Bone.Spine,"Spine");Copy(Bone.Chest,"Spine1");
            if(T(Bone.UpperChest))Copy(Bone.UpperChest,"Spine2");
            Copy(Bone.Neck,"Neck");Copy(Bone.Head,"Head");
            for(int s=0;s<2;s++){
                var p=s==0?"L ":"R ";
                var sign=s==0?-1:1;
                var up=Bone.LeftUpperLeg+s;var knee=Bone.LeftLowerLeg+s;var foot=Bone.LeftFoot+s;
                Point(up,knee,p+"Thigh",p+"Calf");Point(knee,foot,p+"Calf",p+"Foot");Copy(foot,p+"Foot");
                var shoulder=Bone.LeftShoulder+s; var arm=Bone.LeftUpperArm+s; var elbow=Bone.LeftLowerArm+s; var hand=Bone.LeftHand+s;
                Copy(shoulder,p+"Clavicle");
                Point(arm,elbow,p+"UpperArm",p+"Forearm",sign*.065f);
                Point(elbow,hand,p+"Forearm",p+"Hand",sign*.03f);
                // Follow forearm pronation with the thumb toward the leading edge.
                var axis=(T(hand).position-T(elbow).position).normalized;
                var index=T(s==0?Bone.LeftIndexProximal:Bone.RightIndexProximal);
                var little=T(s==0?Bone.LeftLittleProximal:Bone.RightLittleProximal);
                var radial=Vector3.ProjectOnPlane(index.position-little.position,axis);
                var leading=Vector3.ProjectOnPlane(Vector3.forward,axis);
                float twist=Vector3.SignedAngle(radial,leading,axis);
                T(elbow).rotation=Quaternion.AngleAxis(twist*.8f,axis)*T(elbow).rotation;
            }
            handler.GetHumanPose(ref pose);
            for(int i=55;i<pose.muscles.Length;i++)
                if((i-55)%20>=4)pose.muscles[i]=Mathf.Lerp(pose.muscles[i],(i-55)%4==1?0:.48f,.5f);
            // Evaluate the actual solved skin and support the lowest sole.
            handler.SetHumanPose(ref pose);
            skin.BakeMesh(baked);
            baked.GetVertices(points); float low=float.PositiveInfinity;
            var matrix=Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
            foreach(var point in points)low=Mathf.Min(low,matrix.MultiplyPoint3x4(point).y);
            pose.bodyPosition.y+=(.001f-low)/anim.humanScale;
            var at=k*Width;
            for(int i=0;i<3;i++)data.values[at+i]=pose.bodyPosition[i];
            for(int i=0;i<4;i++)data.values[at+3+i]=pose.bodyRotation[i];
            Array.Copy(pose.muscles,0,data.values,at+7,pose.muscles.Length);
        }
        Reset();
        Object.DestroyImmediate(baked);Object.DestroyImmediate(r.skin.sharedMesh);Object.DestroyImmediate(origin);
        return data;
    }
#endif
}
