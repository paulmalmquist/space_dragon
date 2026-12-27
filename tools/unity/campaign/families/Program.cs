using System;
using System.Globalization;
using System.IO;
using System.Linq;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.Campaign.Families
{
    // An offline rehearsal. Only stable IDs and choices enter the save.
    internal static class Program
    {
        private enum Route { ByHand, TakeEveryOffer, Mix }

        private static int Day(Mission slot) => slot.World switch
        {
            "earth" => Math.Min(8, slot.Number),
            "crossing" => 9,
            "market" => 9 + slot.Number,
            "hatchery" => 15 + slot.Number,
            "spires" => 21 + slot.Number,
            "forge" => 27 + slot.Number,
            "viera" => 36 + slot.Number,
            "secret" => 47,
            _ => throw new ArgumentException("Missing rehearsal day.")
        };

        private static void Choices(CampaignEdit edit, Mission slot, Route route)
        {
            bool hand = route == Route.ByHand, mix = route == Route.Mix;
            if (slot.World == "earth" && slot.Number <= 8)
            {
                string piece = slot.Number == 1 ? "core" : slot.Number == 8 ? "bridge" : slot.Id;
                edit.Recover(piece);
                edit.Install(piece);
                edit.Reward(piece, "sos-note");
            }

            if (slot.World == "hatchery")
            {
                string egg = hand ? "speckled" : mix ? "striped" : "blue";
                edit.CarryEgg(egg, hand ? Carry.Sang : mix
                    ? (slot.Number % 2 == 1 ? Carry.Shared : Carry.KeptWatch)
                    : Carry.Cradled);
            }

            if (slot.World == "spires")
            {
                edit.Decide(Helper.Gold, slot.Id, !hand && (!mix || slot.Number % 2 == 0));
                edit.Observe(Habit.Move, hand ? Direction.Left : mix ? Direction.Center : Direction.Right);
                edit.Observe(Habit.Dodge, hand ? Direction.Right : mix ? Direction.Left : Direction.Center);
                edit.Observe(Habit.Choose, hand ? Direction.Center : mix ? Direction.Right : Direction.Left);
            }

            if (slot.World == "market" || slot.World == "hatchery" ||
                slot.World == "spires" || slot.World == "forge")
                edit.BreakYes(slot.World, 6 - slot.Number);

            switch (slot.Id)
            {
                case "earth.1":
                    edit.Decide(Helper.Dragon, "first-flight", true);
                    break;
                case "earth.2":
                    edit.Learn("help");
                    break;
                case "earth.3":
                    edit.SetFlag("dragon-named");
                    break;
                case "earth.9":
                    edit.SetFlag("clock-taken");
                    edit.Show("earth", hand ? "blocks" : mix ? "cart" : "towel");
                    break;
                case "crossing.1":
                    edit.Show("crossing", hand ? "hum" : mix ? "chorus" : "watch");
                    break;
                case "market.1":
                    edit.Free("otter", "market");
                    edit.Reward("bell-trade", "bell");
                    edit.Decide(Helper.Gold, "pottery", !hand);
                    edit.Decide(Helper.Gold, "fruit", !hand && !mix);
                    edit.Decide(Helper.Gold, "hats", !hand);
                    break;
                case "market.2":
                    edit.MakePromise("wave");
                    break;
                case "market.5":
                    if (mix) edit.RedoByHand("pottery");
                    edit.Show("market", hand ? "bell" : mix ? "pears" : "blanket");
                    break;
                case "hatchery.5":
                    edit.Show("hatchery", hand ? "song" : mix ? "turns" : "warmth");
                    break;
                case "spires.5":
                    edit.Show("spires", hand ? "clouds" : mix ? "rays" : "sunset");
                    break;
                case "forge.5":
                    edit.Show("forge", hand ? "chain" : mix ? "leap" : "fire");
                    break;
                case "viera.5":
                    edit.Show("viera", hand ? "goodbye" : mix ? "shelter" : "rest");
                    break;
                case "secret.5":
                    if (!mix) edit.KeepPromise("wave");
                    edit.Unlock(mix ? "long-way" : "let-them-grow");
                    break;
            }
            if (slot.Number == 5 && slot.World != "earth" && slot.World != "secret")
                edit.Stamp(slot.World);
        }

        // Simulate quitting before the return and retrying the handoff. Later chapters
        // are saved objectives here, not claims that those scenes have been built.
        private static void CheckReturn(FrontDoorCampaign door, Mission slot, string checkpoint, int cards)
        {
            var saved = door.State;
            int installed = Math.Min(8, Day(slot));
            if (saved == null || saved.MissionId != slot.Id || saved.Checkpoint != checkpoint ||
                saved.Party?.Leader != slot.Party?.Leader || saved.Party?.Sidekick != slot.Party?.Sidekick ||
                saved.Party?.Support != slot.Party?.Support || door.Title.Day != Day(slot) ||
                door.Title.Recovered != installed || door.Title.Pieces != installed ||
                door.Title.Notes != installed || saved.Cards.InOrder.Count() != cards)
                throw new InvalidDataException("Lost a family checkpoint or repeated a reward in " + slot.Id);
        }

        private static CampaignState Play(Route route)
        {
            var directory = Directory.CreateTempSubdirectory("dragon-rehearsal-");
            try
            {
                var start = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
                var now = start;
                var store = new CampaignStore(directory.FullName, () => now);
                FrontDoorCampaign Open() => new FrontDoorCampaign(directory.FullName, () => now);
                Open().Begin();
                foreach (var slot in MissionRegistry.All)
                {
                    int day = Day(slot);
                    now = slot.World == "secret" ? start.AddYears(4) : start.AddDays(day - 1);
                    var prior = store.Load();
                    bool actOne = slot.World == "earth" || slot.World == "crossing";
                    if (actOne)
                    {
                        store.Update(edit =>
                        {
                            edit.Sunrise(day);
                            edit.Begin(slot.Id);
                            Choices(edit, slot, route);
                            edit.Checkpoint("return");
                        });
                        var resumed = Open();
                        CheckReturn(resumed, slot, "return", slot.Chapter.Value - 1);
                        if (resumed.Title.DayCard != (day > prior.DayCount))
                            throw new InvalidDataException("Wrong sunrise for " + slot.Id);
                        resumed.AcknowledgeDay();
                    }
                    store.Update(edit =>
                    {
                        for (int d = prior.DayCount + 1; d <= day; d++) edit.Sunrise(d);
                        edit.Begin(slot.Id);
                        Choices(edit, slot, route);
                        edit.Finish();
                    });
                    if (actOne)
                    {
                        var resumed = Open();
                        CheckReturn(resumed, slot, "complete", slot.Chapter.Value);
                        if (resumed.Title.DayCard) throw new InvalidDataException("Repeated sunrise in " + slot.Id);
                    }
                }

                var saved = store.Load();
                if (saved.DayCount != 47 || saved.OfferAt("first-flight") != null ||
                    saved.RealDays(now) != (now - start).Days ||
                    !saved.PromiseAt("wave").HasValue || !saved.Inventory.Installed("bridge") ||
                    MissionRegistry.All.Any(m => !saved.Completed(m.Id) || !saved.Cards.EarnedUtc(m.Id).HasValue ||
                        (m.World == "hatchery" && !saved.CarriedIn(m.Id).HasValue) ||
                        (m.World == "spires" && !saved.OfferAt(m.Id).HasValue) ||
                        (m.PlanningId != null && m.World != "secret" && !saved.Stamped(m.World))))
                    throw new InvalidDataException("The rehearsal did not survive reloading.");
                return saved;
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }

        private static string Date(DateTime? value) =>
            value.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

        private static string Street(CampaignState s) =>
            (s.OfferAt("pottery"), s.OfferAt("fruit"), s.OfferAt("hats")) switch
            {
                (Offer.Refused, Offer.Refused, Offer.Refused) => "pots, fruit and hats all sing",
                (Offer.Taken, Offer.Taken, Offer.Taken) => "the three gold stalls stay quiet",
                (Offer.Redone, Offer.Refused, Offer.Taken) => "the pots sing again beside the fruit, while the gold hats stay quiet",
                _ => throw new InvalidDataException("Unexpected stall choices.")
            };

        private static string Egg(CampaignState s) =>
            (s.CarriedIn("hatchery.1"), s.CarriedIn("hatchery.2")) switch
            {
                (Carry.Sang, Carry.Sang) => $"sings to the {s.Egg} egg",
                (Carry.Cradled, Carry.Cradled) => $"cradles the {s.Egg} egg",
                (Carry.Shared, Carry.KeptWatch) => $"passes the {s.Egg} egg back and forth and takes turns on watch",
                _ => throw new InvalidDataException("Unexpected egg journey.")
            };

        private static string Climb(CampaignState s)
        {
            var rides = MissionRegistry.All.Where(m => m.World == "spires" && s.OfferAt(m.Id) == Offer.Taken)
                .Select(m => m.Number).ToArray();
            if (rides.Length == 0) return "climbs every stretch";
            if (rides.Length == 5) return "rides every lift";
            if (rides.SequenceEqual(new[] { 2, 4 })) return "rides the second and fourth lifts, then climbs to the top";
            throw new InvalidDataException("Unexpected lift choices.");
        }

        private static string DirectionOf(CampaignState s, Habit habit) =>
            s.Predict(habit)?.ToString().ToLowerInvariant() ?? "unknown";

        private static string Prediction(CampaignState s) =>
            $"move {DirectionOf(s, Habit.Move)}, dodge {DirectionOf(s, Habit.Dodge)}, choose the {DirectionOf(s, Habit.Choose)} door";

        private static void Main()
        {
            // These are independent example decisions. An Offer does not cause an ending.
            var kite = Play(Route.ByHand);
            var reed = Play(Route.TakeEveryOffer);
            var pine = Play(Route.Mix);

            Console.WriteLine("# Three families, one journey\n");
            Console.WriteLine("Kite does every job by hand. Reed accepts every gold Offer. Pine tries both. " +
                "These invented saves illustrate scenes a later game could show. The dates are simulated.\n");

            Console.WriteLine("## Days 1–9 · Earth and the Crossing\n");
            Console.WriteLine($"All three begin on {Date(kite.StartedUtc)}. Kite remembers the {kite.Shown("earth")}, " +
                $"Reed the {reed.Shown("earth")} and Pine the {pine.Shown("earth")}. " +
                $"At Lantern Rock, Kite offers a {kite.Shown("crossing")}, Reed takes a turn on {reed.Shown("crossing")} " +
                $"and Pine starts a {pine.Shown("crossing")}. The dragon helps all three.\n");

            Console.WriteLine("## Days 10–14 · Market Moon\n");
            Console.WriteLine($"On Kite’s street, {Street(kite)}. On Reed’s, {Street(reed)}. " +
                $"On Pine’s, {Street(pine)}. Each family leaves with a promise to wave.\n");

            Console.WriteLine("## Days 16–20 · Hatchery\n");
            Console.WriteLine($"Morrow copies the gift each family showed him. Kite sees a shelf of identical {kite.Shown("market")}s, " +
                $"Reed a stack of {reed.Shown("market")}s and Pine a basket of {pine.Shown("market")}. " +
                $"Kite {Egg(kite)}. Reed {Egg(reed)}. Pine {Egg(pine)}.\n");

            Console.WriteLine("## Days 22–26 · Climbing Spires\n");
            Console.WriteLine($"A gold echo on the mountain imitates Kite’s {kite.Shown("hatchery")}, Reed’s {reed.Shown("hatchery")} " +
                $"and Pine’s {pine.Shown("hatchery")} on watch. Kite {Climb(kite)}. Reed {Climb(reed)}. Pine {Climb(pine)}.\n");

            Console.WriteLine("## Days 28–32 · Forge Ring\n");
            Console.WriteLine($"The Forge repeats the views that made each family stop. Kite sees {kite.Shown("spires")}, " +
                $"Reed sees a {reed.Shown("spires")} and Pine sees {pine.Shown("spires")} of sunlight. " +
                $"The machine expects Kite to {Prediction(kite)}. It expects Reed to {Prediction(reed)} " +
                $"and Pine to {Prediction(pine)}.\n");

            Console.WriteLine("## Days 37–41 · Viera\n");
            Console.WriteLine($"When Morrow admits he’s afraid, Kite remembers the {kite.Shown("forge")}, " +
                $"Reed the {reed.Shown("forge")} and Pine the {pine.Shown("forge")} at the Forge. " +
                "For once, his fear could be real.\n");

            Console.WriteLine($"## Day {pine.DayCount} · Back home\n");
            Console.WriteLine($"The lantern card dates to {Date(pine.Cards.EarnedUtc("market.2"))}. " +
                $"The return card dates to {Date(pine.Cards.EarnedUtc("secret.1"))}, {pine.LastSeenUtc.Year - pine.StartedUtc.Year} calendar years after the save began. " +
                "Only 47 days have passed for the travelers. Decades have passed on Earth.\n");
            foreach (var pair in new[] { ("Kite", kite), ("Reed", reed), ("Pine", pine) })
            {
                var s = pair.Item2;
                string wave = s.PromiseAt("wave") == Promise.Kept ? "waves around the bend" : "still has a wave to give";
                string ending = s.Unlocked("long-way") ? "The Long Way" :
                    s.Unlocked("let-them-grow") ? "Let Them Grow" : throw new InvalidDataException("Missing ending.");
                Console.WriteLine($"**{pair.Item1}** remembers the {s.Shown("viera")}, {wave} and chooses *{ending}*.\n");
            }
            Console.WriteLine("The ending is a separate choice. Accepting help never decides it.");
        }
    }
}
