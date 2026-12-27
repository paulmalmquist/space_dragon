#if UNITY_CLOUD_BUILD
using System.IO;
using System.Linq;
using SpaceDragon.Dogfight;
using SpaceDragon.Dogfight.Editor;
using SpaceDragon.Editor;
using SpaceDragon.FrontDoor.Editor;
using SpaceDragon.TownDrive;
using SpaceDragon.TownDrive.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public sealed class SpaceDragonCloud : BuildPlayerProcessor
{
    const string Prepared = "SpaceDragonCloud.Prepared";
    static readonly string[] Web = { FrontDoorProject.Title, FirstContactProject.ScenePath };
    static readonly string[] Windows = Web.Concat(new[] { TownDriveProject.ScenePath, DogfightProject.ScenePath }).ToArray();

    // One pinned Windows export includes all three recording targets. The
    // existing Unity project, manual build configurations and budget are shared.
    public static void PreExport()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        if (target != BuildTarget.WebGL && target != BuildTarget.StandaloneWindows64)
            throw new BuildFailedException("Space Dragon requires WebGL or Windows x64.");

        FirstContactProject.Setup(); // The other generators need this renderer.
        if (target == BuildTarget.WebGL) SpaceDragonWebStory.Prepare();
        else
        {
            TownDriveProject.Setup();
            DogfightProject.Setup();
            CheckRecordingTargets();
            FrontDoorProject.ConfigureWindowsRenderer();
        }
        NightShiftImport.Prepare();
        FrontDoorProject.GenerateTitle();
        var scenes = target == BuildTarget.WebGL ? Web : Windows;
        EditorBuildSettings.scenes = scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
        PlayerSettings.productName = "Space Dragon Story";
        SessionState.SetBool(Prepared, true);
    }

    static void CheckRecordingTargets()
    {
        if (!DrivePresentation.SpringSteering)
            throw new BuildFailedException("Town Drive requires NEBULA steering.");
        var tuning = AssetDatabase.LoadAssetAtPath<DogfightTuning>(DogfightProject.Generated + "/DogfightTuning.asset");
        if (!DogfightProject.UsesOscarCandidate || tuning == null ||
            !tuning.EnableRealisticAudio || !tuning.EnableRecordedFlightSound)
            throw new BuildFailedException("Dogfight requires Oscar with recorded flight sound enabled.");
        foreach (var cue in new[] { "air-slow-loop", "air-fast-loop", "engine-loop", "roll-air", "brake-air" })
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(DogfightProject.Imported + "/AudioOpen/" + cue + ".wav");
            if (clip == null || clip.samples == 0)
                throw new BuildFailedException("Missing Dogfight flight recording " + cue);
        }
    }

    public override void PrepareForBuild(BuildPlayerContext context)
    {
        // An unrelated cloud target can use the same checkout without opting in.
        if (!SessionState.GetBool(Prepared, false)) return;
        SessionState.EraseBool(Prepared);
        var options = context.BuildPlayerOptions;
        var expected = options.target == BuildTarget.WebGL ? Web : Windows;
        if (options.scenes == null || !options.scenes.Select(path => path.Replace('\\', '/')).SequenceEqual(expected))
            throw new BuildFailedException("Unexpected cloud scenes or order. Check the cloud scene override.");
        if (options.target != BuildTarget.StandaloneWindows64) return;

        var motion = new FileInfo("StoryData/motion.sda");
        if (!motion.Exists || motion.Length == 0)
            throw new BuildFailedException("Missing or empty StoryData/motion.sda for First Contact.");

        // Keep raw media and executables out of public artifacts. Only this
        // player's private archive gets the chapter, scene inventory and credits.
        context.AddAdditionalPathToStreamingAssets("StoryData", "Story");
        const string inventory = "Library/SpaceDragonCloudScenes.txt";
        File.WriteAllLines(inventory, options.scenes.Select(path => Path.GetFileNameWithoutExtension(path)));
        context.AddAdditionalPathToStreamingAssets(inventory, "SpaceDragonCloudScenes.txt");
        foreach (string file in new[] {
            DogfightProject.Imported + "/AudioOpen/AUDIO_CREDITS.md",
            DogfightProject.Imported + "/dragon-oscar-v001-NOTICE.txt",
            DogfightProject.Imported + "/PlanetSatellite-v001/planet-satellite-v001-NOTICE.txt",
            "../../assets/source/dragons/oscar-creativo/mechanical-v004-NOTICE.txt" })
            context.AddAdditionalPathToStreamingAssets(file, "Credits/" + Path.GetFileName(file));
    }
}
#endif
