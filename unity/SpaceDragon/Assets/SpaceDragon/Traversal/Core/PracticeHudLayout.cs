using System;

namespace SpaceDragon.Traversal
{
    /// <summary>Presentation only. Share the same logical rectangles for drawing and mouse capture.</summary>
    public readonly struct PracticeHudLayout
    {
        public const float Margin = 16;
        public readonly float Scale, Width, Height;
        public readonly float PanelWidth, PanelHeight, PromptX, PromptWidth;
        private readonly bool paused;

        public PracticeHudLayout(int pixelsWide, int pixelsHigh, bool arena, bool paused, bool notice)
        {
            this.paused = paused;
            float w = Math.Max(1, pixelsWide), h = Math.Max(1, pixelsHigh);
            // Keep the original scale until a narrow or short window needs more logical room.
            Scale = Math.Min(Math.Max(0.75f, h / 720), Math.Min(w / 400, h / 480));
            Width = w / Scale;
            Height = h / Scale;
            float available = Width - 2 * Margin;
            if (paused)
            {
                PanelWidth = Math.Min(available, arena ? 480 : 420);
                PanelHeight = Math.Min(Height - 2 * Margin, arena ? 510 : 382);
            }
            else
            {
                PanelWidth = arena ? 350 : 330;
                PanelHeight = arena ? (notice ? 220 : 212) : (notice ? 180 : 150);
            }
            PromptWidth = Math.Min(available, arena ? 640 : 520);
            PromptX = (Width - PromptWidth) / 2;
        }

        public float PromptY(float height) => Height - 32 - height;

        // Mouse input starts at the lower left. The immediate-mode UI starts at the upper left.
        public bool CanCapture(float pixelX, float pixelY, float promptHeight)
        {
            if (paused) return false;
            float x = pixelX / Scale, y = Height - pixelY / Scale;
            if (!(x >= 0 && x < Width && y > 0 && y <= Height)) return false;
            if (x >= Margin && x <= Margin + PanelWidth && y >= Margin && y <= Margin + PanelHeight) return false;
            return !(x >= PromptX && x <= PromptX + PromptWidth && y >= PromptY(promptHeight) && y <= Height - 32);
        }
    }
}
