using System;
using System.Collections.Generic;

namespace SpaceDragon.TownDrive
{
    /// <summary>
    /// Optional steering and speed assistance for the trip to the garden center.
    /// Only supplies pedal and steering input to the normal fixed-step simulation.
    /// Progress, collision response, grip and checkpoints still come from the van.
    /// </summary>
    public sealed class DriveJourneyGuide
    {
        private readonly DriveSimulation simulation;
        private readonly DriveConfig config;
        private readonly DriveRoute route;
        private readonly double firstStop;
        private bool leftStop;

        public bool Enabled { get; set; } = true;
        public bool WaitingForRelease { get; private set; }
        public bool AtStop { get; private set; }
        public bool WaitingForTraffic { get; private set; }
        public bool Arrived { get; private set; }
        public double ArrivalS { get; }
        public double Steering { get; private set; }

        public DriveJourneyGuide(DriveSimulation simulation, DriveConfig config)
        {
            this.simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            route = simulation.Route;
            var first = Array.Find(route.Data.turns, turn => turn.id == "starpass-green-island");
            var store = Array.Find(route.Data.turns, turn => turn.id == "jog-lantana");
            if (first == null || store == null)
                throw new ArgumentException("The garden trip needs the Starpass and Jog intersections.", nameof(simulation));
            firstStop = first.approachS;
            ArrivalS = store.approachS - 16;
        }

        public DriveState Step(DriveState state, DriveInput input, DriveTraffic traffic, IReadOnlyList<DriveObstacle> obstacles)
        {
            if (input.paused) return state;
            Steering = DriveMath.Clean(input.steer, -1, 1);
            WaitingForTraffic = false;
            // A completed lap can still start a practice walk from home.
            // DriveSimulation preserves that lap without awarding it again.
            if (!Enabled || state.routeS > ArrivalS + 8 ||
                !DriveMath.Finite(state.routeS) || !DriveMath.Finite(state.speed))
            {
                AtStop = WaitingForRelease = Arrived = false;
                return simulation.Step(state, input, config, obstacles);
            }

            double gas = DriveMath.Clean(input.throttle, 0, 1);
            double brake = DriveMath.Clean(input.brake, 0, 1);
            // Require one neutral tick at the sign, then a deliberate press.
            bool neutral = gas == 0 && brake == 0 && !input.handbrake;
            // A stuck van can respawn at home without replacing this guide.
            // Re-arm on the approach, keeping a margin around the stop line
            // so a deliberate restart from the sign stays cleared.
            if (state.routeS < firstStop - 2) leftStop = false;
            else if (state.routeS > firstStop + 2) leftStop = true;
            if (AtStop && neutral) WaitingForRelease = false;
            if (AtStop && !WaitingForRelease && gas > 0 && brake == 0 && !input.handbrake)
            {
                WaitingForTraffic = MergingTraffic(traffic);
                if (!WaitingForTraffic) { AtStop = false; leftStop = true; }
            }

            double speed = Math.Max(0, state.speed);
            double gap = (leftStop ? ArrivalS : firstStop) - state.routeS;
            double target = Math.Min(RoadLimit(state.routeS), StopLimit(gap, speed, leftStop ? 3.2 : 7));
            if (AtStop || Arrived) target = 0;
            if (traffic != null)
            {
                double limit = TrafficLimit(state, traffic);
                if (limit < target && limit < .4) WaitingForTraffic = true;
                target = Math.Min(target, limit);
            }

            // Only trim the requested throttle. Coasting must never become
            // acceleration, even when a queue moves off or a light changes.
            if (target <= .05 && speed > 0) brake = 1;
            else if (speed > target) brake = Math.Max(brake, Math.Min(1, (speed - target) / (config.braking * DriveSimulation.StepSeconds)));
            if (brake > 0 || input.handbrake || speed >= target) gas = 0;
            else gas = Math.Min(gas, (target - speed) / (config.acceleration * DriveSimulation.StepSeconds));
            // Hold a stop with S in guided mode. Switching the guide off
            // returns the ordinary manual brake / reverse controls.
            if (state.speed <= 0) brake = 0;
            if (Steering == 0 && state.speed >= 0) Steering = FollowLane(state);
            var guided = new DriveInput { steer = Steering, throttle = gas, brake = brake, handbrake = input.handbrake };
            // Avoid adding the ordinary gentle steering a second time. Preserve
            // the user's setting through checkpoint writes and manual driving.
            var source = state;
            if (state.assist) { source = state.Clone(); source.assist = false; }
            var next = simulation.Step(source, guided, config, obstacles);
            next.assist = state.assist;
            if (next.speed == 0 && gap <= .07)
            {
                if (leftStop) Arrived = true;
                else if (!AtStop) AtStop = WaitingForRelease = true;
            }
            return next;
        }

