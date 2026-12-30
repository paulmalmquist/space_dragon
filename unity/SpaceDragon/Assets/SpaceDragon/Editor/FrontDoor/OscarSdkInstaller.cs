#if UNITY_EDITOR_WIN
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace SpaceDragon.FrontDoor.Editor
{
    // Keep unentitled checkouts buildable. Use Unity's authenticated package
    // manager rather than asking the game or build scripts for Hub credentials.
    internal static class OscarSdkInstaller
    {
        static AddRequest install;

        [MenuItem("Space Dragon/Developer/Oscar/Install Convai 5.1.0 for this workspace")]
        static void Install()
        {
            if (install != null || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
            install = Client.Add("com.convai.convai-sdk-for-unity@5.1.0");
            EditorApplication.update += Check;
        }

        static void Check()
        {
            if (!install.IsCompleted) return;
            EditorApplication.update -= Check;
            if (install.Status == StatusCode.Success)
                Debug.Log("Convai package resolved. Configure the private text-only room before enabling SD_CONVAI_SDK.");
            else Debug.LogWarning("Convai package unavailable. Check the Unity ID and Package Manager access. Oscar remains local.");
            install = null;
        }
    }
}
#endif
