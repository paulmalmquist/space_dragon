#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Only the standalone development player has this inspection route.
        // JourneyPreferences uses a disposable CheckStore when we take the camera.
        private bool BeginPropReview()
        {
#if DEVELOPMENT_BUILD
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-townPropReview");
            if (index >= 0)
            {
                enabled = false;
                Application.runInBackground = true;
                StartCoroutine(ReviewProps(index + 1 < args.Length ? args[index + 1] : null));
                return true;
            }
#endif
            return false;
        }

#if DEVELOPMENT_BUILD
        [Serializable]
        private sealed class PropShot
        {
            public string file, slot;
            public float metres, fov, facingRoad, footY, projectedSize;
            public float[] baseOffsets;
            public int visibleMask;
        }

        [Serializable]
        private sealed class PropReport
        {
            public string guid = Application.buildGUID, unity = Application.unityVersion;
            public float lodBias = QualitySettings.lodBias;
            public List<PropShot> shots = new List<PropShot>();
        }

        private IEnumerator ReviewProps(string folder)
        {
            yield return null; // Start finishes setting up the route and instantiating the props.
            var frames = CaptureProps(folder);
            while (true)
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
            Debug.Log("[TownPropReview] Completed four street props.");
            Application.Quit(0);
        }

        private IEnumerator CaptureProps(string folder)
        {
            Verify(ready && storyStore == null && session != null && session.Simulation.Route.Data.id == "town-drive-v1"
                && !Application.isBatchMode && !SlotPhoto.Active && !OfflineFilm.Requested("town-drive"),
                "Use a standalone graphical Town Drive v001 player.");
            Verify(!string.IsNullOrWhiteSpace(folder) && Path.IsPathFullyQualified(folder), "Supply an absolute folder.");
            Directory.CreateDirectory(folder);
            Verify(Directory.GetFileSystemEntries(folder).Length == 0, "Use an empty output folder.");
            QuickDrive();
            var report = new PropReport();
            // Builder inserts the first roadside instance of each kind in route order.
            // Include inactive objects, since the normal distance pass hides distant lots.
            var groups = GetComponentsInChildren<LODGroup>(true);
            var end = new WaitForEndOfFrame();
            foreach (string slot in new[] { TownDriveStreetProps.Mailbox, TownDriveStreetProps.Bin,
                TownDriveStreetProps.Pole, TownDriveStreetProps.GardenFence })
            {
                var group = Array.Find(groups, g => g.name == slot);
                Verify(group && group.lodCount == 3, "Missing three-level prop " + slot);
                bool garden = slot == TownDriveStreetProps.GardenFence;
                Vector3 foot = group.transform.position;
                Vector3 road = Vector3.back;
                if (!garden)
                {
                    // Match the first three placements in TownDriveStreetscape.Builder.
                    int s = slot == TownDriveStreetProps.Mailbox ? 6 : slot == TownDriveStreetProps.Bin ? 55 : 351;
                    var sample = session.Simulation.Route.PointAtDistance(s);
                    road = (new Vector3((float)sample.x, foot.y, (float)sample.z) - foot).normalized;
                }
                var levels = group.GetLODs();
                var centre = group.transform.TransformPoint(group.localReferencePoint);
                float scale = group.size * QualitySettings.lodBias;
                storefront.Show(garden);
                foreach (var view in PropViews(levels, scale))
                {
                    float d = view.metres;
                    // Look from the traffic side, then back along the street. The
                    // forecourt looks across the parking aisle towards the gate.
                    float across = garden ? d : Mathf.Min(d * .94f, 5f);
                    var eye = foot + road * across + Vector3.Cross(road, Vector3.up) *
                        Mathf.Sqrt(Mathf.Max(0, d*d - across*across)) + Vector3.up * 1.45f;
                    var direction = (foot - eye + Vector3.up * 1.45f).normalized;
                    float top = Mathf.Atan2(2 * (centre.y - foot.y) - 1.45f, d);
                    float bottom = Mathf.Atan2(-1.45f, d);
                    float pitch = .5f * (top + bottom);
                    var rotation = Quaternion.LookRotation(direction + Vector3.up * Mathf.Tan(pitch));
                    float ratio = scale / (2 * Vector3.Distance(eye, centre));
                    float fov = view.height > 0 ? 2 * Mathf.Atan(ratio / view.height) * Mathf.Rad2Deg
                        : Mathf.Max(50, (top - bottom) * Mathf.Rad2Deg * 1.15f);
                    driveCamera.transform.SetPositionAndRotation(eye, rotation);
                    driveCamera.fieldOfView = fov;
                    streetscape.Tick(eye);
                    planting.Tick(eye, false);
                    Verify(group.gameObject.activeInHierarchy && driveCamera.isActiveAndEnabled, "Inactive " + slot);
                    for (int i = 0; i < 3; i++) yield return end;
                    var shot = new PropShot {
                        slot = slot, file = slot + "-" + view.name + ".png", metres = d,
                        fov = driveCamera.fieldOfView, facingRoad = Vector3.Dot(road, group.transform.forward),
                        footY = foot.y, projectedSize = ratio / Mathf.Tan(driveCamera.fieldOfView * Mathf.Deg2Rad * .5f),
                        baseOffsets = new float[levels.Length]
                    };
                    for (int i = 0; i < levels.Length; i++)
                    {
                        float baseY = float.PositiveInfinity;
                        foreach (var renderer in levels[i].renderers)
                        {
                            baseY = Mathf.Min(baseY, renderer.bounds.min.y);
                            if (renderer.isVisible) shot.visibleMask |= 1 << i;
                        }
                        shot.baseOffsets[i] = baseY - foot.y;
                    }
                    var frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                    try
                    {
                        frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0, false);
                        File.WriteAllBytes(Path.Combine(folder, shot.file), frame.EncodeToPNG());
                    }
                    finally { Destroy(frame); }
                    report.shots.Add(shot);
                    Debug.Log($"[TownPropReview] {shot.file} visibleMask={shot.visibleMask}");
                }
            }
            File.WriteAllText(Path.Combine(folder, "props.json"), JsonUtility.ToJson(report, true));
        }

        private static IEnumerable<(string name, float metres, float height)> PropViews(LOD[] levels, float scale)
        {
            yield return ("03m", 3, 0);
            yield return ("10m", 10, 0);
            yield return ("30m", 30, 0);
            // Vary the lens from a fixed road position across each screen-height
            // threshold. Let Unity choose the real LOD, without forcing a model.
            for (int i = 0; i < levels.Length - 1; ++i)
            {
                float h = levels[i].screenRelativeTransitionHeight;
                float distance = Mathf.Clamp(scale / (1.5f * h), 4, 40);
                yield return ($"lod{i}-near", distance, h * 1.02f);
                yield return ($"lod{i}-far", distance, h * .98f);
            }
        }
#endif
    }
}
#endif
