using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // The standalone Windows launcher opts in. The existing campaign
        // journey, lab, ECHO recording and v001 comparison keep their slots.
        private bool PrologueRequested => storyStore == null
            && (Asked("-townPrologue") ||
                string.Equals(Environment.GetEnvironmentVariable("SD_TOWN_MAP"), "v002", StringComparison.OrdinalIgnoreCase))
            && !string.Equals(Environment.GetEnvironmentVariable("SD_TOWN_MAP"), "v001", StringComparison.OrdinalIgnoreCase);

        // The web player has no command line to read.
        private static bool Asked(string option)
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            return Array.IndexOf(Environment.GetCommandLineArgs(), option) >= 0;
#else
            return false;
#endif
        }

        private TownDriveAfternoonView afternoonView;
        private ITownDrivePreferences afternoonSlot;
        private int savedStops = -1, savedBelts = -1;
        private bool writeDelayed;
        private string lastWritten;

        private void OpenAfternoon(RouteCheckpoint[] stops, ITownDrivePreferences preferences)
        {
            afternoonSlot = preferences;
            try
            {
                lastWritten = preferences.Read(DriveAfternoon.SaveKey);
                if (!string.IsNullOrEmpty(lastWritten) && !lastWritten.StartsWith("v1|", StringComparison.Ordinal))
                    afternoonSlot = null;
            }
            catch (Exception) { afternoonSlot = null; }
            session.StartAfternoon(stops, lastWritten);
            afternoonView = new TownDriveAfternoonView(transform, session.Afternoon, stops);
        }

        private void SaveAfternoon()
        {
            if (afternoonSlot == null) return;
            var progress = session.Afternoon.Progress;
            int count = 0;
            for (int i = 0; i < progress.Aboard.Count; ++i)
                if (progress.Belt(progress.Aboard[i]).state == BeltState.Latched) ++count;
            if (!writeDelayed && progress.StopIndex == savedStops && count == savedBelts) return;
            if (writeDelayed && Time.frameCount % 120 != 0 && !session.Paused) return;
            try
            {
                var key = DriveAfternoon.SaveKey;
                string data = progress.Save();
                if (lastWritten != afternoonSlot.Read(key)) { afternoonSlot = null; return; }
                if (lastWritten != data)
                {
                    afternoonSlot.Write(key, data);
                    lastWritten = data;
                }
                afternoonSlot.Flush();
                savedStops = progress.StopIndex;
                savedBelts = count;
                writeDelayed = false;
            }
            catch (Exception) { writeDelayed = true; }
        }

        private void NextApproach()
        {
            if (session.Afternoon.Phase == AfternoonPhase.Home)
            {
                session.StartAfternoon(session.Data.route.prologueStops, null);
                SaveAfternoon();
                WalkFromHome();
                return;
            }
            if (!session.SkipToApproach()) return;
            chase = default;
            visualSteer = visualSteerVelocity = framedSpeed = 0;
            Render(0, true);
        }

        private void DrawAfternoon()
        {
            if (session.Paused)
            {
                Shade(new Rect(0, 0, Screen.width, Screen.height), new Color(.01f, .04f, .06f, .6f));
                var button = new Rect(Screen.width * .5f - 90, Screen.height * .5f - 22, 180, 44);
                if (GUI.Button(button, "Resume")) Resume();
                return;
            }
            afternoonView.Draw(session);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Same semantic actions as W, F and Enter. Traverse the whole first
        // leg. Use the player's approach shortcut for the other long legs.
        private IEnumerable<DriveInput> AfternoonTrip()
        {
            var gas = new DriveInput { throttle = 1 };
            var path = session.Departure;
            var run = session.Afternoon;
            Verify(path != null && run != null && !session.Find.Found, "Missing fresh afternoon.");
            Verify(afternoonView.HasVoice, "Missing local guidance. Prepare TownDriveGuide before building.");
            FilmMark("afternoon");
            FilmMark("hall");
            while (realtimeAge < .8) yield return default;
            Debug.Log("[P0] READY");
            Debug.Log("[P0] SEGMENT walk");
            while (!path.AtDoor) yield return gas;
            Verify(session.Interact(), "Front door did not open.");
            FilmMark("front-door");
            while (!path.AtVan) yield return gas;
            Verify(session.Interact(), "Van unavailable.");
            FilmMark("boarding");
            Debug.Log("[P0] SEGMENT boarding");
            while (path.Phase == DeparturePhase.Boarding) yield return gas;
            while (path.WaitingForPedals) yield return default;
            while (session.Departure != null) yield return gas;
            FilmMark("street");
            Debug.Log("[P0] SEGMENT driving");
            while (!run.AtCourt) yield return gas;
            FilmMark("stop-sign");
            while (run.WaitingForRelease) yield return default;
            double resume = realtimeAge;
            bool recording = true, showedSteering = false;
            int skipped = -1, latched = 0;
            var previous = AfternoonPhase.Driving;
            string[] visits = { "groceries", "soil", "girls", "boy", "home" };
            while (true)
            {
                if (offlineJourney && recording && !showedSteering && cabin && steeringWheel != null &&
                    DrivePresentation.SpringSteering && Math.Abs(visualSteerVelocity) > .01 && Math.Abs(visualSteer) > .01)
                {
                    showedSteering = true;
                    FilmMark("spring-steering");
                }
                if (run.Phase != previous)
                {
                    previous = run.Phase;
                    switch (run.Phase)
                    {
                        case AfternoonPhase.Loading:
                        case AfternoonPhase.Boarding:
                        case AfternoonPhase.Home:
                            Verify(recording && session.State.speed == 0, "Missed parking bay.");
                            FilmMark(visits[run.ParkedAt]);
                            Debug.Log("[P0] SEGMENT " + visits[run.ParkedAt]);
                            break;
                        case AfternoonPhase.Reaction:
                            Verify(!run.Belt.assisted && run.Belt.state == BeltState.Latched, "Missing manual latch.");
                            FilmMark("click-" + (++latched));
                            break;
                        case AfternoonPhase.Driving:
                            Debug.Log("[P0] SEGMENT driving");
                            break;
                    }
                }
                if (run.Phase == AfternoonPhase.Home) break;
                if (!run.Progress.CanDrive) Verify(session.State.speed == 0 && run.Parked, "Belt lock failed.");
                if (run.Phase == AfternoonPhase.Buckling && run.Belt.elapsed >= 2 && Math.Abs(run.Belt.Tongue - .5) < .06)
                    Verify(session.Interact(), "Missed belt action.");
                if (run.CanSkip(session.State.routeS) && skipped != run.Stop && run.Seconds > 8.5)
                {
                    skipped = run.Stop;
                    NextApproach();
                }
                if (offlineJourney)
                {
                    bool visible = run.IncludeInFilm(session.State.routeS, realtimeAge - resume);
                    if (recording != visible)
                    {
                        if (visible) OfflineFilm.Resume(); else OfflineFilm.Pause();
                        recording = visible;
                    }
                }
                yield return gas;
            }
            Verify(!offlineJourney || showedSteering, "Missing spring steering in the recorded drive.");
            Verify(latched == 3 && run.Progress.StopIndex == 5 && run.Progress.CanDrive && session.State.completed
                && !session.Find.Found && checkStore.writes == 0
                && checkStore.Read(DriveAfternoon.SaveKey) == run.Progress.Save(), "Incomplete afternoon or story slot modified.");
            double until = realtimeAge + 4;
            while (realtimeAge < until) yield return default;
            Debug.Log("[TownAfternoon] PASS 5 stops, 3 manual buckles, home");
        }
#endif
    }
}
