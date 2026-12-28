using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Playground.Tests
{
    using SpaceDragon.Playground.Editor;

    /// <summary>
    /// Writes the level, its light and the filmed minute down for draw.mjs, once as it is today and once with the night:
    /// SKETCH=/some/folder dotnet test tools/unity/playground-night --filter Sketch
    /// </summary>
    public sealed class Sketch
    {
        [Test]
        public void WritesBothNights()
        {
            string to = Environment.GetEnvironmentVariable("SKETCH");
            if (string.IsNullOrEmpty(to)) Assert.Ignore("Set SKETCH to a folder to write the level down for draw.mjs.");
            foreach (bool night in new[] { false, true }) Write(new Level(night), Path.Combine(to, night ? "night" : "now"));
        }

        private static float[] A(Vector3 v) => new[] { v.x, v.y, v.z };
        private static float[] A(Quaternion q) => new[] { q.x, q.y, q.z, q.w };
        private static float[] A(Color c) => new[] { c.r, c.g, c.b };

        private static void Write(Level level, string to)
        {
            Directory.CreateDirectory(to);
            var body = new MemoryStream(); var data = new BinaryWriter(body);
            var known = new Dictionary<Mesh, int>(); var meshes = new List<object>(); var things = new List<object>(); var looks = new List<Material>();
            int Shape(Mesh mesh)
            {
                if (known.TryGetValue(mesh, out int id)) return id;
                long at = body.Position; var points = mesh.vertices; var normals = mesh.normals; var uv = mesh.uv;
                for (int i = 0; i < points.Length; i++)
                {
                    foreach (float value in A(points[i])) data.Write(value);
                    foreach (float value in A(normals[i])) data.Write(value);
                    var on = uv != null && i < uv.Length ? uv[i] : new Vector2(0, 0); data.Write(on.x); data.Write(on.y);
                }
                long faces = body.Position; foreach (int i in mesh.triangles) data.Write(i);
                meshes.Add(new { mesh.name, at, points = points.Length, faces, count = mesh.triangles.Length });
                return known[mesh] = meshes.Count - 1;
            }
            int Look(Material one) { int i = looks.IndexOf(one); if (i < 0) { looks.Add(one); i = looks.Count - 1; } return i; }
            foreach (var one in level.Renderers)
            {
                var shape = one.gameObject.GetComponent<MeshFilter>()?.sharedMesh; if (shape == null) continue;
                bool shadow = one.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On;
                things.Add(new { one.gameObject.name, mesh = Shape(shape), look = Look(one.sharedMaterial), at = A(one.transform.position), turn = A(one.transform.rotation), size = A(one.transform.localScale), shadow, shaded = one.receiveShadows });
            }
            int diamond = Shape(LukePlaygroundProject.SparkShape());
            var spark = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Play-spark" }; spark.SetColor("_BaseColor", new Color(3.4f, 2.788f, 1.224f));
            foreach (var one in level.World.sparks)
                things.Add(new { name = "Spark." + one.id, mesh = diamond, look = Look(spark), at = new[] { (float)one.x, (float)one.y, (float)one.z }, turn = A(Quaternion.identity), size = new[] { .3f, .42f, .3f }, shadow = false, shaded = false });

            float Number(Material one, string slot, float otherwise) => one.Numbers.TryGetValue(slot, out float value) ? value : otherwise;
            var sky = RenderSettings.skybox; var grade = level.Grade; var fill = level.Lamp("Playground.camera-fill");
            var head = new
            {
                meshes, things,
                looks = looks.Select(one => new
                {
                    one.name, glow = one.shader.name.EndsWith("Unlit"), color = A(one.Colors["_BaseColor"]), smooth = Number(one, "_Smoothness", .5f), metal = Number(one, "_Metallic", 0),
                    picture = one.Pictures.TryGetValue("_BaseMap", out var picture) ? Path.GetFileName(picture.name) : null, scale = one.Scales.TryGetValue("_BaseMap", out var by) ? new[] { by.x, by.y } : new[] { 1f, 1f },
                }).ToArray(),
                lamps = level.Lamps.Where(one => one != fill).Select(one => new { one.gameObject.name, at = A(one.transform.position), color = A(one.color), power = one.intensity, one.range }).ToArray(),
                fill = new { at = A(fill.transform.localPosition), color = A(fill.color), power = fill.intensity, fill.range },
                moon = new { way = A(Level.Moon.transform.forward), color = A(Level.Moon.color), power = Level.Moon.intensity },
                sky = new { tint = A(sky.Colors["_Tint"]), exposure = sky.Numbers["_Exposure"], turn = sky.Numbers["_Rotation"], mirror = RenderSettings.reflectionIntensity },
                ambient = new { sky = A(RenderSettings.ambientSkyColor), side = A(RenderSettings.ambientEquatorColor), floor = A(RenderSettings.ambientGroundColor) },
                fog = new { near = RenderSettings.fogStartDistance, far = RenderSettings.fogEndDistance, color = A(RenderSettings.fogColor) },
                grade = new { grade.exposure, grade.contrast, grade.saturation, grade.bloomAt, grade.bloom, grade.spread, grade.vignette },
                film = Film.Of(level.World, 62),
            };
            File.WriteAllBytes(Path.Combine(to, "scene.json"), JsonSerializer.SerializeToUtf8Bytes(head, new JsonSerializerOptions { IncludeFields = true }));
            File.WriteAllBytes(Path.Combine(to, "scene.bin"), body.ToArray());
            TestContext.Out.WriteLine($"{to}: {things.Count} things, {meshes.Count} shapes, {head.lamps.Length} lamps, {looks.Count} looks, {head.film.Count} moments");
        }
    }
}
