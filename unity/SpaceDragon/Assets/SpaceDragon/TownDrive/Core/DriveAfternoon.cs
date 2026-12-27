using System;

namespace SpaceDragon.TownDrive
{
    public enum AfternoonPhase { Driving, Loading, Boarding, Buckling, Reaction, Departing, Home }

    /// <summary>
    /// Pedal-controlled tutorial. As in the driveway, the van follows a lane while
    /// the player can steer within it. Arrivals and belts belong to DrivePrologue.
    /// No garden visit, campaign checkpoint or reward can run during this trip.
    /// </summary>
    public sealed class DriveAfternoon
    {
        public const string SaveKey = "space-dragon.unity.afternoon.v1";
        public const double LoadingSeconds = 8, BoardSeconds = 6, ReactionSeconds = 1.55, DepartureSeconds = 2;
        const double Dt = DriveSimulation.StepSeconds;
        readonly DriveRoute route;
        readonly RouteCheckpoint[] stops;
        readonly double court, driveway;
        readonly DriveConfig config;
        bool released, leftCourt, pressed;
        double drift;
        public DrivePrologue Progress { get; }
        public AfternoonPhase Phase { get; private set; }
        public int Stop => Math.Min(Progress.StopIndex, stops.Length - 1);
        public int ParkedAt => Phase == AfternoonPhase.Loading || Phase == AfternoonPhase.Boarding
            ? Stop : Math.Max(0, Progress.StopIndex - 1);
        public double Seconds { get; private set; }
        double Target(int index) => index == stops.Length - 1 ? driveway + 19 : stops[index].s;
        public double MetersToStop(double s) => Target(Stop) - s;
        public double Steering { get; private set; }
        public bool AtCourt { get; private set; }
        public bool WaitingForRelease => AtCourt && !released;
        public bool WaitingForTraffic { get; private set; }
        public bool Parked => Phase != AfternoonPhase.Driving;
        public int Rider { get; private set; }
        public BuckleChallenge Belt => Rider < Progress.Aboard.Count ? Progress.Belt(Progress.Aboard[Rider]) : null;
        public bool CanSkip(double s) => Progress.StopIndex > 0 && Progress.CanDrive && !Parked &&
            MetersToStop(s) > 180 && s > stops[Progress.StopIndex - 1].s + 30;

        // Keep every pickup and pull-away. Omit the middle of the first
        // drive and cut from each later shortcut to the actual parking turn.
        public bool IncludeInFilm(double s, double sinceCourt) => Parked || sinceCourt < 10
            || MetersToStop(s) < 40 || (Progress.StopIndex > 0 && MetersToStop(s) > 180);

        public DriveAfternoon(DriveRoute route, DriveConfig config, RouteCheckpoint[] stops, string saved)
        {
            this.route = route;
            this.stops = stops;
            this.config = config;
            var plan = DrivePrologue.DefaultPlan();
            if (stops == null || stops.Length != plan.Length)
                throw new ArgumentException("The afternoon needs the mapped five-stop drive.");
            for (int i = 0; i < stops.Length; ++i)
                if (stops[i] == null || stops[i].id != plan[i].id || !DriveMath.Finite(stops[i].s)
                    || stops[i].s < (i == 0 ? DriveDeparture.JoinS : stops[i - 1].s) + 36 || stops[i].s > route.Length)
                    throw new ArgumentException("Afternoon stops missing or out of order.");
            var first = Array.Find(route.Data.turns, turn => turn.id == "starpass-green-island");
            court = first?.approachS ?? throw new ArgumentException("Missing court stop.");
            // Leave the mapped road at our existing driveway mouth, before
            // the turnaround at the end of the court.
            driveway = route.Nearest(-12, -27, route.Length - 80).s;
            if (driveway < stops[stops.Length - 2].s || driveway + 19 > route.Length)
                throw new ArgumentException("Return lane no longer lines up with the driveway.");
            Progress = DrivePrologue.Load(saved, plan);
            leftCourt = Progress.StopIndex != 0;
            if (leftCourt) NextBelt();
        }

        public void Press()
        {
            if (Phase == AfternoonPhase.Buckling) pressed = true;
        }

