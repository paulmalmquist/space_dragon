using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // "1" previews the whole pass. A comma list isolates a single fixed-view vote.
        partial void InstallStreetDetails(TownDriveData data, Transform roadRoot)
        {
            // Only the mapped drive has matching cabin votes and a timed run.
            // 0 restores its baseline. A list still isolates any treatment.
            string setting = Environment.GetEnvironmentVariable("SD_TOWN_FIXES")
                ?? (data.schemaVersion == 2 ? "edges,wires" : "");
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
            if (On("haze")) InstallHaze();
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

        void DrawVerge(DriveRoute route, bool mapped, bool edges, bool wires, bool trees)
        {
            var shader = Resources.Load<Shader>("TownDriveVerge");
            if (!shader) return;
            var paint = new Material(shader);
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
                        Vector3 margin = MapPosition(p,side*width);
                        if (!seen.Add((Mathf.RoundToInt(margin.x / 3),Mathf.RoundToInt(margin.z / 3)))) continue;
                        void Strip(float left, float y1, float right, float y2, int color)
                            => tile.Face(MapPosition(p,side*(width+left),y1),MapPosition(q,side*(width+left),y1),
                                MapPosition(q,side*(width+right),y2),MapPosition(p,side*(width+right),y2),color);
                        bool median = section.oneWay && side < 0;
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
                                Strip(2.47f,.146f,4.47f,.146f,random.Next(3)==0 ? 0xC6C3B5 : 0xD2CFC3);
                                Strip(4.47f,.146f,4.5f,0,0xAAA89D);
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
