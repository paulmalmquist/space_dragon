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
            public string unityVersion, buildGuid;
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
                // Exclude the HUD and letterbox margins. A black world with
                // live controls is still a failed frame.
                int samples = 0, magenta = 0;
                double sum = 0, squares = 0;
                for (int y = frame.height * 28 / 100; y < frame.height * 72 / 100; y += 5)
                for (int x = frame.width / 5; x < 4 * frame.width / 5; x += 5)
                {
                    var c = pixels[y * frame.width + x];
                    double luma = .2126 * c.r + .7152 * c.g + .0722 * c.b;
                    sum += luma;
                    squares += luma * luma;
                    if (c.r > 220 && c.g < 44 && c.b > 220) magenta++;
                    samples++;
                }
                Verify(samples > 0 && squares * samples - sum * sum > 9.0 * samples * samples,
                    "Empty camera at " + name);
                Verify(magenta * 20 < samples, "Possible shader failure at " + name);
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
            if (session.Garden == null && session.Departure == null)
            {
                foreach (var axle in axles)
                    Verify(Math.Abs(axle.pivot.position.y - axle.center.y - TownDriveLightPass.ApronLift(playerRoot.position)) < .003,
                        "Wheel inherited body motion.");
                if (cabin)
                    Verify((playerRoot.InverseTransformPoint(driveCamera.transform.position) - TownDriveCameraFrame.DriverEye).sqrMagnitude < .00001f,
                        "Camera lost the driver's eye anchor.");
            }
        }

        private IEnumerator Rehearse()
        {
            var endFrame = new WaitForEndOfFrame();
            Verify(session.Departure != null && !session.Find.Found, "A fresh hall start was expected.");
            yield return endFrame;
            Photo("hall");
            Verify(axles.Count == 4 && spinWheels.Count == 4, "Missing wheel pivots.");
            var glass = Resources.Load<Shader>("TownDriveLightPass");
            var glow = Resources.Load<Material>("TownDriveDragonSignal");
            Verify(glass != null && glass.isSupported, "The entry pane shader is missing or unsupported.");
            Verify(glow != null && glow.shader.isSupported && glow.IsKeywordEnabled("_EMISSION"),
                "The fragment emission material was stripped from the player.");
            bool threshold = false, driveway = false, neighborhood = false;
            bool opened = false, gotIn = false, boardingPhoto = false, released = false, stopped = false, road = false;
            for (int frame = 0; frame < 5500 && !session.Guide.Arrived; frame++)
            {
                bool gas = true;
                var path = session.Departure;
                if (path != null)
                {
                    if (path.AtDoor && !opened) { opened = session.Interact(); }
                    else if (path.AtVan && !gotIn) { gotIn = session.Interact(); }
                    if (!threshold && path.Door > .91 && path.Distance >= DriveDeparture.Threshold - .4)
                    {
                        yield return endFrame;
                        Photo("threshold");
                        threshold = true;
                    }
                    if (!driveway && path.Distance >= 14)
                    {
                        yield return endFrame;
                        Photo("driveway");
                        driveway = true;
                    }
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
                if (!road && session.Departure == null && session.State.routeS > 51)
                {
                    yield return endFrame;
                    Photo("road");
                    road = true;
                }
                if (!neighborhood && session.Departure == null && session.State.routeS > 274)
                {
                    yield return endFrame;
                    Photo("neighborhood");
                    neighborhood = true;
                }
                if (frame % 3 == 0) yield return null;
            }
            Verify(opened && threshold && driveway && gotIn && boardingPhoto && neighborhood && released && stopped && road && session.Guide.Arrived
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
            yield return endFrame;
            Photo("crossing");
            bool nurseryPhoto = false;
            for (int i = 0; i < 700 && session.Garden.Z < 31.4; i++)
            {
                CheckFrame(true);
                if (!nurseryPhoto && session.Garden.Z >= 4)
                {
                    yield return endFrame;
                    Photo("nursery");
                    nurseryPhoto = true;
                }
                if (i % 2 == 0) yield return null;
            }
            Verify(nurseryPhoto && session.Garden.Close && !session.Find.Found, "Shelf unreachable or auto-collected.");
            yield return endFrame;
            Photo("aisle");
            UseGarden();
            UseGarden();
            for (int i = 0; i < 18; i++) { CheckFrame(false); yield return null; }
            var journal = new DriveGardenSave(checkStore.Read, checkStore.Write, checkStore.Flush);
            Verify(session.Garden.Collected && journal.Saved && checkStore.writes == 1, "Pickup failed or repeated.");
            yield return endFrame;
            Photo("recovered");
            for (int i = 0; i < 22; i++) { CheckFrame(false); yield return null; }
            UseGarden();
            bool exit = false, door = false;
            for (int i = 0; i < 720 && !session.Garden.AtVan; i++)
            {
                CheckFrame(false);
                if (!exit && session.Garden.Z <= 1.8)
                {
                    yield return endFrame;
                    Photo("exit");
                    exit = true;
                }
                if (i % 2 == 0) yield return null;
            }
            Verify(exit && session.Garden.AtVan, "Could not walk back to the van.");
            UseGarden();
            for (int i = 0; i < 80 && !session.ReadyForRoad; i++)
            {
                CheckFrame(false);
                if (!door && session.Parking.Door > .99 && session.BoardSeconds > 1.2)
                {
                    yield return endFrame;
                    Photo("reboarding");
                    door = true;
                }
                yield return null;
            }
            Verify(door && session.ReadyForRoad && checkStore.writes == 1, "Reboarding failed or awarded another piece.");
            LeaveStore();
            for (int i = 0; i < 12; i++) { Render(.05); yield return null; }
            Verify(session.Garden == null && session.State.x == parked.x && session.State.z == parked.z &&
                session.State.yaw == parked.yaw && session.State.elapsedSeconds == parked.elapsedSeconds &&
                session.State.speed == 0 && session.State.checkpointId == parked.checkpointId, "Road state changed.");
            yield return endFrame;
            Photo("returned");
            var report = new JourneyReport { success = true, ticks = session.TickCount, parkedDistance = parked.routeS,
                visited = parked.visited, buildGuid = Application.buildGUID, unityVersion = Application.unityVersion, device = SystemInfo.graphicsDeviceName };
            WriteEvidence("journey.json", System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(report, true)));
        }
#else
        private bool CheckingJourney => false;
        private ITownDrivePreferences JourneyPreferences() => new TownDrivePlayerPreferences();
        private void StartJourneyCheck() { }
#endif
    }
}
