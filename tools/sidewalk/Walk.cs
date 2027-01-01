#if PEOPLE
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpaceDragon.Family;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        SidewalkChild boy, girl;
        SidewalkPair pair;
        Vector3 focus;
        bool tracking,driving,halted;
        float azimuth=28,range=3.65f;
        readonly Transform[] patches=new Transform[4];
        readonly Vector3[] sole=new Vector3[54];
        Material shade;
        Mesh shadowShape;

        readonly Vector3[] streetFurniture=new Vector3[2];
        void People()
        {
            for(int i=0;i<2;i++)
            {
                var road=session.Simulation.Route;
                var marker=road.PointAtDistance(i==0?58:68);
                float width=(float)DriveRoute.RoadHalfWidth(road.Data.sections[marker.sectionIndex])+1.36f;
                streetFurniture[i]=new Vector3((float)marker.x,0,(float)marker.z)
                    -new Vector3((float)Math.Cos(marker.yaw),0,-(float)Math.Sin(marker.yaw))*width;
            }
            boy=new SidewalkChild(transform,true);
            girl=new SidewalkChild(transform,false);
            pair=new SidewalkPair(boy,girl,SidewalkStreet.Ground,1,SidewalkStreet.Length-1,StartAt);
            shade=new Material(Resources.Load<Shader>("TownDriveLightPass"));
            shadowShape=new Mesh {
                name="Shoe contact",
                vertices=new[]{new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1),new Vector3(-1,0,-1)},
                colors32=Array.ConvertAll(new byte[]{149,149,149,149},v=>new Color32(0,0,0,v)),
                uv=new[]{new Vector2(-1,1),Vector2.one,new Vector2(1,-1),new Vector2(-1,-1)},
                triangles=new[]{0,1,2,0,2,3}
            };
            shadowShape.RecalculateNormals();
            for(int k=0;k<4;k++)
            {
                var go=new GameObject("Shoe contact");
                patches[k]=go.transform;
                patches[k].SetParent(transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=shadowShape;
                var r=go.AddComponent<MeshRenderer>();
                r.sharedMaterial=shade;
                r.shadowCastingMode=ShadowCastingMode.Off;
            }
            cabin=false; ApplyCabinVisibility();
            PlaceVan(22);
            Render(0,true);
            ViewBudget();
            Debug.Log($"SIDEWALK pair at {pair.Leader.position} walk={SidewalkStreet.Length}");
        }

        void ViewBudget()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(!pipeline)return;
            pipeline.shadowDistance=driving?53:23;
            pipeline.shadowCascadeCount=driving?2:1;
            QualitySettings.lodBias=driving?1.25f:1.0f;
            pipeline.msaaSampleCount=driving?2:1;
            var extra=driveCamera.GetUniversalAdditionalCameraData();
            extra.antialiasing=driving?AntialiasingMode.None:AntialiasingMode.FastApproximateAntialiasing;
            driveCamera.farClipPlane=driving?205:86;
            RenderSettings.fogStartDistance=driving?70:35;
            RenderSettings.fogEndDistance=driveCamera.farClipPlane-3;
            Debug.Log($"SIDEWALK camera driving={driving} scale={pipeline.renderScale} msaa={pipeline.msaaSampleCount} shadows={pipeline.shadowDistance} far={driveCamera.farClipPlane}");
        }

        void Contacts()
        {
            for(int i=0;i<4;i++)
            {
                var child=i<2?boy:girl;
                var patch=patches[i];
                if(!child.Root.gameObject.activeSelf) {patch.gameObject.SetActive(false);continue;}
                child.FillTread(i%2==0,sole);
                Vector3 center=Vector3.zero;
                float low=float.MaxValue;
                foreach(var v in sole){center+=v;low=Mathf.Min(low,v.y);}
                center/=sole.Length;
                float y=SidewalkStreet.Level(center,pair.Distance);
                float strength=1-Mathf.Clamp01((low-y)/.15f);
                patch.gameObject.SetActive(strength>.05f);
                center.y=y+.003f;
                patch.SetPositionAndRotation(center,child.Root.rotation);
                patch.localScale=new Vector3(.113f,1,.18f)*Mathf.Sqrt(strength);
            }
        }

        void Walk(float dt,float w,float d,float run,bool swap,bool solo=false)
        {
            // Leave the local pedestrian on the original patrol. Fall into
            // single file to pass on the outside. Explicit side input wins.
            float pass=Mathf.Min(Mathf.InverseLerp(7.2f,11.9f,pair.Distance),
                Mathf.InverseLerp(26.1f,22.3f,pair.Distance));
            if(Mathf.Abs(d)>.02f||pair.Lateral>1.02f)pass=0;
            pair.SingleFile=Mathf.MoveTowards(pair.SingleFile,pass,dt*2);
            if(Mathf.Abs(w)>.1f && pass>0)
                d=Mathf.Clamp((.815f-pair.Lateral)*1.46f,-.55f,.55f)*pass;
            pair.Tick(dt,w,d,run,swap);
            Contacts();
            // The van stays parked with the parking brake. The town's traffic and
            // other walkers still use the ordinary fixed-step clock.
            session.Advance(dt,new DriveInput{handbrake=true});
            RenderPopulation();
            Vector3 target=solo ? pair.Leader.position : Vector3.Lerp(pair.Leader.position,pair.Follower.position,.47f);
            target.y=target.y*.4f+.626f;
            focus=tracking?Vector3.Lerp(focus,target,1-Mathf.Exp(-dt*11)):target;
            tracking=true;
            var f=(SidewalkStreet.Spine(pair.Distance+2.4f)-SidewalkStreet.Spine(pair.Distance-2.4f)).normalized;
            var delta=Quaternion.AngleAxis(azimuth,Vector3.up)*f;
            float spread=solo ? 0 : Mathf.Max(0,Vector3.Distance(pair.Leader.position,pair.Follower.position)-1.12f);
            var eye=focus+delta*(range+spread*.74f)+Vector3.up*(range*.115f);
            // Clear the hydrant and mailbox on their existing curb line.
            // Raise the camera before it reaches them, keeping both heads in shot.
            float lift=0;
            foreach(var post in streetFurniture)
            {
                var a=eye-focus; a.y=0;
                var h=post-focus; h.y=0;
                float u=Mathf.Clamp01(Vector3.Dot(h,a)/Mathf.Max(.01f,a.sqrMagnitude));
                float radial=(h-a*u).magnitude;
                lift=Mathf.Max(lift,Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.85f,1.13f,radial)));
            }
            // Keep the shoe-to-lens line above the mailbox flag, including
            // the return pass from the lower end of the driveway.
            eye-=delta*(.28f*lift);
            eye.y+=lift*Mathf.Clamp(range*.532f,1.31f,3.15f);
            Eye(eye,focus,36,dt);
        }

        void ChangeMode()
        {
            driving=!driving;
            tracking=false;
            cabin=driving;
            ApplyCabinVisibility();
            controls=default;
            lookInput=0;
            ViewBudget();
            if(driving)PlaceVan(30);
            else PlaceVan(22);
            Render(0,true);
            Debug.Log("SIDEWALK driving="+driving);
        }

        void PlayerFrame(Keyboard k,float dt)
        {
            if(k==null)return;
            if(k.escapeKey.wasPressedThisFrame){Application.Quit(0);return;}
            if(k.pKey.wasPressedThisFrame || (session.Paused && k.enterKey.wasPressedThisFrame))
            {
                halted=!(halted||session.Paused);session.SetPaused(halted);
                Debug.Log("SIDEWALK paused="+halted);
            }
            if(halted||session.Paused)return;
            if(k.fKey.wasPressedThisFrame)ChangeMode();
            float w=(Down(k.wKey,k.upArrowKey)?1:0)-(Down(k.sKey,k.downArrowKey)?1:0);
            float d=(Down(k.dKey,k.rightArrowKey)?1:0)-(Down(k.aKey,k.leftArrowKey)?1:0);
            float q=(k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0);
            if(k.rKey.wasPressedThisFrame)
            {
                pair.Reset(StartAt,pair.LeadLyla);tracking=false;azimuth=28;
                if(driving){session.Reset();PlaceVan(30);Render(0,true);}
                Debug.Log("SIDEWALK reset");
            }
            if(driving)
            {
                if(k.cKey.wasPressedThisFrame)CycleCamera();
                lookInput=q;
                controls=new DriveInput{throttle=Mathf.Max(0,w),brake=Mathf.Max(0,-w),steer=d,handbrake=k.spaceKey.isPressed};
                session.Advance(dt,controls);
                Render(dt);
                return;
            }
            azimuth+=q*dt*72;
            if(k.cKey.wasPressedThisFrame)azimuth+=90;
            range=Mathf.Clamp(range-(Mouse.current?.scroll.ReadValue().y??0)*.002f,2.5f,6);
            bool swap=k.tabKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            Walk(dt,w,d,k.shiftKey.isPressed?1:k.ctrlKey.isPressed?.5f:0,swap);
            if(swap)Debug.Log("SIDEWALK leader "+(pair.LeadLyla?"Lyla":"Luke"));
        }

        IEnumerator Play()
        {
            var end = new WaitForEndOfFrame();
            while(true)
            {
                PlayerFrame(Keyboard.current,Time.unscaledDeltaTime);
                yield return end;
            }
        }

        IEnumerator Portraits()
        {
            var end=new WaitForEndOfFrame();
            for(int person=0;person<2;person++)
            {
                var member=person==0?FamilyMember.Luke:FamilyMember.Lyla;
                using var old=new FamilyCivilian(member,transform);
                var study=person==0?boy:girl;
                var at=SidewalkStreet.Ground(13,0);
                var dir=SidewalkStreet.Along(13);
                pair.Reset(13,person!=0);
                for(int k=0;k<45;k++)pair.Tick(1f/30,0,0,0,false);
                pair.Follower.gameObject.SetActive(false);
                at=study.Root.position;
                old.Root.SetPositionAndRotation(at,study.Root.rotation);
                old.PoseTimed(person==0?"m.idle":"f.idle",1.45f,1);
                old.Idle(1.45f);
                for(int j=0;j<2;j++)
                {
                    old.Root.gameObject.SetActive(j==0);
                    study.Root.gameObject.SetActive(j==1);
                    var center=j==0?(old.Bone("LEye").position+old.Bone("REye").position)*.5f:
                        (study.Bone("l_eye").position+study.Bone("r_eye").position)*.5f;
                    foreach(int angle in new[]{0,38,90})
                    {
                        var eye=center+Quaternion.AngleAxis(angle,Vector3.up)*dir*1.5f;
                        for(int k=0;k<5;k++){Eye(eye,center,19,0);yield return end;}
                        Still(member.Name+(j==0?"-SKYLINE-":"-SIDEWALK-")+angle);
                    }
                }
                pair.Follower.gameObject.SetActive(true);
            }
        }
    }
}
#endif
