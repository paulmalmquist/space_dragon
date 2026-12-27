using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.Campaign.Tests
{
    public sealed class RecoveryTests
    {
        private string root;
        private string Slot(string slot) => Path.Combine(root, slot + ".save");
        private CampaignStore Open() => new CampaignStore(root, () => new DateTimeOffset(2031, 1, 1, 0, 0, 0, TimeSpan.Zero));

        [SetUp]
        public void Setup() => root = Directory.CreateTempSubdirectory("recovery-").FullName;
        [TearDown]
        public void Cleanup() => Directory.Delete(root, true);

        private static byte[] Fixture(string version) =>
            File.ReadAllBytes(Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", version + ".save"));

        // Permanent upgrade contract. Keep every previous fixture and its hash unchanged.
        [TestCase("v1", "684ebc98266399c10f9616396fec8baf94bdbafb58b8df5f43fe07416e617763")]
        [TestCase("v2", "d28270597b933d356af966cd19ddd9abebe12f4b373345f2f38a9f5e0415e444")]
        public void EveryReleasedFormatMustRemainReadable(string version, string sha)
        {
            byte[] original = Fixture(version);
            Assert.That(Convert.ToHexString(SHA256.HashData(original)).ToLowerInvariant(), Is.EqualTo(sha));
            File.WriteAllBytes(Slot("a"), original);
            var s = Open().Load();
            bool old = version == "v1";
            Assert.That(s.DayCount, Is.EqualTo(old ? 5 : 16));
            Assert.That(s.Party.Leader, Is.EqualTo(old ? "paul" : "luke"));
            Assert.That(s.Checkpoint, Is.EqualTo(old ? "loading" : "nest"));
            Assert.That(s.Inventory.HasComponent("wing"));
            Assert.That(s.Inventory.Installed("wing"), Is.EqualTo(!old));
            Assert.That(s.StartedUtc, Is.EqualTo(old ? new DateTime(2026, 1, 1) : new DateTime(2026, 12, 24)));
            Assert.That(s.Inventory.Count("shell"), Is.EqualTo(old ? 2 : 3));
            if (!old)
            {
                Assert.That(s.OfferAt("crate"), Is.EqualTo(Offer.Redone));
                Assert.That(s.Cards.InOrder, Is.EqualTo(new[] { "earth.1", "market.2", "blue.song" }));
                Assert.That(s.Cards.EarnedUtc("blue.song"), Is.EqualTo(new DateTime(2027, 1, 8)));
                Assert.That(s.CarriedIn("hatchery.1"), Is.EqualTo(Carry.Sang));
                Assert.That(s.Predict(Habit.Dodge), Is.EqualTo(Direction.Left));
                Assert.That(s.Freed.WorldOf("otter.1"), Is.EqualTo("market"));
                Assert.That(s.PromiseAt("wave"), Is.EqualTo(Promise.Made));
                Assert.That(s.Shown("market"), Is.EqualTo("bell"));
                Assert.That(s.Stamped("market") && s.BrokeYes("market", 4) && s.Flag("clock.taken") && s.Knows("please"));
            }
            Open().Update(e => {
                Assert.That(e.Reward(old ? "first-trade" : "trade", "shell", old ? 2 : 3), Is.False);
                e.Finish();
            });
            var continued = Open().Load();
            Assert.That(continued.Inventory.Count("shell"), Is.EqualTo(s.Inventory.Count("shell")));
            Assert.That(continued.Completed(s.MissionId));
            Assert.That(File.ReadAllBytes(Slot("a")), Is.EqualTo(original));
        }

        [Test]
        public void CutEveryByteOfAnIncomingFileBeforeAndAfterFirstCompleteCopy()
        {
            byte[] next = Fixture("v2");
            var saved = Open().Create();
            // Initial generation in b and c. Write a, then b. c stays intact.
            for (int n = 0; n < next.Length; n++)
            {
                File.WriteAllBytes(Slot("a"), next[..n]);
                var s = Open().Load();
                Assert.That(s.Generation, Is.EqualTo(saved.Generation), "first copy at byte " + n);
                Assert.That(s.Recovered);
            }
            File.WriteAllBytes(Slot("a"), next);
            for (int n = 0; n < next.Length; n++)
            {
                File.WriteAllBytes(Slot("b"), next[..n]);
                var s = Open().Load();
                Assert.That(s.Inventory.Count("shell"), Is.EqualTo(3), "mirror at byte " + n);
                Assert.That(s.Recovered);
            }
            Open().Update(e => e.Reward("trade", "shell", 3));
            Assert.That(Open().Load().Inventory.Count("shell"), Is.EqualTo(3));
            Assert.That(Open().Load().Recovered, Is.False);
        }

        [Test]
        public void ABitFlipInEitherCurrentCopyAndCorruptSpareDoNotEraseTheReward()
        {
            Open().Create();
            Open().Update(e => e.Reward("trade", "shell", 3));
            var copies = Directory.GetFiles(root, "*.save")
                .Where(f => File.ReadAllText(f).Contains("reward/trade")).ToArray();
            Assert.That(copies.Length, Is.EqualTo(2));
            foreach (string copy in copies)
            {
                byte[] good = File.ReadAllBytes(copy);
                var damaged = good.ToArray();
                damaged[damaged.Length / 2] ^= 1;
                File.WriteAllBytes(copy, damaged);
                Assert.That(Open().Load().Inventory.Count("shell"), Is.EqualTo(3));
                File.WriteAllBytes(copy, good);
            }
            File.WriteAllText(copies[0], "broken");
            File.WriteAllText(Directory.GetFiles(root, "*.save").Except(copies).Single(), "broken");
            Open().Update(e => { e.Reward("trade", "shell", 3); e.Finish(); });
            Assert.That(Open().Load().Inventory.Count("shell"), Is.EqualTo(3));
        }

        [Test]
        public void NoGoodCopiesNeverMeansStartOver()
        {
            File.WriteAllText(Slot("a"), "broken");
            File.WriteAllBytes(Slot("b"), new byte[1024 * 1024 + 1]);
            File.WriteAllBytes(Slot("c"), new byte[] { 255 });
            Assert.Throws<InvalidDataException>(() => Open().Load());
            Assert.Throws<InvalidDataException>(() => Open().Update(e => e.Finish()));
            Assert.Throws<InvalidOperationException>(() => Open().Create());
            Assert.That(File.ReadAllText(Slot("a")), Is.EqualTo("broken"));
        }

        private static byte[] Changed(string before, string after)
        {
            var rows = Encoding.UTF8.GetString(Fixture("v2")).Split('\n');
            string body = string.Join("\n", rows[..^2]) + "\n";
            string changed = body.Replace(before, after);
            Assert.That(changed, Is.Not.EqualTo(body));
            return Encoding.UTF8.GetBytes(changed + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(changed))) + "\n");
        }

        [TestCase("day=16", "day=0")]
        [TestCase("day=16", "day=16\nday=16")]
        [TestCase("luke/maria", "luke/luke")]
        [TestCase("order/blue.song=3", "order/blue.song=2")]
        [TestCase("2027-01-08", "2025-01-01")]
        [TestCase("shell/3", "shell/0")]
        [TestCase("Redone", "Unknown")]
        [TestCase("Dodge/Left=1", "Dodge/Left=256")]
        [TestCase("yes/market/4", "yes/market/9")]
        [TestCase("egg=blue", "unknown=blue")]
        [TestCase("mission=hatchery.1", "mission=hatchery.9")]
        public void RejectInvalidDataEvenWithMatchingChecksum(string before, string after)
        {
            File.WriteAllBytes(Slot("a"), Changed(before, after));
            Assert.Throws<InvalidDataException>(() => Open().Load());
            File.WriteAllBytes(Slot("b"), Fixture("v2"));
            Assert.That(Open().Load().Recovered);
        }

        // Exercise the real rotating writer across the full registry. Overwrite
        // one file after each pickup, then replay the pickup after reopening.
        [TestCase("a")]
        [TestCase("b")]
        [TestCase("c")]
        public void LostCopyBetweenPickupAndInstallKeepsProgressAcrossTheRoute(string lost)
        {
            Open().Create();
            int n = 0;
            foreach (var mission in MissionRegistry.All)
            {
                string key = mission.Id + ".pickup";
                var saved = Open().Update(e => {
                    e.Begin(mission.Id);
                    e.Recover(key);
                    e.Reward(key, "part");
                    e.Checkpoint("return");
                });
                File.WriteAllText(Slot(lost), "interrupted");
                var recovered = Open().Load();
                Assert.That(recovered.Recovered, Is.True);
                Assert.That(recovered.Generation, Is.EqualTo(saved.Generation));
                Assert.That(recovered.MissionId, Is.EqualTo(mission.Id));
                Assert.That(recovered.Checkpoint, Is.EqualTo("return"));
                Assert.That(recovered.Inventory.Installed(key), Is.False);
                Open().Update(e => {
                    Assert.That(e.Recover(key), Is.False);
                    Assert.That(e.Reward(key, "part"), Is.False);
                    e.Install(key);
                    e.Finish();
                });
                var next = Open().Load();
                Assert.That(next.Recovered, Is.False);
                Assert.That(next.Inventory.Installed(key), Is.True);
                Assert.That(next.Inventory.Count("part"), Is.EqualTo(++n));
                Assert.That(next.Cards.InOrder, Is.EqualTo(MissionRegistry.All.Take(n).Select(m => m.Id)));
            }
        }

        // An interrupted restore can put a different but individually valid
        // save in any of the three slots. Never use filename order as a tiebreak.
        [TestCase("a", false)]
        [TestCase("b", false)]
        [TestCase("c", false)]
        [TestCase("a", true)]
        [TestCase("b", true)]
        [TestCase("c", true)]
        public void ConflictingNewestCopyPreservesAllSlots(string different, bool writing)
        {
            var names = new[] { "a", "b", "c" };
            var common = Fixture("v2");
            var alternate = Changed("checkpoint=nest", "checkpoint=return");
            foreach (var name in names)
                File.WriteAllBytes(Slot(name), name == different ? alternate : common);
            bool callback = false;
            if (writing)
                Assert.Throws<InvalidDataException>(() => Open().Update(e => {
                    callback = true;
                    e.Reward("extra", "shell");
                }));
            else
                Assert.Throws<InvalidDataException>(() => Open().Load());
            Assert.That(callback, Is.False);
            foreach (var name in names)
                Assert.That(File.ReadAllBytes(Slot(name)), Is.EqualTo(name == different ? alternate : common));
        }

        [Test]
        public void MatchingThirdCopyCanContinueAndReplayWithoutDoubleReward()
        {
            foreach (var name in new[] { "a", "b", "c" })
                File.WriteAllBytes(Slot(name), Fixture("v2"));
            var before = Open().Load();
            Assert.That(before.Recovered, Is.False);
            Open().Update(e => {
                Assert.That(e.Reward("trade", "shell", 3), Is.False);
                e.Checkpoint("return");
            });
            var resumed = Open().Load();
            Assert.That(resumed.Generation, Is.EqualTo(before.Generation + 1));
            Assert.That(resumed.Checkpoint, Is.EqualTo("return"));
            Assert.That(resumed.Inventory.Count("shell"), Is.EqualTo(3));
        }

        [Test]
        public void OnlyNewestGenerationDecidesAfterInterruptedRotation()
        {
            File.WriteAllBytes(Slot("a"), Fixture("v2"));
            File.WriteAllBytes(Slot("b"), Changed("checkpoint=nest", "checkpoint=return"));
            File.WriteAllBytes(Slot("c"), Changed("SDC/2/3", "SDC/2/4"));
            var newest = Open().Load();
            Assert.That(newest.Recovered);
            Assert.That(newest.Generation, Is.EqualTo(4));
            Assert.That(newest.Checkpoint, Is.EqualTo("nest"));
            Open().Update(e => e.Checkpoint("return"));
            Assert.That(Open().Load().Recovered, Is.False);
            Assert.That(Open().Load().Generation, Is.EqualTo(5));
        }

        [Test]
        public void NeverOverwriteANewerSchemaOrSilentlyPickBetweenConflicts()
        {
            File.WriteAllBytes(Slot("a"), Fixture("v2"));
            byte[] future = Changed("SDC/2/", "SDC/9999/");
            File.WriteAllBytes(Slot("b"), future);
            Assert.Throws<NotSupportedException>(() => Open().Update(e => e.Finish()));
            Assert.That(File.ReadAllBytes(Slot("b")), Is.EqualTo(future));
            File.WriteAllBytes(Slot("b"), Changed("day=16", "day=17"));
            Assert.Throws<InvalidDataException>(() => Open().Update(e => e.Finish()));
        }
    }
}
