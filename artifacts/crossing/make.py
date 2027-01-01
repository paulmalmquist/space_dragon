from stage import *
p=(q.parent/'velvet/observer/WatchcrewFlight.cs').read_text(encoding='utf-8-sig')
a=p[:p.index('        public static void Load()')].replace('using System;','using System;\nusing UnityEngine.SceneManagement;')
a=a[:a.index('// Private')] + a[a.index('using System;'):]
a+="""
        public static void Load(){
            string path=Environment.GetEnvironmentVariable("SD_PHASE0_OUTPUT");
            if(string.IsNullOrEmpty(path))return;
            var h=new GameObject("Evenfall capture").AddComponent<WatchcrewFlight>();
            DontDestroyOnLoad(h.gameObject);h.mode="film";h.folder=path;h.film=true;h.length=4400;
            Application.runInBackground=true;Time.captureFramerate=60;
            Application.logMessageReceived += (s,st,t)=>{if(t==LogType.Exception)Application.Quit(5);};
            OfflineFilm.StartProbeMix();
            if(SceneManager.GetActiveScene().name!="Dogfight")SceneManager.LoadSceneAsync("Dogfight",LoadSceneMode.Single);
        }
"""
a+=p[p.index('        void SessionInfo()'):p.index('        void Capture()')]
a=a.replace('yield return end;',"""for(int j=0;j<600;j++){yield return end;game=UnityEngine.Object.FindAnyObjectByType<DogfightEncounter>();if(game!=null && game.Flight!=null)break;}""",1)
a=a.replace('if(mode=="calm")game.SetReducedMotion("true");','game.SetReducedMotion("false");')
a=a.replace('if(film)mix=',"""humPipe=OpenHumPipe(Environment.GetEnvironmentVariable("REEL_PIPE"),0x40000000,0,IntPtr.Zero,3,0,IntPtr.Zero);
                if(humPipe==new IntPtr(-1))throw new IOException("Movie pipe setup failed");
                log=File.CreateText(Path.Combine(folder,"controls.csv"));
                log.WriteLine("frame,keys,station,cursor,complete,held,placed,rings,aligned,cooldown,disruption,spool,wake,folds,regroup,px,py,pz,gain,x,z,yaw,pitch");
                if(film)mix=""")
a=a.replace('mix?.Dispose();mix=null;','mix?.Dispose();mix=null; CloseHumPipe(humPipe);log.Dispose();')
clock=(e/'ReviewClock.cs').read_text(encoding='utf8')
a+=clock[clock.index('IntPtr humPipe;'):clock.index(' public static void Mark')]
a+=p[p.index('        void AfterInput()'):p.index("        static readonly string[] People")].replace('tape=mode=="preview"||mode=="calm"?Expand(frame):frame;','tape=frame;').replace('key=inspect?(frame==14?Buttons.G:Buttons.None):mode=="controls"?Controls(tape):Tour(tape);','key=Tour(frame);').replace('pad.MakeCurrent();','if(frame==101&&!game.CabinActive)held.Set(Key.F4,true); Vector2 drag=Turn(frame);pad.MakeCurrent();').replace('new MouseState{position=', 'new MouseState{delta=drag,buttons=(ushort)(drag.sqrMagnitude>.000001f?2:0),position=')
a+=(q/'route.txt').read_text(encoding='utf8')
(q/'Tour.cs').write_text(a,encoding='utf8')
r=(e.parent/'hum/runfinal.py').read_text(encoding='utf8')
r=r[:r.index('def mux(')].replace('Title-to-crash','Evenfall').replace('SpaceDragonHum-','SpaceDragonWalk-').replace("'8M'","'23M'").replace("'16M'","'46M'").replace("'120'","'60'").replace('self.frames%600','self.frames%240')
(q/'sink.py').write_text(r.replace("'passthrough','-n'","'passthrough','-force_key_frames','0,50','-n'"),encoding='utf8')
