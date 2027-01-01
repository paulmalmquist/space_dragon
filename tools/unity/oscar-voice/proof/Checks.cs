#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
// Private development observer. Text goes through the cockpit's own input endpoint.
// Reflection is read-only, restricted to named game state for assertions.
using System;
using System.IO;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using ActionId=SpaceDragon.Dogfight.OscarAction;

namespace SpaceDragon.Dogfight
{
    [DefaultExecutionOrder(-31800)]
    public sealed class OscarChecks : MonoBehaviour
    {
        const int Hz = 30;
        readonly WaitForEndOfFrame frame = new WaitForEndOfFrame();
        string folder;
        bool combat, right, cycle, active;
        Keyboard keys;
        Mouse mouse;
        DogfightEncounter game;
        FlightState F => game.Flight;
        OscarDirector helm;
        int passes, fails, steps, lastInput=-1;
        float timer;
        StreamWriter trace, log;
        int startFrame;
        float maxSpeed, minVertical, maxVertical, maxHeight, angleTravel, maxStep;
        Vector3 initialPosition;
        Quaternion initialRotation;
        float initialSpeed, initialCruise, initialFuel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Load()
        {
            var args = Environment.GetCommandLineArgs();
            bool trial = Array.IndexOf(args,"-oscarCockpit") >= 0, battle = Array.IndexOf(args,"-oscarCombat") >= 0;
            string path = Environment.GetEnvironmentVariable("OSCAR_CHECKS");
            if (trial == battle || string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) ||
                !Directory.Exists(path) || Directory.GetFileSystemEntries(path).Length != 0 ||
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OSCAR_PROOF"))) return;
            var c = new GameObject("Oscar flight checks").AddComponent<OscarChecks>();
            DontDestroyOnLoad(c.gameObject);
            c.folder = path;
            c.combat = battle;
            Application.runInBackground = true;
            Time.captureFramerate = Hz;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Application.logMessageReceived += (msg,stack,kind) => {
                if (kind == LogType.Exception) Application.Quit(5);
            };
        }

