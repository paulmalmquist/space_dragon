using System;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public struct TownDriveCameraFrame
    {
        public Vector3 position;
        public Quaternion rotation;
        public float fieldOfView;
        public static readonly Vector3 DriverEye = new Vector3((float)DriveParking.SeatX, (float)DriveParking.SeatY, (float)DriveParking.SeatZ);
        public static TownDriveCameraFrame At(DrivePose pose,bool cabin,double lookYaw,double framedSpeed,DriveChase chase=default)
        {
            var origin=new Vector3((float)pose.x,0,(float)pose.z);
            var heading=Quaternion.Euler(0,(float)(pose.yaw*Mathf.Rad2Deg),0);
            var looking=heading*Quaternion.Euler(0,(float)(lookYaw*Mathf.Rad2Deg),0);
            if(cabin)return new TownDriveCameraFrame{position=origin+heading*DriverEye,rotation=looking,fieldOfView=64.17f};
            var position=origin+looking*new Vector3(0,(float)(3.55+chase.Rise),(float)(-8.2-framedSpeed*1.4-chase.Pullback));
            var target = origin + heading * new Vector3((float)chase.AimX, 1.05f, (float)(2.3 - chase.Shorten));
            return new TownDriveCameraFrame{position=position,rotation=Quaternion.LookRotation(target-position,Vector3.up),fieldOfView=(float)((.88+framedSpeed*.08)*Mathf.Rad2Deg)};
        }
    }
}
