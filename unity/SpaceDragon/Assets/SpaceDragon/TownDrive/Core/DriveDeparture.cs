using System;

namespace SpaceDragon.TownDrive
{
    public enum DeparturePhase { Walking, Boarding, Driveway, Street }

    /// <summary>Optional first-person route. The hall, path and driveway share
    /// road coordinates. Each tick consumes semantic input, never camera transforms.
    /// Crossing the threshold, seating and joining the mapped lane are continuous.</summary>
    public sealed class DriveDeparture
    {
        public const double VanX = 7, VanZ = -24.34, DoorX = 13.34, EntryZ = -11;
        public static readonly double VanYaw = Math.Atan2(-21.15, 2);
        public const double Threshold = 19.8 - DoorX;
        public const double SeatDuration = 2.6, JoinS = 17.8;
        private const double Corner = 1.38, A = 19.8 - 11.48;
        private const double B = A + Corner * Math.PI / 2, C = B + 12.50;
        private const double D = C + Corner * Math.PI / 2;
        public const double WalkLength = D + 2.11;
        private const double Dt = DriveSimulation.StepSeconds;
        private readonly DriveRoute route;
        private readonly DrivePoint bend, tangent;
        private readonly RouteSample join;
        private readonly double straight;
        private readonly double[] arc = new double[33];
        private double pace, crossPace, travelled;
        private bool waitingForPedals;
        public double Distance { get; private set; }
        public double Side { get; private set; }
        public double FootTravel { get; private set; }
        public double Stride => DriveMath.Hypot(pace, crossPace);
        public double Door { get; private set; }
        public bool Opening { get; private set; }
        public bool AtDoor => Phase == DeparturePhase.Walking && Math.Abs(Distance - Threshold) < 2.05 && !Opening;
        public bool AtVan => Phase == DeparturePhase.Walking && WalkLength - Distance < 1.15;
        public double SeatTime { get; private set; }
        public double DriverDoor => Ease(.08, .75, SeatTime) * (1 - Ease(1.78, 2.34, SeatTime));
        public double WheelTurn { get; private set; }
        public DeparturePhase Phase { get; private set; }
        public bool OnFoot => Phase == DeparturePhase.Walking || Phase == DeparturePhase.Boarding;
        public bool WaitingForPedals => waitingForPedals;

        public DriveDeparture(DriveRoute route)
        {
            this.route = route ?? throw new ArgumentNullException(nameof(route));
            join = route.LanePoseAt(JoinS);
            // Intersect the drive centre and lane tangents. Equal offsets from
            // the intersection give a symmetric, tangent-continuous left bend.
            double dx = Math.Sin(VanYaw), dz = Math.Cos(VanYaw);
            double ex = Math.Sin(join.yaw), ez = Math.Cos(join.yaw);
            double lead = ((join.x - VanX) * dz - (join.z - VanZ) * dx) / (ex * dz - ez * dx);
            tangent = new DrivePoint { x = join.x - lead * ex, z = join.z - lead * ez };
            bend = new DrivePoint { x = tangent.x - lead * dx, z = tangent.z - lead * dz };
            straight = DriveMath.Hypot(bend.x - VanX, bend.z - VanZ);
            if (!DriveMath.Finite(lead) || lead < 1 || lead > 8 || straight < 6 || straight > 21)
                throw new ArgumentException("Home lane no longer lines up with the driveway.", nameof(route));
            var previous = Curve(0);
            for (int i = 1; i < arc.Length; i++)
            {
                var p = Curve((double)i / (arc.Length - 1));
                arc[i] = arc[i - 1] + DriveMath.Hypot(p.x - previous.x, p.z - previous.z);
                previous = p;
            }
        }

        private static double Ease(double a, double b, double v)
        {
            double u = DriveMath.Clamp((v - a) / (b - a), 0, 1);
            return u * u * (3 - 2 * u);
        }

        // Straight hall followed by two round corners. The second corner goes
        // behind the tailgate, never through the van or the swing of its door.
        public DrivePose Walker()
        {
            double s = Distance, x, z, yaw;
            if (s < A) { x = 19.8 - s; z = EntryZ; yaw = -Math.PI / 2; }
            else if (s < B)
            {
                double turn = (s - A) / Corner;
                x = 11.48 - Corner * Math.Sin(turn); z = EntryZ - Corner * (1 - Math.Cos(turn));
                yaw = -Math.PI / 2 - turn;
            }
            else if (s < C) { x = 10.10 + .57 * Ease(B + 6, C - 1, s); z = EntryZ - Corner - (s - B); yaw = -Math.PI; }
            else if (s < D)
            {
                double turn = (s - C) / Corner;
                x = 10.67 - Corner * (1 - Math.Cos(turn)); z = EntryZ - Corner - 12.5 - Corner * Math.Sin(turn);
                yaw = -Math.PI + turn;
            }
            else { x = 9.29 - (s - D); z = EntryZ - 2 * Corner - 12.5; yaw = -Math.PI / 2; }
            x += Side * Math.Cos(yaw); z -= Side * Math.Sin(yaw);
            // Turn to face the handle as the player comes round the rear bumper.
            yaw += (-.18 - yaw) * Ease(D - .4, WalkLength, s);
            return new DrivePose { x = x, z = z, yaw = yaw, speed = Stride };
        }

