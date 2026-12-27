using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpaceDragon.Campaign.Core
{
    /// <summary>The items in Mama's bag (SD-142, PROPOSED list in docs/story/TEAM_UPS.md).</summary>
    public enum Supply { OrangeSlice, Crackers, Water, JuiceBox, BraveSticker, HighFive, Hug }

    /// <summary>
    /// SD-162, Paul on December 27: "Mommy is in charge of supplies before embarking on a mission."
    /// Before every field mission Maria packs the bag, whether she goes or stays home ("Mama packed you
    /// snacks"). Packing is by pictures only. It can never stop a mission: an idle player gets Maria's own
    /// balanced bag, and no mission needs any item. Rules only; the packing scene draws from this.
    /// </summary>
    public sealed class MissionSupplies
    {
        public const int Capacity = 6, MostOfOne = 3;
        /// <summary>Seconds without a touch before Maria packs the bag herself (help, not mastery).</summary>
        public const double HelpSeconds = 10;

        static readonly Supply[] Balanced = { Supply.Water, Supply.OrangeSlice, Supply.Crackers, Supply.BraveSticker, Supply.JuiceBox, Supply.Hug };
        readonly int[] counts = new int[7];
        int[] phaseStart = new int[7];
        double idle;

        public string MissionId { get; }
        public Party Party { get; }
        public bool Embarked { get; private set; }
        /// <summary>True when Maria packed it for an idle player. Help never counts as the player's own packing.</summary>
        public bool PackedByHelp { get; private set; }
        /// <summary>Maria on the mission hands items out herself; otherwise the party carries the bag she packed.</summary>
        public bool MariaGoes => Party.Leader == "maria" || Party.Sidekick == "maria" || Party.Support == "maria";

        public MissionSupplies(string missionId, Party party)
        {
            if (party == null) throw new ArgumentException("Supplies are packed for a field mission with a party.", nameof(party));
            MissionId = missionId ?? throw new ArgumentNullException(nameof(missionId));
            Party = party;
        }

        /// <summary>Packing for a mission in the registry. Whole-family scenes have no bag to pack.</summary>
        public static MissionSupplies For(string missionId) => new MissionSupplies(missionId, MissionRegistry.Get(missionId).Party);

        public int Total { get { int sum = 0; foreach (int n in counts) sum += n; return sum; } }
        public int Count(Supply item) => counts[(int)item];
        public bool IsFull => Total >= Capacity;

        /// <summary>A hug is one of a kind; everything else up to three.</summary>
        public static int Limit(Supply item) => item == Supply.Hug ? 1 : MostOfOne;

        public bool Add(Supply item)
        {
            if (Embarked || !Known(item) || IsFull || counts[(int)item] >= Limit(item)) return false;
            counts[(int)item]++; idle = 0;
            return true;
        }

        public bool Remove(Supply item)
        {
            if (Embarked || !Known(item) || counts[(int)item] == 0) return false;
            counts[(int)item]--; idle = 0;
            return true;
        }

        /// <summary>Time in the packing scene. After ten idle seconds Maria fills the bag and the party can go.</summary>
        public void Tick(double dt)
        {
            if (Embarked || double.IsNaN(dt) || double.IsInfinity(dt) || dt <= 0) return;
            idle += dt;
            if (idle >= HelpSeconds && Total == 0) { FillBalanced(); PackedByHelp = true; }
        }

        /// <summary>True once the bag holds anything, so the door glows. Embark works either way.</summary>
        public bool ReadyToGo => Total > 0;

        /// <summary>Close the bag and set off. Always succeeds; an empty bag gets Maria's balanced pack.
        /// Calling it again changes nothing, so a repeated trigger can't double the bag.</summary>
        public bool Embark()
        {
            if (Embarked) return true;
            if (Total == 0) { FillBalanced(); PackedByHelp = true; }
            Embarked = true;
            MarkPhaseStart();
            return true;
        }

        /// <summary>Use one item on the mission. False when none is left; never blocks progress.</summary>
        public bool Use(Supply item)
        {
            if (!Embarked || !Known(item) || counts[(int)item] == 0) return false;
            counts[(int)item]--;
            return true;
        }

        /// <summary>A phase starts: remember the bag so a bonk can put it back.</summary>
        public void MarkPhaseStart() => phaseStart = (int[])counts.Clone();

        /// <summary>A bonk restarts the phase with the bag as it was at the phase start. Nothing is lost.</summary>
        public void RestartPhase() => Array.Copy(phaseStart, counts, counts.Length);

        /// <summary>Refilled at home or aboard the dragon after the mission, so the next one packs fresh.</summary>
        public static MissionSupplies Refill(string missionId, Party party) => new MissionSupplies(missionId, party);

        void FillBalanced() { foreach (var item in Balanced) if (Total < Capacity && counts[(int)item] < Limit(item)) counts[(int)item]++; }

        static bool Known(Supply item) => (int)item >= 0 && (int)item < 7;

        /// <summary>One line for the save: "v1|mission|embarked|help|counts|phase-start".</summary>
        public string Encode()
        {
            var text = new StringBuilder("v1|").Append(MissionId).Append('|').Append(Embarked ? '1' : '0').Append('|').Append(PackedByHelp ? '1' : '0').Append('|');
            Join(text, counts).Append('|');
            return Join(text, phaseStart).ToString();
        }

        public static MissionSupplies Decode(string line, Party party)
        {
            var parts = (line ?? "").Split('|');
            if (parts.Length != 6 || parts[0] != "v1") throw new FormatException("Unknown supplies line.");
            var bag = new MissionSupplies(parts[1], party);
            bag.Embarked = Flag(parts[2]); bag.PackedByHelp = Flag(parts[3]);
            Read(parts[4], bag.counts); Read(parts[5], bag.phaseStart);
            int total = bag.Total, start = 0;
            foreach (int n in bag.phaseStart) start += n;
            if (total > Capacity || start > Capacity) throw new FormatException("Bag holds more than it can.");
            for (int i = 0; i < 7; i++)
                if (bag.counts[i] > Limit((Supply)i) || bag.phaseStart[i] > Limit((Supply)i)) throw new FormatException("Too many of one item.");
            return bag;
        }

        static StringBuilder Join(StringBuilder text, int[] values)
        {
            for (int i = 0; i < values.Length; i++) { if (i > 0) text.Append(','); text.Append(values[i].ToString(CultureInfo.InvariantCulture)); }
            return text;
        }

        static bool Flag(string value) => value == "1" ? true : value == "0" ? false : throw new FormatException("Bad flag.");

        static void Read(string value, int[] into)
        {
            var numbers = value.Split(',');
            if (numbers.Length != into.Length) throw new FormatException("Wrong number of items.");
            for (int i = 0; i < into.Length; i++)
                if (!int.TryParse(numbers[i], NumberStyles.None, CultureInfo.InvariantCulture, out into[i])) throw new FormatException("Bad count.");
        }
    }
}
