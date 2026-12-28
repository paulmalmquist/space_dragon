using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        /// <summary>What is on by default on the original route. Of lenses, signs and wires, name here the ones that win their vote.</summary>
        internal const string OriginalRouteFixes = "";

        // "1" previews the whole pass. A comma list isolates a single fixed-view vote.
        partial void InstallStreetDetails(TownDriveData data, Transform roadRoot)
        {
            // Only the mapped drive has matching cabin votes and a timed run.
            // 0 restores its baseline. A list still isolates any treatment.
            string setting = Environment.GetEnvironmentVariable("SD_TOWN_FIXES")
                ?? (data.schemaVersion == 2 ? "edges,wires" : OriginalRouteFixes);
            if (setting == "" || setting == "0") return;
            var fixes = new HashSet<string>(setting.Split(','), StringComparer.OrdinalIgnoreCase);
            bool On(string key) => fixes.Contains("1") || fixes.Contains(key);
            bool wires = On("wires"), closure = On("closures");
            var route = session.Simulation.Route;
            bool mapped = data.schemaVersion == 2;
            if (On("edges") || wires || On("trees"))
                DrawVerge(route, mapped, On("edges"), wires, On("trees"));
            if (wires || closure)
            {
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    if (root.name != "TownDrive.World") continue;
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        string label = r.name;
                        if (wires && label.Contains(".wire.")) r.sharedMaterial = MapFinish("24282B");
                        if (!closure || !label.Contains("barricade")) continue;
                        // Only a collision-backed closed arm warrants a barricade.
                        Vector3 p = r.bounds.center;
                        r.enabled = !mapped && data.closureObstacles != null && Array.Exists(data.closureObstacles,
                            o => (o.x-p.x)*(o.x-p.x) + (o.z-p.z)*(o.z-p.z) < (o.radius+3)*(o.radius+3));
                    }
                }
            }
            if (On("plates"))
            {
                var plate = MapFinish("171C20");
                void Plate(Transform parent, float w, float h)
                    => MapShape(PrimitiveType.Cube, parent, "signal.backplate", Vector3.zero, new Vector3(w, h, .045f), plate);
                if (mapped)
                {
                    foreach (Transform t in roadRoot.GetComponentsInChildren<Transform>(true))
                        if (t.name == "drive.mapped.signal") Plate(t, .73f, 1.56f);
                }
                else foreach (var signal in session.Traffic.Signals)
                {
                    var p = route.PointAtDistance(signal.s);
                    var section = data.route.sections[p.sectionIndex];
                    for (int side = -1; side <= 1; side += 2)
                        for (int lane = 0; lane < section.lanes; ++lane)
                        {
                            float offset = side * (float)(section.medianWidth / 2 + (lane + .5) * section.laneWidth);
                            Plate(MapAnchor("signal.mount", p, offset, 6.36f), .82f, 1.63f);
                        }
                }
            }
            if (On("lenses") && !mapped) DrawLenses(route, data);
            if (On("haze")) InstallHaze();
        }

        /// <summary>
        /// The original street's lenses are 29 cm wide, but the housings hide all except a 13 cm tip. These are shallow domes
        /// on both faces of every housing, one mesh for each color of each signal. The mapped street has lenses of its own.
        /// </summary>
        void DrawLenses(DriveRoute route, TownDriveData data)
        {
            const float Wide = .15f, Deep = .04f, Face = .175f, Apart = .37f;
            var phases = new[] { ("red", "#ff3924"), ("amber", "#ffc444"), ("green", "#52e786") };
            for (int i = 0; i < session.Traffic.Signals.Length; i++)
            {
                var p = route.PointAtDistance(session.Traffic.Signals[i].s);
                var section = data.route.sections[p.sectionIndex];
                var over = MapAnchor("signal.lenses", p, 0, 6.36f);
                for (int j = 0; j < phases.Length; j++)
                {
                    var points = new List<Vector3>(); var faces = new List<int>();
                    for (int side = -1; side <= 1; side += 2)
                        for (int lane = 0; lane < section.lanes; ++lane)
                            for (int way = -1; way <= 1; way += 2)
                            {
                                float across = side * (float)(section.medianWidth / 2 + (lane + .5) * section.laneWidth);
                                Dome(points, faces, new Vector3(across, Apart * (1 - j), way * Face), way, Wide, Deep);
                            }
                    var mesh = new Mesh { name = "signal.lens." + phases[j].Item1 };
                    mesh.SetVertices(points); mesh.SetTriangles(faces, 0); mesh.RecalculateNormals();
                    var lens = new Material(MapFinish("25272A")) { name = mesh.name };
                    lens.EnableKeyword("_EMISSION");
                    mapAssets.Add(mesh); mapAssets.Add(lens);
                    var go = new GameObject(mesh.name); go.transform.SetParent(over, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = lens;
                    ColorUtility.TryParseHtmlString(phases[j].Item2, out var color);
                    signalMaterials.Add(new SignalMaterial { signalIndex = i, phase = phases[j].Item1, material = lens, color = color.linear });
                }
            }
        }

        /// <summary>A round glass standing out from a face that looks down the road (-1) or back up it (1).</summary>
        static void Dome(List<Vector3> points, List<int> faces, Vector3 middle, int way, float wide, float deep)
        {
            const int Around = 16, Rings = 3;
            int top = points.Count;
            points.Add(middle + new Vector3(0, 0, way * deep));
            for (int ring = 1; ring <= Rings; ring++)
                for (int k = 0; k < Around; k++)
                {
                    float turn = 2 * Mathf.PI * k / Around, lean = Mathf.PI / 2 * ring / Rings, r = wide * Mathf.Sin(lean);
                    points.Add(middle + new Vector3(r * Mathf.Cos(turn), r * Mathf.Sin(turn), way * deep * Mathf.Cos(lean)));
                }
            // Seen from in front, a face goes round clockwise.
            void Three(int a, int b, int c) { faces.Add(a); faces.Add(way < 0 ? c : b); faces.Add(way < 0 ? b : c); }
            for (int k = 0; k < Around; k++)
            {
                int next = (k + 1) % Around;
                Three(top, top + 1 + k, top + 1 + next);
                for (int ring = 1; ring < Rings; ring++)
                {
                    int near = top + 1 + (ring - 1) * Around, far = near + Around;
                    Three(near + k, far + k, far + next); Three(near + k, far + next, near + next);
                }
            }
        }

        readonly List<GameObject> mistShells = new List<GameObject>();
        FogMode oldMistMode;
        float oldMistDensity;
        Color oldMistColor;
        void InstallHaze()
        {
            // The depth test admits each shell only behind nearer opaque geometry.
            var shader = Resources.Load<Shader>("TownDriveHaze");
            if (!shader) return;
            oldMistMode = RenderSettings.fogMode;
            oldMistDensity = RenderSettings.fogDensity;
            oldMistColor = RenderSettings.fogColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .00245f;
            RenderSettings.fogColor = new Color(.64f,.73f,.8f);
            var mist = new Material(shader) { name = "Low afternoon haze" };
            mapAssets.Add(mist);
            foreach (float distance in new[] { 120f, 220f, 340f, 500f })
            {
                var shell = MapShape(PrimitiveType.Sphere, driveCamera.transform, "Mist", Vector3.zero, Vector3.one * (2 * distance), mist);
                shell.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                mistShells.Add(shell);
            }
        }

        void RestoreStreetHaze()
        {
            if (mistShells.Count == 0) return;
            foreach (var shell in mistShells) if (shell) Destroy(shell);
            mistShells.Clear();
            RenderSettings.fogMode = oldMistMode;
            RenderSettings.fogDensity = oldMistDensity;
            RenderSettings.fogColor = oldMistColor;
        }

        // One vertex-painted mesh per short district. No per-frame placement or tree GameObjects.
        sealed class VergeTile
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> triangles = new List<int>();
            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb)
            {
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                Color32 paint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                Color32 linear = ((Color)paint).linear;
                for (int i = 0; i < 4; i++) colors.Add(linear);
                triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
                triangles.Add(n); triangles.Add(n+2); triangles.Add(n+3);
            }
            public void Rod(Vector3 a, Vector3 b, float radius, int rgb)
            {
                Vector3 edge = (b-a).normalized;
                Vector3 dx = Vector3.Cross(edge, Mathf.Abs(edge.y) > .9f ? Vector3.forward : Vector3.up).normalized * radius;
                Vector3 dz = Vector3.Cross(edge,dx);
                Face(a-dx,b-dx,b+dx,a+dx,rgb);
                Face(a-dz,b-dz,b+dz,a+dz,rgb);
            }
            public void Tree(Vector3 foot, System.Random random, bool palm)
            {
                float Pick() => (float)random.NextDouble();
                Vector3 top = foot + new Vector3(Pick()-.5f, (palm ? 6 : 3.4f) + 2.5f*Pick(), Pick()-.5f);
                Rod(foot, top, palm ? .17f : .31f, 0x71604B);
                if (palm)
                {
                    for (int i = 0; i < 15; ++i)
                    {
                        var dir = Quaternion.AngleAxis(i * 137.5f,Vector3.up) * Vector3.forward;
                        var wide = Vector3.Cross(dir,Vector3.up) * .39f;
                        var knuckle = top + dir * 1.2f + Vector3.up * (Pick()*1.6f);
                        var tip = knuckle + dir * (1.3f+Pick()) - Vector3.up * (1+Pick());
                        int color = i % 2 == 0 ? 0x496734 : 0x688347;
                        Face(top,knuckle-wide,knuckle,knuckle+wide,color);
                        Face(knuckle-wide,tip,knuckle+wide,knuckle,color);
                    }
                }
                else for (int i = 0; i < 6; ++i)
                {
                    var offset = Quaternion.AngleAxis(i * 60,Vector3.up) * Vector3.forward * (1 + 2*Pick());
                    Vector3 crown = top + offset + Vector3.up * (Pick()*2);
                    Rod(Vector3.Lerp(foot,top,.54f),crown,.12f,0x574E3F);
                    for (int j = 0; j < 8; ++j)
                    {
                        Vector3 a = crown + Quaternion.AngleAxis(j * 45,Vector3.up)*Vector3.forward*2.7f;
                        Vector3 b = crown + Quaternion.AngleAxis((j+1) * 45,Vector3.up)*Vector3.forward*2.7f;
                        Face(a,crown + Vector3.up*1.8f,b,crown-Vector3.up*1.2f,i%2 == 0 ? 0x426338 : 0x557644);
                    }
                }
            }
            public Mesh Finish()
            {
                if (vertices.Count == 0) return null;
                var mesh = new Mesh { name = "Road margins", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        // A pair of divided approaches may converge before either section
        // ends. Allow space for both 59 cm curb profiles at the median tip.
        static bool MedianMeetsRoad(DriveRoute route, RouteSample p, float width)
        {
            var edge = MapPosition(p, -width - .7f);
            var other = route.Nearest(edge.x, edge.z);
            return other.sectionIndex != p.sectionIndex &&
                   other.distance < DriveRoute.RoadHalfWidth(route.Data.sections[other.sectionIndex]) + .6;
        }

        void DrawVerge(DriveRoute route, bool mapped, bool edges, bool wires, bool trees)
        {
            var shader = Resources.Load<Shader>("TownDriveVerge");
            if (!shader) return;
            var paint = new Material(shader);
            if (mapped) vergeMaterial = paint;
            mapAssets.Add(paint);
            var random = new System.Random(159);
            var stops = route.Data.prologueStops;
            float roadY = mapped ? RoadSurface : .026f;
            var seen = new HashSet<(int, int)>();
            Vector3? prevPole = null;
            for (double start = 0; start < route.Length; start += 192)
            {
                var tile = new VergeTile();
                for (double s = start; s < Math.Min(route.Length - 8, start + 192); s += 8)
                {
                    var p = route.PointAtDistance(s);
                    var q = route.PointAtDistance(s+8);
                    var section = route.Data.sections[p.sectionIndex];
                    if (section.character != "arterial" || p.sectionIndex != q.sectionIndex ||
                        Array.Exists(route.Data.turns,t => s+8 >= t.approachS-4 && s <= t.exitS+4) ||
                        (stops != null && Array.Exists(stops,t => Math.Abs(s-t.s) < 49)) ||
                        Array.Exists(session.Traffic.Signals,t => Math.Abs(s-t.s) < 17)) continue;
                    float width = (float)DriveRoute.RoadHalfWidth(section);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        bool median = section.oneWay && side < 0;
                        // Only test near joins. Omit the inner curb and its
                        // yellow edge line together, preserving the outer walk.
                        if (mapped && median && (s - section.startS < 24 || section.endS - q.s < 24) &&
                            (MedianMeetsRoad(route,p,width) || MedianMeetsRoad(route,q,width))) continue;
                        Vector3 margin = MapPosition(p,side*width);
                        if (!seen.Add((Mathf.RoundToInt(margin.x / 3),Mathf.RoundToInt(margin.z / 3)))) continue;
                        // Leave the asphalt and markings continuous. At a measured
                        // garage crossing, taper the lip and sidewalk into the slab.
                        bool crossing = false;
                        if (mapped && !median && edges && section.lanes == 1)
                            foreach (var cut in apronCuts)
                                if ((margin - cut.mouth).sqrMagnitude < 17 * 17) { crossing = true; break; }
                        Vector3 At(float t, float d, float y)
                        {
                            var v = Vector3.Lerp(MapPosition(p,side*(width+d),y),MapPosition(q,side*(width+d),y),t);
                            if (!crossing || y < .1f) return v;
                            foreach (var cut in apronCuts)
                            {
                                Vector3 delta = v - cut.mouth;
                                if (delta.sqrMagnitude > 9 * 9) continue;
                                float gap = Mathf.Abs(Vector3.Dot(delta,cut.right)) - cut.half;
                                float lowered = d < 1 ? roadY + .018f : .022f;
                                v.y = Mathf.Min(v.y, Mathf.Lerp(lowered + (y > .146f && y < .19f ? y - .146f : 0),
                                    y, Mathf.SmoothStep(0,1,(gap+.07f)/.84f)));
                            }
                            return v;
                        }
                        void Strip(float left, float y1, float right, float y2, int color)
                        {
                            int pieces = crossing && Mathf.Max(y1, y2) >= .1f ? 32 : 1;
                            for (int k = 0; k < pieces; ++k)
                            {
                                float from = (float)k / pieces, to = (float)(k+1) / pieces;
                                tile.Face(At(from,left,y1),At(to,left,y1),At(to,right,y2),At(from,right,y2),color);
                            }
                        }
                        if (edges)
                        {
                            Strip(-.46f,roadY+.018f,-.31f,roadY+.018f,median ? 0xF6C75B : 0xF4F1E7);
                            Strip(-.23f,roadY+.011f,.27f,roadY+.004f,0x979589);
                            Strip(.27f,roadY,.3f,.2f,0x9B9589);
                            Strip(.3f,.2f,.57f,.2f,0xD2CEBD);
                            Strip(.57f,.2f,.59f,0,0x898677);
                            if (!median)
                            {
                                Strip(2.45f,0,2.47f,.146f,0xAAAA98);
                                int tone = random.Next(3)==0 ? 0xBCB9AD : 0xC9C6B8;
                                Strip(2.47f,.146f,4.47f,.146f,tone);
                                Strip(4.47f,.146f,4.5f,0,0xAAA89D);
                                if (mapped)
                                {
                                    // Poured panels have saw cuts, narrow bevels and runoff at the grass edge.
                                    Strip(4.37f,.147f,4.47f,.147f,0xA7A494);
                                    Strip(2.47f,.147f,2.53f,.147f,0xADA998);
                                    for(int k=0;k<4;k++)
                                    {
                                        float t = .25f*k;
                                        tile.Face(At(t,2.47f,.151f),At(t+.003f,2.47f,.151f),
                                            At(t+.003f,4.47f,.151f),At(t,4.47f,.151f),0x817E72);
                                    }
                                    // Drain lids along the gutter, clear of the lane.
                                    if (((int)s/8)%7 == 3)
                                    {
                                        tile.Face(At(.36f,-.205f,.078f),At(.48f,-.205f,.078f),
                                            At(.48f,.25f,.078f),At(.36f,.25f,.078f),0x393B37);
                                        for(int k=0;k<11;k++)
                                        {
                                            float t=.365f+k*.01025f;
                                            tile.Face(At(t,-.185f,.083f),At(t+.005f,-.185f,.083f),
                                                At(t+.005f,.23f,.083f),At(t,.23f,.083f),0x696860);
                                        }
                                    }
                                }
                            }
                        }
                        if (median) continue;
                        if (trees)
                        {
                            Strip(.55f,.12f,2.47f,.125f,random.Next(2)==0 ? 0x859655 : 0x81914F);
                            if (random.Next(4)==0)
                                tile.Tree(MapPosition(p,side*(width + 6 + random.Next(4)),0),random,random.Next(2)==0);
                        }
                        if (mapped && wires && side==1 && s%40==0)
                        {
                            Vector3 pole = MapPosition(p,width+1.7f,0), top = pole + Vector3.up*9;
                            tile.Rod(pole,top,.123f,0x746C61);
                            var cross = MapPosition(p,width+2.8f,8.35f);
                            var tip = MapPosition(p,width+.6f,8.35f);
                            tile.Rod(tip,cross,.065f,0x716150);
                            tile.Rod(tip,top-Vector3.up*1.14f,.026f,0x5F574B);
                            tile.Rod(cross,top-Vector3.up*1.14f,.026f,0x5F574B);
                            foreach (var point in new[]{tip,cross}) tile.Rod(point,point+Vector3.up*.23f,.068f,0x43545A);
                            if ((int)s % 80 == 0)
                            {
                                var arm = MapPosition(p,width-.35f,8.07f);
                                var light = MapPosition(p,width-1.67f,8.16f);
                                tile.Rod(top-Vector3.up*1.84f,arm,.051f,0x8A8B82);
                                tile.Rod(arm,light,.063f,0xA09F96);
                                tile.Rod(light,MapPosition(p,width-2.5f,8.16f),.154f,0x7F8281);
                                tile.Rod(light-Vector3.up*.12f,MapPosition(p,width-2.45f,8.04f),.083f,0xD6D8CD);
                            }
                            if (prevPole.HasValue && (prevPole.Value-top).sqrMagnitude < 46*46)
                            {
                                Vector3 a = prevPole.Value;
                                for (int i=1;i<=8;i++)
                                {
                                    float t=i/8f;
                                    Vector3 b=Vector3.Lerp(prevPole.Value,top,t)-Vector3.up*(2.4f*t*(1-t));
                                    tile.Rod(a,b,.024f,0x23272B);
                                    a=b;
                                }
                            }
                            prevPole=top;
                        }
                    }
                }
                var mesh = tile.Finish();
                if (!mesh) continue;
                mapAssets.Add(mesh);
                var go = new GameObject("Street edge");
                go.transform.SetParent(mapRoot,false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = paint;
            }
        }
    }
}
