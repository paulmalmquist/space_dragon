using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using SpaceDragon.Family;
using SpaceDragon.Traversal;
using UnityEngine;

namespace SpaceDragon.Playground.Tests
{
    /// <summary>What the brighter night must do, worked out from the level and the sky picture the game ships.</summary>
    public sealed class NightTests
    {
        private static Level now, night;

        [OneTimeSetUp]
        public void Build() { now = new Level(false); nowLight = Light.Here(); night = new Level(true); nightLight = Light.Here(); }

        // The scene's light is one set of numbers for the whole engine, so each level's is copied when it is built.
        private struct Light
        {
            public float moon, fogStart, fogEnd, skyExposure; public Vector3 moonLight, moonWay, above, beside, haze; public Color tint; public Material sky;
            public static Light Here() => new Light
            {
                moon = Level.Moon.intensity, moonLight = Level.Linear(Level.Moon.color) * Level.Moon.intensity, moonWay = Level.Moon.transform.forward,
                above = Level.Linear(RenderSettings.ambientSkyColor), beside = Level.Linear(RenderSettings.ambientEquatorColor), haze = Level.Linear(RenderSettings.fogColor),
                fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance, sky = RenderSettings.skybox, skyExposure = RenderSettings.skybox.Numbers["_Exposure"], tint = RenderSettings.skybox.Colors["_Tint"],
            };
        }
        private static Light nowLight, nightLight;
        private static string Assets([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here), "../../../unity/SpaceDragon/Assets/SpaceDragon");

        [Test]
        public void StaysOffUntilItIsAskedFor()
        {
            bool Asked(params string[] all) => PlaygroundNight.Asked(all);
            Assert.That(PlaygroundNight.Enabled, Is.False);
            Assert.That(Asked() || Asked("Luke.exe") || Asked("Luke.exe", "-playgroundNewLooks") || Asked("Luke.exe", "-playgroundNewLooks", "arms") || Asked("Luke.exe", "night"), Is.False);
            Assert.That(Asked("Luke.exe", "-playgroundNewLooks", "night") && Asked("Luke.exe", "-playgroundNewLooks", "all") && Asked("Luke.exe", "-playgroundNewLooks", "arms,night"), Is.True);
            Assert.That(nowLight.moon, Is.EqualTo(1.25f), "without the switch the scene keeps the light it was built with");
            Assert.That(now.All.Any(one => one.name == "Far-shore"), Is.False);
            Assert.That(now.Paint.All(one => one.Key.Colors["_BaseColor"].Equals(one.Value)), Is.True);
        }

        [Test]
        public void TheGameTurnsItOnOnlyInThePlayground()
        {
            string game = File.ReadAllText(Path.Combine(Assets(), "Playground/Runtime/PlaygroundGame.cs")), project = File.ReadAllText(Path.Combine(Assets(), "Playground/Editor/LukePlaygroundProject.cs"));
            Assert.That(game, Does.Contain("if (!IsRelay) PlaygroundNight.Begin();"), "the relay run keeps its own light");
            var arena = File.ReadAllText(Path.Combine(Assets(), "Playground/Runtime/ArenaGame.cs"));
            Assert.That(arena, Does.Contain("PlaygroundNight.LightCast(true)"), "the arena keeps its portrait fill");
            Assert.That(arena, Does.Not.Contain("PlaygroundNight.Begin"), "the arena never enables the night rig");
            Assert.That(project, Does.Contain("new GameObject(\"Playground.camera-fill\")").And.Contain("new GameObject(\"Playground.world\")").And.Contain("fill.intensity = 1.6f"), "Level.cs stands in for these");
        }