        T Observe<T>(string name) => (T)typeof(DogfightEncounter)
            .GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
        bool Flag(string name) => Observe<bool>(name);
        void Assert(bool ok, string title)
        {
            if (ok) ++passes; else ++fails;
            log.WriteLine(FormattableString.Invariant($"{Time.frameCount-startFrame} {(ok ? "PASS" : "FAIL")} {title}"));
        }
        void OnInput() { if (InputState.currentUpdateType == InputUpdateType.Dynamic) Apply(); }
        void Update()
        {
            Apply();
            if (active && Time.frameCount-startFrame>Hz*168) { Debug.LogError("[OscarChecks] Timeout"); Application.Quit(4); }
        }
        void Apply()
        {
            if (!active || lastInput == Time.frameCount) return;
            lastInput = Time.frameCount;
            var k = new KeyboardState();
            k.Set(Key.RightArrow, right);
            k.Set(Key.RightBracket, cycle);
            keys.MakeCurrent();
            InputState.Change(keys,k);
            mouse.MakeCurrent();
            InputState.Change(mouse,new MouseState { position = new Vector2(.5f*Screen.width,.5f*Screen.height) });
        }
        void Sample()
        {
            trace.WriteLine(FormattableString.Invariant($"{Time.frameCount-startFrame},{steps},{helm.Phase},{game.OscarActionName},{helm.Last?.Outcome},{game.OscarLocation},{game.OscarAccepted},{game.OscarCompleted},{F.Position.x:R},{F.Position.y:R},{F.Position.z:R},{F.Rotation.x:R},{F.Rotation.y:R},{F.Rotation.z:R},{F.Rotation.w:R},{F.Speed:R},{F.CruiseSpeed:R},{F.BoostEnergy:R},{F.EvasionEnergy:R},{F.RollsCompleted},{F.BreaksCompleted},{right},{game.Paused},{game.CockpitActive},{game.AliveEnemies}"));
        }
        IEnumerator Wait(int frames)
        {
            for (int i=0;i<frames;++i) { yield return frame; Sample(); }
        }
        IEnumerator Start()
        {
            log = File.CreateText(Path.Combine(folder,"checks.txt")); log.AutoFlush = true;
            trace = File.CreateText(Path.Combine(folder,"flight.csv"));
            trace.WriteLine("frame,test,phase,action,outcome,location,accepted,completed,x,y,z,qx,qy,qz,qw,speed,cruise,boost,evade,rolls,breaks,right,paused,cockpit,enemies");
            for (int i=0;i<900;++i)
            {
                yield return frame;
                if (!game) game=UnityEngine.Object.FindAnyObjectByType<DogfightEncounter>();
                if (game && game.OscarReady && game.Flight!=null && game.OscarVoice!=null) break;
            }
            if (!game || !game.OscarReady || game.OscarVoice==null)
            {
                log.WriteLine("FAIL no playable cockpit");
                Application.Quit(2); yield break;
            }
            helm=Observe<OscarDirector>("helm");
            InputSystem.RegisterLayout(@"{""name"":""CheckFlightKeys"",""extend"":""Keyboard"",""runInBackground"":""enabled""}");
            InputSystem.RegisterLayout(@"{""name"":""CheckFlightPointer"",""extend"":""Mouse"",""runInBackground"":""enabled""}");
            keys=(Keyboard)InputSystem.AddDevice("CheckFlightKeys");
            mouse=(Mouse)InputSystem.AddDevice("CheckFlightPointer");
            InputSystem.onAfterUpdate += OnInput;
            startFrame=Time.frameCount;
            active=true;
            yield return Wait(6);
            Assert(game.OscarReady && Flag("trial")!=combat,"correct cockpit mode");
            Assert(game.OscarLocation=="earth", "start at Earth");
            if (combat) yield return Combat(); else yield return FlightChecks();
            Assert(game.OscarReady&&!game.Paused&&!game.Dead,"cockpit remains playable");
            active=false;
            InputSystem.onAfterUpdate -= OnInput;
            string result=$"mode={(combat?"combat":"trial")} passed={passes} failed={fails} steps={steps} accepted={game.OscarAccepted} completed={game.OscarCompleted} location={game.OscarLocation} frames={Time.frameCount-startFrame}";
            log.WriteLine(result);
            trace.Dispose(); log.Dispose();
            File.WriteAllText(Path.Combine(folder,"result.txt"),result);
            Debug.Log("[OscarChecks] "+result);
            Application.Quit(fails==0?0:3);
        }
        void Send(string words, ActionId expected, OscarOutcome outcome)
        {
            ++steps;
            int accepted=game.OscarAccepted, completed=game.OscarCompleted;
            var old=helm.Last;
            game.SendMessage("Receive",words,SendMessageOptions.RequireReceiver);
            var r=helm.Last;
            bool match=r!=null && old!=r && r.Request.Action==expected && r.Outcome==outcome;
            log.WriteLine($"#{steps} {words} -> {r?.Request.Action} {r?.Outcome} {r?.Line}");
            Assert(match && game.OscarAccepted==accepted+(outcome==OscarOutcome.Rejected?0:1) &&
                game.OscarCompleted==completed+(outcome==OscarOutcome.Completed?1:0), $"typed result and counters {expected} {outcome}");
            Sample();
        }
        void Reject(string words, ActionId action)
        {
            var before=helm.Active.Action;
            string prior=game.OscarLocation;
            Send(words,action,OscarOutcome.Rejected);
            Assert(before==helm.Active.Action && prior==game.OscarLocation,"rejection preserves authority and destination");
        }
        void Report(string words, ActionId action) => Send(words,action,OscarOutcome.Completed);
        IEnumerator Move(string words, ActionId action, int seconds=18)
        {
            initialPosition=F.Position;
            initialRotation=F.Rotation;
            initialSpeed=F.Speed; initialCruise=F.CruiseSpeed; initialFuel=F.BoostEnergy;
            maxStep=angleTravel=maxSpeed=0;
            minVertical=maxVertical=F.Forward.y;
            maxHeight=F.Position.y;
            int before=game.OscarCompleted;
            Send(words,action,OscarOutcome.Started);
            var start=Time.frameCount;
            bool charged=false,transit=false,arrival=false;
            string from=game.OscarLocation;
            while(helm.Busy && Time.frameCount-start<Hz*seconds)
            {
                var prev=F.Rotation;
                var previousPos=F.Position;
                yield return frame; Sample();
                maxSpeed=Mathf.Max(maxSpeed,F.Speed);
                maxStep=Mathf.Max(maxStep,Vector3.Distance(previousPos,F.Position));
                maxVertical=Mathf.Max(maxVertical,F.Forward.y);
                minVertical=Mathf.Min(minVertical,F.Forward.y);
                maxHeight=Mathf.Max(maxHeight,F.Position.y);
                angleTravel+=Quaternion.Angle(prev,F.Rotation);
                if (helm.Phase==OscarPhase.Charging && game.OscarLocation==from) charged=true;
                if (charged && helm.Phase==OscarPhase.Transit && game.OscarLocation==from) transit=true;
                if (transit && helm.Phase==OscarPhase.Arrival && game.OscarLocation!=from) arrival=true;
            }
            log.WriteLine(FormattableString.Invariant($"  speed={initialSpeed:F2}->{F.Speed:F2} angle={angleTravel:F2} height={maxHeight:F2} peakStep={maxStep:F2} elapsed={(Time.frameCount-start)/(float)Hz:F3}"));
            Assert(!helm.Busy && helm.Last.Request.Action==action && helm.Last.Outcome==OscarOutcome.Completed &&
                game.OscarCompleted==before+1 && F.Speed>=0 && !float.IsNaN(F.Position.sqrMagnitude),$"simulation completed {action}");
            if(OscarDirector.IsTravel(action)) Assert(charged&&transit&&arrival&&maxStep>2350,"ordered travel phases and physical fold");
            if(helm.Busy) Report("cancel that",ActionId.Cancel);
        }

