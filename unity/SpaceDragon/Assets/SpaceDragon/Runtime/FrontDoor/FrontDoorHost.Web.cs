#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using SpaceDragon.Campaign.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDragon.FrontDoor
{
    public sealed partial class FrontDoorHost
    {
        [DllImport("__Internal")] private static extern void SDPublishSnapshot(string json);

        [Serializable] sealed class WebPlayer
        {
            public string platform = Application.platform.ToString();
            public string graphicsApi = SystemInfo.graphicsDeviceType.ToString();
            public string renderer = SystemInfo.graphicsDeviceName;
            public string unityVersion = Application.unityVersion;
        }

        // Read-only snapshot. Nothing here can advance a beat or write a save.
        [Serializable] sealed class WebSnapshot
        {
            public bool story = true, ready, controlsReady, stampOnly, paused, dayCard, podOpened, mapOnline, atMap, saveFailed;
            public int frame, beat, day, pieces, notes;
            public float beatSeconds;
            public string panel, scene, next;
            public WebPlayer performance = new WebPlayer();
        }

        private float nextSnapshot;
        void LateUpdate()
        {
            if (Time.unscaledTime < nextSnapshot) return;
            nextSnapshot = Time.unscaledTime + .25f;
            var title = campaign?.Title;
            bool ready = title != null && PicturesReady && !loading && (!inGame || StoryBridge.Ready);
            SDPublishSnapshot(JsonUtility.ToJson(new WebSnapshot
            {
                frame = Time.frameCount, ready = ready, controlsReady = ready && !resuming,
                stampOnly = BuildStamp.BuildStampOverlay.StampOnly,
                saveFailed = retrySave || sceneBlocked || StoryBridge.SaveBlocked || campaign == null || campaign.NeedsRecovery,
                panel = panel.ToString(), paused = panel == DoorPanel.Paused,
                scene = SceneManager.GetActiveScene().name,
                day = title?.Day ?? 0, dayCard = title?.DayCard == true, next = title?.Next.ToString(),
                pieces = title?.Pieces ?? 0, notes = title?.Notes ?? 0,
                beat = StoryBridge.StoryBeat, beatSeconds = StoryBridge.StoryBeatSeconds,
                podOpened = StoryBridge.Pod, mapOnline = StoryBridge.Map, atMap = StoryBridge.PlayableMap
            }));
        }
    }
}
#endif