        [Test]
        public void BothNightsShowOneWhiteFenceWithAClearDockOpening()
        {
            foreach (var level in new[] { now, night })
            {
                Assert.That(level.All.Any(item => item.name == "Playset"), Is.False);
                var fence = level.Renderers.Single(part => part.gameObject.name == "Lake fence");
                Assert.That(fence.sharedMaterial.Colors["_BaseColor"], Is.EqualTo(LakeFence.White));
                var mesh = fence.gameObject.GetComponent<MeshFilter>().sharedMesh;
                var vertices = mesh.vertices;
                var faces = mesh.triangles;
                var south = Array.Find(level.World.solids, solid => solid.id == "yard-east-south");
                var north = Array.Find(level.World.solids, solid => solid.id == "yard-east-north");
                Assert.That(LakeFence.Height, Is.EqualTo(south.maxY).Within(.0001));
                Assert.That(vertices.Any(v => v.x > 9.9f && Mathf.Abs(v.y - LakeFence.Height) < .0001f), Is.True);
                // Decorative caps are above the fence. At walkable height no
                // triangle may bridge the gate, even when all vertices are outside it.
                for (int i = 0; i < faces.Length; i += 3)
                {
                    var a = vertices[faces[i]]; var b = vertices[faces[i + 1]]; var c = vertices[faces[i + 2]];
                    if (Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < 9.9f || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > LakeFence.Height) continue;
                    bool clear = Mathf.Max(a.z, Mathf.Max(b.z, c.z)) <= south.maxZ + .0001 ||
                        Mathf.Min(a.z, Mathf.Min(b.z, c.z)) >= north.minZ - .0001;
                    Assert.IsTrue(clear, "gate blocked by triangle " + i / 3);
                }
            }
        }

        [Test]
        public void ChangesEveryLampItNamesAndAddsNone()
        {
            Assert.That(night.Lamps.Count(), Is.EqualTo(now.Lamps.Count()));
            foreach (var lamp in PlaygroundNight.Lamps)
            {
                var before = night.LampsBefore[lamp.name]; var after = night.Lamp(lamp.name);
                Assert.That(after.intensity, Is.EqualTo(lamp.power).And.LessThan(before.power), lamp.name);
                Assert.That(after.range, Is.EqualTo(before.range), lamp.name + " would light more things, which costs frame time");
                Assert.That(Vector3.Distance(after.transform.position, before.at + lamp.move), Is.LessThan(.001f), lamp.name);
            }
        }

        [Test]
        public void LampsNoLongerBurnTheWallsBesideThem()
        {
            // How strongly the nearest wall is lit: power over distance squared. The film's burned-out wall gets 18.
            foreach (string name in new[] { "garage.light.source", "patio.light" })
            {
                float before = OnTheWall(now, name), after = OnTheWall(night, name);
                TestContext.Out.WriteLine($"{name}: {before:0.0} before, {after:0.0} after");
                Assert.That(before, Is.GreaterThan(15), name); Assert.That(after, Is.InRange(1.5f, 6f), name + ": plaster keeps its texture up to about 6 in the drawings, and the porch looks unlit under 4");
            }
        }
        private static float OnTheWall(Level level, string name)
        {
            var lamp = level.Lamp(name); var at = lamp.transform.position; float near = float.MaxValue;
            foreach (var one in level.World.solids)
            {
                float x = Mathf.Max(0, Mathf.Max((float)one.minX - at.x, at.x - (float)one.maxX)), y = Mathf.Max(0, Mathf.Max((float)one.minY - at.y, at.y - (float)one.maxY)), z = Mathf.Max(0, Mathf.Max((float)one.minZ - at.z, at.z - (float)one.maxZ));
                float gap = Mathf.Sqrt(x * x + y * y + z * z); if (gap > .05f) near = Mathf.Min(near, gap);
            }
            return lamp.intensity / (near * near);
        }

        [Test]
        public void ShadeKeepsAShareOfTheMoonlight()
        {
            // On the lawn, moonlit ground beside shaded ground. Past about 12 to 1 the film curve crushes the shade to black.
            float Ratio(Light light) => 1 + Level.Bright(light.moonLight) * -light.moonWay.y / Level.Bright(light.above);
            TestContext.Out.WriteLine($"moonlit to shaded: {Ratio(nowLight):0.0} to 1 before, {Ratio(nightLight):0.0} to 1 after");
            Assert.That(Ratio(nowLight), Is.GreaterThan(12)); Assert.That(Ratio(nightLight), Is.InRange(4f, 8f), "bright enough to see, dark enough to be night");
        }