        IEnumerator FlightChecks()
        {
            var pad=Observe<Vector3>("oscarPad");
            yield return Move("land",ActionId.Land);
            Assert(Flag("moored") && F.Speed<.01f && Vector3.Distance(F.Position,pad+Vector3.up*4)<.1f && maxHeight>F.Position.y+1,"touchdown centred and clamps engaged");
            Reject("boost",ActionId.Boost);
            yield return Move("take off",ActionId.TakeOff);
            Assert(!Flag("moored")&&Mathf.Abs(F.Position.y-initialPosition.y-36)<.1f,"takeoff clears dock by 36m");
            yield return Move("fly to the marker",ActionId.Landmark);
            Assert(F.Speed<.01f && Vector3.Distance(F.Position,pad+new Vector3(0,20,-48))<.2f,"landmark approach reached");
            yield return Move("accelerate",ActionId.Accelerate);
            Assert(F.Speed>initialSpeed+10 && F.CruiseSpeed>initialCruise+10,"throttle and speed increased");
            yield return Wait(48);
            yield return Move("slow down",ActionId.SlowDown);
            Assert(F.Speed<initialSpeed-10 && F.CruiseSpeed<initialCruise-10,"throttle and speed decreased");
            yield return Move("boost",ActionId.Boost);
            Assert(maxSpeed>initialSpeed+10 && F.BoostEnergy<initialFuel-.1f,"boost gains speed and spends charge");
            yield return Move("stop",ActionId.Stop);
            var stop=F.Position;
            yield return Wait(12);
            Assert(Flag("holding")&&F.Speed<.01f&&Vector3.Distance(stop,F.Position)<.05f,"stop holds position");
            yield return Move("bank left",ActionId.Bank);
            Assert(Quaternion.Angle(F.Rotation,initialRotation*Quaternion.Euler(0,0,30))<.5f,"bank left positive 30");
            yield return Move("level out",ActionId.Level);
            Assert(Vector3.Dot(F.Up,Vector3.up)>.999f,"level after bank");
            yield return Move("hover",ActionId.Hover);
            var still=F.Position;
            yield return Wait(15);
            Assert(initialSpeed>5&&Flag("holding")&&F.Speed<.01f&&Vector3.Distance(still,F.Position)<.05f,"moving hover brakes and holds");
            yield return Move("turn right",ActionId.TurnRight);
            Assert(Quaternion.Angle(F.Rotation,initialRotation*Quaternion.Euler(0,45,0))<.5f,"starboard heading");
            yield return Move("turn left",ActionId.TurnLeft);
            Assert(Quaternion.Angle(F.Rotation,initialRotation*Quaternion.Euler(0,-45,0))<.5f,"port heading");
            yield return Move("climb",ActionId.Climb);
            Assert(F.Forward.y>.48f&&F.Position.y>initialPosition.y+2,"positive climb rate and altitude");
            yield return Move("dive",ActionId.Dive);
            Assert(F.Forward.y<.01f&&minVertical<.02f,"dive down by 30 degrees");
            yield return Move("dive",ActionId.Dive);
            Assert(F.Forward.y<-.48f && F.Position.y<initialPosition.y-2,"descending flight");
            yield return Move("level out",ActionId.Level);
            yield return Move("fly upside down",ActionId.Invert);
            Assert(F.Up.y<-.999f,"flying inverted");
            yield return Move("level out",ActionId.Level);
            Assert(F.Up.y>.999f,"level restores horizon");
            yield return Move("do a loop",ActionId.Loop);
            Assert(minVertical<-.98f&&maxVertical>.98f&&angleTravel>350&&angleTravel<367&&Quaternion.Angle(initialRotation,F.Rotation)<.5f,"full pitch loop");
            int rolls=F.RollsCompleted;
            float cost=F.EvasionEnergy;
            Report("how do you do a barrel roll",ActionId.BarrelRoll);
            Assert(!F.RollActive&&F.RollsCompleted==rolls&&F.EvasionEnergy==cost,"explanation does not trigger roll");
            yield return Move("do a barrel roll",ActionId.BarrelRoll);
            Assert(F.RollsCompleted==rolls+1&&F.EvasionEnergy<cost,"native roll and resource debit");
            var centre=Observe<Vector3>("oscarPlanet");
            yield return Move("enter orbit",ActionId.EnterOrbit);
            Vector3 pos=F.Position;
            float radius=(pos-centre).magnitude;
            yield return Wait(40);
            Assert(Flag("circling")&&Vector3.Distance(pos,F.Position)>10&&Mathf.Abs((F.Position-centre).magnitude-radius)<.5f,"moving orbit holds radius");
            yield return Move("exit orbit",ActionId.ExitOrbit);
            Assert(!Flag("circling")&&Vector3.Dot(F.Forward,(F.Position-centre).normalized)>.97f,"outward heading after orbit");
            Send("engage autopilot",ActionId.Autopilot,OscarOutcome.Started);
            pos=F.Position;
            var heading=F.Rotation;
            yield return Wait(20);
            Assert(helm.Busy&&Quaternion.Angle(heading,F.Rotation)<.3f&&Vector3.Distance(pos,F.Position)>5,"autopilot holds heading");
            Report("let me fly",ActionId.Manual);
            Assert(!helm.Busy,"manual releases autopilot");
            Send("take us to Market Moon",ActionId.Travel,OscarOutcome.Started);
            for(int n=0;n<150&&helm.Phase==OscarPhase.Aligning;n++) { yield return frame; Sample(); }
            Assert(helm.Phase==OscarPhase.Charging,"charges before manual override");
            Reject("do a loop",ActionId.Loop);
            int completed=game.OscarCompleted;
            right=true;
            heading=F.Rotation;
            yield return Wait(2);
            Assert(!helm.Busy&&helm.Last.Outcome==OscarOutcome.Interrupted&&helm.Course==null,"right arrow immediately interrupts jump");
            yield return Wait(15);
            right=false;
            Assert(Quaternion.Angle(heading,F.Rotation)>4&&game.OscarCompleted==completed&&game.OscarLocation=="earth","player takes control without travel");
            yield return Wait(6);
            Report("set a course for Hatchery",ActionId.Course);
            Assert(helm.Course=="hatchery"&&game.OscarLocation=="earth","course without travel");
            yield return Move("take us there",ActionId.Travel);
            Assert(game.OscarLocation=="hatchery"&&helm.Memory.Previous=="earth"&&helm.Course==null,"arrived in Hatchery orbit");
            yield return Move("go back to the last planet",ActionId.Previous);
            Assert(game.OscarLocation=="earth"&&helm.Memory.Previous=="hatchery"&&helm.Course==null,"previous destination restored");
        }

