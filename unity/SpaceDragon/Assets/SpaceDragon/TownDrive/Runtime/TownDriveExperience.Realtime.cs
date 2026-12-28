#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Unlike -journeySmoke, this feeds the usual Update path once per rendered
        // frame. Do not sample the fixed-step movie or take synchronous screenshots.
        private IEnumerator<DriveInput> realtimeJourney;
        private bool realtimeDone, offlineJourney;
        private double realtimeAge;

        private void ReadJourneyPedals()
        {
            controls = default;
            lookInput = 0;
            if (realtimeDone) return;
            if (session.Paused)
            {
                Debug.Log("[Phase0Town] Resuming after a focus pause");
                Resume();
                return;
            }
            try
            {
                if (offlineJourney && realtimeAge == 0) OfflineFilm.Begin();
                realtimeAge += Math.Min(lastFrameSeconds, .1f);
                Verify(realtimeAge < (session.Afternoon == null ? 460 : 900), "Town Drive journey timeout.");
                if (realtimeJourney.MoveNext())
                {
                    controls = realtimeJourney.Current;
                    return;
                }
                if (offlineJourney) OfflineFilm.Complete();
                else Debug.Log("[Phase0Town] PASS journey");
            }
            catch (Exception error)
            {
                Debug.LogError($"[Phase0Town] FAIL t={realtimeAge:F2} s={session.State.routeS:F2} {error}");
                if (offlineJourney) OfflineFilm.Fail("Town Drive journey failed.");
            }
            realtimeDone = true;
            if (!offlineJourney) Debug.Log("[P0] DONE");
        }

        private void FilmMark(string name)
        {
            if (offlineJourney) OfflineFilm.Mark(name);
        }

        private IEnumerable<DriveInput> RealTimeTrip()
        {
            var forward = new DriveInput { throttle = 1 };
            var path = session.Departure;
            Verify(path != null && !session.Find.Found, "Fresh departure unavailable.");
            FilmMark("hall");
            // Neutral releases the restart latch, just as the player releasing W would.
            while (realtimeAge < .8) yield return default;
            Debug.Log("[P0] READY");
            Debug.Log("[P0] SEGMENT walk");
            while (!path.AtDoor) yield return forward;
            Verify(session.Interact(), "Front door did not open.");
            FilmMark("front-door");
            while (!path.AtVan) yield return forward;
            Verify(session.Interact(), "Van unavailable.");
            FilmMark("boarding");
            Debug.Log("[P0] SEGMENT boarding");
            while (path.SeatTime < 1.15) yield return forward;
            Verify(cockpit.Ready && !cockpit.Lit, "Parked dashboard did not start dark.");
            while (path.Phase == DeparturePhase.Boarding) yield return forward;
            Verify(path.WaitingForPedals && cockpit.Lit && cabin, "Driver controls did not come online.");
            while (path.WaitingForPedals) yield return default;
            Debug.Log("[P0] SEGMENT driving");
            bool stopped = false, street = false, recording = true, showedSteering = false;
            string checkpoint = session.State.checkpointId;
            while (!session.Guide.Arrived)
            {
                Verify(session.State.bonkSeconds <= 0, "Road contact.");
                bool release = session.Guide.WaitingForRelease;
                if (!street && path.Phase == DeparturePhase.Street)
                {
                    street = true;
                    FilmMark("street");
                }
                if (!stopped && release)
                {
                    stopped = true;
                    FilmMark("stop-sign");
                }
                double metres = session.State.routeS;
                if (offlineJourney && recording != TownDriveRoadFilm.Include(metres))
                {
                    recording = !recording;
                    if (recording) OfflineFilm.Resume();
                    else OfflineFilm.Pause();
                }
                // The spring must actually move the wheel in a retained cabin shot.
                if (offlineJourney && recording && !showedSteering && cabin && steeringWheel != null &&
                    DrivePresentation.SpringSteering && Math.Abs(visualSteerVelocity) > .01 && Math.Abs(visualSteer) > .01)
                {
                    showedSteering = true;
                    FilmMark("spring-steering");
                }
                if (checkpoint != session.State.checkpointId)
                {
                    checkpoint = session.State.checkpointId;
                    Verify(recording, "Checkpoint would be outside the recorded road.");
                    if (checkpoint == "leg-1") FilmMark("leg-one");
                    if (checkpoint == "leg-2") FilmMark("leg-two");
                }
                bool chase = metres >= 92 && metres < (offlineJourney ? 470 : 323);
                if (path.Phase == DeparturePhase.Street && cabin == chase) CycleCamera();
                yield return release ? default : forward;
            }
            Verify(recording && street && stopped && session.CanVisit && session.State.checkpointId == "leg-2", "Missed stop or checkpoint.");
            Verify(!offlineJourney || showedSteering, "Missing spring steering in the recorded drive.");
            var road = session.State.Clone();
            Debug.Log("[P0] SEGMENT transition");
            Verify(ParkAtStore() && session.LotConnected, "Missing guided lane.");
            FilmMark("store");
            while (session.ArrivalSeconds < .25) yield return default;
            Debug.Log("[P0] SEGMENT turnIn");
            while (!session.OnStoreWalk) yield return default;
            Debug.Log("[P0] SEGMENT nursery");
            FilmMark("nursery");
            var garden = session.Garden;
            while (garden.Z < 31.4) yield return forward;
            Verify(garden.Close && !session.Find.Found, "Unreachable shelf or automatic pickup.");
            double wait = realtimeAge + 1.3;
            while (realtimeAge < wait) yield return default;
            UseGarden();
            Verify(garden.Collected && session.Find.Saved && checkStore.writes == 1, "Find was not saved once.");
            FilmMark("pickup");
            Debug.Log("[P0] SEGMENT recovered");
            while (garden.Time - garden.FoundAt < 1.8) yield return default;
            UseGarden();
            Verify(garden.Returning, "Return prompt did not start the walk.");
            FilmMark("walk-back");
            Debug.Log("[P0] SEGMENT walkBack");
            while (!garden.AtVan)
            {
                // A focus pause cancels the assisted walk. Use the normal forward
                // control to finish the journey if that happens, as a player can.
                yield return garden.Automatic ? default : forward;
            }
            Debug.Log("[P0] SEGMENT reboarding");
            UseGarden();
            Verify(session.Reboarding && session.LotConnected, "Missing guided exit.");
            FilmMark("reboarding");
            while (session.Garden != null) yield return default;
            // The normal Update path invokes LeaveStore when ReadyForRoad is reached.
            Verify(session.State.x == road.x && session.State.z == road.z && session.State.yaw == road.yaw &&
                session.State.elapsedSeconds == road.elapsedSeconds && session.State.speed == 0 &&
                session.State.checkpointId == road.checkpointId && checkStore.writes == 1, "Incorrect return to Jog Road.");
            FilmMark("returned");
            Debug.Log("[P0] SEGMENT returned");
            wait = realtimeAge + 1.5;
            while (realtimeAge < wait) yield return default;
        }
    }
}
#endif
