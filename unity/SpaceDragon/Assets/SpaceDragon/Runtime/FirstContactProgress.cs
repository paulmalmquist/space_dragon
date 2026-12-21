using System;

namespace SpaceDragon.FirstContact
{
    public enum ContactPhase { Reveal, Play }
    public enum PodInteractionResult { Opened, AlreadyOpened, OutOfReach, Unavailable }

    [Serializable]
    public sealed class FirstContactCheckpoint
    {
        public int schemaVersion = 1;
        public bool podOpened;
        public int podRewardCount;
        // Additive v1 fields. Previously opened pods resume with the scan still available.
        public bool scanStored;
        public bool mapOnline;
        // Zero defaults preserve existing First Contact v1 checkpoints.
        public int blocksStage;
        public int fittedShapes;
        public int helpedShapes;
        public int shapeHintLevels;
        public bool blocksPutAway;
        public bool hasPosition;
        public float playerX;
        public float playerY;
        public float playerZ;
    }

    /// <summary>Authoritative candidate state. Presentation, input, storage and engine objects are absent.</summary>
    public sealed partial class FirstContactProgress
    {
        public const float SignalAt = .83f;
        public const float CutToYardAt = 1.18f;
        public const float ImpactAt = 1.65f;
        public const float RevealDurationSeconds = 2.35f;
        public ContactPhase Phase { get; private set; } = ContactPhase.Reveal;
        public bool Paused { get; private set; }
        public bool PodOpened { get; private set; }
        public bool ScanStored { get; private set; }
        public bool MapOnline { get; private set; }
        public int PodRewardCount => PodOpened ? 1 : 0;
        public float RevealSeconds { get; private set; }
        public float RevealFraction => Math.Min(1f, RevealSeconds / RevealDurationSeconds);

        public static bool IsValidCheckpoint(FirstContactCheckpoint checkpoint)
        {
            if (checkpoint == null || checkpoint.schemaVersion != 1) return false;
            if (checkpoint.podRewardCount != (checkpoint.podOpened ? 1 : 0)) return false;
            if ((checkpoint.scanStored && !checkpoint.podOpened) || (checkpoint.mapOnline && !checkpoint.scanStored)) return false;
            if (!ValidBlocks(checkpoint)) return false;
            return !checkpoint.hasPosition ||
                (Finite(checkpoint.playerX) && Finite(checkpoint.playerY) && Finite(checkpoint.playerZ) &&
                 Math.Abs(checkpoint.playerX) <= 30 && Math.Abs(checkpoint.playerZ) <= 30 &&
                 checkpoint.playerY >= -2 && checkpoint.playerY <= 12);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public static FirstContactProgress Restore(FirstContactCheckpoint checkpoint)
        {
            if (!IsValidCheckpoint(checkpoint)) throw new ArgumentException("Invalid candidate checkpoint.", nameof(checkpoint));
            return new FirstContactProgress
            {
                PodOpened = checkpoint.podOpened, ScanStored = checkpoint.scanStored, MapOnline = checkpoint.mapOnline,
                Stage = (BlocksStage)checkpoint.blocksStage, FittedShapes = checkpoint.fittedShapes,
                HelpedShapes = checkpoint.helpedShapes, ShapeHintLevels = checkpoint.shapeHintLevels,
                BlocksPutAway = checkpoint.blocksPutAway
            };
        }

        public FirstContactCheckpoint CreateCheckpoint() => new FirstContactCheckpoint
        {
            podOpened = PodOpened,
            podRewardCount = PodRewardCount,
            scanStored = ScanStored,
            mapOnline = MapOnline,
            blocksStage = (int)Stage, fittedShapes = FittedShapes, helpedShapes = HelpedShapes,
            shapeHintLevels = ShapeHintLevels, blocksPutAway = BlocksPutAway
        };

        public void SetPaused(bool paused) => Paused = paused;

        public void AdvanceReveal(float seconds)
        {
            if (Paused || Phase != ContactPhase.Reveal || !Finite(seconds) || seconds <= 0) return;
            RevealSeconds = Math.Min(RevealDurationSeconds, RevealSeconds + seconds);
            if (RevealSeconds >= RevealDurationSeconds) Phase = ContactPhase.Play;
        }

        public void SkipReveal()
        {
            if (Paused) return;
            RevealSeconds = RevealDurationSeconds;
            Phase = ContactPhase.Play;
        }

        public void ReplayReveal()
        {
            RevealSeconds = 0;
            Phase = ContactPhase.Reveal;
        }

        public bool TryStoreScan(bool inReach, int panel)
        {
            if (Paused || Phase != ContactPhase.Play || !PodOpened || ScanStored || !inReach || panel != 1) return false;
            ScanStored = true;
            return true;
        }

        public bool TryLinkMap(bool atDesk)
        {
            if (Paused || Phase != ContactPhase.Play || !ScanStored || MapOnline || !atDesk) return false;
            MapOnline = true;
            return true;
        }

        public PodInteractionResult TryOpenPod(bool inReach)
        {
            if (Paused || Phase != ContactPhase.Play) return PodInteractionResult.Unavailable;
            if (!inReach) return PodInteractionResult.OutOfReach;
            if (PodOpened) return PodInteractionResult.AlreadyOpened;
            PodOpened = true;
            return PodInteractionResult.Opened;
        }
    }
}