        IEnumerator Combat()
        {
            Assert(game.AliveEnemies>0&&FlagOrPropertyThreat(),"real combat with hostile contacts");
            Reject("take us to Viera",ActionId.Travel);
            Assert(helm.Last.Line.IndexOf("Viera",StringComparison.OrdinalIgnoreCase)<0,"locked world does not reveal details");
            Reject("take us to Market Moon",ActionId.Travel);
            Assert(helm.Last.Line.Contains("fire")&&!helm.Busy&&helm.Course==null,"combat blocks unlocked jump");
            Reject("land",ActionId.Land);
            Report("report nearby threats",ActionId.Threats);
            Assert(helm.Last.Line.Contains(game.AliveEnemies.ToString()),"real contact count");
            Report("report damage",ActionId.Damage);
            Report("report available repairs",ActionId.Repairs);
            Report("report mission status",ActionId.Mission);
            Report("explain available abilities",ActionId.Abilities);
            cycle=true;
            yield return Wait(2);
            cycle=false;
            yield return Wait(2);
            Assert(game.CockpitPick!=null,"live target selected");
            if (game.CockpitPick!=null)
            {
                string contact=game.CockpitPickId;
                Report("scan that",ActionId.Scan);
                Assert(helm.Last.Line.Contains(contact),"scan identifies selected contact");
                Report("identify target",ActionId.Identify);
                Assert(helm.Last.Line.Contains(contact),"identification matches target");
                Send("follow the selected target",ActionId.Follow,OscarOutcome.Started);
                var start=F.Position;
                yield return Wait(19);
                Assert(helm.Active.Action==ActionId.Follow && game.CockpitPickId==contact && Vector3.Distance(start,F.Position)>3,"following live contact in flight");
                Report("let me fly",ActionId.Manual);
            }
            int before=F.BreaksCompleted;
            float energy=F.EvasionEnergy;
            yield return Move("evade",ActionId.Evade,5);
            Assert(F.BreaksCompleted==before+1 && F.EvasionEnergy<energy,"evasion counter and native cost");
            Assert(game.OscarLocation=="earth"&&!helm.Busy,"combat stays in original sector");
        }
        bool FlagOrPropertyThreat() => (bool)typeof(DogfightEncounter).GetProperty("Threatened",
            BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
    }
}
#endif
