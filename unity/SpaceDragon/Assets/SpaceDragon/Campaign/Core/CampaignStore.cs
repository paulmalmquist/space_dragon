using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SpaceDragon.Campaign.Core
{
    /// <summary>One directory per local campaign. A successful commit has two verified
    /// copies plus the previous generation. Never overwrite the only good copy.</summary>
    public sealed class CampaignStore
    {
        private readonly string directory;
        private readonly Func<DateTimeOffset> clock;
        private sealed class Slot
        {
            internal string Path;
            internal CampaignState State;
            internal bool Damaged;
            internal long Revision => State?.Generation ?? 0;
        }

        public CampaignStore(string directory, Func<DateTimeOffset> utcNow = null)
        {
            this.directory = Path.GetFullPath(directory);
            clock = utcNow ?? (() => DateTimeOffset.UtcNow);
        }

        private FileStream Lock()
        {
            Directory.CreateDirectory(directory);
            return new FileStream(Path.Combine(directory, "campaign.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }

        private static CampaignState Read(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length > CampaignCodec.MaxBytes) throw new InvalidDataException("Oversized campaign.");
            using var bytes = new MemoryStream();
            file.CopyTo(bytes);
            return CampaignCodec.Decode(bytes.ToArray());
        }

        private Slot[] Scan()
        {
            var slots = new List<Slot>();
            foreach (string name in new[] { "a.save", "b.save", "c.save" })
            {
                var slot = new Slot { Path = Path.Combine(directory, name) };
                try { slot.State = Read(slot.Path); }
                catch (FileNotFoundException) { }
                catch (InvalidDataException) { slot.Damaged = true; }
                // Permission, storage I/O and newer-version errors must reach the caller.
                slots.Add(slot);
            }
            return slots.OrderByDescending(s => s.Revision).ToArray();
        }

        private static CampaignState Best(Slot[] slots)
        {
            var best = slots[0].State;
            if (best == null) throw new InvalidDataException("No readable campaign. Keep the original files.");
            // Compare every copy tied for newest before applying edits. After
            // a restore even the spare can contain a different checkpoint.
            if (slots[1].Revision == best.Generation)
            {
                byte[] expected = CampaignCodec.Encode(best);
                for (int i = 1; i < slots.Length && slots[i].Revision == best.Generation; i++)
                    if (!expected.SequenceEqual(CampaignCodec.Encode(slots[i].State)))
                        throw new InvalidDataException("Conflicting saves at the same generation.");
            }
            best.Recovered = slots.Any(s => s.Damaged) || slots[1].Revision != best.Generation;
            return best;
        }

        public CampaignState Load()
        {
            using var handle = Lock();
            var state = Best(Scan());
            state.ClockReversed = clock().UtcDateTime.Date < state.LastSeenUtc;
            return state;
        }

        public CampaignState Create()
        {
            using var handle = Lock();
            var slots = Scan();
            if (slots.Any(s => s.Damaged || s.State != null))
                throw new InvalidOperationException("Choose an empty campaign directory. Existing data was preserved.");
            string today = CampaignState.Day(clock().UtcDateTime);
            var state = new CampaignState(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["day"] = "1", ["mission"] = "earth.1", ["checkpoint"] = "arrival",
                ["start"] = today, ["seen"] = today
            });
            return Commit(slots, state);
        }

        /// <summary>Apply one semantic change to the newest save. Present success only on return.
        /// On I/O failure reload before retrying with the same stable reward keys.</summary>
        public CampaignState Update(Action<CampaignEdit> change)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            using var handle = Lock();
            var slots = Scan();
            var draft = Best(slots);
            var today = clock().UtcDateTime.Date;
            draft.ClockReversed = today < draft.LastSeenUtc;
            if (!draft.ClockReversed) draft.Data["seen"] = CampaignState.Day(today);
            change(new CampaignEdit(draft));
            return Commit(slots, draft);
        }

        private static CampaignState Commit(Slot[] slots, CampaignState draft)
        {
            draft.Generation = checked(draft.Generation + 1);
            byte[] bytes = CampaignCodec.Encode(draft);
            CampaignState saved = null;
            // Slot zero is the newest readable file. It stays untouched for the entire
            // transaction. A torn second copy can never invalidate a complete first one.
            for (int index = 2; index >= 1; index--)
            {
                string path = slots[index].Path;
                using (var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush(true);
                }
                saved = Read(path);
                if (!CampaignCodec.Encode(saved).SequenceEqual(bytes))
                    throw new IOException("Campaign verification failed.");
            }
            saved.Recovered = draft.Recovered;
            saved.ClockReversed = draft.ClockReversed;
            return saved;
        }
    }
}
