#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace SpaceDragon.Dogfight
{
    [DefaultExecutionOrder(-31800)]
    public sealed class WatchcrewFlight : MonoBehaviour
    {
        DogfightEncounter game;
        Keyboard keyboard;
        Mouse mouse;
        Gamepad pad;
        string folder, mode;
        bool timed, film, inspect, active, noCrew, fixedRoute;
        int frame, length, applied=-200, tape, resets;
        double start, prior;
        Buttons key, previous;
        readonly HashSet<int> stills=new HashSet<int>();
        readonly List<Sample> samples=new List<Sample>(5200);
        readonly List<string> details=new List<string>(2200);
        readonly float[] pcm=new float[1600];
        readonly byte[] pcmBytes=new byte[6400];
        Texture2D screen;
        FileStream mix;
        string view="";
        static readonly Vector3 deck=new Vector3(0,-128,0);

        [Flags] enum Buttons
        {
            None=0,G=1,E=2,W=4,A=8,S=16,D=32,Left=64,Right=128,Up=256,Down=512,
            Space=1024,Escape=2048,Overview=4096,Hull=8192,Engine=16384,Weapon=32768,
            Power=65536,Drive=131072,Shield=262144,Seat=524288
        }
        static readonly Key[] bindings={
            Key.G,Key.E,Key.W,Key.A,Key.S,Key.D,Key.LeftArrow,Key.RightArrow,
            Key.UpArrow,Key.DownArrow,Key.Space,Key.Escape,Key.Digit0,Key.Digit1,
            Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.V
        };

        [Serializable] sealed class Session
        {
            public string mode, version, scene, platform, gpu, graphics, quality, pipeline, clock;
            public int width,height,warmup,cap;
            public bool noCrew, staticInspection, reducedMotion, fixedRoute;
            public float renderScale;
        }
        struct Sample
        {
            public int frame,tape,mask,run,station,nearby,ring,crew;
            public bool cockpit,cabin,paused,dead,comeback,won,focus;
            public double wall,ms;
            public float yaw,pitch,fov,hull;
            public Vector3 pos,eye;
            public Quaternion rot;
            public string shot;
            public string Row()=>FormattableString.Invariant(
                $"{frame},{tape},{wall:F6},{ms:F5},{mask},{run},{cockpit},{cabin},{station},{nearby},{ring},{crew},{paused},{dead},{comeback},{won},{focus},{hull:F3},{pos.x:R},{pos.y:R},{pos.z:R},{yaw:F4},{pitch:F4},{eye.x:R},{eye.y:R},{eye.z:R},{rot.x:R},{rot.y:R},{rot.z:R},{rot.w:R},{fov:F4},{shot}");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]

        public static void Load(){
            string path=Environment.GetEnvironmentVariable("SD_PHASE0_OUTPUT");
            if(string.IsNullOrEmpty(path))return;
            var h=new GameObject("Evenfall capture").AddComponent<WatchcrewFlight>();
            DontDestroyOnLoad(h.gameObject);h.mode="film";h.folder=path;h.film=true;h.length=Probe?2200:5400;
            Application.runInBackground=true;Time.captureFramerate=60;
            Application.logMessageReceived += (s,st,t)=>{if(t==LogType.Exception)Application.Quit(5);};
            OfflineFilm.StartProbeMix();
            if(SceneManager.GetActiveScene().name!="Dogfight")SceneManager.LoadSceneAsync("Dogfight",LoadSceneMode.Single);
        }
        void SessionInfo()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline;
            object scale=pipeline?.GetType().GetProperty("renderScale")?.GetValue(pipeline);
            var report=new Session{
                mode=mode,version=Application.unityVersion,scene=game.gameObject.scene.name,
                platform=SystemInfo.deviceModel,gpu=SystemInfo.graphicsDeviceName,graphics=SystemInfo.graphicsDeviceType.ToString(),
                quality=QualitySettings.names[QualitySettings.GetQualityLevel()],
                width=Screen.width,height=Screen.height,noCrew=noCrew,staticInspection=inspect,
                pipeline=pipeline!=null?pipeline.name:"built-in",renderScale=scale is float v?v:-1,
                fixedRoute=fixedRoute,
                clock=fixedRoute?"fixed 60 Hz simulation, real elapsed timing":timed?"real time, end of rendered frame":"fixed 60 Hz, capture",
                cap=Application.targetFrameRate,warmup=timed?90:0,reducedMotion=mode=="calm"
            };
            File.WriteAllText(Path.Combine(folder,"session.json"),JsonUtility.ToJson(report,true));
        }

        IEnumerator Start()
        {
            var end=new WaitForEndOfFrame();
            for(int j=0;j<600;j++){yield return end;game=UnityEngine.Object.FindAnyObjectByType<DogfightEncounter>();if(game!=null && game.Flight!=null)break;}
            if(game==null||game.Flight==null){Debug.LogError("[WATCHCREW] Missing encounter"); Application.Quit(2);yield break;}
            InputSystem.RegisterLayout(@"{""name"":""WatchcrewMouse"",""extend"":""Mouse"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""WatchcrewKeys"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""WatchcrewPad"",""extend"":""Gamepad"",""runInBackground"":""enabled""}");
            keyboard=(Keyboard)InputSystem.AddDevice("WatchcrewKeys");
            mouse=(Mouse)InputSystem.AddDevice("WatchcrewMouse");
            pad=(Gamepad)InputSystem.AddDevice("WatchcrewPad");
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=timed?60:-1;
            if(!timed)
            {
                screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                humPipe=OpenHumPipe(Environment.GetEnvironmentVariable("REEL_PIPE"),0x40000000,0,IntPtr.Zero,3,0,IntPtr.Zero);
                if(humPipe==new IntPtr(-1))throw new IOException("Movie pipe setup failed");
                log=File.CreateText(Path.Combine(folder,"controls.csv"));
                log.WriteLine("frame,keys,station,cursor,complete,held,placed,rings,aligned,cooldown,disruption,spool,wake,folds,regroup,px,py,pz,gain,x,z,yaw,pitch,hull,engine,weapon,front,right,back");
                if(film)mix=File.Open(Path.Combine(folder,"mix.f32le"),FileMode.CreateNew,FileAccess.Write);
            }
            if(!timed||fixedRoute)
            {
                typeof(DogfightEncounter).GetField("filmBoarding",BindingFlags.NonPublic|BindingFlags.Instance)?.SetValue(game,true);
            }
            for(int n=0;n<8;n++)yield return end;
            game.SetSoundEnabled("true");
            game.RestartEncounter();
            game.SetReducedMotion("false");
            if(inspect)game.GetComponent<DogfightHud>().enabled=false;
            SessionInfo();
            InputSystem.onAfterUpdate+=AfterInput;
            active=true;frame=timed?-90:0;
            Debug.Log($"[WATCHCREW] READY {mode} {Screen.width}x{Screen.height} timed={timed} noCrew={noCrew}");
            start=prior=Time.realtimeSinceStartupAsDouble;
            while(true)
            {
                yield return null;
                yield return end;
                double now=Time.realtimeSinceStartupAsDouble;
                if(frame<0){start=prior=now;frame++;continue;}
                SampleFrame(now);
                if(!timed)Capture();
                previous=key;
                frame++;
                if(fixedRoute?frame>=3600:timed?now-start>=60:frame>=length)break;
            }
            active=false;
            mix?.Dispose();mix=null; CloseHumPipe(humPipe);log.Dispose();
            using(var writer=File.CreateText(Path.Combine(folder,"frames.csv")))
            {
                writer.WriteLine("frame,tape,wall,ms,mask,run,cockpit,cabin,station,nearby,ring,crew,paused,dead,comeback,won,focus,hull,wx,wy,wz,yaw,pitch,cx,cy,cz,cqx,cqy,cqz,cqw,fov,shot");
                foreach(var s in samples)writer.WriteLine(s.Row());
            }
            if(!timed)File.WriteAllLines(Path.Combine(folder,"actors.jsonl"),details);
            File.WriteAllText(Path.Combine(folder,"final.json"),game.SnapshotJson());
            Debug.Log($"[WATCHCREW] DONE {mode} frames={frame} wall={prior-start:F4} diagnostics={details.Count}");
            Application.Quit(0);
        }

        void SampleFrame(double now)
        {
            var c=game.GameCamera;var w=game.CabinWalk;
            samples.Add(new Sample{
                frame=frame,tape=tape,wall=now-start,ms=(now-prior)*1000,mask=(int)key,run=resets,
                cockpit=game.CockpitActive,cabin=game.CabinActive,station=game.Cabin.Station,ring=game.Cabin.Ring(0),
                crew=game.ActiveCrewCount,paused=game.Paused,dead=game.Dead,comeback=game.Comeback.Active,
                won=game.Won,focus=Application.isFocused,hull=game.Tactics.Hull,
                pos=w?.Position??Vector3.zero,yaw=w?.Yaw??0,pitch=w?.Pitch??0,nearby=w?.Nearby??0,
                eye=c.transform.position-(game.CabinActive?deck:Vector3.zero),rot=c.transform.rotation,
                fov=c.fieldOfView,shot=view
            });
            prior=now;
        }

IntPtr humPipe;
[System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint="CreateFileW", ExactSpelling=true, CharSet=System.Runtime.InteropServices.CharSet.Unicode, SetLastError=true)]
static extern IntPtr OpenHumPipe(string file,uint access,uint share,IntPtr sa,uint creation,uint flags,IntPtr template);
[System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint="WriteFile", ExactSpelling=true, SetLastError=true)]
static extern bool WriteHumPipe(IntPtr file,byte[] data,int count,out int wrote,IntPtr overlapped);
[System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint="CloseHandle", ExactSpelling=true, SetLastError=true)]
static extern bool CloseHumPipe(IntPtr file);

