using SpaceDragon.Campaign.Core;
using UnityEngine;

namespace SpaceDragon.FrontDoor
{
    public sealed partial class FrontDoorHost
    {
        Texture2D sky, dawn, plan, oscar, mark, icons;
        GUIStyle label;
        bool PicturesReady => sky && dawn && plan && oscar && mark && icons;
        static float Scale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        static readonly Color Ink = new Color32(22, 19, 53, 255);
        static readonly Color Gold = new Color32(255, 201, 83, 255);
        static readonly Color Ice = new Color32(155, 232, 255, 255);
        static readonly Color Warm = new Color32(255, 246, 205, 255);

        void LoadPictures()
        {
            sky = Resources.Load<Texture2D>("DoorYard");
            dawn = Resources.Load<Texture2D>("DoorMorning");
            plan = Resources.Load<Texture2D>("DoorPlan");
            oscar = Resources.Load<Texture2D>("DoorOscar");
            mark = Resources.Load<Texture2D>("DoorMark");
            icons = Resources.Load<Texture2D>("DoorIcons");
        }

        // Only the earned prefix of First Contact's provisional G–E–A call.
        // No clips, microphones, network, music unlocks or human recordings.
        void Sing()
        {
            song.Stop();
            if (song.clip != null) { Destroy(song.clip); song.clip = null; }
            int count = Mathf.Min(3, campaign.Title.Notes);
            if (count == 0 || !sound) return;
            const int rate = 24000, step = 7500;
            float[] signal = new float[rate + (count - 1) * step];
            for (int note = 0; note < count; ++note)
            {
                float hz = note == 0 ? 392 : note == 1 ? 329.628f : 440;
                for (int i = 0; i < rate; i++)
                {
                    float t = (float)i / rate, p = 2 * Mathf.PI * hz * t;
                    float env = Mathf.Min(1, t * 160) * Mathf.Exp(-4.8f * t) * (1 - t);
                    signal[note * step + i] += .18f * env * (Mathf.Sin(p) +
                        .22f * Mathf.Sin(2 * p) + .1f * Mathf.Exp(-13 * t) * Mathf.Sin(4.04f * p));
                }
            }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (filming)
            {
                // This is the same earned note. Convert its 24 kHz mono samples
                // to the chapter's 48 kHz stereo clock, independent of wall time.
                int sample = 0;
                OfflineFilm.MixStory = buffer =>
                {
                    for (int i = 0; i < buffer.Length && sample / 2 < signal.Length; i += 2, sample++)
                    {
                        int at = sample / 2;
                        float value = signal[at];
                        if ((sample & 1) != 0 && at + 1 < signal.Length)
                            value = (value + signal[at + 1]) * .5f;
                        buffer[i] = buffer[i + 1] = value;
                    }
                };
                return;
            }
#endif
            song.clip = AudioClip.Create("Backyard", signal.Length, 1, rate, false);
            song.clip.SetData(signal, 0);
            song.Play();
        }

        void Stamp(int icon, float x, float y, float size, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(x - size / 2, y - size / 2, size, size), icons,
                new Rect(icon % 5 * .2f, (4 - icon / 5) * .2f, .2f, .2f));
            GUI.color = Color.white;
        }

        void Caption(string text, float x, float y, int size)
        {
            if (!words) return;
            if (label == null) label = new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            label.fontSize = size;
            label.normal.textColor = Ink;
            GUI.Label(new Rect(x - 600, y - 47, 1200, 100), text, label);
            label.normal.textColor = Color.white;
            GUI.Label(new Rect(x - 600, y - 50, 1200, 100), text, label);
        }

        void DrawYard(FrontDoorTitle progress)
        {
            GUI.DrawTexture(new Rect(0, 0, 1280, 720), sky);
            float lift = lessMotion ? 0 : 5 * Mathf.Sin(Time.unscaledTime * 1.4f);
            var image = new Rect(549, 35 + lift, 637, 515);
            GUI.DrawTexture(image, plan);
            // Blueprint first, solid metal only where a piece has been fitted.
            float fitted = progress.Pieces == 0 ? 0 : progress.Pieces == 1 ? .375f :
                progress.Pieces == 2 ? .67f : 1;
            if (fitted > 0)
            {
                image.width *= fitted;
                GUI.DrawTextureWithTexCoords(image, oscar, new Rect(0, 0, fitted, 1));
            }
            if (words) GUI.DrawTexture(new Rect(52, 130, 500, 224), mark);
            if (!progress.Started) return;
            for (int i = 0; i < 3; i++)
            {
                float x = 791 + i * 74;
                Stamp(0, x, 612, 61, Ink);
                Stamp(22, x, 612, 51, i < progress.Pieces ? Gold : Ice);
                if (i >= progress.Pieces) Stamp(22, x, 612, 35, i < progress.Recovered ? Warm : Ink);
            }
            Caption("Day " + progress.Day, 300, 625, 27);
        }

