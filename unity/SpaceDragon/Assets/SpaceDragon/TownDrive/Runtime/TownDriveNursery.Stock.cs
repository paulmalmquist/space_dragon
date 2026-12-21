using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveNursery
    {
        private sealed partial class Batch
        {
            public void Stock()
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = 2.67f * side;
                    for (int i = 0; i <= 5; i++)
                    {
                        float z = (float)DriveGarden.FragmentZ + (i - 3.5f) * 3;
                        Upright(side, z);
                        if (i == 5) continue;
                        z += 1.5f;
                        for (int deck = 0; deck < 2; deck++)
                        {
                            float y = 2.05f + 1.83f * deck;
                            Box(Iron, x, y, z, 1.19f, .09f, 2.97f);
                            for (int rail = -1; rail <= 1; rail += 2)
                            {
                                float rx = x + .654f * rail;
                                Box(Orange, rx, y, z, .115f, .204f, 2.96f);
                                Box(Rust, rx, y - .082f, z, .122f, .022f, 2.94f);
                            }
                            for (int sign = -1; sign <= 1; sign += 2)
                            {
                                float u = z + sign * .71f;
                                Box(Soot, side * 1.952f, y, u, .036f, .194f, .34f);
                                Side(i == 3 && side > 0 ? GravelPrice : SoilPrice, side * 1.926f, y, u, .327f, .175f);
                            }
                        }

                        // The right-hand low bay is a clear shelf with the signal
                        // just above the top course, the pause at NR-10 1m59s.
                        bool find = i == 3 && side == 1;
                        for (int half = -1; half <= 1; half += 2)
                        {
                            float u = z + half * .712f;
                            if (i == 0 || i == 4 || (i == 1 && side < 0))
                                Pavers(x, u);
                            else
                            {
                                Pallet(x, 0, u, true);
                                int type = find ? Gravel : (i + side + half) % 2 == 0 ? Black : Red;
                                int layers = find ? 4 : (half > 0 ? 6 : 5);
                                for (int j = 0; j < layers; j++)
                                for (int row = 0; row < 2; row++)
                                    Sack(type, x, .254f + .208f * j, u + (row == 0 ? -.326f : .326f));
                            }
                            if (find || i == 1)
                                Cartons(x, 2.158f, u);
                            else
                            {
                                Pallet(x, 2.158f, u, false);
                                for (int j = 0; j < 4; j++)
                                for (int row = 0; row < 2; row++)
                                    Sack(half == side ? Soil : Black, x, 2.412f + .208f * j,
                                        u + (row == 0 ? -.326f : .326f));
                            }
                            if (i != 4 || half < 0) Cartons(x, 3.986f, u);
                        }
                    }

                    // Service stock across the adjacent aisle is deliberately simpler.
                    for (int i = 0; i < 8; i++)
                    {
                        float z = 21.9f + 2.13f * i;
                        Box(Bark, side * 7.42f, .094f, z, 1.32f, .19f, 1.99f);
                        Box(Oak, side * 7.42f, 1.16f, z, 1.25f, 1.94f, 1.95f);
                        Box(Blue, side * 7.42f, 1.16f, z, 1.28f, 1.952f, .047f);
                    }
                }
            }

            private void Upright(int side, float z)
            {
                for (int i = 0; i < 2; i++)
                {
                    float x = side * (2.02f + i * 1.30f);
                    Box(DarkBlue, x, 2.77f, z, .134f, 5.54f, .132f);
                    Box(Blue, x - side * .064f, 2.77f, z, .026f, 5.54f, .108f);
                    Box(Safety, x, .204f, z, .226f, .408f, .218f);
                    for (int j = 0; j < 22; j++)
                        Side(Soot, x - side * .081f, .53f + j * .214f, z, .027f, .049f);
                }
                for (int j = 0; j < 4; j++)
                {
                    var a = new Vector3(side * (j % 2 == 0 ? 2.02f : 3.32f), .49f + 1.21f * j, z);
                    var b = new Vector3(side * (j % 2 == 0 ? 3.32f : 2.02f), 1.70f + 1.21f * j, z);
                    Rod(Steel, a, b, .046f, 5);
                }
            }

            private void Pallet(float x, float y, float z, bool painted)
            {
                int edge = painted ? Blue : Oak;
                for (int j = -1; j <= 1; j++)
                {
                    Box(edge, x, y + .072f, z + j * .54f, 1.216f, .136f, .112f);
                    Box(edge, x, y + .021f, z + j * .51f, 1.215f, .042f, .218f);
                }
                for (int i = -3; i <= 3; i++)
                    Box(painted ? DarkBlue : Oak, x + i * .177f, y + .132f, z, .156f, .036f, 1.30f);
            }

            private void Pavers(float x, float z)
            {
                Pallet(x, 0, z, false);
                for (int j = 0; j < 8; j++)
                {
                    int color = j % 3 == 0 ? 0xa58668 : j % 3 == 1 ? 0x9f8269 : 0xb5987b;
                    for (int i = 0; i < 4; i++)
                        Box(color, x, .206f + .109f * j, z - .474f + i * .316f, 1.17f, .103f, .31f);
                }
                for (int k = -1; k <= 1; k += 2)
                    Box(Iron, x, .592f, z + .28f * k, 1.18f, .882f, .019f);
            }

            private void Cartons(float x, float y, float z)
            {
                Pallet(x, y, z, false);
                for (int j = 0; j < 3; j++)
                for (int k = -1; k <= 1; k += 2)
                {
                    float cy = y + .331f + .364f * j, cz = z + k * .318f;
                    Box(j == 1 ? 0xaa8059 : 0xc09a6c, x, cy, cz, 1.138f, .357f, .627f);
                    Box(Blue, x, cy, cz + .093f, 1.155f, .365f, .037f);
                    Side(Cream, x - Mathf.Sign(x) * .574f, cy, cz - .115f, .129f, .095f);
                    Side(Iron, x - Mathf.Sign(x) * .579f, cy - .011f, cz - .115f, .088f, .034f);
                }
            }

            // Pinched ends and filled shoulders with a printed face, seam and folded
            // corners. Each sack settles a little differently from its neighbours.
            private void Sack(int label, float x, float y, float z)
            {
                int face = label == Gravel ? Straw : label == Red ? 0x993c24 : label == Black ? 0x2d2e31 : 0x365b45;
                float side = Mathf.Sign(x);
                var p = new Vector3(x - side * Rand(.044f), y, z + Rand(.031f) - .016f);
                var left = .309f * side * Z;
                var front = -.569f * side * X;
                var high = Y * (.103f + Rand(.008f));
                var bend = Y * (Rand(.018f) - .009f);
                var a = p + 1.054f * front;
                var b = p + .902f * front;
                var c = p - front;
                var bl = a + .93f * left - .76f * high;
                var br = a - .93f * left - .74f * high + bend;
                var tl = a + .975f * left + .65f * high + bend;
                var tr = a - .975f * left + .68f * high - bend;
                var l = b + left + high + bend;
                var r = b - left + high - bend;
                var lowL = b + left - high;
                var lowR = b - left - high;
                Quad(label, bl, tl, tr, br);
                Quad(face, tl, l, r, tr);
                Quad(face, br, lowR, lowL, bl);
                Quad(face, lowL, l, tl, bl);
                Quad(face, br, tr, r, lowR);
                Quad(face, l, c + left + high, c - left + high, r);
                Quad(face, lowR, c - left - high, c + left - high, lowL);
                Quad(face, c + left - high, c + left + high, l, lowL);
                Quad(face, lowR, r, c - left + high, c - left - high);
                Quad(face, c - left - high, c - left + high, c + left + high, c + left - high);
                Quad(label, c + .88f * left + high * 1.04f, c - .88f * left + high * 1.04f,
                    p - .88f * left + high * 1.12f, p + .88f * left + high * 1.12f);
                for (int i = 0; i < 4; i++)
                {
                    float t = .25f * i;
                    var v = Vector3.Lerp(tl, tr, t);
                    var u = Vector3.Lerp(tl, tr, t + .25f);
                    Quad(face, u, u + .05f * front + Rand(.024f) * Y,
                        v + .046f * front + Rand(.024f) * Y, v);
                }
            }
        }
    }
}
