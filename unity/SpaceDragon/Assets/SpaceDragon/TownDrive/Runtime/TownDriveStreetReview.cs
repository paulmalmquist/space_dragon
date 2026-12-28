#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using Kind = SpaceDragon.TownDrive.DriveSignage.Kind;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Opt in before any player preferences are opened or journey controls
        // are bound. Runs in a graphical Windows player, including Release.
        bool BeginStreetReview()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-townStreetReview");
            if (index < 0) return false;
            enabled = false; // suppress input and GUI. The coroutine owns this shot.
            Application.runInBackground = true;
            StartCoroutine(ReviewFrames(index + 1 < args.Length ? args[index + 1] : null));
            return true;
        }

        IEnumerator ReviewFrames(string folder)
        {
            // Let Start finish installing the route and placing the van.
            yield return null;
            var frames = CaptureStreetViews(folder);
            for (;;)
            {
                bool more;
                try { more = frames.MoveNext(); }
                catch (Exception failure)
                {
                    Debug.LogException(failure, this);
                    Application.Quit(1);
                    yield break;
                }
                if (!more) break;
                yield return frames.Current;
            }
            Debug.Log("[TownStreetReview] Completed fixed views.");
            Application.Quit(0);
        }

        IEnumerator CaptureStreetViews(string folder)
        {
            bool originalFacades = false;
#if DEVELOPMENT_BUILD
            bool reviewFacades = Array.IndexOf(Environment.GetCommandLineArgs(), "-townFacadeReview") >= 0;
            // JourneyPreferences has already selected the in-memory CheckStore,
            // including when a story slot selected the original drive.
            originalFacades = reviewFacades && session != null && session.Simulation.Route.Data.id == "town-drive-v1";
#endif
            if (!ready || session == null || (storyStore != null && !originalFacades) || Application.isBatchMode ||
                string.IsNullOrWhiteSpace(folder) || folder.StartsWith("-", StringComparison.Ordinal))
                throw new InvalidOperationException("Street review needs a standalone graphical player and output folder.");
            Directory.CreateDirectory(folder);
            if (Directory.GetFileSystemEntries(folder).Length != 0)
                throw new IOException("Street review requires an empty output folder.");
            QuickDrive();
            cabin = true;
            ApplyCabinVisibility();
            var route = session.Simulation.Route;
            var signals = Array.ConvertAll(session.Traffic.Signals, signal => signal.s);
            var plans = DriveSignage.Plan(route.Data, signals, mappedStops: route.Data.mappedStopTurns);
            var stop = plans.Find(p => p.kind == Kind.Stop);
            var speed = plans.Find(p => p.kind == Kind.SpeedLimit && p.text.EndsWith("45",StringComparison.Ordinal));
            var overhead = plans.Find(p => p.kind == Kind.OverheadStreetName);
            var views = new List<(string id, double s, float glance)>();
            if (stop != null && speed != null && overhead != null)
            {
                views.Add(("01-stop", stop.s - 9, .19f));
                views.Add(("02-speed", speed.s - 14, .23f));
                views.Add(("03-signal", overhead.s - 22, 0));
                views.Add(("04-curbs", speed.s + 39, .23f));
                views.Add(("05-wires", speed.s + 108, .24f));
                views.Add(("06-foliage", 102, .19f));
                views.Add(("07-fog", speed.s + 210, 0));
            }
            else if (!originalFacades)
                throw new InvalidOperationException("Street review requires all three sign types.");
            else
                Debug.Log("[TownStreetReview] Missing sign types. Capturing original residential views only.");
#if DEVELOPMENT_BUILD
            const string study = "18-le-chalet-exterior";
            if (originalFacades)
            {
                views.Add(("08-green-island-approach", 60, -.653f));
                views.Add(("09-green-island-left", 118, -.992f));
                views.Add(("10-green-island-right", 119, .975f));
            }
            else if (reviewFacades)
            {
                if (session.Afternoon == null || route.Data.id != "town-drive-v2")
                    throw new InvalidOperationException("Facade review requires the mapped route. Launch with -townPrologue.");
                // Keep the same Le Chalet frontage in frame from ~64, 27 and 16 m,
                // then see it through the opposite window on the other pass.
                views.Add(("08-le-chalet-road", 17995.60, 0));
                views.Add(("09-le-chalet-far", 17995.60, .12f));
                views.Add(("10-le-chalet-approach", 18033.60, .40f));
                views.Add(("11-le-chalet-right", 18053.63, 1f));
                views.Add(("12-le-chalet-left", 16921.20, -.82f));
                views.Add(("13-le-chalet-row", 16679.07, -.89f));
                views.Add(("14-hagen-ranch-right", 17833.84, .99f));
                views.Add(("15-le-chalet-bend", 18360.94, .86f));
                views.Add(("16-le-chalet-wide", 12064.81, .75f));
                views.Add(("17-jog-road-right", 6963.28, .89f));
                views.Add((study, 18053.63, 1f));
                // An additional windshield view for every section, including
                // the stretches away from the fixed facade comparison cameras.
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-townDistrictReview") >= 0)
                    for (int i=0; i<route.Data.sections.Length; i++)
                    {
                        var section = route.Data.sections[i];
                        // A camera cut bypasses normal vehicle separation. Stay
                        // in this section, moving the camera off occupied asphalt.
                        double spot = (section.startS+section.endS)*.5;
                        for (int step=0; step<12; step++)
                        {
                            double candidate = spot + (step%2==0 ? 1 : -1)*((step+1)/2)*6;
                            if (candidate<=section.startS || candidate>=section.endS) continue;
                            var at = route.LanePoseAt(candidate);
                            bool clear = true;
                            foreach (var car in session.Traffic.Vehicles)
                            {
                                var occupied = session.Traffic.Pose(car);
                                double x = at.x-occupied.x, z = at.z-occupied.z;
                                if (x*x+z*z < 36) { clear=false; break; }
                            }
                            if (clear) { spot=candidate; break; }
                        }
                        views.Add(($"section-{i:D2}",spot,0f));
                    }
            }
#endif
#if DEVELOPMENT_BUILD
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
#endif
            var end = new WaitForEndOfFrame();
            foreach (var view in views)
            {
                var pose = route.LanePoseAt(view.s);
                var state = session.State;
                state.x = pose.x; state.z = pose.z; state.yaw = pose.yaw;
                state.routeS = pose.s; state.speed = state.velocityX = state.velocityZ = 0;
                session.Snap();
                lookInput = view.glance;
                // A cut must not leave the previous street in the mirror.
                rearView?.RefreshForReview();
                for (int i = 0; i < 4; ++i)
                {
                    Render(0,true);
#if DEVELOPMENT_BUILD
                    // Render resets the cabin pose every frame. Only the final
                    // inspection steps outside, along the sightline of view 11.
                    if (view.id == study)
                        driveCamera.transform.position += driveCamera.transform.forward * 8f + Vector3.up * .8f;
#endif
                    yield return end;
                }
                var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                try
                {
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    frame.Apply(false);
                    var png = frame.EncodeToPNG();
                    using (var output = File.Open(Path.Combine(folder,view.id+".png"), FileMode.CreateNew))
                        output.Write(png,0,png.Length);
                    string counters = "";
#if DEVELOPMENT_BUILD
                    counters = $" draws={(draws.Valid ? draws.LastValue : -1)} triangles={(triangles.Valid ? triangles.LastValue : -1)}";
#endif
                    Debug.Log($"[TownStreetReview] {route.Data.id} {view.id} s={view.s:F2}{counters}");
                }
                finally { Destroy(frame); }
            }
        }
    }
}
#endif
