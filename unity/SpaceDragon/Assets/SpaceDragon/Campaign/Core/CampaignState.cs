using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SpaceDragon.Campaign.Core
{
    // These names are part of the on-disk vocabulary. Keep old spellings readable.
    public enum Offer { Refused, Taken, Redone }
    public enum Promise { Made, Kept }
    public enum Carry { Cradled, Sang, KeptWatch, Shared }
    public enum Habit { Move, Dodge, Choose }
    public enum Direction { Left, Right, Center }
    public enum Helper { Gold, Dragon }

    public sealed class Inventory
    {
        private readonly CampaignState state;
        internal Inventory(CampaignState state) { this.state = state; }
        // The ledger is the balance. There is no second count to drift after a crash.
        public int Count(string item) => state.Group("reward").Where(p => p.Value.StartsWith(
            CampaignState.Id(item) + "/", StringComparison.Ordinal)).Sum(p => CampaignState.Number(p.Value.Split('/')[1]));
        public bool HasComponent(string id) => state.Has("piece", id);
        public bool Installed(string id) => state.Value("piece", id) == "installed";
    }

    public sealed class FreedRegistry
    {
        private readonly CampaignState state;
        internal FreedRegistry(CampaignState state) { this.state = state; }
        public string WorldOf(string id) => state.Value("freed", id);
        public IEnumerable<string> On(string world) => state.Group("freed").Where(p => p.Value == world).Select(p => p.Key);
    }

    public sealed class KeepsakeCards
    {
        private readonly CampaignState state;
        internal KeepsakeCards(CampaignState state) { this.state = state; }
        public DateTime? EarnedUtc(string id) => state.Value("card", id) is string day ?
            CampaignState.Date(day) : (DateTime?)null;
        public IEnumerable<string> InOrder => state.Group("order").OrderBy(p => CampaignState.Number(p.Value)).Select(p => p.Key);
    }

    // A snapshot is read only to callers. Only a store transaction can produce a new one.
    public sealed class CampaignState
    {
        internal readonly Dictionary<string, string> Data;
        internal static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
        internal static string Day(DateTime date) => date.ToString("yyyy-MM-dd", Culture);
        internal static DateTime Date(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", Culture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        internal static int Number(string s) => int.Parse(s, NumberStyles.None, Culture);
        internal static string Id(string id) => id != null && Regex.IsMatch(id, @"\A[a-z][a-z0-9.-]{0,63}\z")
            ? id : throw new ArgumentException("Expected a stable content ID.");
        internal static string World(string id) => MissionRegistry.All.Any(m => m.World == id)
            ? id : throw new ArgumentException("Unknown world.");
        internal static string Kind<T>(T value) where T : struct, Enum => Enum.IsDefined(typeof(T), value)
            ? value.ToString() : throw new ArgumentOutOfRangeException(nameof(value));

        internal CampaignState(Dictionary<string, string> data)
        {
            Data = data;
            Inventory = new Inventory(this);
            Freed = new FreedRegistry(this);
            Cards = new KeepsakeCards(this);
        }

        internal string Value(string group, string id) => Data.TryGetValue(group + "/" + Id(id), out var result) ? result : null;
        internal bool Has(string group, string id) => Value(group, id) != null;
        internal IEnumerable<KeyValuePair<string,string>> Group(string group)
        {
            foreach (var entry in Data)
                if (entry.Key.StartsWith(group + "/", StringComparison.Ordinal))
                    yield return new KeyValuePair<string,string>(entry.Key.Substring(group.Length + 1), entry.Value);
        }
        private T? Choice<T>(string group, string id) where T : struct, Enum =>
            Value(group, id) is string name ? Enum.Parse<T>(name) : (T?)null;

        public long Generation { get; internal set; }
        public bool Recovered { get; internal set; }
        public bool ClockReversed { get; internal set; }
        public int DayCount => Number(Data["day"]);
        public DateTime StartedUtc => Date(Data["start"]);
        public DateTime LastSeenUtc => Date(Data["seen"]);
        public int RealDays(DateTimeOffset now) => ((now.UtcDateTime.Date < LastSeenUtc ?
            LastSeenUtc : now.UtcDateTime.Date) - StartedUtc).Days;
        public string MissionId => Data["mission"];
        public string Checkpoint => Data["checkpoint"];
        public Party Party => Data.TryGetValue("party", out var value) ? ReadParty(value) : null;
        internal static Party ReadParty(string value)
        {
            var roles = value.Split('/');
            if (roles.Length != 2 && roles.Length != 3) throw new ArgumentException("Bad party size.");
            return new Party(roles[0], roles[1], roles.Length == 3 ? roles[2] : null);
        }

        public Inventory Inventory { get; }
        public FreedRegistry Freed { get; }
        public KeepsakeCards Cards { get; }
        public bool Completed(string mission) => Has("done", mission);
        public bool Rewarded(string key) => Has("reward", key);
        public bool Flag(string id) => Has("flag", id);
        public bool Knows(string word) => Has("word", word);
        public bool Stamped(string world) => Has("stamp", world);
        public bool Unlocked(string ending) => Has("ending", ending);
        public bool BrokeYes(string world, int yes) => Data.ContainsKey("yes/" + World(world) + "/" + yes.ToString(Culture));
        public string Shown(string world) => Value("shown", World(world));
        public Offer? OfferAt(string id) => Choice<Offer>("offer", id);
        public Promise? PromiseAt(string id) => Choice<Promise>("promise", id);
        public string Egg => Data.TryGetValue("egg", out var id) ? id : null;
        public Carry? CarriedIn(string mission) => Choice<Carry>("carry", mission);

        // Only the three small histograms survive. Ties give the machine no prediction.
        public int Times(Habit habit, Direction way) =>
            Data.TryGetValue("habit/" + Kind(habit) + "/" + Kind(way), out var n) ? Number(n) : 0;
        public Direction? Predict(Habit habit)
        {
            var ways = Enum.GetValues(typeof(Direction)).Cast<Direction>().OrderByDescending(d => Times(habit, d)).ToArray();
            return Times(habit, ways[0]) > Times(habit, ways[1]) ? ways[0] : (Direction?)null;
        }
    }
}