void HumPush(byte[] data)
{
    if(!WriteHumPipe(humPipe,data,data.Length,out int n,IntPtr.Zero) || n!=data.Length)
        throw new IOException("FLOORPLAN frame pipe failed: "+System.Runtime.InteropServices.Marshal.GetLastWin32Error());
}

        static readonly bool Probe=Environment.GetEnvironmentVariable("MANTLE_PROBE")=="1";
        Buttons Quick(int f)
        {
            if (f==90) return Buttons.G;
            if (f==150) return Buttons.Hull;
            if (f>=190 && f<244 && (f-190)%6==0) return plates[(f-190)/6];
            if (f==274) return Buttons.Engine;
            if (f>=314 && f<368 && (f-314)%6==0) return pipes[(f-314)/6];
            if (f==395) return Buttons.Weapon;
            if (f>=435 && f<490 && (f-435)%7==0 && !game.Cabin.Complete) return Buttons.Space;
            if (f==510) return Buttons.Drive;
            if (f>=550 && f<680 && (f-550)%9==0 && game.Cabin.Cooldown==0) return Buttons.Space;
            return Buttons.None;
        }
        void AfterInput(){if(InputState.currentUpdateType==InputUpdateType.Dynamic)Apply();}
        void Update(){Apply();}
        void Apply()
        {
            if(!active||applied==frame)return;
            applied=frame;
            tape=frame;
            int f=frame-540;
            key=Probe?Quick(f):Tour(f);
            // Private capture only. Standard hostile plasma, standard 7 points,
            // 210 m/s. No direct damage, health edits or shield overrides.
            for (int lane=0;lane<3;lane++)
            {
                int t=frame-48-lane*132;
                if(lane==1 && t>=84) continue;
                if(t<0 || !((t<=84 && t%6==0) || t==126 || t==168)) continue;
                Vector3 local=lane==0 ? new Vector3(.12f,.24f,1) :
                    lane==1 ? new Vector3(1,.22f,.52f) : new Vector3(-.1f,.79f,-1);
                local.y+=.09f*Mathf.Sin(t);
                Vector3 dir=game.Flight.Rotation*local.normalized;
                Vector3 origin=game.Flight.Position+game.Flight.Forward*(game.Flight.Speed*.4f)+dir*84;
                typeof(DogfightEncounter).GetMethod("SpawnBolt",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(game,new object[]{origin,-dir*210,true,7f,null});
            }
            var held=new KeyboardState();
            for(int i=0;i<bindings.Length;i++)if(((int)key&(1<<i))!=0)held.Set(bindings[i],true);
            if(f==101&&!game.CabinActive)held.Set(Key.F4,true); Vector2 drag=Probe?Vector2.zero:Turn(f);pad.MakeCurrent();keyboard.MakeCurrent();mouse.MakeCurrent();
            InputState.Change(pad,new GamepadState());
            InputState.Change(keyboard,held);
            InputState.Change(mouse,new MouseState{delta=drag,buttons=(ushort)(At(frame,23,93)||At(frame,155,208)||At(frame,318,375)?1:drag.sqrMagnitude>.000001f?2:0),position=new Vector2(.5f*Screen.width,.5f*Screen.height)});
        }

int exit=-1,locked=-1;
        StreamWriter log;
        static PropertyInfo Prop(string p)=>typeof(DogfightEncounter).GetProperty(p,BindingFlags.NonPublic|BindingFlags.Instance);
        static readonly PropertyInfo wake=Prop("FoldWake"),spool=Prop("Spool"),gain=Prop("RepairGain");
        void Capture()
        {
            if(game.CabinActive&&frame%4==0){
                string json=game.CrewDiagnostics();
                details.Add("{\"frame\":"+frame+",\"crew\":"+(string.IsNullOrEmpty(json)?"null":json.Replace("\n","").Replace("\r",""))+"}");
            }
            var c=game.Cabin;var p=game.Flight.Position;var w=game.CabinWalk;
            if(game.FoldsCompleted>0&&exit<0){exit=frame;length=frame+(Probe?485:810);}
            log.WriteLine(FormattableString.Invariant($"{frame},{(int)key},{c.Station},{c.Cursor},{c.Complete},{c.Held},{(c.Placed(0)?1:0)+(c.Placed(1)?2:0)+(c.Placed(2)?4:0)},{c.Ring(0)}{c.Ring(1)}{c.Ring(2)},{c.Aligned},{c.Cooldown:F6},{c.Disruption:F5},{spool?.GetValue(game)},{wake?.GetValue(game)},{game.FoldsCompleted},{game.RegroupSeconds:F6},{p.x:R},{p.y:R},{p.z:R},{gain?.GetValue(game)},{w?.Position.x:F4},{w?.Position.z:F4},{w?.Yaw:F4},{w?.Pitch:F4},{game.Tactics.Hull},{game.Tactics.GetHealth(DragonSystem.Propulsion)},{game.Tactics.GetHealth(DragonSystem.Weapons)},{game.Shield.Health(ShieldArc.Front)},{game.Shield.Health(ShieldArc.Right)},{game.Shield.Health(ShieldArc.Back)}"));
            if(frame%60==0||key!=previous)log.Flush();
            if((key!=previous&&key!=Buttons.None)||exit==frame||frame==exit+61) File.WriteAllText(Path.Combine(folder,frame.ToString("D6")+".json"),game.SnapshotJson());
            OfflineFilm.MixGameFrame(pcm);Buffer.BlockCopy(pcm,0,pcmBytes,0,pcmBytes.Length);mix.Write(pcmBytes,0,pcmBytes.Length);
            screen.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0,false);
            var header=new int[]{frame,0,screen.width,screen.height};var bytes=new byte[16];
            Buffer.BlockCopy(header,0,bytes,0,16);HumPush(bytes);HumPush(screen.GetRawTextureData());
        }
        static bool At(int f,int a,int b)=>f>=a&&f<b;
        // First-person camera, using only the game's normal mouse sensitivity and walk.
        static readonly Vector3[] pans={
            new Vector3(135,0,-8),new Vector3(190,0,-24),new Vector3(275,0,-26),
            new Vector3(345,55,-25),new Vector3(478,58,-27),
            new Vector3(556,0,-12),new Vector3(658,0,-12),new Vector3(748,-90,-11),
            new Vector3(1196,-90,-11),new Vector3(1252,-42,-34),new Vector3(1370,-40,-32),
            new Vector3(1460,40,-32),new Vector3(1595,42,-35),new Vector3(1660,98,-11),
            new Vector3(2075,98,-11),new Vector3(2165,0,-10),new Vector3(2248,0,-10),
            new Vector3(2308,-41,-32),new Vector3(2445,-39,-29),new Vector3(2509,-98,-12),
            new Vector3(2865,-98,-12),new Vector3(2960,0,-10),new Vector3(3050,0,-10)
        };
        Vector2 Turn(int f)
        {
            if(f<135||f>=3070||!game.CabinActive||game.Cabin.Station!=0)return Vector2.zero;
            var w=game.CabinWalk;
            Vector3 goal=pans[0];
            foreach(var next in pans){
                if(next.x>f){float t=Mathf.InverseLerp(goal.x,next.x,f);goal=Vector3.Lerp(goal,next,t*t*(3f-2f*t));break;}
                goal=next;
            }
            return new Vector2(Mathf.Clamp(Mathf.DeltaAngle(w.Yaw,goal.y),-1.68f,1.68f),Mathf.Clamp(goal.z-w.Pitch,-1.1f,1.1f))/.15f;
        }
        static readonly Buttons[] plates={Buttons.Space,Buttons.Right,Buttons.Space,Buttons.Space,Buttons.Right,Buttons.Space,Buttons.Space,Buttons.Right,Buttons.Space};
        static readonly Buttons[] pipes={Buttons.Right,Buttons.Space,Buttons.Down,Buttons.Space,Buttons.Right,Buttons.Down,Buttons.Space,Buttons.Down,Buttons.Space};
        Buttons Tour(int f)
        {
            if(f==90)return Buttons.G;
            if(At(f,144,156))return Buttons.S;
            if(At(f,262,274))return Buttons.D;
            if(At(f,558,581))return Buttons.A;
            Buttons b=Buttons.None;
            if(At(f,588,652))b|=Buttons.W;
            if(At(f,649,666))b|=Buttons.D;
            if(f==780)return Buttons.Hull;
            if(At(f,854,854+9*25)&&(f-854)%25==0)return plates[(f-854)/25];
            if(f==1135||f==2030||f==2820)return Buttons.Overview;
            if(At(f,1180,1194))return Buttons.D;
            if(f==1688)return Buttons.Engine;
            if(At(f,1758,1758+9*24)&&(f-1758)%24==0)return pipes[(f-1758)/24];
            if(At(f,2175,2235))return Buttons.W;
            if(f==2540)return Buttons.Weapon;
            if(At(f,2605,2780)&&(f-2605)%28==0&&!game.Cabin.Complete)return Buttons.Space;
            if(At(f,2972,3009))return Buttons.W;
            if(f==3070)return Buttons.Drive;
            if(f>=3155&&game.CabinActive&&game.Cabin.Station==5&&game.Cabin.Cooldown==0){
                if(game.Cabin.Aligned&&game.Cabin.Cursor==3){
                    if(locked<0)locked=f;
                    if(f==locked+90)return Buttons.Space;
                }
                else if((f-3155)%36==0)return Buttons.Space;
            }
            return b;
        }
    }
}
#endif
