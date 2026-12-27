using System;

namespace SpaceDragon.Campaign.Core
{
    public enum DoorPanel { Title, Morning, Playing, Paused, Options, Practice, Controls, Confirm }
    public enum DoorAction
    {
        None, Play, Options, Pause, Home, Back, Sound, Motion, Words, Controls,
        Practice, Reset, Confirm, Playground, Arena, Relay, Dogfight, Launch, Quit
    }

    // Picture positions are in a 1280 x 720 safe frame. Pointer, controller,
    // keyboard and the Windows rehearsal all select the same targets.
    public readonly struct DoorButton
    {
        public readonly DoorAction Action;
        public readonly int X, Y, Size;
        public DoorButton(DoorAction action, int x, int y, int size = 128)
        {
            Action = action;
            X = x;
            Y = y;
            Size = size;
        }

        public bool Contains(float x, float y) =>
            (x - X) * (x - X) + (y - Y) * (y - Y) <= Size * Size / 4;
    }

    public static class DoorMenu
    {
        private static readonly DoorButton Back = new DoorButton(DoorAction.Back, 94, 94, 100);
        private static readonly DoorButton[][] Panels =
        {
            new[] { new DoorButton(DoorAction.Play, 300, 478, 206),
                new DoorButton(DoorAction.Options, 1200, 80, 92) },
            new[] { new DoorButton(DoorAction.Play, 640, 524, 160), Back },
            new[] { new DoorButton(DoorAction.Pause, 1224, 57, 78) },
            new[] { new DoorButton(DoorAction.Play, 640, 364, 182), new DoorButton(DoorAction.Home, 390, 364),
                new DoorButton(DoorAction.Options, 890, 364) },
            new[] { Back, new DoorButton(DoorAction.Sound, 310, 230), new DoorButton(DoorAction.Motion, 530, 230),
                new DoorButton(DoorAction.Words, 750, 230), new DoorButton(DoorAction.Controls, 970, 230),
                // Practice was retired on December 27 (SD-156, master list D3): the story is the game.
                new DoorButton(DoorAction.Reset, 530, 474), new DoorButton(DoorAction.Quit, 750, 474) },
            new[] { Back, new DoorButton(DoorAction.Playground, 196, 366), new DoorButton(DoorAction.Arena, 418, 366),
                new DoorButton(DoorAction.Relay, 640, 366), new DoorButton(DoorAction.Dogfight, 862, 366),
                new DoorButton(DoorAction.Launch, 1084, 366) },
            new[] { Back },
            new[] { new DoorButton(DoorAction.Back, 478, 418, 156),
                new DoorButton(DoorAction.Confirm, 802, 418, 156) }
        };

        public static ReadOnlySpan<DoorButton> Buttons(DoorPanel panel, bool inGame)
        {
            var buttons = Panels[(int)panel];
            // A scene must come home before practice or switching save slots.
            int count = panel == DoorPanel.Options && inGame ? 5 : buttons.Length;
            return new ReadOnlySpan<DoorButton>(buttons, 0, count);
        }

        public static DoorAction Hit(DoorPanel panel, bool inGame, float x, float y)
        {
            foreach (var target in Buttons(panel, inGame))
                if (target.Contains(x, y)) return target.Action;
            return DoorAction.None;
        }

        public static DoorPanel BackFrom(DoorPanel panel, bool inGame)
        {
            switch (panel)
            {
                case DoorPanel.Confirm:
                case DoorPanel.Controls:
                case DoorPanel.Practice: return DoorPanel.Options;
                case DoorPanel.Options: return inGame ? DoorPanel.Paused : DoorPanel.Title;
                case DoorPanel.Playing: return DoorPanel.Paused;
                case DoorPanel.Paused: return DoorPanel.Playing;
                default: return DoorPanel.Title;
            }
        }

        public static string Scene(FrontDoorRoute route)
        {
            switch (route)
            {
                case FrontDoorRoute.Opening:
                case FrontDoorRoute.Blocks:
                case FrontDoorRoute.Home: return "FirstContact";
                case FrontDoorRoute.Drive: return "TownDrive";
                case FrontDoorRoute.Arena: return "LukeArena";
                case FrontDoorRoute.Playground: return "LukePlayground";
                case FrontDoorRoute.Relay: return "RelayRun";
                case FrontDoorRoute.Dogfight: return "Dogfight";
                case FrontDoorRoute.Launch: return "LaunchLab";
                default: throw new ArgumentOutOfRangeException(nameof(route));
            }
        }
    }
}