        void Start(AfternoonPhase phase)
        {
            Seconds = 0;
            Phase = phase;
            pressed = false;
        }

        void NextBelt()
        {
            for (Rider = 0; Rider < Progress.Aboard.Count; ++Rider)
            {
                if (Belt.state == BeltState.Open) { Start(AfternoonPhase.Buckling); return; }
            }
            Start(Progress.Finished ? AfternoonPhase.Home : AfternoonPhase.Departing);
        }

        void Arrive(DriveState state)
        {
            var next = Progress.Next;
            if (!Progress.Arrive(next.id)) throw new InvalidOperationException("Arrival with an unsecured passenger.");
            state.checkpointId = next.id;
            state.completed = Progress.Finished;
            NextBelt();
        }

        public DriveState Restore(DriveState state)
        {
            if (Progress.StopIndex == 0) return state;
            var next = state.Clone();
            next.checkpointId = stops[ParkedAt].id;
            next.completed = Progress.Finished;
            next.speed = 0;
            Place(next, Target(ParkedAt));
            return next;
        }

        // An optional cut to the next approach, only after a fully driven first leg.
        public DriveState Skip(DriveState state)
        {
            if (!CanSkip(state.routeS)) return state;
            var next = state.Clone();
            drift = Steering = next.speed = 0;
            Place(next, Target(Stop) - 90);
            return next;
        }

        static double Ease(double t)
        {
            t = DriveMath.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }

        // Blend lane-width changes, the marked parking bays and the last turn
        // onto the existing driveway. Keep scene dressing on the same poses.
        public RouteSample Point(double s)
        {
            var p = route.PointAtDistance(s);
            var section = route.Data.sections[p.sectionIndex];
            double offset = DriveRoute.LaneOffset(section);
            int boundary = s - section.startS < 12 ? p.sectionIndex : p.sectionIndex + 1;
            if (boundary > 0 && boundary < route.Data.sections.Length)
            {
                var before = route.Data.sections[boundary - 1];
                var after = route.Data.sections[boundary];
                double a = DriveRoute.LaneOffset(before), b = DriveRoute.LaneOffset(after);
                offset = a + (b - a) * Ease((s - after.startS + 12) / 24);
            }
            double intoBay = 0;
            for (int i = 0; i < stops.Length - 1; ++i)
                intoBay = Math.Max(intoBay, Ease((26 - Math.Abs(s - stops[i].s)) / 22));
            offset += (DriveRoute.RoadHalfWidth(section) + 3 - offset) * intoBay + drift * (1 - intoBay);
            p.x += Math.Cos(p.yaw) * offset;
            p.z -= Math.Sin(p.yaw) * offset;
            if (s > driveway)
            {
                var start = route.LanePoseAt(driveway);
                double t = DriveMath.Clamp((s - driveway) / 19, 0, 1), q = 1 - t;
                double a = q*q*(1+2*t), b = 1-a;
                p.x = a*start.x + b*DriveDeparture.VanX + 15*q*q*t*Math.Sin(start.yaw) + 24*q*t*t*Math.Sin(DriveDeparture.VanYaw);
                p.z = a*start.z + b*DriveDeparture.VanZ + 15*q*q*t*Math.Cos(start.yaw) + 24*q*t*t*Math.Cos(DriveDeparture.VanYaw);
            }
            return p;
        }

        void Place(DriveState state, double s)
        {
            var pose = Point(s);
            var before = Point(s - .85);
            var ahead = Point(Math.Min(driveway + 19, s + .85));
            double yaw = Math.Atan2(ahead.x - before.x, ahead.z - before.z);
            double delta = yaw - state.yaw;
            Steering = DriveMath.Clamp(Math.Atan2(Math.Sin(delta), Math.Cos(delta)) / (Dt * config.steeringRate), -1, 1);
            state.routeS = s;
            state.x = pose.x;
            state.z = pose.z;
            state.yaw = yaw;
            state.velocityX = Math.Sin(yaw) * state.speed;
            state.velocityZ = Math.Cos(yaw) * state.speed;
        }

