using System;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.Campaign.Tests
{
    public sealed class FrontDoorMenuTests
    {
        [TestCase(320, 180, false)]
        [TestCase(320, 180, true)]
        [TestCase(1280, 720, false)]
        [TestCase(1280, 720, true)]
        public void EachPictureHasItsOwnReachableTarget(int width, int height, bool inGame)
        {
            float scale = Math.Min(width / 1280f, height / 720f);
            foreach (var panel in Enum.GetValues<DoorPanel>())
            {
                var buttons = DoorMenu.Buttons(panel, inGame).ToArray();
                Assert.That(buttons, Is.Not.Empty);
                Assert.That(buttons.Select(b => b.Action), Is.Unique);
                Assert.That(DoorMenu.Hit(panel, inGame, 0, 0), Is.EqualTo(DoorAction.None));
                for (int i = 0; i < buttons.Length; i++)
                {
                    var b = buttons[i];
                    int radius = b.Size / 2;
                    Assert.That(b.X, Is.InRange(radius, 1280 - radius));
                    Assert.That(b.Y, Is.InRange(radius, 720 - radius));
                    // Project a central patch to whole screen pixels, then apply the
                    // host's inverse transform from the bottom-left pointer origin.
                    int step = radius / 2;
                    Assert.That(step, Is.Positive);
                    for (int dx = -step; dx <= step; dx += step)
                    for (int dy = -step; dy <= step; dy += step)
                    {
                        int px = (int)Math.Round(width / 2f + (b.X + dx - 640) * scale);
                        int py = (int)Math.Round(height / 2f - (b.Y + dy - 360) * scale);
                        Assert.That(px, Is.InRange(0, width - 1));
                        Assert.That(py, Is.InRange(0, height - 1));
                        float x = (px - width / 2f) / scale + 640;
                        float y = (height / 2f - py) / scale + 360;
                        Assert.That(DoorMenu.Hit(panel, inGame, x, y), Is.EqualTo(b.Action));
                    }
                    for (int j = 0; j < i; j++)
                    {
                        int x = b.X - buttons[j].X, y = b.Y - buttons[j].Y;
                        int separation = radius + buttons[j].Size / 2;
                        Assert.That(x * x + y * y, Is.GreaterThan(separation * separation), panel.ToString());
                    }
                }
            }
        }

        [Test]
        public void StartPauseHomeAndContinueNeedOnlyPictureHits()
        {
            Assert.That(DoorMenu.Hit(DoorPanel.Title, false, 300, 478), Is.EqualTo(DoorAction.Play));
            Assert.That(DoorMenu.Hit(DoorPanel.Playing, true, 1224, 57), Is.EqualTo(DoorAction.Pause));
            Assert.That(DoorMenu.Hit(DoorPanel.Paused, true, 390, 364), Is.EqualTo(DoorAction.Home));
            Assert.That(DoorMenu.Hit(DoorPanel.Morning, false, 640, 524), Is.EqualTo(DoorAction.Play));
            Assert.That(DoorMenu.BackFrom(DoorPanel.Playing, true), Is.EqualTo(DoorPanel.Paused));
            Assert.That(DoorMenu.BackFrom(DoorPanel.Paused, true), Is.EqualTo(DoorPanel.Playing));
        }

        [Test]
        public void ASceneCannotSwitchSlotsAndConfirmationDefaultsToBack()
        {
            var duringPlay = DoorMenu.Buttons(DoorPanel.Options, true).ToArray().Select(b => b.Action);
            Assert.That(duringPlay, Does.Not.Contain(DoorAction.Practice));
            var atTitle = DoorMenu.Buttons(DoorPanel.Options, false).ToArray().Select(b => b.Action);
            Assert.That(atTitle, Does.Not.Contain(DoorAction.Practice), "Practice was retired on December 27");
            Assert.That(atTitle, Does.Contain(DoorAction.Reset));
            Assert.That(atTitle, Does.Contain(DoorAction.Quit));
            Assert.That(duringPlay, Does.Not.Contain(DoorAction.Reset));
            Assert.That(duringPlay, Does.Contain(DoorAction.Words));
            Assert.That(DoorMenu.BackFrom(DoorPanel.Options, true), Is.EqualTo(DoorPanel.Paused));
            Assert.That(DoorMenu.BackFrom(DoorPanel.Options, false), Is.EqualTo(DoorPanel.Title));
            Assert.That(DoorMenu.BackFrom(DoorPanel.Confirm, false), Is.EqualTo(DoorPanel.Options));
            Assert.That(DoorMenu.Buttons(DoorPanel.Confirm, false)[0].Action, Is.EqualTo(DoorAction.Back));
            foreach (var panel in Enum.GetValues<DoorPanel>())
            {
                bool canConfirm = DoorMenu.Buttons(panel, false).ToArray().Any(b => b.Action == DoorAction.Confirm);
                Assert.That(canConfirm, Is.EqualTo(panel == DoorPanel.Confirm));
            }
        }

        [Test]
        public void GeneratedSceneNamesMatchStoryAndPracticeRoutes()
        {
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Opening), Is.EqualTo("FirstContact"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Blocks), Is.EqualTo("FirstContact"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Home), Is.EqualTo("FirstContact"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Drive), Is.EqualTo("TownDrive"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Arena), Is.EqualTo("LukeArena"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Playground), Is.EqualTo("LukePlayground"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Relay), Is.EqualTo("RelayRun"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Dogfight), Is.EqualTo("Dogfight"));
            Assert.That(DoorMenu.Scene(FrontDoorRoute.Launch), Is.EqualTo("LaunchLab"));
        }
    }
}