        [Test]
        public void DistanceEndsInTheSkyAboveTheLake()
        {
            var sky = Above(nightLight, 0, 3); var haze = nightLight.haze;
            TestContext.Out.WriteLine($"sky over the lake ({sky.x:0.000}, {sky.y:0.000}, {sky.z:0.000}), haze ({haze.x:0.000}, {haze.y:0.000}, {haze.z:0.000})");
            foreach (var (one, other) in new[] { (sky.x, haze.x), (sky.y, haze.y), (sky.z, haze.z) }) Assert.That(other / one, Is.InRange(.8f, 1.25f));
            Assert.That(nightLight.fogEnd, Is.GreaterThan(now.Renderers.Where(one => one.gameObject.name == "Far-light").Max(one => one.transform.position.x) + 40), "the far shore's lights stay lit");
        }
        /// <summary>The mean light of the shipped sky picture between two heights above the lake (degrees), as the night shows it.</summary>
        private static Vector3 Above(Light light, float from, float to)
        {
            var (wide, high, dots) = Radiance(Path.Combine(Assets(), "Imported/daylight.hdr")); var sum = Vector3.zero; int count = 0;
            for (int y = (int)((90 - to) / 180 * high); y < (int)((90 - from) / 180 * high); y++)
                for (int azimuth = -60; azimuth < 60; azimuth++) { int x = (int)((.5f + azimuth / 360f) * wide), at = (y * wide + x) * 3; sum += new Vector3(dots[at], dots[at + 1], dots[at + 2]); count++; }
            return Vector3.Scale(sum / count, Level.Linear(light.tint)) * (4.5948f * Level.Linear(light.skyExposure)); // what Skybox/Cubemap multiplies
        }
        private static (int wide, int high, float[] dots) Radiance(string file)
        {
            var raw = File.ReadAllBytes(file); int at = 0;
            string Line() { int from = at; while (raw[at] != '\n') at++; return System.Text.Encoding.ASCII.GetString(raw, from, at++ - from); }
            while (Line().Length > 0) { }
            var size = Line().Split(' '); int high = int.Parse(size[1]), wide = int.Parse(size[3]); var dots = new float[wide * high * 3]; var row = new byte[wide * 4];
            for (int y = 0; y < high; y++)
            {
                at += 4;
                for (int i = 0; i < row.Length;) { int run = raw[at++]; if (run > 128) { byte same = raw[at++]; for (run -= 128; run > 0; run--) row[i++] = same; } else for (; run > 0; run--) row[i++] = raw[at++]; }
                for (int x = 0; x < wide; x++) { float unit = Mathf.Pow(2, row[wide * 3 + x] - 136); for (int c = 0; c < 3; c++) dots[(y * wide + x) * 3 + c] = row[wide * c + x] * unit; }
            }
            return (wide, high, dots);
        }

