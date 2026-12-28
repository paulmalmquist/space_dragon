// The UnityEditor members TownDriveHouses uses, and the TownDriveProject members it calls, as empty shapes.
using System;
using UnityEngine;

namespace UnityEditor
{
    [Flags] public enum ImportAssetOptions { Default = 0, ForceUpdate = 1, ForceSynchronousImport = 8 }
    public static class AssetDatabase
    {
        public static void Refresh(ImportAssetOptions options) { }
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object => null;
        public static void CreateAsset(UnityEngine.Object asset, string path) { }
    }
    public static class EditorUtility
    {
        public static void CopySerialized(UnityEngine.Object source, UnityEngine.Object dest) { }
        public static void SetDirty(UnityEngine.Object target) { }
    }
}

namespace SpaceDragon.TownDrive.Editor
{
    public static partial class TownDriveProject
    {
        public const string Root = "Assets/SpaceDragon/TownDrive";
        public const string Generated = Root + "/Generated";
        public const string DataPath = Root + "/Data/town-drive-v001.json";
        public static string HashFile(string path) => "";
        internal static void ConfigureGltfImport(string path, bool animated) { }
    }
}
