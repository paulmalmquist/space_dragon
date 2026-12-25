#if DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN && !UNITY_EDITOR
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
        private bool realtimeDone;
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
                controls = inputLatch.Filter(default);
                return;
            }
            realtimeAge += Math.Min(lastFrameSeconds, .1f);
            try
            {
                Verify(realtimeAge < 460, "Timed out before returning to Jog Road.");
                if (realtimeJourney.MoveNext())
                {
                    controls = inputLatch.Filter(realtimeJourney.Current);
                    return;
                }
                Debug.Log("[Phase0Town] PASS journey");
            }
            catch (Exception error)
            {
                Debug.LogError($"[Phase0Town] FAIL t={realtimeAge:F2} s={session.State.routeS:F2} {error}");
            }
            realtimeDone = true;
            Debug.Log("[P0] DONE");
        }

        private IEnumerable<DriveInput> RealTimeTrip()
        {
            var forward = new DriveInput { throttle = 1 };
            var path = session.Departure;
            Verify(path != null && !session.Find.Found, "Fresh departure unavailable.");
            // Neutral releases the restart latch, just as the player releasing W would.
            while (realtimeAge < .8) yield return default;
            Debug.Log("[P0] READY");
            Debug.Log("[P0] SEGMENT walk");
            while (!path.AtDoor) yield return forward;
            Verify(session.Interact(), "Front door did not open.");
            while (!path.AtVan) yield return forward;
            Verify(session.Interact(), "Van unavailable.");
            Debug.Log("[P0] SEGMENT boarding");
            while (path.SeatTime < 1.15) yield return forward;
            Verify(cockpit.Ready && !cockpit.Lit, "Parked dashboard did not start dark.");
            while (path.Phase == DeparturePhase.Boarding) yield return forward;
            Verify(path.WaitingForPedals && cockpit.Lit && cabin, "Driver controls did not come online.");
            while (path.WaitingForPedals) yield return default;
            Debug.Log("[P0] SEGMENT driving");
            bool stopped = false;
            while (!session.Guide.Arrived)
            {
                Verify(session.State.bonkSeconds <= 0, "Road contact.");
                bool release = session.Guide.WaitingForRelease;
                stopped |= release;
                bool chase = session.State.routeS >= 92 && session.State.routeS < 323;
                if (path.Phase == DeparturePhase.Street && cabin == chase) CycleCamera();
                yield return release ? default : forward;
            }
            Verify(stopped && session.CanVisit && session.State.checkpointId == "leg-2", "Missed stop or checkpoint.");
            var road = session.State.Clone();
            Debug.Log("[P0] SEGMENT transition");
            Verify(ParkAtStore() && session.LotConnected, "Missing guided lane.");
            while (session.ArrivalSeconds < .25) yield return default;
            Debug.Log("[P0] SEGMENT turnIn");
            while (!session.OnStoreWalk) yield return default;
            Debug.Log("[P0] SEGMENT nursery");
            var garden = session.Garden;
            while (garden.Z < 31.4) yield return forward;
            Verify(garden.Close && !session.Find.Found, "Unreachable shelf or automatic pickup.");
            double wait = realtimeAge + 1.3;
            while (realtimeAge < wait) yield return default;
            UseGarden();
            Verify(garden.Collected && session.Find.Saved && checkStore.writes == 1, "Find was not saved once.");
            Debug.Log("[P0] SEGMENT recovered");
            while (garden.Time - garden.FoundAt < 1.8) yield return default;
            UseGarden();
            Verify(garden.Returning, "Return prompt did not start the walk.");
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
            while (session.Garden != null) yield return default;
            // The normal Update path invokes LeaveStore when ReadyForRoad is reached.
            Verify(session.State.x == road.x && session.State.z == road.z && session.State.yaw == road.yaw &&
                session.State.elapsedSeconds == road.elapsedSeconds && session.State.speed == 0 &&
                session.State.checkpointId == road.checkpointId && checkStore.writes == 1, "Incorrect return to Jog Road.");
            Debug.Log("[P0] SEGMENT returned");
            wait = realtimeAge + 1.5;
            while (realtimeAge < wait) yield return default;
        }
    }
}
#endif
