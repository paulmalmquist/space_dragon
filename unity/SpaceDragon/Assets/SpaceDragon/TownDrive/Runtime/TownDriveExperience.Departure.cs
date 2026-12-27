using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        private TownDriveEntryHall entry;
        private TownDriveVanHinge driverHinge;
        private TownDriveDepartureSound departureSound;
        private bool leftHome, oldCabin;
        private float footPan,footPitch;
        private string departureError;
        private GUIStyle walkPrompt,walkDetail;

        /// <summary>Begin at home. Quick drive retains the road-only start.</summary>
        public void WalkFromHome()
        {
            if (!ready || !session.AtHome) return;
            try
            {
                if (entry == null)
                {
                    entry = new TownDriveEntryHall(transform);
                    surfaces?.Apply(transform.Find("TownDrive.EntryHall"));
                }
                if(driverHinge==null)driverHinge=new TownDriveVanHinge(playerRoot);
                if(departureSound==null)departureSound=new TownDriveDepartureSound(playerRoot,driveCamera.transform);
                oldCabin=cabin;
                if (!session.WalkFromHome())return;
                leftHome=true;
                entry.Show(true);
                ResetWalkView();
                departureError=null;
            }
            catch(Exception e)
            {
                QuickDrive();
                departureError="The walk could not open. Quick drive is available.";
                Debug.LogException(e,this);
            }
        }

        private void ResetWalkView()
        {
            ReleaseInput();
            visualSteer=visualSteerVelocity=footPan=footPitch=0;
            cabin=false;
            confirmFreshStart=false;
            ApplyCabinVisibility();
            departureSound.Start();
            Render(0,true);
            RequestSnapshot();
        }

        public void QuickDrive()
        {
            if(!ready||session.Departure==null)return;
            session.QuickDrive();
            entry?.Show(false);
            driverHinge?.Pose(0);
            departureSound?.Stop();
            leftHome=false;
            cabin=oldCabin;
            ApplyCabinVisibility();
            ReleaseInput();
            Render(0,true);
            RequestSnapshot();
        }

        private void WalkInput(Keyboard keyboard)
        {
            if(session.Paused)return;
            var path=session.Departure;
            if(path==null)
            {
                if(session.Afternoon == null && session.AtHome && keyboard.enterKey.wasPressedThisFrame)WalkFromHome();
                return;
            }
            if(path.Phase!=DeparturePhase.Walking)return;
            if(keyboard.spaceKey.wasPressedThisFrame||keyboard.fKey.wasPressedThisFrame)session.Interact();
            var mouse=Mouse.current;
            if(mouse!=null && mouse.leftButton.isPressed)
            {
                var delta=mouse.delta.ReadValue();
                footPan=Mathf.Clamp(footPan+delta.x*.12f,-116,116);
                footPitch=Mathf.Clamp(footPitch-delta.y*.12f,-50,48);
            }
            else if(controls.throttle>0||controls.brake>0)
            {
                float t=1-Mathf.Exp(-4*Mathf.Min(.1f,lastFrameSeconds));
                footPan=Mathf.Lerp(footPan,0,t);footPitch=Mathf.Lerp(footPitch,0,t);
            }
        }

        private static float Ramp(float from,float to,float t)
            => Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));

        private TownDriveCameraFrame WalkCamera(DriveDeparture path,TownDriveCameraFrame seat)
        {
            var body=path.Walker();
            float time=(float)path.SeatTime;
            float cycle=(float)(path.FootTravel*Math.PI/.68);
            float stride=steadyCamera ? 0 : Mathf.Min(1,(float)path.Stride*.54f);
            var eye=new Vector3((float)body.x,1.61f+(float)DriveDeparture.Floor(body.x,body.z)
                +Mathf.Sin(cycle*2)*.014f*stride,(float)body.z);
            float approach=Ramp((float)DriveDeparture.WalkLength-2.1f,(float)DriveDeparture.WalkLength,(float)path.Distance);
            float pitch=4.8f+approach*13f+footPitch;
            float yaw=(float)(body.yaw+lookYaw)*Mathf.Rad2Deg+footPan;
            var look=Quaternion.Euler(pitch,yaw,0);
            if(path.Phase==DeparturePhase.Walking)
                return new TownDriveCameraFrame{position=eye,rotation=look,fieldOfView=steadyCamera ? seat.fieldOfView : 69};
            // Step aft of the door sweep, turn into the opening below the
            // headliner, sit and settle at the existing local driver eye.
            var head=playerRoot.InverseTransformPoint(eye);
            var open=new Vector3(-1.87f,1.62f,-.32f);
            var duck=new Vector3(-1.22f,1.36f,.42f);
            head=Vector3.Lerp(head,open,Ramp(0,.57f,time));
            head=Vector3.Lerp(head,duck,Ramp(.54f,1.14f,time));
            head=Vector3.Lerp(head,TownDriveCameraFrame.DriverEye,Ramp(1.11f,1.86f,time));
            var aim=Quaternion.Euler(11,(float)DriveDeparture.VanYaw*Mathf.Rad2Deg+81,0);
            var turn=Quaternion.Slerp(look,aim,Ramp(0,.7f,time));
            return new TownDriveCameraFrame
            {
                position=playerRoot.TransformPoint(head),
                rotation=Quaternion.Slerp(turn,seat.rotation,Ramp(.84f,1.99f,time)),
                fieldOfView=steadyCamera ? seat.fieldOfView : Mathf.Lerp(69,seat.fieldOfView,Ramp(.65f,1.86f,time))
            };
        }

        private void DepartureFrame(ref TownDriveCameraFrame frame,float dt)
        {
            if(!leftHome)return;
            var path=session.Departure;
            if(path!=null)
            {
                entry.Pose(path.Door);
                driverHinge.Pose(path.DriverDoor);
                if (path.OnFoot)
                {
                    bool inCabin=path.SeatTime>=.82;
                    if(cabin!=inCabin){cabin=inCabin;ApplyCabinVisibility();}
                    var seat=TownDriveCameraFrame.At(renderedPose,true,lookYaw,0);
                    frame=WalkCamera(path,seat);
                }
            }
            else if(entry!=null)
            {
                // Keep the same house on the return approach, cull it out of range.
                double dx=renderedPose.x-18,dz=renderedPose.z+15;
                entry.SetNear(dx*dx+dz*dz);
            }
            departureSound.Tick(path,renderedPose.speed,session.Paused,cabin,dt);
        }

        private void DrawDeparture(DriveDeparture path)
        {
            if(path==null)
            {
                if(!session.Paused&&session.AtHome)
                {
                    var hud = new TownDriveHudLayout(Screen.width, Screen.height, TownDriveHudLayout.HasNotice(save.Status));
                    float width = Mathf.Min(304, Screen.width - 24), x = (Screen.width - width) * .5f;
                    if (hud.Compact)
                        Shade(new Rect(x - 4, hud.HomeTop, width + 8, hud.RoadHeight), new Color(.025f, .063f, .09f, .93f));
                    if (hud.SideBySide)
                    {
                        if (GUI.Button(new Rect(x, hud.HomeTop + 4, 166, 30), "Walk · Enter")) WalkFromHome();
                        FitHudLabel(new Rect(x + 172, hud.HomeTop, width - 172, 38),
                            departureError == null ? "Quick drive · W" : "Walk unavailable · W to drive", bodyStyle, 13);
                        bodyStyle.fontSize = 14;
                        return;
                    }
                    if (GUI.Button(new Rect(x, hud.HomeTop + (hud.Compact ? 3 : 0), width, hud.Compact ? 28 : 34), "Walk from home  ·  Enter"))
                        WalkFromHome();
                    string detailText = departureError ?? "Quick drive  ·  W";
                    if (hud.Compact && departureError != null) detailText = "Walk unavailable · W to drive";
                    FitHudLabel(new Rect(x, hud.HomeTop + 34, width, 24), detailText, bodyStyle, 14);
                    bodyStyle.fontSize = 14;
                }
                return;
            }
            if(session.Paused)return;
            if(walkPrompt==null)
            {
                walkPrompt=new GUIStyle(bodyStyle){fontStyle=FontStyle.Bold,fontSize=19,alignment=TextAnchor.MiddleCenter};
                walkDetail=new GUIStyle(bodyStyle){alignment=TextAnchor.MiddleCenter};
            }
            string prompt,detail;
            bool use=path.AtDoor||path.AtVan;
            if(path.Phase==DeparturePhase.Driveway)
            {
                prompt=path.WaitingForPedals?"Release the pedals":"Ease onto the street";
                detail="W gas    S brake    Follow the route to Home Depot";
            }
            else if(path.Phase==DeparturePhase.Boarding)
            {
                prompt=path.SeatTime<1.6?"Getting in":"Buckling up";
                detail="The van will wait for you";
            }
            else
            {
                prompt=path.AtVan?"Get in the van  ·  Space":path.AtDoor?"Open front door  ·  Space":
                    path.Distance<DriveDeparture.Threshold?"Walk to the front door":"Follow the walk around the van";
                detail="W / S walk    A / D step aside    Drag to look    R restart";
            }
            float w=Mathf.Min(476,Screen.width-24),x0=(Screen.width-w)*.5f,y=Screen.height-103;
            var old=GUI.color;
            GUI.color=new Color(.025f,.063f,.09f,.93f);
            GUI.DrawTexture(new Rect(x0,y,w,82),Texture2D.whiteTexture);
            GUI.color=old;
            if(use)
            {
                if(GUI.Button(new Rect(x0+12,y+8,w-24,35),prompt))session.Interact();
            }
            else FitHudLabel(new Rect(x0+10,y+8,w-20,35),prompt,walkPrompt,19);
            if (w < 400)
            {
                if (path.Phase == DeparturePhase.Driveway) detail = "W gas · S brake · Follow the route";
                else if (path.Phase != DeparturePhase.Boarding) detail = "W/S walk · A/D step · Drag to look · R reset";
            }
            FitHudLabel(new Rect(x0+10,y+44,w-20,31),detail,walkDetail,14);
        }
    }
}
