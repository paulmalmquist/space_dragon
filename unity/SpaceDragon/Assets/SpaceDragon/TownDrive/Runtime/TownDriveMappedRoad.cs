using System;
using System.Collections.Generic;
using UnityEngine;
using SpaceDragon.TownDrive.UnityRuntime;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        [SerializeField] TextAsset mappedData;
        public void ConfigureMappedRoad(TextAsset asset) => mappedData = asset;
        const float RoadSurface = .05f;
        readonly List<Object> mapAssets = new List<Object>();
        readonly Dictionary<string, Material> mapPaint = new Dictionary<string, Material>();
        Transform mapRoot;
        Texture2D gps;
        Color32[] gpsBackdrop, gpsFrame;
        Vector2 gpsOrigin;
        float gpsScale;
        int gpsPrevious = -1;

        partial void InstallStreetDetails(TownDriveData data, Transform roadRoot);

        TownDriveData SelectDriveData(TextAsset original)
        {
            string selection = Environment.GetEnvironmentVariable("SD_TOWN_MAP");
            bool mapped = selection != "v001" && (PrologueRequested || selection == "v002");
            if (mapped) sceneObstacles = Array.Empty<DriveObstacle>();
            return TownDriveJson.Load(mapped ? mappedData : original);
        }

        void InstallMap(TownDriveData data)
        {
            mapRoot = new GameObject("Town Drive · " + data.routeId).transform;
            mapRoot.SetParent(transform, true);
            bool mapped = data.schemaVersion == 2;
            bool signs = Environment.GetEnvironmentVariable("SD_TOWN_SIGNS") == "1";
            foreach (GameObject world in gameObject.scene.GetRootGameObjects())
            {
                if (world.name != "TownDrive.World") continue;
                if (signs) HideOriginalSigns(world.transform);
                if (!mapped) continue;
                // The home, driveway, walk-through interior and garden at the
                // house remain in the original metre frame. Retire v1's loop.
                foreach (Transform child in world.transform)
                {
                    string n = child.name;
                    if (n.StartsWith("TownDrive.Asset.road-chunk-", StringComparison.Ordinal) ||
                        n.StartsWith("TownDrive.Asset.junction.", StringComparison.Ordinal) ||
                        n == "TownDrive.Asset.terrain" || n == "TownDrive.RoadArt" ||
                        n == "TownDrive.ReferenceArt" || n == "TownDrive.ParkedVehicles")
                        child.gameObject.SetActive(false);
                    else if (n == "TownDrive.Vegetation" || n == "TownDrive.GardenArt" ||
                        n == "TownDrive.FoliageArt" || n == "TownDrive.ResidentialArt")
                        foreach (Transform cluster in child)
                        {
                            var renderer = cluster.GetComponentInChildren<Renderer>();
                            if (renderer && renderer.bounds.center.sqrMagnitude > 230 * 230)
                                cluster.gameObject.SetActive(false);
                        }
                }
            }
            if (mapped)
            {
                if (gardenRoot) gardenRoot.gameObject.SetActive(false);
                var scenery = JsonUtility.FromJson<MappedEnvelope>(mappedData.text).scenery;
                var route = session.Simulation.Route;
                BuildMappedPavement(route, scenery);
                BuildMappedSignals(route);
                DrawMappedDashboard(route, scenery);
            }
            if (signs) BuildMappedSigns(session.Simulation.Route);
            InstallStreetDetails(data, mapRoot);
        }

        void DisposeMappedRoad()
        {
            if (mapRoot) Destroy(mapRoot.gameObject);
            foreach (var asset in mapAssets) if (asset) Destroy(asset);
            mapAssets.Clear();
        }

        Material MapFinish(string hex)
        {
            if (mapPaint.TryGetValue(hex, out var material)) return material;
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Street · " + hex };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .24f);
            mapAssets.Add(material);
            mapPaint.Add(hex, material);
            return material;
        }

        GameObject MapShape(PrimitiveType type, Transform parent, string label, Vector3 center,
            Vector3 dimensions, Material finish)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = label;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = dimensions;
            go.GetComponent<Renderer>().sharedMaterial = finish;
            Destroy(go.GetComponent<Collider>());
            return go;
        }

        static Vector3 MapPosition(RouteSample p, float across = 0, float height = RoadSurface)
            => new Vector3((float)(p.x + across * Math.Cos(p.yaw)), height, (float)(p.z - across * Math.Sin(p.yaw)));

        Transform MapAnchor(string label, RouteSample p, float across, float height)
        {
            var node = new GameObject(label).transform;
            node.SetParent(mapRoot, false);
            node.SetPositionAndRotation(MapPosition(p, across, height), Quaternion.Euler(0, (float)p.yaw * Mathf.Rad2Deg, 0));
            return node;
        }

        [Serializable] sealed class MappedEnvelope { public MappedScenery scenery = null; }
        [Serializable] sealed class MappedScenery { public MapPath[] roads = null, buildings = null; }
        [Serializable] sealed class MapPath { public float width = 0, height = 0; public DrivePoint[] points = null; }

        // Batch by finish and 180 m tile. Unity can then cull buildings and
        // lane paint outside the local run without thousands of GameObjects.
        sealed class RoadTile
        {
            readonly List<Vector3> positions = new List<Vector3>();
            readonly List<int> indices = new List<int>();
            readonly List<Vector2> uv = new List<Vector2>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = positions.Count;
                positions.Add(a); positions.Add(b); positions.Add(c); positions.Add(d);
                float u = (d - a).magnitude / 5, v = (b - a).magnitude / 5;
                uv.Add(Vector2.zero); uv.Add(new Vector2(0,v)); uv.Add(new Vector2(u,v)); uv.Add(new Vector2(u,0));
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
                indices.Add(first); indices.Add(first + 2); indices.Add(first + 3);
            }
            public Mesh Mesh()
            {
                var mesh = new Mesh { name = "Mapped streets" };
                if (positions.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(positions); mesh.SetUVs(0, uv); mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents();
                return mesh;
            }
        }

        void BuildMappedPavement(DriveRoute route, MappedScenery scenery)
        {
            Material asphalt = MapFinish("505054"), lawn = MapFinish("748456");
            // Use the house's scanned pavement and turf wherever available.
            foreach (var source in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (source.name == "drive.pbr.asphalt") asphalt = source;
                if (source.name == "drive.pbr.grass") lawn = source;
            }
            var tiles = new Dictionary<(int, int, Material), RoadTile>();
            RoadTile Tile(Vector3 at, Material finish)
            {
                var key = (Mathf.FloorToInt(at.x / 180), Mathf.FloorToInt(at.z / 180), finish);
                if (!tiles.TryGetValue(key, out var batch)) tiles.Add(key, batch = new RoadTile());
                return batch;
            }
            var ground = Tile(Vector3.zero, lawn);
            ground.Quad(new Vector3(-4200,0,-4100), new Vector3(-4200,0,4000),
                new Vector3(4000,0,4000), new Vector3(4000,0,-4100));
            var white = MapFinish("E3E2DA");
            var yellow = MapFinish("DBAB40");
            foreach (var road in scenery.roads)
            {
                for (int i = 1; i < road.points.Length; ++i)
                {
                    Vector3 a = MapPoint(road.points[i-1], .041f), b = MapPoint(road.points[i], .041f);
                    Vector3 along = (b - a).normalized, right = Vector3.Cross(Vector3.up, along) * road.width * .5f;
                    a -= along * .4f; b += along * .4f;
                    Tile(a, asphalt).Quad(a - right, b - right, b + right, a + right);
                }
            }
            var samples = route.Data.samples;
            for (int i = 1; i < samples.Length; ++i)
            {
                var a = samples[i-1]; var b = samples[i];
                var section = route.Data.sections[a.sectionIndex];
                float half = (float)DriveRoute.RoadHalfWidth(section);
                float end = (float)DriveRoute.RoadHalfWidth(route.Data.sections[b.sectionIndex]);
                var mid = MapPosition(a);
                Tile(mid, asphalt).Quad(MapPosition(a,-half), MapPosition(b,-end), MapPosition(b,end), MapPosition(a,half));
                if (section.character == "neighborhood") continue;
                // Break paint in intersections. Retain all lanes through bends.
                bool intersection = false;
                foreach (var t in route.Data.turns)
                    if (a.s >= t.approachS - 2 && a.s < t.exitS) { intersection = true; break; }
                if (intersection) continue;
                if (!section.oneWay)
                    foreach (float offset in new[] { -.12f, .12f })
                        Stripe(Tile(mid, yellow), a, b, offset);
                for (int lane = 1; lane < section.lanes; lane++)
                {
                    float offset = (float)(section.laneWidth * lane) - (section.oneWay ? half : 0);
                    for (double s = Math.Floor(a.s / 12) * 12; s < b.s; s += 12)
                    {
                        if (s + 3 <= a.s) continue;
                        var p = route.PointAtDistance(Math.Max(s, a.s));
                        var q = route.PointAtDistance(Math.Min(s + 3, b.s));
                        Stripe(Tile(mid, white), p, q, offset);
                        if (!section.oneWay) Stripe(Tile(mid, white), p, q, -offset);
                    }
                }
            }
            var walls = new[] { MapFinish("D7C1A6"), MapFinish("DAD5C6"), MapFinish("D2BE9F") };
            var roofs = new[] { MapFinish("7F6255"), MapFinish("AA6450"), MapFinish("756B66") };
            var glass = MapFinish("4E6266");
            foreach (var building in scenery.buildings)
            {
                var footprint = building.points;
                Vector3 center = Vector3.zero;
                float area = 0;
                for (int j = 0; j < footprint.Length; j++)
                {
                    Vector3 a = MapPoint(footprint[j], 0), b = MapPoint(footprint[(j+1)%footprint.Length], 0);
                    center += a; area += a.x * b.z - a.z * b.x;
                }
                center /= footprint.Length;
                int variant = Math.Abs(Mathf.RoundToInt(center.x + 3 * center.z)) % 3;
                var wall = Tile(center, walls[variant]); var roof = Tile(center, roofs[variant]);
                var windows = Tile(center, glass);
                Vector3 rise = Vector3.up * building.height;
                Vector3 peak = center + rise + Vector3.up * (Math.Abs(area) < 900 ? 1.55f : .1f);
                for (int j = 0; j < footprint.Length; j++)
                {
                    Vector3 a = MapPoint(footprint[j],0), b = MapPoint(footprint[(j+1)%footprint.Length],0);
                    if (area > 0) (a, b) = (b, a);
                    wall.Quad(a, b, b + rise, a + rise);
                    roof.Quad(a + rise, b + rise, peak, peak);
                    var along = (b - a).normalized;
                    var outward = Vector3.Cross(along, Vector3.up) * .045f;
                    int bays = Math.Min(15, (int)((b-a).magnitude / 3.8f));
                    for (int k = 0; k < bays; k++)
                    {
                        var sill = Vector3.Lerp(a, b, (k+.5f)/bays) + Vector3.up + outward;
                        var top = sill + Vector3.up * 1.45f;
                        windows.Quad(sill - along, sill + along, top + along, top - along);
                    }
                }
            }
            foreach (var tile in tiles)
            {
                var mesh = tile.Value.Mesh();
                mapAssets.Add(mesh);
                var node = new GameObject("drive.mapped.tile");
                node.transform.SetParent(mapRoot, false);
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                node.AddComponent<MeshRenderer>().sharedMaterial = tile.Key.Item3;
            }
        }
        static Vector3 MapPoint(DrivePoint p, float y) => new Vector3((float)p.x,y,(float)p.z);
        static void Stripe(RoadTile tile, RouteSample p, RouteSample q, float offset)
            => tile.Quad(MapPosition(p,offset-.055f,.06f),MapPosition(q,offset-.055f,.06f),
                MapPosition(q,offset+.055f,.06f), MapPosition(p,offset+.055f,.06f));

        void BuildMappedSignals(DriveRoute route)
        {
            var metal = MapFinish("797A74"); var black = MapFinish("25272A");
            for (int i = 0; i < session.Traffic.Signals.Length; i++)
            {
                var signal = session.Traffic.Signals[i];
                // Maintain the approach heading even at a ninety-degree turn.
                var p = route.PointAtDistance(signal.s - 12);
                float edge = (float)DriveRoute.RoadHalfWidth(route.Data.sections[p.sectionIndex]);
                p.x += Math.Sin(p.yaw) * 12; p.z += Math.Cos(p.yaw) * 12;
                var pole = MapAnchor("drive.mapped.mast", p, 0, RoadSurface);
                MapShape(PrimitiveType.Cylinder, pole, "post", new Vector3(edge + 1,3.5f,0), new Vector3(.21f,3.5f,.21f),metal);
                MapShape(PrimitiveType.Cube, pole, "arm", new Vector3(.5f,7,0),new Vector3(2*edge+1,.15f,.15f),metal);
                var head = MapAnchor("drive.mapped.signal",p,0,RoadSurface + 6.36f);
                MapShape(PrimitiveType.Cube,head,"drive.mapped.signal-head",Vector3.zero,new Vector3(.42f,1.24f,.31f),black);
                for (int j = 0; j < 3; j++)
                {
                    string phase = j == 0 ? "red" : j == 1 ? "amber" : "green";
                    var light = new Material(black) { name = "drive.mapped." + phase };
                    light.EnableKeyword("_EMISSION");
                    ColorUtility.TryParseHtmlString(j == 0 ? "#ff3924" : j == 1 ? "#ffc444" : "#52e786",out var color);
                    signalMaterials.Add(new SignalMaterial { signalIndex=i,phase=phase,material=light,color=color.linear });
                    MapShape(PrimitiveType.Sphere,head,phase,new Vector3(0,.39f*(1-j),-.17f),new Vector3(.29f,.29f,.08f),light);
                }
            }
        }
    }
}
