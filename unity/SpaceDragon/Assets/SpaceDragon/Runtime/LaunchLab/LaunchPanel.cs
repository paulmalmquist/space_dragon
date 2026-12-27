using System;

namespace SpaceDragon.LaunchLab
{
    /// <summary>Read-only flight strip. Keep the centre of the chase view open, even at 320 × 180.</summary>
    public readonly struct LaunchPanel
    {
        public const int Height = 80;
        public const int StatsHeight = 44;
        public const int Gap = 4;
        public readonly int Margin, Width, StatsTop;
        public readonly string Heading, Hint;
        public readonly bool Replay, Skip, Waiting;

        public LaunchPanel(LaunchSession session, int width, int height)
        {
            Margin = height < 300 || width < 400 ? 6 : 12;
            Width = Math.Max(1, Math.Min(360, width - 2 * Margin));
            StatsTop = height - Margin - StatsHeight;
            Replay = session.Phase == LaunchPhase.Flight;
            Skip = session.CanSkip;
            Waiting = Replay && !session.ControlsReady;
            if (Replay)
            {
                Heading = Waiting ? "ORBIT   /   Release controls" : "ORBIT   /   Free flight";
                Hint = Waiting ? "Let go of steering, boost and skip." : "WASD or arrows to steer    Shift to boost";
            }
            else
            {
                Heading = session.Phase == LaunchPhase.Handoff ? "LAUNCH   /   Approaching orbit" :
                    session.Phase == LaunchPhase.PlayingVideo ? "LAUNCH   /   Video" :
                    session.Phase == LaunchPhase.PreparingVideo ? "LAUNCH   /   Loading video" :
                    session.Phase == LaunchPhase.Preparing ? "LAUNCH   /   Preparing" : "LAUNCH   /   Live";
                Hint = !Skip ? session.Notice : session.VideoFallback ?
                    "Using the live camera. Space to skip." : "Space to skip    Esc to pause";
            }
        }

        public int ButtonWidth => (Width - 5 * Gap) / 4;
        public int ButtonLeft(int index) => Margin + Gap + index * (ButtonWidth + Gap);
    }
}