        private double StopLimit(double gap, double speed, double deceleration)
        {
            // Reserve space for the grip filter to dissipate the last velocity.
            double remaining = gap - speed / config.grip;
            return remaining <= .04 ? 0 : Math.Sqrt(2 * deceleration * remaining);
        }

        private double RoadLimit(double s)
        {
            double limit = Math.Min(config.assistTopSpeed, route.RecommendedSpeedAt(s));
            // The inbound gate has a narrow S-bend that is not a named turn.
            double gate = route.Data.gateS - s;
            if (gate > 0 && gate < 36)
                limit = Math.Min(limit, Math.Sqrt(4.5 * 4.5 + 6 * Math.Max(0, gate - 23)));
            foreach (var turn in route.Data.turns)
            {
                if (turn.approachS > s + 55 || turn.exitS + 2 < s) continue;
                double corner = Math.Sqrt(3.4 * turn.radius);
                double run = Math.Max(0, turn.approachS - s - 3);
                limit = Math.Min(limit, Math.Sqrt(corner * corner + 6 * run));
            }
            return limit;
        }

        // Right turn onto an active road. The traffic loop bypasses the court
        // via the bridge, so a passing vehicle's routeS can be near the lap end.
        private bool MergingTraffic(DriveTraffic traffic)
        {
            if (traffic == null) return false;
            foreach (var vehicle in traffic.Vehicles)
            {
                if (vehicle.direction < 0) continue;
                var bridge = route.Data.trafficBridge;
                if (vehicle.s >= bridge.fromS || vehicle.s < bridge.toS) return true;
            }
            return false;
        }

        private double TrafficLimit(DriveState state, DriveTraffic traffic)
        {
            double limit = double.PositiveInfinity;
            // Match DriveTraffic's 12 m setback and amber decision (5.5 m/s²).
            foreach (var signal in traffic.Signals)
            {
                double gap = signal.s - state.routeS - 12;
                if (gap < -1 || gap > 65) continue;
                string phase = DriveTraffic.Phase(signal, traffic.ElapsedSeconds);
                if (phase == "green") continue;
                if (phase == "amber" && gap < state.speed * state.speed / 11 + 2) continue;
                limit = Math.Min(limit, StopLimit(gap, state.speed, 3.4));
            }
            foreach (var vehicle in traffic.Vehicles)
            {
                double distance = vehicle.s - state.routeS;
                if (vehicle.direction < 0 || distance <= 0 || distance > 65) continue;
                double lateral = vehicle.lane == 0 ? 0 : LaneSeparation(traffic.Pose(vehicle));
                if (lateral > 2.7) continue;
                double gap = distance - 8;
                if (gap < .3 && vehicle.speed < .1) return 0;
                limit = Math.Min(limit, Math.Max(0, vehicle.speed + gap / 1.5));
                double safe = Math.Sqrt(vehicle.speed * vehicle.speed + 7 * Math.Max(0, gap - state.speed / config.grip));
                limit = Math.Min(limit, safe);
            }
            return limit;
        }

        private double LaneSeparation(RouteSample p)
        {
            var center = Lane(p.s);
            return DriveMath.Hypot(center.x - p.x, center.z - p.z);
        }

        // Smooth the offset across the median opening instead of abruptly
        // pulling across a lane at the first divided-road sample.
        private RouteSample Lane(double s)
        {
            var p = route.PointAtDistance(s);
            var before = route.PointAtDistance(s - 1.5);
            var after = route.PointAtDistance(s + 1.5);
            double yaw = Math.Atan2(after.x - before.x, after.z - before.z);
            var sections = route.Data.sections;
            double offset = DriveRoute.LaneOffset(sections[p.sectionIndex]);
            for (int i = 1; i < sections.Length; i++)
            {
                double delta = s - sections[i].startS;
                if (Math.Abs(delta) > 12) continue;
                double t = (delta + 12) / 24;
                double a = DriveRoute.LaneOffset(sections[i - 1]), b = DriveRoute.LaneOffset(sections[i]);
                offset = a + (b - a) * t * t * (3 - 2 * t);
                break;
            }
            p.x += Math.Cos(yaw) * offset;
            p.z -= Math.Sin(yaw) * offset;
            return p;
        }

        private double FollowLane(DriveState state)
        {
            // Pure pursuit in the driver's horizontal plane. Compensate for
            // speed-sensitive steering and the low-speed steering ramp.
            double speed = state.speed;
            var target = Lane(state.routeS + 2.9 + speed * .4);
            double dx = target.x - state.x, dz = target.z - state.z;
            double lateral = dx * Math.Cos(state.yaw) - dz * Math.Sin(state.yaw);
            double curvature = 2 * lateral / Math.Max(1, dx * dx + dz * dz);
            double sensitivity = 1 - (1 - config.highSpeedSteering) * DriveMath.Clamp(speed / config.topSpeed, 0, 1);
            return DriveMath.Clamp(Math.Max(3, speed) * curvature / (config.steeringRate * sensitivity), -1, 1);
        }
    }
}
