using System;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>SD-172. The Tripo street cars: which traffic templates and parked cars show a Tripo body, and the
    /// old body kept beside it. The Editor (TownDriveTripoCars) fills this in. The player minivan is never touched.
    /// SpaceDragon.exe -oldCars puts today's car bodies back, for a side-by-side in the same build.</summary>
    public sealed class TownDriveCarKit : MonoBehaviour
    {
        [Serializable] public sealed class Entry
        {
            public string car;
            public GameObject oldBody, newBody;
            public LODGroup oldGroup;
        }

        public Entry[] entries = Array.Empty<Entry>();

#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool OldCars => false;
#else
        public static bool OldCars => Array.IndexOf(Environment.GetCommandLineArgs(), "-oldCars") >= 0;
#endif

        // Awake runs before the drive spawns any traffic, so clones of a template take whichever body it shows.
        void Awake()
        {
            if (OldCars) ShowOld();
        }

        public void ShowOld()
        {
            foreach (var e in entries)
            {
                if (e == null) continue;
                if (e.oldBody) e.oldBody.SetActive(true);
                if (e.oldGroup) e.oldGroup.enabled = true;
                if (e.newBody) e.newBody.SetActive(false);
            }
            Debug.Log("Town Drive cars | -oldCars: today's car bodies are back", this);
        }
    }
}
