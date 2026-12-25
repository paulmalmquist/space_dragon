using System;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public interface ITownDrivePreferences { string Read(string key); void Write(string key, string value); void Flush(); }
    public sealed class TownDrivePlayerPreferences : ITownDrivePreferences
    {
        public string Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
        public void Write(string key, string value) => PlayerPrefs.SetString(key, value);
        public void Flush() => PlayerPrefs.Save();
    }
    [Serializable] public sealed class TownDriveCheckpointSave
    { public int version; public string routeId, checkpointId; public string[] visited; public bool completed, assist, gardenRoute; }

    /// <summary>Checkpoint-only, separate from browser and First Contact saves. Unknown newer data is never overwritten.</summary>
    public sealed class TownDriveSave
    {
        public const string Key = "space-dragon.unity.drive.v1", BackupKey = Key + ".backup";
        public bool Restored { get; private set; }
        public bool ResumeGardenRoute { get; private set; }
        public string Status { get; private set; } = "Ready";
        public bool WritesProtected { get; private set; }
        private readonly ITownDrivePreferences store;
        private readonly DriveSimulation simulation;
        // A failed flush can leave the new value visible to this process.
        private string lastSeen, pendingWrite, lastBackup, pendingBackup;
        // Keep a failed snapshot separate from the value actually sent to the store.
        // A failed read must never give us permission to overwrite another session.
        private string retryPayload;
        public bool WritePending => retryPayload != null;
        public TownDriveSave(ITownDrivePreferences store, DriveSimulation simulation) { this.store = store; this.simulation = simulation; }
        public bool Valid(TownDriveCheckpointSave save)
        {
            if(save==null||save.version!=1||save.routeId!=simulation.Route.Data.id||save.visited==null||save.visited.Length<1||save.visited.Length>simulation.Route.Data.checkpoints.Length)return false;
            for(int i=0;i<save.visited.Length;i++)if(save.visited[i]!=simulation.Route.Data.checkpoints[i].id)return false;
            return save.completed ? save.visited.Length==simulation.Route.Data.checkpoints.Length&&save.checkpointId=="home" : save.checkpointId==save.visited[save.visited.Length-1];
        }
        // Check the version before interpreting fields that might change shape in another build.
        [Serializable] private sealed class Header { public int version = 0; }
        private TownDriveCheckpointSave Inspect(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                if (json.Length > 16384 || JsonUtility.FromJson<Header>(json)?.version > 1)
                {
                    WritesProtected = true;
                    Status = "Newer or oversized save kept — this drive is temporary";
                    return null;
                }
                return JsonUtility.FromJson<TownDriveCheckpointSave>(json);
            }
            catch (ArgumentException) { return null; }
        }
        public DriveState Load()
        {
            Restored = ResumeGardenRoute = false;
            lastSeen = pendingWrite = lastBackup = pendingBackup = retryPayload = null;
            var initial = simulation.CreateState();
            try
            {
                string raw = store.Read(Key);
                var save = Inspect(raw);
                if (WritesProtected) return initial;
                lastSeen = raw;
                TownDriveCheckpointSave backup;
                try
                {
                    lastBackup = store.Read(BackupKey);
                    backup = Inspect(lastBackup);
                }
                catch (Exception) when (Valid(save))
                {
                    // A readable primary can still be played without risking the backup.
                    WritesProtected = true;
                    Status = "Backup unavailable — this drive is temporary";
                    backup = null;
                }
                if (Valid(save))
                {
                    if (!WritesProtected) Status = "Checkpoint restored";
                }
                else
                {
                    if (WritesProtected) return initial;
                    if (!Valid(backup))
                    {
                        Status = string.IsNullOrEmpty(raw) ? "Ready" : "Invalid save kept — starting at home";
                        return initial;
                    }
                    save = backup;
                    Status = "Recovered previous checkpoint";
                }
                Restored = true;
                ResumeGardenRoute = save.gardenRoute && !save.completed;
                initial.checkpointId = save.checkpointId;
                initial.visited = (string[])save.visited.Clone();
                initial.completed = save.completed;
                initial.assist = save.assist;
                return simulation.Reset(initial);
            }
            catch (Exception) { WritesProtected = true; Status = "Storage unavailable — this drive is temporary"; return initial; }
        }

        private bool WriteAndCheck(string key, string value)
        {
            store.Write(key, value);
            store.Flush();
            if (store.Read(key) == value) return true;
            Status = "Save unavailable — progress is temporary";
            return false;
        }

        public bool Save(DriveState state, bool gardenRoute = false)
        {
            if (WritesProtected) return false;
            var save = new TownDriveCheckpointSave
            {
                version = 1, routeId = simulation.Route.Data.id, checkpointId = state.checkpointId,
                visited = state.visited, completed = state.completed, assist = state.assist, gardenRoute = gardenRoute
            };
            if (!Valid(save)) throw new ArgumentException("Cannot save invalid drive progress.", nameof(state));
            retryPayload = JsonUtility.ToJson(save);
            return RetryPending();
        }

        public bool RetryPending()
        {
            if (WritesProtected || retryPayload == null) return false;
            string json = retryPayload;
            try
            {
                string previous = store.Read(Key);
                var existing = Inspect(previous);
                string backup = store.Read(BackupKey);
                Inspect(backup);
                if (WritesProtected) return false;
                if ((previous != lastSeen && (pendingWrite == null || previous != pendingWrite)) ||
                    (backup != lastBackup && (pendingBackup == null || backup != pendingBackup)))
                {
                    WritesProtected = true;
                    Status = "Checkpoint changed — this drive is temporary";
                    return false;
                }
                if (previous == json && pendingWrite == null)
                {
                    retryPayload = null;
                    Status = "Checkpoint saved";
                    return true;
                }

                // Preserve a known-good checkpoint before replacing it. A failed attempt must be retryable.
                // A dropped primary may already have a verified backup. An
                // unconfirmed flush still needs to complete before proceeding.
                if (Valid(existing) && previous != json && (backup != previous || pendingBackup != null))
                {
                    pendingBackup = previous;
                    if (!WriteAndCheck(BackupKey, previous)) return false;
                    lastBackup = previous;
                    pendingBackup = null;
                }
                lastSeen = previous;
                pendingWrite = json;
                if (!WriteAndCheck(Key, json)) return false;
                lastSeen = json;
                retryPayload = pendingWrite = null;
                Status = "Checkpoint saved";
                return true;
            }
            catch (Exception) { Status = "Save unavailable — progress is temporary"; return false; }
        }
    }
}
