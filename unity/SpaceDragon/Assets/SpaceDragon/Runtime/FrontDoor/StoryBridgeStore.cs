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

        public bool HasKey(string key) => File.Exists(Location(key));

        public string Read(string key)
        {
            string path = Location(key);
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > 65536) throw new InvalidDataException("Oversized scene checkpoint.");
            return File.ReadAllText(path);
        }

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
                if (File.Exists(path)) File.Replace(scratch, path, null);
                else File.Move(scratch, path);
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
