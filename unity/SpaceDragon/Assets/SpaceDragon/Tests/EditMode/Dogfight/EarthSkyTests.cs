using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>The Earth's light, against geometry and the published share of sunlight the Earth sends back.</summary>
    public sealed class EarthSkyTests
    {
        static readonly Vector3 Middle = new Vector3(0, -26800, 0), Sun = new Vector3(-30, 45, 25).normalized, One = Vector3.one;
        const float Radius = 26000;
        static EarthSky Lit(Vector3 sun) => new EarthSky(Middle, Radius, sun, One, Vector3.zero);
        static Vector3 Tilted(float degrees, float turn = 0)
        {
            float up = degrees * Mathf.Deg2Rad, round = turn * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(up) * Mathf.Sin(round), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Cos(round));
        }

        [Test] public void TheEarthEndsFourteenDegreesBelowLevel()
        {
            float edge = -Mathf.Acos(Radius / -Middle.y) * Mathf.Rad2Deg; // -14.04
            var sky = Lit(Vector3.up);
            for (int turn = 0; turn < 360; turn += 15)
            {
                Assert.That(sky.From(Tilted(edge + .2f, turn)).y, Is.Zero, "space just above the edge");
                Assert.That(sky.From(Tilted(edge - .2f, turn)).y, Is.GreaterThan(.9f), "sunlit ground just below it");
            }
        }

        [Test] public void APlateFacingDownGetsWhatTheGroundSendsIt()
        {
            // The same sum done the other way: over patches of ground instead of directions from the ship.
            float distance = -Middle.y / Radius; double sum = 0; const int rings = 600, slices = 360;
            for (int i = 0; i < rings; i++)
            {
                float lean = (i + .5f) / rings * .3f; // ground past 14 degrees is over the horizon
                for (int k = 0; k < slices; k++)
                {
                    float turn = (k + .5f) / slices * 2 * Mathf.PI;
                    var up = new Vector3(Mathf.Sin(lean) * Mathf.Cos(turn), Mathf.Cos(lean), Mathf.Sin(lean) * Mathf.Sin(turn));
                    var way = up + new Vector3(0, -distance, 0); float far = way.magnitude; way /= far;
                    float leaves = -Vector3.Dot(way, up), lands = -way.y;
                    if (leaves <= 0) continue;
                    double patch = Mathf.Sin(lean) * (.3 / rings) * (2 * System.Math.PI / slices);
                    sum += Mathf.Max(0, Vector3.Dot(up, Sun)) * leaves * lands * patch / (System.Math.PI * far * far);
                }
            }
            float light = Lit(Sun).Falling(Vector3.down).x;
            TestContext.WriteLine($"Facing the Earth: {light:F3} of the sunlit ground, {sum:F3} counted from the ground up");
            Assert.That(light, Is.EqualTo((float)sum).Within(.01f));
        }

        [Test] public void ARealShipGetsAboutAFifthOfTheSunlightFromBelow()
        {
            // Average reflection .29 times a sun 49 degrees up times the part of the view the Earth fills.
            var sky = new EarthSky(Middle, Radius, Sun, EarthSky.Share, Vector3.zero);
            var light = sky.Falling(Vector3.down); float all = Vector3.Dot(light, new Vector3(.2126f, .7152f, .0722f));
            Assert.That(all, Is.InRange(.17f, .24f));
            Assert.That(light.z, Is.GreaterThan(light.x), "the Earth's light leans blue");
            Assert.That(sky.Falling(Vector3.up).magnitude, Is.LessThan(.001f), "nothing comes from above");
        }

        [Test] public void NothingIsBrighterThanSunlitGroundAndNightIsDark()
        {
            var day = Lit(Sun); var night = Lit(Vector3.down);
            for (int copy = 0; copy < 7; copy++) for (int tilt = -90; tilt <= 90; tilt += 10) for (int turn = 0; turn < 360; turn += 30)
            {
                var way = Tilted(tilt, turn); float rough = EarthSky.Roughness(copy);
                Assert.That(day.Mirrored(way, rough, 64).x, Is.InRange(0, 1.0001f));
                Assert.That(night.Mirrored(way, rough, 64).x, Is.Zero);
            }
        }

        [Test] public void ARougherMirrorHasASofterHorizon()
        {
            var sky = Lit(Vector3.up); float last = 0;
            for (int copy = 1; copy < 7; copy++)
            {
                float rough = EarthSky.Roughness(copy), from = 90, to = -90;
                // How many degrees it takes to go from nine tenths of the Earth's light to one tenth.
                for (float tilt = -90; tilt <= 90; tilt += .5f)
                {
                    float light = sky.Mirrored(Tilted(tilt), rough, 512).x / sky.Mirrored(Vector3.down, rough, 512).x;
                    if (light < .9f && from == 90) from = tilt;
                    if (light > .1f) to = tilt;
                }
                TestContext.WriteLine($"Roughness {rough:F2}: the horizon is {to - from:F1} degrees wide");
                Assert.That(to - from, Is.GreaterThan(last)); last = to - from;
            }
        }

        [Test] public void TheHazeIsAsBrightAsCleanAir()
        {
            // Sunlight scattered back by clean air (Rayleigh's law), against what the ground's shader draws with this haze.
            var haze = EarthSky.Haze; var sunlight = new Vector3(1, .871f, .711f) * 2.6f;
            var thick = new Vector3(.0506f, .1001f, .2271f); // clean air straight down, at 650, 550 and 450 nm
            foreach (float tilt in new[] { 0f, 20, 40, 50, 60, 65, 70, 73 })
            {
                float down = tilt * Mathf.Deg2Rad, height = -Middle.y / Radius;
                float round = Mathf.Asin(height * Mathf.Sin(down)) - down, leaves = Mathf.Cos(round + down);
                float far = tilt == 0 ? 800 : Radius * Mathf.Sin(round) / Mathf.Sin(down);
                var air = Vector3.zero;
                for (int turn = 0; turn < 360; turn += 15)
                {
                    float at = turn * Mathf.Deg2Rad;
                    var ground = new Vector3(Mathf.Sin(round) * Mathf.Cos(at), Mathf.Cos(round), Mathf.Sin(round) * Mathf.Sin(at));
                    var way = new Vector3(Mathf.Sin(down) * Mathf.Cos(at), -Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(at));
                    float lands = Vector3.Dot(ground, Sun), bend = Vector3.Dot(way, Sun), path = 1 / lands + 1 / leaves;
                    float share = .75f * (1 + bend * bend) / (4 * (lands + leaves)) * lands / 24;
                    air += new Vector3(1 - Mathf.Exp(-thick.x * path), 1 - Mathf.Exp(-thick.y * path), 1 - Mathf.Exp(-thick.z * path)) * share;
                }
                air = Vector3.Scale(air, sunlight);
                // NearOrbitSurface.shader: max(limb*.3, aerial*.75) of the haze, .95 as bright by day.
                float mix = Mathf.Max(Mathf.Pow(1 - leaves, 4) * .3f, (1 - Mathf.Pow(2, -far * .00024f)) * .75f) * .95f;
                TestContext.WriteLine($"{tilt} degrees from straight down: drawn {haze * mix}, clean air {air}");
                for (int i = 0; i < 3; i++) Assert.That(haze[i] * mix / air[i], Is.InRange(.8f, 1.25f));
            }
        }

        [Test] public void TheGroundPassesAsFastAsTheShipFlies()
        {
            var below = Vector3.up * Radius; // the ground right under the ship, seen from the middle of the Earth
            foreach (var flown in new[] { new Vector3(0, 0, 54), new Vector3(122, 0, 0), new Vector3(-300, 40, 500), new Vector3(2000, -900, -1500) })
            {
                var moved = EarthSky.Passing(flown, Radius) * below - below; var level = new Vector3(flown.x, 0, flown.z);
                Assert.That((new Vector3(moved.x, 0, moved.z) + level).magnitude, Is.LessThan(level.magnitude * .01f + .01f), "it goes backwards, as far as the ship went forwards");
            }
            Assert.That(EarthSky.Passing(new Vector3(0, 700, 0), Radius), Is.EqualTo(Quaternion.identity), "climbing turns nothing");
        }

        [Test] public void ThePassingGroundNeverJumps()
        {
            // A fast, turning flight at 60 pictures a second. At 122 m/s the ground moves about 2 m a picture.
            var at = Vector3.zero; var last = Vector3.up * Radius;
            for (int i = 0; i < 3600; i++)
            {
                float turn = Mathf.Sin(i * .004f) * 3; at += new Vector3(Mathf.Sin(turn), .3f * Mathf.Cos(i * .01f), Mathf.Cos(turn)) * (122f / 60);
                var point = EarthSky.Passing(at, Radius) * (Vector3.up * Radius);
                Assert.That((point - last).magnitude, Is.LessThan(2.1f), "picture " + i); last = point;
            }
            Assert.That((EarthSky.Passing(Vector3.zero, Radius) * (Vector3.up * Radius) - Vector3.up * Radius).magnitude, Is.Zero, "home again, the same ground is back");
        }

        [Test] public void EachCopyHasTheRoughnessTheShadersLookFor()
        {
            for (int copy = 0; copy < 7; copy++)
            {
                float rough = EarthSky.Roughness(copy);
                Assert.That(rough * (1.7f - .7f * rough) * 6, Is.EqualTo(copy).Within(.001f));
            }
        }

        [Test] public void TheSixPicturesMeetAtTheirEdges()
        {
            var edges = new List<(int face, Vector3 way)>();
            for (int face = 0; face < 6; face++) for (float at = -.9f; at < 1; at += .2f)
            {
                edges.Add((face, EarthSky.Way(face, -1, at))); edges.Add((face, EarthSky.Way(face, 1, at)));
                edges.Add((face, EarthSky.Way(face, at, -1))); edges.Add((face, EarthSky.Way(face, at, 1)));
            }
            foreach (var edge in edges)
                Assert.That(edges.FindAll(other => other.face != edge.face && (other.way - edge.way).magnitude < .001f), Has.Count.EqualTo(1));
            Assert.That(EarthSky.Way(3, 0, 0), Is.EqualTo(Vector3.down)); Assert.That(EarthSky.Way(4, 0, 0), Is.EqualTo(Vector3.forward));
            for (int face = 0; face < 6; face++) if (face != 2 && face != 3) Assert.That(EarthSky.Way(face, 0, .5f).y, Is.LessThan(0), "rows run down");
        }
    }
}
