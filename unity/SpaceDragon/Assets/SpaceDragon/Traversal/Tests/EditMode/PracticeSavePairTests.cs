using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    public sealed class PracticeSavePairTests
    {
        private Dictionary<string, string> disk;
        private PlaygroundSession session;
        private string earned, fresh, future, drop;
        private bool failRead, failFlush;
        private int writes;

        [SetUp]
        public void Start()
        {
            session = new PlaygroundSession(LukePlaygroundData.Create());
            var save = session.Snapshot();
            fresh = PlaygroundSession.Encode(save);
            save.collected = new[] { session.World.sparks[0].id };
            earned = PlaygroundSession.Encode(save);
            future = PlaygroundSession.SaveHeader + "/9\n";
            disk = new Dictionary<string, string> { ["a"] = earned, ["b"] = fresh };
            writes = 0;
            drop = "";
            failRead = failFlush = false;
        }

        private PracticeSavePair Pair(Func<string, PracticeRecord> check = null) => new PracticeSavePair("a", "b",
            key => failRead ? throw new InvalidOperationException() : disk[key],
            (key, value) => { writes++; if (drop != key) disk[key] = value; },
            () => { if (failFlush) throw new InvalidOperationException(); }, check ?? session.CheckSave);

        [TestCase(false, "a")]
        [TestCase(false, "b")]
        [TestCase(true, "a")]
        [TestCase(true, "b")]
        public void ProtectEitherNewerCopyEvenAfterOpening(bool after, string key)
        {
            var pair = Pair();
            if (!after) disk[key] = future;
            pair.Load();
            if (after) disk[key] = future;
            Assert.IsFalse(pair.Save(_ => fresh));
            Assert.IsNotEmpty(pair.Notice);
            Assert.AreEqual(0, writes);
            Assert.AreEqual(future, disk[key]);
        }

        [TestCase("")]
        [TestCase("broken")]
        [TestCase("truncated")]
        [TestCase("duplicate")]
        public void RecoverFromBackupAndKeepIt(string damage)
        {
            if (damage == "truncated") damage = fresh.Substring(0, fresh.IndexOf("collected=", StringComparison.Ordinal));
            if (damage == "duplicate") damage = fresh + "collected=\n";
            disk["a"] = damage;
            disk["b"] = earned;
            var pair = Pair();
            session.Restore(pair.Load());
            Assert.IsTrue(pair.UsedBackup);
            Assert.AreEqual(1, session.SparkCount);
            Assert.IsTrue(pair.Save(_ => earned));
            Assert.AreEqual(earned, disk["a"]);
            Assert.AreEqual(earned, disk["b"]);
            Assert.AreEqual(1, writes);
        }

        [Test]
        public void ASecondVisitCannotUndoAReset()
        {
            var old = Pair();
            var current = Pair();
            old.Load();
            current.Load();
            Assert.IsTrue(current.Save(_ => fresh));
            Assert.IsFalse(old.Save(_ => earned));
            Assert.AreEqual(fresh, disk["a"]);
            Assert.AreEqual(earned, disk["b"]);
            Assert.AreEqual(2, writes);
        }

        [TestCase("a")]
        [TestCase("b")]
        [TestCase("read")]
        [TestCase("flush")]
        public void UnverifiedWriteCannotReportResetOrKeepWriting(string failure)
        {
            var pair = Pair();
            drop = failure;
            failRead = failure == "read";
            failFlush = failure == "flush";
            pair.Load();
            Assert.IsFalse(pair.Save(_ => fresh));
            Assert.AreEqual(earned, disk["a"]);
            Assert.IsNotEmpty(pair.Notice);
            int attempted = writes;
            Assert.IsFalse(pair.Save(_ => fresh));
            Assert.AreEqual(attempted, writes);
        }

        [Test]
        public void RelayNeedsEverySignalToResumeFlight()
        {
            var relay = new PlaygroundSession(RelayRunData.Create());
            var save = relay.Snapshot();
            save.collected = new[] { "relay-1", "relay-3", RelayRunData.Receiver };
            disk["a"] = PlaygroundSession.Encode(save) + "gates=5\n";
            relay.Restore(disk["a"]);
            Assert.AreEqual(2, relay.SparkCount);
            Assert.IsFalse(relay.IsCollected(RelayRunData.Receiver));
            save.collected = new[] { "relay-1", "relay-2", "relay-3", RelayRunData.Receiver };
            disk["b"] = PlaygroundSession.Encode(save) + "gates=3\n";
            var pair = Pair(relay.CheckSave);
            Assert.AreEqual(disk["b"], pair.Load());
            Assert.IsTrue(pair.UsedBackup);
        }

        [Test]
        public void PreserveDeliberateClearWhenAnIdleArenaVisitSaves()
        {
            var arena = new ArenaSession(LukeArenaData.Create());
            disk["a"] = ArenaSession.Encode(arena.Layout, new ArenaProgress { ringBest = 3, ringStars = 1 });
            disk["b"] = "";
            var pair = Pair(arena.CheckSave);
            arena.Restore(pair.Load());
            disk["b"] = disk["a"];
            disk["a"] = ArenaSession.Encode(arena.Layout, new ArenaProgress());
            Assert.IsFalse(pair.Save(arena.SaveText, arena.HasScores));
            Assert.AreEqual(0, writes);
        }

        [Test]
        public void CompleteACourseAcrossVisitsWithoutInventingALapTime()
        {
            var arena = new ArenaSession(LukeArenaData.Create());
            var a = new ArenaProgress { ringBest = 3, ringStars = 1 };
            var b = new ArenaProgress { quiet = 4, stealthStars = 3 };
            a.course.AddRange(new[] { "course-1", "course-2" });
            b.course.AddRange(new[] { "course-3", "course-4", "course-5" });
            disk["a"] = ArenaSession.Encode(arena.Layout, a);
            disk["b"] = "";
            var pair = Pair(arena.CheckSave);
            arena.Restore(pair.Load());
            disk["a"] = ArenaSession.Encode(arena.Layout, b);
            Assert.IsTrue(pair.Save(arena.SaveText, arena.HasScores));
            Assert.AreEqual(ArenaSaveStatus.Restored, arena.Restore(disk["a"]));
            Assert.AreEqual(5, arena.TotalStars);
            Assert.AreEqual(1, arena.State.progress.courseStars);
            Assert.AreEqual(0, arena.State.progress.courseBest);
            Assert.AreEqual(ArenaSession.Encode(arena.Layout, b), disk["b"]);
        }
    }
}
