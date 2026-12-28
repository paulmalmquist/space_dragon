using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
public static partial class FamilyBuild {
    static object Call(string name, params object[] args){
        var method=typeof(ModelImporter).Assembly.GetTypes().First(t=>t.Name=="AvatarSetupTool")
        .GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length&&m.GetParameters().Select((p,i)=>args[i]==null||p.ParameterType.IsInstanceOfType(args[i])).All(v=>v));
        return method.Invoke(null,args);
    }
    public static void Pose(){
        foreach(var n in Names) {
            var imp=(ModelImporter)AssetImporter.GetAtPath(Root+n+".fbx");
            var go=Object.Instantiate(Load<GameObject>(n+".fbx"));
            var anim=go.GetComponent<Animator>();
            var so=new SerializedObject(imp);
            Call("TransferDescriptionToPose",so,go.transform);
            var map=Call("GetModelBones",go.transform,true,null);
            var bones=(Array)Call("GetHumanBones",imp.humanDescription.human.ToDictionary(h=>h.humanName,h=>h.boneName),map);
            var before=Call("GetPoseError",bones);
            Call("MakePoseValid",bones);
            Debug.Log($"REVIEW {n} Enforce T-Pose {before} -> {Call("GetPoseError",bones)} valid={Call("IsPoseValid",bones)} mapped={imp.humanDescription.human.Length} missing={string.Join(",",Enumerable.Range(0,HumanTrait.BoneCount).Where(i=>HumanTrait.RequiredBone(i)&&anim.GetBoneTransform((HumanBodyBones)i)==null))}");
            if((float)before>0f){
                var desc=imp.humanDescription;
                var byName=go.GetComponentsInChildren<Transform>().ToDictionary(t=>t.name,t=>t);
                desc.skeleton=desc.skeleton.Select(s=>{if(byName.TryGetValue(s.name,out var t))s.rotation=t.localRotation;return s;}).ToArray();
                imp.humanDescription=desc; imp.SaveAndReimport();
            }
            Object.DestroyImmediate(go);
        }

    }
}
