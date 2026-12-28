// Only the shape of the Editor calls that the files under test make. Nothing here runs.
using System;
using UnityEngine;

namespace UnityEditor
{
    [Flags] public enum ImportAssetOptions { Default = 0, ForceSynchronousImport = 8 }
    public enum TextureImporterType { Default = 0, NormalMap = 1 }

    public class AssetImporter : UnityEngine.Object
    {
        public static AssetImporter GetAtPath(string path) => throw new NotSupportedException();
        public void SaveAndReimport() => throw new NotSupportedException();
    }

    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get; set; }
        public bool sRGBTexture { get; set; }
        public bool mipmapEnabled { get; set; }
        public int anisoLevel { get; set; }
    }

    public static class AssetDatabase
    {
        public static bool IsValidFolder(string path) => throw new NotSupportedException();
        public static bool DeleteAsset(string path) => throw new NotSupportedException();
        public static void Refresh(ImportAssetOptions options) => throw new NotSupportedException();
        public static T LoadAssetAtPath<T>(string assetPath) where T : UnityEngine.Object => throw new NotSupportedException();
        public static void CreateAsset(UnityEngine.Object asset, string path) => throw new NotSupportedException();
        public static void SaveAssets() => throw new NotSupportedException();
    }

    public static class PrefabUtility
    {
        public static GameObject SaveAsPrefabAsset(GameObject instanceRoot, string assetPath) => throw new NotSupportedException();
        public static bool IsPartOfPrefabInstance(UnityEngine.Object part) => throw new NotSupportedException();
        public static void RecordPrefabInstancePropertyModifications(UnityEngine.Object target) => throw new NotSupportedException();
    }

    public enum BuildTarget { StandaloneWindows64 = 19, WebGL = 20 }
    public static class EditorUserBuildSettings { public static BuildTarget activeBuildTarget => throw new NotSupportedException(); }
    public static class EditorUtility { public static void SetDirty(UnityEngine.Object target) => throw new NotSupportedException(); }
}

namespace SpaceDragon.TownDrive.Editor
{
    // The real one is TownDriveMaterials.cs.
    public static partial class TownDriveProject
    {
        internal static void ConfigureGltfImport(string path, bool animated) => throw new NotSupportedException();
    }
}
