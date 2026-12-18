using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceDragon.Traversal;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.Playground.Editor
{
    public static partial class LukePlaygroundProject
    {
        public const string RelayScenePath = Generated + "/RelayRun.unity";

        sealed class RelayPalette
        {
            public readonly Material limestone = Textured("Relay-limestone", "plaster", new Color(0.91f, 0.79f, 0.61f), 0.7f, 0.7f);
            public readonly Material ceramic = Lit("Relay-ceramic", new Color(0.84f, 0.89f, 0.87f), 0.61f);
            public readonly Material glass = Lit("Relay-solar-glass", new Color(0.12f, 0.28f, 0.32f), 0.82f, 0.46f);
            public readonly Material shadow = Lit("Relay-deep-metal", new Color(0.075f, 0.12f, 0.16f), 0.55f, 0.55f);
            public readonly Material brass = Lit("Relay-bronze", new Color(0.56f, 0.34f, 0.17f), 0.54f, 0.65f);
            public readonly Material orange = Glow("Relay-signal-orange", new Color(1f, 0.28f, 0.05f), 1.64f);
            public readonly Material cyan = Glow("Relay-signal-cyan", new Color(0.14f, 0.75f, 0.89f), 1.24f);
        }

        [MenuItem("Space Dragon/Relay Run/Generate scene")]
        public static void SetupRelay()
        {
            GenerateRelay();
        }

        static bool GenerateRelay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode before generating Relay Run.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            Folder(Generated); Folder(MaterialFolder);
            var notes = new List<string>();
            var pipeline = PreparePipeline();
            using var scope = new PipelineScope(pipeline, notes);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureHeroTextures();
            var prefab = ImportHero(notes);
            var clips = AssetDatabase.LoadAllAssetsAtPath(HeroPath).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = RelayRunData.Create();
            var palette = new Palette();
            var materials = new RelayPalette();
            var district = new GameObject("Relay district").AddComponent<RelayRunDistrict>();
            var street = district.transform;
            BuildRelayCity(street, world, palette, materials);
            BatchRelayFrontages(street);
            var bridges = world.solids.Where(s => s.kind == "deck").ToArray();
            var trains = bridges.Select(bridge => BuildRelayViaduct(bridge, street, materials)).ToArray();
            var receiver = world.sparks.Single(s => s.id == RelayRunData.Receiver);
            var pulse = BuildRelayAntenna(receiver, street, materials);
            var gates = RelayRunData.Gates.Select((gate, index) =>
            {
                var ring = Ring("Flight gate " + (index + 1), 2.8f, 0.13f, materials.cyan, street);
                ring.transform.position = new Vector3(F(gate.x), F(gate.y), F(gate.z));
                ring.SetActive(false);
                return ring;
            }).ToArray();
            var dragon = BuildRelayDragon(street, materials);
            district.Configure(trains, pulse, dragon, gates);
            var evidence = new SetupEvidence
            {
                unityVersion = Application.unityVersion, scene = RelayScenePath, world = world.id,
                createdUtc = DateTime.UtcNow.ToString("O"), heroAsset = HeroPath, anchors = world.anchors.Length,
                sparks = world.sparks.Length - 1, solids = world.solids.Length
            };
            evidence.skyAssetUsed = BuildRelayDaylight();
            var hero = BuildHero(prefab, clips, evidence, notes);
            FitRelaySuit(hero, materials);
            var camera = BuildCamera();
            var fill = camera.GetComponentInChildren<Light>();
            if (fill != null) fill.enabled = false;
            BuildGameplay(world, hero, camera, pipeline, palette, district);
            evidence.notes = notes.ToArray();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, RelayScenePath)) throw new IOException("Could not save " + RelayScenePath);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Builds");
            File.WriteAllText("Builds/relay-setup-receipt.json", JsonUtility.ToJson(evidence, true));
            Debug.Log("SPACE_DRAGON_RELAY_SETUP_OK " + RelayScenePath);
            return true;
        }

        // Keep the licensed locomotion rig and its baked clips. Fit an original masked relay suit to
        // the rest pose. Pieces follow the named joint and keep their world-space fit after parenting.
        static void FitRelaySuit(PersonAvatar hero, RelayPalette m)
        {
            var navy = Lit("Relay-suit-navy", new Color(0.055f, 0.12f, 0.25f), 0.36f, 0.25f);
            var cobalt = Lit("Relay-suit-cobalt", new Color(0.075f, 0.28f, 0.57f), 0.61f, 0.43f);
            var vermilion = Lit("Relay-suit-vermilion", new Color(0.81f, 0.12f, 0.10f), 0.54f, 0.35f);
            var nodes = hero.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name) => nodes.First(node => node.name == "Bip01 " + name);
            var skins = hero.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var bounds = skins[0].bounds;
            foreach (var skin in skins)
            {
                bounds.Encapsulate(skin.bounds);
                skin.sharedMaterials = Enumerable.Repeat(navy, skin.sharedMaterials.Length).ToArray();
            }
            float scale = bounds.size.y / ExpectedHeroHeight;
            var head = Bone("Head");
            var spine = Bone("Spine2");
            Vector3 ellipsoidHead = new Vector3(head.position.x, bounds.max.y - 0.104f * scale, head.position.z);
            void Plate(string name, Transform bone, Vector3 center, Vector3 dimensions, Material material)
            {
                var part = Ball(name, center, dimensions * scale, material, hero.transform);
                part.transform.SetParent(bone, true);
                GameObjectUtility.SetStaticEditorFlags(part, 0);
            }
            Plate("Full cobalt helmet", head, ellipsoidHead, new Vector3(0.235f, 0.287f, 0.242f), cobalt);
            Plate("Graphite visor", head, ellipsoidHead + Vector3.forward * (0.064f * scale), new Vector3(0.226f, 0.129f, 0.152f), m.shadow);
            Plate("Optic", head, ellipsoidHead + Vector3.forward * (0.131f * scale), new Vector3(0.157f, 0.023f, 0.018f), m.cyan);
            Plate("Receiver case", spine, spine.position + new Vector3(0, 0.025f, -0.086f) * scale, new Vector3(0.235f, 0.245f, 0.118f), cobalt);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                string side = sign < 0 ? "L " : "R ";
                var arm = Bone(side + "UpperArm");
                var elbow = Bone(side + "Forearm");
                var hand = Bone(side + "Hand");
                var shin = Bone(side + "Calf");
                Plate("Pauldron", arm, Vector3.Lerp(arm.position, elbow.position, 0.15f), new Vector3(0.143f, 0.145f, 0.145f), cobalt);
                Plate("Gauntlet", hand, hand.position, new Vector3(0.10f, 0.087f, 0.10f), vermilion);
                Plate("Knee guard", shin, shin.position + Vector3.forward * (0.045f * scale), new Vector3(0.13f, 0.135f, 0.095f), cobalt);
                Plate("Dorsal lamp", spine, spine.position + new Vector3(sign * 0.064f, 0.055f, -0.143f) * scale, new Vector3(0.029f, 0.115f, 0.014f), m.cyan);
            }
        }

        static void BuildRelayCity(Transform street, TraversalWorld world, Palette p, RelayPalette m)
        {
            Block("Avenue", -15, 15, -0.32, 0, -22, 108, p.asphalt, street);
            var frond = FrondMesh();
            for (int side = -1; side <= 1; side += 2)
            {
                float curb = side * 8.2f;
                // Keep dressing outside the natural running line. Sidewalk and street share the traversal floor.
                Block("Promenade", Math.Min(curb, side * 14.1), Math.Max(curb, side * 14.1), -0.08, 0.015, -18, 102, p.concrete, street);
                Block("Kerb edge", curb - 0.07, curb + 0.07, 0.016, 0.06, -18, 102, m.limestone, street);
                for (int bay = 0; bay < 8; bay++)
                {
                    float z = -9 + bay * 16;
                    var section = new GameObject("Arcade " + side + "." + bay).transform;
                    section.SetParent(street, false);
                    float wall = side * 17.5f, height = 17 + ((bay * 7 + (side + 1) * 5) % 19);
                    Block("Shop volume", wall - 3.5f, wall + 3.5f, 0, height, z - 7.6f, z + 7.6f, m.limestone, section);
                    float inner = side * 13.96f;
                    Block("Solar glazing", inner - 0.035f, inner + 0.035f, 0.6, height - 0.8, z - 7.1f, z + 7.1f, m.glass, section);
                    for (float y = 3.6f; y < height - 0.8f; y += 4.1f)
                        Block("Shade blade", inner - 0.29f, inner + 0.29f, y, y + 0.24f, z - 7.5f, z + 7.5f, m.ceramic, section);
                    float nose = side * 12.8f;
                    Block("Canopy", nose - 1.4, nose + 1.4, 3.1, 3.4, z - 6.5f, z + 6.5f, m.shadow, section);
                    for (int k = -1; k <= 1; k++)
                    {
                        double zz = z + k * 5.2;
                        Block("Bronze mullion", inner - 0.14, inner + 0.14, 0.12, height, zz, zz + 0.18, m.brass, section);
                    }
                    if (bay % 2 == (side < 0 ? 0 : 1))
                    {
                        var palm = new PalmSpec { id = "Date palm", x = side * 10.8, z = z + 3, height = 5.4 + bay * 0.19, leanX = -side * 0.5, leanZ = 0.45 };
                        if (!PlantTownPalm(palm, side > 0, street)) Palm(palm, frond, p, street);
                        Block("Palm grate", side * 10.8 - 0.78, side * 10.8 + 0.78, 0.02, 0.05, z + 2.2, z + 3.8, m.shadow, street, false);
                    }
                }
                for (int z = -15; z < 100; z += 8)
                    Block("Lane paint", side * 3.8 - 0.06, side * 3.8 + 0.06, 0.002, 0.008, z, z + 2.1, m.limestone, street, false);
            }

            // A stepped skyline framing the broadcast spire; distant forms need only a few silhouette breaks.
            for (int i = 0; i < 17; i++)
            {
                float x = (i - 8) * 10.1f, z = 112 + i % 4 * 7, h = 20 + (i * 31) % 53;
                Block("Distant core", x - 4.1, x + 4.1, -2, h, z, z + 9, i % 3 == 0 ? m.limestone : m.glass, street, false);
                Block("Stepped crown", x - 2.5, x + 2.5, h, h + 4.3, z + 1, z + 7, m.ceramic, street, false);
            }
            foreach (float z in new[] { 10f, 34f, 62f })
                for (int stripe = -4; stripe <= 4; stripe++)
                    Block("Crosswalk", stripe * 1.55 - 0.39, stripe * 1.55 + 0.39, 0.009, 0.014, z - 1.55, z + 1.55, p.trim, street, false);

            BuildRelayBillboard(-11.85f, 30, 0.9f, street, m);
            BuildRelayBillboard(12.1f, 59, 0.7f, street, m);
            var tower = world.solids.Single(s => s.id == "tower");
            Block("Receiver house", tower.minX, tower.maxX, tower.minY, tower.maxY, tower.minZ, tower.maxZ, m.limestone, street);
            Block("Receiver facade", tower.minX + 0.15, tower.maxX - 0.15, 0.3, tower.maxY - 0.12, tower.minZ - 0.055, tower.minZ, m.shadow, street);
            for (int x = -6; x <= 6; x += 2)
                for (double y = 0.45; y < tower.maxY; y += 0.92)
                    Block("Grip", x - 0.33, x + 0.33, y, y + 0.11, tower.minZ - 0.095, tower.minZ - 0.051, m.orange, street, false);
            Block("Rooftop parapet", tower.minX, tower.maxX, tower.maxY, tower.maxY + 0.16, tower.maxZ - 0.25, tower.maxZ, m.ceramic, street);
        }

        static bool PlantTownPalm(PalmSpec palm, bool royal, Transform street)
        {
            // These Blender exports already contain near/far meshes. Keep all placements sharing
            // the imported mesh references, as in Town Drive's verified Web player.
            string species = royal ? "royal-palm" : "fan-palm";
            string path = "Assets/SpaceDragon/TownDrive/Art/v004/Models/" + species + "-v004.glb";
            if (!File.Exists(path) || new FileInfo(path).Length < 1024) return false;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) return false;
            var plant = (GameObject)PrefabUtility.InstantiatePrefab(source);
            plant.transform.SetParent(street, false);
            var parts = plant.GetComponentsInChildren<Transform>(true);
            var near = parts.FirstOrDefault(part => part.name.EndsWith(".LOD0", StringComparison.Ordinal));
            var far = parts.FirstOrDefault(part => part.name.EndsWith(".LOD1", StringComparison.Ordinal));
            if (near == null || far == null) { UnityEngine.Object.DestroyImmediate(plant); return false; }
            var nearRenderers = near.GetComponentsInChildren<Renderer>(true);
            var farRenderers = far.GetComponentsInChildren<Renderer>(true);
            if (nearRenderers.Length == 0 || farRenderers.Length == 0) { UnityEngine.Object.DestroyImmediate(plant); return false; }
            var bounds = nearRenderers[0].bounds;
            foreach (var renderer in nearRenderers) bounds.Encapsulate(renderer.bounds);
            plant.transform.localScale *= F(palm.height) / Mathf.Max(0.1f, bounds.size.y);
            plant.transform.localPosition = new Vector3(F(palm.x), 0, F(palm.z));
            plant.transform.localRotation = Quaternion.Euler(0, F(palm.z) * 23, 0);
            var lod = plant.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.16f, nearRenderers), new LOD(0.016f, farRenderers) });
            lod.RecalculateBounds();
            foreach (var renderer in nearRenderers.Concat(farRenderers)) GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, 0);
            return true;
        }

        // Keep City rendering proportional to visible materials and blocks. Transforms kept for
        // gameplay, trams, signal rings and the antenna have not been added yet.
        static void BatchRelayFrontages(Transform street)
        {
            const string meshes = Generated + "/RelayMeshes";
            Folder(meshes);
            var groups = street.GetComponentsInChildren<MeshFilter>()
                .Where(filter => filter.GetComponentInParent<LODGroup>() == null)
                .GroupBy(filter =>
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    return (material: renderer.sharedMaterial, shadows: renderer.shadowCastingMode,
                        block: Mathf.FloorToInt(renderer.bounds.center.z / 24));
                }).ToArray();
            foreach (var group in groups)
            {
                var filters = group.ToArray();
                var data = filters.Select(filter => new CombineInstance
                {
                    mesh = filter.sharedMesh,
                    transform = street.worldToLocalMatrix * filter.transform.localToWorldMatrix,
                }).ToArray();
                string name = group.Key.material.name + "-" + group.Key.block + "-" + group.Key.shadows;
                string path = meshes + "/" + name + ".asset";
                var merged = new Mesh { name = name };
                if (data.Sum(piece => piece.mesh.vertexCount) > 65535) merged.indexFormat = IndexFormat.UInt32;
                merged.CombineMeshes(data, true, true);
                var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (asset == null) { asset = merged; AssetDatabase.CreateAsset(asset, path); }
                else { EditorUtility.CopySerialized(merged, asset); UnityEngine.Object.DestroyImmediate(merged); EditorUtility.SetDirty(asset); }
                var batch = Shape(name, asset, group.Key.material, street, group.Key.shadows != ShadowCastingMode.Off);
                GameObjectUtility.SetStaticEditorFlags(batch, StaticEditorFlags.ReflectionProbeStatic);
                foreach (var filter in filters) UnityEngine.Object.DestroyImmediate(filter.gameObject);
            }
        }

        static void BuildRelayBillboard(float x, float z, float scale, Transform parent, RelayPalette m)
        {
            // Three concentric rings read as the game's signal emblem from street level.
            var sign = new GameObject("Relay banner").transform;
            sign.SetParent(parent, false);
            var panel = Primitive(PrimitiveType.Cube, "Porcelain lightbox", m.orange, sign, true);
            panel.transform.localScale = new Vector3(3.6f, 7.4f, 0.35f);
            for (int i = 0; i < 3; i++)
            {
                var line = Ring("Wave", 0.36f + i * 0.38f, 0.10f, m.ceramic, sign);
                line.transform.localPosition = new Vector3(0, 1.05f, -0.21f);
            }
            for (int i = 0; i < 4; i++)
            {
                var stripe = Primitive(PrimitiveType.Cube, "Frequency bar", m.shadow, sign, false);
                stripe.transform.localScale = new Vector3(0.18f, 0.35f + i * 0.26f, 0.035f);
                stripe.transform.localPosition = new Vector3(-0.73f + i * 0.48f, -1.3f, -0.205f);
            }
            sign.localScale = Vector3.one * scale;
            sign.localPosition = new Vector3(x, 8.1f, z);
            sign.localRotation = Quaternion.Euler(0, x < 0 ? -20 : 20, 0);
        }

        static Transform BuildRelayViaduct(Solid bridge, Transform street, RelayPalette m)
        {
            float z = (float)((bridge.minZ + bridge.maxZ) / 2), top = (float)bridge.maxY;
            Block("Rail viaduct", -38, 38, bridge.minY, bridge.maxY, bridge.minZ, bridge.maxZ, m.ceramic, street);
            for (int side = -1; side <= 1; side += 2)
            {
                float lip = z + side * 1.7f;
                Block("Guide rail", -38, 38, top, top + 0.48, lip - 0.08, lip + 0.08, m.shadow, street);
                Block("Viaduct signal", -38, 38, top - 0.75, top - 0.68, lip + side * 0.11 - 0.012, lip + side * 0.11 + 0.012, m.cyan, street, false);
                var foot = new Vector3(side * 14.3f, 0, z);
                Bar("Flying pier", foot, new Vector3(side * 10.4f, (float)bridge.minY, z), 0.42f, m.brass, street);
            }
            var tram = new GameObject("Solar tram").transform;
            tram.SetParent(street, false);
            for (int car = -1; car <= 1; car++)
            {
                float x = car * 4.7f;
                var shell = Primitive(PrimitiveType.Cube, "Carriage", m.ceramic, tram, true);
                shell.transform.localPosition = new Vector3(x, 0.83f, 0);
                shell.transform.localScale = new Vector3(4.42f, 1.55f, 2);
                var windows = Primitive(PrimitiveType.Cube, "Observation windows", m.glass, tram, true);
                windows.transform.localPosition = new Vector3(x, 0.98f, 0);
                windows.transform.localScale = new Vector3(4.05f, 0.67f, 2.04f);
            }
            tram.localPosition = new Vector3(0, top + 0.38f, z);
            foreach (var part in tram.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            return tram;
        }

        static GameObject BuildRelayAntenna(SparkSpot receiver, Transform street, RelayPalette m)
        {
            var pad = new Vector3(F(receiver.x), F(receiver.y), F(receiver.z));
            var ring = Ring("Transmitter pad", 2.25f, 0.18f, m.cyan, street).transform;
            ring.position = pad + Vector3.up * 0.045f;
            ring.rotation = Quaternion.Euler(90, 0, 0);
            var mast = pad + new Vector3(4.8f, 0, 3.7f);
            Bar("Broadcast mast", mast, mast + Vector3.up * 9.4f, 0.12f, m.brass, street);
            for (int i = 0; i < 3; i++)
                Bar("Dipole", mast + new Vector3(-1.2f + i * 0.24f, 7.7f + i * 0.6f, 0), mast + new Vector3(1.2f - i * 0.24f, 7.7f + i * 0.6f, 0), 0.08f, m.ceramic, street);
            var pulse = new GameObject("SOS uplink");
            pulse.transform.SetParent(street, false);
            for (int i = 0; i < 3; i++)
            {
                var wave = Ring("Broadcast wave", 1.4f + i * 0.8f, 0.1f, m.cyan, pulse.transform).transform;
                wave.position = mast + Vector3.up * (9.8f + i * 1.4f);
                wave.rotation = Quaternion.Euler(78, 0, 0);
            }
            pulse.SetActive(false);
            return pulse;
        }

        static Transform BuildRelayDragon(Transform parent, RelayPalette m)
        {
            var ship = new GameObject("Dragon return flight").transform;
            ship.SetParent(parent, false);
            // This authored Blender export already points down -Z, the direction of the return.
            const string path = "Assets/SpaceDragon/LaunchLab/Imported/dragon-flight-v003.glb";
            var source = File.Exists(path) && new FileInfo(path).Length > 1024 ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
            if (source != null)
            {
                var dragon = (GameObject)PrefabUtility.InstantiatePrefab(source);
                dragon.transform.SetParent(ship, false);
                var renderers = dragon.GetComponentsInChildren<Renderer>(true);
                var bounds = renderers[0].bounds;
                foreach (var part in renderers) bounds.Encapsulate(part.bounds);
                float scale = 4.4f / Mathf.Max(0.1f, bounds.size.x);
                dragon.transform.localScale *= scale;
                dragon.transform.localPosition -= bounds.center * scale;
            }
            else
            {
                var navy = Lit("Relay-dragon-indigo", new Color(0.18f, 0.12f, 0.39f), 0.59f, 0.53f);
                Ball("Plated keel", Vector3.zero, new Vector3(0.60f, 0.42f, 1.8f), navy, ship);
                Ball("Snout", new Vector3(0, 0.1f, -1.04f), new Vector3(0.39f, 0.30f, 0.75f), navy, ship);
                Bar("Tail", new Vector3(0, 0.04f, 0.67f), new Vector3(0, 0.25f, 1.8f), 0.10f, navy, ship);
                for (int side = -1; side <= 1; side += 2)
                {
                    var wing = new Mesh { name = "Swept wing" };
                    var points = new[] { new Vector3(side * 0.19f, 0.1f, -0.35f), new Vector3(side * 2.15f, 0.29f, 0.65f),
                        new Vector3(side * 1.18f, 0.08f, 0.62f), new Vector3(side * 0.88f, 0.02f, 1.0f), new Vector3(side * 0.16f, 0.04f, 0.54f) };
                    wing.vertices = points;
                    wing.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 2, 1, 0, 3, 2, 0, 4, 3, 0 };
                    // The thin wing is visible from above or below; its dorsal panels catch the sky.
                    wing.normals = Enumerable.Repeat(Vector3.up, points.Length).ToArray();
                    wing.RecalculateBounds();
                    Shape("Wing", wing, navy, ship);
                    Bar("Wing spar", points[0], points[1], 0.048f, m.brass, ship);
                    Ball("Drive", new Vector3(side * 0.42f, 0.1f, 0.55f), new Vector3(0.23f, 0.22f, 0.63f), m.shadow, ship);
                    Ball("Engine exhaust", new Vector3(side * 0.42f, 0.1f, 0.85f), new Vector3(0.17f, 0.16f, 0.09f), m.cyan, ship);
                    Bar("Fin", new Vector3(side * 0.12f, 0.14f, -1.02f), new Vector3(side * 0.23f, 0.4f, -0.72f), 0.038f, m.brass, ship);
                }
            }
            foreach (var renderer in ship.GetComponentsInChildren<Renderer>(true)) GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, 0);
            ship.gameObject.SetActive(false);
            return ship;
        }

        static bool BuildRelayDaylight()
        {
            var sun = new GameObject("Plaza sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.59f, -0.85f, 0.47f));
            sun.color = new Color(1, 0.91f, 0.77f);
            sun.intensity = 2.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.045f;
            sun.shadowNormalBias = 0.14f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.61f, 0.75f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.49f, 0.53f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.31f, 0.27f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 42;
            RenderSettings.fogEndDistance = 205;
            RenderSettings.fogColor = new Color(0.77f, 0.83f, 0.85f);
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(SkyPath);
            if (cube != null)
            {
                string path = MaterialFolder + "/Relay-daylight.mat";
                var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (sky == null) { sky = new Material(Shader.Find("Skybox/Cubemap")); AssetDatabase.CreateAsset(sky, path); }
                sky.SetTexture("_Tex", cube);
                sky.SetFloat("_Exposure", 1.08f);
                RenderSettings.skybox = sky;
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
#if SPACE_DRAGON_REFERENCE_2021
                RenderSettings.customReflection = cube;
#else
                RenderSettings.customReflectionTexture = cube;
#endif
                RenderSettings.reflectionIntensity = 0.7f;
                EditorUtility.SetDirty(sky);
            }
            string profilePath = Generated + "/RelayDaylight.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
            Graded<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = Graded<Bloom>(profile);
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.12f);
            var volume = new GameObject("Daylight grade").AddComponent<Volume>();
            volume.isGlobal = true; volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
            return cube != null;
        }

        [MenuItem("Space Dragon/Relay Run/Build Windows player")]
        public static void BuildRelayWindows() => BuildRelay(BuildTarget.StandaloneWindows64, "Builds/RelayRun/Windows/RelayRun.exe");

        [MenuItem("Space Dragon/Relay Run/Build Web player")]
        public static void BuildRelayWeb() => BuildRelay(BuildTarget.WebGL, "Builds/RelayRun/Web");

        static void BuildRelay(BuildTarget target, string output)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException("Switch the active build target to " + target + " before building.");
            if (!GenerateRelay()) return;
            string folder = target == BuildTarget.WebGL ? output : Path.GetDirectoryName(output);
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { RelayScenePath }, target = target, locationPathName = output, options = BuildOptions.StrictMode });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Relay Run " + target + ": " + report.summary.result);
            File.WriteAllText(folder + "/build-receipt.json", JsonUtility.ToJson(new BuildEvidence
            {
                unityVersion = Application.unityVersion, target = target.ToString(), output = output, scene = RelayScenePath,
                bytes = report.summary.totalSize, durationSeconds = report.summary.totalTime.TotalSeconds, result = report.summary.result.ToString()
            }, true));
        }
    }
}
