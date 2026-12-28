using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System;
using System.Linq;
using System.IO;
using Object=UnityEngine.Object;
public static partial class FamilyBuild {
    static Material Lit(string key,Color color){
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=key};
        m.SetColor("_BaseColor",color);
        m.SetFloat("_Smoothness",.18f);
        AssetDatabase.CreateAsset(m,Root+key+".mat");
        return m;
    }
    public static void Stage(){
        Pose();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var show=new GameObject("SD-176  |  Family motion study").AddComponent<FamilyReview>();
        show.reference=new GameObject("StoryCast").transform;
        var seed=GameObject.CreatePrimitive(PrimitiveType.Cube);
        seed.name="Story shader template";seed.SetActive(false);show.materialTemplate=seed.transform;
        var key=Lit("Reference",Color.white);key.EnableKeyword("_NORMALMAP");key.EnableKeyword("_METALLICSPECGLOSSMAP");
        seed.GetComponent<Renderer>().sharedMaterial=key;
        var sun=new GameObject("TownDrive.Daylight.Sun").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.LookRotation(new Vector3(-.55f,-.85f,-.38f));
        sun.color=new Color(1,.97f,.92f);sun.intensity=1.6f;sun.shadows=LightShadows.Soft;
        RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.48f,.585f,.72f);
        RenderSettings.ambientEquatorColor=new Color(.365f,.398f,.422f);
        RenderSettings.ambientGroundColor=new Color(.235f,.212f,.17f);
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture=AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/SpaceDragon/Imported/daylight.hdr");
        RenderSettings.reflectionIntensity=.6f;
        void Block(string label,Vector3 pos,Vector3 scale,float tone){
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name=label;box.transform.position=pos;box.transform.localScale=scale;
            box.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            box.GetComponent<Renderer>().sharedMaterial=Lit(label,new Color(tone,tone*1.015f,tone*1.035f));
        }
        Block("Floor",new Vector3(0,-.08f,0),new Vector3(20,.16f,15),.58f);
        Block("Riser",new Vector3(0,FamilyReview.Step- .045f,-3.2f),new Vector3(20,.09f,3.4f),.58f);
        Block("Lower wall",new Vector3(0,.97f,-1.65f),new Vector3(20,2,.10f),.54f);
        Block("Upper wall",new Vector3(0,4.0f,-4.35f),new Vector3(20,4,.10f),.54f);
        var cam=new GameObject("Review camera").AddComponent<Camera>();show.view=cam;
        cam.orthographic=true;cam.orthographicSize=2.18f;cam.nearClipPlane=.1f;cam.farClipPlane=30;
        cam.transform.rotation=Quaternion.Euler(2.4f,180,0);
        cam.transform.position=new Vector3(0,1.93f,-1.35f)-cam.transform.forward*11;
        cam.tag="MainCamera";
        for(int i=0;i<5;i++){
            string n=Names[i];
            var actor=Object.Instantiate(Load<GameObject>(n+".fbx"));actor.name="Tripo."+n;
            var anim=actor.GetComponent<Animator>();
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+n+".fbx");
            Call("TransferDescriptionToPose",new SerializedObject(importer),actor.transform);
            if(!anim.avatar.isValid||!anim.avatar.isHuman)throw new Exception(n);
            var mat=Lit(n,Color.white);
            mat.SetTexture("_BaseMap",Load<Texture2D>(n+"_rgba.png"));
            mat.SetTexture("_BumpMap",Load<Texture2D>("textures/"+n+"_normal.jpg"));
            mat.SetFloat("_SmoothnessTextureChannel",1);mat.SetFloat("_Smoothness",1);mat.SetFloat("_Metallic",0);
            mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            foreach(var s in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){s.sharedMaterial=mat;s.updateWhenOffscreen=true;}
            anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            show.actors[i]=anim;
            var sex=i==0||i==2?"m":"f";
            show.idle[i]=FamilyMotion.Bake(anim,sex+".idle");
            show.walk[i]=FamilyMotion.Bake(anim,sex+".walk");
            actor.transform.position=FamilyReview.Seat(i,false);
            Debug.Log("REVIEW baked "+n+" scale="+anim.humanScale+" max="+show.idle[i].values.Max()+" low="+show.idle[i].values.Min());
        }
        show.SettleBlend();
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Root+"Review.unity"))throw new Exception("Save");
        Debug.Log("REVIEW staged");
    }
    public static void Preview(){
        EditorSceneManager.OpenScene(Root+"Review.unity");
        var show=Object.FindFirstObjectByType<FamilyReview>();
        show.Setup(false);
        var tex=new Texture2D(1366,768,TextureFormat.RGB24,false);
        var rt=new RenderTexture(1366,768,24);
        show.view.targetTexture=rt;
        foreach(int k in new[]{0,1,2,3,4}){
            for(int frame=0;frame<25;frame++)show.Frame(k==0?1:9+k*.16f,.016f,k==2?90:k==3?180:k==4?45:0);
            show.view.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1366,768),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(Out,"test"+k+".jpg"),tex.EncodeToJPG(96));
        }
        RenderTexture.active=null;show.view.targetTexture=null;rt.Release();show.Release();
        Debug.Log("REVIEW previewed");
    }
    public static void CheckView(){ Stage(); Preview(); }
    public static void Build(){
        var receipt=BuildPipeline.BuildPlayer(new[]{Root+"Review.unity"},"Builds/FamilyReview/FamilyReview.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development);
        if(receipt.summary.result!=BuildResult.Succeeded)throw new Exception(receipt.summary.result.ToString());
        string target="Builds/FamilyReview/FamilyReview_Data/StreamingAssets/Story";
        Directory.CreateDirectory(target);
        foreach(string f in Directory.GetFiles("StoryData")){
            var name=Path.GetFileName(f);
            if(name=="motion.sda"||name.EndsWith(".sdm")||name.Contains("_body")||name.Contains("_head"))
                File.Copy(f,Path.Combine(target,name),true);
        }
        Debug.Log("REVIEW build "+receipt.summary.guid);
    }
}
