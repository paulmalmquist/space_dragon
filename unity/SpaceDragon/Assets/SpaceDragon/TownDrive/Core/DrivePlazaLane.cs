using System;
using System.Collections.Generic;

namespace SpaceDragon.TownDrive
{
    /// <summary>
    /// Guided driveway in scene metres. Both kerb cuts are on Jog, south of
    /// the barricades. Cross the unused arm east of the police car, then use
    /// two dedicated aisles. The signed road checkpoint never moves.
    /// </summary>
    public sealed class DrivePlazaLane
    {
        public const double OriginX = -604, OriginZ = 344;
        public const double InX = OriginX + DriveParking.VanX, OutX = -613.95;
        public const double InCut = 187.5, OutCut = 161.5;
        public const double InLink = -619.5, OutLink = -623.7;
        private const double East = Math.PI / 2, West = -East;
        private const double Cruise = 7.2, Acceleration = 2.2, Braking = 2.8;
        private struct Sample
        {
            public DrivePose pose;
            public double distance, time, steering;
        }

        private readonly List<Sample> points = new List<Sample>(768);
        public double Duration => points[points.Count - 1].time;
        public bool Connected { get; private set; }

        public DrivePlazaLane(DrivePose road, bool returning, DriveTraffic traffic = null)
        {
            // Free driving can also trigger a visit from the cross street,
            // the wrong side of the median, or with a blocked kerb lane.
            // In those cases join at the apron instead of driving through cars.
            Connected = road.x >= -649.8 && road.x <= -645 && road.z >= 173 && road.z <= 181.2
                && Math.Abs(DriveMath.AngleDelta(road.yaw, 0)) <= .14;
            Build(road, returning);
            if (Connected && traffic != null && Blocked(traffic))
            {
                points.Clear();
                Connected = false;
                Build(road, returning);
            }
            Schedule(returning ? 0 : new DriveParking(0).Speed);
        }

        private bool Blocked(DriveTraffic traffic)
        {
            // Traffic is frozen throughout a visit. Allow for vehicle length
            // and the small interpolation lag on the last road frame.
            foreach (var car in traffic.Vehicles)
            {
                var p = traffic.Pose(car);
                if (p.x < -656 || p.x > -634 || p.z < 155 || p.z > 195) continue;
                foreach (var sample in points)
                {
                    var v = sample.pose;
                    if (v.x < -634 && DriveMath.Hypot(v.x-p.x, v.z-p.z) < 6.1) return true;
                }
            }
            return false;
        }

        private void Build(DrivePose road, bool returning)
        {
            var bay = new DriveParking(0);
            if (!returning)
            {
                if (Connected)
                {
                    Start(road.x, road.z, road.yaw);
                    Curve(-638, InCut, East, (InCut-road.z)*.55, (-638-road.x)*.55);
                }
                else Start(-633, InCut, East);
                Line(-627.5, InCut, East);
                Curve(InLink, 195.5, 0, 4.42, 4.42);
                Line(InLink, 202, 0);
                Curve(InX, 231, 0, 13, 13);
                Line(InX, OriginZ + bay.VanZ, 0);
            }
            else
            {
                // Pull through the open bay, follow the front crosswalk at
                // walking pace, then return south down a separate clear aisle.
                double z = OriginZ + DriveParking.ParkedZ;
                double r = (InX-OutX)*.5;
                Start(InX, z, 0);
                Curve(InX-r, z+r, West, r*.5523, r*.5523, 2.8);
                Curve(OutX, z, -Math.PI, r*.5523, r*.5523, 2.8);
                Line(OutX, 231, -Math.PI);
                Curve(OutLink, 202, -Math.PI, 13, 13);
                Line(OutLink, OutCut+7.5, -Math.PI);
                Curve(OutLink-7.5, OutCut, West, 4.14, 4.14);
                if (Connected)
                {
                    Line(-636, OutCut, West);
                    Curve(road.x, road.z, road.yaw, (-636-road.x)*.55, (road.z-OutCut)*.55);
                }
                else Line(-633, OutCut, West);
            }
        }

        private void Start(double x, double z, double yaw) =>
            points.Add(new Sample {pose=new DrivePose{x=x,z=z,yaw=yaw}});

        private void Line(double x, double z, double yaw)
        {
            var p = points[points.Count-1].pose;
            double arm = DriveMath.Hypot(x-p.x,z-p.z)/3;
            Curve(x,z,yaw,arm,arm);
        }

