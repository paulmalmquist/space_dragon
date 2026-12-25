using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveNursery
    {
        private const int Steel = 0x727c7b, Zinc = 0xa8afaa, Iron = 0x465154, Soot = 0x242e31,
            Orange = 0xf56b20, Rust = 0xad491b, Safety = 0xf8b638, Cream = 0xfff4dc, Glass = 0x354c56,
            Pine = 0x155747, Aspen = 0x658641, Bark = 0x624532, Oak = 0xb88b58, Blue = 0x135386,
            DarkBlue = 0x183c51, Straw = 0xf5c03b, Slab = 0xb6b6ac, Slate = 0x7e7e75;
        private const int Header = -1, Aisle = -2, Annuals = -3, Shrubs = -4, Exit = -5, Gravel = -6,
            Red = -7, Black = -8, Soil = -9, GravelPrice = -10, SoilPrice = -11, PlantPrice = -12;

        /// <summary>One mipmapped atlas of painted finishes, seed packets, shelf tickets
        /// and channel letters. No system fonts, resource imports or photo plates.</summary>
        private sealed class Palette
        {
            private const int Size = 1024;
            private readonly Dictionary<int, Rect> tiles = new Dictionary<int, Rect>();
            private int count;

            public Rect Tile(int key)
            {
                if (tiles.TryGetValue(key, out var cell)) return cell;
                if (key < 0)
                {
                    int n = -key - 1;
                    if (n >= 16) throw new InvalidOperationException("Nursery sign atlas is full");
                    cell = new Rect(256 * (n % 4) + 6, 512 + 128 * (n / 4) + 6, 244, 116);
                }
                else
                {
                    if (count == 128) throw new InvalidOperationException("Nursery paint atlas is full");
                    cell = new Rect(64 * (count % 16) + 5, 64 * (count / 16) + 5, 54, 54);
                    count++;
                }
                cell.position /= Size;
                cell.size /= Size;
                tiles.Add(key, cell);
                return cell;
            }

            private Color32[] pixels;
            private int origin;
            private static Color32 RGB(int key, int noise = 0)
            {
                byte Channel(int x) => (byte)Mathf.Clamp((x & 255) + noise, 0, 255);
                return new Color32(Channel(key >> 16), Channel(key >> 8), Channel(key), 255);
            }

            public Texture2D CreateAtlas()
            {
                pixels = new Color32[Size * Size];
                uint noise = 5517;
                foreach (var pair in tiles)
                {
                    int key = pair.Key;
                    if (key < 0) { Label(key); continue; }
                    int start = (int)(pair.Value.x * Size) - 5 + Size * ((int)(pair.Value.y * Size) - 5);
                    bool concrete = key == Slab || key == Slate;
                    for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        noise = unchecked(noise * 1664525u + 1013904223u);
                        int grain = (int)(noise >> 27) - 16;
                        if (concrete && (noise & 127) < 3) grain -= 37;
                        if (!concrete) grain = grain / 3 + (y - 32) / 7;
                        pixels[start + x + y * Size] = RGB(key, grain);
                    }
                }
                var sheet = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
                {
                    name = "Nursery atlas",
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 4,
                    wrapMode = TextureWrapMode.Clamp
                };
                sheet.SetPixels32(pixels);
                sheet.Apply(true, true);
                pixels = null;
                return sheet;
            }

            private void Fill(int x, int y, int width, int height, int color)
            {
                var ink = RGB(color);
                for (int row = y; row < y + height; row++)
                    for (int col = x; col < x + width; col++)
                        pixels[origin + col + Size * row] = ink;
            }

            private void Label(int key)
            {
                int n = -key - 1;
                origin = n % 4 * 256 + Size * (512 + 128 * (n / 4));
                if (key == Header || key == Annuals || key == Shrubs || key == Exit)
                {
                    int color = key == Header ? Orange : key == Exit ? 0xb33326 : Pine;
                    Fill(0, 0, 256, 128, color);
                    string label = key == Header ? "GARDEN CENTER" : key == Annuals ? "ANNUALS"
                        : key == Exit ? "EXIT" : "GREEN SHRUBS";
                    Text(label, 128, 64, 218, 69, Cream);
                    if (key == Annuals || key == Shrubs) Fill(17, 16, 222, 5, Safety);
                }
                else if (key == Aisle)
                {
                    Fill(0, 0, 256, 128, Pine);
                    Fill(0, 0, 256, 47, Orange);
                    Text("55", 128, 85, 119, 52, Cream);
                    Text("GARDEN", 128, 26, 175, 21, Cream);
                }
                else if (key == GravelPrice || key == SoilPrice || key == PlantPrice)
                {
                    Fill(0, 0, 256, 128, 0xf8f5e9);
                    Text(key == GravelPrice ? "$5.48" : key == SoilPrice ? "$4.29" : "$8.98", 128, 74, 178, 52, Soot);
                    for (int i = 0; i < 41; i++)
                        Fill(27 + 3 * i, 15, i % 3 == 0 ? 2 : 1, 13, Soot);
                    Fill(172, 15, 54, 13, Orange);
                }
                else
                {
                    int baseColor = key == Gravel ? Straw : key == Red ? 0x9f3521 : key == Black ? 0x302e31 : 0x335e44;
                    int ink = key == Gravel ? 0x4f3420 : Cream;
                    Fill(0, 0, 256, 128, baseColor);
                    // Worn edges, seedling device and a crimp running across each package.
                    for (int i = 0; i < 7; i++) Fill(7 + i, 14 + i * 14, 2 + (i % 3), 13, ink);
                    Fill(23, 17, 210, 3, ink);
                    Fill(23, 107, 210, 3, ink);
                    Text(key == Gravel ? "PEA GRAVEL" : key == Red ? "RED MULCH" :
                        key == Black ? "BLACK MULCH" : "GARDEN SOIL", 128, 57, 205, 39, ink);
                    Stroke(128, 84, 128, 96, 2, ink);
                    Stroke(128, 87, 118, 97, 3, ink);
                    Stroke(128, 90, 139, 99, 3, ink);
                }
            }

            // Single-stroke block lettering on a 6 by 8 grid, stored as XY pairs.
            private static string Glyph(char c)
            {
                switch (c)
                {
                    case 'A': return "003860 1454";
                    case 'B': return "000858675404 54615000";
                    case 'C': return "6758180701105061";
                    case 'D': return "00084867615000";
                    case 'E': return "68080060 0454";
                    case 'G': return "67581807011050616434";
                    case 'H': return "0008 0464 6068";
                    case 'I': return "0868 3830 0060";
                    case 'K': return "0008 0368 2460";
                    case 'L': return "080060";
                    case 'M': return "0008346860";
                    case 'N': return "00086068";
                    case 'O': return "185867615010010718";
                    case 'P': return "00085867655404";
                    case 'R': return "00085867655404 3460";
                    case 'S': return "675818070614546261501001";
                    case 'T': return "0868 3830";
                    case 'U': return "080110506168";
                    case 'V': return "083068";
                    case 'X': return "0860 0068";
                    case '$': return "675818070614546261501001 3830";
                    case '.': return "3031";
                    case '2': return "07185867650060";
                    case '4': return "50480363";
                    case '5': return "680805556461501001";
                    case '8': return "1858676554140100105061625414050718";
                    case '9': return "106167581807051464";
                    default: return "";
                }
            }

            private void Text(string value, int cx, int cy, int width, int height, int color)
            {
                float sx = width / (value.Length * 9f - 3);
                float sy = height / 8f;
                float weight = Mathf.Max(1.4f, Mathf.Min(sx, sy) * .82f);
                for (int i = 0; i < value.Length; i++)
                {
                    bool pen = false;
                    float lastX = 0, lastY = 0;
                    string glyph = Glyph(value[i]);
                    for (int j = 0; j < glyph.Length;)
                    {
                        if (glyph[j] == ' ') { pen = false; j++; continue; }
                        float x = cx - width * .5f + (9 * i + glyph[j++] - '0') * sx;
                        float y = cy - height * .5f + (glyph[j++] - '0') * sy;
                        if (pen) Stroke(lastX, lastY, x, y, weight, color);
                        pen = true; lastX = x; lastY = y;
                    }
                }
            }

            private void Stroke(float x, float y, float u, float v, float radius, int color)
            {
                var ink = RGB(color);
                float dx = u - x, dy = v - y, len2 = Mathf.Max(.001f, dx * dx + dy * dy);
                for (int j = (int)(Mathf.Min(y, v) - radius); j <= Mathf.Max(y, v) + radius; j++)
                for (int i = (int)(Mathf.Min(x, u) - radius); i <= Mathf.Max(x, u) + radius; i++)
                {
                    float t = Mathf.Clamp01(((i - x) * dx + (j - y) * dy) / len2);
                    float a = i - x - dx * t, b = j - y - dy * t;
                    if (a * a + b * b < radius * radius) pixels[origin + j * Size + i] = ink;
                }
            }
        }
    }
}
