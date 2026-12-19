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
        private GUIStyle speed, heading, street, small;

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

        private static void Label(float x, float y, float w, float h, string text, Color color, GUIStyle style)
        {
            style.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, h), text, style);
        }

        private static void Arrow(float x, float y, int sign, Color color)
        {
            // Mirror the same hooked arrow. Avoid dependence on font symbols.
            var before = GUI.matrix;
            void Line(float x1, float y1, float x2, float y2)
            {
                var start = new Vector2(x + sign * x1, y + y1);
                var delta = new Vector2(sign * (x2 - x1), y2 - y1);
                GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
                Fill(start.x - 1, start.y - 2, delta.magnitude + 2, 4, color);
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
            }
            var drive = session.State;
            var route = session.Simulation.Route;
            var cue = new DriveGuidance(route, drive, session.Traffic, session.Guide);
            var before = GUI.matrix;
            float scale = Mathf.Clamp((Screen.width - 130) / 368f, .63f, 1);
            GUI.matrix = before * Matrix4x4.Scale(new Vector3(scale, scale, 1));
            const int x = 16, y = 16, w = 368;
            Fill(x, y, w, 108, Slate);
            Fill(x + 74, y + 13, 1, 46, new Color(.23f, .34f, .4f));
            Fill(x + 12, y + 68, w - 24, 1, new Color(.23f, .34f, .4f));
            Fill(x, y + 105, w, 3, new Color(.18f, .34f, .38f));
            Fill(x, y + 105, w * (float)cue.Progress, 3, Mint);
            int mph = (int)Math.Round(Math.Abs(displayedSpeed) * 2.236936);
            bool reverse = displayedSpeed < -.05;
            Label(x + 13, y + 5, 60, 37, mph.ToString(), cue.SlowDown ? Honey : Color.white, speed);
            Label(x + 14, y + 39, 60, 20, reverse ? "REV" : "MPH", reverse ? Honey : Ice, small);
            bool recovery = cue.WrongWay || drive.stuckSeconds > .5;
            bool guided = session.Guide?.Enabled == true;
            bool complete = drive.completed && !guided;
            bool turn = !complete && !recovery && !reverse && cue.Direction.Length != 0;
            string prompt = complete ? "Route complete" : recovery ? "Find the road" : reverse ? "Reversing" :
                cue.ToStore ? (session.Guide.Arrived ? "You’re here" : "Stop in " + Math.Max(1, (int)Math.Round(cue.Metres)) + " m") :
                turn ? (cue.Direction == "left" ? "Left" : "Right") +
                    (cue.Turning ? " now" : " in " + Math.Max(1, (int)Math.Round(cue.Metres)) + " m") : "Straight ahead";
            string road = recovery ? "R to return to the checkpoint" : reverse ? route.LabelAt(drive.routeS) : cue.Destination;
            float left = x + (turn ? 130 : 90);
            Color highlight = recovery || cue.SlowDown ? Honey : Mint;
            if (turn) Arrow(x + 102, y + 34, cue.Direction == "left" ? -1 : 1, highlight);
            Label(left, y + 8, x + w - left - 8, 25, prompt, highlight, heading);
            Label(left, y + 34, x + w - left - 8, 24, road, Color.white, street);
            bool signal = cue.SignalMetres >= 0;
            string status = complete ? "Home again" : signal ? "Signal " + cue.SignalPhase :
                guided ? "Home Depot" : cue.SlowDown ? "Ease off" : drive.assist ? "Assist on" : "F for assist";
            Color statusColor = signal ? cue.SignalPhase == "green" ? Mint : cue.SignalPhase == "red" ? Coral : Honey :
                cue.SlowDown ? Honey : Ice;
            Label(x + 13, y + 74, 245, 23, route.LabelAt(drive.routeS), Ice, small);
            Label(x + 260, y + 74, 104, 23, status, statusColor, small);
            bool warning = saveStatus != "Ready" && saveStatus != "Checkpoint saved" && saveStatus != "Checkpoint restored";
            // Keep the windshield clear when another interaction is already
            // teaching the next action, or when cruising on a guided trip.
            if (!warning && (session.ByStore || (guided && (mph >= 2 || session.Guide.AtStop || session.Guide.WaitingForTraffic))))
            {
                GUI.matrix = before;
                return;
            }
            string footer = warning ? saveStatus : guided ? "W drive    S brake    F route guide" : mph < 2 ?
                "WASD / arrows drive    Space handbrake    C camera    Q / E look    R reset    F assist    Esc pause" :
                "C camera     Q / E look     R reset     Esc controls";
            float bar = Mathf.Min(Screen.width / scale - 32, warning ? 345 : mph < 2 ? 582 : 303);
            float bottom = Screen.height / scale - 45;
            Fill(x, bottom, bar, 29, Slate);
            Label(x + 10, bottom, bar - 16, 29, footer, warning ? Honey : Ice, small);
            GUI.matrix = before;
        }
    }
}
