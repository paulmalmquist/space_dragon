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
        public DriveJourneyGuide Guide { get; private set; }
        public DriveAfternoon Afternoon { get; private set; }
        public void StartAfternoon(RouteCheckpoint[] stops, string saved)
        {
            Afternoon = new DriveAfternoon(Simulation.Route, Data.config, stops, saved);
            State = Afternoon.Restore(Simulation.CreateState());
            Guide = null;
            Departure = null;
            Snap();
        }
        public bool SkipToApproach()
        {
            if (Paused || Departure != null || Afternoon?.CanSkip(State.routeS) != true) return false;
            State = Afternoon.Skip(State);
            Snap();
            return true;
        }
        public DriveGarden Garden { get; private set; }
        public DriveGardenSave Find { get; }
        public const double ParkAndExitSeconds = DriveParking.Duration;
        public double ArrivalSeconds { get; private set; }
        public const double BoardDuration = 3.55;
        public bool Reboarding { get; private set; }
        public double BoardSeconds { get; private set; }
        private DrivePlazaLane approach, departure;
        public double ApproachDuration => approach?.Duration ?? 0;
        public double ExitDuration => departure?.Duration ?? 0;
        public bool ReadyForRoad => Reboarding && BoardSeconds >= BoardDuration + ExitDuration;
        public bool LotDrive => Garden != null && (Reboarding ? BoardSeconds >= BoardDuration : ArrivalSeconds < ApproachDuration);
        // Both boarding clocks stop when paused. On the return trip the
        // parking clock runs backwards, so the same threshold wakes the dash.
        public bool CabinPowered => (Departure == null || Departure.SeatTime >= 1.90)
            && (Garden == null || LotDrive || ParkingSeconds < 2.18);
        public bool LotConnected => (Reboarding ? departure : approach)?.Connected == true;
        public DrivePose LotPose {get; private set;}
        public double LotSteer {get; private set;}
        public double LotHeight => DrivePlazaLane.Height(LotPose.x, LotPose.z);
        public bool OnStoreWalk => Garden != null && !Reboarding && ArrivalSeconds >= ApproachDuration + ParkAndExitSeconds;
        // The last few metres and the open door retain their own local time.
        public double ParkingSeconds => Reboarding ? Math.Max(1.8, ParkAndExitSeconds - BoardSeconds * .9)
            : Math.Max(0, ArrivalSeconds - ApproachDuration);
        public DriveParking Parking => new DriveParking(ParkingSeconds, Reboarding);
        private void UpdateLotPose()
        {
            var lane = Reboarding ? departure : approach;
            LotPose = lane.At(Reboarding ? BoardSeconds - BoardDuration : ArrivalSeconds, out double steering);
            LotSteer = steering;
        }

        public bool ByStore => Afternoon == null && Departure == null && Garden == null && DriveGarden.Nearby(Simulation.Route, State);
        public bool CanVisit => ByStore && !Paused && DriveGarden.CanEnter(Simulation.Route, State)
            && (Guide == null || !Guide.Enabled || Guide.Arrived || State.routeS > Guide.ArrivalS + 8);
        public bool AtHome => Garden == null && State.checkpointId == "home" && Departure == null && Math.Abs(State.speed) < .15 &&
            Math.Abs(State.x - Data.route.spawn.x) < 5 && Math.Abs(State.z - Data.route.spawn.z) < 5;
        public void SetJourneyGuide(bool enabled)
        {
            if (Garden != null || Departure != null || State.completed) return;
            Guide = enabled ? new DriveJourneyGuide(Simulation, Data.config) : null;
        }
        public bool WalkFromHome()
        {
            if (!AtHome) return false;
            Departure = new DriveDeparture(Simulation.Route);
            State = Departure.Park(State);
            if (Afternoon == null) Guide = new DriveJourneyGuide(Simulation, Data.config);
            SetPaused(false);
            return true;
        }
        // The road simulation is suspended in the store. Preserve the exact
        // checkpoint, clock, NPCs and pose. Only residual crawl is removed.
        public bool VisitGarden()
        {
            if (!CanVisit) return false;
            State = State.Clone();
            State.speed = State.velocityX = State.velocityZ = 0;
            approach = new DrivePlazaLane(State.Pose(), false, Traffic);
            departure = new DrivePlazaLane(State.Pose(), true, Traffic);
            ArrivalSeconds = 0;
            UpdateLotPose();
            Garden = new DriveGarden(Find.Found);
            Snap();
            return true;
        }

        public bool ReturnToVan()
        {
            if (Garden == null) return false;
            Garden = null;
            approach = departure = null;
            Reboarding = false;
            BoardSeconds = ArrivalSeconds = 0;
            Guide = null;
            SetPaused(false);
            return true;
        }

        public bool Interact()
        {
            if (Paused) return false;
            if (Departure != null) return Departure.Use();
            if (Afternoon != null)
            {
                Afternoon.Press();
                return Afternoon.Phase == AfternoonPhase.Buckling;
            }
            if (!OnStoreWalk) return false;
            if (Garden.Collected)
            {
                if (!Garden.Returning) return Garden.BeginReturn();
                if (Garden.AtVan) Reboarding = true;
                else Garden.ToggleReturnAssist();
                return true;
            }
            // Use reports pickup only. Toggling follow also consumes the current input,
            // so a held walking key cannot immediately cancel the new choice.
            if (Garden.Use()) Find.Record();
            return true;
        }
        public int TickCount {get;private set;}
        public double Accumulator {get;private set;}
        public double DroppedSeconds {get;private set;}
        public event Action<DriveState> CheckpointChanged;
        private readonly int staticCount;
        private readonly List<DriveObstacle> obstacles;
        public TownDriveSession(TownDriveData data, DriveState initial=null, DriveObstacle[] sceneObstacles=null, DriveGardenSave find=null)
        {
            Find = find ?? new DriveGardenSave(null, null, null);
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
            if (paused) Garden?.StopWalking();
            Paused=paused;Snap();
        }
        public void Snap(){Previous=State.Clone();Accumulator=0;}
        public void Reset()
        {
            if (Garden != null) return;
            if (Guide != null) Guide = new DriveJourneyGuide(Simulation, Data.config) { Enabled = Guide.Enabled };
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
            Guide = null;
            Reset();
            SetPaused(false);
        }
        public void SetAssist(bool assist){State=State.Clone();State.assist=assist;CheckpointChanged?.Invoke(State);}
        public void FreshStart(){Guide=null;Garden=null;approach=departure=null;Reboarding=false;BoardSeconds=ArrivalSeconds=0;Departure=null;State=Simulation.CreateState(State.assist);Traffic=new DriveTraffic(Simulation.Route);Snap();CheckpointChanged?.Invoke(State);}
        public int Advance(double frameSeconds,DriveInput input)
        {
            if(Paused||input.paused)return 0;
            if(double.IsNaN(frameSeconds)||double.IsInfinity(frameSeconds)||frameSeconds<=0)return 0;
            double elapsed=Math.Min(.1,frameSeconds);DroppedSeconds+=Math.Max(0,frameSeconds-elapsed);Accumulator+=elapsed;int ticks=0;
            while(Accumulator+1e-12>=DriveSimulation.StepSeconds)
            {
                if (Garden != null)
                {
                    if (Reboarding)
                    {
                        BoardSeconds = Math.Min(BoardDuration + ExitDuration, BoardSeconds + DriveSimulation.StepSeconds);
                        if (LotDrive) UpdateLotPose();
                    }
                    else if (OnStoreWalk) Garden.Step(input);
                    else
                    {
                        ArrivalSeconds = Math.Min(ApproachDuration + ParkAndExitSeconds, ArrivalSeconds + DriveSimulation.StepSeconds);
                        UpdateLotPose();
                    }
                    ticks++;
                    Accumulator = Math.Max(0, Accumulator - DriveSimulation.StepSeconds);
                    continue;
                }
                Previous = State;
                Traffic.AdvanceTo(State);
                if (Departure != null)
                {
                    State = Departure.Step(State, input);
                    if (Departure.Phase == DeparturePhase.Street) Departure = null;
                }
                else if (Afternoon != null) State = Afternoon.Step(State, input, Traffic);
                else
                {
                    // Keep the imported scene in place. Refresh only moving bodies.
                    obstacles.RemoveRange(staticCount,obstacles.Count-staticCount);
                    Traffic.AppendCollisionProxies(obstacles,State.x,State.z);
                    State = Guide == null ? Simulation.Step(State, input, Data.config, obstacles)
                        : Guide.Step(State, input, Traffic, obstacles);
                }
                Traffic.AdvanceTo(State);TickCount++;ticks++;Accumulator=Math.Max(0,Accumulator-DriveSimulation.StepSeconds);
                if(State.checkpointId!=Previous.checkpointId||State.completed!=Previous.completed||State.visited.Length!=Previous.visited.Length)CheckpointChanged?.Invoke(State);
            }
            return ticks;
        }
        public DrivePose Presentation() => Garden != null ? State.Pose()
            : DrivePresentation.Interpolate(Previous,State,Accumulator/DriveSimulation.StepSeconds,Paused);

        // Sample the authored lane at the same fractional tick as the road.
        // The fixed-step clock and checkpoint stay authoritative.
        public double PresentationLag => Paused ? 0 : Math.Max(0, DriveSimulation.StepSeconds - Accumulator);
        public DrivePose PresentLot(out double steering)
        {
            steering = LotSteer;
            if (!LotDrive || Paused) return LotPose;
            var lane = Reboarding ? departure : approach;
            double time = Reboarding ? BoardSeconds - BoardDuration : ArrivalSeconds;
            return lane.At(time - PresentationLag, out steering);
        }
    }
    /// <summary>Screen space for the route, pause target and the current action.</summary>
    public readonly struct TownDriveHudLayout
    {
        public readonly bool Compact;
        public readonly float NavX, NavY, NavWidth, NavHeight, PauseX, PauseWidth;
        public readonly float RoadTop, RoadHeight, HomeTop, FooterTop, FooterHeight;
        public readonly bool SideBySide;

        public static bool Reversing(double displayedSpeed) => displayedSpeed < -.05;

        public static bool HasNotice(string status) =>
            status != "Ready" && status != "Checkpoint saved" && status != "Checkpoint restored";

        public TownDriveHudLayout(int width, int height, bool notice)
        {
            Compact = width < 506 || height < 300;
            NavX = NavY = Compact ? 6 : 16;
            NavWidth = Compact ? Math.Min(368, width - 84) : 368;
            NavHeight = Compact ? 62 : 108;
            PauseWidth = width < 506 ? 66 : 94;
            PauseX = width - PauseWidth - (width < 506 ? 6 : 16);
            FooterHeight = Compact ? 30 : 29;
            FooterTop = height - (Compact ? 36 : 45);
            // Home and the road prompts share the lower slot. Storage warnings
            // keep their own row even when a stop or parking action is visible.
            SideBySide = height < 240 && notice;
            RoadHeight = SideBySide ? 38 : Compact ? 58 : 78;
            RoadTop = Compact ? (notice ? FooterTop - 4 : height - 6) - RoadHeight : height - 136;
            HomeTop = Compact ? RoadTop : height - 115;
        }
    }

    /// <summary>Shared by the road, departure and garden menus. No scrolling hides an action.</summary>
    public readonly struct TownDrivePauseLayout
    {
        public readonly float Left, Top, Width, Height, X, Inner, Half, RightX;
        public readonly float Header, StatusTop, StatusHeight, ButtonHeight, Step, ResumeWidth;
        public float Row(int index) => StatusTop + StatusHeight + index * Step;

        public TownDrivePauseLayout(int width, int height)
        {
            Width = Math.Min(392, width - 16);
            Height = Math.Min(312, height - 8);
            Left = (width - Width) * .5f;
            Top = (height - Height) * .5f;
            X = Left + 10;
            Inner = Width - 20;
            Half = (Inner - 8) * .5f;
            RightX = X + Half + 8;
            ResumeWidth = 96;
            // Reserve two lines each for a storage warning and the key guide at 320 × 180.
            float room = Math.Min(1, Math.Max(0, (Height - 172) / 112));
            ButtonHeight = 24 + (int)(10 * room);
            Step = ButtonHeight + 3 + (int)(5 * room);
            Header = Top + 5 + (int)(9 * room);
            StatusTop = Header + ButtonHeight + 2;
            StatusHeight = 30 + (int)(10 * room);
        }
    }

    // The whole trip takes nearly five minutes. For the offline cut, keep the
    // driveway, stop sign, both checkpoints and store approach at normal speed.
    // Only the recorder pauses. Traffic, collisions and driver inputs keep ticking.
    internal static class TownDriveRoadFilm
    {
        internal static bool Include(double metres) =>
            metres < 42 || (metres >= 380 && metres < 450) ||
            (metres >= 885 && metres < 970) || metres >= 1300;
    }

    /// <summary>After pause/focus/reset, a held driving key must return neutral before it can re-arm.</summary>
    public sealed class TownDriveInputLatch
    {
        private bool waiting;
        public bool WaitingForRelease { get; private set; }

        public static int LookAxis(bool left, bool right) => (right ? 1 : 0) - (left ? 1 : 0);

        public void Clear()
        {
            waiting = true;
            WaitingForRelease = false;
        }

        public DriveInput FilterFor(TownDriveSession session, DriveInput input, bool physicalDrivingKeyHeld = false)
        {
            // One frame can contain the final parking tick and several walking ticks.
            // Sample before Advance so a late key cannot spill into those first steps.
            // A neutral final sample already counts as a release.
            if (session.Garden != null && !session.OnStoreWalk && !session.Reboarding) Clear();
            return Filter(input, physicalDrivingKeyHeld);
        }

        public DriveInput Filter(DriveInput input, bool physicalDrivingKeyHeld = false)
        {
            if (!waiting) return input;
            waiting = physicalDrivingKeyHeld || input.throttle != 0 || input.brake != 0 ||
                input.steer != 0 || input.handbrake;
            WaitingForRelease = waiting;
            return default;
        }
    }
}
