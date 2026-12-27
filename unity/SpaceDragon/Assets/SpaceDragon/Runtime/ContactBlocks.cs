namespace SpaceDragon.FirstContact
{
    // Additive v1 checkpoint values. These name the next action, not a running animation.
    public enum BlocksStage
    {
        Map = 0, Arrive = 1, Sort = 2, Cubby = 3, Ramp = 4, Scan = 5, Slip = 6,
        Catch = 7, Piece = 8, Carry = 9, Install = 10, Complete = 11
    }

    public enum FitResult { Ignored, Retry, Fitted, Finished }

    /// <summary>The opening still owns pause and save. No score, timer or learner identity.</summary>
    public sealed partial class FirstContactProgress
    {
        public const string Challenge = "a1m1_space_blocks_v1";
        public const int AllShapes = 15;
        public BlocksStage Stage { get; private set; }
        public int FittedShapes { get; private set; }
        // Assistance belongs to the shape even across a cancel or an interruption.
        public int HelpedShapes { get; private set; }
        private int ShapeHintLevels { get; set; }
        public bool BlocksPutAway { get; private set; }
        public string ComponentId => Stage >= BlocksStage.Carry ? "component_assembly" : "";
        public string[] UnlockedMoves => TeamMovesUnlocked
            ? new[] { "launch_goo_ramp", "launch_holo_pad", "finishers_all", "oop_slide_and_spy" }
            : System.Array.Empty<string>();
        public bool AtSchool => Stage >= BlocksStage.Arrive && Stage <= BlocksStage.Carry;
        public bool InClassroom => AtSchool && Stage <= BlocksStage.Cubby;
        public bool CarryingAssembly => Stage == BlocksStage.Carry || Stage == BlocksStage.Install;
        public bool TeamMovesUnlocked => Stage >= BlocksStage.Piece;
        public bool GnomeBadge => Stage >= BlocksStage.Carry;
        public int Sparks => Stage >= BlocksStage.Piece ? 0 : Stage == BlocksStage.Catch ? 1 : Stage >= BlocksStage.Ramp ? 2 : 0;
        // All installation effects derive from the single committed transition.
        public int InstallCount => Stage == BlocksStage.Complete ? 1 : 0;
        public int SosNotesRestored => InstallCount;
        public bool BuilderBugsUnlocked => InstallCount == 1;
        public string MissionCheckpoint =>
            Stage == BlocksStage.Complete ? "cp_a1_m1_complete" :
            Stage >= BlocksStage.Piece ? "cp_a1_m1_chase" :
            Stage >= BlocksStage.Ramp ? "cp_a1_m1_blocks" :
            Stage >= BlocksStage.Arrive ? "cp_a1_m1_arrived" :
            MapOnline ? "cp_a1_03_map" : "";

        private static bool ValidBlocks(FirstContactCheckpoint data)
        {
            if (data.blocksStage < 0 || data.blocksStage > (int)BlocksStage.Complete) return false;
            var stage = (BlocksStage)data.blocksStage;
            if (!data.mapOnline && stage != BlocksStage.Map) return false;
            if ((data.fittedShapes & ~AllShapes) != 0 || (data.helpedShapes & ~AllShapes) != 0) return false;
            if (data.blocksPutAway && stage != BlocksStage.Sort) return false;
            if ((data.shapeHintLevels & ~0xfff) != 0) return false;
            for (int i = 0; i < 4; i++)
            {
                int level = (data.shapeHintLevels >> (3 * i)) & 7;
                if (level > 4 || (level > 0 && (data.helpedShapes & (1 << i)) == 0)) return false;
            }
            if (stage < BlocksStage.Sort) return (data.fittedShapes | data.helpedShapes) == 0;
            if (stage == BlocksStage.Sort) return data.fittedShapes != AllShapes;
            return data.fittedShapes == AllShapes;
        }

        private bool CanAct => Phase == ContactPhase.Play && !Paused && OpeningComplete;
        public bool TryMissionAction(BlocksStage expected, bool reached)
        {
            if (!CanAct || !reached || Stage != expected || Stage == BlocksStage.Sort || Stage == BlocksStage.Complete)
                return false;
            Stage++;
            return true;
        }

        public bool AvailableShape(int shape) => shape >= 0 && shape < 4 && (FittedShapes & (1 << shape)) == 0;

        // Three bits per shape preserve the four-step help sequence without
        // recording any mismatches, timings or personal information.
        public int HintFor(int shape) => AvailableShape(shape) ? (ShapeHintLevels >> (3 * shape)) & 7 : 0;

        public bool SetBlocksPutAway(bool putAway)
        {
            if (!CanAct || Stage != BlocksStage.Sort || BlocksPutAway == putAway) return false;
            BlocksPutAway = putAway;
            return true;
        }

        public bool TryHelpShape(int shape)
        {
            if (!CanAct || Stage != BlocksStage.Sort || BlocksPutAway || !AvailableShape(shape) || HintFor(shape) >= 4)
                return false;
            ShapeHintLevels += 1 << (3 * shape);
            HelpedShapes |= 1 << shape;
            return true;
        }

        public FitResult FitBlock(int block, int outline)
        {
            if (!CanAct || Stage != BlocksStage.Sort || BlocksPutAway || !AvailableShape(block) || !AvailableShape(outline))
                return FitResult.Ignored;
            if (block != outline) return FitResult.Retry;
            FittedShapes |= 1 << block;
            if (FittedShapes != AllShapes) return FitResult.Fitted;
            Stage = BlocksStage.Cubby;
            return FitResult.Finished;
        }

        public bool FinishTogether()
        {
            if (!CanAct || Stage != BlocksStage.Sort) return false;
            BlocksPutAway = false;
            HelpedShapes |= AllShapes & ~FittedShapes;
            FittedShapes = AllShapes;
            Stage = BlocksStage.Cubby;
            return true;
        }
    }
}

