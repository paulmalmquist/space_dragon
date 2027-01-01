using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>
    /// A separate comparison camera in Editor/Development builds. Its pose is
    /// supplied from the four recorded video targets. It cannot move the player,
    /// advance time, award checkpoints or write a save.
    /// </summary>
    public sealed partial class TownDriveExperience
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Serializable] private sealed class ReviewCameraPose
        {
            public string id;
            public float routeS,x,z,height,yawDegrees,pitchDegrees,rollDegrees,verticalFov,aspect;
        }
        private Camera reviewCamera;
        private bool reviewOriginalCameraEnabled;
        private string reviewCameraId;
        private readonly Dictionary<Renderer,bool> reviewOriginalRendering = new Dictionary<Renderer,bool>();
#endif

        private bool ReviewCameraActive
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return reviewCamera!=null&&reviewCamera.enabled;
#else
                return false;
#endif
            }
        }

        public void SetReviewCamera(string json)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!ready)return;
            var pose=JsonUtility.FromJson<ReviewCameraPose>(json);
            if(pose==null||string.IsNullOrWhiteSpace(pose.id))throw new ArgumentException("A named reference camera pose is required.");
            foreach(float value in new[]{pose.routeS,pose.x,pose.z,pose.height,pose.yawDegrees,pose.pitchDegrees,pose.rollDegrees,pose.verticalFov,pose.aspect})
                if(float.IsNaN(value)||float.IsInfinity(value))throw new ArgumentException("Reference camera values must be finite.");
            if(pose.routeS<0||pose.routeS>175||pose.height<.65f||pose.height>3.5f||pose.verticalFov<10||pose.verticalFov>105||pose.aspect<.5f||pose.aspect>2.5f)
                throw new ArgumentOutOfRangeException(nameof(json),"Reference camera is limited to the approved slice and plausible film framing.");
            var routePoint=session.Simulation.Route.PointAtDistance(pose.routeS);
            if(Math.Pow(pose.x-routePoint.x,2)+Math.Pow(pose.z-routePoint.z,2)>15*15)
                throw new ArgumentOutOfRangeException(nameof(json),"Reference camera must stay near its recorded slice road position.");

            if(reviewCamera==null)
            {
                // Clone the camera's rendering options, including owned URP post
                // processing. The original camera continues to receive its normal
                // presentation pose/FOV, but does not render during comparison.
                var cameraObject=Instantiate(driveCamera.gameObject,transform);
                cameraObject.name="TownDrive.ReviewOnly.Camera";
                cameraObject.tag="Untagged";
                cameraObject.hideFlags=HideFlags.DontSave;
                reviewCamera=cameraObject.GetComponent<Camera>();
                foreach(var listener in cameraObject.GetComponents<AudioListener>())
                {listener.enabled=false;Destroy(listener);}
                reviewOriginalCameraEnabled=driveCamera.enabled;
                foreach(var renderer in playerRoot.GetComponentsInChildren<Renderer>(true))
                {reviewOriginalRendering.Add(renderer,renderer.forceRenderingOff);renderer.forceRenderingOff=true;}
                driveCamera.enabled=false;
            }
            reviewCameraId=pose.id;
            reviewCamera.transform.SetPositionAndRotation(new Vector3(pose.x,pose.height,pose.z),Quaternion.Euler(pose.pitchDegrees,pose.yawDegrees,pose.rollDegrees));
            reviewCamera.fieldOfView=pose.verticalFov;
            reviewCamera.aspect=pose.aspect;
            reviewCamera.enabled=true;
            RequestSnapshot();
#endif
        }

        public void StopReviewCamera()
        {
            ReleaseReviewCamera();
            RequestSnapshot();
        }

        private void ReleaseReviewCamera()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(reviewCamera==null)return;
            reviewCamera.enabled=false;
            if(driveCamera!=null)driveCamera.enabled=reviewOriginalCameraEnabled;
            foreach(var original in reviewOriginalRendering)
                if(original.Key!=null)original.Key.forceRenderingOff=original.Value;
            reviewOriginalRendering.Clear();
            Destroy(reviewCamera.gameObject);
            reviewCamera=null;
            reviewCameraId=null;
#endif
        }

        private void WriteReviewCameraSnapshot(TownDriveSnapshot result)
        {
            if(driveCamera!=null)
            {result.playerCameraEuler=driveCamera.transform.eulerAngles;result.playerCameraFieldOfView=driveCamera.fieldOfView;result.playerCameraEnabled=driveCamera.enabled;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            result.reviewCameraSupported=true;
            result.reviewCameraActive=ReviewCameraActive;
            result.reviewCameraId=reviewCameraId;
            foreach(var original in reviewOriginalRendering)
                if(original.Key!=null&&original.Key.forceRenderingOff)result.reviewHiddenPlayerRenderers++;
            // Optional presentation telemetry avoids adding a weather dependency
            // to the unchanged-v004 comparison build. No feature state is written.
            var weather=GameObject.Find("TownDrive.Weather");
            if(weather!=null)foreach(var behaviour in weather.GetComponents<MonoBehaviour>())
                if(behaviour!=null&&behaviour.GetType().Name=="TownDriveWeatherState")
                    result.reviewWeatherState=behaviour.GetType().GetMethod("FeatureStateJson",Type.EmptyTypes)?.Invoke(behaviour,null) as string;
            var enclosure=GameObject.Find("TownDrive.SliceArt.Enclosure");
            if(enclosure!=null)foreach(var behaviour in enclosure.GetComponents<MonoBehaviour>())
                if(behaviour!=null&&behaviour.GetType().Name=="TownDriveSlicePresentation")
                    result.reviewArtState=behaviour.GetType().GetMethod("FeatureStateJson",Type.EmptyTypes)?.Invoke(behaviour,null) as string;
            if(reviewCamera!=null)
            {
                result.reviewCameraPosition=reviewCamera.transform.position;
                result.reviewCameraEuler=reviewCamera.transform.eulerAngles;
                result.reviewCameraFieldOfView=reviewCamera.fieldOfView;
                result.reviewCameraAspect=reviewCamera.aspect;
            }
#endif
        }
    }
}
