using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    public sealed class PracticeHudLayoutTests
    {
        [TestCase(1280, 720)]
        [TestCase(960, 720)]
        [TestCase(720, 720)]
        [TestCase(405, 720)]
        [TestCase(540, 720)]
        [TestCase(320, 568)]
        [TestCase(390, 844)]
        [TestCase(360, 800)]
        [TestCase(640, 360)]
        [TestCase(1280, 360)]
        public void KeepTheViewClickableAndButtonsFree(int w, int h)
        {
            const float tallPrompt = 108;
            foreach (bool arena in new[] { false, true })
            foreach (bool notice in new[] { false, true })
            foreach (bool paused in new[] { false, true })
            {
                var hud = new PracticeHudLayout(w, h, arena, paused, notice);
                float scale = hud.Scale;
                Assert.Greater(scale, 0);
                Assert.LessOrEqual((32 + hud.PanelWidth) * scale, w + 0.001f);
                Assert.LessOrEqual((32 + hud.PanelHeight) * scale, h + 0.001f);
                Assert.AreEqual(!paused, hud.CanCapture(w * 0.5f, h * 0.5f, tallPrompt));
                Assert.IsFalse(hud.CanCapture(85 * scale, h - 72 * scale, tallPrompt));
                Assert.IsFalse(hud.CanCapture(-1, h * 0.5f, tallPrompt));
                Assert.IsFalse(hud.CanCapture(w + 1, h * 0.5f, tallPrompt));
                Assert.IsFalse(hud.CanCapture(w * 0.5f, h + 1, tallPrompt));
                if (paused) continue;
                Assert.GreaterOrEqual(hud.PromptX, 15.99f);
                Assert.AreEqual(hud.Width, 2 * hud.PromptX + hud.PromptWidth, 0.001f);
                Assert.Greater(hud.PromptY(tallPrompt), PracticeHudLayout.Margin + hud.PanelHeight);
                Assert.IsFalse(hud.CanCapture(w * 0.5f, 110 * scale, tallPrompt));
                // The same point just above a short prompt is an open part of the play view.
                Assert.IsTrue(hud.CanCapture(w * 0.5f, 110 * scale, 44));
            }
        }

        [TestCase(true, 640, 350, 212)]
        [TestCase(false, 520, 330, 150)]
        public void StandardWidescreenKeepsTheOriginalPromptAndPanel(bool arena, int prompt, int panel, int height)
        {
            var hud = new PracticeHudLayout(1920, 1080, arena, false, false);
            Assert.AreEqual(1.5f, hud.Scale);
            Assert.AreEqual(prompt, hud.PromptWidth);
            Assert.AreEqual(644, hud.PromptY(44));
            Assert.AreEqual(panel, hud.PanelWidth);
            Assert.AreEqual(height, hud.PanelHeight);
        }
    }
}
