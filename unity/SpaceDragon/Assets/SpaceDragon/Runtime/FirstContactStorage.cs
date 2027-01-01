using System;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    public interface IContactPreferenceStore
    {
        bool HasKey(string key);
        string Read(string key);
        void Write(string key, string value);
        void Flush();
    }

    // Only stores with no Unity object or PlayerPrefs access may opt in.
    public interface IWorkerContactStore : IContactPreferenceStore { }

    public sealed class ContactPlayerPrefsStore : IContactPreferenceStore
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public string Read(string key) => PlayerPrefs.GetString(key, "");
        public void Write(string key, string value) => PlayerPrefs.SetString(key, value);
        public void Flush() => PlayerPrefs.Save();
    }

    /// <summary>This candidate has its own namespace; it never reads or writes Babylon saves.</summary>
    public sealed class FirstContactStorage
    {
        public const string SaveKey = "space-dragon.unity.first-contact.v1";
        // A new checkpoint defaults to v1. An existing file must explicitly
        // declare its schema before we can use or replace it.
        [Serializable] private sealed class Header { public int schemaVersion = 0; }
        private readonly IContactPreferenceStore store;
        private bool writable = true;
        public bool Blocked => !writable;
        // Compare the actual stored text, including legacy fields and formatting.
        // A failed flush can leave our attempted value visible in PlayerPrefs.
        private string lastSeen, pendingWrite;
        // Keep a failed snapshot separate from the value actually sent to the store.
        // A failed read must never give us permission to overwrite another session.
        private string retryPayload;
        public string Notice { get; private set; } = "Candidate progress saves on this device.";

        public FirstContactStorage(IContactPreferenceStore preferenceStore) { store = preferenceStore; }

        // Check before creating a campaign or acknowledging the morning card.
        // A new Day 1 can have no scene file. Day 2 needs a finished opening.
        public static bool CanResumeStory(IContactPreferenceStore preferences, bool requireMap)
        {
            var storage = new FirstContactStorage(preferences);
            var checkpoint = storage.Load();
            return !storage.Blocked && (!requireMap || FirstContactProgress.Restore(checkpoint).OpeningComplete);
        }

        public void ReportPositionRecovery(bool safeSpawnFound)
        {
            Notice = safeSpawnFound
                ? "Saved place was blocked; returned to the safe starting place. Pod progress is retained."
                : "Saved place and starting place are blocked. Pod progress is retained; position recovery is unavailable.";
        }

        private string ReadSlot()
        {
            if (!store.HasKey(SaveKey)) return null;
            return store.Read(SaveKey) ?? throw new InvalidOperationException("Missing checkpoint value.");
        }

        public FirstContactCheckpoint Load()
        {
            retryPayload = null;
            try
            {
                lastSeen = ReadSlot();
                pendingWrite = null;
                if (lastSeen == null) return new FirstContactCheckpoint();
                var checkpoint = JsonUtility.FromJson<Header>(lastSeen)?.schemaVersion == 1
                    ? JsonUtility.FromJson<FirstContactCheckpoint>(lastSeen) : null;
                if (!FirstContactProgress.IsValidCheckpoint(checkpoint))
                {
                    writable = false;
                    Notice = "Existing Unity save is incompatible; it is preserved. This session is temporary.";
                    return new FirstContactCheckpoint();
                }
                return checkpoint;
            }
            catch (Exception)
            {
                writable = false;
                Notice = "Local Unity save is unavailable; this session is temporary.";
                return new FirstContactCheckpoint();
            }
        }

        public bool Save(FirstContactCheckpoint checkpoint) => Prepare(checkpoint) && RetryPending();

        // Validate and serialize the immutable snapshot before handing file IO
        // to a worker. The owner must join that single write before reusing us.
        internal bool Prepare(FirstContactCheckpoint checkpoint)
        {
            if (!writable || !FirstContactProgress.IsValidCheckpoint(checkpoint)) return false;
            try { retryPayload = JsonUtility.ToJson(checkpoint); }
            catch (Exception)
            {
                Notice = "Progress remains in this session; device storage could not be saved.";
                return false;
            }
            return true;
        }

        public bool RetryPending()
        {
            if (!writable || retryPayload == null) return false;
            try
            {
                string current = ReadSlot();
                if (current != lastSeen && (pendingWrite == null || current != pendingWrite))
                {
                    writable = false;
                    Notice = "The saved checkpoint changed. This session is temporary.";
                    return false;
                }

                string payload = retryPayload;
                lastSeen = current;
                pendingWrite = payload;
                store.Write(SaveKey, payload);
                store.Flush();
                if (ReadSlot() != payload)
                {
                    Notice = "Progress remains in this session. The checkpoint could not be verified.";
                    return false;
                }
                lastSeen = payload;
                retryPayload = pendingWrite = null;
                Notice = "Unity candidate checkpoint saved.";
                return true;
            }
            catch (Exception)
            {
                Notice = "Progress remains in this session; device storage could not be saved.";
                return false;
            }
        }
    }
}
