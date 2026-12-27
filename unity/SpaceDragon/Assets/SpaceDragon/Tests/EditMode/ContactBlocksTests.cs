using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class ContactBlocksTests
    {
        private static FirstContactProgress Linked()
        {
            var p = new FirstContactProgress();
            p.SkipReveal();
            p.TryOpenPod(true);
            p.TryStoreScan(true, 1);
            p.TryLinkMap(true);
            return p;
        }

        private static FirstContactProgress Resume(FirstContactProgress p)
        {
            string payload = JsonUtility.ToJson(p.CreateCheckpoint());
            var restored = FirstContactProgress.Restore(JsonUtility.FromJson<FirstContactCheckpoint>(payload));
            Assert.That(restored.TryMissionAction(restored.Stage, true), Is.False);
            restored.SkipReveal();
            return restored;
        }

        private static FirstContactProgress AtBin()
        {
            var p = Linked();
            Assert.That(p.TryMissionAction(BlocksStage.Map, true), Is.True);
            Assert.That(p.TryMissionAction(BlocksStage.Arrive, true), Is.True);
            return p;
        }

        [Test]
        public void LegacyMapAndChangedHomeSurviveEveryInterruption()
        {
            var old = JsonUtility.FromJson<FirstContactCheckpoint>(
                "{\"schemaVersion\":1,\"podOpened\":true,\"podRewardCount\":1,\"scanStored\":true,\"mapOnline\":true}");
            var p = FirstContactProgress.Restore(old);
            p.SkipReveal();
            Assert.That(p.MissionCheckpoint, Is.EqualTo("cp_a1_03_map"));
            for (var step = BlocksStage.Map; step < BlocksStage.Complete; step++)
            {
                Assert.That(p.Stage, Is.EqualTo(step));
                Assert.That(p.CarryingAssembly, Is.EqualTo(step == BlocksStage.Carry || step == BlocksStage.Install));
                Assert.That(p.TeamMovesUnlocked, Is.EqualTo(step >= BlocksStage.Piece));
                Assert.That(p.UnlockedMoves.Length, Is.EqualTo(step >= BlocksStage.Piece ? 4 : 0));
                Assert.That(p.ComponentId, Is.EqualTo(step >= BlocksStage.Carry ? "component_assembly" : ""));
                Assert.That(p.GnomeBadge, Is.EqualTo(step >= BlocksStage.Carry));
                Assert.That(p.BuilderBugsUnlocked, Is.False);
                Assert.That(p.InstallCount, Is.Zero);
                Assert.That(p.SosNotesRestored, Is.Zero);
                p.SetPaused(true);
                Assert.That(p.TryMissionAction(step, true), Is.False);
                Assert.That(p.FinishTogether(), Is.False);
                p = Resume(p);
                Assert.That(p.TryMissionAction(step, false), Is.False);
                if (step == BlocksStage.Sort)
                {
                    Assert.That(p.TryMissionAction(step, true), Is.False);
                    Assert.That(p.FinishTogether(), Is.True);
                    Assert.That(p.HelpedShapes, Is.EqualTo(15));
                }
                else Assert.That(p.TryMissionAction(step, true), Is.True);
                Assert.That(p.TryMissionAction(step, true), Is.False, "Stale event");
                p = Resume(p);
            }
            p.ReplayReveal();
            p.SkipReveal();
            Assert.That(p.CarryingAssembly, Is.False);
            Assert.That(p.TryMissionAction(BlocksStage.Install, true), Is.False);
            Assert.That(p.TryMissionAction(BlocksStage.Complete, true), Is.False);
            Assert.That(p.MissionCheckpoint, Is.EqualTo("cp_a1_m1_complete"));
            Assert.That(p.BuilderBugsUnlocked, Is.True);
            Assert.That(p.PodRewardCount, Is.EqualTo(1));
            Assert.That(p.SosNotesRestored, Is.EqualTo(1));
            Assert.That(p.InstallCount, Is.EqualTo(1));
            var before = JsonUtility.ToJson(p.CreateCheckpoint());
            var replay = new ContactShapeBoard(p, true);
            for (int i = 0; i < 4; i++)
            {
                replay.Choose(i, false);
                replay.Choose(i, true);
            }
            Assert.That(replay.Done, Is.True);
            Assert.That(JsonUtility.ToJson(p.CreateCheckpoint()), Is.EqualTo(before));
        }

        [Test]
        public void EveryPlacementOrderCanCancelReturnAndFinish()
        {
            int permutations = 0;
            for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
            for (int c = 0; c < 4; c++)
            {
                if (a == b || b == c || a == c) continue;
                var p = AtBin();
                foreach (int id in new[] { a, b, c, 6 - a - b - c })
                {
                    var board = new ContactShapeBoard(p);
                    board.Choose(id, false);
                    for (int j = 0; board.Focus != id && j < 4; j++) board.Move(1);
                    Assert.That(board.Confirm(), Is.EqualTo(board.Done ? FitResult.Finished : FitResult.Fitted));
                    p = Resume(p);
                    Assert.That(p.FitBlock(id, id), Is.EqualTo(FitResult.Ignored));
                }
                Assert.That(p.Stage, Is.EqualTo(BlocksStage.Cubby));
                Assert.That(p.HelpedShapes, Is.Zero);
                permutations++;
            }
            Assert.That(permutations, Is.EqualTo(24));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PointerFeedbackStaysWithTheHeldBlockAcrossEveryOutline(bool archive)
        {
            for (int held = 0; held < 4; held++)
            for (int column = 0; column < 4; column++)
            {
                var p = AtBin();
                var board = new ContactShapeBoard(p, archive);
                int target = ContactShapeBoard.Outline(column);
                Assert.AreEqual(FitResult.Ignored, board.Choose(target, true, out int moved));
                Assert.AreEqual(-1, moved);
                Assert.AreEqual(FitResult.Ignored, board.Choose(held, false, out moved));
                Assert.AreEqual(-1, moved);
                Assert.AreEqual(FitResult.Ignored, board.Choose(4, true, out moved));
                Assert.AreEqual(-1, moved);
                Assert.AreEqual(held, board.Selected);

                bool match = held == target;
                Assert.AreEqual(match ? FitResult.Fitted : FitResult.Retry, board.Choose(target, true, out moved));
                Assert.AreEqual(held, moved);
                if (!match)
                {
                    Assert.AreEqual(0, board.Mask);
                    Assert.AreEqual(held, board.HintShape);
                    Assert.AreEqual(1, board.HintLevel);
                    board.Choose(held, false);
                    Assert.AreEqual(FitResult.Fitted, board.Choose(held, true, out moved));
                    Assert.AreEqual(held, moved);
                }
                Assert.AreEqual(1 << held, board.Mask);
                Assert.AreEqual(archive ? 0 : 1 << held, p.FittedShapes);
                Assert.AreEqual(archive || match ? 0 : 1 << held, p.HelpedShapes);
                Assert.AreEqual(BlocksStage.Sort, p.Stage);
            }
        }

        [Test]
        public void HelpIsGentleAndAssistanceSurvivesCancelAndReload()
        {
            var p = AtBin();
            var board = new ContactShapeBoard(p);
            Assert.That(board.Choose(-1, true), Is.EqualTo(FitResult.Ignored));
            Assert.That(board.Choose(4, false), Is.EqualTo(FitResult.Ignored));
            Assert.That(board.Choose(0, true), Is.EqualTo(FitResult.Ignored));
            Assert.That(p.HelpedShapes, Is.Zero);
            board.Choose(3, false);
            Assert.That(board.Choose(0, true), Is.EqualTo(FitResult.Retry));
            Assert.That(board.HintLevel, Is.EqualTo(1));
            Assert.That(board.Mask, Is.Zero);
            p.SetPaused(true);
            Assert.That(board.RequestHelp(), Is.False);
            Assert.That(board.Confirm(), Is.EqualTo(FitResult.Ignored));
            p = Resume(p);
            Assert.That(p.HelpedShapes, Is.EqualTo(8));
            board = new ContactShapeBoard(p);
            for (int i = 1; i <= 4; i++)
            {
                Assert.That(board.RequestHelp(), Is.True);
                Assert.That(board.HintLevel, Is.EqualTo(i));
            }
            Assert.That(board.Confirm(), Is.EqualTo(FitResult.Fitted));
            Assert.That(p.FittedShapes, Is.EqualTo(1));
            Assert.That(p.FitBlock(1, 1), Is.EqualTo(FitResult.Fitted));
            p = Resume(p);
            Assert.That(p.FinishTogether(), Is.True);
            Assert.That(p.HelpedShapes, Is.EqualTo(13));
            Assert.That(p.FinishTogether(), Is.False);
        }

        [Test]
        public void PutAwayPreservesEachHintAndCannotBeUsedToSkipThePuzzle()
        {
            var p = AtBin();
            for (int i = 0; i < 4; i++) Assert.That(p.TryHelpShape(2), Is.True);
            Assert.That(p.TryHelpShape(2), Is.False);
            Assert.That(p.TryHelpShape(0), Is.True);
            Assert.That(p.SetBlocksPutAway(true), Is.True);
            p = Resume(p);
            Assert.That(p.BlocksPutAway, Is.True);
            Assert.That(p.FitBlock(0, 0), Is.EqualTo(FitResult.Ignored));
            Assert.That(p.TryMissionAction(BlocksStage.Sort, true), Is.False);
            Assert.That(p.SetBlocksPutAway(false), Is.True);
            var board = new ContactShapeBoard(p);
            Assert.That(board.HintLevel, Is.EqualTo(1));
            board.Move(1);
            Assert.That(board.HintLevel, Is.Zero);
            board.Move(1);
            Assert.That(board.HintLevel, Is.EqualTo(4));
            Assert.That(board.Confirm(), Is.EqualTo(FitResult.Fitted));
            Assert.That(p.FittedShapes, Is.EqualTo(4));
            var broken = p.CreateCheckpoint();
            broken.shapeHintLevels = 5;
            Assert.That(FirstContactProgress.IsValidCheckpoint(broken), Is.False);
        }

        [TestCase(-1, 0, 0)]
        [TestCase(12, 15, 0)]
        [TestCase(1, 8, 0)]
        [TestCase(2, 15, 0)]
        [TestCase(2, 16, 0)]
        [TestCase(3, 1, 0)]
        [TestCase(11, 15, -1)]
        [TestCase(11, 0, 0)]
        public void InvalidMasksOrStageCannotInventComponents(int step, int fitted, int helped)
        {
            var saved = Linked().CreateCheckpoint();
            saved.blocksStage = step;
            saved.fittedShapes = fitted;
            saved.helpedShapes = helped;
            Assert.That(FirstContactProgress.IsValidCheckpoint(saved), Is.False);
            saved.mapOnline = false;
            saved.blocksStage = (int)BlocksStage.Complete;
            saved.fittedShapes = 15;
            saved.helpedShapes = 0;
            Assert.That(FirstContactProgress.IsValidCheckpoint(saved), Is.False);
        }
    }
}
