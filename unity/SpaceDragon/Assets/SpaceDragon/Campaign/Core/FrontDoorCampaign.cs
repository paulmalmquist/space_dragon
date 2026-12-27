using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SpaceDragon.Campaign.Core
{
    public enum FrontDoorRoute { Opening, Blocks, Drive, Home, Playground, Arena, Relay, Dogfight, Launch }
    public enum FrontDoorMilestone { Pod, Map, Assembly, Installed, Pickup, Returned }

    /// <summary>A view of the verified campaign. Never count scene visits or menu presses.</summary>
    public sealed class FrontDoorTitle
    {
        public bool Started { get; }
        public int Day { get; } = 1;
        public bool DayCard { get; }
        public int Recovered { get; }
        public int Pieces { get; }
        public int Notes { get; }
        public FrontDoorRoute Next { get; } = FrontDoorRoute.Opening;
        internal string SunriseKey => "door.sunrise." + Day.ToString(CampaignState.Culture);

        public FrontDoorTitle(CampaignState state)
        {
            if (state == null) return;
            Started = true;
            Day = state.DayCount;
            DayCard = Day > 1 && !state.Flag(SunriseKey);
            Recovered = state.Group("piece").Count();
            Pieces = state.Group("piece").Count(p => p.Value == "installed");
            Notes = state.Inventory.Count("sos-note");

            // Don't send an existing later story save into a stand-in for an unbuilt mission.
            if (state.MissionId != "earth.1" || state.Completed("earth.1") ||
                state.Inventory.Installed(FrontDoorCampaign.Fragment)) Next = FrontDoorRoute.Home;
            else if (state.Inventory.Installed(FrontDoorCampaign.Assembly)) Next = FrontDoorRoute.Drive;
            else if (state.Inventory.Installed(FrontDoorCampaign.Core)) Next = FrontDoorRoute.Blocks;
        }
    }

    /// <summary>
    /// The three playable stops are checkpoints within the opening, not a new chapter order.
    /// The scene saves own the finer detail (position, shapes, help and driving checkpoints).
    /// </summary>
    public sealed class FrontDoorCampaign
    {
        internal const string Core = "door.core", Assembly = "door.assembly", Fragment = "door.garden";
        private readonly string root;
        private readonly Func<DateTimeOffset> clock;
        private string active;
        private CampaignStore store;
        public CampaignState State { get; private set; }
        public FrontDoorTitle Title { get; private set; } = new FrontDoorTitle(null);
        public bool NeedsRecovery { get; private set; }
        public string SlotId { get; private set; } = "initial";

        public FrontDoorCampaign(string directory, Func<DateTimeOffset> utcNow = null)
        {
            root = Path.GetFullPath(directory);
            clock = utcNow;
            active = LatestSlot();
            if (active != null) SlotId = active.Substring(active.Length - 32);
            store = new CampaignStore(active ?? root, clock);
            if (active == null && !new[] { "a.save", "b.save", "c.save" }
                .Any(name => File.Exists(Path.Combine(root, name)))) return;

            Restore();
        }

        private void Restore()
        {
            try { Present(store.Load()); }
            catch (InvalidDataException) { NeedsRecovery = true; }
            catch (NotSupportedException) { NeedsRecovery = true; }
        }

        private void Present(CampaignState saved)
        {
            State = saved;
            Title = new FrontDoorTitle(saved);
            NeedsRecovery = false;
        }

        private void CheckSlot()
        {
            if (active != LatestSlot()) throw new IOException("The family changed. Reopen the campaign.");
        }

        public void Begin()
        {
            if (NeedsRecovery) throw new InvalidOperationException("Keep the original campaign for recovery.");
            CheckSlot();
            if (State != null) return;
            try { Present(store.Create()); }
            catch (InvalidOperationException)
            {
                // A previous Create may have written one complete copy before I/O
                // failed. On a retry, use it rather than trying to overwrite it.
                Restore();
                if (NeedsRecovery) throw new InvalidDataException("Could not recover the first save.");
            }
        }

        public void AcknowledgeDay()
        {
            if (!Title.DayCard) return;
            CheckSlot();
            string sunrise = Title.SunriseKey;
            Present(store.Update(edit => edit.SetFlag(sunrise)));
        }

        /// <summary>
        /// Supply only verified scene checkpoints. A completed handoff proves the earlier
        /// pickup too, including after a quit between the scene save and this transaction.
        /// </summary>
        public bool Record(FrontDoorRoute route, FrontDoorMilestone milestone)
        {
            if (State == null || route != Title.Next) return false;
            string piece;
            bool attached;
            switch (route)
            {
                case FrontDoorRoute.Opening:
                    if (milestone != FrontDoorMilestone.Pod && milestone != FrontDoorMilestone.Map) return false;
                    piece = Core;
                    attached = milestone == FrontDoorMilestone.Map;
                    break;
                case FrontDoorRoute.Blocks:
                    if (milestone != FrontDoorMilestone.Assembly && milestone != FrontDoorMilestone.Installed) return false;
                    piece = Assembly;
                    attached = milestone == FrontDoorMilestone.Installed;
                    break;
                case FrontDoorRoute.Drive:
                    if (milestone != FrontDoorMilestone.Pickup && milestone != FrontDoorMilestone.Returned) return false;
                    piece = Fragment;
                    attached = milestone == FrontDoorMilestone.Returned;
                    break;
                default: return false;
            }
            if (!attached && State.Inventory.HasComponent(piece)) return false;
            // A delayed pickup must not rewind a newer completed handoff.
            CheckSlot();
            Present(store.Load());
            if (route != Title.Next || (!attached && State.Inventory.HasComponent(piece))) return false;
            int tomorrow = checked(Title.Day + 1);
            Present(store.Update(edit =>
            {
                edit.Recover(piece);
                if (!attached)
                {
                    edit.Checkpoint(piece + ".carrying");
                    return;
                }
                edit.Install(piece);
                edit.Reward(piece, "sos-note");
                edit.KeepCard(piece);
                edit.Checkpoint(piece + ".home");
                edit.Sunrise(tomorrow);
            }));
            return true;
        }

        // Only a completed rename selects a new family. Numbering ignores clock changes.
        // Leave the previous directory, broken copies and any interrupted staging area alone.
        private string LatestSlot() => !Directory.Exists(root) ? null :
            Directory.EnumerateDirectories(root, "slot-*")
                .Where(path => Regex.IsMatch(Path.GetFileName(path), @"\Aslot-[0-9]{8}-[a-f0-9]{32}\z"))
                .OrderBy(path => path, StringComparer.Ordinal).LastOrDefault();

        /// <summary>Call only after an explicit confirmation. Scene saves also use the fresh ID.</summary>
        public string StartOver()
        {
            CheckSlot();
            int next = active == null ? 1 : CampaignState.Number(Path.GetFileName(active).Substring(5, 8)) + 1;
            if (next > 99999999) throw new IOException("No more local slots.");
            string id = Guid.NewGuid().ToString("N");
            string staged = Path.Combine(root, "pending-" + id);
            string target = Path.Combine(root, "slot-" + next.ToString("D8", CampaignState.Culture) + "-" + id);
            var first = new CampaignStore(staged, clock).Create();
            Directory.Move(staged, target);
            active = target;
            store = new CampaignStore(target, clock);
            SlotId = id;
            Present(first);
            return id;
        }
    }
}
