using System;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Route prompts are visual only. No timers, route inference from
    /// screen position, or controls coupled to the HUD.</summary>
    internal sealed class TownDriveNavigator
    {
        private static readonly Color Slate = new Color(.032f, .067f, .105f, .935f);
        private static readonly Color Ice = new Color(.65f, .78f, .86f);
        private static readonly Color Mint = new Color(.35f, .95f, .81f);
        private static readonly Color Honey = new Color(1, .765f, .4f);
        private static readonly Color Coral = new Color(1, .52f, .46f);
        private GUIStyle speed, heading, street, small, note;
        private readonly GUIContent content = new GUIContent();

        private static GUIStyle Type(int size, bool bold)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0)
            };
        }

        private static void Fill(float x, float y, float w, float h, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = before;
        }

        private void Label(float x, float y, float w, float h, string text, Color color, GUIStyle style)
        {
            style.normal.textColor = color;
            content.text = text;
            int size = style.fontSize;
            while (style.fontSize > 11 && (style.wordWrap
                ? style.CalcHeight(content, w) > h
                : style.CalcSize(content).x > w || style.CalcHeight(content, w) > h))
                style.fontSize--;
            GUI.Label(new Rect(x, y, w, h), content, style);
            style.fontSize = size;
        }

        private static void Arrow(float x, float y, int sign, Color color, float scale = 1)
        {
            // Mirror the same hooked arrow. Avoid dependence on font symbols.
            var before = GUI.matrix;
            void Line(float x1, float y1, float x2, float y2)
            {
                x1 *= scale; x2 *= scale; y1 *= scale; y2 *= scale;
                var start = new Vector2(x + sign * x1, y + y1);
                var delta = new Vector2(sign * (x2 - x1), y2 - y1);
                GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
                float thickness = scale < 1 ? 2 : 4;
                Fill(start.x - 1, start.y - thickness / 2, delta.magnitude + 2, thickness, color);
                GUI.matrix = before;
            }
            Line(-10, 15, -10, -7);
            Line(-10, -7, 12, -7);
            Line(4, -15, 12, -7);
            Line(12, -7, 4, 1);
        }

        public void Draw(TownDriveSession session, double displayedSpeed, string saveStatus)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (speed == null)
            {
                speed = Type(31, true);
                heading = Type(19, true);
                street = Type(15, true);
                small = Type(13, false);
                note = Type(13, false);
                note.wordWrap = true;
            }
            var drive = session.State;
            var route = session.Simulation.Route;
            var cue = new DriveGuidance(route, drive, session.Traffic, session.Guide);
            bool warning = TownDriveHudLayout.HasNotice(saveStatus);
            var box = new TownDriveHudLayout(Screen.width, Screen.height, warning);
            bool compact = box.Compact;
            float x = box.NavX, y = box.NavY, w = box.NavWidth;
            float divider = compact ? 47 : 74, split = compact ? 40 : 68;
            float barY = y + box.NavHeight - 3;
            Fill(x, y, w, box.NavHeight, Slate);
            var rule = new Color(.23f, .34f, .4f);
            Fill(x + divider, y + (compact ? 5 : 13), 1, compact ? 30 : 46, rule);
            Fill(x + 6, y + split, w - 12, 1, rule);
            Fill(x, barY, w, 3, new Color(.18f, .34f, .38f));
            Fill(x, barY, w * (float)cue.Progress, 3, Mint);

            int mph = (int)Math.Round(Math.Abs(displayedSpeed) * 2.236936);
            bool reverse = TownDriveHudLayout.Reversing(displayedSpeed);
            bool recovery = cue.WrongWay || drive.stuckSeconds > .5;
            bool complete = drive.completed && !cue.Guided;
            bool hold = cue.HoldPrompt.Length > 0;
            bool turn = !hold && !complete && !recovery && !reverse && cue.Direction.Length != 0;
            // Traffic can be waiting ahead while the van still rolls backward.
            // Keep the lower warning visible without hiding the current motion.
            string prompt = complete ? "Route complete" : recovery ? "Find the road" : reverse ? "Reversing" :
                hold ? cue.HoldPrompt : cue.ToStore ? (session.Guide.Arrived ? "You’re here" : "Stop in " + Math.Max(1, (int)Math.Round(cue.Metres)) + " m") :
                turn ? (cue.Direction == "left" ? "Left" : "Right") +
                    (cue.Turning ? " now" : " in " + Math.Max(1, (int)Math.Round(cue.Metres)) + " m") : "Straight ahead";
            string road = recovery ? (compact ? "R to checkpoint" : "R to return to the checkpoint")
                : reverse ? route.LabelAt(drive.routeS) : compact && cue.ToStore ? "Home Depot · Garden" : cue.Destination;
            Color highlight = hold || recovery || cue.SlowDown ? Honey : Mint;

            // Use native pixels for small screens. The arrow takes just the first
            // line so a long street name can use the entire second line.
            speed.fontSize = compact ? 19 : 31;
            heading.fontSize = compact ? 14 : 19;
            street.fontSize = compact ? 12 : 15;
            small.fontSize = compact ? 11 : 13;
            Label(x + (compact ? 6 : 13), y + (compact ? 1 : 5), compact ? 40 : 60, compact ? 23 : 35,
                mph.ToString(), cue.SlowDown ? Honey : Color.white, speed);
            Label(x + (compact ? 6 : 14), y + (compact ? 24 : 40), compact ? 40 : 60, compact ? 15 : 20,
                reverse ? "REV" : "MPH", reverse ? Honey : Ice, small);
            float left = x + (compact ? (turn ? 78 : 53) : (turn ? 130 : 90));
            float streetLeft = compact ? x + 53 : left;
            if (turn) Arrow(x + (compact ? 63 : 102), y + (compact ? 11 : 34),
                cue.Direction == "left" ? -1 : 1, highlight, compact ? .5f : 1);
            Label(left, y + (compact ? 1 : 8), x + w - left - 6, compact ? 20 : 25, prompt, highlight, heading);
            Label(streetLeft, y + (compact ? 21 : 34), x + w - streetLeft - 6, compact ? 18 : 24, road, Color.white, street);

            bool signal = cue.SignalMetres >= 0;
            string status = complete ? "Home again" : signal ? "Signal " + cue.SignalPhase :
                session.CanVisit ? "F to park" : cue.Guided ? "Home Depot" : cue.SlowDown ? "Ease off" :
                session.ByStore ? "Store ahead" : session.Guide != null ? (session.Guide.Enabled ? "Guide ended" : "F route guide") :
                drive.assist ? "Assist on" : "F for assist";
            Color statusColor = signal ? cue.SignalPhase == "green" ? Mint : cue.SignalPhase == "red" ? Coral : Honey :
                cue.SlowDown ? Honey : Ice;
            float row = y + (compact ? 41 : 74), line = compact ? 17 : 23;
            float statusWidth = compact ? 78 : 104;
            float statusX = x + w - statusWidth - 4;
            float nameX = x + (compact ? 5 : 13);
            Label(nameX, row, statusX - nameX - 3, line, route.LabelAt(drive.routeS), Ice, small);
            Label(statusX, row, statusWidth, line, status, statusColor, small);

            // Notices stay visible even while the lower action panel is in use.
            if (!warning && (session.ByStore || hold || (compact && session.AtHome) || (cue.Guided && mph >= 2))) return;
            string action = session.Guide == null ? "F assist" : "F route guide";
            string footer = warning ? saveStatus : compact ? "WASD · Space brake · R reset · Esc pause" :
                cue.Guided ? "W drive    S brake    F route guide" : mph < 2 ?
                "WASD / arrows · Space brake · C camera · Q/E look · R reset · " + action + " · Esc pause" :
                "C camera · Q/E look · R reset · Esc controls";
            float bar = Mathf.Min(Screen.width - 2 * x, warning ? 460 : compact ? 320 : mph < 2 ? 582 : 318);
            Fill(x, box.FooterTop, bar, box.FooterHeight, Slate);
            Label(x + 8, box.FooterTop, bar - 16, box.FooterHeight, footer, warning ? Honey : Ice, note);
        }
    }
}
