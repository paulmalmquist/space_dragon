using System;
using System.Collections.Generic;
using System.Linq;
using SpaceDragon.Family;
using SpaceDragon.Traversal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.Playground.Editor
{
    // LukePlaygroundScene.cs is the other half of this class: the level, its materials and its light, as the game builds them.
    public static partial class LukePlaygroundProject
    {
        internal const string Generated = "Generated", MaterialFolder = "Generated/Materials";
        private const string Surfaces = "Surfaces", SkyPath = "daylight.hdr", PodPath = "rescue-pod-v002.glb";
        private sealed class SetupEvidence { public bool podAssetUsed, skyAssetUsed; }

        internal static TraversalWorld Build()
        {
            var world = LukePlaygroundData.Create(); var paint = new Palette(); var evidence = new SetupEvidence();
            var root = new GameObject("Playground.world").transform;
            BuildGround(root, paint); BuildSolids(world, root, paint, evidence); BuildScenery(root, paint); BuildInterior(root, paint);
            BuildLighting(paint);
            // The player adds this mesh at startup in PlaygroundGame.BuildYard.
            LakeFence.Place(root, LakeFence.Border(false), Lit("White vinyl", LakeFence.White, .32f));
            return world;
        }
        internal static Mesh SparkShape() => DiamondMesh();
    }
}

namespace SpaceDragon.Playground.Tests
{
    using SpaceDragon.Playground.Editor;

    /// <summary>The Playground as the game builds it, with or without the brighter night.</summary>
    internal sealed class Level
    {
        public readonly TraversalWorld World;
        public readonly List<GameObject> All;
        /// <summary>The colour of every shared material before the night, to show that the night never repaints one.</summary>
        public readonly Dictionary<Material, Color> Paint;
        public readonly Dictionary<string, (float power, float range, Vector3 at)> LampsBefore;

        public Level(bool night)
        {
            GameObject.All = All = new List<GameObject>();
            World = LukePlaygroundProject.Build();
            // The camera and its fill light come from LukePlaygroundProject.BuildCamera, which needs the whole Editor.
            var camera = new GameObject("Playground.camera"); camera.transform.position = new Vector3(-2, 2.4f, -5.5f);
            var fill = new GameObject("Playground.camera-fill").AddComponent<Light>();
            fill.transform.SetParent(camera.transform, false); fill.transform.localPosition = new Vector3(.6f, .5f, 0);
            fill.type = LightType.Point; fill.color = new Color(1, .93f, .84f); fill.intensity = 1.6f; fill.range = 9;

            Paint = Renderers.Select(one => one.sharedMaterial).Distinct().ToDictionary(one => one, one => one.Colors["_BaseColor"]);
            LampsBefore = Lamps.ToDictionary(one => one.gameObject.name, one => (one.intensity, one.range, one.transform.position));
            PlaygroundNight.Enabled = night;
            try { PlaygroundNight.Begin(); } finally { PlaygroundNight.Enabled = false; GameObject.All = null; }
        }

        public IEnumerable<MeshRenderer> Renderers => All.Select(one => one.GetComponent<MeshRenderer>()).Where(one => one != null && one.sharedMaterial != null);
        public IEnumerable<Light> Lamps => All.Select(one => one.GetComponent<Light>()).Where(one => one != null && one.type == LightType.Point);
        public Light Lamp(string name) => Lamps.First(one => one.gameObject.name == name);
        public Material Look(string thing) => Renderers.First(one => one.gameObject.name == thing).sharedMaterial;
        public static Light Moon => RenderSettings.sun;

        /// <summary>The colour grade the scene builder baked.</summary>
        public (float exposure, float contrast, float saturation, float bloomAt, float bloom, float spread, float vignette) Grade
        {
            get
            {
                var profile = All.Select(one => one.GetComponent<Volume>()).First(one => one != null).sharedProfile;
                profile.TryGet<ColorAdjustments>(out var color); profile.TryGet<Bloom>(out var bloom); profile.TryGet<Vignette>(out var edge);
                return (color.postExposure.value, color.contrast.value, color.saturation.value, bloom.threshold.value, bloom.intensity.value, bloom.scatter.value, edge.intensity.value);
            }
        }

        /// <summary>A colour as light: what Unity makes of the number typed into the scene.</summary>
        public static Vector3 Linear(Color c) => new Vector3(Linear(c.r), Linear(c.g), Linear(c.b));
        public static float Linear(float x) => x <= .04045f ? x / 12.92f : Mathf.Pow((x + .055f) / 1.055f, 2.4f);
        public static float Bright(Vector3 light) => light.x * .2126f + light.y * .7152f + light.z * .0722f;
    }
}
