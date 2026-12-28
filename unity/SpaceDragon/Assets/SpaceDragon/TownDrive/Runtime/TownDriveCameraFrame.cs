using System;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    // Applied only to flat-screen walking and road chase targets. Never
    // let the camera lag behind the physical driver eye or an authored cut.
    internal struct TownDriveCameraSpring
    {
        private TownDriveCameraFrame current;
        private Vector3 velocity;
        private float pitchRate, yawRate, lensRate;
        private bool ready;

        public TownDriveCameraFrame Follow(TownDriveCameraFrame target, float dt, bool paused, bool cut)
        {
            if (!ready || cut)
            {
                this = default;
                ready = true;
                return current = target;
            }
            if (paused || dt <= 0) return current;
            dt = Mathf.Min(.1f, dt);
            const float settle = .075f;
            current.position = Vector3.SmoothDamp(current.position, target.position, ref velocity, settle, Mathf.Infinity, dt);
            var aim = target.rotation.eulerAngles;
            var prior = current.rotation.eulerAngles;
            float pitch = Mathf.SmoothDampAngle(prior.x, aim.x, ref pitchRate, settle, Mathf.Infinity, dt);
            float yaw = Mathf.SmoothDampAngle(prior.y, aim.y, ref yawRate, settle, Mathf.Infinity, dt);
            current.rotation = Quaternion.Euler(pitch, yaw, 0);
            current.fieldOfView = Mathf.SmoothDamp(current.fieldOfView, target.fieldOfView, ref lensRate, settle, Mathf.Infinity, dt);
            return current;
        }

        // At the front door and the store a player can board without first
        // coming to rest. Fade the last walking lag into the authored motion
        // well before the head ducks under the door frame.
        public TownDriveCameraFrame Board(TownDriveCameraFrame target, float dt, bool paused, float elapsed)
        {
            var result = Follow(target, dt, paused, false);
            float t = Mathf.SmoothStep(0, 1, elapsed / .2f);
            result.position = Vector3.Lerp(result.position, target.position, t);
            result.rotation = Quaternion.Slerp(result.rotation, target.rotation, t);
            result.fieldOfView = Mathf.Lerp(result.fieldOfView, target.fieldOfView, t);
            return result;
        }
    }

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