namespace SpaceDragon.FirstContact
{
    /// <summary>One controller for buttons, directional input and the no-reward archive.
    /// Only confirmed placements, put-away state and help bits persist.</summary>
    public sealed class ContactShapeBoard
    {
        private static readonly int[] Outlines = { 2, 0, 3, 1 };
        private readonly FirstContactProgress session;
        private int cursor;
        public int Selected { get; private set; } = -1;
        public int HintLevel => session.HintFor(HintShape);
        public int Focus => Selected < 0 ? cursor : Outlines[cursor];
        public int HintShape => Selected < 0 ? cursor : Selected;
        public bool ChoosingSlot => Selected >= 0;
        public static int Outline(int index) => Outlines[index];
        public int Mask => session.FittedShapes;
        public bool Practice { get; }
        public bool Done => Mask == FirstContactProgress.AllShapes;

        public ContactShapeBoard(FirstContactProgress progress, bool practice = false)
        {
            Practice = practice;
            // The archive puzzle never receives the live campaign state.
            session = practice ? FirstContactProgress.Restore(new FirstContactCheckpoint
            {
                podOpened = true, podRewardCount = 1, scanStored = true, mapOnline = true,
                blocksStage = (int)BlocksStage.Sort
            }) : progress;
            if (practice) session.SkipReveal();
            Reset();
        }

        private void Reset()
        {
            Selected = -1;
            cursor = 0;
            if (!Done && !session.AvailableShape(Focus)) Move(1);
        }

        public void Move(int direction)
        {
            if (direction == 0 || Done) return;
            do cursor = (cursor + (direction > 0 ? 1 : 3)) % 4;
            while (!session.AvailableShape(Focus));
        }

        public bool RequestHelp() => session.TryHelpShape(HintShape);

        public FitResult Confirm() => HintLevel == 4 ? Place(HintShape, HintShape) : Choose(Focus, ChoosingSlot);

        public FitResult Choose(int shape, bool outline) => Choose(shape, outline, out _);

        /// <summary>Return the block that actually moved, even when the clicked outline differs.</summary>
        public FitResult Choose(int shape, bool outline, out int movedBlock)
        {
            movedBlock = -1;
            if (session.Paused || session.BlocksPutAway || session.Phase != ContactPhase.Play || session.Stage != BlocksStage.Sort ||
                !session.AvailableShape(shape)) return FitResult.Ignored;
            if (outline)
            {
                if (!ChoosingSlot) return FitResult.Ignored;
                // Place changes the selection on both a match and a retry.
                movedBlock = Selected;
                return Place(movedBlock, shape);
            }
            Selected = shape;
            cursor = 0;
            if (!session.AvailableShape(Focus)) Move(1);
            return FitResult.Ignored;
        }

        private FitResult Place(int shape, int outline)
        {
            var result = session.FitBlock(shape, outline);
            if (result == FitResult.Retry)
            {
                // Return the block without recording a miss or changing the focus shape.
                cursor = shape;
                Selected = -1;
                RequestHelp();
            }
            else if (result != FitResult.Ignored) Reset();
            return result;
        }
    }
}
