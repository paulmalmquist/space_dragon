using System;
using System.Collections.Generic;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>One clock for player/NPCs; the host supplies semantic controls, never engine physics.</summary>
    public sealed class TownDriveSession
    {
        public readonly TownDriveData Data;
        public readonly DriveSimulation Simulation;
        public DriveTraffic Traffic {get;private set;}
        public readonly DrivePedestrians Pedestrians;
        public DriveState State {get;private set;}
        public DriveState Previous {get;private set;}
        public bool Paused {get;private set;}
        public DriveDeparture Departure { get; private set; }
        public bool AtHome => State.checkpointId == "home" && Departure == null && Math.Abs(State.speed) < .15 &&
            Math.Abs(State.x - Data.route.spawn.x) < 5 && Math.Abs(State.z - Data.route.spawn.z) < 5;
        public bool WalkFromHome()
        {
            if (!AtHome) return false;
            Departure = new DriveDeparture(Simulation.Route);
            State = Departure.Park(State);
            SetPaused(false);
            return true;
        }
        public bool Interact() => !Paused && Departure != null && Departure.Use();
        public int TickCount {get;private set;}
        public double Accumulator {get;private set;}
        public double DroppedSeconds {get;private set;}
        public event Action<DriveState> CheckpointChanged;
        private readonly int staticCount;
        private readonly List<DriveObstacle> obstacles;
        public TownDriveSession(TownDriveData data, DriveState initial=null, DriveObstacle[] sceneObstacles=null)
        {
            Data=data;Simulation=new DriveSimulation(new DriveRoute(data.route));State=initial??Simulation.CreateState();Previous=State.Clone();
            Traffic=new DriveTraffic(Simulation.Route,64,State.elapsedSeconds);Pedestrians=new DrivePedestrians(Simulation.Route);
            var closures=data.closureObstacles??Array.Empty<DriveObstacle>();
            staticCount=closures.Length+(sceneObstacles?.Length??0);
            obstacles=new List<DriveObstacle>(staticCount+Traffic.Vehicles.Length*3);
            obstacles.AddRange(closures);
            if(sceneObstacles!=null)obstacles.AddRange(sceneObstacles);
        }
        public void SetPaused(bool paused)
        {
            Paused=paused;Snap();
        }
        public void Snap(){Previous=State.Clone();Accumulator=0;}
        public void Reset()
        {
            if (Departure != null)
            {
                Departure = new DriveDeparture(Simulation.Route);
                State = Departure.Park(State);
            }
            else State = Simulation.Reset(State);
            Snap();
        }
        public void QuickDrive()
        {
            if (Departure == null) return;
            Departure = null;
            Reset();
            SetPaused(false);
        }
        public void SetAssist(bool assist){State=State.Clone();State.assist=assist;CheckpointChanged?.Invoke(State);}
        public void FreshStart(){Departure=null;State=Simulation.CreateState(State.assist);Traffic=new DriveTraffic(Simulation.Route);Snap();CheckpointChanged?.Invoke(State);}
        public int Advance(double frameSeconds,DriveInput input)
        {
            if(Paused||input.paused)return 0;
            if(double.IsNaN(frameSeconds)||double.IsInfinity(frameSeconds)||frameSeconds<=0)return 0;
            double elapsed=Math.Min(.1,frameSeconds);DroppedSeconds+=Math.Max(0,frameSeconds-elapsed);Accumulator+=elapsed;int ticks=0;
            while(Accumulator+1e-12>=DriveSimulation.StepSeconds)
            {
                Previous = State;
                Traffic.AdvanceTo(State);
                if (Departure != null)
                {
                    State = Departure.Step(State, input);
                    if (Departure.Phase == DeparturePhase.Street) Departure = null;
                }
                else
                {
                    // Keep the imported scene in place. Refresh only moving bodies.
                    obstacles.RemoveRange(staticCount,obstacles.Count-staticCount);
                    Traffic.AppendCollisionProxies(obstacles,State.x,State.z);
                    State=Simulation.Step(State,input,Data.config,obstacles);
                }
                Traffic.AdvanceTo(State);TickCount++;ticks++;Accumulator=Math.Max(0,Accumulator-DriveSimulation.StepSeconds);
                if(State.checkpointId!=Previous.checkpointId||State.completed!=Previous.completed||State.visited.Length!=Previous.visited.Length)CheckpointChanged?.Invoke(State);
            }
            return ticks;
        }
        public DrivePose Presentation()=>DrivePresentation.Interpolate(Previous,State,Accumulator/DriveSimulation.StepSeconds,Paused);
    }
    /// <summary>After pause/focus/reset, a held driving key must return neutral before it can re-arm.</summary>
    public sealed class TownDriveInputLatch
    {
        private bool waiting;
        public void Clear()=>waiting=true;
        public DriveInput Filter(DriveInput input,bool physicalDrivingKeyHeld=false)
        {
            bool active=physicalDrivingKeyHeld||input.throttle!=0||input.brake!=0||input.steer!=0||input.handbrake;
            if(waiting){if(!active)waiting=false;return new DriveInput();}return input;
        }
    }
}