        public DriveState Step(DriveState current, DriveInput input, DriveTraffic traffic)
        {
            var next = current.Clone();
            next.elapsedSeconds += Dt;
            Seconds += Dt;
            if (!Parked && Progress.CanDrive) Drive(next, input, traffic);
            else
            {
                Steering = next.speed = next.velocityX = next.velocityZ = 0;
                if (Phase == AfternoonPhase.Loading && Seconds >= LoadingSeconds) Arrive(next);
                else if (Phase == AfternoonPhase.Boarding && Seconds >= BoardSeconds) Arrive(next);
                else if (Phase == AfternoonPhase.Buckling)
                {
                    if (Belt.Step(Dt, pressed)) Start(AfternoonPhase.Reaction);
                    pressed = false;
                }
                else if (Phase == AfternoonPhase.Reaction && Seconds >= ReactionSeconds) NextBelt();
                else if (Phase == AfternoonPhase.Departing && Seconds >= DepartureSeconds && Progress.CanDrive)
                    Start(AfternoonPhase.Driving);
            }
            return next;
        }

        void Drive(DriveState next, DriveInput input, DriveTraffic traffic)
        {
            var s = next.routeS;
            double gas = DriveMath.Clean(input.throttle, 0, 1);
            double brake = DriveMath.Clean(input.brake, 0, 1);
            if (AtCourt && gas == 0 && brake == 0 && !input.handbrake) released = true;
            if (AtCourt && released && gas > 0) { AtCourt = false; leftCourt = true; }
            double gap = leftCourt ? MetersToStop(s) : court - s;
            double limit = Math.Min(config.topSpeed, route.RecommendedSpeedAt(s));
            // Look through the bend so even full throttle enters it at a safe speed.
            for (int m = 4; m <= 64 && m < gap; m += 4)
            {
                double target = route.RecommendedSpeedAt(s + m);
                limit = Math.Min(limit, Math.Sqrt(target * target + 6 * m));
            }
            if (leftCourt && gap < 32) limit = Math.Min(limit, 4 + Math.Max(0, gap - 18) * .3);
            double stop = gap;
            if (traffic != null)
            {
                foreach (var signal in traffic.Signals)
                {
                    double light = signal.s - s - 12;
                    if (light < -.1 || light > 85) continue;
                    string phase = DriveTraffic.Phase(signal, traffic.ElapsedSeconds);
                    if (phase == "green" || (phase == "amber" && light < next.speed * next.speed / 11 + 2)) continue;
                    stop = Math.Min(stop, Math.Max(0, light));
                }
                foreach (var car in traffic.Vehicles)
                {
                    double ahead = car.s - s;
                    if (ahead <= 0 || ahead > 75 || car.direction < 0 || gap < 18) continue;
                    // Mapped traffic keeps its original lane index at a merge.
                    // Follow the physical lane that DriveTraffic renders here.
                    var road = route.Data.sections[route.PointAtDistance(car.s).sectionIndex];
                    if (road.oneWay && Math.Min(road.lanes - 1, car.lane) != road.lanes / 2) continue;
                    limit = Math.Min(limit, Math.Max(0, car.speed + (ahead - 8) / 1.5));
                }
            }
            limit = Math.Min(limit, Math.Sqrt(6 * Math.Max(0, stop)));
            WaitingForTraffic = limit < .1 && gap > .1;
            double acceleration = input.handbrake ? -config.braking : brake > 0 ? -config.braking * brake
                : gas > 0 ? config.acceleration * gas : -1.8;
            next.speed = Math.Max(0, Math.Min(next.speed + Dt * acceleration, limit));
            double step = Math.Min(next.speed * Dt, Math.Max(0, stop));
            double steer = DriveMath.Clean(input.steer, -1, 1);
            drift += (steer * .52 - drift) * Math.Min(1, step * .32);
            Place(next, s + step);
            if (gap - step > .002) return;
            Place(next, s + gap);
            Steering = next.speed = next.velocityX = next.velocityZ = 0;
            if (!leftCourt) { AtCourt = true; return; }
            switch (Progress.Next.kind)
            {
                case PrologueStopKind.Errand: Start(AfternoonPhase.Loading); break;
                case PrologueStopKind.SchoolPickup: Start(AfternoonPhase.Boarding); break;
                default: Arrive(next); break;
            }
        }
    }
}
