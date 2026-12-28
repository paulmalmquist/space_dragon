using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceDragon.TownDrive.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Editor
{
    /// <summary>SD-172. Gives the traffic templates and the parked cars the Tripo street cars from assets/game/cars/tripo-v1
    /// (Paul, December 28: "Houses and cars in tripio"). Off unless cars-unity.json says enabled, or SD_TOWN_CARS=1 for one
    /// Editor run; SD_TOWN_CARS=0 refuses it. The player's minivan, the cockpit, the route, obstacles, saves and the night
    /// shift's body swaps stay as they are. The old body stays under each car, switched off, so -oldCars can bring it back.
    /// If anything is missing or wrong it changes nothing, logs why, and the build goes on with today's cars.</summary>
    internal static class TownDriveTripoCars
    {
        const string Game = "../../assets/game/cars/tripo-v1";
        const string Stage = TownDriveProject.Generated + "/TripoCars";
        const string ReceiptPath = "Builds/town-drive-cars-receipt.json";

        [Serializable] sealed class Switch
        {
            public bool enabled = false;
            public KindCars traffic = new KindCars(), parked = new KindCars();
            public Lod lod = new Lod();
            public string[] off = Array.Empty<string>();
        }
        [Serializable] sealed class KindCars { public string[] sedan = Array.Empty<string>(), suv = Array.Empty<string>(), van = Array.Empty<string>(); }
        [Serializable] sealed class Lod { public float near = .06f, far = .008f; }
        [Serializable] sealed class Facts { public FactCar[] cars = null; }
        [Serializable] sealed class FactCar { public string name = null, nearMesh = null; public int lod0 = 0, lod1 = 0; public float width = 0, length = 0, height = 0; }

        [Serializable] public sealed class BodyDetail
        {
            public string car, nearMesh, meshSha256, shader;
            public int nearTriangles, farTriangles;
        }

        [Serializable] public sealed class Evidence
        {
            public string result = "Off", reason = "", gltfSha256 = "", switchSha256 = "";
            public BodyDetail[] details = Array.Empty<BodyDetail>();
            public int templates, parked;
            public string[] parkedCars = Array.Empty<string>();
        }

        sealed class Car { public string name; public Mesh lod0, lod1; public Material[] materials0, materials1; }

        /// <summary>Call after the parked cars are placed. traffic is the three templates, kinds the parked cars' kinds in order.</summary>
        public static string Apply(GameObject world, GameObject[] traffic, Transform parkedRoot, string[] parkedIds, string[] kinds)
        {
            var evidence = new Evidence();
            GameObject kitObject = null;
            var made = new List<TownDriveCarKit.Entry>();
            try
            {
                string flag = Environment.GetEnvironmentVariable("SD_TOWN_CARS");
                string switchPath = Game + "/cars-unity.json";
                if (flag == "0") { evidence.reason = "SD_TOWN_CARS=0"; return Done(evidence); }
                if (!File.Exists(switchPath)) { evidence.reason = "No " + switchPath; return Done(evidence); }
                var sw = JsonUtility.FromJson<Switch>(File.ReadAllText(switchPath));
                evidence.switchSha256 = TownDriveProject.HashFile(switchPath);
                if (!sw.enabled && flag != "1") { evidence.reason = "cars-unity.json has enabled false"; return Done(evidence); }
                var facts = JsonUtility.FromJson<Facts>(File.ReadAllText(Game + "/cars.json"));
                if (facts?.cars == null || facts.cars.Length == 0) throw new InvalidDataException("cars.json lists no cars.");
                if (parkedRoot.childCount != kinds.Length || parkedIds.Length != kinds.Length) throw new InvalidDataException("Parked cars and their kinds differ in number.");

                string models = Stage + "/Models";
                Directory.CreateDirectory(models + "/textures");
                Copy(Game + "/cars.gltf", models + "/cars.gltf");
                Copy(Game + "/cars.bin", models + "/cars.bin");
                bool tryAll = Environment.GetEnvironmentVariable("SD_TOWN_CARS_TRY") == "all";
                var details = facts.cars.Where(f => !string.IsNullOrEmpty(f.nearMesh) && (tryAll || !sw.off.Contains(f.name))).ToArray();
                foreach (var detail in details)
                {
                    string name = detail.nearMesh;
                    if (name.Any(c => !char.IsLetterOrDigit(c) && c != '-')) throw new InvalidDataException("Unexpected traffic mesh name.");
                    Copy(Game + "/" + name + ".bin", models + "/" + name + ".bin");
                    Copy(Game + "/" + name + ".gltf", models + "/" + name + ".gltf");
                }
                foreach (string file in Directory.GetFiles(Game + "/textures")) Copy(file, models + "/textures/" + Path.GetFileName(file));
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                string gltf = models + "/cars.gltf";
                TownDriveProject.ConfigureStreetKitTextures(models);
                TownDriveProject.ConfigureGltfImport(gltf, false);
                evidence.gltfSha256 = TownDriveProject.HashFile(gltf);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(gltf) ?? throw new InvalidDataException("glTFast made no prefab for " + gltf);
                var cars = facts.cars.ToDictionary(f => f.name, f => Load(prefab, f));
                evidence.details = details.Select(f => FinishBody(cars[f.name], models, f.nearMesh)).ToArray();
                // A car the screenshot judge switched off stays out, unless SD_TOWN_CARS_TRY=all asks for every one.
                if (!tryAll)
                    foreach (var list in new[] { sw.traffic, sw.parked })
                    {
                        list.sedan = list.sedan.Except(sw.off).ToArray();
                        list.suv = list.suv.Except(sw.off).ToArray();
                        list.van = list.van.Except(sw.off).ToArray();
                    }

                // Check every name the switch uses before changing anything.
                foreach (var list in new[] { sw.traffic, sw.parked })
                    foreach (var name in list.sedan.Concat(list.suv).Concat(list.van))
                        if (!cars.ContainsKey(name)) throw new InvalidDataException("cars-unity.json names " + name + ", which cars.json lacks.");
                foreach (var template in traffic)
                    if (!template) throw new InvalidDataException("A traffic template is missing.");

                kitObject = new GameObject("TownDrive.CarKit");
                kitObject.transform.SetParent(world.transform, false);
                var kit = kitObject.AddComponent<TownDriveCarKit>();
                foreach (var template in traffic)
                {
                    // A kind with no car listed keeps today's body.
                    string name = Pick(sw.traffic, Kind(template.name), 0);
                    if (name == null) continue;
                    made.Add(Swap(template, cars[name], sw.lod));
                    evidence.templates++;
                }
                var parkedCars = new List<string>();
                for (int i = 0; i < kinds.Length; i++)
                {
                    string name = Pick(sw.parked, kinds[i], DriveHouses.Mix(StableSeed(parkedIds[i]), 7));
                    if (name == null) { parkedCars.Add(""); continue; }
                    made.Add(Swap(parkedRoot.GetChild(i).gameObject, cars[name], sw.lod));
                    parkedCars.Add(name);
                    evidence.parked++;
                }
                kit.entries = made.ToArray();
                evidence.parkedCars = parkedCars.ToArray();
                EditorUtility.SetDirty(kit);
                evidence.result = "Succeeded";
                Debug.Log($"Town Drive cars | {evidence.templates} traffic templates and {evidence.parked} parked cars have Tripo bodies");
            }
            catch (Exception error)
            {
                // Put back whatever was swapped, so today's cars stand alone.
                foreach (var e in made)
                {
                    if (e.oldBody) e.oldBody.SetActive(true);
                    if (e.oldGroup) e.oldGroup.enabled = true;
                    if (e.newBody) Object.DestroyImmediate(e.newBody);
                }
                if (kitObject) Object.DestroyImmediate(kitObject);
                Debug.LogWarning("Town Drive cars | today's cars stay. " + error.Message);
                evidence.result = "Kept today's cars";
                evidence.reason = error.Message;
            }
            return Done(evidence);
        }

        static long StableSeed(string id)
        {
            unchecked
            {
                long h = 1469598103934665603;
                foreach (char c in id ?? "") h = (h ^ c) * 1099511628211;
                return h & 0x7FFFFFFF;
            }
        }

        static string Kind(string name)
        {
            foreach (var k in new[] { "sedan", "suv", "van" }) if (name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return k;
            return "";
        }

        static string Pick(KindCars cars, string kind, uint roll)
        {
            var list = kind == "sedan" ? cars.sedan : kind == "suv" ? cars.suv : kind == "van" ? cars.van : null;
            return list == null || list.Length == 0 ? null : list[(int)(roll % (uint)list.Length)];
        }

        static TownDriveCarKit.Entry Swap(GameObject root, Car car, Lod lod)
        {
            if (root.transform.childCount == 0) throw new InvalidDataException(root.name + " has no body to swap.");
            var entry = new TownDriveCarKit.Entry { car = car.name, oldBody = root.transform.GetChild(0).gameObject, oldGroup = root.GetComponent<LODGroup>() };
            var body = new GameObject("TownDrive.TripoCar." + car.name) { layer = root.layer };
            body.transform.SetParent(root.transform, false);
            var near = Level(body, "LOD0", car.lod0, car.materials0);
            var far = Level(body, "LOD1", car.lod1, car.materials1);
            var group = body.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(lod.near, new Renderer[] { near }), new LOD(lod.far, new Renderer[] { far }) });
            group.RecalculateBounds();
            // The old body goes dark as a whole, so the drive's brake-lamp toggles on its renderers can't show it.
            entry.oldBody.SetActive(false);
            if (entry.oldGroup) entry.oldGroup.enabled = false;
            entry.newBody = body;
            return entry;
        }

        static Renderer Level(GameObject body, string name, Mesh mesh, Material[] materials)
        {
            var level = new GameObject(name) { layer = body.layer };
            level.transform.SetParent(body.transform, false);
            level.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = level.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return renderer;
        }

        static Car Load(GameObject prefab, FactCar fact)
        {
            var car = new Car { name = fact.name };
            for (int level = 0; level < 2; level++)
            {
                var node = Find(prefab.transform, "car." + fact.name + ".LOD" + level) ?? throw new InvalidDataException("The model has no car." + fact.name + ".LOD" + level);
                var renderer = node.GetComponentInChildren<MeshRenderer>(true) ?? throw new InvalidDataException("No mesh under " + node.name);
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var materials = renderer.sharedMaterials.Select(m => TownDriveProject.StreetScanFinish(m, true)).ToArray();
                if (level == 0) { car.lod0 = mesh; car.materials0 = materials; }
                else { car.lod1 = mesh; car.materials1 = materials; }
            }
            // The game drives toward +Z. The nose is the narrower, lower end of a car's bounds only loosely, so check
            // the model's own length runs along Z, which cars.json was written to.
            var b = car.lod0.bounds;
            if (b.size.z < b.size.x * 1.6f) throw new InvalidDataException("car." + fact.name + " doesn't run along Z: " + b.size);
            return car;
        }

        // The Blender refinement keeps the same metres, pivot and UV atlas. Share
        // one material and one near mesh across traffic and all parked copies.
        static BodyDetail FinishBody(Car car, string models, string nearMesh)
        {
            string gltf = models + "/" + nearMesh + ".gltf";
            TownDriveProject.ConfigureGltfImport(gltf, false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(gltf);
            var mesh = prefab.GetComponentsInChildren<MeshFilter>(true).Single().sharedMesh;
            if (mesh.subMeshCount != 1 || car.materials0.Length != 1 || car.materials1.Length != 1 ||
                Vector3.Distance(mesh.bounds.size, car.lod0.bounds.size) > .005f ||
                Vector3.Distance(mesh.bounds.center, car.lod0.bounds.center) > .005f)
                throw new InvalidDataException(nearMesh + " no longer matches the Tripo body or its paint atlas.");

            // The original scan uses many mirrored UV islands. Light its continuous
            // vertex normals directly, without a tangent-space normal map at the seams.
            var scan = car.materials0[0];
            var paint = scan.GetTexture("baseColorTexture");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!paint || !shader) throw new InvalidDataException(nearMesh + " requires its paint atlas and URP Lit.");
            string path = Stage + "/" + nearMesh + ".mat";
            var finish = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!finish)
            {
                finish = new Material(shader);
                AssetDatabase.CreateAsset(finish, path);
            }
            finish.shader = shader;
            finish.enableInstancing = true;
            finish.SetTexture("_BaseMap", paint);
            finish.SetColor("_BaseColor", scan.GetColor("baseColorFactor"));
            finish.SetFloat("_Metallic", 0f);
            finish.SetFloat("_Smoothness", .26f);
            EditorUtility.SetDirty(finish);

            car.lod0 = mesh;
            car.materials0 = car.materials1 = new[] { finish };
            return new BodyDetail
            {
                car = car.name, nearMesh = nearMesh, shader = shader.name,
                meshSha256 = TownDriveProject.HashFile(models + "/" + nearMesh + ".bin"),
                nearTriangles = (int)mesh.GetIndexCount(0) / 3,
                farTriangles = (int)car.lod1.GetIndexCount(0) / 3
            };
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root) { var hit = Find(child, name); if (hit) return hit; }
            return null;
        }

        static void Copy(string from, string to)
        {
            if (!File.Exists(from)) throw new FileNotFoundException("Missing car file.", from);
            if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(from).Length && TownDriveProject.HashFile(to) == TownDriveProject.HashFile(from)) return;
            File.Copy(from, to, true);
        }

        static string Done(Evidence evidence)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReceiptPath));
                File.WriteAllText(ReceiptPath, JsonUtility.ToJson(evidence, true));
            }
            catch (Exception error) { Debug.LogWarning("Town Drive cars | no receipt. " + error.Message); }
            return evidence.result;
        }
    }
}
