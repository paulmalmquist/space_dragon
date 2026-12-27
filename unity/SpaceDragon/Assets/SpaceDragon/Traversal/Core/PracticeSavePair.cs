using System;

namespace SpaceDragon.Traversal
{
    public enum PracticeRecord { Empty, Damaged, Good, Newer }

    /// <summary>
    /// One practice game's existing primary and backup. Read both before rotating either.
    /// The preference API cannot lock another process or prove durable storage.
    /// </summary>
    public sealed class PracticeSavePair
    {
        private readonly string key, backupKey;
        private readonly Func<string, string> read;
        private readonly Action<string, string> write;
        private readonly Action flush;
        private readonly Func<string, PracticeRecord> check;
        private string observed, observedBackup;
        private bool ready;

        public bool UsedBackup { get; private set; }
        public string Notice { get; private set; } = "";
        private const string Changed = "Another session changed this save. Reopen the game to continue saving.";
        private const string Newer = "A newer build owns this save. Both copies are protected.";
        private const string Failed = "Practice progress is temporary. Reopen the game to retry saving.";

        public PracticeSavePair(string key, string backupKey, Func<string, string> read, Action<string, string> write,
            Action flush, Func<string, PracticeRecord> check)
        {
            this.key = key;
            this.backupKey = backupKey;
            this.read = read;
            this.write = write;
            this.flush = flush;
            this.check = check;
        }

        private bool Protect(string message)
        {
            ready = false;
            Notice = message;
            return false;
        }

        public string Load()
        {
            ready = UsedBackup = false;
            Notice = "";
            observed = observedBackup = null;
            try
            {
                observed = read(key);
                observedBackup = read(backupKey);
                var primary = check(observed);
                var backup = check(observedBackup);
                if (primary == PracticeRecord.Newer || backup == PracticeRecord.Newer)
                    Protect(Newer);
                else ready = true;
                UsedBackup = (primary == PracticeRecord.Damaged || primary == PracticeRecord.Empty)
                    && backup == PracticeRecord.Good;
            }
            catch (Exception)
            {
                Protect(Failed);
            }
            return UsedBackup ? observedBackup : observed;
        }

        // Arena alone can merge a newer valid score. A reset always needs the original pair.
        public bool Save(Func<string, string> build, Func<string, bool> canMerge = null)
        {
            if (!ready) return false;
            try
            {
                string current = read(key), backup = read(backupKey);
                var status = check(current);
                if (status == PracticeRecord.Newer || check(backup) == PracticeRecord.Newer) return Protect(Newer);
                if ((current != observed || backup != observedBackup) &&
                    !(current != observed && status == PracticeRecord.Good && canMerge != null && canMerge(current))) return Protect(Changed);

                string next = build(current);
                if (next == null || check(next) != PracticeRecord.Good) return Protect(Failed);
                if (next != current)
                {
                    if (status == PracticeRecord.Good && backup != current)
                    {
                        write(backupKey, current);
                        flush();
                        if (read(backupKey) != current) return Protect(Failed);
                        backup = current;
                    }
                    if (read(key) != current || read(backupKey) != backup) return Protect(Changed);
                    write(key, next);
                    flush();
                    if (read(key) != next) return Protect(Failed);
                }
                observed = next;
                observedBackup = backup;
                return true;
            }
            catch (Exception)
            {
                return Protect(Failed);
            }
        }
    }
}
