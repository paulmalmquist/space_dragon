using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        string sidewalkMode, destination;
        const float StartAt = 6;
        static string Option(string flag)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,flag);
            return i<0 ? null : i+1<args.Length ? args[i+1] : "";
        }

        bool BeginSidewalk()
        {
            sidewalkMode = Option("-sidewalk");
            if (sidewalkMode==null) return false;
            SidewalkStreet.Active = true;
            SidewalkStreet.Original = Option("-before")!=null;
            destination=Option("-evidence");
            if(destination!=null) Directory.CreateDirectory(destination);
            Application.logMessageReceived += FailSidewalk;
            enabled=false;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Application.runInBackground=destination!=null;
            if (destination!=null && !sidewalkMode.StartsWith("time")) Time.captureFramerate=30;
            StartCoroutine(SidewalkRun());
            return true;
        }

        void FailSidewalk(string text,string trace,LogType kind)
        {
            if(kind==LogType.Exception || kind==LogType.Assert) Application.Quit(4);
        }

        void EndSidewalk()
        {
            if (sidewalkMode==null) return;
            Application.logMessageReceived -= FailSidewalk;
#if PEOPLE
            if(shade)Destroy(shade);
            if(shadowShape)Destroy(shadowShape);
            boy?.Dispose();
            girl?.Dispose();
#endif
#if FRONTAGES
            neighborhood?.Dispose();
#endif
            SidewalkStreet.Active=false;
        }
#if FRONTAGES
        SidewalkTown neighborhood;
#endif
        IEnumerator SidewalkRun()
        {
            yield return null;
            if(!ready || session.Afternoon!=null || storyStore!=null || session.Simulation.Route.Data.id!="town-drive-v1")
                throw new InvalidOperationException("Use the standalone short drive");
            QuickDrive();
            cabin=true;
            ApplyCabinVisibility();
            if(!SidewalkStreet.Original)
            {
#if FRONTAGES
                neighborhood=new SidewalkTown();
                neighborhood.Apply();
#endif
                InstallPalmettoAtmosphere();
                SidewalkStreet.Apply();
                if(palmettoSky && RenderSettings.sun)
                    palmettoSky.SetVector("_TowardSun",-RenderSettings.sun.transform.forward);
                var wear=Resources.Load<Shader>("PalmettoPavement");
                var mesh=SidewalkStreet.WheelPaths();
                if(wear && wear.isSupported && mesh && surfaces!=null)
                {
                    var mat=new Material(wear);
                    mat.SetTexture("_Aggregate",surfaces.StreetAggregate);
                    mapAssets.Add(mesh);mapAssets.Add(mat);
                    var overlay=new GameObject("SIDEWALK road");
                    overlay.transform.SetParent(transform,true);
                    overlay.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var r=overlay.AddComponent<MeshRenderer>();
                    r.sharedMaterial=mat;
                    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                yield return CaptureStreetLight();
            }
            var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Debug.Log($"SIDEWALK {Application.unityVersion} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} {QualitySettings.names[QualitySettings.GetQualityLevel()]} scale={pipeline?.renderScale} msaa={pipeline?.msaaSampleCount} shadows={pipeline?.shadowDistance}");
#if PEOPLE
            if(sidewalkMode=="views") {yield return Matched();Application.Quit(0);yield break;}
            People();
            if(sidewalkMode=="play")yield return Play();
            else if(sidewalkMode=="input")yield return Exercise();
            else if(sidewalkMode=="portraits")yield return Portraits();
            else yield return RunSequence();
#endif
            Debug.Log("SIDEWALK complete");
            Application.Quit(0);
        }

        void Eye(Vector3 eye, Vector3 at, float fov, float dt)
        {
            driveCamera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye));
            driveCamera.fieldOfView=fov;
            streetscape?.Tick(eye);
            planting?.Tick(eye,false,dt);
        }

        void Still(string name)
        {
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
            File.WriteAllBytes(Path.Combine(destination,name+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
