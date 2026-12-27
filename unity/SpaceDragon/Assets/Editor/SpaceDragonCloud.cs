#if UNITY_CLOUD_BUILD
using System.IO;
using SpaceDragon.Editor;
using UnityEditor;
using UnityEditor.Build;

public sealed class SpaceDragonCloud : BuildPlayerProcessor
{
    const string FirstContactBuild = "SpaceDragonCloud.FirstContact";

    // Both cloud targets use this pre-export method. Unity owns the player build.
    public static void PreExport()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        if (target != BuildTarget.WebGL && target != BuildTarget.StandaloneWindows64)
            throw new BuildFailedException("First Contact requires WebGL or Windows x64.");

        FirstContactProject.Setup();
        NightShiftImport.Prepare();
        SessionState.SetBool(FirstContactBuild, true);
    }

    public override void PrepareForBuild(BuildPlayerContext context)
    {
        // An unrelated cloud target can use the same checkout without opting in.
        if (!SessionState.GetBool(FirstContactBuild, false)) return;
        SessionState.EraseBool(FirstContactBuild);
        var options = context.BuildPlayerOptions;
        if (options.scenes == null || options.scenes.Length != 1 ||
            options.scenes[0].Replace('\\', '/') != FirstContactProject.ScenePath)
            throw new BuildFailedException("Expected only First Contact. Check the cloud scene override.");
        if (options.target != BuildTarget.StandaloneWindows64) return;

        // StoryFiles.Present uses this file to choose chapter one at launch.
        var motion = new FileInfo("StoryData/motion.sda");
        if (!motion.Exists || motion.Length == 0)
            throw new BuildFailedException("Missing or empty StoryData/motion.sda for First Contact.");

        // Mirror the local Windows player's Story folder without modifying Assets.
        context.AddAdditionalPathToStreamingAssets("StoryData", "Story");
    }
}
#endif
