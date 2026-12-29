using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// The story's people, motion, pictures and sounds. They sit in unity/SpaceDragon/StoryData.
    /// Windows reads StreamingAssets/Story. WebGL reads Resources built from the same inputs
    /// because File.ReadAllBytes cannot open a browser URL.
    /// </summary>
    internal static class StoryFiles
    {
        public static bool Present => Has("motion.sda");
        private static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        private static readonly List<string> opened = new List<string>();        // in the order they were asked for

#if UNITY_WEBGL && !UNITY_EDITOR
        private static string Key(string name) => "WebStory/" + name.Replace('.', '_');

        public static byte[] Bytes(string name)
        {
            var source = Resources.Load<TextAsset>(Key(name));
            if (source == null) throw new FileNotFoundException("Missing web story data", name);
            try { return source.bytes; }
            finally { Resources.UnloadAsset(source); }
        }

        public static bool Has(string name)
        {
            var source = Resources.Load<TextAsset>(Key(name));
            if (source == null) return false;
            Resources.UnloadAsset(source);
            return true;
        }
#else
#if UNITY_EDITOR
        public static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "StoryData");
#else
        public static string Folder => Path.Combine(Application.streamingAssetsPath, "Story");
#endif
        public static byte[] Bytes(string name) => File.ReadAllBytes(Path.Combine(Folder, name));
        public static bool Has(string name) => File.Exists(Path.Combine(Folder, name));
#endif

        public static Texture2D Picture(string name, bool data = false, bool keep = false)
        {
            if (pictures.TryGetValue(name, out var found) && found != null) return found;
#if UNITY_WEBGL && !UNITY_EDITOR
            var picture = Resources.Load<Texture2D>(Key(name));
            if (picture == null) throw new FileNotFoundException("Missing web story picture", name);
#else
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true, data) { name = name };
            ImageConversion.LoadImage(picture, Bytes(name), false);
            picture.anisoLevel = 8;
            if (!keep && picture.width % 4 == 0 && picture.height % 4 == 0) picture.Compress(!data);
            picture.Apply(false, !keep);
#endif
            pictures[name] = picture; opened.Add(name);
            return picture;
        }

        public static int Count => opened.Count;
        public static void Forget(int since = 0)
        {
            for (int i = since; i < opened.Count; i++)
            {
                if (!pictures.TryGetValue(opened[i], out var picture)) continue;
                pictures.Remove(opened[i]);
                if (picture == null) continue;
#if UNITY_WEBGL && !UNITY_EDITOR
                Resources.UnloadAsset(picture);
#else
                UnityEngine.Object.Destroy(picture);
#endif
            }
            opened.RemoveRange(since, opened.Count - since);
        }

        /// <summary>Reads the little files made by tools/story, front to back.</summary>
        public sealed class Reader
        {
            private readonly byte[] data;
            private int at;
            public Reader(byte[] bytes, string mark)
            {
                data = bytes;
                if (Encoding.ASCII.GetString(data, 0, 4) != mark) throw new InvalidDataException("Expected " + mark);
                at = 4;
            }

            public T One<T>() where T : struct => Many<T>(1)[0];
            public T[] Many<T>(int count) where T : struct
            {
                int bytes = count * Marshal.SizeOf<T>();
                var all = MemoryMarshal.Cast<byte, T>(new ReadOnlySpan<byte>(data, at, bytes)).ToArray();
                at += bytes;
                return all;
            }

            public string Text()
            {
                int length = data[at++];
                string text = Encoding.UTF8.GetString(data, at, length);
                at += length;
                return text;
            }

            public bool Done => at >= data.Length;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct Small4 { public sbyte x, y, z, w; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct Byte4 { public byte x, y, z, w; }
    internal sealed class StoryMotion : SpaceDragon.Family.FamilyClips
    {
        public StoryMotion() : base(StoryFiles.Bytes("motion.sda")) { }
    }
}
