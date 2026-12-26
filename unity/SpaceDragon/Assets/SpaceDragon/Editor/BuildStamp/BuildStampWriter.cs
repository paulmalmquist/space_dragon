using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace SpaceDragon.Editor.BuildStamp
{
    // Writes the short Git commit for the build stamp (Runtime/BuildStamp) into a resource
    // just before every player build, and when the Editor opens, so play mode shows it too.
    // The file is in .gitignore: it describes the checkout, so it can never be checked in.
    // Without Git it writes "local", and the stamp shows that instead of a commit.
    public sealed class BuildStampWriter : IPreprocessBuildWithReport
    {
        public const string AssetPath = "Assets/SpaceDragon/Runtime/BuildStamp/Resources/SpaceDragonBuildCommit.txt";

        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report) => Write();

        public static string Write()
        {
            string commit = Commit() ?? "local";
            string path = Path.GetFullPath(AssetPath);
            string old = File.Exists(path) ? File.ReadAllText(path).Trim() : null;
            if (old != commit)
            {
                File.WriteAllText(path, commit + "\n");
                AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceSynchronousImport);
            }
            UnityEngine.Debug.Log("Build stamp commit: " + commit);
            return commit;
        }

        static string Commit()
        {
            try
            {
                var start = new ProcessStartInfo("git", "rev-parse HEAD")
                {
                    WorkingDirectory = Path.GetFullPath("."),
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var git = Process.Start(start))
                {
                    string output = git.StandardOutput.ReadToEnd().Trim();
                    if (!git.WaitForExit(10000) || git.ExitCode != 0) return null;
                    return output.Length == 40 ? output : null;
                }
            }
            catch (Exception) { return null; }
        }
    }

    [InitializeOnLoad]
    static class BuildStampOnLoad
    {
        static BuildStampOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) BuildStampWriter.Write();
            };
        }
    }
}
