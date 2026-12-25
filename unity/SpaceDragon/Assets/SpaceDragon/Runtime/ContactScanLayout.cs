using System;

namespace SpaceDragon.FirstContact
{
    /// <summary>Reserve the three choices independently of the variable-length retry hint.</summary>
    public readonly struct ContactScanLayout
    {
        public const int Left = 16;
        public const int Inset = 10;
        public const int Gap = 6;
        public readonly int Width, Top, Height, TitleHeight, ChoiceHeight, GuideHeight, MetricsHeight;
        public int ContentLeft => Left + Inset;
        public int ContentWidth => Width - 2 * Inset;
        public int ChoiceWidth => (ContentWidth - 2 * Gap) / 3;
        public int ChoiceLeft(int i) => ContentLeft + i * (ChoiceWidth + Gap);
        public int ChoiceTop => Top + TitleHeight + 6;
        public int GuideTop => ChoiceTop + ChoiceHeight;
        public int MetricsTop => GuideTop + GuideHeight;

        public ContactScanLayout(int width, int height, bool measurements)
        {
            bool compact = height < 264;
            Width = Math.Min(470, width - 2 * Left);
            TitleHeight = compact ? 38 : 52;
            ChoiceHeight = compact ? 32 : 38;
            GuideHeight = compact ? 18 : 24;
            MetricsHeight = measurements ? (compact ? 30 : 42) : 0;
            Height = 6 + TitleHeight + ChoiceHeight + GuideHeight + MetricsHeight + (compact ? 2 : 8);
            Top = height - Height - (compact ? 4 : 16);
        }
    }
}
