#if PEOPLE
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Positions use only the review store, steering uses ordinary simulation ticks.
        void TakeDrive(float t,float dt)
        {
            bool inside=t<15;
            if(cabin!=inside){cabin=inside;ApplyCabinVisibility();}
            var state=session.State;
            var ahead=Lane(state.routeS+5,1);
            double angle=Math.Atan2(ahead.x-state.x,ahead.z-state.z)-state.yaw;
            controls=new DriveInput{
                throttle=Math.Min(1,Math.Max(.00001,(3.93-state.speed)*1.2)),
                steer=Math.Max(-1,Math.Min(1,Math.Atan2(Math.Sin(angle),Math.Cos(angle))*2.3))
            };
            session.Advance(dt,controls);
            LookAtLot(House4);
            lookInput*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,6,t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,14,t)));
            if(!inside)
            {
                LookAtLot(House3);
                lookInput*=.48f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(16,20,t))
                    *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(21,24,t)));
                if(t>24)
                {
                    LookAtLot(new Vector3(-126.29f,0,-67.92f));
                    lookInput*=.82f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,28,t));
                }
            }
            Render(dt,t==0);
        }

        void TakeWalk(float t,float prior,float dt,bool solo,bool steps)
        {
            float forward=t<1.3f?0:t<15.3f?1:t<17.3f?0:t<24.6f?-1:t<26?0:t<29.2f?1:0;
            float run=t<7?0:t<9.5f?.5f:t<14.5f?1:t<19?0:t<22.8f?1:t<25?.5f:0;
            bool swap=!solo && (t>=7&&prior<7 || t>=18&&prior<18);
            float side=0;
            if(steps)
            {
                forward=t<1?0:t<4?1:t<17.5f?0:t<25?1:t<26.4f?0:t<29?-1:0;
                side=t>=4&&t<10?1:t>=9.25f&&t<17.5f&&pair.Lateral>.1f?-1:0;
                run=t<4?0:t<16?1:t<18?0:t<20?.5f:t<24?1:0;
                swap=(t>=2&&prior<2 || t>=17&&prior<17);
            }
            azimuth=solo ? Mathf.SmoothStep(17,109,Mathf.InverseLerp(2,14,t))
                +Mathf.SmoothStep(0,45,Mathf.InverseLerp(15,20,t))
                -Mathf.SmoothStep(0,105,Mathf.InverseLerp(21,29,t)) :
                67+24*Mathf.Sin(t*.26f)+Mathf.SmoothStep(0,35,Mathf.InverseLerp(10,18,t));
            range=solo?2.72f:3.52f;
            Walk(dt,forward,side,run,swap,solo);
        }

        struct Sample
        {
            public double wall,ms,s,gap;
            public int draws,triangles;
            public bool both,focus,hit;
        }

        bool Visible(SidewalkChild child)
        {
            var feet=driveCamera.WorldToViewportPoint(child.Root.position);
            var head=driveCamera.WorldToViewportPoint(child.Head.position);
            return feet.z>0&&feet.x>.02f&&feet.x<.98f&&feet.y>=0&&head.y<=.98f&&head.y>feet.y;
        }

        IEnumerator Timing()
        {
            var end=new WaitForEndOfFrame();
            var rows=new List<Sample>(18000);
            using var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            using var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            for(int i=0;i<150;i++){TakeWalk(0,0,1f/60,false,false);yield return end;}
            pair.ResetMetrics();
            double start=Time.realtimeSinceStartupAsDouble, previous=start;
            float prior=-1;
            while(previous-start<60)
            {
                float t=(float)(previous-start);
                float dt=Time.unscaledDeltaTime;
                float cycle=t%30;
                TakeWalk(cycle,prior,dt,false,false);
                prior=cycle;
                yield return end;
                double now=Time.realtimeSinceStartupAsDouble;
                rows.Add(new Sample{wall=now-start,ms=(now-previous)*1000,s=pair.Distance,gap=Vector3.Distance(pair.Leader.position,pair.Follower.position),
                    draws=(int)draws.LastValue,triangles=(int)tris.LastValue,both=Visible(boy)&&Visible(girl),
                    focus=Application.isFocused,hit=session.State.bonkSeconds>0});
                previous=now;
            }
            using var file=File.CreateText(Path.Combine(destination,"timing.csv"));
            file.WriteLine("wall,ms,distance,draws,triangles,both,focus,hit,gap");
            foreach(var r in rows)file.WriteLine(FormattableString.Invariant($"{r.wall:F7},{r.ms:F5},{r.s:F4},{r.draws},{r.triangles},{r.both},{r.focus},{r.hit},{r.gap:F5}"));
            Debug.Log($"SIDEWALK timed {rows.Count} frames in {previous-start} s");
        }

        // The center sample is compared with the segment between its two
        // neighbors at a fixed cadence. Record peaks for visual inspection.
        // Rapid flexion can be intentional, so there is no arbitrary pass score.
        sealed class KneeTrace
        {
            readonly Transform hip, knee, ankle;
            readonly string label;
            Vector3 prior, older;
            float angle, peak, change;
            int at, angularAt;

            public KneeTrace(SidewalkChild child, string side)
            {
                hip=child.Bone(side+"thigh");
                knee=child.Bone(side+"shin");
                ankle=child.Bone(side+"foot");
                label=child.Root.name+" "+side;
            }

            public void Read(int frame)
            {
                var point=knee.position;
                float bend=Vector3.Angle(point-hip.position,ankle.position-point);
                if(frame>0 && Mathf.Abs(angle-bend)>change)
                {
                    change=Mathf.Abs(angle-bend);
                    angularAt=frame;
                }
                if(frame>1)
                {
                    float deviation=1000f*Vector3.Distance(prior,(point+older)*.5f);
                    if(deviation>peak){peak=deviation;at=frame-1;}
                }
                older=prior;
                prior=point;
                angle=bend;
            }

            public void Report() =>
                Debug.Log($"SIDEWALK knee {label} peak {peak:F2} mm at {at} delta {change:F2} degrees at {angularAt}");
        }

        IEnumerator RunSequence()
        {
            bool solo=sidewalkMode=="Luke"||sidewalkMode=="Lyla";
            bool drive=sidewalkMode=="Drive", steps=sidewalkMode=="steps";
            if(sidewalkMode.StartsWith("time"))
            {
                yield return Timing();
                Results();
                yield break;
            }
            bool movie=Option("-film")!=null;
            var end=new WaitForEndOfFrame();
            pair.Reset(StartAt,sidewalkMode=="Lyla");
            if(solo)pair.Follower.gameObject.SetActive(false);
            if(drive)
            {
                ChangeMode();
                PlaceVan(27,1,3.93);
                cabin=true;ApplyCabinVisibility();
            }
            for(int i=0;i<45;i++)
            {
                if(drive)Render(0,true);
                else TakeWalk(0,0,1f/30,solo,steps);
                yield return end;
            }
            pair.ResetMetrics();
            using var enc=new Process();
            Stream pipe=null;
            Texture2D tex=null;
            var knees=new List<KneeTrace>();
            if(!drive)
                foreach(var actor in new[]{boy,girl})
                    if(actor.Root.gameObject.activeSelf)
                    {
                        knees.Add(new KneeTrace(actor,"l_"));
                        knees.Add(new KneeTrace(actor,"r_"));
                    }
            var table=new StringBuilder("frame,station,lateral,speed,lyla,visible,slideLuke,slideLyla,bonk,gap\n");
            if(movie)
            {
                enc.StartInfo=new ProcessStartInfo {
                    FileName=Environment.GetEnvironmentVariable("SD_FFMPEG"),
                    WorkingDirectory=destination, UseShellExecute=false, CreateNoWindow=true,
                    WindowStyle=ProcessWindowStyle.Hidden, RedirectStandardInput=true,
                    Arguments=$"-loglevel error -nostdin -n -f rawvideo -pixel_format rgb24 -video_size {Screen.width}x{Screen.height} -framerate 30 -i pipe:0 -an -vf vflip -c:v libx264 -threads 4 -crf 16 -preset veryfast -pix_fmt yuv420p -movflags +faststart {sidewalkMode}.mp4"
                };
                if(!enc.Start())throw new IOException("Encoder unavailable");
                pipe=enc.StandardInput.BaseStream;
                tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            }
            try
            {
                for(int i=0;i<900;i++)
                {
                    if(drive)TakeDrive(i/30f,1f/30);
                    else TakeWalk(i/30f,(i-1)/30f,1f/30,solo,steps);
                    yield return end;
                    foreach(var knee in knees)knee.Read(i);
                    if(movie)
                    {
                        tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
                        var bytes=tex.GetRawTextureData();
                        pipe.Write(bytes,0,bytes.Length);
                    }
                    else if(i%30==15)Still($"frame{i:000}");
                    bool visible=solo?Visible(pair.LeadLyla?girl:boy):Visible(boy)&&Visible(girl);
                    table.AppendLine(FormattableString.Invariant($"{i},{(drive?session.State.routeS:pair.Distance):F5},{pair.Lateral:F4},{(drive?session.State.speed:pair.Speed):F4},{pair.LeadLyla},{visible},{pair.LukeSlideMm:F5},{pair.LylaSlideMm:F5},{session.State.bonkSeconds>0},{Vector3.Distance(pair.Leader.position,pair.Follower.position):F5}"));
                }
            }
            finally {if(tex)Destroy(tex);pipe?.Close();}
            if(movie&&(!enc.WaitForExit(30000)||enc.ExitCode!=0))throw new IOException("Encoder failed");
            foreach(var knee in knees)knee.Report();
            File.WriteAllText(Path.Combine(destination,"trace.csv"),table.ToString());
            Results();
        }

        void Results() => Debug.Log($"SIDEWALK tread mm Luke {pair.LukeSlideMm:F4} Lyla {pair.LylaSlideMm:F4} samples {pair.LukeSamples}/{pair.LylaSamples} curb steps {pair.CurbSteps}");
    }
}
#endif
