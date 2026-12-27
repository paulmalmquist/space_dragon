using System;
using System.IO;
using System.Text;
using SpaceDragon.FirstContact;
using SpaceDragon.TownDrive;
using SpaceDragon.TownDrive.Runtime;

namespace SpaceDragon.FrontDoor
{
    // Share the existing serializers, validation and retry paths, never the
    // standalone players' keys. A new family gets a different directory.
    internal sealed class StoryBridgeStore : IContactPreferenceStore, ITownDrivePreferences
    {
        private const string ReturnKey = "garden-return.v1";
        private const string ReturnValue = "returned-to-road";
        private readonly string directory;

        public StoryBridgeStore(string slot) { directory = Path.GetFullPath(slot); }

        private string Location(string key)
        {
            switch (key)
            {
                case FirstContactStorage.SaveKey:
                case TownDriveSave.Key:
                case TownDriveSave.BackupKey:
                case DriveGardenSave.Key:
                case ReturnKey:
                    return Path.Combine(directory, key);
                default:
                    throw new ArgumentException("Unknown scene checkpoint.", nameof(key));
            }
        }

        public bool HasKey(string key)
        {
            string path = Location(key);
            // File.Exists also returns false for inaccessible files. Only an
            // absent checkpoint should look like the start of a new chapter.
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.Directory) != 0)
                    throw new InvalidDataException("Scene checkpoint is a directory.");
                return true;
            }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }

        public string Read(string key)
        {
            string path = Location(key);
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > 65536) throw new InvalidDataException("Oversized scene checkpoint.");
            return File.ReadAllText(path);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int SDReplaceCheckpoint(string source, string destination);
#endif

        public void Write(string key, string value)
        {
            string path = Location(key);
            Directory.CreateDirectory(directory);
            string scratch = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var bytes = Encoding.UTF8.GetBytes(value);
                using (var output = new FileStream(scratch, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush(true);
                }
#if UNITY_WEBGL && !UNITY_EDITOR
                // Emscripten supports an atomic rename over an existing file.
                // File.Replace needs native platform APIs outside the web player.
                if (SDReplaceCheckpoint(scratch, path) == 0) throw new IOException("Could not commit scene checkpoint.");
#else
                if (File.Exists(path)) File.Replace(scratch, path, null);
                else File.Move(scratch, path);
#endif
            }
            finally
            {
                if (File.Exists(scratch)) File.Delete(scratch);
            }
        }

        // Write flushes the file before replacing its destination. A failed
        // replacement must never be visible to another scene's verification.
        public void Flush() { }

        private bool HasPickup => new DriveGardenSave(Read, null, null).Saved;
        public bool Returned => Read(ReturnKey) == ReturnValue && HasPickup;

        public void MarkReturn()
        {
            if (!HasPickup) throw new InvalidDataException("Missing garden pickup.");
            if (Read(ReturnKey) == null) Write(ReturnKey, ReturnValue);
            if (!Returned) throw new InvalidDataException("Could not verify the trip home.");
        }
    }
}