        string NameOf(DoorAction action)
        {
            switch (action)
            {
                case DoorAction.Play: return "Resume";
                case DoorAction.Options: return "Grown-ups";
                case DoorAction.Sound: return sound ? "Sound on" : "Sound off";
                case DoorAction.Motion: return lessMotion ? "Less motion" : "Full motion";
                case DoorAction.Reset: return "Start over";
                case DoorAction.Confirm: return "New story";
                case DoorAction.Relay: return "Relay Run";
                case DoorAction.Words: return "Words";
                case DoorAction.Back: return panel == DoorPanel.Confirm ? "Keep playing" : "Back";
                default: return action.ToString();
            }
        }

        void DrawButton(DoorButton b, bool selected)
        {
            var action = b.Action;
            float x = b.X, y = b.Y, size = b.Size;
            bool play = action == DoorAction.Play;
            bool lit = (play || selected) && panel != DoorPanel.Playing;
            bool warning = action == DoorAction.Reset || action == DoorAction.Confirm || action == DoorAction.Quit;
            Color fill = warning ? new Color32(255, 143, 109, 255) : lit ? Gold : Ice;
            float breath = lessMotion || !play ? 0 : Mathf.Sin(Time.unscaledTime * 2.5f) * 4;
            if (selected && panel != DoorPanel.Playing)
                Stamp(0, x, y, size + 13 + breath, Warm);
            Stamp(0, x, y, size + 3, Ink);
            Stamp(0, x, y + 3, size - 10, new Color32(91, 54, 92, 255));
            Stamp(0, x, y - 3, size - 14, fill);
            Stamp((int)action, x, y - 3, size * .89f, Ink);
            if ((action == DoorAction.Sound && !sound) || (action == DoorAction.Motion && lessMotion) ||
                (action == DoorAction.Words && !words)) Stamp(20, x, y, size, Ink);
            if (panel != DoorPanel.Title && panel != DoorPanel.Playing && panel != DoorPanel.Morning)
                Caption(NameOf(action), x, y + size / 2 + 31, 25);
        }

        void DrawPanel()
        {
            if (panel == DoorPanel.Playing || panel == DoorPanel.Title) return;
            if (panel == DoorPanel.Morning)
            {
                GUI.DrawTexture(new Rect(0, 0, 1280, 720), dawn);
                Stamp(23, 640, 152, 146, Warm);
                Caption("Day " + campaign.Title.Day, 640, 285, 86);
                return;
            }
            GUI.color = new Color(.035f, .05f, .16f, .92f);
            GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
            GUI.color = Color.white;
            switch (panel)
            {
                case DoorPanel.Options: Caption("Grown-ups", 640, 79, 44); break;
                case DoorPanel.Confirm:
                    Stamp(24, 640, 148, 124, Gold);
                    Caption("Start a new story?", 640, 247, 43);
                    break;
                case DoorPanel.Practice:
                    Caption("Practice", 640, 142, 51);
                    Caption("No story rewards", 640, 208, 25);
                    break;
                case DoorPanel.Paused: Caption("Paused", 640, 144, 49); break;
                case DoorPanel.Controls:
                    Stamp(9, 640, 142, 148, Gold);
                    Caption("Move     W A S D   /   arrows   /   left stick", 640, 282, 32);
                    Caption("Story action     Space   /   Enter   /   bottom button", 640, 350, 32);
                    Caption("Van     F to get in or out     •     Space to brake", 640, 418, 32);
                    Caption("Choose     arrows or D-pad     •     Space to select", 640, 486, 32);
                    Caption("Pause     Escape   /   Start", 640, 554, 32);
                    break;
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var color = GUI.color;
            int depth = GUI.depth;
            GUI.depth = -10000;
            GUI.color = Color.white;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * .5f - 640 * Scale,
                Screen.height * .5f - 360 * Scale, 0), Quaternion.identity, Vector3.one * Scale);
            try
            {
                if (!PicturesReady) { GUI.Label(new Rect(40, 40, 600, 60), "Missing title pictures"); return; }
                if (loading) { Stamp(22, 640, 360, 96, Gold); return; }
                if (!inGame) DrawYard(campaign?.Title ?? new FrontDoorTitle(null));
                DrawPanel();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                if (!inGame && panel == DoorPanel.Title && Debug.isDebugBuild &&
                    Application.CanStreamedLevelBeLoaded(DoorMenu.Scene(FrontDoorRoute.Dogfight)))
                    Caption("F8   Oscar Cockpit   /   Test flight", 640, 692, 18);
#endif
                var buttons = DoorMenu.Buttons(panel, inGame);
                for (int i = 0; i < buttons.Length; i++) DrawButton(buttons[i], i == focus);
                if (problem != null)
                {
                    Stamp(24, 65, 656, 83, Gold);
                    Caption(problem, 640, 676, 27);
                }
            }
            finally { GUI.color = color; GUI.matrix = matrix; GUI.depth = depth; }
        }
    }
}
