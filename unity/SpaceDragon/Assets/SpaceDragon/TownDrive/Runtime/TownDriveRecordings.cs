using System;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>
    /// Recorded car, door, belt and footstep sounds for the Town Drive (SD-187), in place of the
    /// code-made layers. Each is a small PCM file in Resources/TownDriveSound, in the same "SDC1"
    /// layout as the Dogfight combat set: a 12-byte header, then 16-bit mono PCM at 48 kHz.
    /// A missing file keeps the code-made sound; -townDriveOldSound keeps them all, to compare.
    /// </summary>
    internal static class TownDriveRecordings
    {
        public const string Folder = "TownDriveSound/";
        const int Magic = 0x31434453, HeaderBytes = 12;
        public const int Rate = 48000;

        public static bool TurnedOff
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                try { return Array.IndexOf(Environment.GetCommandLineArgs(), "-townDriveOldSound") >= 0; }
                catch (Exception) { return false; }
#else
                return false; // the web player has no command line
#endif
            }
        }

        /// <summary>The recording's samples, or null when there is none (or the old sound was asked for).</summary>
        public static float[] Load(string name)
        {
            if (TurnedOff) return null;
            var asset = Resources.Load<TextAsset>(Folder + name);
            if (asset == null) return null;
            try { return Decode(asset.bytes); }
            catch (ArgumentException error) { Debug.LogWarning("Town Drive sound " + name + ": " + error.Message); return null; }
            finally { Resources.UnloadAsset(asset); }
        }

        public static float[] Decode(byte[] data)
        {
            if (data == null || data.Length <= HeaderBytes || BitConverter.ToInt32(data, 0) != Magic)
                throw new ArgumentException("Not a sound file");
            if (BitConverter.ToInt32(data, 4) != Rate || BitConverter.ToInt16(data, 8) != 1 || (data.Length - HeaderBytes) % 2 != 0)
                throw new ArgumentException("Unexpected sound layout");
            var samples = new float[(data.Length - HeaderBytes) / 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(data, HeaderBytes + 2 * i) / 32768f;
            return samples;
        }
    }
}
