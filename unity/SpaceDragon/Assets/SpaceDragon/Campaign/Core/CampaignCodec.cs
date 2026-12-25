using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using static SpaceDragon.Campaign.Core.CampaignState;

namespace SpaceDragon.Campaign.Core
{
    // Every version must load the original fixtures in tools/unity/campaign/tests.
    // Never regenerate them when the format changes. Add a migration and a new file.
    internal static class CampaignCodec
    {
        internal const int MaxBytes = 1024 * 1024;
        private const int Version = 2;
        private static readonly UTF8Encoding Text = new UTF8Encoding(false, true);

        private static string Digest(string payload)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Text.GetBytes(payload)));
        }

        internal static byte[] Encode(CampaignState state)
        {
            Validate(state);
            var rows = state.Data.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + p.Value);
            string payload = "SDC/" + Version.ToString(Culture) + "/" + state.Generation.ToString(Culture) +
                "\n" + string.Join("\n", rows) + "\n";
            byte[] bytes = Text.GetBytes(payload + Digest(payload) + "\n");
            if (bytes.Length > MaxBytes) throw new InvalidDataException("Save exceeds slot limit.");
            return bytes;
        }

        internal static CampaignState Decode(byte[] bytes)
        {
            try
            {
                string[] lines = Text.GetString(bytes).Split('\n');
                Require(lines.Length >= 4 && lines[lines.Length - 1].Length == 0);
                string payload = string.Join("\n", lines, 0, lines.Length - 2) + "\n";
                Require(Digest(payload) == lines[lines.Length - 2]);
                var header = lines[0].Split('/');
                Require(header.Length == 3 && header[0] == "SDC");
                int version = Number(header[1]);
                if (version > Version) throw new NotSupportedException("Use a newer game to open this save.");
                Require(version >= 1);
                var data = new Dictionary<string,string>(StringComparer.Ordinal);
                for (int i = 1; i < lines.Length - 2; i++)
                {
                    var row = lines[i].Split('=');
                    Require(row.Length == 2 && row[0].Length <= 100 && row[1].Length <= 100);
                    data.Add(row[0], row[1]);
                }
                var state = new CampaignState(data) { Generation = long.Parse(header[2],
                    System.Globalization.NumberStyles.None, Culture) };
                if (version == 1) MigrateFirstSchema(state);
                Validate(state);
                return state;
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException ||
                e is OverflowException || e is KeyNotFoundException)
            {
                throw new InvalidDataException("Invalid campaign snapshot.", e);
            }
        }

        // The synthetic first schema had no separate last-seen day, roles or card order.
        // Its content predates the card system. It cannot be a browser or lab save.
        private static void MigrateFirstSchema(CampaignState state)
        {
            foreach (var key in state.Data.Keys)
                Require(key == "start" || key == "day" || key == "mission" || key == "checkpoint" ||
                    key.StartsWith("reward/", StringComparison.Ordinal) || key.StartsWith("piece/", StringComparison.Ordinal));
            state.Data.Add("seen", state.Data["start"]);
            var party = MissionRegistry.Get(state.MissionId).Party;
            if (party != null) state.Data.Add("party", CampaignEdit.Roles(party));
        }

        private static void Require(bool valid)
        {
            if (!valid) throw new InvalidDataException("Invalid campaign data.");
        }

        private static void CheckEnum<T>(string name) where T : struct, Enum =>
            Require(Enum.IsDefined(typeof(T), name));

        private static void Validate(CampaignState s)
        {
            Require(s.Generation > 0 && s.DayCount > 0 && s.StartedUtc <= s.LastSeenUtc);
            var mission = MissionRegistry.Get(s.MissionId);
            Require(!mission.IsWholeFamily || s.Party == null);
            Require(mission.Party == null || s.Party != null);
            Id(s.Checkpoint);
            if (s.Checkpoint == "complete") Require(s.Completed(s.MissionId));
            var totals = new Dictionary<string,int>(StringComparer.Ordinal);
            foreach (var row in s.Data)
            {
                string[] key = row.Key.Split('/');
                string v = row.Value;
                if (key.Length == 1)
                {
                    switch (key[0])
                    {
                        case "mission": case "day": case "start": case "seen": case "checkpoint": break;
                        case "party": ReadParty(v); break;
                        case "egg": Id(v); break;
                        default: throw new InvalidDataException("Unknown campaign field.");
                    }
                    continue;
                }

                if (key[0] == "habit" || key[0] == "yes")
                {
                    Require(key.Length == 3);
                    if (key[0] == "habit")
                    {
                        CheckEnum<Habit>(key[1]);
                        CheckEnum<Direction>(key[2]);
                        Require(Number(v) <= 255);
                    }
                    else
                    {
                        World(key[1]);
                        Require(key[2].Length == 1 && Number(key[2]) >= 1 && Number(key[2]) <= 5 && v == "1");
                    }
                    continue;
                }

                Require(key.Length == 2);
                string id = Id(key[1]);
                switch (key[0])
                {
                    case "flag": case "word": case "ending": Require(v == "1"); break;
                    case "stamp": World(id); Require(v == "1"); break;
                    case "shown": World(id); Id(v); break;
                    case "freed": World(v); break;
                    case "done": MissionRegistry.Get(id); Require(v == "1" && s.Cards.EarnedUtc(id).HasValue); break;
                    case "piece": Require(v == "recovered" || v == "installed"); break;
                    case "promise": CheckEnum<Promise>(v); break;
                    case "offer": CheckEnum<Offer>(v); break;
                    case "carry": Require(MissionRegistry.Get(id).World == "hatchery"); CheckEnum<Carry>(v); break;
                    case "card": Require(s.Has("order", id)); break;
                    case "order": Require(s.Has("card", id)); break;
                    case "reward":
                        var reward = v.Split('/');
                        Require(reward.Length == 2);
                        string item = Id(reward[0]);
                        int quantity = Number(reward[1]);
                        Require(quantity > 0);
                        totals.TryGetValue(item, out var balance);
                        totals[item] = checked(balance + quantity);
                        break;
                    default: throw new InvalidDataException("Unknown campaign entry.");
                }
            }
            Require((s.Egg != null) == s.Group("carry").Any());
            int sequence = 0;
            var earliest = s.StartedUtc;
            foreach (string card in s.Cards.InOrder)
            {
                Require(Number(s.Value("order", card)) == ++sequence);
                DateTime earned = s.Cards.EarnedUtc(card).Value;
                Require(earned >= earliest && earned <= s.LastSeenUtc);
                earliest = earned;
            }
        }
    }
}
