using System;
using System.IO;
using System.Linq;
using SpaceDragon.Dogfight.Editor;
using SpaceDragon.Editor;
using SpaceDragon.Playground.Editor;
using SpaceDragon.TownDrive.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.FrontDoor.Editor
{
    // Batch entry point for the combined player. Standalone generators and their
    // own build indices stay independent, including the two-scene launch player.
    public static class FrontDoorProject
    {
        public const string Title = FirstContactProject.Generated + "/FrontDoor.unity";
        const string Folder = "Builds/FrontDoorWindows";
        const string Output = Folder + "/SpaceDragonStory.exe";
        const BuildTarget Target = BuildTarget.StandaloneWindows64;
        static readonly string[] Scenes =
        {
            Title, FirstContactProject.ScenePath, TownDriveProject.ScenePath,
            LukePlaygroundProject.ScenePath, LukePlaygroundProject.ArenaScenePath,
            LukePlaygroundProject.RelayScenePath, DogfightProject.ScenePath,
            LaunchLabProject.ScenePath, LaunchLabProject.OrbitScenePath
        };

        [Serializable]
        sealed class Receipt
        {
            public string target, output, result, unityVersion, buildGuid;
            public string[] scenes;
            public ulong bytes;
        }

        static void PrepareTitlePictures()
        {
            // GUID-only metadata can import these as six-face cubemaps. The title
            // loads Texture2D resources and uses the original icon atlas UVs.
            const string folder = "Assets/SpaceDragon/Runtime/FrontDoor/Resources/";
            foreach (string file in new[] { "DoorYard.jpg", "DoorMorning.jpg", "DoorPlan.png",
                                            "DoorOscar.png", "DoorMark.png", "DoorIcons.png" })
            {
                string path = folder + file;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new BuildFailedException("Missing title picture " + path);
                if (importer.textureType != TextureImporterType.Default ||
                    importer.textureShape != TextureImporterShape.Texture2D ||
                    importer.npotScale != TextureImporterNPOTScale.None ||
                    importer.alphaSource != TextureImporterAlphaSource.FromInput)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.textureShape = TextureImporterShape.Texture2D;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.SaveAndReimport();
                }
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
                    throw new BuildFailedException("Expected a 2D title picture at " + path);
            }
        }

        public static void GenerateTitle()
        {
            PrepareTitlePictures();
            // FrontDoorHost bootstraps only when this scene opens. Keep the title
            // free of duplicate cameras, listeners and persistent scene objects.
            var title = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(title, Title)) throw new IOException("Cannot save " + Title);
            AssetDatabase.SaveAssets();
        }

        static void GenerateScenes()
        {
            // These generators verify their inputs and regenerate their own scene
            // data. First Contact creates the shared renderer needed by the rest.
            FirstContactProject.Setup();
            TownDriveProject.Setup();
            LukePlaygroundProject.Setup();
            LukePlaygroundProject.SetupArena();
            LukePlaygroundProject.SetupRelay();
            DogfightProject.Setup();
            LaunchLabProject.Setup();

            GenerateTitle();
            foreach (var path in Scenes)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new BuildFailedException("Missing generated scene " + path);
        }

        static UniversalRenderPipelineAsset Pipeline(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null) throw new BuildFailedException("Missing generated URP asset " + path);
            return asset;
        }

        public static void ConfigureWindowsRenderer()
        {
            int selected = QualitySettings.GetQualityLevel();
            PlayerSettings.meshDeformation = MeshDeformation.GPUBatched;
            // Unity strips URP resources during the build if no active quality
            // level uses them. Selecting a pipeline in Awake is too late.
            Pipeline(TownDriveProject.PipelinePath);
            Pipeline(DogfightProject.Generated + "/DogfightURP.asset");
            var basePipeline = Pipeline(FirstContactProject.Generated + "/FirstContactURP.asset");
            GraphicsSettings.defaultRenderPipeline = basePipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = basePipeline;
                QualitySettings.skinWeights = SkinWeights.Unlimited; // Oscar's original weights
            }
            QualitySettings.SetQualityLevel(selected, false);
            if (GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>() == null)
                throw new BuildFailedException("Missing URP global settings in Graphics Settings.");
        }

        public static void BuildWindows()
        {
            if (!Application.isBatchMode || EditorUserBuildSettings.activeBuildTarget != Target)
                throw new BuildFailedException("Use the Windows runner with -Scenes FrontDoor.");
            var previousScenes = EditorBuildSettings.scenes;
            string product = PlayerSettings.productName, template = PlayerSettings.WebGL.template;
            var deformation = PlayerSettings.meshDeformation;
            var previousDefault = new TownDriveProject.SavedPipeline(GraphicsSettings.defaultRenderPipeline);
            int selected = QualitySettings.GetQualityLevel();
            var previous = new TownDriveProject.SavedPipeline[QualitySettings.names.Length];
            var weights = new SkinWeights[previous.Length];
            for (int i = 0; i < previous.Length; i++)
            {
                previous[i] = new TownDriveProject.SavedPipeline(QualitySettings.GetRenderPipelineAssetAt(i));
                QualitySettings.SetQualityLevel(i, false);
                weights[i] = QualitySettings.skinWeights;
            }
            QualitySettings.SetQualityLevel(selected, false);
            try
            {
                GenerateScenes();
                EditorBuildSettings.scenes = Scenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
                PlayerSettings.productName = "Space Dragon Story";
                Pipeline(LukePlaygroundProject.PipelinePath);
                Pipeline(LaunchLabProject.Generated + "/LaunchURP.asset");
                ConfigureWindowsRenderer();

                Directory.CreateDirectory(Folder);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Scenes, target = Target, locationPathName = Output, options = BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Space Dragon Story build failed: " + report.summary.result);
                FirstContactProject.PackStory(Output);
                // The runner publishes the receipt after verifying and copying the movie and notices.
                File.WriteAllText(Folder + "/pending-receipt.json", JsonUtility.ToJson(new Receipt
                {
                    target = Target.ToString(), output = Output, result = report.summary.result.ToString(),
                    unityVersion = Application.unityVersion, buildGuid = report.summary.guid.ToString(),
                    bytes = report.summary.totalSize, scenes = Scenes
                }, true));
                Debug.Log("SPACE_DRAGON_FRONT_DOOR_BUILD_OK " + Output);
            }
            finally
            {
                EditorBuildSettings.scenes = previousScenes;
                PlayerSettings.productName = product;
                PlayerSettings.WebGL.template = template;
                PlayerSettings.meshDeformation = deformation;
                for (int i = 0; i < previous.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = previous[i].Resolve();
                    QualitySettings.skinWeights = weights[i];
                }
                QualitySettings.SetQualityLevel(selected, false);
                GraphicsSettings.defaultRenderPipeline = previousDefault.Resolve();
            }
        }
    }
}
