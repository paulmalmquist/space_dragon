// Outside the Editor we only supply the asset path and JSON field adapter.
// The production parser, game, session and save code are compiled unchanged.
using System;
using System.IO;
using System.Text.Json;

namespace UnityEngine
{
    internal static class JsonUtility
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };
        public static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Options);
        public static T FromJson<T>(string json)
        {
            try { return JsonSerializer.Deserialize<T>(json, Options); }
            // Match the exception caught at Unity's JsonUtility boundary for malformed JSON.
            catch (JsonException error) { throw new ArgumentException("Invalid JSON.", nameof(json), error); }
        }
    }

    // The tests inject an in-memory store. Never read the player's preferences.
    internal static class PlayerPrefs
    {
        public static bool HasKey(string key) => throw new NotSupportedException();
        public static string GetString(string key, string fallback = "") => throw new NotSupportedException();
        public static void SetString(string key, string value) => throw new NotSupportedException();
        public static void Save() => throw new NotSupportedException();
    }
    internal static class Application
    {
        public static string dataPath
        {
            get
            {
                for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                {
                    string assets = Path.Combine(dir.FullName, "unity", "SpaceDragon", "Assets");
                    if (Directory.Exists(Path.Combine(assets, "SpaceDragon", "TownDrive"))) return assets;
                }
                throw new DirectoryNotFoundException("Expected the Unity project above the test output directory.");
            }
        }
    }
    public class TextAsset { public string text; }
}
