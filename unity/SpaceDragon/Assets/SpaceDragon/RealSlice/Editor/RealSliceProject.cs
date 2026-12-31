using System;
using System.Collections.Generic;
using System.IO;
using SpaceDragon.Look.Editor;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SpaceDragon.RealSlice.Editor
{
    /// <summary>
    /// SD-198: builds a small test scene (one Florida front yard and street edge) from CC0 Poly Haven
    /// photoscans fetched by tools/real-slice/fetch.py, lit with the Town Drive pipeline plus the
    /// "full" photoreal look, so the only thing that differs from Town Drive is the art.
    /// Not part of the game: the scene is git-ignored, absent from build settings and switched off
    /// unless someone runs these menu items or entry points.
    /// </summary>
    public static class RealSliceProject
    {
        const string Root = "Assets/SpaceDragon/RealSlice";
        const string Imported = Root + "/Imported";
        const string Generated = Root + "/Generated";
        public const string ScenePath = Generated + "/RealSlice.unity";
        const string TownPipeline = "Assets/SpaceDragon/TownDrive/Generated/TownDriveURP.asset";
        const string TownRenderer = "Assets/SpaceDragon/TownDrive/Generated/TownDriveRenderer.asset";

        // Surface sizes in metres that one texture repeat covers (Poly Haven scans are ~2 m square).
        static readonly Dictionary<string, float> TileMetres = new()
        {
            ["leafy_grass"] = 2.5f, ["asphalt_02"] = 3f, ["brushed_concrete"] = 2.5f, ["concrete_pavement"] = 1.8f,
            ["plastered_wall_02"] = 2.5f, ["clay_roof_tiles_02"] = 2.5f, ["brown_mud_leaves_01"] = 2f,
        };

        [MenuItem("Space Dragon/Real Slice/Generate test scene")]
        public static void Generate()
        {
            if (!AssetDatabase.IsValidFolder(Imported + "/Models"))
                throw new FileNotFoundException("Run python tools/real-slice/fetch.py first; " + Imported + " is empty.");
            if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder(Root, "Generated");
            ConfigureImports();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var look = new PhotorealLook("full", false);
            var pipeline = look.Pipeline(Load<UniversalRenderPipelineAsset>(TownPipeline), Load<UniversalRendererData>(TownRenderer), Generated + "/RealSlice");

            var world = new GameObject("World").transform;
            var sun = Sun();
            Sky(sun);
            var profile = Volume(look, sun);
            Ground(world);
            House(world);
            Props(world);
            bool closeUp = Environment.GetEnvironmentVariable("SD_SLICE_CLOSEUP") == "1";
            if (closeUp) CloseUpGroup(world); else People(world);
            var cam = MainCamera();
            Bench(cam, pipeline, closeUp);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"SPACE_DRAGON_REAL_SLICE generated {ScenePath} with profile {AssetDatabase.GetAssetPath(profile)}");
        }

        /// <summary>Command line: -executeMethod SpaceDragon.RealSlice.Editor.RealSliceProject.GenerateAndBuild -buildTarget Win64</summary>
        public static void GenerateAndBuild()
        {
            Generate();
            BuildBench();
        }

        [MenuItem("Space Dragon/Real Slice/Build bench player (Windows)")]
        public static void BuildBench()
        {
            string output = Environment.GetEnvironmentVariable("SD_BENCH_OUT");
            if (string.IsNullOrEmpty(output)) output = "Builds/RealSliceBench/RealSliceBench.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = output,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Real Slice bench build failed: " + report.summary.result);
            Debug.Log("SPACE_DRAGON_REAL_SLICE built " + output);
        }

        static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException("Missing " + path);

        // ---------- imports ----------

        static void ConfigureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Imported + "/Surfaces" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                bool normal = path.Contains("_nor_gl_");
                bool data = path.Contains("_arm_") || path.Contains("_urpmask");
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !normal && !data;
                ti.maxTextureSize = 2048;
                ti.mipmapEnabled = true;
                ti.anisoLevel = 8;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            string sky = SkyPath();
            if (AssetImporter.GetAtPath(sky) is TextureImporter hdr)
            {
                hdr.textureShape = TextureImporterShape.Texture2D;
                hdr.mipmapEnabled = false;
                hdr.maxTextureSize = 2048;
                hdr.textureCompression = TextureImporterCompression.Uncompressed;
                hdr.wrapModeU = TextureWrapMode.Repeat;
                hdr.SaveAndReimport();
            }
        }

        static string SkyPath()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Imported + "/Sky" }))
                return AssetDatabase.GUIDToAssetPath(guid);
            throw new FileNotFoundException("No sky HDR in " + Imported + "/Sky");
        }

        /// <summary>Poly Haven ARM = AO, roughness, metal. URP Lit wants metal (R), occlusion (G), smoothness (A).</summary>
        static Texture2D UrpMask(string id)
        {
            string arm = $"{Imported}/Surfaces/{id}/{id}_arm_2k.jpg";
            string mask = $"{Imported}/Surfaces/{id}/{id}_urpmask.png";
            if (!File.Exists(mask))
            {
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                src.LoadImage(File.ReadAllBytes(arm));
                var px = src.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    var c = px[i];
                    px[i] = new Color32(c.b, c.r, 0, (byte)(255 - c.g));
                }
                var dst = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
                dst.SetPixels32(px);
                File.WriteAllBytes(mask, dst.EncodeToPNG());
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(dst);
                AssetDatabase.ImportAsset(mask);
                if (AssetImporter.GetAtPath(mask) is TextureImporter ti)
                {
                    ti.sRGBTexture = false;
                    ti.maxTextureSize = 2048;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
            }
            return Load<Texture2D>(mask);
        }

        static readonly Dictionary<string, Material> surfaces = new();

        static Material Surface(string id)
        {
            if (surfaces.TryGetValue(id, out var cached) && cached != null) return cached;
            string path = $"{Generated}/{id}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            string dir = $"{Imported}/Surfaces/{id}/{id}";
            mat.SetTexture("_BaseMap", Load<Texture2D>(dir + "_diff_2k.jpg"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", Load<Texture2D>(dir + "_nor_gl_2k.jpg"));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            var mask = UrpMask(id);
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.EnableKeyword("_OCCLUSIONMAP");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            surfaces[id] = mat;
            return mat;
        }

        static Material Plain(string name, Color color, float smoothness, float metallic = 0)
        {
            string path = $"{Generated}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- lighting ----------

        static Light Sun()
        {
            var go = new GameObject("Sun");
            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .956f, .9f);
            sun.intensity = 2.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .92f;
            go.transform.rotation = Quaternion.Euler(48f, -38f, 0f); // late morning, from the south-east
            return sun;
        }

        static void Sky(Light sun)
        {
            string path = Generated + "/Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetTexture("_MainTex", Load<Texture>(SkyPath()));
            sky.SetFloat("_Exposure", 1.1f);
            sky.SetFloat("_Rotation", 140f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = .0025f;
            RenderSettings.fogColor = new Color(.74f, .80f, .86f);
            DynamicGI.UpdateEnvironment();
        }

        static VolumeProfile Volume(PhotorealLook look, Light sun)
        {
            string path = Generated + "/RealSliceVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            Add<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(profile);
            bloom.intensity.Override(.12f);
            bloom.threshold.Override(1.1f);
            var adjust = Add<ColorAdjustments>(profile);
            adjust.postExposure.Override(.15f);
            adjust.contrast.Override(6f);
            adjust.saturation.Override(-4f);
            look.Grade(profile, sun);
            var go = new GameObject("Global Volume");
            var volume = go.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var c))
            {
                c = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        // ---------- geometry ----------

        const float Lawn = .15f; // lawn, sidewalk and driveway sit one curb above the road

        static void Ground(Transform world)
        {
            Slab(world, "Road", "asphalt_02", new Vector3(0, -.05f, -5f), new Vector3(80, .1f, 8));
            Slab(world, "Curb", "concrete_pavement", new Vector3(0, Lawn / 2 - .05f, -.85f), new Vector3(80, Lawn + .1f, .3f));
            Slab(world, "Sidewalk", "concrete_pavement", new Vector3(0, Lawn - .04f, .35f), new Vector3(80, .08f, 1.5f));
            Slab(world, "Lawn", "leafy_grass", new Vector3(0, Lawn - .05f, 21f), new Vector3(80, .1f, 41f));
            Slab(world, "Driveway", "brushed_concrete", new Vector3(9f, Lawn - .035f, 10f), new Vector3(6f, .08f, 18.5f));
            Slab(world, "Walk", "concrete_pavement", new Vector3(-2f, Lawn - .035f, 10f), new Vector3(1.3f, .08f, 18.5f));
            Slab(world, "Bed", "brown_mud_leaves_01", new Vector3(-6.5f, Lawn - .03f, 18.4f), new Vector3(13f, .08f, 2.2f));
            Slab(world, "Bed east", "brown_mud_leaves_01", new Vector3(3.2f, Lawn - .03f, 18.4f), new Vector3(3.6f, .08f, 2.2f));
        }

        static GameObject Slab(Transform parent, string name, string surface, Vector3 centre, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localScale = size;
            var mf = go.GetComponent<MeshFilter>();
            mf.sharedMesh = WorldUvBox(size, TileMetres.TryGetValue(surface, out var m) ? m : 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = Surface(surface);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static readonly Dictionary<string, Mesh> boxes = new();

        /// <summary>A unit cube whose UVs repeat once per <paramref name="tile"/> metres at the given scale.</summary>
        static Mesh WorldUvBox(Vector3 size, float tile)
        {
            string key = $"box_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}_{tile:0.##}";
            if (boxes.TryGetValue(key, out var cached)) return cached;
            var src = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var mesh = Object.Instantiate(src);
            var v = mesh.vertices;
            var n = mesh.normals;
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var p = Vector3.Scale(v[i], size);
                var a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
                uv[i] = a.y > .5f ? new Vector2(p.x, p.z) : a.x > .5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
                uv[i] /= tile;
            }
            mesh.uv = uv;
            mesh.name = key;
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, $"{Generated}/{key}.asset");
            boxes[key] = mesh;
            return mesh;
        }

        static void House(Transform world)
        {
            var house = new GameObject("House").transform;
            house.SetParent(world, false);
            const float front = 19.6f, depth = 12f, width = 24f, wall = 3.1f;
            float floor = Lawn + .25f;
            Slab(house, "Slab", "brushed_concrete", new Vector3(0, Lawn + .12f, front + depth / 2), new Vector3(width + .4f, .25f, depth + .4f));
            Slab(house, "Walls", "plastered_wall_02", new Vector3(0, floor + wall / 2, front + depth / 2), new Vector3(width, wall, depth));

            var trim = Plain("Trim", new Color(.93f, .92f, .88f), .35f);
            var glass = Plain("Glass", new Color(.05f, .07f, .08f), .96f);
            var door = Plain("Door", new Color(.20f, .27f, .30f), .45f);
            var garage = Plain("GarageDoor", new Color(.90f, .89f, .85f), .30f);

            // Windows: dark reflective glass, white frames and sills, slightly proud of the wall.
            foreach (float x in new[] { -9.5f, -5.5f, 3f })
            {
                Box(house, "Window", glass, new Vector3(x, floor + 1.55f, front - .02f), new Vector3(1.6f, 1.4f, .04f));
                Box(house, "Frame top", trim, new Vector3(x, floor + 2.3f, front - .05f), new Vector3(1.9f, .14f, .1f));
                Box(house, "Sill", trim, new Vector3(x, floor + .8f, front - .07f), new Vector3(1.95f, .1f, .16f));
                Box(house, "Frame L", trim, new Vector3(x - .87f, floor + 1.55f, front - .05f), new Vector3(.12f, 1.5f, .1f));
                Box(house, "Frame R", trim, new Vector3(x + .87f, floor + 1.55f, front - .05f), new Vector3(.12f, 1.5f, .1f));
            }
            Box(house, "Front door", door, new Vector3(-2f, floor + 1.05f, front - .03f), new Vector3(1f, 2.1f, .06f));
            Box(house, "Door frame", trim, new Vector3(-2f, floor + 2.18f, front - .06f), new Vector3(1.3f, .14f, .1f));
            Box(house, "Garage door", garage, new Vector3(9f, floor + 1.1f, front - .03f), new Vector3(5f, 2.2f, .06f));
            Box(house, "Garage header", trim, new Vector3(9f, floor + 2.3f, front - .06f), new Vector3(5.4f, .18f, .1f));
            Box(house, "Fascia", trim, new Vector3(0, floor + wall + .05f, front - .55f), new Vector3(width + 1.2f, .22f, .06f));

            var roof = new GameObject("Roof");
            roof.transform.SetParent(house, false);
            roof.AddComponent<MeshFilter>().sharedMesh = GableRoof(width + 1.2f, depth + 1.1f, 2.1f, TileMetres["clay_roof_tiles_02"]);
            roof.AddComponent<MeshRenderer>().sharedMaterial = Surface("clay_roof_tiles_02");
            roof.transform.localPosition = new Vector3(0, floor + wall, front + depth / 2);
            GameObjectUtility.SetStaticEditorFlags(roof, StaticEditorFlags.BatchingStatic);
        }

        static void Box(Transform parent, string name, Material mat, Vector3 centre, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Ridge along X. Two sloped planes and two gable ends, UVs in metres.</summary>
        static Mesh GableRoof(float width, float depth, float rise, float tile)
        {
            float hx = width / 2, hz = depth / 2;
            float slope = Mathf.Sqrt(hz * hz + rise * rise);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count;
                v.AddRange(new[] { a, b, c, d });
                uv.AddRange(new[] { ua / tile, ub / tile, uc / tile, ud / tile });
                tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            // Front slope (faces -Z) and back slope (faces +Z).
            Quad(new Vector3(-hx, 0, -hz), new Vector3(-hx, rise, 0), new Vector3(hx, rise, 0), new Vector3(hx, 0, -hz),
                new Vector2(0, 0), new Vector2(0, slope), new Vector2(width, slope), new Vector2(width, 0));
            Quad(new Vector3(hx, 0, hz), new Vector3(hx, rise, 0), new Vector3(-hx, rise, 0), new Vector3(-hx, 0, hz),
                new Vector2(0, 0), new Vector2(0, slope), new Vector2(width, slope), new Vector2(width, 0));
            // Gable ends as degenerate quads (triangles).
            Quad(new Vector3(-hx, 0, hz), new Vector3(-hx, rise, 0), new Vector3(-hx, rise, 0), new Vector3(-hx, 0, -hz),
                new Vector2(0, 0), new Vector2(hz, rise), new Vector2(hz, rise), new Vector2(depth, 0));
            Quad(new Vector3(hx, 0, -hz), new Vector3(hx, rise, 0), new Vector3(hx, rise, 0), new Vector3(hx, 0, hz),
                new Vector2(0, 0), new Vector2(hz, rise), new Vector2(hz, rise), new Vector2(depth, 0));
            var mesh = new Mesh { name = "GableRoof" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Generated + "/GableRoof.asset");
            return mesh;
        }

        // ---------- photoscanned props ----------

        static void Props(Transform world)
        {
            var props = new GameObject("Props").transform;
            props.SetParent(world, false);
            var rng = new System.Random(198);
            float y = Lawn;

            // Foundation planting: fern, shrub and a young money tree, varied turn and size, tight like a real bed.
            string[] shrubs = { "fern_02", "shrub_04", "pachira_aquatica_01" };
            for (float x = -12.2f; x <= -0.9f; x += 1.35f)
                Prop(props, shrubs[rng.Next(shrubs.Length)], new Vector3(x, y, 18.9f + (float)rng.NextDouble() * .4f), rng, .85f, 1.15f);
            for (float x = 1.8f; x <= 4.8f; x += 1.4f)
                Prop(props, shrubs[rng.Next(shrubs.Length)], new Vector3(x, y, 18.9f), rng, .85f, 1.1f);
            for (int i = 0; i < 10; i++)
                Prop(props, "shrub_sorrel_01", new Vector3(-12.5f + i * 1.3f, y, 17.6f + (float)rng.NextDouble() * .3f), rng, .8f, 1.2f);
            for (int i = 0; i < 7; i++)
                Prop(props, "rock_07", new Vector3(-12.8f + i * 1.9f, y - .05f, 17.3f), rng, .18f, .26f);
            for (int i = 0; i < 6; i++)
                Prop(props, "weed_plant_02", new Vector3(-20f + i * 6.5f + (float)rng.NextDouble(), y, 1.25f), rng, .7f, 1.1f);

            // Porch and walls.
            Prop(props, "potted_plant_02", new Vector3(-3.1f, y + .25f, 19.1f), rng, 1f, 1f);
            Prop(props, "planter_pot_clay", new Vector3(-0.9f, y + .25f, 19.2f), rng, 1.4f, 1.4f);
            Prop(props, "outdoor_table_chair_set_01", new Vector3(-6f, y, 15.2f), rng, 1f, 1f, 200f);
            Prop(props, "security_light", new Vector3(11.9f, Lawn + .25f + 2.55f, 19.52f), rng, 1f, 1f, 180f);
            Prop(props, "garden_hose_wall_mounted_01", new Vector3(12.05f, Lawn + .25f + .7f, 22f), rng, 1f, 1f, 90f);
            Prop(props, "exterior_aircon_unit", new Vector3(12.7f, y, 24.5f), rng, 1f, 1f, 90f);
            Prop(props, "propane_tank", new Vector3(12.6f, y, 27.2f), rng, 1f, 1f);
            Prop(props, "metal_trash_can", new Vector3(12.6f, y, 20.4f), rng, 1f, 1f);

            // Driveway and street edge.
            Prop(props, "covered_car", new Vector3(9f, Lawn - .03f, 9f), rng, 1f, 1f, 2f);
            Prop(props, "fire_hydrant", new Vector3(-6.5f, y, 1.6f), rng, 1f, 1f);
            Prop(props, "utility_box_01", new Vector3(4.2f, y, 1.6f), rng, 1f, 1f, 180f);
            Prop(props, "water_manhole_cover", new Vector3(1.5f, .005f, -5f), rng, 1f, 1f);
            Prop(props, "tree_stump_01", new Vector3(-21f, y, 11f), rng, 1f, 1f);
        }

        static void Prop(Transform parent, string id, Vector3 at, System.Random rng, float minScale, float maxScale, float? yaw = null)
        {
            string path = $"{Imported}/Models/{id}/{id}.gltf";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Debug.LogWarning("SPACE_DRAGON_REAL_SLICE missing model " + path); return; }
            var go = PrefabUtility.InstantiatePrefab(src) as GameObject ?? Object.Instantiate(src);
            go.name = id;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw ?? (float)rng.NextDouble() * 360f, 0);
            go.transform.localScale = Vector3.one * Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());

            // One LOD that culls small props at distance: the integrated GPU skips what it can't resolve.
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.012f, renderers) });
                lod.RecalculateBounds();
            }
            foreach (var t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>
        /// Any rigged person dropped in Imported/People (for example Renderpeople's free Unity sample,
        /// which may not be committed) stands on the front walk facing the street, so the bench
        /// photographs a scanned person under the same light as the scanned props.
        /// </summary>
        static void People(Transform world)
        {
            string folder = Imported + "/People";
            if (!AssetDatabase.IsValidFolder(folder)) return;
            var seen = new HashSet<string>();
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string dir = Path.GetDirectoryName(path);
                if (!seen.Add(dir)) continue; // one person per folder: prefer whichever asset comes first
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (src == null || src.GetComponentInChildren<Renderer>() == null) continue;
                var go = PrefabUtility.InstantiatePrefab(src) as GameObject ?? Object.Instantiate(src);
                go.transform.SetParent(world, false);
                go.transform.localPosition = new Vector3(-2.6f + n * 1.4f, Lawn, 13.2f - n * .6f);
                go.transform.localRotation = Quaternion.Euler(0, 195f - n * 20f, 0);
                foreach (var animator in go.GetComponentsInChildren<Animator>()) animator.enabled = false;
                go.AddComponent<RealSliceFaceTest>();
                Debug.Log($"SPACE_DRAGON_REAL_SLICE person {path}");
                if (++n == 3) break;
            }
        }

        static readonly Vector3 GroupCentre = new(-2f, Lawn, 12f);

        /// <summary>
        /// SD_SLICE_CLOSEUP=1: the hardest case for people. Six copies of the first person in
        /// Imported/People (five family members plus the player), full detail, in a half circle
        /// 2 to 3 m from a camera that circles slowly in front of them. Distance switching can't help
        /// here, because everyone is close.
        /// </summary>
        static void CloseUpGroup(Transform world)
        {
            string folder = Imported + "/People";
            string only = Environment.GetEnvironmentVariable("SD_SLICE_PERSON"); // a folder name under People, optional
            if (!string.IsNullOrEmpty(only)) folder += "/" + only;
            GameObject src = null;
            if (AssetDatabase.IsValidFolder(folder))
                foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
                {
                    var candidate = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (candidate != null && candidate.GetComponentInChildren<SkinnedMeshRenderer>() != null) { src = candidate; break; }
                }
            if (src == null) throw new FileNotFoundException("SD_SLICE_CLOSEUP needs a rigged person in " + folder);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(-70f, 70f, i / 5f) * Mathf.Deg2Rad;
                var go = PrefabUtility.InstantiatePrefab(src) as GameObject ?? Object.Instantiate(src);
                go.name = "Close person " + (i + 1);
                go.transform.SetParent(world, false);
                go.transform.localPosition = GroupCentre + new Vector3(Mathf.Sin(a) * 1.6f, 0, Mathf.Cos(a) * 1.6f);
                go.transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)));
                foreach (var animator in go.GetComponentsInChildren<Animator>()) animator.enabled = false;
                go.AddComponent<RealSliceFaceTest>();
            }
            Debug.Log("SPACE_DRAGON_REAL_SLICE close-up group of 6 from " + AssetDatabase.GetAssetPath(src));
        }

        // ---------- camera and bench ----------

        static Camera MainCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = 55f;
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            go.transform.position = new Vector3(-8f, Lawn + 1.7f, -2.5f);
            go.transform.LookAt(new Vector3(0, 2f, 22f));
            return cam;
        }

        static void Bench(Camera cam, RenderPipelineAsset pipeline, bool closeUp)
        {
            var go = new GameObject("Asset Bench");
            var bench = go.AddComponent<RealSliceBench>();
            bench.pipeline = pipeline;
            var points = closeUp ? new[]
            {
                GroupCentre + new Vector3(-2.2f, 1.6f, -1.6f), GroupCentre + new Vector3(0, 1.5f, -2.2f), GroupCentre + new Vector3(2.2f, 1.6f, -1.6f),
            } : new[]
            {
                new Vector3(-22f, Lawn + 1.7f, -2.8f), new Vector3(-8f, Lawn + 1.7f, -2.6f), new Vector3(2f, Lawn + 1.7f, .4f),
                new Vector3(6.2f, Lawn + 1.7f, 6f), new Vector3(5.6f, Lawn + 1.7f, 14.5f), new Vector3(-6.5f, Lawn + 1.7f, 9f),
            };
            var path = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject("Path " + i).transform;
                p.SetParent(go.transform, false);
                p.position = points[i];
                path[i] = p;
            }
            var look = new GameObject("Look at").transform;
            look.SetParent(go.transform, false);
            look.position = closeUp ? GroupCentre + new Vector3(0, 1.3f, .8f) : new Vector3(-1f, 1.6f, 20f);
            bench.path = path;
            bench.lookAt = look;
        }
    }
}
