using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveNursery
    {
        private sealed partial class Batch
        {
            public void Building()
            {
                // Shallow saw cuts, a steel watering drain and worn yellow aisle edges.
                Box(Iron, 0, -.055f, 20, 18, .089f, 40);
                for (int j = 0; j < 10; j++)
                    for (int i = -2; i <= 2; i++)
                        Box(j < 5 ? Slab : Slate, 3.6f * i, -.011f, 2 + j * 4, 3.585f, .022f, 3.986f);
                Box(Soot, 0, .001f, 19.91f, 5.84f, .004f, .22f);
                for (int i = -48; i <= 48; i++)
                    Box(Steel, .06f * i, .004f, 19.91f, .037f, .006f, .21f);

                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 8.85f;
                    Box(Pine, x, .72f, 10, .11f, 1.44f, 20);
                    for (int q = 0; q < 10; q++)
                    {
                        Box(Iron, x, 2.3f, 1 + 2 * q, .075f, 4.6f, .08f);
                        Box(Zinc, x, 2.64f, 1 + 2 * q, .04f, .06f, 2);
                    }
                    for (int i = 0; i < 17; i++)
                        Box(0xbc8d37, side * 1.76f, .002f, 21 + i * 1.11f, .06f, .004f, 1.094f);
                    for (int i = 0; i < 3; i++)
                        Box(Steel, side * (.12f + i * 4.28f), 5.81f, 10, .073f, .096f, 20);

                    // Covered portal, frame and impact guards. Keep a six-metre opening.
                    Box(0xb7aea0, side * 6, 3.18f, 20.36f, 6, 6.36f, .44f);
                    Box(Orange, side * 3.36f, 2.01f, 20.05f, .74f, 4.02f, .77f);
                    Box(Rust, side * 3.36f, .43f, 20.04f, .76f, .86f, .79f);
                    Box(Zinc, side * 2.974f, 2, 20.16f, .083f, 4, .36f);
                    var post = new Vector3(side * 2.86f, 0, 19.24f);
                    Rod(Safety, post, post + Y, .112f, 14);
                    Rod(Soot, post, post + .067f * Y, .165f, 14);
                    for (int i = 0; i < 2; i++)
                        Rod(Iron, post + (.7f + .15f * i) * Y, post + (.76f + .15f * i) * Y, .116f, 14);
                    Box(0x9c968c, x, 3.4f, 30, .21f, 6.8f, 20);
                    Box(Iron, x - side * .14f, 1, 30, .12f, 2, 20);
                }

                // Braced steel bents. Real openings between sagging shade cloth runs
                // cast daylight across bench tops. The covered bay has a solid roof.
                for (int i = 0; i <= 5; i++)
                {
                    float z = .21f + 3.92f * i;
                    Box(Steel, 0, 5.07f, z, 17.8f, .085f, .10f);
                    Box(Zinc, 0, 5.93f, z, 17.8f, .078f, .095f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * 5.95f;
                        Box(Steel, x, 2.95f, z, .155f, 5.9f, .155f);
                        Box(Zinc, x, .51f, z, .238f, 1.02f, .234f);
                        for (int j = 0; j < 6; j++)
                        {
                            float h = j % 2 == 0 ? 5.07f : 5.93f;
                            Rod(Zinc, new Vector3(side * j * 1.48f, h, z),
                                new Vector3(side * (j + 1) * 1.48f, 11 - h, z), .038f, 5);
                        }
                        if (i == 5) continue;
                        for (int run = 0; run < 2; run++)
                        {
                            float start = z + .12f, width = 4.08f;
                            float length = (i == 2 && run == 0 && side == 1) ? 1.29f : 3.21f + Rand(.27f);
                            for (int j = 0; j < 8; j++)
                            {
                                float h = 5.75f - .19f * Mathf.Sin(Mathf.PI * j / 8);
                                float next = 5.75f - .19f * Mathf.Sin(Mathf.PI * (j + 1) / 8);
                                var p = new Vector3(side * (.14f + run * 4.33f + .5f * width), .5f * (h + next), start + (j + .5f) * length / 8);
                                var rise = new Vector3(0, next - h, length / 8);
                                Panel(j % 2 == 0 ? 0x39483f : 0x414e49, p, -width * X, rise);
                                Panel(0x52665a, p, width * X, rise);
                            }
                        }
                    }
                }

                Box(Orange, 0, 4.51f, 20.11f, 7.55f, 1.13f, .93f);
                Front(Header, 0, 4.51f, 19.637f, 7.37f, 1.076f);
                Box(0xc2b9a8, 0, 5.93f, 20.29f, 17.84f, 1.7f, .44f);
                Box(Iron, 0, 6.8f, 30, 17.94f, .16f, 20);
                for (int i = 0; i < 6; i++)
                {
                    float z = 21.05f + 3.49f * i;
                    Box(Steel, 0, 6.45f, z, 17.84f, .39f, .18f);
                    Box(Zinc, 0, 6.22f, z, 17.84f, .065f, .31f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * 1.28f;
                        Box(Zinc, x, 5.9f, z, .031f, .65f, .031f);
                        Box(Steel, x, 5.54f, z, .39f, .104f, 2.37f);
                        Box(Cream, x, 5.47f, z, .29f, .055f, 2.30f);
                    }
                }
                Box(0xb6b1a7, 0, 3.42f, 39.8f, 17.88f, 6.84f, .36f);
                Box(Iron, 0, 1.95f, 39.5f, 4.50f, 3.9f, .32f);
                for (int j = 0; j < 24; j++)
                    Box(Steel, 0, .082f + j * .159f, 39.31f, 4.16f, .147f, .076f);
                for (int j = -1; j <= 1; j++)
                {
                    Box(Zinc, j * 1.04f, 1.83f, 39.19f, .85f, .46f, .23f);
                    Front(Glass, j * 1.04f, 1.83f, 39.066f, .76f, .36f);
                }
                Front(Exit, 0, 4.25f, 39.35f, 1.17f, .5f);
                Box(Iron, 0, 3.78f, 25.43f, 1.95f, 1.56f, .13f);
                Front(Aisle, 0, 3.78f, 25.356f, 1.91f, 1.52f);
                for (int side = -1; side <= 1; side += 2)
                    Box(Zinc, side * .81f, 5.58f, 25.43f, .023f, 2.08f, .023f);
                Box(Steel, -4.5f, 4.5f, 29.98f, 2.21f, 2.17f, .61f);
                for (int side = -1; side <= 1; side += 2)
                    Box(Iron, -4.5f + side * .94f, 6.12f, 29.98f, .046f, 1.14f, .046f);
                Rod(Soot, new Vector3(-4.5f, 4.5f, 29.54f), new Vector3(-4.5f, 4.5f, 29.71f), 1, 24);
            }

            public void Ventilator()
            {
                Rod(Iron, -.095f * Z, .04f * Z, .165f, 12);
                for (int i = 0; i < 6; i++)
                {
                    var spin = Quaternion.Euler(0, 0, i * 60);
                    Block(Zinc, spin * (.48f * Y), spin * (.23f * X), spin * (.81f * Y), .044f * Z);
                }
            }

            // A short articulated, scaled spine with progressively smaller fins.
            public void Spine()
            {
                for (int i = -2; i <= 2; i++)
                {
                    var p = new Vector3(.098f * i, .012f * i * i, 0);
                    float r = .13f - .014f * Mathf.Abs(i);
                    Rod(0x4c2c88, p - .062f * X, p, r * .64f, 12, r);
                    Rod(0x743eb0, p, p + .06f * X, r, 12, r * .78f);
                    Rod(0x442070, p + r * .66f * Y, p - .085f * X + 2.06f * r * Y, .049f, 7, .003f);
                    for (int s = -1; s <= 1; s += 2)
                        Rod(0x8f58c1, p + s * r * .68f * Z, p - .086f * X + s * r * 1.25f * Z, .049f, 6, .005f);
                }
            }

            public void Seams()
            {
                for (int i = -2; i <= 2; i++)
                {
                    var p = new Vector3(.098f * i, .012f * i * i, 0);
                    float r = .13f - .014f * Mathf.Abs(i);
                    Rod(Cream, p - .009f * X, p + .007f * X, r * 1.025f, 12);
                }
                Rod(Cream, .14f * Y, -.087f * X + .273f * Y, .032f, 7, .003f);
            }
        }
    }
}
