using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Local z=0 is the garden gate. Park on the forecourt beyond the
        // mapped street boundary. Never move the checkpoint or its road clock.
        private static readonly Vector3 GardenOrigin = new Vector3((float)DrivePlazaLane.OriginX, 0, (float)DrivePlazaLane.OriginZ);
        private Transform gardenRoot;
        private TownDriveStorefront storefront;
        private TownDriveNursery nursery;
        private TownDriveGardenSound gardenSound;
        private bool returnCabin, exteriorActive;
        private float gardenPan, gardenPitch, returnFade;
        private float lotPan, lotPitch;
        private double LotSeconds => session.Reboarding ? session.BoardSeconds - TownDriveSession.BoardDuration : session.ArrivalSeconds;
        private string storeError;
        private GUIStyle searchHeadline, searchDetail;

        private void BuildStorefront()
        {
            if (session.Afternoon != null) return;
            gardenRoot = new GameObject("Home Depot · Jog and Lantana").transform;
            gardenRoot.SetParent(transform, false);
            gardenRoot.position = GardenOrigin;
            storefront = new TownDriveStorefront(gardenRoot);
            storefront.Show(false);
        }

        private void UpdateStorefront()
        {
            if (storefront == null) return;
            double dx = renderedPose.x - GardenOrigin.x, dz = renderedPose.z - GardenOrigin.z;
            // The sign and parked cars extend toward Jog beyond the building.
            // Include those bounds, the chase offset and the camera far plane.
            bool near = session.Garden != null || dx * dx + dz * dz < 740 * 740;
            if (near == exteriorActive) return;
            storefront.Show(near);
            exteriorActive = near;
        }

        // The geometry and mono clip buffers are independent of the visit.
        // Keep them inactive until ParkAtStore accepts the normal interaction.
        private void PrepareGarden()
        {
            if (nursery == null)
            {
                nursery = new TownDriveNursery(gardenRoot);
                surfaces?.Apply(gardenRoot);
            }
            if (gardenSound == null) gardenSound = new TownDriveGardenSound(driveCamera.transform, gardenRoot);
        }

        private bool ParkAtStore()
        {
            if (!session.CanVisit) return false;
            try
            {
                if (driverHinge == null) driverHinge = new TownDriveVanHinge(playerRoot);
                PrepareGarden();
                if (!session.VisitGarden()) return false;
                storeError = null;
                returnCabin = cabin;
                gardenPitch = gardenPan = lotPan = lotPitch = returnFade = 0;
                ReleaseInput();
                nursery.Show(true);
                departureSound?.Tick(null, 0, true, cabin, 0);
                cabin = true;
                ApplyCabinVisibility();
                Render(0, true);
                RequestSnapshot();
                return true;
            }
            catch (Exception exception)
            {
                if (session.Garden != null) LeaveStore();
                storeError = "Could not open the garden center";
                Debug.LogException(exception, this);
                return false;
            }
        }

        private void LeaveStore()
        {
            bool continuous = session.ReadyForRoad && session.LotConnected;
            // Pause / Escape can also call LeaveStore. Only the full walk back,
            // reboarding and drive out count towards the story.
            bool returned = StoryReady && session.ReadyForRoad && session.Garden.Collected && session.Garden.AtVan;
            if (!session.ReturnToVan()) return;
            gardenSound?.Stop();
            OnCheckpointChanged(session.State);
            if (returned)
            {
                returnPending = true;
                FlushStory();
            }
            nursery?.Show(false);
            driverHinge?.Pose(0);
            cabin = returnCabin;
            ApplyCabinVisibility();
            ReleaseInput();
            visualSteer = visualSteerVelocity = 0;
            returnFade = continuous ? 0 : 1;
            Render(0, true);
            RequestSnapshot();
        }

        private void UseGarden()
        {
            if (session.Interact()) ReleaseInput();
            RequestSnapshot();
        }

        private void GardenLook(Keyboard keys)
        {
            if (session.Paused || !(session.LotDrive || session.OnStoreWalk)) return;
            var mouse = Mouse.current;
            int look = TownDriveInputLatch.LookAxis(keys.qKey.isPressed, keys.eKey.isPressed);
            float dt = Mathf.Min(.1f, lastFrameSeconds);
            if (session.LotDrive)
            {
                if (mouse != null && mouse.leftButton.isPressed)
                {
                    var delta = mouse.delta.ReadValue();
                    lotPan = Mathf.Clamp(lotPan + delta.x * .115f, -87, 87);
                    lotPitch = Mathf.Clamp(lotPitch - delta.y * .115f, -37, 38);
                }
                else
                {
                    float blend = 1 - Mathf.Exp(-5 * dt);
                    lotPan = Mathf.Lerp(lotPan, look * 78, blend);
                    lotPitch = Mathf.Lerp(lotPitch, 0, blend);
                }
                return;
            }
            if (mouse != null && mouse.leftButton.isPressed)
            {
                Vector2 motion = mouse.delta.ReadValue();
                gardenPan = Mathf.Clamp(gardenPan + motion.x * .115f, -160, 160);
                gardenPitch = Mathf.Clamp(gardenPitch - motion.y * .115f, -55, 52);
            }
            else if (look != 0)
                gardenPan = Mathf.Clamp(gardenPan + look * 100 * dt, -160, 160);
            else if (session.Garden.Walking || session.Garden.Close || (session.Garden.Returning && session.Garden.ReturnTurn < 1))
            {
                float w = 1 - Mathf.Exp(-3.4f * dt);
                gardenPan = Mathf.Lerp(gardenPan, 0, w);
                gardenPitch = Mathf.Lerp(gardenPitch, 0, w);
            }
        }

        private TownDriveCameraFrame GardenFrame(float dt)
        {
            DriveGarden search = session.Garden;
            float t = (float)displayedParkingTime;
            // Both guided lanes use the live van's driver eye. The approach
            // hands the final metres to the existing door and foot animation.
            if (session.LotDrive)
            {
                driverHinge.Pose(0);
                if (!cabin) { cabin = true; ApplyCabinVisibility(); }
                if (session.Reboarding) gardenSound.Stop();
                float duration = (float)(session.Reboarding ? session.ExitDuration : session.ApproachDuration);
                float look = Ramp(0, .85f, (float)LotSeconds) * Ramp(0, 1.25f, duration - (float)LotSeconds);
                var basis = steadyCamera ? Quaternion.Euler(0,(float)displayedLot.yaw*Mathf.Rad2Deg,0) : playerRoot.rotation;
                return new TownDriveCameraFrame {
                    position = playerRoot.TransformPoint(TownDriveCameraFrame.DriverEye),
                    rotation = basis * Quaternion.Euler(lotPitch * look, lotPan * look, 0),
                    fieldOfView = 64.17f
                };
            }
            var arrival = displayedParking;
            driverHinge.Pose(arrival.Door);
            bool inside = t < 3.28f;
            if (cabin != inside) { cabin = inside; ApplyCabinVisibility(); }
            nursery.Pose(search.Time, search.Distance, search.Collected, search.FoundAt);
            float stride = steadyCamera || !search.Walking ? 0 : (float)search.Stride * Mathf.PI;
            var foot = new Vector3((float)search.X, 1.62f + .014f * Mathf.Sin(2 * stride), (float)search.Z);
            var eye = session.OnStoreWalk ? foot :
                new Vector3((float)arrival.EyeX, (float)arrival.EyeY, (float)arrival.EyeZ);
            float turn = (float)arrival.Turn;
            float focus = (float)search.Focus;
            if (search.Collected)
            {
                float sinceFind = (float)(search.Time - search.FoundAt);
                // When the player turns back promptly, carry the gaze from
                // the shelf into the right turn instead of swinging left first.
                if (search.Returning) sinceFind = Mathf.Min(sinceFind, (float)search.DelayBeforeReturn);
                focus *= 1 - Ramp(1, 2.2f, sinceFind);
                if (search.Returning) focus *= 1 - (float)search.ReturnTurn;
            }
            var fragment = new Vector3((float)DriveGarden.FragmentX, (float)DriveGarden.FragmentY, (float)DriveGarden.FragmentZ);
            var direction = fragment - eye;
            // Aim at the object, including when approaching the shelf from
            // either edge. Retain the player's own offset while inspecting it.
            float yaw = Mathf.Atan2(direction.x, Mathf.Max(.06f, direction.z)) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(-direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            // Turn right from the shelf, then face the actual driver's door as
            // it comes into view. Ease the last look offset out before sitting.
            float heading = -82 * turn + yaw * focus;
            float pan = gardenPan, tilt = gardenPitch;
            if (search.Returning)
            {
                float toVan = (float)search.ReturnTurn;
                float nearVan = Ramp(-5, (float)DriveGarden.StartZ, (float)search.Z);
                heading += (180 - 33 * nearVan) * toVan;
                if (session.Reboarding)
                {
                    float climb = Ramp(0, 1.1f, (float)session.BoardSeconds);
                    heading = Mathf.Lerp(147, 87, climb) * Ramp(2.16f, 2.91f, t);
                    pan *= 1 - climb;
                    tilt *= 1 - climb;
                }
            }
            var frame = new TownDriveCameraFrame {
                position = GardenOrigin + eye,
                rotation = Quaternion.Euler(7 * turn + Mathf.Lerp(3 * Ramp(2.2f, 3.6f, t), pitch, focus) + tilt,
                    heading + pan, 0),
                fieldOfView = steadyCamera ? 64.17f : Mathf.Lerp(64.17f, 69, Ramp(2.8f, 4.5f, t)) - 5 * focus
            };
            gardenSound.Tick(eye.z, search.Distance, search.Stride, search.Collected, session.Paused, dt, session.ParkingSeconds, session.Reboarding);
            return frame;
        }

        private static void Shade(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawJourney()
        {
            if (session.Paused) return;
            DriveGarden garden = session.Garden;
            DriveJourneyGuide guide = session.Guide;
            if (garden == null && (session.Departure != null || session.AtHome)) return;
            if (searchHeadline == null)
            {
                searchHeadline = new GUIStyle(bodyStyle) {fontSize=19, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter};
                searchDetail = new GUIStyle(bodyStyle) {alignment=TextAnchor.MiddleCenter};
            }
            float w = Mathf.Min(492, Screen.width - 26), x = (Screen.width - w) * .5f;
            var hud = new TownDriveHudLayout(Screen.width, Screen.height, TownDriveHudLayout.HasNotice(save.Status));
            bool tight = garden == null && hud.Compact;
            float y = garden != null ? Screen.height - 106 : hud.RoadTop;
            float height = garden != null ? 78 : hud.RoadHeight;
            string title, hint;
            bool button = false;
            float signal = 0;
            if (garden != null)
            {
                if (!session.OnStoreWalk)
                {
                    if (session.LotDrive)
                    {
                        if (LotSeconds > 4.5) return;
                        title = session.Reboarding ? "Returning to Jog Road" : "Turning into Home Depot";
                        hint = "Guided drive   ·   Drag to look   ·   Esc to skip to road";
                    }
                    else
                    {
                        title = session.Reboarding ? "Getting back in the van" : session.ParkingSeconds < 2.1 ? "Parking at Home Depot" : "Getting out of the van";
                        hint = "Garden center";
                    }
                }
                else
                {
                    title = garden.Hint;
                    hint = garden.Automatic ? "Space / F to stop · W / S to walk"
                        : garden.Returning
                        ? (garden.AtVan ? "Space or F to get in" : "W to walk   ·   Space to follow the path")
                        : garden.Collected
                        ? (session.Find.Saved ? "Saved on this device" : "Saved for this session") + (garden.CanBeginReturn ? "   ·   Space to walk back" : "")
                        : garden.Close ? "Space or F to collect" : "W / S walk    A / D step aside    Drag to look    Space to follow";
                    if (garden.PreviouslyFound && !garden.Collected && !garden.Automatic && garden.Z < 0) hint = "Piece already found   ·   Replay the search with W";
                    if (inputLatch.WaitingForRelease && !garden.Automatic && !garden.Close && !garden.Collected)
                        hint = "Release held keys, then press W to walk";
                    signal = (float)garden.Signal;
                    button = !garden.Collected || garden.CanBeginReturn || garden.Returning;
                    if (GUI.Button(new Rect(16, 18, 174, 32), "Skip to road  ·  Esc")) { LeaveStore(); return; }
                }
            }
            else if (session.CanVisit)
            {
                title = storeError ?? "Park at Home Depot   ·   F";
                hint = session.Find.Found ? "Piece found   ·   Replay the garden walk" : "Follow the signal into the garden center";
                button = true;
            }
            else if (DriveGuidance.GuideActive(session.State, guide))
            {
                if (guide.AtStop && !guide.WaitingForTraffic)
                {
                    title = guide.WaitingForRelease ? "Stop sign · Release pedals" : "Look both ways   ·   Press W";
                    hint = "Right onto Green Island Boulevard";
                }
                else if (guide.WaitingForTraffic)
                {
                    bool reverse = TownDriveHudLayout.Reversing(renderedPose.speed);
                    title = reverse ? "Traffic ahead" : "Waiting for a safe gap";
                    hint = reverse ? "Check behind the van" : "Hold W to continue when clear";
                }
                else if (session.ByStore) { title = "Home Depot ahead"; hint = "Slow to a stop for the garden center"; }
                else return;
            }
            else if (session.ByStore) { title = "Home Depot ahead"; hint = "Stop to visit the garden center"; }
            else return;
            Shade(new Rect(x,y,w,height),new Color(.026f,.084f,.105f,.94f));
            Shade(new Rect(x,y,4,height),new Color(1,.52f,.15f));
            if (garden == null && hud.SideBySide)
            {
                // Keep a strip of road visible between the navigator and a save notice.
                float half = (w - 22) * .5f;
                var action = new Rect(x + 8, y + 3, half, 32);
                if (button)
                {
                    if (GUI.Button(action, storeError == null ? "Park · F" : "Retry parking · F")) ParkAtStore();
                }
                else FitHudLabel(action, title, searchHeadline, 13);
                FitHudLabel(new Rect(x + 14 + half, y + 2, half, 34), hint, searchDetail, 12);
                return;
            }
            float titleY = y + (tight ? 3 : 6), titleHeight = tight ? 28 : 34;
            if (button)
            {
                if (GUI.Button(new Rect(x+12,titleY,w-24,titleHeight), title))
                {
                    if (garden == null) ParkAtStore();
                    else UseGarden();
                }
            }
            else FitHudLabel(new Rect(x+10,titleY,w-20,titleHeight), title, searchHeadline, tight ? 15 : 19);
            FitHudLabel(new Rect(x+8,titleY+titleHeight+1,w-16,tight ? 24 : 33),hint,searchDetail,tight ? 12 : 14);
            if (signal > 0) Shade(new Rect(x,y+75,w*signal,3),new Color(.79f,.56f,1));
        }

        private void DrawTransition()
        {
            // A free-drive stop beyond the turn or a blocked street joins
            // at the apron. Never fade a connected trip at the kerb or bay.
            float fade = returnFade;
            if (session.Garden != null)
            {
                if (session.LotConnected) return;
                double remaining = TownDriveSession.BoardDuration + session.ExitDuration - session.BoardSeconds;
                fade = 1 - Ramp(.04f, .56f, (float)(session.Reboarding ? remaining : session.ArrivalSeconds));
            }
            if (fade > .001f) Shade(new Rect(0,0,Screen.width,Screen.height),new Color(.01f,.018f,.023f,fade));
        }
    }
}
