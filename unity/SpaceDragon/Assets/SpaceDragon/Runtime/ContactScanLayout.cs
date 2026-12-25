using System;

namespace SpaceDragon.FirstContact
{
    /// <summary>Keep the house shortcut and session controls above the lower panel.</summary>
    public readonly struct ContactPanelLayout
    {
        public readonly float Top, Height, WalkTop, WalkWidth;
        public readonly bool Scroll;

        public ContactPanelLayout(float width, float height, float contentHeight, float bottomMargin)
        {
            Top = Math.Max(52, height - contentHeight - bottomMargin);
            Height = Math.Min(contentHeight, height - Top - 4);
            Scroll = Height < contentHeight;
            bool stack = width < 440 && Top >= 87;
            WalkTop = stack ? 52 : 16;
            WalkWidth = stack ? 191 : Math.Min(191, width - 239);
        }
    }

    /// <summary>Preserve both puzzle rows and the action buttons below them.</summary>
    public readonly struct ContactBoardLayout
    {
        public readonly bool Compact;
        public readonly float Width, Gap, Height, Left, Top, Grid, Controls;

        public ContactBoardLayout(float width, float height)
        {
            Compact = height < 259;
            Width = Math.Min(566, width - 24);
            Gap = Math.Min((Width - 24) / 5, Math.Max(32, (height - 196) * .5f));
            Height = Gap * 2 + (Compact ? 64 : 143);
            Left = (width - Width) / 2;
            Top = Math.Max(52, (height - Height) / 2);
            Grid = Top + (Compact ? 24 : 56);
            Controls = Top + Height - (Compact ? 38 : 77);
        }
    }

    /// <summary>The cutaway and its controls share the same visible area.</summary>
    internal readonly struct ContactWalkLayout
    {
        public readonly bool Compact;
        public readonly float Top, Height, ButtonTop, ButtonHeight, RowStep, ViewFraction;

        public ContactWalkLayout(int height)
        {
            Compact = height < 300;
            Top = Math.Max(8, height - (Compact ? 94 : 142));
            Height = Compact ? 90 : 130;
            ButtonTop = Top + (Compact ? 38 : 56);
            ButtonHeight = Compact ? 24 : 30;
            RowStep = Compact ? 27 : 35;
            ViewFraction = Math.Min(1f, Top / Math.Max(1, height));
        }

        // Fit the rotated floor in the unobstructed part of the orthographic view.
        public float OverviewSize(float halfWidth, float halfHeight, float aspect)
        {
            const float margin = 3.7f; // Plan feet around the furniture and markers.
            return Math.Max((halfWidth + margin) / aspect, (halfHeight + margin) / ViewFraction);
        }

        public float CameraDrop(float size) => size * (1 - ViewFraction);
    }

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
