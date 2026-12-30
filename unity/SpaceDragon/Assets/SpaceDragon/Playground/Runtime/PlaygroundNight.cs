using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Playground
{
    /// <summary>
    /// A brighter night for Luke's Playground. The film showed a third of the picture nearly black beside
    /// one burned-out wall, and a lake that stopped at a ruled line. Here the moon and the sky light the
    /// shade, the lamps glow instead of burning, trunks and leaves stop being black cutouts, and the lake
    /// fades into the sky in front of a wooded far shore.
    ///
    /// Off until it wins a vote: <c>-playgroundNewLooks night</c> (or <c>all</c>) turns it on for one run.
    /// It adds no light and no texture and widens no lamp. The scene file is never changed, so leaving the
    /// scene, or starting without the switch, brings today's night back.
    /// </summary>
    public static class PlaygroundNight
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool Enabled = false;
#else
        public static bool Enabled = Asked(Environment.GetCommandLineArgs());
#endif

        /// <summary>One lamp's new strength, and how far its light moves off the wall behind it (metres).</summary>
        public readonly struct Lamp
        {
            public readonly string name;
            public readonly float power;
            public readonly Vector3 move;
            public Lamp(string name, float power, Vector3 move = default) { this.name = name; this.power = power; this.move = move; }
        }

        // Tuned on sketches of the filmed minute (tools/unity/playground-night), not yet in the player.
        public const float MoonPower = 2.2f, SkyExposure = 0.36f, FogStart = 28, FogEnd = 320;
        public static readonly Color ShadeAbove = new Color(0.38f, 0.44f, 0.57f), ShadeBeside = new Color(0.31f, 0.36f, 0.46f), ShadeBelow = new Color(0.18f, 0.19f, 0.21f);
        /// <summary>The sky's own colour where it meets the lake, so distance ends in sky and not in a dark band.</summary>
        public static readonly Color Haze = new Color(0.23f, 0.29f, 0.465f);
        public static readonly Color FarTrees = new Color(0.05f, 0.075f, 0.06f);
        /// <summary>New colours for the things that swallowed the moonlight. Each gets one copy of its material, so parts that drew together still do.</summary>
        public static readonly Dictionary<string, Color> Paints = new Dictionary<string, Color>
        {
            ["Play-grass"] = new Color(0.8f, 0.88f, 0.78f),
            ["Play-water"] = new Color(0.055f, 0.12f, 0.2f),
            ["Play-hedge"] = new Color(0.17f, 0.29f, 0.17f),
            ["Play-oak-leaf"] = new Color(0.16f, 0.27f, 0.16f),
            ["Play-palm-leaf"] = new Color(0.19f, 0.36f, 0.2f),
            ["Play-oak-bark"] = new Color(0.6f, 0.54f, 0.5f),
            ["Play-palm-bark"] = new Color(0.72f, 0.66f, 0.6f),
        };
        public static readonly Lamp[] Lamps =
        {
            new Lamp("garage.light.source", 4, new Vector3(0, 0, -0.8f)),
            new Lamp("patio.light", 7, new Vector3(1, 0, 0)),
            new Lamp("pod.light", 4),
            new Lamp("playset.light", 6),
            new Lamp("Playground.camera-fill", 1),
        };

        internal static bool Asked(string[] arguments)
        {
            int at = Array.IndexOf(arguments, "-playgroundNewLooks") + 1;
            return at > 0 && at < arguments.Length && Array.Exists(arguments[at].Split(','), look => look == "all" || look == "night");
        }

        // The portrait shader uses the scene's sky and practical lights. Supply
        // bounced light even when the operator is turned away from the moon.
        internal static void LightCast(bool arena)
        {
            if (arena || !Enabled)
            {
                RenderSettings.ambientSkyColor = new Color(.45f, .51f, .66f);
                RenderSettings.ambientEquatorColor = new Color(.37f, .39f, .46f);
                RenderSettings.ambientGroundColor = new Color(.22f, .21f, .23f);
            }
            if (arena) return;
            // The desk and overhead light used to add up to white on Luke's face.
            // Preserve dimmer authoring and the optional night treatment elsewhere.
            Cap("room.ceiling-light", 4.2f);
            Cap("desk.screen-light", 1.1f);
            Cap("room.floor-light", 4);
            Cap("Playground.camera-fill", 1);
        }

        static void Cap(string name, float maximum)
        {
            var lamp = GameObject.Find(name);
            var light = lamp != null ? lamp.GetComponent<Light>() : null;
            if (light != null) light.intensity = Mathf.Min(light.intensity, maximum);
        }

        /// <summary>Called by PlaygroundGame when Luke's Playground starts. The Arena and the relay run keep their own light.</summary>
        public static void Begin()
        {
            if (!Enabled) return;
            if (RenderSettings.sun != null) RenderSettings.sun.intensity = MoonPower;
            RenderSettings.ambientSkyColor = ShadeAbove;
            RenderSettings.ambientEquatorColor = ShadeBeside;
            RenderSettings.ambientGroundColor = ShadeBelow;
            RenderSettings.fogColor = Haze;
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;
            if (RenderSettings.skybox != null)
            {
                var sky = new Material(RenderSettings.skybox) { name = "Playground.night-sky" };
                sky.SetFloat("_Exposure", SkyExposure);
                RenderSettings.skybox = sky;
            }
            foreach (var lamp in Lamps)
            {
                var found = GameObject.Find(lamp.name);
                var light = found != null ? found.GetComponent<Light>() : null;
                if (light == null) { Debug.LogWarning("PLAYGROUND_NIGHT_NO_LAMP " + lamp.name); continue; }
                light.intensity = lamp.power;
                found.transform.position += lamp.move;
            }

            var world = GameObject.Find("Playground.world");
            if (world == null) return;
            var copies = new Dictionary<Material, Material>();
            Material leaves = null;
            foreach (var part in world.GetComponentsInChildren<MeshRenderer>())
            {
                var look = part.sharedMaterial;
                if (look == null || !Paints.TryGetValue(look.name, out var color)) continue;
                if (look.name == "Play-hedge") leaves = look;
                if (look.name == "Play-water") part.receiveShadows = false; // palms threw hard shadows on open water
                if (!copies.TryGetValue(look, out var copy)) copies[look] = copy = Tinted(look, color);
                part.sharedMaterial = copy;
            }
            if (leaves != null) GrowFarShore(world.transform, Tinted(leaves, FarTrees));
        }

        private static Material Tinted(Material from, Color color)
        {
            var copy = new Material(from);
            copy.SetColor("_BaseColor", color);
            return copy;
        }

        // ---------- The far shore ----------
        // The lake's water ends at x 180 and z 120 either way, and the lawn at x -72 and z 72. The trees stand
        // just past the water and go on round behind the houses, so they end nowhere.
        private const float East = 181, West = -121, Side = 121, Step = 0.8f;

        private static void GrowFarShore(Transform parent, Material trees)
        {
            var shore = new GameObject("Far-shore");
            shore.transform.SetParent(parent, false);
            shore.AddComponent<MeshFilter>().sharedMesh = FarShore();
            var renderer = shore.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = trees;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>One dark strip facing inward. Its upper edge is a wood seen from far away: crowns side by side, a few taller, all of them ragged.</summary>
        internal static Mesh FarShore()
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            uint seed = 20261228;
            float Next() { seed = unchecked(seed * 1664525u + 1013904223u); return (seed >> 8) / 16777216f; }
            void Leg(Vector3 from, Vector3 to)
            {
                float length = Vector3.Distance(from, to);
                var along = (to - from) / length;
                int count = Mathf.CeilToInt(length / Step) + 1, first = points.Count;
                var tops = new float[count];
                for (float at = -4; at < length + 4;)
                {
                    float half = 3 + Next() * 4, tall = 6.5f + Next() * 2.5f + (Next() < 0.2f ? 2.5f : 0);
                    for (int index = 0; index < count; index++)
                    {
                        float off = (index * Step - at) / half;
                        if (off * off < 1) tops[index] = Mathf.Max(tops[index], tall * (0.72f + 0.28f * Mathf.Sqrt(1 - off * off)));
                    }
                    at += half * (0.6f + Next() * 0.7f);
                }
                float clump = 0;
                for (int index = 0; index < count; index++)
                {
                    clump = clump * 0.6f + (Next() - 0.5f) * 0.9f; // leaves, not a smooth line
                    var foot = from + along * Mathf.Min(length, index * Step);
                    points.Add(foot + Vector3.up * -5); // below the far edge of the lawn, even seen from the top of a swing
                    points.Add(foot + Vector3.up * (Mathf.Max(5, tops[index]) + clump));
                    if (index == 0) continue;
                    int a = first + index * 2 - 2;
                    faces.AddRange(new[] { a, a + 3, a + 1, a, a + 2, a + 3 });
                }
            }
            Vector3 southWest = new Vector3(West, 0, -Side), southEast = new Vector3(East, 0, -Side), northEast = new Vector3(East, 0, Side), northWest = new Vector3(West, 0, Side);
            Leg(southWest, southEast);
            Leg(southEast, northEast);
            Leg(northEast, northWest);
            Leg(northWest, southWest);
            var up = new Vector3[points.Count];
            for (int index = 0; index < up.Length; index++) up[index] = Vector3.up; // one even light all the way round
            var mesh = new Mesh { name = "Playground.far-shore" };
            mesh.vertices = points.ToArray();
            mesh.normals = up;
            mesh.triangles = faces.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
