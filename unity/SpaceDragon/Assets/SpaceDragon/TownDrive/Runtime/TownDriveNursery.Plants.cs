using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveNursery
    {
        private sealed partial class Batch
        {
            private static readonly int[] Petals = { 0xf67577, 0xe34d37, Cream, 0xf5b126, 0xa453a3 };
            private static readonly int[] Leaves = { 0x255330, 0x528638, 0x92aa42, 0x33602a };

            public void Plants()
            {
                Cartons(-2.91f, 0, .92f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 2.86f;
                    for (int bay = 0; bay < 4; bay++)
                    {
                        float z = 3.5f + bay * 3.28f;
                        // Hollow concrete blocks support the galvanized benches.
                        for (int end = -1; end <= 1; end += 2)
                        for (int j = 0; j < 3; j++)
                        {
                            float u = z + end * 1.12f;
                            float y = .105f + j * .21f;
                            Box(j == 1 ? Slate : Slab, x, y, u, 1.53f, .206f, .31f);
                            Box(Iron, x, y, u - .158f, 1.46f, .137f, .012f);
                            for (int k = -2; k <= 2; k++)
                                Box(Slab, x + .29f * k, y, u - .174f, .054f, .173f, .024f);
                        }
                        Box(Iron, x, .664f, z, 1.82f, .096f, 3.05f);
                        for (int i = 0; i < 12; i++)
                            Box(Zinc, x, .723f, z + (i - 5.5f) * .25f, 1.81f, .047f, .234f);
                        for (int col = 0; col < 3; col++)
                        for (int row = 0; row < 7; row++)
                        {
                            float dx = side * (2.29f + col * .57f + Rand(.037f));
                            float dz = z + .42f * (row - 3) + Rand(.038f);
                            int kind = (bay * 3 + (row / 3) + (side + 1)) % Petals.Length;
                            Plant(dx, .75f, dz, .75f + Rand(.32f), col == 0 ? kind : -1, col == 0);
                        }
                        Box(Cream, side * 1.935f, .64f, z, .054f, .177f, .294f);
                        Side(PlantPrice, side * 1.9f, .64f, z, .272f, .14f);

                        // A second, taller run frames the aisle behind the annuals.
                        for (int j = 0; j < 4; j++)
                            Plant(side * (4.85f + Rand(.35f)), 0, z + j * .77f - 1.17f, 2.21f + Rand(.73f), -1, false);
                    }
                    float signZ = side == -1 ? 4.19f : 10.64f;
                    Box(Iron, x, 1.49f, signZ, .046f, 1.53f, .046f);
                    Box(Pine, x, 2.19f, signZ, 1.65f, .57f, .063f);
                    Front(side == -1 ? Annuals : Shrubs, x, 2.19f, signZ - .039f, 1.63f, .55f);
                    Panel(side == -1 ? Annuals : Shrubs, new Vector3(x, 2.19f, signZ + .039f), -1.63f * X, .55f * Y);
                }

                // Ribbed rain tank, overhanging lid, hose bib and coiled hose.
                var tank = new Vector3(4, 0, 16.8f);
                Rod(0x506454, tank, tank + 3.45f * Y, 1.19f, 24);
                for (int i = 0; i < 11; i++)
                    Rod(0x688074, tank + (.14f + .31f * i) * Y, tank + (.23f + .31f * i) * Y, 1.23f, 24);
                Rod(Iron, tank + 3.44f * Y, tank + 3.68f * Y, 1.23f, 24, .52f);
                Rod(Soot, tank + 3.67f * Y, tank + 3.83f * Y, .42f, 14);
                var tap = tank - 1.54f * X + .94f * Y;
                Rod(0xb8884e, tap, tap + .46f * X, .057f);
                Rod(Rust, tap - .112f * Z, tap + .112f * Z, .033f);
                var old = tap;
                for (int j = 1; j <= 40; j++)
                {
                    float t = j * .31416f;
                    var current = tap - j * .0016f * X - .404f * (1 - Mathf.Cos(t)) * Y + .346f * Mathf.Sin(t) * Z;
                    Rod(Pine, old, current, .028f, 5);
                    old = current;
                }
                Cart();
            }

            private void Plant(float x, float y, float z, float size, int bloom, bool detailed)
            {
                var p = new Vector3(x, y, z);
                var center = p + Y * .246f * size;
                Rod(Soot, p, center, .121f * size, 7, .163f * size);
                if (detailed)
                {
                    Rod(Iron, center - Y * .039f, center, .176f * size);
                    Rod(Bark, center, center + .008f * Y, .143f * size);
                }
                // Folded leaves, with their creases and tips catching different light.
                int count = detailed ? 9 : 6;
                float start = Rand(6.28f);
                for (int i = 0; i < count; i++)
                {
                    float a = start + 2.40f * i;
                    var outward = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var cross = Vector3.Cross(outward, Y);
                    var rise = size * (.15f + Rand(.22f));
                    var tip = center + outward * (size * (.14f + Rand(.117f))) + Y * rise;
                    var middle = Vector3.Lerp(center, tip, .54f) + size * .09f * Y;
                    var offset = size * (.064f + Rand(.031f)) * cross;
                    Quad(Leaves[i % 4], center, middle + offset, tip, middle - offset);
                    Quad(Leaves[(i + 1) % 4], center, middle - offset, tip, middle + offset);
                }
                if (bloom < 0) return;
                for (int i = 0; i < 3; i++)
                {
                    float a = .89f + i * 2.1f;
                    var top = center + size * new Vector3(.15f * Mathf.Cos(a), .34f + Rand(.12f), .134f * Mathf.Sin(a));
                    var facing = new Vector3(-.67f * Mathf.Sign(x), 1, -.82f + Rand(1)).normalized;
                    var u = Vector3.Cross(facing, Y).normalized;
                    var v = Vector3.Cross(facing, u);
                    Panel(Leaves[0], (center + top) * .5f, .009f * X, top - center);
                    for (int j = 0; j < 6; j++)
                    {
                        float t = start + Mathf.PI * j / 3;
                        var radial = (.065f * size) * (Mathf.Cos(t) * u + Mathf.Sin(t) * v);
                        var tangent = .42f * Vector3.Cross(facing, radial);
                        var middle = top + radial * .66f;
                        Quad(Petals[bloom], top, middle - tangent, top + radial + .018f * facing, middle + tangent);
                    }
                    Panel(bloom == 3 ? Bark : Straw, top + .012f * facing, .036f * size * v, .036f * size * u);
                }
            }

            private void Cart()
            {
                Box(Orange, -2.8f, .251f, 18.36f, .91f, .104f, 1.88f);
                for (int i = 0; i < 8; i++)
                    Box(Rust, -3.19f + .11f * i, .306f, 18.36f, .026f, .017f, 1.73f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = -2.8f + .369f * side;
                    Rod(Orange, new Vector3(x, .2f, 17.53f), new Vector3(x, 1.15f, 17.34f), .038f);
                    for (int end = -1; end <= 1; end += 2)
                    {
                        var hub = new Vector3(x, .117f, 18.36f + end * .68f);
                        Rod(Soot, hub - X * .048f, hub + X * .048f, .117f, 12);
                        Rod(Zinc, hub - X * .056f, hub + X * .056f, .067f, 10);
                    }
                }
                Rod(Orange, new Vector3(-3.17f, 1.15f, 17.34f), new Vector3(-2.43f, 1.15f, 17.34f), .044f);
                Rod(Orange, new Vector3(-3.17f, .43f, 17.48f), new Vector3(-2.43f, .43f, 17.48f), .033f);
                for (int i = 0; i < 8; i++)
                    Rod(Orange, new Vector3(-3.12f + i * .092f, .43f, 17.48f),
                        new Vector3(-3.12f + i * .092f, 1.15f, 17.34f), .011f, 5);
            }
        }
    }
}