        [Test]
        public void AWoodedShoreClosesTheLake()
        {
            var shore = night.Renderers.Single(one => one.gameObject.name == "Far-shore"); var mesh = shore.gameObject.GetComponent<MeshFilter>().sharedMesh; var at = mesh.vertices; var faces = mesh.triangles;
            Assert.That(faces.Length / 3, Is.LessThan(3000), "one cheap strip");
            Assert.That(shore.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            var water = now.Renderers.Where(one => one.gameObject.name == "Lake").ToArray(); Assert.That(water.Length, Is.GreaterThan(0));
            var middle = new Vector3(20, 0, 0);
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = at[faces[i]], b = at[faces[i + 1]], c = at[faces[i + 2]];
                Assert.That(Vector3.Dot(Vector3.Cross(b - a, c - a), middle - a), Is.GreaterThan(0), "Unity shows only the side that faces inward");
            }
            var tops = Enumerable.Range(0, at.Length / 2).Select(i => at[i * 2 + 1].y).ToArray(); TestContext.Out.WriteLine($"{faces.Length / 3} triangles, treetops {tops.Min():0.0} to {tops.Max():0.0} m");
            Assert.That(tops.Min(), Is.GreaterThan(3)); Assert.That(tops.Max(), Is.LessThan(14));
            // Seen from the lawn, the dock, the air above it and the street, every way round ends in trees, down to below the ground's own edge.
            foreach (var eye in new[] { new Vector3(16, 1.6f, -10), new Vector3(6, 3, 0), new Vector3(38, 2, 0), new Vector3(28, 7, 0), new Vector3(-26, 2, 40) })
                for (int turn = 0; turn < 360; turn += 2)
                {
                    float x = Mathf.Cos(turn * Mathf.Deg2Rad), z = Mathf.Sin(turn * Mathf.Deg2Rad);
                    float reach = Mathf.Min((x > 0 ? 181 - eye.x : eye.x + 121) / Mathf.Max(1e-4f, Mathf.Abs(x)), (z > 0 ? 121 - eye.z : eye.z + 121) / Mathf.Max(1e-4f, Mathf.Abs(z)));
                    var end = eye + new Vector3(x, 0, z) * reach; var near = Enumerable.Range(0, at.Length / 2).Where(i => Vector2.Distance(new Vector2(at[i * 2].x, at[i * 2].z), new Vector2(end.x, end.z)) < 1.2f).ToArray();
                    Assert.That(near.Length, Is.GreaterThan(0), $"a gap in the trees from {eye} turned {turn}");
                    Assert.That(near.Max(i => at[i * 2 + 1].y), Is.GreaterThan(3));
                    float lawn = Mathf.Min((x > 0 ? 17 - eye.x : eye.x + 72) / Mathf.Max(1e-4f, Mathf.Abs(x)), (z > 0 ? 72 - eye.z : eye.z + 72) / Mathf.Max(1e-4f, Mathf.Abs(z)));
                    if (lawn > 0 && (eye + new Vector3(x, 0, z) * lawn).x < 16.9f) Assert.That((near.Min(i => at[i * 2].y) - eye.y) / reach, Is.LessThan(-eye.y / lawn), $"sky shows under the trees from {eye} turned {turn}");
                }
        }

        [Test]
        public void PaintsCopiesAndNeverTheSharedMaterials()
        {
            Assert.That(night.Paint.All(one => one.Key.Colors["_BaseColor"].Equals(one.Value)), Is.True, "the Editor and the Arena share these");
            foreach (var paint in PlaygroundNight.Paints)
            {
                var before = night.Paint.Keys.Single(one => one.name == paint.Key); var parts = night.Renderers.Where((one, i) => i < now.Renderers.Count() && now.Renderers.ElementAt(i).sharedMaterial.name == paint.Key).ToArray();
                Assert.That(parts.Length, Is.GreaterThan(0), paint.Key); Assert.That(parts.Select(one => one.sharedMaterial).Distinct().Count(), Is.EqualTo(1), paint.Key + ": one copy keeps its parts in one batch");
                Assert.That(parts[0].sharedMaterial, Is.Not.SameAs(before)); Assert.That(parts[0].sharedMaterial.Colors["_BaseColor"], Is.EqualTo(paint.Value), paint.Key);
                Assert.That(Level.Bright(Level.Linear(paint.Value)), Is.GreaterThan(Level.Bright(Level.Linear(before.Colors["_BaseColor"]))), paint.Key);
            }
            Assert.That(night.Renderers.Where(one => one.gameObject.name == "Lake").All(one => !one.receiveShadows), Is.True, "palms threw hard shadows on open water");
            Assert.That(night.Renderers.Count(), Is.EqualTo(now.Renderers.Count() + 1));
            Assert.That(nightLight.sky, Is.Not.SameAs(nowLight.sky)); Assert.That(nightLight.skyExposure, Is.EqualTo(PlaygroundNight.SkyExposure));
        }
    }
}
