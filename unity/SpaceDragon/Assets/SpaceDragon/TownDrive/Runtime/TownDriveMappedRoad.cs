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
        [SerializeField] Material[] mappedStucco;
        public void ConfigureMappedRoad(TextAsset asset, Material[] stucco)
        {
            mappedData = asset;
            mappedStucco = stucco;
        }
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
            bool mapped = PrologueRequested;
            if (mapped) sceneObstacles = Array.Empty<DriveObstacle>();
            return TownDriveJson.Load(mapped ? mappedData : original);
        }

        void InstallMap(TownDriveData data)
        {
            mapRoot = new GameObject("Town Drive Â· " + data.routeId).transform;
            mapRoot.SetParent(transform, true);
            bool mapped = data.schemaVersion == 2;
            bool facades = roadLook.Facades;
            Debug.Log($"Town Drive surfaces | mapped={mapped} ground={roadLook.Ground} facades={facades} roadLighting={roadLook.Contrast}", this);
            bool signs = Environment.GetEnvironmentVariable("SD_TOWN_SIGNS") != "0";
            foreach (GameObject world in gameObject.scene.GetRootGameObjects())
            {
                if (world.name != "TownDrive.World") continue;
                if (facades) InstallResidentialPanes(world);
                if (signs) HideOriginalSigns(world.transform);
                if (!mapped) continue;
                // The home, driveway, walk-through interior and garden at the
                // house remain in the original metre frame. Retire v1's loop.
                foreach (Transform child in world.transform)
                {
                    string n = child.name;
                    if (n == "TownDrive.Asset.home-neighborhood") TrimLegacyArterial(child);
                    if (n.StartsWith("TownDrive.Asset.road-chunk-", StringComparison.Ordinal) ||
                        n.StartsWith("TownDrive.Asset.junction.", StringComparison.Ordinal) ||
                        n == "TownDrive.Asset.terrain" || n == "TownDrive.RoadArt" ||
                        n == "TownDrive.ReferenceArt" || n == "TownDrive.ParkedVehicles")
                        child.gameObject.SetActive(false);
                    else if (n == "TownDrive.Vegetation" || n == "TownDrive.GardenArt" ||
                        n == "TownDrive.FoliageArt" || n == "TownDrive.ResidentialArt" || n == "TownDrive.Houses")
                        foreach (Transform cluster in child)
                        {
                            var renderer = cluster.GetComponentInChildren<Renderer>();
                            if (renderer && renderer.bounds.center.sqrMagnitude > 230 * 230)
                                cluster.gameObject.SetActive(false);
                        }
                }
            }
            MappedScenery scenery = null;
            if (mapped)
            {
                if (gardenRoot) gardenRoot.gameObject.SetActive(false);
                scenery = JsonUtility.FromJson<MappedEnvelope>(mappedData.text).scenery;
                var route = session.Simulation.Route;
                BuildMappedPavement(route, scenery, facades);
                BuildMappedSignals(route, scenery);
                DrawMappedDashboard(route, scenery);
            }
            if (signs) BuildMappedSigns(session.Simulation.Route);
            InstallStreetDetails(data, mapRoot);
            if (scenery != null && vergeMaterial) DrawAccessEdges(session.Simulation.Route, scenery.roads);
        }

        // At these turns the driven route bends away. Follow the continuing
        // mapped street for the gutter, leaving its full two-way width intact.
        void DrawAccessEdges(DriveRoute route, MapPath[] roads)
        {
            var fixes = Environment.GetEnvironmentVariable("SD_TOWN_FIXES");
            if (fixes != null && !Array.Exists(fixes.Split(','), key =>
                    key == "1" || key.Equals("edges", StringComparison.OrdinalIgnoreCase))) return;
            foreach (var section in route.Data.sections)
            {
                if (section.label != "Adonis Drive" && section.label != "Cairnwell Drive") continue;
                var exit = MapPosition(route.PointAtDistance(section.endS), 0, 0);
                foreach (var road in roads)
                {
                    if (road.points.Length < 2 || Mathf.Abs(road.width - (float)DriveRoute.RoadHalfWidth(section) * 2) > .05f ||
                        (MapPoint(road.points[0], 0) - exit).sqrMagnitude > 9) continue;
                    var tile = new VergeTile();
                    float half = road.width * .5f;
                    // Shared nodes also mark the short drive and T junction on
                    // Adonis. Leave an extra metre clear on each side for turning.
                    float Opening(Vector3 junction)
                    {
                        float clearance = 0;
                        foreach (var other in roads)
                        {
                            if (other == road) continue;
                            foreach (var p in other.points)
                                if ((MapPoint(p, 0) - junction).sqrMagnitude < .01f)
                                    clearance = Mathf.Max(clearance, other.width * .5f + 1);
                        }
                        return clearance;
                    }
                    float distance = 0;
                    float inset = Opening(MapPoint(road.points[0], 0));
                    for (int i = 1; i < road.points.Length; i++)
                    {
                        var a = MapPoint(road.points[i - 1], 0);
                        var b = MapPoint(road.points[i], 0);
                        float length = Vector3.Distance(a, b);
                        float start = Mathf.Max(inset, 6 - distance);
                        inset = Opening(b);
                        float stop = length - inset;
                        distance += length;
                        if (stop <= start) continue;
                        var along = (b - a) / length;
                        // Average the normals at a bend so consecutive pours
                        // share their end vertices even on a shallow curve.
                        Vector3 Normal(int j) => Vector3.Cross(Vector3.up,
                            (MapPoint(road.points[j], 0) - MapPoint(road.points[j - 1], 0)).normalized);
                        var right = Vector3.Cross(Vector3.up, along);
                        var from = i > 1 ? (Normal(i - 1) + right).normalized : right;
                        var to = i + 1 < road.points.Length ? (right + Normal(i + 1)).normalized : right;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 At(float s, float offset, float y) =>
                                a + along * s + Vector3.Lerp(from, to, s / length) * (side * (half + offset)) + Vector3.up * y;
                            // A shallow rolled lip permits driveway access. Each
                            // panel starts on the existing 41 mm pavement edge.
                            for (float s = start; s < stop; s += 4)
                            {
                                float end = Mathf.Min(stop, s + 4);
                                void Strip(float x, float y, float u, float v, int tint) =>
                                    tile.Face(At(s,x,y), At(end,x,y), At(end,u,v), At(s,u,v), tint);
                                Strip(0, .041f, .08f, .036f, 0x686659);
                                Strip(.08f, .036f, .39f, .031f, 0xA6A294);
                                Strip(.39f, .031f, .49f, .079f, 0x908C7F);
                                Strip(.49f, .079f, .65f, .076f, 0xC8C5B6);
                                Strip(.65f, .076f, .71f, 0, 0x888572);
                                if (end - s < 1) continue;
                                tile.Face(At(s,.08f,.041f), At(s+.024f,.08f,.041f),
                                    At(s+.024f,.39f,.036f), At(s,.39f,.036f), 0x69675E);
                                if (Mathf.FloorToInt((distance - length + s) / 4) % 10 != (side < 0 ? 3 : 6)) continue;
                                tile.Face(At(s+.1f,.08f,.045f), At(s+.94f,.08f,.045f),
                                    At(s+.94f,.39f,.045f), At(s+.1f,.39f,.045f), 0x353833);
                                for (int k = 0; k < 8; ++k)
                                {
                                    float t = s + .14f + .1f * k;
                                    tile.Face(At(t,.09f,.049f), At(t+.045f,.09f,.049f),
                                        At(t+.045f,.38f,.049f), At(t,.38f,.049f), 0x706F67);
                                }
                            }
                        }
                    }
                    var mesh = tile.Finish();
                    if (!mesh) continue;
                    mapAssets.Add(mesh);
                    var node = new GameObject("Access gutter " + section.label);
                    node.transform.SetParent(mapRoot, false);
                    node.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = node.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = vergeMaterial;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        void DisposeMappedRoad()
        {
            RestorePalmettoAtmosphere();
            RestoreResidentialPanes();
            RestoreStreetHaze();
            if (mapRoot) Destroy(mapRoot.gameObject);
            foreach (var asset in mapAssets) if (asset) Destroy(asset);
            mapAssets.Clear();
        }

        Material MapFinish(string hex)
        {
            if (mapPaint.TryGetValue(hex, out var material)) return material;
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Street Â· " + hex };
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
        internal sealed class RoadTile
        {
            readonly List<Vector3> positions = new List<Vector3>();
            readonly List<int> indices = new List<int>();
            readonly List<Vector2> uv = new List<Vector2>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                float u = (d - a).magnitude / 5, v = (b - a).magnitude / 5;
                Quad(a,b,c,d, Vector2.zero, new Vector2(0,v), new Vector2(u,v), new Vector2(u,0));
            }
            public void GroundQuad(bool continuous, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                float metres = MappedAsphaltMetres)
            {
                if (!continuous) { Quad(a,b,c,d); return; }
                Vector2 Project(Vector3 p) => new Vector2(p.x,p.z) / metres;
                Quad(a,b,c,d, Project(a), Project(b), Project(c), Project(d));
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
            {
                int first = positions.Count;
                positions.Add(a); positions.Add(b); positions.Add(c); positions.Add(d);
                uv.Add(uvA); uv.Add(uvB); uv.Add(uvC); uv.Add(uvD);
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

        void BuildMappedPavement(DriveRoute route, MappedScenery scenery, bool facades)
        {
            Material asphalt = MapFinish("505054"), lawn = MapFinish("748456");
            bool continuous = roadLook.Ground;
            // Use the house's scanned pavement and turf wherever available.
            if (continuous) SelectMappedGround(ref asphalt, ref lawn);
            else foreach (var source in Resources.FindObjectsOfTypeAll<Material>())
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
            ground.GroundQuad(continuous, new Vector3(-4200,0,-4100), new Vector3(-4200,0,4000),
                new Vector3(4000,0,4000), new Vector3(4000,0,-4100), MappedTurfMetres);
            var white = MapFinish(roadLook.Contrast ? "F5F5EB" : "E3E2DA");
            var yellow = MapFinish(roadLook.Contrast ? "FCCE38" : "DBAB40");
            if (roadLook.Contrast)
            {
                TownDriveAfterRain.LanePaint(white, false);
                TownDriveAfterRain.LanePaint(yellow, true);
            }
            foreach (var road in scenery.roads)
            {
                for (int i = 1; i < road.points.Length; ++i)
                {
                    Vector3 a = MapPoint(road.points[i-1], .041f), b = MapPoint(road.points[i], .041f);
                    Vector3 along = (b - a).normalized, right = Vector3.Cross(Vector3.up, along) * road.width * .5f;
                    a -= along * .4f; b += along * .4f;
                    Tile(a, asphalt).GroundQuad(continuous, a - right, b - right, b + right, a + right);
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
                Tile(mid, asphalt).GroundQuad(continuous, MapPosition(a,-half), MapPosition(b,-end), MapPosition(b,end), MapPosition(a,half));
                if (section.character == "neighborhood") continue;
                // A single straight sample can extend hundreds of metres past
                // the end of a turn. Clip paint at the actual junction limits,
                // preserving the 12 m dash cadence across sample boundaries.
                double start = a.s;
                foreach (var turn in route.Data.turns)
                {
                    double stop = turn.approachS - 2;
                    if (stop >= b.s) break;
                    if (turn.exitS <= start) continue;
                    if (stop > start) Paint(start, stop);
                    start = turn.exitS;
                    if (start >= b.s) break;
                }
                if (start < b.s) Paint(start, b.s);

                void Paint(double from, double to)
                {
                    if (!section.oneWay)
                    {
                        // The outbound and return traces split at a median nose.
                        // Stop double yellow before the traces diverge there.
                        var sections = route.Data.sections;
                        int index = a.sectionIndex;
                        double begin = index>0 && sections[index-1].oneWay ? Math.Max(from,section.startS+8) : from;
                        double finish = index+1<sections.Length && sections[index+1].oneWay ? Math.Min(to,section.endS-8) : to;
                        if (finish > begin)
                        {
                            var first = begin == a.s ? a : route.PointAtDistance(begin);
                            var last = finish == b.s ? b : route.PointAtDistance(finish);
                            var tile = Tile(mid, yellow);
                            Stripe(tile, first, last, -.12f);
                            Stripe(tile, first, last, .12f);
                        }
                    }
                    if (section.lanes < 2) return;
                    for (double s = Math.Floor(from / 12) * 12; s < to; s += 12)
                    {
                        if (s + 3 <= from) continue;
                        var p = route.PointAtDistance(Math.Max(s, from));
                        var q = route.PointAtDistance(Math.Min(s + 3, to));
                        var tile = Tile(mid, white);
                        for (int lane = 1; lane < section.lanes; lane++)
                        {
                            float offset = (float)(section.laneWidth * lane) - (section.oneWay ? half : 0);
                            Stripe(tile, p, q, offset);
                            if (!section.oneWay) Stripe(tile, p, q, -offset);
                        }
                    }
                }
            }
            var walls = new[] { MapFinish("D7C1A6"), MapFinish("DAD5C6"), MapFinish("D2BE9F") };
            var roofs = new[] { MapFinish("7F6255"), MapFinish("AA6450"), MapFinish("756B66") };
            var architecture = facades && Environment.GetEnvironmentVariable("SD_TOWN_ARCHITECTURE") != "0";
            var glass = architecture ? FrontageMaterial(roofs) : facades ? PaneFinish() : MapFinish("4E6266");
            var near = facades ? Frontages(samples) : null;
            var relief = new Dictionary<Vector2Int, RoadTile>();
            if (facades)
            {
                // Share the final URP materials selected by the roof and wall
                // pass. Its intermediate glTF materials may be stripped.
                if (mappedStucco != null && mappedStucco.Length == walls.Length)
                    for (int i = 0; i < walls.Length; i++)
                        if (mappedStucco[i]) walls[i] = mappedStucco[i];
                Debug.Log($"Town Drive mapped walls | {walls[0].name} {walls[1].name} {walls[2].name}", this);
            }
            // SD-169: buildings that fit a Florida house become one; the rest stay boxes.
            var houses = MappedHouses(scenery, route);
            int buildingIndex = -1;
            foreach (var building in scenery.buildings)
            {
                buildingIndex++;
                if (houses.Contains(buildingIndex)) continue;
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
                RoadTile trim = null;
                if (facades && near.Contains(FacadeCell(center)))
                {
                    var cell = FacadeCell(center);
                    if (!relief.TryGetValue(cell, out trim)) relief.Add(cell, trim = new RoadTile());
                }
                if (architecture)
                {
                    MappedFrontage(building, buildingIndex, center, area, route, wall, roof, windows, trim,
                        variant == 2 ? 1.5f : 2.5f);
                    continue;
                }
                Vector3 rise = Vector3.up * building.height;
                Vector3 peak = center + rise + Vector3.up * (Math.Abs(area) < 900 ? 1.55f : .1f);
                for (int j = 0; j < footprint.Length; j++)
                {
                    Vector3 a = MapPoint(footprint[j],0), b = MapPoint(footprint[(j+1)%footprint.Length],0);
                    if (area > 0) (a, b) = (b, a);
                    var along = (b - a).normalized;
                    var normal = Vector3.Cross(along, Vector3.up);
                    if (facades)
                    {
                        if (along == Vector3.zero) continue;
                        Vector2 start = new Vector2(Vector3.Dot(a,along) / 2f,0);
                        Vector2 end = new Vector2(Vector3.Dot(b,along) / 2f,0);
                        Vector2 up = Vector2.up * (building.height / 2f);
                        wall.Quad(a,b,b+rise,a+rise,start,end,end+up,start+up);
                        if (trim != null)
                            ProjectingTrim(trim,a+rise-Vector3.up*.18f,b+rise-Vector3.up*.18f,.18f,normal*.28f);
                    }
                    else wall.Quad(a, b, b + rise, a + rise);
                    roof.Quad(a + rise, b + rise, peak, peak);
                    var outward = normal * .045f;
                    int bays = Math.Min(15, (int)((b-a).magnitude / 3.8f));
                    for (int k = 0; k < bays; k++)
                    {
                        var sill = Vector3.Lerp(a, b, (k+.5f)/bays) + Vector3.up + outward;
                        var top = sill + Vector3.up * 1.45f;
                        if (!facades)
                        {
                            windows.Quad(sill - along, sill + along, top + along, top - along);
                            continue;
                        }
                        var pane = PaneRect(variant + j + k);
                        windows.Quad(sill-along, sill+along, top+along, top-along,
                            pane.min, new Vector2(pane.xMax,pane.yMin), pane.max, new Vector2(pane.xMin,pane.yMax));
                        if (trim == null) continue;
                        var lip = sill - outward - Vector3.up * .085f;
                        ProjectingTrim(trim,lip-along*1.1f,lip+along*1.1f,.13f,normal*.21f);
                        var head = top - outward - Vector3.up * .04f;
                        ProjectingTrim(trim,head-along*1.06f,head+along*1.06f,.115f,normal*.145f);
                    }
                }
            }
            if (facades) InstallTrim(relief, glass);
            foreach (var tile in tiles)
            {
                var mesh = tile.Value.Mesh();
                mapAssets.Add(mesh);
                var node = new GameObject("drive.mapped.tile");
                node.transform.SetParent(mapRoot, false);
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = tile.Key.Item3;
                // Paint receives shadows from vehicles and trees, but the raised
                // paint ribbon should never cast a second line onto the asphalt.
                if (roadLook.Contrast && (tile.Key.Item3 == white || tile.Key.Item3 == yellow))
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        static Vector3 MapPoint(DrivePoint p, float y) => new Vector3((float)p.x,y,(float)p.z);

        HashSet<int> MappedHouses(MappedScenery scenery, DriveRoute route)
        {
            var kit = FindAnyObjectByType<TownDriveHouseKit>();
            if (!kit || !kit.mapped || Environment.GetEnvironmentVariable("SD_TOWN_HOUSES") == "0") return new HashSet<int>();
            var buildings = new List<IList<double[]>>(scenery.buildings.Length);
            foreach (var b in scenery.buildings)
            {
                var outline = new List<double[]>(b.points.Length);
                foreach (var p in b.points) outline.Add(new[] { (double)p.x, (double)p.z });
                buildings.Add(outline);
            }
            var roads = new List<double[][]>(scenery.roads.Length);
            foreach (var r in scenery.roads)
            {
                var line = new double[r.points.Length][];
                for (int i = 0; i < line.Length; i++) line[i] = new[] { (double)r.points[i].x, (double)r.points[i].z };
                roads.Add(line);
            }
            // The map's side-road list excludes the drivable centreline itself.
            var samples = route.Data.samples;
            var path = new double[samples.Length][];
            for (int i = 0; i < path.Length; ++i)
                path[i] = new[] { (double)samples[i].x, (double)samples[i].z };
            var placed = kit.PlaceMapped(mapRoot, buildings, roads, path);
            if (placed.Count > 0)
                AddMappedYards(mapRoot.Find("TownDrive.MappedHouses"), route, scenery);
            return placed;
        }
        void Stripe(RoadTile tile, RouteSample p, RouteSample q, float offset)
        {
            float half = roadLook.Contrast ? .075f : .055f;
            tile.Quad(MapPosition(p,offset-half,.06f), MapPosition(q,offset-half,.06f),
                MapPosition(q,offset+half,.06f), MapPosition(p,offset+half,.06f));
        }

        // At a junction the right verge of one approach can lie in a through
        // lane on another. Check every carriageway, including side roads and
        // the return leg, before choosing a foundation for the mast.
        static bool ClearSignalFooting(DriveRoute route, MappedScenery scenery, double x, double z)
        {
            bool Hits(double ax, double az, double bx, double bz, double halfWidth)
            {
                double radius = halfWidth + .8;
                if (x < Math.Min(ax,bx) - radius || x > Math.Max(ax,bx) + radius ||
                    z < Math.Min(az,bz) - radius || z > Math.Max(az,bz) + radius) return false;
                double dx = bx - ax, dz = bz - az;
                double t = ((x-ax)*dx + (z-az)*dz) / Math.Max(1e-9, dx*dx + dz*dz);
                t = Math.Max(0, Math.Min(1,t));
                double u = x - ax - t*dx, v = z - az - t*dz;
                return u*u + v*v < radius*radius;
            }
            var samples = route.Data.samples;
            for (int i = 1; i < samples.Length; i++)
            {
                var a = samples[i-1]; var b = samples[i];
                double half = Math.Max(DriveRoute.RoadHalfWidth(route.Data.sections[a.sectionIndex]),
                                       DriveRoute.RoadHalfWidth(route.Data.sections[b.sectionIndex]));
                if (Hits(a.x,a.z,b.x,b.z,half)) return false;
            }
            foreach (var road in scenery.roads)
                for (int i = 1; i < road.points.Length; i++)
                {
                    var a = road.points[i-1]; var b = road.points[i];
                    if (Hits(a.x,a.z,b.x,b.z,road.width*.5)) return false;
                }
            return true;
        }

        void BuildMappedSignals(DriveRoute route, MappedScenery scenery)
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
                // Move just the post back along the shoulder. A return beam
                // keeps the lights and overhead name at their original station.
                float setback = 0;
                double sin = Math.Sin(p.yaw), cos = Math.Cos(p.yaw);
                for (float back = 0; back <= 12; back += .5f)
                {
                    if (!ClearSignalFooting(route, scenery, p.x + (edge+1)*cos - back*sin,
                                                            p.z - (edge+1)*sin - back*cos)) continue;
                    setback = back;
                    break;
                }
                MapShape(PrimitiveType.Cylinder, pole, "post", new Vector3(edge + 1,3.5f,-setback), new Vector3(.21f,3.5f,.21f),metal);
                if (setback > 0)
                    MapShape(PrimitiveType.Cube,pole,"return beam",new Vector3(edge + 1,7,-setback/2),
                        new Vector3(.18f,.2f,setback + .15f),metal);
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
