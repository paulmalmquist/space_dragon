using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Near crowns have tapered woody forks and separate, bent sprays. Far
        // crowns keep just the trunk and the core. Both sample the Blender studies.
        sealed class CanopyPatch
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> tris = new List<int>();
            public int Count => v.Count;
            public static Vector3 Bearing(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            void Strip(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 normal,
                Color lower, Color upper, int study = -1, float u = 0, float end = 1)
            {
                var i = v.Count;
                v.Add(p); v.Add(q); v.Add(r); v.Add(s);
                n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);
                colors.Add(lower); colors.Add(upper); colors.Add(upper); colors.Add(lower);
                float x = study < 0 ? -1 : (study%2)*.5f, y = (study/2)*.5f;
                uv.Add(new Vector2(x + u*.5f,y)); uv.Add(new Vector2(x + u*.5f,y+.5f));
                uv.Add(new Vector2(x + end*.5f,y+.5f)); uv.Add(new Vector2(x + end*.5f,y));
                tris.Add(i); tris.Add(i+1); tris.Add(i+2); tris.Add(i); tris.Add(i+2); tris.Add(i+3);
            }

            public void Stem(Vector3 a, Vector3 b, float start, float end, int sides)
            {
                var axis = (b-a).normalized;
                var across = Vector3.Cross(axis, Mathf.Abs(axis.z) > .95f ? Vector3.right : Vector3.forward).normalized;
                var right = Vector3.Cross(across,axis);
                Vector3 Point(float angle) => across * Mathf.Cos(angle) + right * Mathf.Sin(angle);
                for (int j=0; j<sides; j++)
                {
                    var left = Point(6.283185f*j/sides);
                    var next = Point(6.283185f*(j+1)/sides);
                    var bark = new Color(.17f,.129f,.091f) * (j%3==0 ? .78f : 1);
                    Strip(a + left*start, b + left*end, b + next*end, a + next*start,
                        (left + next).normalized, bark*.56f, bark);
                }
            }
            public void Spray(Vector3 center, float yaw, float w, float h, Color tint, int study, bool folded)
            {
                Vector3 side = Bearing(yaw)*w*.5f;
                Vector3 outwards = Bearing(yaw + 1.571f);
                Vector3 height = (Vector3.up + outwards * (folded ? .29f : 0)) * h*.5f;
                Vector3 a = center-side, b = center+side;
                if (folded)
                {
                    Vector3 c = center + outwards*w*.17f;
                    Strip(a-height,a+height,c+height,c-height,(outwards+Vector3.up-side.normalized*.5f).normalized,
                        tint*.5f,tint,study,0,.5f);
                    Strip(c-height,c+height,b+height,b-height,(outwards+Vector3.up+side.normalized*.5f).normalized,
                        tint*.5f,tint,study,.5f,1);
                }
                else Strip(a-height,a+height,b+height,b-height,Vector3.up,tint*.5f,tint,study);
            }
            public Mesh ToMesh()
            {
                var m = new Mesh { name = "Florida understory" };
                if (v.Count > 65535) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetColors(colors); m.SetUVs(0,uv); m.SetTriangles(tris,0);
                m.UploadMeshData(true);
                return m;
            }
        }

        // A conservative planting exclusion grid in metres. A tree may overhang
        // the verge but its trunk never occupies a traffic lane or entrance.
        sealed class PlantingSpace
        {
            readonly HashSet<Vector2Int> taken = new HashSet<Vector2Int>();
            public void Reserve(Bounds b)
            {
                for (int i = Mathf.FloorToInt(b.min.x/2); i<=Mathf.FloorToInt(b.max.x/2); ++i)
                    for (int j = Mathf.FloorToInt(b.min.z/2); j<=Mathf.FloorToInt(b.max.z/2); ++j)
                        taken.Add(new Vector2Int(i,j));
            }
            public bool Free(Vector3 p) => !taken.Contains(new Vector2Int(Mathf.FloorToInt(p.x/2),Mathf.FloorToInt(p.z/2)));
            public void Road(Vector3 a, Vector3 b, float radius)
            {
                int steps = Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude/3));
                for (int i=0; i<=steps; ++i)
                    Reserve(new Bounds(Vector3.Lerp(a,b,(float)i/steps),Vector3.one*(radius*2+1)));
            }
        }

        void PlantCorridor(DriveRoute route, MappedScenery scenery, PlantingSpace space, Transform homes)
        {
            var source = Resources.Load<TextAsset>("PalmettoLeaves");
            var shader = Resources.Load<Shader>("PalmettoCanopy");
            if (!shader || !shader.isSupported || !source) return;
            var leaves = new Texture2D(2,2,TextureFormat.RGBA32,true,false) {name="Palm Beach leaf atlas", wrapMode=TextureWrapMode.Clamp};
            mapAssets.Add(leaves);
            if (!leaves.LoadImage(source.bytes, true)) return;
            var material = new Material(shader) { name = "Palmetto tree line" };
            material.SetTexture("_Sprays",leaves);
            mapAssets.Add(material);
            foreach (var road in scenery.roads)
                for (int i = 1; i < road.points.Length; i++)
                    space.Road(MapPoint(road.points[i-1],0),MapPoint(road.points[i],0),road.width*.5f + 1.7f);
            var samples = route.Data.samples;
            for (int i = 1; i < samples.Length; i++)
                space.Road(MapPosition(samples[i-1]),MapPosition(samples[i]),
                    (float)DriveRoute.RoadHalfWidth(route.Data.sections[samples[i-1].sectionIndex]) + 4.65f);

            int trees = 0, gardens = 0, shelters = 0, hydrants = 0;
            double nextShelter = 340, nextHydrant = 97;
            var patches = new Dictionary<Vector2Int,(CanopyPatch near, CanopyPatch far)>();
            var rng = new System.Random(73184);
            float Random(float a, float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
            (CanopyPatch near, CanopyPatch far) Cell(Vector3 p)
            {
                var key = new Vector2Int(Mathf.FloorToInt(p.x/88),Mathf.FloorToInt(p.z/88));
                if (!patches.TryGetValue(key, out var cell))
                {
                    cell = (new CanopyPatch(),new CanopyPatch());
                    patches.Add(key,cell);
                }
                return cell;
            }
            void Bush(Vector3 p, float span, int study)
            {
                if (!space.Free(p)) return;
                var bush = Cell(p).near;
                var color = new Color(Random(.72f,1),Random(.76f,1),Random(.66f,.96f));
                float angle = Random(0,6.28f);
                for (int j=0; j<3; ++j)
                    bush.Spray(p + Vector3.up*span*.276f,angle+j*1.0472f,span*1.27f,span*.83f,color,study,true);
                gardens++;
            }
            void Tree(Vector3 p, float size, bool foreground)
            {
                if (p.sqrMagnitude < 75*75 || !space.Free(p)) return;
                var (near,far) = Cell(p);
                float yaw = Random(0,6.28f), width = size*Random(.86f,1.4f);
                int kind = rng.Next(2);
                var tint = new Color(Random(.69f,1),Random(.75f,1),Random(.69f,1));
                var basePoint = p-Vector3.up*.09f;
                var fork = p + (Vector3.up*Random(.18f,.34f)+CanopyPatch.Bearing(yaw)*.048f)*size;
                var top = p + Vector3.up*size*.70f;
                near.Stem(basePoint,fork,size*.029f,size*.019f,8);
                far.Stem(basePoint,top,size*.035f,size*.014f,4);
                for (int j=0;j<4;j++)
                {
                    float a = yaw+j*.7854f;
                    far.Spray(top,a,width*1.18f,size*.77f,tint,kind,false);
                    near.Spray(top,a,width*.84f,size*.78f,tint,kind,true);
                }
                for (int j=0;j<8;j++)
                {
                    float a = yaw+j*2.4f;
                    var ray = CanopyPatch.Bearing(a);
                    var branch = fork + ray*width*.101f + Vector3.up*size*Random(.06f,.24f);
                    var tip = p + ray*width*Random(.13f,.39f) + Vector3.up*size*Random(.49f,.86f);
                    near.Stem(fork,branch,size*.014f,size*.0085f,4);
                    near.Stem(branch,tip,size*.0085f,size*.003f,3);
                    near.Spray(tip,a+1.57f,width*.57f,size*.52f,tint,kind,true);
                    near.Spray(tip,a+.2f,width*.46f,size*.51f,tint,kind,false);
                }
                if (foreground)
                {
                    var direction = CanopyPatch.Bearing(yaw);
                    int species = rng.Next(4)==0 ? 2 : rng.Next(2);
                    for (int j=-2;j<=2;j++) Bush(p + direction*j*1.32f,Random(1.4f,2.8f),species);
                }
                space.Reserve(new Bounds(p,Vector3.one*size*.85f));
                trees++;
            }

            foreach (Transform home in homes)
            {
                var size = home.Find("LOD0").GetComponent<MeshFilter>().sharedMesh.bounds;
                // Vary the bed at the porch side, leaving the apron clear.
                float x = Mathf.Lerp(size.min.x,size.max.x,.13f);
                int style = rng.Next(2,4);
                for (int i=-1;i<=1;i++)
                {
                    Vector3 p = home.TransformPoint(new Vector3(x+i*.87f,0,size.min.z-1.2f));
                    p.y = 0;
                    Bush(p,Random(.86f,1.68f),style);
                }
            }
            // Meandering windbreaks behind the properties, with discontinuous
            // shade trees and flowering borders on the sidewalk side of the row.
            for (double s=7; s<route.Length; s+=Random(9,16))
            {
                var sample = route.PointAtDistance(s);
                var section = route.Data.sections[sample.sectionIndex];
                float half = (float)DriveRoute.RoadHalfWidth(section);
                bool nearCrossing = System.Array.Exists(route.Data.turns,t=>s>t.approachS-9 && s<t.exitS+9) ||
                    System.Array.Exists(session.Traffic.Signals,t=>System.Math.Abs(t.s-s)<22) ||
                    (route.Data.prologueStops != null && System.Array.Exists(route.Data.prologueStops,t=>System.Math.Abs(t.s-s)<34));
                for (int side=-1; side<=1; side+=2)
                {
                    Vector3 Where(float offset) => MapPosition(sample,side*(half+offset),0);
                    if (!(side < 0 && section.oneWay) && !nearCrossing)
                    {
                        if (section.character == "arterial")
                        {
                            var foot = Where(6.65f);
                            var yaw = (float)sample.yaw*Mathf.Rad2Deg + 90*side;
                            Vector3 tangent = Quaternion.Euler(0,(float)sample.yaw*Mathf.Rad2Deg,0)*Vector3.forward;
                            if (s > nextShelter && side==1 && space.Free(foot) && space.Free(foot-tangent*3) && space.Free(foot+tangent*3)
                                && space.Free(Where(8.6f)) && PlaceStreetProp(mapRoot,"shelter",foot,yaw))
                            {
                                space.Reserve(new Bounds(foot,Vector3.one*8));
                                nextShelter = s + 750;
                                shelters++;
                            }
                            else if (s > nextHydrant && space.Free(foot) && PlaceStreetProp(mapRoot,"hydrant",foot,yaw))
                            {
                                space.Reserve(new Bounds(foot,Vector3.one*2.1f));
                                nextHydrant = s + 132;
                                hydrants++;
                            }
                        }
                        float edge = Mathf.PerlinNoise((float)s/107,side+31);
                        if (rng.Next(7)!=0) Tree(Where(Random(7.8f,13.1f)+edge*4),Random(6,11),true);
                        if (edge>.44f)
                        {
                            int study = rng.Next(3);
                            for (int i=-3;i<=3;i++)
                            {
                                var point = MapPosition(route.PointAtDistance(s + i*1.54f),side*(half+6.8f+edge),0);
                                Bush(point,Random(1.5f,2.8f),study);
                            }
                        }
                    }
                    if (section.oneWay && side<0) continue;
                    Tree(Where(Random(21,38)), Random(7,14),false);
                    Tree(Where(Random(49,79)), Random(10,19),false);
                    Tree(Where(Random(80,110)), Random(9,17),false);
                }
            }

            // Follow side streets beyond the lane loop, especially where a short
            // pickup spur looks straight down a much longer residential street.
            // Keep the intersection mouths and every driveway open.
            int avenues = 0;
            foreach (var road in scenery.roads)
            {
                if (road.width < 5.3f || road.points.Length < 2) continue;
                float half = road.width*.5f;
                float next = Random(11,17);
                for (int i=1; i<road.points.Length; ++i)
                {
                    var a = MapPoint(road.points[i-1],0);
                    var segment = MapPoint(road.points[i],0)-a;
                    var axis = segment.normalized;
                    var edge = Vector3.Cross(Vector3.up,axis);
                    float length = segment.magnitude;
                    while (next<length)
                    {
                        var center = a + axis*next;
                        next+=Random(10,16);
                        var nearest = route.Nearest(center.x,center.z);
                        if (nearest.distance>220 || nearest.distance<11) continue;
                        int side = rng.Next(2)==0 ? 1 : -1;
                        var foot = center + edge*side*Random(half+3.7f,half+6.8f);
                        Tree(foot,Random(5.5f,10.2f),true);
                        var other = center - edge*side*Random(half+4.2f,half+7.6f);
                        Bush(other,Random(1.7f,3.2f),rng.Next(3));
                        if (rng.Next(3)==0) Tree(other+axis*3,Random(6,11),false);
                        avenues++;
                    }
                    next-=length;
                }
            }
            Renderer Layer(Transform parent, CanopyPatch patch, bool near)
            {
                var node = new GameObject(near ? "Branches" : "Tree line");
                node.transform.SetParent(parent,false);
                var mesh = patch.ToMesh();
                mapAssets.Add(mesh);
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = near ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
                return renderer;
            }
            // Keep a second irregular tree line behind the outside of tight
            // turns. Parallel or tiny connector lanes leave wedges between
            // the normal roadside rows along the two approach directions.
            for (double along=0; along<route.Length; along+=175)
            {
                var center = route.PointAtDistance(along);
                for (int ring=0; ring<2; ring++)
                {
                    float radius = ring==0 ? 126 : 169;
                    for (int i=0; i<36; i++)
                    {
                        var point = MapPosition(center,0,0) + CanopyPatch.Bearing(i*2.4f)*Random(radius-18,radius+18);
                        if (!space.Free(point) || point.sqrMagnitude < 10000) continue;
                        var street = route.Nearest(point.x,point.z);
                        if (street.distance < 55) continue;
                        var height = Random(9,18);
                        var tone = new Color(Random(.61f,.82f),Random(.66f,.91f),Random(.70f,.94f));
                        var group = Cell(point);
                        var crown = point + Vector3.up*height*.42f;
                        float angle = Random(0,6.28f);
                        for (int k=0;k<3;k++)
                        {
                            float width=height*Random(1.45f,2.06f);
                            group.near.Spray(crown,angle+k*1.047f,width,height*1.51f,tone,k%2,false);
                            group.far.Spray(crown,angle+k*1.047f,width,height*1.51f,tone,k%2,false);
                        }
                        space.Reserve(new Bounds(point,Vector3.one*13));
                        trees++;
                    }
                }
            }
            // The map clips the last blocks of some side roads. Let a loose
            // stand of oaks close the view beyond the mapped pavement. Keep
            // junctions, homes, the playable route and all driveways clear.
            foreach (var road in scenery.roads)
            {
                int last = road.points.Length - 1;
                if (last < 1 || road.width < 5.3f || road.width > 7) continue;
                var tip = MapPoint(road.points[last],0);
                var tail = tip - MapPoint(road.points[last-1],0);
                if (tail.sqrMagnitude < 125*125) continue;
                bool sideRoad = false;
                var first = MapPoint(road.points[0],0);
                foreach (var section in route.Data.sections)
                {
                    if (section.character != "neighborhood") continue;
                    if ((MapPosition(route.PointAtDistance(section.endS),0,0)-first).sqrMagnitude < 9)
                    {
                        sideRoad = true;
                        break;
                    }
                }
                if (!sideRoad) continue;
                var axis = tail.normalized;
                var across = Vector3.Cross(Vector3.up,axis);
                for (int i=-4; i<=4; i++)
                {
                    var point = tip + axis*Random(10,20) + across*(i*6.25f);
                    if (!space.Free(point) || route.Nearest(point.x,point.z).distance < 28) continue;
                    Tree(point,Random(13,19),false);
                }
            }
            foreach (var pair in patches)
            {
                var (near,far) = pair.Value;
                var cell = new GameObject("TownDrive.Stand");
                cell.transform.SetParent(mapRoot,false);
                var group = cell.AddComponent<LODGroup>();
                var levels = new List<LOD> { new LOD(.087f, new[] { Layer(cell.transform,near,true) }) };
                if (far.Count > 0) levels.Add(new LOD(.027f, new[] { Layer(cell.transform,far,false) }));
                group.SetLODs(levels.ToArray());
                group.localReferencePoint = new Vector3((pair.Key.x+.5f)*88,4,(pair.Key.y+.5f)*88);
                group.size = 10;
            }
            Debug.Log($"Town Drive planting | {trees} trees, {gardens} shrubs, {patches.Count} patches, {shelters} shelters, {hydrants} hydrants, {avenues} side street groups");
        }
    }
}