        // Sample cubic tangents into a distance table once at visit start.
        // At runtime only the two surrounding samples need to be read.
        private void Curve(double x, double z, double yaw, double from, double to, double limit = Cruise)
        {
            var a = points[points.Count-1].pose;
            double bx=a.x+from*Math.Sin(a.yaw), bz=a.z+from*Math.Cos(a.yaw);
            double cx=x-to*Math.Sin(yaw), cz=z-to*Math.Cos(yaw);
            int count = (int)Math.Ceiling((from+to+DriveMath.Hypot(cx-bx,cz-bz))/.32);
            for(int i=1;i<=count;i++)
            {
                double u=(double)i/count, t=1-u;
                double Value(double p,double q,double r,double s) => t*t*t*p + 3*t*t*u*q + 3*t*u*u*r + u*u*u*s;
                double Slope(double p,double q,double r,double s) => t*t*(q-p)+2*t*u*(r-q)+u*u*(s-r);
                var pose = new DrivePose {x=Value(a.x,bx,cx,x),z=Value(a.z,bz,cz,z),
                    yaw=i==count ? yaw : Math.Atan2(Slope(a.x,bx,cx,x),Slope(a.z,bz,cz,z))};
                var prev=points[points.Count-1].pose;
                double ds=DriveMath.Hypot(pose.x-prev.x,pose.z-prev.z);
                double bend=DriveMath.AngleDelta(pose.yaw,prev.yaw)/ds;
                // Bound lateral acceleration even on the first turn out of a
                // different parking position. Three metre wheelbase.
                pose.speed=Math.Min(limit,Math.Sqrt(2.4/Math.Max(.001, Math.Abs(bend))));
                points.Add(new Sample { pose=pose,distance=ds,steering=DriveMath.Clamp(Math.Atan(3*bend)/.42,-1,1) });
            }
        }

        private void Schedule(double endSpeed)
        {
            // Backward braking envelope, then a forward acceleration envelope.
            // End the incoming lap at the exact speed of the existing bay roll.
            for (int i=points.Count-1;i>0;i--)
            {
                var p = points[i];
                p.pose.speed=i==points.Count-1 ? endSpeed : Math.Min(p.pose.speed,
                    Math.Sqrt(Math.Pow(points[i+1].pose.speed,2)+2*Braking*points[i+1].distance));
                points[i]=p;
            }
            for (int i=1;i<points.Count;i++)
            {
                var p=points[i];
                var prev=points[i-1];
                double v=prev.pose.speed;
                p.pose.speed=Math.Min(p.pose.speed,Math.Sqrt(v*v+2*Acceleration*p.distance));
                p.time=prev.time+2*p.distance/(v+p.pose.speed);
                points[i]=p;
            }
        }

        public DrivePose At(double seconds, out double steering)
        {
            double t = DriveMath.Clean(seconds,0,Duration);
            int lo=0,hi=points.Count-1;
            while (lo+1<hi)
            {
                int m=(lo+hi)/2;
                if (points[m].time<=t) lo=m; else hi=m;
            }
            var a=points[lo];var b=points[hi];
            double dt=t-a.time, frac=dt/(b.time-a.time);
            double speed=a.pose.speed+(b.pose.speed-a.pose.speed)*frac;
            double w=DriveMath.Clamp(dt*(a.pose.speed+speed)*.5/b.distance,0,1);
            steering=a.steering+(b.steering-a.steering)*w;
            if (t>=Duration) return b.pose;
            return new DrivePose {x=a.pose.x+(b.pose.x-a.pose.x)*w,z=a.pose.z+(b.pose.z-a.pose.z)*w,
                yaw=a.pose.yaw+DriveMath.AngleDelta(b.pose.yaw,a.pose.yaw)*w,speed=speed};
        }

        // Same profile as the approach mesh. The two raised tables span
        // existing curb and median geometry without editing imported meshes.
        public static double Height(double x, double z)
        {
            if (z < 210)
            {
                if (x < -643) return 0;
                if (x < -640) return .016+.173*(x+643)/3;
                if (x < -634) return .189;
                if (x < -631) return .189-.105*(x+634)/3;
                return .084;
            }
            if (z < 218) return .084+.124*(z-210)/8;
            if (z < 253) return .208;
            return .208*DriveMath.Clamp((256-z)/3,0,1);
        }
    }
}
