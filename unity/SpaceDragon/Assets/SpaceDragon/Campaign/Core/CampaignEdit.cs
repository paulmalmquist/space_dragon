using System;
using System.Collections.Generic;
using System.Linq;
using static SpaceDragon.Campaign.Core.CampaignState;

namespace SpaceDragon.Campaign.Core
{
    // Short-lived transaction. Changes take effect together when Update returns.
    public sealed class CampaignEdit
    {
        private readonly CampaignState state;
        private Dictionary<string,string> Data => state.Data;

        internal CampaignEdit(CampaignState draft) { state = draft; }
        private bool Once(string key, string value = "1")
        {
            if (!Data.TryGetValue(key, out var old)) { Data.Add(key, value); return true; }
            if (old != value) throw new InvalidOperationException("Conflicting fact for " + key);
            return false;
        }

        public void Sunrise(int day)
        {
            if (day == state.DayCount) return;
            if (day != checked(state.DayCount + 1)) throw new ArgumentOutOfRangeException(nameof(day));
            Data["day"] = day.ToString(Culture);
        }

        public void Begin(string mission, Party party = null)
        {
            var slot = MissionRegistry.Get(mission);
            if (slot.IsWholeFamily && party != null) throw new ArgumentException("No active roster here.");
            if (mission == state.MissionId && state.Checkpoint != "complete")
            {
                if (party == null || (state.Party != null && Roles(party) == Roles(state.Party))) return;
                if (state.Checkpoint != "arrival") throw new InvalidOperationException("Resume the saved party.");
            }
            Data["mission"] = slot.Id;
            Data["checkpoint"] = "arrival";
            Data.Remove("party");
            party = party ?? slot.Party;
            if (party != null) Data["party"] = Roles(party);
        }

        internal static string Roles(Party party) => party.Leader + "/" + party.Sidekick +
            (party.Support == null ? "" : "/" + party.Support);

        public void Checkpoint(string id)
        {
            if (id == "complete" || state.Checkpoint == "complete")
                throw new InvalidOperationException("Use Finish for completion and Begin for replay.");
            Data["checkpoint"] = Id(id);
        }

        public void Finish()
        {
            KeepCard(state.MissionId);
            Once("done/" + state.MissionId);
            Data["checkpoint"] = "complete";
        }

        public bool Reward(string key, string item, int count = 1)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            return Once("reward/" + Id(key), Id(item) + "/" + count.ToString(Culture));
        }

        public bool Recover(string piece)
        {
            if (state.Inventory.HasComponent(piece)) return false;
            return Once("piece/" + Id(piece), "recovered");
        }

        public void Install(string piece)
        {
            if (!state.Inventory.HasComponent(piece)) throw new InvalidOperationException("Recover the piece first.");
            Data["piece/" + Id(piece)] = "installed";
        }

        public void Learn(string word) => Once("word/" + Id(word));
        public void SetFlag(string flag) => Once("flag/" + Id(flag));
        public void Stamp(string world) => Once("stamp/" + World(world));
        public void Unlock(string ending) => Once("ending/" + Id(ending));
        public void Free(string id, string world) => Once("freed/" + Id(id), World(world));
        public void Show(string world, string fact) => Once("shown/" + World(world), Id(fact));

        public void BreakYes(string world, int yes)
        {
            if (yes < 1 || yes > 5) throw new ArgumentOutOfRangeException(nameof(yes));
            Once("yes/" + World(world) + "/" + yes.ToString(Culture));
        }

        public void KeepCard(string card)
        {
            if (state.Cards.EarnedUtc(card).HasValue) return;
            Once("card/" + Id(card), Data["seen"]);
            Once("order/" + card, (state.Group("order").Count() + 1).ToString(Culture));
        }

        public void Decide(Helper source, string offer, bool accept)
        {
            if (source == Helper.Dragon) return;
            if (source != Helper.Gold) throw new ArgumentOutOfRangeException(nameof(source));
            if (state.OfferAt(offer) == Offer.Redone) return;
            Once("offer/" + Id(offer), Kind(accept ? Offer.Taken : Offer.Refused));
        }

        public void RedoByHand(string offer)
        {
            var old = state.OfferAt(offer);
            if (old != Offer.Taken && old != Offer.Redone) throw new InvalidOperationException("No taken Offer.");
            Data["offer/" + Id(offer)] = Kind(Offer.Redone);
        }

        public void MakePromise(string id)
        {
            if (state.PromiseAt(id) == null) Once("promise/" + Id(id), Kind(Promise.Made));
        }
        public void KeepPromise(string id)
        {
            if (state.PromiseAt(id) == null) throw new InvalidOperationException("No such promise.");
            Data["promise/" + Id(id)] = Kind(Promise.Kept);
        }

        public void CarryEgg(string egg, Carry how)
        {
            if (MissionRegistry.Get(state.MissionId).World != "hatchery")
                throw new InvalidOperationException("The egg belongs to the Hatchery.");
            Once("egg", Id(egg));
            Once("carry/" + state.MissionId, Kind(how));
        }

        public void Observe(Habit habit, Direction direction)
        {
            int count = state.Times(habit, direction);
            // Bound the memory and let a new way of playing eventually outweigh the old one.
            if (count >= 255)
            {
                foreach (Direction way in Enum.GetValues(typeof(Direction)))
                    Data["habit/" + Kind(habit) + "/" + Kind(way)] = (state.Times(habit, way) / 2).ToString(Culture);
            }
            Data["habit/" + Kind(habit) + "/" + Kind(direction)] = (state.Times(habit, direction) + 1).ToString(Culture);
        }
    }
}
