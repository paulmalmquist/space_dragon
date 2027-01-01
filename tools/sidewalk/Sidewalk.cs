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
                SidewalkStreet.Apply();
            }
            var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Debug.Log($"SIDEWALK {Application.unityVersion} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} {QualitySettings.names[QualitySettings.GetQualityLevel()]} scale={pipeline?.renderScale} msaa={pipeline?.msaaSampleCount} shadows={pipeline?.shadowDistance}");
#if PEOPLE
            if(sidewalkMode=="views") {yield return Matched();Application.Quit(0);yield break;}
            boy = new SidewalkChild(transform,true);
            girl = new SidewalkChild(transform,false);
            pair = new SidewalkPair(boy,girl,SidewalkStreet.Ground,1,SidewalkStreet.Length-1,StartAt);
            yield return Study();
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
#if PEOPLE
        SidewalkChild boy, girl;
        SidewalkPair pair;

        IEnumerator Study()
        {
            var end=new WaitForEndOfFrame();
            for(int i=0;i<300;i++)
            {
                pair.Tick(1f/30,i<40 ? 0 : 1,0,i>150?1:0,false);
                var c=i<20?boy:girl;
                var f=SidewalkStreet.Along(pair.Distance);
                var r=Vector3.Cross(Vector3.up,f);
                var p=(pair.Leader.position+pair.Follower.position)*.5f;
                p.y=.73f;
                var at=c.Head.position;
                if(i<40)Eye(at+f*1.5f+Vector3.up*.035f,at,30,0);
                else Eye(p+f*(i>120 ? .75f : 3.3f)+r*(i>120 ? 3.4f : 1.2f)+Vector3.up*.42f,p,37,1f/30);
                yield return end;
                if(i==19||i==39||i==58||i==101||i==135||i==178||i==200||i==255||i==299)Still("shot"+i);
            }
            Debug.Log($"SIDEWALK tread {pair.LukeSlideMm} {pair.LylaSlideMm}, samples {pair.LukeSamples}, {pair.LylaSamples}");
        }
#endif
    }
}
