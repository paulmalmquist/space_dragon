using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Installed before the road margins, so a driveway can lower the
        // curb and path across its measured opening, including oblique lots.
        readonly List<(Vector3 mouth, Vector3 right, float half)> apronCuts =
            new List<(Vector3, Vector3, float)>();

        // Static geometry only. Both batches use the map's metre coordinates and lifetime.
        sealed class YardCell
        {
            public readonly RoadTile concrete = new RoadTile();
            public bool paved;
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color32> tint = new List<Color32>();
            readonly List<int> indices = new List<int>();

            // The same feathered alpha profile as the tyre contacts. Two widths
            // give a dark seam at the wall with a much softer outer penumbra.
            public void Shade(Vector3 a, Vector3 b, Vector3 outward)
            {
                var along = (b - a).normalized;
                a.y = b.y = .024f;
                void Strip(float width, byte alpha)
                {
                    int first = points.Count;
                    Vector3 left = a - along * width * .5f, right = b + along * width * .5f;
                    points.Add(left - outward * .12f); points.Add(left + outward * width);
                    points.Add(right + outward * width); points.Add(right - outward * .12f);
                    uv.Add(new Vector2(-.7f, .3f)); uv.Add(new Vector2(-.7f, 1));
                    uv.Add(new Vector2(.7f, 1)); uv.Add(new Vector2(.7f, .3f));
                    var ink = new Color32(0, 0, 0, alpha);
                    tint.Add(ink); tint.Add(new Color32()); tint.Add(new Color32()); tint.Add(ink);
                    indices.Add(first); indices.Add(first+1); indices.Add(first+2);
                    indices.Add(first); indices.Add(first+2); indices.Add(first+3);
                }
                Strip(1.3f, 115);
                Strip(.33f, 118);
            }

            public void ParkedContact(Vector3 centre, Vector3 front, Vector3 side)
            {
                void Pool(Vector3 at, float length, float width, byte opacity)
                {
                    at.y = .028f;
                    int first = points.Count;
                    Vector3 x = side * width, z = front * length;
                    points.Add(at - z - x); points.Add(at - z + x);
                    points.Add(at + z + x); points.Add(at + z - x);
                    uv.Add(new Vector2(-1,-1)); uv.Add(new Vector2(1,-1));
                    uv.Add(new Vector2(1,1)); uv.Add(new Vector2(-1,1));
                    for (int i = 0; i < 4; ++i) tint.Add(new Color32(0,0,0,opacity));
                    indices.Add(first); indices.Add(first+1); indices.Add(first+2);
                    indices.Add(first); indices.Add(first+2); indices.Add(first+3);
                }
                Pool(centre, 3.27f, 1.45f, 203);
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        Pool(centre + front * (i * 1.44f) + side * (j * .8f), .59f, .31f, 215);
            }

            public Mesh Contacts()
            {
                var mesh = new Mesh { name = "Foundation contacts" };
                mesh.SetVertices(points); mesh.SetUVs(0, uv); mesh.SetColors(tint);
                mesh.SetTriangles(indices, 0); mesh.RecalculateNormals();
                return mesh;
            }
        }

        void AddMappedYards(Transform houses, DriveRoute route, MappedScenery scenery)
        {
            apronCuts.Clear();
            if (!houses || houses.childCount == 0 || System.Environment.GetEnvironmentVariable("SD_TOWN_YARDS") == "0") return;
            var shader = Resources.Load<Shader>("TownDriveLightPass");
            Material shade = null;
            if (shader && shader.isSupported)
            {
                shade = new Material(shader) { name = "Foundation contacts" };
                mapAssets.Add(shade);
            }
            Material pavement = null;
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                if (m.name == "drive.pbr.concrete.surface-art")
                {
                    pavement = MappedScan(m);
                    break;
                }
            if (!pavement) pavement = MapFinish("B9B3A5");

            var cells = new Dictionary<Vector2Int, YardCell>();
            var space = new PlantingSpace();
            var blocked = new Bounds[scenery.buildings.Length];
            for (int i = 0; i < blocked.Length; ++i)
            {
                var outline = scenery.buildings[i].points;
                if (outline.Length == 0) continue;
                var bounds = new Bounds(MapPoint(outline[0], 0), Vector3.zero);
                foreach (var point in outline) bounds.Encapsulate(MapPoint(point, 0));
                bounds.Expand(1f);
                blocked[i] = bounds;
                space.Reserve(bounds);
            }

            // Use the existing Blender vegetation meshes, with their two authored
            // levels of detail. The v001 instances are dormant on the mapped route.
            Transform fan = null, royal = null, hedge = null;
            foreach (var world in gameObject.scene.GetRootGameObjects())
            {
                if (world.name != "TownDrive.World") continue;
                var plants = world.transform.Find("TownDrive.ReferenceArt");
                if (!plants) break;
                foreach (Transform plant in plants)
                {
                    if (!fan && plant.Find("FanPalm.LOD0")) fan = plant;
                    if (!royal && plant.Find("RoyalPalm.LOD0")) royal = plant;
                    if (!hedge && plant.Find("ClippedHedge.LOD0")) hedge = plant;
                    if (fan && royal && hedge) break;
                }
            }
            var garden = new GameObject("TownDrive.MappedGardens").transform;
            garden.SetParent(mapRoot, false);
            // Only clone the static body and its two LOD renderers. The active
            // traffic, parked colliders and family vehicle keep their identities.
            var cars = TownDriveCarKit.OldCars ? null : FindAnyObjectByType<TownDriveCarKit>();
            var bodies = new List<GameObject>();
            var models = new HashSet<string>();
            if (cars) foreach (var car in cars.entries)
                if (car != null && car.newBody && models.Add(car.car)) bodies.Add(car.newBody);
            int drives = 0, walks = 0, boxes = 0, parked = 0;
            foreach (Transform home in houses)
            {
                var shell = home.Find("LOD0");
                if (!shell) continue;
                var mesh = shell.GetComponent<MeshFilter>().sharedMesh;
                var materials = shell.GetComponent<MeshRenderer>().sharedMaterials;
                var wall = mesh.bounds;
                Bounds garage = default, door = default;
                for (int i = 0; i < materials.Length && i < mesh.subMeshCount; ++i)
                {
                    if (!materials[i]) continue;
                    string name = TownDriveHouseKit.BaseName(materials[i].name);
                    if (name == "house.garage" || name.StartsWith("TownDrive.House.house.garage.")) garage = mesh.GetSubMesh(i).bounds;
                    if (name == "house.door" || name.StartsWith("TownDrive.House.house.door.")) door = mesh.GetSubMesh(i).bounds;
                    if (name.StartsWith("house.stucco-base") || name.StartsWith("TownDrive.House.house.stucco-base"))
                        wall = mesh.GetSubMesh(i).bounds;
                }
                bool scan = home.name.Contains(".tripo-");
                if (scan) TripoFrontage(home.name,ref garage,ref door,ref wall);
                Vector3 At(float x, float z) => home.localPosition + home.localRotation *
                    new Vector3(x * home.localScale.x, 0, z * home.localScale.z);
                var key = new Vector2Int(Mathf.FloorToInt(home.localPosition.x / 100), Mathf.FloorToInt(home.localPosition.z / 100));
                if (!cells.TryGetValue(key, out var cell)) cells.Add(key, cell = new YardCell());
                var front = home.localRotation * Vector3.back;
                var side = home.localRotation * Vector3.right * Mathf.Sign(home.localScale.x);
                var a = At(wall.min.x, wall.min.z); var b = At(wall.max.x, wall.min.z);
                var c = At(wall.max.x, wall.max.z); var d = At(wall.min.x, wall.max.z);
                cell.Shade(a, b, front); cell.Shade(b, c, side);
                cell.Shade(c, d, -front); cell.Shade(d, a, -side);

                // Plant the garden side, clear of the garage, traffic and other lots.
                // The parent scale may mirror a plan, so use the local house axes.
                var nearestRoad = route.Nearest(home.position.x, home.position.z);
                float setback = (float)(nearestRoad.distance - DriveRoute.RoadHalfWidth(route.Data.sections[nearestRoad.sectionIndex]));
                if (setback < 130 && setback > 6)
                {
                    int seed = Mathf.RoundToInt(home.position.x * 17 + home.position.z * 31);
                    var rng = new System.Random(seed);
                    float Pick(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());
                    void Plant(Transform source, Vector3 at, float turn, Vector3 scale, bool low)
                    {
                        if (!source) return;
                        var street = route.Nearest(at.x, at.z);
                        if (street.distance < DriveRoute.RoadHalfWidth(route.Data.sections[street.sectionIndex]) + 3) return;
                        foreach (var bounds in blocked)
                            if (bounds.SqrDistance(at) < (low ? .25f : .6f)) return;
                        foreach (var road in scenery.roads)
                        {
                            float gap = road.width * .5f + (low ? 2 : 1.2f);
                            for (int i = 1; i < road.points.Length; ++i)
                            {
                                var delta = MapPoint(road.points[i-1], 0) - at;
                                var edge = MapPoint(road.points[i], 0) - at - delta;
                                float t = Mathf.Clamp01(-Vector3.Dot(delta, edge) / Mathf.Max(.001f, edge.sqrMagnitude));
                                if ((delta + edge * t).sqrMagnitude < gap * gap) return;
                            }
                        }
                        var instance = Instantiate(source, garden, false);
                        space.Reserve(new Bounds(at,Vector3.one * 1.5f));
                        instance.localPosition = at;
                        instance.localRotation = home.localRotation * Quaternion.Euler(0, turn, 0);
                        instance.localScale = scale;
                        var group = instance.GetComponent<LODGroup>();
                        var levels = group.GetLODs();
                        levels[0].screenRelativeTransitionHeight = low ? .13f : .34f;
                        levels[1].screenRelativeTransitionHeight = low ? .05f : .085f;
                        group.SetLODs(levels);
                        group.RecalculateBounds();
                    }
                    Vector3 corner = a + side * 1.3f;
                    // Break up the lawn between the pavement and front elevation.
                    if (setback < 68)
                    {
                        float hedgeWidth = Pick(2.4f, 4.8f);
                        Plant(hedge, corner + front * 1.66f + side * .65f, Pick(-4,4),
                            new Vector3(hedgeWidth / 3.38f, Pick(.44f,.78f), .78f), true);
                        Plant(hedge, a - side * 1.9f - front * 2.3f, 90,
                            new Vector3(1.5f, Pick(.76f,1.14f), .81f), true);
                    }
                    var palm = rng.Next(3) == 0 ? fan : royal;
                    Plant(palm, corner - side * Pick(.3f,1.2f) + front * Pick(3.3f,5.4f), Pick(0,360),
                        Vector3.one * Pick(.81f,1.38f), false);
                    if (rng.Next(3) != 0)
                        Plant(fan, d - front * Pick(1.9f,4.3f) + side * 2.2f, Pick(0,360),
                            Vector3.one * Pick(.86f,1.32f), false);
                }

                // Use only a measured opening, never guess from the whole roof bounds.
                if (garage.size.x < 2) continue;
                var pieces = home.name.Split('.');
                if (pieces.Length < 3 || !int.TryParse(pieces[2], out var owner)) continue;
                var origin = At(garage.center.x, garage.center.z);
                var right = Vector3.Cross(Vector3.up, front);
                float half = garage.extents.x * Mathf.Abs(home.localScale.x);
                if (!FindApron(scenery, route, origin, front, right, half, out float run, out float slope)) continue;

                bool Clear(Vector3 p, Vector3 q, float margin)
                {
                    var span = new Bounds(p, Vector3.zero);
                    span.Encapsulate(q); span.Expand(2 * margin);
                    for (int i = 0; i < blocked.Length; ++i)
                        if (i != owner && span.Intersects(blocked[i])) return false;
                    return true;
                }
                if (!Clear(origin, origin + front * run, half + .2f)) continue;

                void Slab(Vector3 p, Vector3 q, float width, float skew)
                {
                    p.y = q.y = .016f;
                    var axis = (q - p).normalized;
                    var edge = Vector3.Cross(Vector3.up, axis) * width;
                    var tip = edge + axis * (skew * width);
                    cell.concrete.GroundQuad(true, p - edge, q - tip, q + tip, p + edge, 2f);
                    cell.paved = true;
                }
                Slab(origin - front * .05f, origin + front * run, half, slope);
                var mouth = origin + front * run;
                var near = route.Nearest(mouth.x, mouth.z);
                var block = route.Data.sections[near.sectionIndex];
                if (block.character == "arterial" && !block.oneWay &&
                    System.Math.Abs(near.distance - DriveRoute.RoadHalfWidth(block)) < .85)
                    apronCuts.Add((mouth, right, half));
                space.Road(origin, origin + front * run, half);
                drives++;
                if (bodies.Count>0 && owner%3==1 && run>11.5f && half>1.27f && setback<115)
                {
                    float shift = half > 2.8f ? 1.1f : 0;
                    var position = origin + front*3.95f + side*shift;
                    var streetOffset = route.Nearest(position.x,position.z);
                    if (streetOffset.distance > DriveRoute.RoadHalfWidth(route.Data.sections[streetOffset.sectionIndex])+7.3f)
                    {
                        var car = Instantiate(bodies[(owner/3)%bodies.Count],mapRoot,false);
                        car.transform.localPosition = position+Vector3.up*.018f;
                        car.transform.localRotation = home.localRotation * Quaternion.Euler(0,owner%5==1 ? 180 : 0,0);
                        car.SetActive(true);
                        if (shade) cell.ParkedContact(position, front, side);
                        parked++;
                    }
                }
                if (run >= 6 && setback < 88 && owner%5 != 0)
                {
                    // The ground bed is 1.8 m deep. Leave the public sidewalk
                    // clear and plant beside the garage, opposite the front walk.
                    float garageSide = Vector3.Dot(side,right);
                    var box = origin + side*(half+1.5f) + front*(run-5.85f + slope*garageSide*(half+1.5f));
                    var street = route.Nearest(box.x,box.z);
                    if (Clear(box,box,1.1f) &&
                        street.distance > DriveRoute.RoadHalfWidth(route.Data.sections[street.sectionIndex])+5.41f &&
                        PlaceStreetProp(mapRoot,"mailbox",box,home.localEulerAngles.y))
                    {
                        boxes++;
                        space.Reserve(new Bounds(box,Vector3.one*2.6f));
                    }
                }
                float bendDistance = scan ? Mathf.Max(2.5f,(garage.center.z-wall.min.z)*home.localScale.z + 2f) : 2.5f;
                if (door.size.x < .6f || run < bendDistance+1.2f) continue;
                var porch = At(door.center.x, scan ? door.center.z : wall.min.z);
                var bend = origin + front * bendDistance;
                var join = bend + side * Vector3.Dot(porch - bend, side);
                var end = bend - side * half;
                if (Vector3.Dot(end - join, side) < .7f ||
                    !Clear(porch, join, .6f) || !Clear(join, end, .6f)) continue;
                Slab(porch, join + front * .58f, .58f, 0);
                Slab(join + side * .58f, end, .58f, 0);
                walks++;
            }

            if (System.Environment.GetEnvironmentVariable("SD_TOWN_CANOPY") != "0")
                PlantCorridor(route,scenery,space,houses);

            void Submit(Mesh mesh, Material material)
            {
                mesh.UploadMeshData(true);
                mapAssets.Add(mesh);
                var go = new GameObject("TownDrive.Yard." + mesh.name);
                go.transform.SetParent(mapRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = material != shade;
                if (material == shade)
                {
                    var group = go.AddComponent<LODGroup>();
                    group.SetLODs(new[] { new LOD(.075f, new Renderer[] { r }) });
                    group.localReferencePoint = mesh.bounds.center;
                    group.size = 10f;
                }
            }
            foreach (var cell in cells.Values)
            {
                if (shade) Submit(cell.Contacts(), shade);
                if (cell.paved) Submit(cell.concrete.Mesh(), pavement);
            }
            Debug.Log($"Town Drive mapped yards | {cells.Count} cells, {drives} driveways, {walks} walks, {boxes} mailboxes, {parked} parked, {garden.childCount} plants, concrete={pavement.name}", this);
        }

        // Intersect the garage's outward ray with the first road, then trim
        // the slab to its near edge. Never connect to a divided main road.
        static bool FindApron(MappedScenery scenery, DriveRoute route, Vector3 origin, Vector3 front,
            Vector3 right, float half, out float run, out float slope)
        {
            run = 28; slope = 0;
            MapPath hit = null;
            foreach (var road in scenery.roads)
            {
                for (int i = 1; i < road.points.Length; i++)
                {
                    var a = MapPoint(road.points[i-1], 0) - origin;
                    var b = MapPoint(road.points[i], 0) - origin;
                    if (Mathf.Min(a.x,b.x) > 35 || Mathf.Max(a.x,b.x) < -35 ||
                        Mathf.Min(a.z,b.z) > 35 || Mathf.Max(a.z,b.z) < -35) continue;
                    float x = Vector3.Dot(a, right), dx = Vector3.Dot(b - a, right);
                    if (Mathf.Abs(dx) < .001f) continue;
                    float t = -x / dx;
                    if (t < 0 || t > 1) continue;
                    float distance = Vector3.Dot(a + (b - a) * t, front);
                    float skew = Vector3.Dot(b - a, front) / dx;
                    float edge = distance - road.width * .5f * Mathf.Sqrt(1 + skew * skew);
                    if (distance <= 0 || edge > run || distance > 34) continue;
                    run = edge; slope = skew; hit = road;
                }
            }
            // The driven roadway is omitted from scenery.roads. Project the garage
            // onto its near edge only on undivided, two-way residential frontages.
            // Le Chalet has one lane each way despite its arterial map tag.
            var street = route.Nearest(origin.x, origin.z);
            var section = route.Data.sections[street.sectionIndex];
            bool onRoute = false;
            if (!section.oneWay && section.lanes == 1 && section.medianWidth == 0 && section.postedMph <= 30)
            {
                var toward = new Vector3((float)street.x - origin.x, 0, (float)street.z - origin.z).normalized;
                float alignment = Vector3.Dot(toward, front);
                if (alignment > .90f)
                {
                    float length = (float)(street.distance - DriveRoute.RoadHalfWidth(section)) / alignment;
                    if (length <= run)
                    {
                        run = length;
                        slope = -Vector3.Dot(toward, right) / alignment;
                        hit = null;
                        onRoute = true;
                    }
                }
            }
            if ((!onRoute && (hit == null || hit.width > 7)) || run < 1.8f + half * Mathf.Abs(slope) || Mathf.Abs(slope) > .48f) return false;
            Vector3 end = origin + front * run;
            var nearest = route.Nearest(end.x, end.z);
            if (nearest.distance < DriveRoute.RoadHalfWidth(route.Data.sections[nearest.sectionIndex]) + 2)
            {
                if (onRoute ? nearest.sectionIndex != street.sectionIndex : route.Data.sections[nearest.sectionIndex].character == "arterial") return false;
                foreach (var turn in route.Data.turns)
                    if (nearest.s >= turn.approachS - 4 && nearest.s <= turn.exitS + 4) return false;
            }
            foreach (var road in scenery.roads)
            {
                if (road == hit) continue;
                float clearance = road.width * .5f + half + 1;
                for (int i = 1; i < road.points.Length; ++i)
                {
                    var a = MapPoint(road.points[i-1], 0);
                    var ab = MapPoint(road.points[i], 0) - a;
                    var p = end - a;
                    float t = Mathf.Clamp01(Vector3.Dot(p, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
                    if ((p - ab * t).sqrMagnitude < clearance * clearance) return false;
                }
            }
            return true;
        }
    }
}
