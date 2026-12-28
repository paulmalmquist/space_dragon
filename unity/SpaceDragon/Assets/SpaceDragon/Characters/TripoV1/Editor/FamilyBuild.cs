using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using System.IO;
using System.Reflection;
using Object = UnityEngine.Object;
public static partial class FamilyBuild {
    const string Root = "Assets/SpaceDragon/Characters/TripoV1/";
    static string[] Names = {"paul","maria","luke","lyla","luna"};
    static string Out => Environment.GetEnvironmentVariable("REVIEW_DIR");
    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Root+path) ?? throw new FileNotFoundException(path);
    static Texture2D Read(string path){
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        if(!tex.LoadImage(File.ReadAllBytes(Root+path)))throw new Exception(path);
        return tex;
    }
    public static void Inspect(){
        foreach(string n in Names){
            var imp=(ModelImporter)AssetImporter.GetAtPath(Root+n+".fbx");
            imp.animationType=ModelImporterAnimationType.Human;
            imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            imp.materialImportMode=ModelImporterMaterialImportMode.None;
            imp.isReadable=true;
            imp.SaveAndReimport();
            var model=Load<GameObject>(n+".fbx");
            var a=model.GetComponent<Animator>();
            Debug.Log($"AVATAR {n} {a?.avatar?.isValid} {a?.avatar?.isHuman} human={imp.humanDescription.human.Length} t={model.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(r=>r.sharedMesh.triangles.Length/3)} b={model.GetComponentInChildren<SkinnedMeshRenderer>().bounds}");
            if(n=="paul") foreach(var h in imp.humanDescription.human)Debug.Log("MAP "+h.humanName+" "+h.boneName);
            var path="textures/"+n;
            var src=Read(path+"_basecolor.jpg"); var rm=Read(path+"_rm.jpg");
            var pixels=src.GetPixels32(); var data=rm.GetPixels32();
            if(src.width!=rm.width||src.height!=rm.height)throw new Exception("Texture mismatch");
            for(int j=0;j<pixels.Length;++j)pixels[j].a=(byte)(255-data[j].g);
            var packed=new Texture2D(src.width,src.height,TextureFormat.RGBA32,false);
            packed.SetPixels32(pixels);packed.Apply();
            File.WriteAllBytes(Root+n+"_rgba.png",packed.EncodeToPNG());
            Object.DestroyImmediate(src);Object.DestroyImmediate(rm);Object.DestroyImmediate(packed);
            var bump=(TextureImporter)AssetImporter.GetAtPath(Root+path+"_normal.jpg");
            bump.textureType=TextureImporterType.NormalMap;bump.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }
}
