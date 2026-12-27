using System;
using System.Text.Json;

namespace UnityEngine
{
    // Only a substitute for the plain checkpoint fields used in the storage tests.
    internal static class JsonUtility
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };
        public static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Options);
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
    }

    // Tests must inject a store. A direct dependency on Unity device storage is an error here.
    internal static class PlayerPrefs
    {
        public static bool HasKey(string key) => throw new NotSupportedException();
        public static string GetString(string key, string fallback) => throw new NotSupportedException();
        public static void SetString(string key, string value) => throw new NotSupportedException();
        public static void Save() => throw new NotSupportedException();
    }
}
