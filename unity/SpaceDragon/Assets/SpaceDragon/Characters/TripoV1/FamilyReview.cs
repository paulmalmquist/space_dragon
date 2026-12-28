using System;
using System.IO;
using System.Collections;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;
using SpaceDragon.FirstContact;
using Bone=UnityEngine.HumanBodyBones;

public sealed class FamilyReview : MonoBehaviour {
    public Animator[] actors=new Animator[5];
    public FamilyMotion[] idle=new FamilyMotion[5],walk=new FamilyMotion[5];
    public float[] lift=new float[31*5];
    public Transform reference, materialTemplate;
    public Camera view;
    public const float Step=2.02f;
    public static Vector3 Seat(int i,bool today)=>new Vector3(2-i,today?Step:0,today?-2.7f:0);
    StoryCast cast;
    StoryPaint paint;
    StoryRig[] current;
    HumanPoseHandler[] solvers=new HumanPoseHandler[5];
    HumanPose pose,other;
    bool control;
    float time;
    public void Setup(bool onlyCurrent){
        control=onlyCurrent;
        paint=new StoryPaint(materialTemplate,reference);
        cast=new StoryCast(reference,paint);
        current=new[]{cast.paul,cast.maria,cast.luke,cast.lyla,cast.luna};
        pose.muscles=new float[HumanTrait.MuscleCount];other.muscles=new float[HumanTrait.MuscleCount];
        for(int i=0;i<5;i++){
            current[i].root.position=Seat(i,true);
            var a=actors[i];a.gameObject.SetActive(!control);
            if(!control)solvers[i]=new HumanPoseHandler(a.avatar,a.transform);
        }
    }
    public void Frame(float t,float dt,float yaw){
        time=t;
        var rotation=Quaternion.Euler(0,yaw,0);
        cast.Tick(dt);
        float w=Mathf.SmoothStep(0,1,(t-7)*2);
        for(int i=0;i<5;i++){
            current[i].root.rotation=rotation;
            if(control)continue;
            var a=actors[i];a.transform.SetPositionAndRotation(Seat(i,false),rotation);
            idle[i].Sample(t+i*1.3f,ref pose);
            if(w>0){
                walk[i].Sample(t-7+i*(4f/30f),ref other);
                for(int j=0;j<pose.muscles.Length;j++)pose.muscles[j]=Mathf.Lerp(pose.muscles[j],other.muscles[j],w);
                pose.bodyRotation=Quaternion.Slerp(pose.bodyRotation,other.bodyRotation,w);
                pose.bodyPosition=Vector3.Lerp(pose.bodyPosition,other.bodyPosition,w);
            }
            if(t>7&&t<7.5f){
                float sample=(t-7)*60;
                int n=Mathf.Min(29,(int)sample);
                pose.bodyPosition.y+=Mathf.Lerp(lift[5*n+i],lift[5*(n+1)+i],sample-n);
            }
            solvers[i].SetHumanPose(ref pose);
        }
    }
#if UNITY_EDITOR
    public void SettleBlend(){
        // The lowest toe in a crossfade need not interpolate linearly.
        var soles=new Mesh();var points=new List<Vector3>();
        var corrections=new float[lift.Length];
        for(int i=0;i<5;i++){
            var a=actors[i];
            solvers[i]=new HumanPoseHandler(a.avatar,a.transform);
        }
        var origin=new GameObject("Preview");
        paint=new StoryPaint(materialTemplate,origin.transform);
        cast=new StoryCast(origin.transform,paint);
        current=new[]{cast.paul,cast.maria,cast.luke,cast.lyla,cast.luna};
        pose.muscles=new float[HumanTrait.MuscleCount];other.muscles=new float[HumanTrait.MuscleCount];
        for(int k=0;k<=30;k++){
            Frame(7+k/60f,1f/60,0);
            for(int i=0;i<5;i++){
                var a=actors[i];var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.BakeMesh(soles);soles.GetVertices(points);
                var m=Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                float low=100;foreach(var p in points)low=Mathf.Min(low,m.MultiplyPoint3x4(p).y);
                corrections[k*5+i]=(.001f-low)/a.humanScale;
            }
        }
        lift=corrections;Release();DestroyImmediate(origin);DestroyImmediate(soles);
    }
#endif
    public void Release(){
        foreach(var s in solvers)s?.Dispose();
    }
    void OnDestroy(){Release();}
    string folder,mode;
    GUIStyle label;
    void OnGUI(){
        if(label==null)label=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(Screen.height*.022f),fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
        void Tag(float x,float y,string s){
            var r=new Rect(Screen.width*x,Screen.height*y,Screen.width*.121f,Screen.height*.047f);
            GUI.color=new Color(.08f,.14f,.2f,.91f); GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;GUI.Label(r,s,label);
        }
        Tag(.034f,.19f,"STORY");
        if(!control)Tag(.034f,.693f,"TRIPO");
        Tag(.845f,.19f,"Idle");
        if(!control)Tag(.845f,.693f,time<7?"Idle":"Walk");
    }
    static float Turn(float t)=>Mathf.SmoothStep(0,40,(t-2)/3)-Mathf.SmoothStep(0,40,(t-5)/2)+Mathf.SmoothStep(0,90,(t-10)/4)-Mathf.SmoothStep(0,90,(t-16)/3);
    IEnumerator Start(){
        folder=Environment.GetEnvironmentVariable("SD_FAMILY_DIR");
        mode=Environment.GetEnvironmentVariable("SD_FAMILY_MODE")??"interactive";
        Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        Setup(mode=="five");
        Debug.Log($"REVIEW {mode} {Screen.width}x{Screen.height} {Application.unityVersion} {SystemInfo.graphicsDeviceName} {SystemInfo.processorType} {QualitySettings.renderPipeline} {SystemInfo.graphicsDeviceType} {Application.buildGUID}");
        var eof=new WaitForEndOfFrame();
        for(int n=0;n<90;n++){Frame(0,1f/60,0); yield return eof;}
        if(mode=="ten"||mode=="five"){
            var ticks=new List<double>(65000);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            double before=0;
            while(before<5){Frame((float)before,Time.deltaTime,0);yield return eof;before=timer.Elapsed.TotalSeconds;}
            double zero=before;
            while(before-zero<60){
                float t=(float)((before-zero)%20);
                Frame(t,Time.deltaTime,Turn(t));yield return eof;
                var now=timer.Elapsed.TotalSeconds;ticks.Add(1000*(now-before));before=now;
            }
            using(var writer=new StreamWriter(Path.Combine(folder,"intervals.csv")))foreach(double dt in ticks)writer.WriteLine(dt.ToString("F5",CultureInfo.InvariantCulture));
        }else if(mode=="film"||mode=="views"){
            bool movie=mode=="film";
            var marks=new[]{"front","three-quarter","side","back","right","stride","stride-side","turn","planted","blend"};
            var angles=new[]{0,45,90,180,-90,0,90,38,0,0};
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var mesh=new Mesh();var points=new List<Vector3>();
            using(var check=new StreamWriter(Path.Combine(folder,"soles.csv"))){
                check.WriteLine("frame,actor,sole_mm,headY,leftWristY,rightWristY,leftAnkleY,rightAnkleY,leftKneeZ,rightKneeZ");
                for(int k=0;k<(movie?1200:marks.Length);k++){
                    float t=movie?k/60f:k<5?2:k==9?7.22f:8+(k-5)*.17f;
                    Frame(t,1f/60,movie?Turn(t):angles[k]);
                    if(!movie||k%6==0){
                        for(int i=0;i<actors.Length;i++){
                            var a=actors[i];var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();
                            skin.BakeMesh(mesh);mesh.GetVertices(points);var mat=Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                            float low=float.PositiveInfinity;foreach(var v in points)low=Mathf.Min(low,mat.MultiplyPoint3x4(v).y);
                            Vector3 Joint(Bone b)=>a.transform.InverseTransformPoint(a.GetBoneTransform(b).position);
                            check.WriteLine(FormattableString.Invariant($"{k},{i},{low*1000:F2},{Joint(Bone.Head).y:F4},{Joint(Bone.LeftHand).y:F4},{Joint(Bone.RightHand).y:F4},{Joint(Bone.LeftFoot).y:F4},{Joint(Bone.RightFoot).y:F4},{Joint(Bone.LeftLowerLeg).z:F4},{Joint(Bone.RightLowerLeg).z:F4}"));
                        }
                    }
                    yield return eof;
                    tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                    File.WriteAllBytes(Path.Combine(folder,(movie?k.ToString("D6"):marks[k])+".jpg"),tex.EncodeToJPG(movie?94:98));
                }
            }
        }else{
            while(true){float t=Time.time%20;Frame(t,Time.deltaTime,Turn(t));yield return eof;}
        }
        Debug.Log("REVIEW COMPLETE "+mode);Application.Quit(0);
    }
}
