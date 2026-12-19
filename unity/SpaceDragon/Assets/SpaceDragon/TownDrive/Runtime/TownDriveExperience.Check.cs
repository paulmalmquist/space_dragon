using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
#if DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN
        // Opt-in native rehearsal. All movement goes through the same input
        // model, session and presentation code. No player save is touched.
        private sealed class CheckStore : ITownDrivePreferences
        {
            private readonly Dictionary<string, string> values = new Dictionary<string, string>();
            public int writes;
            public string Read(string key) => values.TryGetValue(key, out var text) ? text : null;
            public void Write(string key, string value)
            {
                values[key] = value;
                if (key == DriveGardenSave.Key) writes++;
            }
            public void Flush() { }
        }
        [Serializable] private sealed class JourneyReport
        {
            public bool success;
            public int ticks;
            public double parkedDistance;
            public string[] visited;
            public string unityVersion;
            public string device;
        }
        private CheckStore checkStore;
        private bool CheckingJourney => checkStore != null;
        private string evidencePath;
        private ITownDrivePreferences JourneyPreferences()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-journeySmoke") < 0) return new TownDrivePlayerPreferences();
            checkStore = new CheckStore();
            Application.runInBackground = true;
            int index = Array.IndexOf(args, "-journeyArtifacts");
            if (index < 0 || index + 1 >= args.Length || !Directory.Exists(args[index + 1]))
                throw new ArgumentException("A fresh journey evidence directory is required.");
            evidencePath = args[index + 1];
            return checkStore;
        }

        private void StartJourneyCheck()
        {
            if (CheckingJourney) StartCoroutine(RunJourneyCheck());
        }

        private static void Verify(bool valid, string detail)
        {
            if (!valid) throw new InvalidOperationException(detail);
        }

        private void Photo(string name)
        {
            // Called only after WaitForEndOfFrame on the visible player.
            var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            try
            {
                frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0, false);
                frame.Apply(false);
                var pixels = frame.GetPixels32();
                int lit = 0, dark = 0;
                for (int i = 0; i < pixels.Length; i += 89)
                {
                    var c = pixels[i];
                    if (c.r + c.g + c.b > 310) lit++;
                    if (c.r + c.g + c.b < 280) dark++;
                }
                Verify(lit > 15 && dark > 15, "Empty camera at " + name);
                WriteEvidence(name + ".png", frame.EncodeToPNG());
            }
            finally { Destroy(frame); }
        }

        private void WriteEvidence(string name, byte[] bytes)
        {
            using (var stream = File.Open(Path.Combine(evidencePath, name), FileMode.CreateNew, FileAccess.Write))
                stream.Write(bytes, 0, bytes.Length);
        }

        private IEnumerator RunJourneyCheck()
        {
            var run = Rehearse();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception e)
                {
                    Debug.LogError("SPACE_DRAGON_JOURNEY_SMOKE_FAIL " + e);
                    Application.Quit(1);
                    yield break;
                }
                if (!more) break;
                yield return run.Current;
            }
            Debug.Log("SPACE_DRAGON_JOURNEY_SMOKE_OK");
            Application.Quit(0);
        }

        private void CheckFrame(bool forward)
        {
            controls = new DriveInput { throttle = forward ? 1 : 0 };
            session.Advance(.05, controls);
            Verify(session.State.bonkSeconds <= 0, "Contact at " + session.State.routeS);
            Render(.05);
        }

        private IEnumerator Rehearse()
        {
            var endFrame = new WaitForEndOfFrame();
            Verify(session.Departure != null && !session.Find.Found, "A fresh hall start was expected.");
            yield return endFrame;
            Photo("hall");
            bool opened = false, gotIn = false, boardingPhoto = false, released = false, stopped = false, road = false;
            for (int frame = 0; frame < 5500 && !session.Guide.Arrived; frame++)
            {
                bool gas = true;
                var path = session.Departure;
                if (path != null)
                {
                    if (path.AtDoor && !opened) { opened = session.Interact(); }
                    else if (path.AtVan && !gotIn) { gotIn = session.Interact(); }
                    if (path.Phase == DeparturePhase.Boarding && path.SeatTime > .73 && !boardingPhoto)
                    {
                        yield return endFrame;
                        Photo("boarding");
                        boardingPhoto = true;
                    }
                    if (path.Phase == DeparturePhase.Driveway && path.WaitingForPedals)
                    {
                        Verify(session.State.speed == 0, "Held walk input moved the van.");
                        gas = false;
                        released = true;
                    }
                }
                if (session.Guide.WaitingForRelease)
                {
                    Verify(session.State.speed == 0, "Rolling through first stop.");
                    gas = false;
                    stopped = true;
                }
                CheckFrame(gas);
                if (!road && session.State.routeS > 110)
                {
                    yield return endFrame;
                    Photo("road");
                    road = true;
                }
                if (frame % 3 == 0) yield return null;
            }
            Verify(opened && gotIn && boardingPhoto && released && stopped && road && session.Guide.Arrived
                && session.CanVisit && session.State.checkpointId == "leg-2", "Incomplete departure or drive.");
            var parked = session.State.Clone();
            yield return endFrame;
            Photo("approach");
            Verify(ParkAtStore(), "Visit prompt did not enter the store.");
            for (int i = 0; i < 105 && !session.OnStoreWalk; i++)
            {
                CheckFrame(false);
                if (i == 39) { yield return endFrame; Photo("parking"); }
                yield return null;
            }
            Verify(session.OnStoreWalk && session.Garden.Z < 0, "Missing parking walk.");
            for (int i = 0; i < 700 && session.Garden.Z < 31.4; i++)
            {
                CheckFrame(true);
                if (i % 2 == 0) yield return null;
            }
            Verify(session.Garden.Close && !session.Find.Found, "Shelf unreachable or auto-collected.");
            yield return endFrame;
            Photo("aisle");
            UseGarden();
            UseGarden();
            for (int i = 0; i < 18; i++) { CheckFrame(false); yield return null; }
            var journal = new DriveGardenSave(checkStore.Read, checkStore.Write, checkStore.Flush);
            Verify(session.Garden.Collected && journal.Saved && checkStore.writes == 1, "Pickup failed or repeated.");
            yield return endFrame;
            Photo("recovered");
            LeaveStore();
            for (int i = 0; i < 12; i++) { Render(.05); yield return null; }
            Verify(session.Garden == null && session.State.x == parked.x && session.State.z == parked.z &&
                session.State.yaw == parked.yaw && session.State.elapsedSeconds == parked.elapsedSeconds &&
                session.State.speed == 0 && session.State.checkpointId == parked.checkpointId, "Road state changed.");
            yield return endFrame;
            Photo("returned");
            var report = new JourneyReport { success = true, ticks = session.TickCount, parkedDistance = parked.routeS,
                visited = parked.visited, unityVersion = Application.unityVersion, device = SystemInfo.graphicsDeviceName };
            WriteEvidence("journey.json", System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(report, true)));
        }
#else
        private bool CheckingJourney => false;
        private ITownDrivePreferences JourneyPreferences() => new TownDrivePlayerPreferences();
        private void StartJourneyCheck() { }
#endif
    }
}