        // Restrict the rise to the porch, even when the path swings
        // back towards the house to round the rear of the vehicle.
        public static double Floor(double x, double z) => .083 + .167 * Ease(10.3, 10.79, x) * Ease(-12.55, -11.8, z);

        public bool Use()
        {
            if (AtDoor) { Opening = true; return true; }
            if (!AtVan) return false;
            Phase = DeparturePhase.Boarding;
            pace = crossPace = 0;
            return true;
        }

        private void Walk(DriveInput input)
        {
            if (Math.Abs(Distance - Threshold) > 3.2) Opening = false;
            Door = DriveMath.Clamp(Door + Dt * (Opening ? 1.8 : -1.35), 0, 1);
            double axis = DriveMath.Clean(input.throttle - input.brake, -1, 1);
            double target = axis * (axis < 0 ? 1.42 : 2.07);
            pace += (target - pace) * .22;
            crossPace += (DriveMath.Clean(input.steer, -1, 1) * 1.38 - crossPace) * .20;
            double next = Distance + pace * Dt;
            if (Door < .91)
            {
                // The leaf swings outward. Returning players must wait clear of its tip.
                if (Distance < Threshold) next = Math.Min(next, Threshold - .57);
                else next = Math.Max(next, Threshold + 1.61);
            }
            next = DriveMath.Clamp(next, 0, WalkLength);
            double lateral = DriveMath.Clamp(Side + crossPace * Dt, -.31, .31);
            FootTravel += DriveMath.Hypot(next - Distance, lateral - Side);
            pace = (next - Distance) / Dt;
            crossPace = (lateral - Side) / Dt;
            Distance = next; Side = lateral;
        }

        private DrivePose Curve(double t)
        {
            double q = 1 - t;
            return new DrivePose {
                x = q * q * bend.x + 2 * t * q * tangent.x + t * t * join.x,
                z = q * q * bend.z + 2 * t * q * tangent.z + t * t * join.z,
                yaw = Math.Atan2(q * (tangent.x - bend.x) + t * (join.x - tangent.x),
                                 q * (tangent.z - bend.z) + t * (join.z - tangent.z))
            };
        }

        public DriveState Park(DriveState state)
        {
            var next = state.Clone();
            next.x = VanX; next.z = VanZ; next.yaw = VanYaw; next.routeS = 0;
            next.speed = next.velocityX = next.velocityZ = next.stuckSeconds = next.bonkSeconds = 0;
            return next;
        }

        public DriveState Step(DriveState current, DriveInput input)
        {
            if (input.paused || Phase == DeparturePhase.Street) return current;
            var next = current.Clone();
            next.elapsedSeconds += Dt;
            if (Phase == DeparturePhase.Walking) Walk(input);
            else if (Phase == DeparturePhase.Boarding)
            {
                SeatTime = Math.Min(SeatDuration, SeatTime + Dt);
                if (SeatTime >= SeatDuration)
                {
                    waitingForPedals = input.throttle > 0 || input.brake > 0 || input.handbrake;
                    Phase = DeparturePhase.Driveway;
                }
            }
            else
            {
                // The court has no through traffic. Follow the driveway at
                // walking speed until aligned, then yield to the normal solver.
                if (waitingForPedals)
                {
                    waitingForPedals = input.throttle > 0 || input.brake > 0 || input.handbrake;
                    return next;
                }
                double gas = DriveMath.Clean(input.throttle, 0, 1);
                double brake = DriveMath.Clean(input.brake, 0, 1);
                double a = input.handbrake ? -7 : brake > 0 ? -5 * brake : gas > 0 ? gas * 2.35 : -1.8;
                next.speed = DriveMath.Clamp(current.speed + a * Dt, 0, 3.45);
                travelled += next.speed * Dt;
                var pose = new DrivePose { x = VanX + Math.Sin(VanYaw) * travelled,
                    z = VanZ + Math.Cos(VanYaw) * travelled, yaw = VanYaw };
                if (travelled >= straight)
                {
                    double distance = travelled - straight;
                    int i = 1;
                    while (i < arc.Length - 1 && arc[i] < distance) i++;
                    double u = DriveMath.Clamp((distance - arc[i - 1]) / (arc[i] - arc[i - 1]), 0, 1);
                    pose = Curve((i - 1 + u) / (arc.Length - 1));
                    double extent = arc[arc.Length - 1];
                    WheelTurn = -.67 * Ease(0, .7, distance) * (1 - Ease(extent - 1.1, extent, distance));
                    if (distance >= arc[arc.Length - 1]) Phase = DeparturePhase.Street;
                }
                next.x = pose.x; next.z = pose.z; next.yaw = pose.yaw;
                next.velocityX = Math.Sin(pose.yaw) * next.speed; next.velocityZ = Math.Cos(pose.yaw) * next.speed;
                next.routeS = Phase == DeparturePhase.Street ? JoinS : route.Nearest(pose.x, pose.z, 0).s;
            }
            return next;
        }
    }
}
