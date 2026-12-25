using UnityEngine;
using Kind = SpaceDragon.FirstContact.ContactHousePlan.Kind;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class ContactHome
    {
        private Collider legacyPartition;

        internal static BoxCollider AddWalkSurface(GameObject parent, ContactHousePlan.Prism p)
        {
            var collider = parent.AddComponent<BoxCollider>();
            collider.center = new Vector3(p.X0 + p.X1, p.Y0 + p.Y1, p.Z0 + p.Z1) * .5f;
            collider.size = new Vector3(p.X1 - p.X0, p.Y1 - p.Y0, p.Z1 - p.Z0);
            return collider;
        }

        private void BuildWing(Transform environment)
        {
            // The generated scene and benchmark keep the original solid proxy.
            // Only a dressed playable scene replaces it with the open partition.
            var west = environment.Find("home.side-wall");
            if (west != null)
            {
                HideProxy(west);
                if (west.TryGetComponent<Collider>(out var box) && box.enabled)
                {
                    legacyPartition = box;
                    box.enabled = false;
                }
            }
            var collision = new GameObject("Home walk surfaces");
            collision.transform.SetParent(transform, false);
            var shell = new Batch();
            var tile = new Batch();
            var paving = new Batch();
            foreach (var p in ContactHousePlan.Parts)
            {
                var collider = AddWalkSurface(collision, p);
                var at = collider.center;
                var size = collider.size;
                if (p.Surface == Kind.Prop) continue;
                var batch = p.Surface == Kind.Floor ? tile : p.Surface == Kind.Drive ? paving : shell;
                var color = p.Surface == Kind.Ceiling ? Paint.Linen : p.Surface == Kind.Hedge ? Paint.Fern : Paint.Plaster;
                batch.Box(color, at.x, at.y, at.z, size.x, size.y, size.z);
            }
            // Plaster faces carry world-space UVs at 2 m per repeat.
            var stone = environment.Find("home.floor").GetComponent<Renderer>().sharedMaterial;
            tile.Finish(this, "Kitchen tiles").GetComponent<Renderer>().sharedMaterial =
                Surface(stone, "Ceramic", stone.GetColor("_BaseColor"));
            paving.Finish(this, "Garage and drive").GetComponent<Renderer>().sharedMaterial =
                Surface(stone, "Pavers", new Color(.62f, .58f, .49f));

            // Align the 50 cm stoneware joints with the existing lounge.
            for (int i = 1; i < 20; i++)
                shell.Box(Paint.Bark, -17.5f + i * .5f, .0804f, 0, .004f, .0008f, 5.79f);
            for (int i = 1; i < 12; i++)
                shell.Box(Paint.Bark, -12.4f, .0802f, -3 + i * .5f, 9.8f, .0004f, .004f);
            shell.Box(Paint.Linen, -12.37f, .142f, -2.882f, 9.8f, .124f, .036f);
            shell.Box(Paint.Linen, -7.62f, .142f, -1.03f, .036f, .124f, 3.73f);
            // Square painted casings and metal sill caps leave the openings clear.
            void Casing(float x, float z, float width, bool across, float level)
            {
                void Board(float offset, float y, float length, float height) =>
                    shell.Box(Paint.Ivory, x + (across ? offset : 0), y, z + (across ? 0 : offset),
                        across ? length : .264f, height, across ? .264f : length);
                foreach (int s in Sides) Board(s * (width + .08f) / 2, 1.17f, .08f, 2.36f);
                Board(0, 2.389f, width + .16f, .08f);
                shell.Box(Paint.Granite, x, level, z, across ? width : .24f, .012f, across ? .24f : width);
            }
            Casing(-7.5f, 1.73f, 1.78f, false, ContactHousePlan.Floor);
            Casing(-13.4f, .95f, 1.7f, false, ContactHousePlan.Floor);
            Casing(-17.4f, .7f, 1.6f, false, ContactHousePlan.Floor);
            Casing(-15.35f, 3, 1.7f, true, ContactHousePlan.Floor);
            Casing(-17.4f, 5.825f, 4.15f, false, ContactHousePlan.Paving);
            shell.Finish(this, "Front rooms and doorways");

            var lights = new Batch();
            var kitchen = new Batch();
            BuildKitchen(kitchen);
            BuildDining(kitchen);
            kitchen.Finish(this, "Kitchen and dining");
            var entry = new Batch();
            BuildHall(entry);
            entry.Finish(this, "Entrance");
            var garage = new Batch();
            BuildGarage(garage);
            garage.Finish(this, "Garage and workbench");
            BuildFront(lights);

            foreach (float x in new[] { -10.56f, -15.37f })
                lights.Round(Paint.Linen, new Vector3(x, 2.548f, .17f), .21f, .235f, .079f);
            lights.Box(Paint.Linen, -13.7f, 2.531f, 5.88f, .23f, .106f, 1.24f);
            lights.Finish(this, "Front lights").GetComponent<Renderer>().sharedMaterial =
                environment.Find("home.practical-lamp").GetComponent<Renderer>().sharedMaterial;
            // Local, shadowless practicals. Their falloff ends before the lounge.
            AddBounce("Kitchen", new Vector3(-10.56f, 2.23f, .17f), new Color(1, .85f, .69f), 5.5f, 4.52f);
            AddBounce("Entry", new Vector3(-15.37f, 2.23f, .17f), new Color(1, .74f, .54f), 4.3f, 3.92f);
            AddBounce("Workshop", new Vector3(-13.7f, 2.18f, 5.88f), new Color(.83f, .93f, 1), 5.8f, 4.6f);
        }

        private static void BuildKitchen(Batch b)
        {
            // Lower run, inset fronts, stone worktop and the shallow return.
            b.Box(Paint.Ink, -9.875f, .513f, 2.525f, 4.55f, .848f, .75f);
            b.Box(Paint.Linen, -9.875f, .96f, 2.485f, 4.55f, .062f, .83f);
            b.Box(Paint.Blue, -8.46f, .54f, 2.001f, .84f, .792f, .276f);
            b.Box(Paint.Ivory, -8.46f, .96f, 1.955f, .88f, .062f, .23f);
            b.Box(Paint.Steel, -8.46f, .853f, 1.837f, .32f, .022f, .036f);
            for (int i = 0; i < 7; i++)
            {
                float x = -11.823f + i * .65f;
                if (i == 1) // Range, burners and over-range microwave.
                {
                    b.Box(Paint.Granite, x, .55f, 2.129f, .624f, .77f, .116f);
                    b.Box(Paint.Onyx, x, .502f, 2.062f, .547f, .453f, .023f);
                    b.Box(Paint.Steel, x, .747f, 2.026f, .541f, .036f, .064f);
                    b.Box(Paint.Steel, x, .995f, 2.48f, .63f, .021f, .767f);
                    foreach (int s in Sides)
                    foreach (int t in Sides)
                    {
                        b.Round(Paint.Onyx, new Vector3(x + s * .154f, 1.013f, 2.476f + t * .17f), .125f, .119f, .016f);
                        b.Box(Paint.Onyx, x + s * (.166f + t * .071f), .852f, 2.05f, .05f, .052f, .042f);
                    }
                    b.Box(Paint.Granite, x, 1.754f, 2.628f, .636f, .409f, .524f);
                    b.Box(Paint.Onyx, x - .026f, 1.754f, 2.358f, .489f, .335f, .018f);
                    b.Box(Paint.Sky, x + .256f, 1.833f, 2.352f, .067f, .046f, .018f);
                }
                else
                {
                    b.Box(Paint.Blue, x, .54f, 2.133f, .633f, .795f, .059f);
                    b.Box(Paint.Ink, x, .692f, 2.098f, .617f, .009f, .012f);
                    b.Box(Paint.Gold, x, .831f, 2.085f, .184f, .022f, .042f);
                }
                float h = i == 1 ? .29f : .738f;
                b.Box(Paint.Linen, x, 2.26f - h / 2, 2.692f, .632f, h, .401f);
                b.Box(Paint.Ivory, x, 2.26f - h / 2, 2.476f, .54f, h - .089f, .035f);
                b.Box(Paint.Granite, x + (i % 2 == 0 ? .25f : -.25f), 2.364f - h, 2.431f, .018f, .152f, .041f);
            }
            b.Box(Paint.Granite, -12.748f, 1.14f, 2.398f, 1.18f, 2.12f, 1.004f);
            b.Box(Paint.Steel, -12.748f, .784f, 1.889f, 1.17f, .017f, .016f);
            b.Box(Paint.Steel, -12.748f, 1.49f, 1.889f, .016f, 1.394f, .016f);
            foreach (int s in Sides)
                b.Box(Paint.Linen, -12.748f + s * .063f, 1.371f, 1.86f, .034f, .58f, .069f);
            b.Box(Paint.Steel, -9.73f, .996f, 2.448f, .787f, .012f, .482f);
            b.Box(Paint.Granite, -9.73f, 1.004f, 2.448f, .698f, .012f, .389f);
            b.Round(Paint.Granite, new Vector3(-9.73f, 1.167f, 2.739f), .03f, .023f, .351f);
            b.Box(Paint.Granite, -9.73f, 1.341f, 2.606f, .047f, .041f, .309f);
            b.Round(Paint.Linen, new Vector3(-8.465f, 1.092f, 2.258f), .104f, .135f, .21f);
            b.Rosette(new Vector3(-8.465f, 1.187f, 2.258f), .293f, 12);
        }

        private static void BuildDining(Batch b)
        {
            BuildClock(b);
            // Low padded seats on dark cantilever bases.
            void Chair(float x, float z, float dx, float dz)
            {
                var at = new Vector3(x, .536f, z);
                var back = new Vector3(dx, 0, dz) * .205f;
                var across = new Vector3(dz, 0, -dx) * .203f;
                b.Cushion(Paint.Ivory, at, new Vector3(.243f, .057f, .232f));
                b.Cushion(Paint.Linen, at + back + Vector3.up * .275f,
                    new Vector3(dx == 0 ? .242f : .047f, .253f, dz == 0 ? .242f : .047f));
                foreach (int s in Sides)
                {
                    var low = at + s * across - Vector3.up * .435f;
                    b.Beam(Paint.Steel, low - back, low + back, .025f);
                    b.Beam(Paint.Steel, low - back, at + s * across - back, .025f);
                    b.Beam(Paint.Steel, at + s * across - back, at + s * across + back, .025f);
                }
            }
            const float cx = -10.4f, cz = -1.43f;
            b.Box(Paint.Walnut, cx, .808f, cz, 1.9f, .076f, .91f);
            b.Box(Paint.Plum, cx, .853f, cz, 1.947f, .02f, .96f);
            foreach (int s in Sides)
            {
                Chair(cx + s * 1.123f, cz, s, 0);
                b.Box(Paint.Plum, cx, .77f, cz + s * .472f, 1.947f, .17f, .021f);
                b.Box(Paint.Rose, cx, .713f, cz + s * .485f, 1.947f, .032f, .014f);
                foreach (int t in Sides)
                {
                    Chair(cx + t * .486f, cz + s * .741f, 0, s);
                    b.Box(Paint.Walnut, cx + t * .841f, .429f, cz + s * .351f, .071f, .699f, .069f);
                    b.Round(Paint.Linen, new Vector3(cx + t * .46f, .871f, cz + s * .248f), .139f, .159f, .016f);
                }
            }
            for (int i = 0; i < 23; i++)
                b.Box(i % 2 == 0 ? Paint.Rose : Paint.Sand, cx - .92f + i * .083f, .865f, cz, .046f, .008f, .047f, 0, 45);
            b.Round(Paint.Turquoise, new Vector3(cx, .976f, cz), .077f, .05f, .212f);
            for (int i = 0; i < 7; i++)
            {
                var bloom = new Vector3(cx + Mathf.Sin(i * 2) * .122f, 1.242f + .039f * (i % 3), cz + Mathf.Cos(i * 2) * .113f);
                b.Beam(Paint.Fern, new Vector3(cx, 1.041f, cz), bloom, .009f);
                b.Round(i % 2 == 0 ? Paint.Gold : Paint.Orange, bloom, .044f, .059f, .067f, 8);
            }
            foreach (float z in new[] { -1.76f, -.85f })
            {
                b.Box(Paint.Walnut, -13.271f, 1.59f, z, .054f, .725f, .798f);
                b.Box(Paint.Linen, -13.238f, 1.59f, z, .016f, .663f, .739f);
                b.Box(Paint.Sky, -13.224f, 1.59f, z, .015f, .57f, .647f);
                b.Box(Paint.Turquoise, -13.215f, 1.446f, z, .012f, .283f, .647f);
                b.Box(Paint.Gold, -13.204f, 1.707f, z + .167f, .015f, .093f, .097f);
            }
        }

        private static void BuildHall(Batch b)
        {
            b.Box(Paint.Walnut, -16.67f, 1.195f, -.115f, 1.38f, 2.23f, .079f);
            foreach (int s in Sides)
            {
                foreach (float y in new[] { .632f, 1.749f })
                {
                    b.Box(Paint.Cocoa, -16.67f + s * .309f, y, -.115f, .562f, .873f, .087f);
                    b.Box(Paint.Walnut, -16.67f + s * .309f, y, -.115f, .492f, .802f, .106f);
                }
                b.Box(Paint.Granite, -16.104f, 1.066f, -.115f + s * .084f, .078f, .181f, .085f);
                b.Box(Paint.Steel, -16.176f, 1.074f, -.115f + s * .142f, .176f, .032f, .04f);
            }
            b.Box(Paint.Sand, -15.36f, .089f, .792f, 2.581f, .017f, 1.273f);
            for (int i = 0; i < 23; i++)
                b.Box(i % 3 == 0 ? Paint.Terracotta : Paint.Cocoa, -16.58f + i * .111f, .099f, .792f, .042f, .005f, 1.27f);
            b.Box(Paint.Walnut, -15.41f, .533f, -2.671f, 2.76f, .095f, .437f);
            b.Box(Paint.Walnut, -15.41f, .189f, -2.671f, 2.76f, .048f, .393f);
            for (int i = 0; i <= 4; i++)
                b.Box(Paint.Walnut, -16.745f + i * .666f, .281f, -2.671f, .069f, .399f, .41f);
            b.Box(Paint.Linen, -14.636f, 1.206f, -2.869f, 1.01f, 2.25f, .059f);
            foreach (float y in new[] { .724f, 1.748f })
                b.Box(Paint.Ivory, -14.636f, y, -2.826f, .842f, .879f, .042f);
            b.Box(Paint.Granite, -14.317f, 1.106f, -2.775f, .153f, .028f, .074f);
            b.Box(Paint.Walnut, -16.071f, 1.749f, -2.86f, 1.313f, .099f, .071f);
            foreach (int s in Sides)
            {
                float x = -16.071f + s * .319f;
                b.Box(Paint.Steel, x, 1.759f, -2.799f, .036f, .097f, .124f);
                foreach (int t in Sides)
                {
                    b.Beam(Paint.Bark, new Vector3(x, 1.781f, -2.742f), new Vector3(x + .116f * t, 1.45f, -2.722f), .021f);
                    b.Cushion(Paint.Ink, new Vector3(x + .09f * t, .267f, -2.643f), new Vector3(.071f, .057f, .144f));
                }
                b.Cushion(s > 0 ? Paint.Terracotta : Paint.Blue, new Vector3(x, 1.27f, -2.702f), new Vector3(.219f, .237f, .132f));
            }
        }

        private static void BuildGarage(Batch b)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = -17.034f + i * .48f;
                b.Box(Paint.Ivory, x, 2.402f, 5.825f, .463f, .08f, 4.14f);
                foreach (int s in Sides)
                {
                    b.Box(Paint.Granite, x, 2.344f, 5.825f + s * 1.45f, .079f, .039f, .151f);
                    b.Box(Paint.Mist, x, 2.354f, 5.825f + s * .776f, .359f, .022f, 1.357f);
                }
            }
            foreach (int s in Sides)
            {
                b.Box(Paint.Granite, -16.027f, 2.357f, 5.825f + s * 2.1f, 2.857f, .041f, .043f);
                b.Box(Paint.Granite, -17.26f, 1.157f, 5.825f + s * 2.1f, .043f, 2.387f, .043f);
                float z = 6.042f + s * 2.041f;
                b.Box(Paint.Linen, -10.849f, 1.099f, z, .691f, 2.26f, 1.316f);
                foreach (int d in Sides)
                {
                    b.Box(Paint.Ivory, -11.214f, 1.099f, z + d * .332f, .037f, 2.19f, .631f);
                    b.Box(Paint.Granite, -11.249f, 1.103f, z + d * .058f, .048f, .239f, .024f);
                    b.Box(Paint.Steel, -10.866f + d * .316f, 1.101f, 6.21f + s * 1.094f, .038f, 2.26f, .042f);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                float y = .056f + i * .527f;
                b.Box(Paint.Granite, -10.865f, y, 6.21f, .685f, .054f, 2.177f);
                if (i == 4) break;
                b.Box(i % 2 == 0 ? Paint.Scarlet : Paint.Blue, -10.91f, y + .198f, 5.689f, .536f, .341f, .859f);
                b.Box(Paint.Ivory, -10.91f, y + .4f, 5.689f, .558f, .062f, .885f);
                for (int j = 0; j < 3; j++)
                {
                    float z = 6.319f + j * .309f;
                    b.Round(Paint.Linen, new Vector3(-10.985f, y + .186f, z), .132f, .142f, .319f, 12);
                    b.Round(j == 0 ? Paint.Orange : Paint.Turquoise, new Vector3(-10.985f, y + .193f, z), .142f, .148f, .173f, 12);
                    b.Round(Paint.Granite, new Vector3(-10.985f, y + .359f, z), .146f, .146f, .027f, 12);
                }
            }
            foreach (int s in Sides) b.Box(Paint.Mist, -11.788f + s * .232f, 1.073f, 8.781f, .057f, 2.206f, .063f);
            for (int i = 0; i < 7; i++) b.Box(Paint.Granite, -11.788f, .216f + .29f * i, 8.766f, .46f, .053f, .069f);
            b.Box(Paint.Blue, -11.784f, .42f, 8.363f, .642f, .91f, .586f);
            b.Box(Paint.Ink, -11.784f, .901f, 8.363f, .697f, .069f, .637f);
            Bicycle(b, -13.1f, 8.239f, Paint.Rose);
            Bicycle(b, -14.314f, 8.627f, Paint.Scarlet);
        }

        private static void Bicycle(Batch b, float x, float z, Paint paint)
        {
            Vector3 At(float dx, float y, float dz = 0) => new Vector3(x + dx, y, z + dz);
            void Wheel(Vector3 center, float radius)
            {
                Vector3 Rim(int i) => center + new Vector3(Mathf.Sin(i * Mathf.PI / 9), Mathf.Cos(i * Mathf.PI / 9), 0) * radius;
                for (int i = 0; i < 18; i++)
                {
                    b.Beam(Paint.Onyx, Rim(i), Rim(i + 1), .033f);
                    if (i % 2 == 0) b.Beam(Paint.Mist, center, Rim(i), .008f);
                }
            }
            foreach (int s in Sides)
            {
                var hub = At(s * .344f, .186f);
                Wheel(hub, .205f);
                b.Beam(paint, hub, At(-.036f, .254f), .04f);
                var training = At(-.346f, .046f, s * .131f);
                b.Beam(Paint.Mist, At(-.344f, .186f), training, .019f);
                Wheel(training, .068f);
            }
            b.Beam(paint, At(-.344f, .186f), At(-.143f, .545f), .038f);
            b.Beam(paint, At(-.036f, .254f), At(-.143f, .598f), .039f);
            b.Beam(paint, At(-.036f, .254f), At(.242f, .508f), .042f);
            b.Beam(paint, At(.344f, .186f), At(.198f, .763f), .034f);
            b.Beam(Paint.Steel, At(.198f, .763f, -.202f), At(.198f, .763f, .202f), .035f);
            b.Cushion(Paint.Steel, At(-.143f, .617f), new Vector3(.117f, .033f, .082f));
            b.Round(Paint.Ivory, At(.382f, .649f), .083f, .124f, .168f, 10);
        }

        private void BuildFront(Batch lights)
        {
            var b = new Batch();
            // Stepped tile courses meet along a short clay ridge over the garage.
            b.Box(Paint.Linen, -12.55f, 2.705f, 0, 10.91f, .10f, 6.624f);
            b.Box(Paint.Linen, -13.88f, 2.705f, 6.006f, 8.25f, .10f, 6.617f);
            foreach (int s in Sides)
            for (int i = 0; i < 13; i++)
            {
                float z = s * (3.204f - .256f * i);
                float y = 2.781f + .093f * i;
                b.Box(i % 3 == 0 ? Paint.Cocoa : Paint.Terracotta, -12.56f, y, z, 10.916f, .125f, .276f);
                b.Box(Paint.Terracotta, -13.882f, y, 6.016f + z, 8.266f, .126f, .276f);
                b.Box(Paint.Plaster, -17.36f, 2.71f + .0465f * i, z, .29f, .113f + .093f * i, .259f);
                b.Box(Paint.Plaster, -17.36f, 2.71f + .0465f * i, 6.016f + z, .29f, .113f + .093f * i, .259f);
            }
            foreach (float z in new[] { 0f, 6.016f })
            {
                b.Box(Paint.Mist, -17.534f, 3.174f, z, .126f, .495f, .832f);
                for (int i = 0; i < 5; i++) b.Box(Paint.Linen, -17.612f, 2.982f + .089f * i, z, .05f, .043f, .759f);
            }
            // Shuttered windows with closed slats.
            void Window(float z, float width)
            {
                b.Box(Paint.Linen, -17.533f, 1.45f, z, .086f, 1.669f, width);
                b.Box(Paint.Ink, -17.588f, 1.45f, z, .052f, 1.483f, width - .12f);
                for (int i = 0; i < 19; i++)
                    b.Box(Paint.Mist, -17.626f, .784f + i * .075f, z, .028f, .056f, width - .131f);
                b.Box(Paint.Linen, -17.663f, 1.45f, z, .043f, 1.482f, .044f);
                b.Box(Paint.Sand, -17.612f, .628f, z, .25f, .092f, width + .163f);
            }
            Window(-1.85f, 1.5f);
            Window(2.61f, .72f);
            foreach (float z in new[] { -.48f, 1.88f, 3.35f, 8.3f })
            {
                b.Box(Paint.Cocoa, -17.566f, 1.80f, z, .141f, .346f, .114f);
                foreach (int s in Sides)
                    b.Box(Paint.Steel, -17.708f, 1.80f + .139f * s, z, .211f, .044f, .221f);
                lights.Round(Paint.Linen, new Vector3(-17.708f, 1.8f, z), .076f, .084f, .243f, 8);
            }
            for (int i = -10; i <= 10; i++)
            {
                float z = i * .106f;
                float y = 2.78f - .373f * z * z;
                b.Box(Paint.Sand, -18.007f, y, .7f + z, 1.014f, .13f, .131f);
                b.Box(Paint.Terracotta, -18.023f, y + .108f, .7f + z, 1.065f, .089f, .125f);
            }
            for (int i = 0; i < 7; i++)
            {
                b.Box(Paint.Terracotta, -17.758f - .504f * i, -.028f, .7f, .492f, .024f, 1.979f);
                b.Box(Paint.Sand, -17.741f - .504f * i, -.035f, 5.813f, .014f, .011f, 4.28f);
            }
            for (int i = 0; i < 22; i++) b.Rosette(new Vector3(-22.177f, .414f, -3 + i * .576f), .472f, 10);
            b.Finish(this, "Street elevation and canopy");

            // Background scenery beyond the hedge. Keep the street camera and
            // its eyeline clear, and leave the real playable area bounded.
            var street = new Batch();
            street.Box(Paint.Fern, -35.11f, -.227f, 0, 44, .201f, 120);
            street.Box(Paint.Steel, -26.14f, -.136f, 0, 6.68f, .092f, 120);
            foreach (int s in Sides)
            {
                street.Box(Paint.Mist, -26.14f + s * 3.874f, -.084f, 0, 1.067f, .157f, 120);
                street.Box(Paint.Linen, -26.14f + s * 3.303f, -.052f, 0, .105f, .142f, 120);
            }
            bool low = QualitySettings.GetQualityLevel() == 0;
            for (int i = -5; i < 4; i++)
            {
                float z = i * 10 + 3.7f;
                bool tall = i % 3 == 0;
                street.Bungalow(-37, z, 9, tall ? 5.96f : 3.33f, tall ? Paint.Sand : Paint.Linen, tall);
                street.Box(Paint.Walnut, -32.482f, 1.054f, z, .074f, 2.129f, 1.119f);
                foreach (int s in Sides)
                {
                    street.Box(Paint.Ink, -32.482f, 1.391f, z + s * 1.821f, .085f, 1.386f, 1.599f);
                    street.Box(Paint.Gold, -32.422f, 1.391f, z + s * 1.821f, .049f, 1.213f, 1.412f);
                    street.Box(Paint.Linen, -32.373f, 1.391f, z + s * 1.821f, .055f, 1.216f, .062f);
                    if (tall) street.Box(Paint.Ink, -32.482f, 4.256f, z + s * 1.821f, .085f, 1.301f, 1.599f);
                }
                if ((i < 0 || i > 1) && i != -4)
                    street.Bungalow(-16, z, 8.94f, tall ? 6.31f : 3.61f, tall ? Paint.Mist : Paint.Linen, tall);
                int sign = i % 2 == 0 ? 1 : -1;
                street.Palm(-26.14f + sign * 5.31f, i == 0 ? 10.18f : z + 3.62f, 6.34f + sign * .81f, i * 38, low ? 6 : 11);
                if (sign == 1)
                {
                    street.Box(Paint.Steel, -30.371f, 2.203f, z - 2.5f, .111f, 4.563f, .111f);
                    street.Beam(Paint.Steel, new Vector3(-30.371f, 4.36f, z - 2.5f), new Vector3(-29.501f, 4.999f, z - 2.5f), .092f);
                    street.Box(Paint.Steel, -29.267f, 4.991f, z - 2.5f, .592f, .093f, .324f);
                    lights.Box(Paint.Linen, -29.267f, 4.933f, z - 2.5f, .489f, .036f, .268f);
                }
            }
            street.Finish(this, "Front road and palms").GetComponent<Renderer>().shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
