using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Identical silhouettes for the blocks and their shuffled outlines.
    /// No dependence on font glyphs, colour recognition or shape names.</summary>
    internal sealed class ContactBlockPanel : System.IDisposable
    {
        public const int Help = -2, Confirm = -3, Close = -4;
        public const string ControlGuide = "Left / right to choose     Space or Cross to lift     R for help";
        private readonly Texture2D[] icons = new Texture2D[10];
        private static readonly Color Azure = new Color(.4f, .88f, 1);
        private static readonly Color Gold = new Color(1, .76f, .29f);
        private static readonly Color Finish = new Color(.46f, 1, .72f);
        private float age, bounce, flash;
        private int returned, fitted;

        private static bool Contains(int shape, float x, float y)
        {
            x = Mathf.Abs(x);
            switch (shape)
            {
                case 0: return x * x + y * y < 1;
                case 1: return x < .87f && Mathf.Abs(y) < .87f;
                case 2: return y >= -.83f && y < 1 - x * 1.8f;
                case 3:
                    // Reflect each of the five points into the same wedge.
                    float a = Mathf.Repeat(Mathf.Atan2(x, y) * Mathf.Rad2Deg + 36, 72) - 36;
                    float d = Mathf.Sqrt(x * x + y * y);
                    return d * (Mathf.Cos(a * Mathf.Deg2Rad) + 2.42f * Mathf.Abs(Mathf.Sin(a * Mathf.Deg2Rad))) < 1.08f;
                default: return x + Mathf.Abs(y) < .96f;
            }
        }

        public ContactBlockPanel()
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            for (int i = 0; i < icons.Length; i++)
            {
                var image = icons[i] = new Texture2D(size, size, TextureFormat.RGBA32, true);
                image.wrapMode = TextureWrapMode.Clamp;
                for (int j = 0; j < pixels.Length; j++)
                {
                    float x = (j % size - 47.5f) / 42;
                    float y = (j / size - 47.5f) / 42;
                    bool fill = Contains(i % 5, x, y) && (i < 5 || !Contains(i % 5, x * 1.21f, y * 1.21f));
                    pixels[j] = fill ? Color.white : Color.clear;
                }
                image.SetPixels32(pixels);
                image.Apply(true, true);
            }
        }

        public void Reset() { bounce = flash = age = 0; }
        public void Tick(float seconds)
        {
            age += seconds;
            bounce = Mathf.Max(0, bounce - seconds);
            flash = Mathf.Max(0, flash - seconds);
        }
        private const float ReturnSeconds = .48f;
        public void CancelReturn() { bounce = 0; }
        public void Return(int shape) { returned = shape; bounce = ReturnSeconds; }
        public void Sparkle(int shape) { CancelReturn(); fitted = shape; flash = .64f; }

        public int Draw(ContactShapeBoard board, bool lessMotion)
        {
            var layout = new ContactBoardLayout(Screen.width, Screen.height);
            float w = layout.Width, gap = layout.Gap, h = layout.Height;
            float x = layout.Left, top = layout.Top;
            Color previous = GUI.color;
            void Ink(Rect area, Texture image, Color color)
            {
                GUI.color = color;
                GUI.DrawTexture(area, image);
                GUI.color = previous;
            }
            int choice = -1;
            Ink(new Rect(x, top, w, h), Texture2D.whiteTexture, new Color(.016f, .04f, .09f, .97f));
            Ink(new Rect(x, top, w, 3), Texture2D.whiteTexture, Azure);
            if (!layout.Compact)
                GUI.Label(new Rect(x + 14, top + 10, w - 28, 22), board.Practice ? "ARCHIVE    /    Space Blocks" : "LYLA + LUNA    /    Space Blocks");
            string prompt = board.HintLevel == 4 ? "One tap and we can lift it together."
                : bounce > 0 ? "Back it comes. Let’s try another outline."
                : board.ChoosingSlot ? "Find the outline that fits." : "Pick a block.";
            if (layout.Compact)
                GUI.Label(new Rect(x + 10, top + 4, w - 20, 20), prompt);
            else
                GUI.Label(new Rect(x + 14, top + 33, w - 28, 25), prompt);
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < (row == 0 ? 4 : 5); i++)
                {
                    bool outline = row == 1;
                    int shape = i == 4 ? 4 : outline ? ContactShapeBoard.Outline(i) : i;
                    bool placed = (board.Mask & (1 << shape)) != 0;
                    bool focused = shape == board.Focus && outline == board.ChoosingSlot;
                    bool hint = board.HintLevel > 0 && shape == board.HintShape;
                    bool held = !outline && shape == board.Selected;
                    float left = x + (w - gap * 5) * .5f + gap * i;
                    float y = layout.Grid + row * gap;
                    var tile = new Rect(left + 3, y + 3, gap - 6, gap - 6);
                    Ink(tile, Texture2D.whiteTexture, focused ? Azure : held || hint ? Gold : new Color(.12f, .2f, .29f));
                    Ink(new Rect(left + 6, y + 6, gap - 12, gap - 12), Texture2D.whiteTexture, new Color(.03f, .09f, .16f));
                    if (placed && !outline) continue;
                    if (shape != 4 && !placed && (!outline || board.ChoosingSlot) && GUI.Button(tile, "", GUIStyle.none))
                        choice = shape + row * 4;
                    bool dim = shape == 4 || (board.HintLevel >= 2 && !hint && !placed);
                    float size = gap * .65f;
                    if (hint && !lessMotion && board.HintLevel >= 3) left += Mathf.Sin(age * 9) * 3;
                    if (!lessMotion && !outline && shape == returned && bounce > 0)
                    {
                        // Ease home inside the tile so the matching row stays visible.
                        float t = bounce / ReturnSeconds;
                        y += gap * .12f * t * t * (3 - 2 * t);
                    }
                    if (!lessMotion && placed && shape == fitted && flash > 0) size += gap * .18f * Mathf.Sin(flash * 4.9f);
                    Ink(new Rect(left + (gap - size) * .5f, y + (gap - size) * .5f, size, size),
                        icons[shape + (outline && !placed ? 5 : 0)], placed ? Finish : dim ? Color.gray : held || hint ? Gold : outline ? Color.white : Azure);
                }
            }
            float controls = layout.Controls;
            if (GUI.Button(new Rect(x + 12, controls, w * .6f - 16, 34), board.HintLevel == 4 ? "Lift together" : "R   /   Help me"))
                choice = board.HintLevel == 4 ? Confirm : Help;
            if (GUI.Button(new Rect(x + w * .6f, controls, w * .4f - 12, 34), "Put away")) choice = Close;
            if (!layout.Compact)
                GUI.Label(new Rect(x + 14, controls + 39, w - 28, 28), ControlGuide);
            return choice;
        }

        public void Dispose()
        {
            foreach (var image in icons) Object.Destroy(image);
        }
    }
}
