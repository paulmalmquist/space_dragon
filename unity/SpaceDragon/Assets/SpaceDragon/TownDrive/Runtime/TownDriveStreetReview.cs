#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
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
            if (!ready || session == null || storyStore != null || Application.isBatchMode ||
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
            if (stop == null || speed == null || overhead == null)
                throw new InvalidOperationException("Street review requires all three sign types.");
            var views = new (string id, double s, float glance)[]
            {
                ("01-stop", stop.s - 9, .19f),
                ("02-speed", speed.s - 14, .23f),
                ("03-signal", overhead.s - 22, 0),
                ("04-curbs", speed.s + 39, .23f),
                ("05-wires", speed.s + 108, .24f),
                ("06-foliage", 102, .19f),
                ("07-fog", speed.s + 210, 0)
            };
            var end = new WaitForEndOfFrame();
            foreach (var view in views)
            {
                var pose = route.LanePoseAt(view.s);
                var state = session.State;
                state.x = pose.x; state.z = pose.z; state.yaw = pose.yaw;
                state.routeS = pose.s; state.speed = state.velocityX = state.velocityZ = 0;
                session.Snap();
                lookInput = view.glance;
                for (int i = 0; i < 4; ++i) { Render(0,true); yield return end; }
                var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                try
                {
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    frame.Apply(false);
                    var png = frame.EncodeToPNG();
                    using (var output = File.Open(Path.Combine(folder,view.id+".png"), FileMode.CreateNew))
                        output.Write(png,0,png.Length);
                    Debug.Log($"[TownStreetReview] {route.Data.id} {view.id} s={view.s:F2}");
                }
                finally { Destroy(frame); }
            }
        }
    }
}
#endif
