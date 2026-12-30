using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed partial class TownDriveLawn
    {
        // Keep the drawn details clear of paving, letterboxes and the existing
        // planted beds. The floor, navigation and all collisions stay unchanged.
        void Plant(Transform host, Transform lots, Transform map, DriveRoute route)
        {
            var brush = new Brush();
            if (lots) PlantLawns(host, lots, brush);
            if (route.Data.id == "town-drive-v1") PlantShortRoute(host, route, brush);
            else if (map) PlantMapped(host, map, brush);
        }

        void PlantLawns(Transform host, Transform lots, Brush brush)
        {
            foreach (Transform lot in lots)
            {
                if (!lot.gameObject.activeInHierarchy || !lot.name.StartsWith("TownDrive.House.", StringComparison.Ordinal))
                    continue;
                var size = lot.localScale;
                float width = 15.65f*size.x, front = 6.125f*size.z;
                if (width < 14 || width > 17 || front < 5.6f || front > 6.6f) continue;
                Vector3 origin = lot.position + lot.rotation * new Vector3(0,.18f-lot.position.y,-front-2);
                graded.TryGetValue(lot, out var plot);
                float Floor(float u, float f) => plot == null ? 0 : plot.Height(u,f)-.18f;
                int seed = Mathf.RoundToInt(origin.x * 123 + origin.z * 853);
                brush.Reset(seed);
                for (int k = 0; k < 540; k++)
                {
                    float u = brush.Between(-9.91f,9.91f), f = brush.Between(-.12f,4.18f);
                    bool nearWalk = Mathf.Abs(u + .29f*width) < .86f;
                    if (nearWalk || (f < 3.39f && u > -.29f*width - 3.07f && u < -.29f*width + 3.07f)
                        || (f < 3.48f && f > 1.32f && (Mathf.Abs(u+.43f*width)<1.44f || Mathf.Abs(u+.02f*width)<2.49f))
                        || (f < 1.52f && u > -2.86f && u < .27f*width+3)
                        || Mathf.Abs(u-.27f*width) < 3.04f) continue;
                    if (plot != null && (f > plot.Border(u)-.09f || Mathf.Abs(u)>9.55f || f<.01f)) continue;
                    var point = new Vector3(u,Floor(u,f),2-f);
                    brush.Tuft(point, brush.Between(.026f,.066f), 4);
                    if (k % 29 == 0) brush.Leaf(point);
                }
                // Follow the actual curve and keep the roots in the sloping bank.
                for (int k = 0; k < 280; k++)
                {
                    float u = brush.Between(-9.95f,9.95f);
                    if (Mathf.Abs(u+.29f*width) < .87f || Mathf.Abs(u-.27f*width) < 3.04f) continue;
                    if (plot != null && Mathf.Abs(u) > 9.55f) continue;
                    float f = (plot == null ? 4.25f : Mathf.Min(plot.Border(u),3.82f)) - brush.Between(.08f,.17f);
                    var point = new Vector3(u,Floor(u,f),2-f);
                    brush.Tuft(point,brush.Between(.027f,.063f),5);
                }
                // A few broad groundcover leaves among the dark mulch, set
                // back from each path. Don't plant through the porch apron.
                int count = (int)brush.Between(5,11);
                bool flower = brush.Between(0,1) > .27f;
                Color petals = Color.Lerp(new Color(.86f,.145f,.044f), new Color(.96f,.80f,.50f),brush.Between(0,1));
                for (int k=0;k<count;k++)
                {
                    var p = new Vector3(-.02f*width+brush.Between(-.98f,.86f),0,brush.Between(-1.05f,.27f));
                    brush.Rosette(p);
                    brush.Pool(p,.35f,.30f,128);
                    if (flower && k%2 == 0) brush.Blossoms(p,petals);
                }
                Create(host, brush, origin, lot.rotation, "Lawn border");
            }
        }

        // Mapped mailboxes and hydrants already have their own site checks.
        // Follow those exact placements, on the y=0 plane, in local batches.
        void PlantMapped(Transform host, Transform map, Brush brush)
        {
            var grid = new Dictionary<Vector2Int,List<Vector3>>();
            foreach (Transform root in map)
            {
                if (root.name != "TownDrive.Tripo.hydrant" && root.name != "TownDrive.Tripo.mailbox") continue;
                Vector3 p = root.position;
                if (!root.gameObject.activeInHierarchy || Mathf.Abs(p.y) > .001f) continue;
                var key = new Vector2Int(Mathf.FloorToInt(p.x/32), Mathf.FloorToInt(p.z/32));
                if (!grid.TryGetValue(key, out var cell))
                    grid[key] = cell = new List<Vector3>();
                cell.Add(p);
            }
            foreach (var cell in grid)
            {
                brush.Reset(cell.Key.x * 137 + cell.Key.y * 301);
                Vector3 origin = cell.Value[0];
                foreach (var p in cell.Value) brush.Footing(p-origin,.093f);
                Create(host,brush,origin,Quaternion.identity,"Grass at street fixtures");
            }
        }

        // The short residential loop has a separate verge at 25 mm.
        void PlantShortRoute(Transform host, DriveRoute route, Brush brush)
        {
            for (int m = 0; m < Mathf.Min(390f,(float)route.Length-12); m += 12)
            for (int side=-1;side<=1;side+=2)
            {
                var sample = route.PointAtDistance(m+6);
                float width = (float)DriveRoute.RoadHalfWidth(route.Data.sections[sample.sectionIndex]);
                var origin = new Vector3((float)sample.x,.025f,(float)sample.z);
                var heading = Quaternion.Euler(0,(float)sample.yaw*Mathf.Rad2Deg,0);
                origin += heading*Vector3.right * (side*(width+1.72f));
                brush.Reset(37114 + m*3 + side);
                for (int k=0;k<294;k++)
                {
                    double s=m+brush.Between(.03f,11.97f);
                    var p=route.PointAtDistance(s);
                    if (p.sectionIndex!=sample.sectionIndex || Math.Abs(Math.Sin(p.yaw-sample.yaw))>.14) continue;
                    float u=brush.Between(.35f,3.1f);
                    if (k%2==0) u=k%4==0?brush.Between(.34f,.48f):brush.Between(2.95f,3.1f);
                    Vector3 point=new Vector3((float)p.x,.025f,(float)p.z)-origin+
                        new Vector3((float)Math.Cos(p.yaw),0,-(float)Math.Sin(p.yaw))*(side*(width+u));
                    if (banks > 0) point.y += VergeHeight(5.2f-u) - .025f;
                    brush.Tuft(point,brush.Between(.021f,.045f),5);
                    if (k%33==0) brush.Leaf(point);
                }
                // Reuse the exact street furniture stations and offset.
                foreach (int mark in Fixtures)
                {
                    int s = Math.Abs(mark);
                    if (Math.Sign(mark)!=side || s<m || s>=m+12) continue;
                    var p = route.PointAtDistance(s);
                    float offset = (float)DriveRoute.RoadHalfWidth(route.Data.sections[p.sectionIndex])+1.36f;
                    var at = new Vector3((float)p.x,.025f,(float)p.z) - origin +
                        new Vector3((float)Math.Cos(p.yaw),0,-(float)Math.Sin(p.yaw))*(side*offset);
                    brush.Footing(at,.067f);
                }
                Create(host,brush,origin,Quaternion.identity,"Curb grass");
            }
        }

        static readonly int[] Fixtures = { -58,64,-68,131,-132,240,-303,351 };

        void Create(Transform host, Brush brush, Vector3 origin, Quaternion rotation, string name)
        {
            if (brush.points.Count == 0) return;
            ++cells;
            bool shadow = contact && brush.shadow.Count > 0;
            var mesh = Keep(new Mesh { name = name, subMeshCount = shadow ? 2 : 1 });
            mesh.SetVertices(brush.points);
            mesh.SetNormals(brush.normals);
            mesh.SetColors(brush.colors);
            mesh.SetUVs(0,brush.uv);
            mesh.SetTriangles(brush.faces,0);
            if (shadow) mesh.SetTriangles(brush.shadow,1);
            mesh.UploadMeshData(true);
            triangles += (brush.faces.Count+brush.shadow.Count)/3;
            var go=Keep(new GameObject(name));
            go.transform.SetParent(host,false);
            go.transform.SetPositionAndRotation(origin,rotation);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            if (shadow) renderer.sharedMaterials = new[] { detail, contact };
            else renderer.sharedMaterial=detail;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            var lod=go.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.24f,new Renderer[]{renderer})});
            lod.RecalculateBounds();
            lod.size = Mathf.Clamp(lod.size,8,16);
        }

        sealed class Brush
        {
            public readonly List<Vector3> points = new List<Vector3>(6000), normals = new List<Vector3>(6000);
            public readonly List<Vector2> uv = new List<Vector2>(6000);
            public readonly List<Color32> colors = new List<Color32>(6000);
            public readonly List<int> faces = new List<int>(9000), shadow = new List<int>(64);
            uint state;
            public void Reset(int seed)
            {
                state = unchecked((uint)seed);
                points.Clear(); normals.Clear(); uv.Clear(); shadow.Clear(); colors.Clear(); faces.Clear();
            }
            public float Between(float a,float b)
            {
                state=unchecked(state*1664525u+1013904223u);
                return a+(b-a)*((state>>8)/16777216f);
            }
            void Point(Vector3 p, Vector3 n, Color c)
            {
                points.Add(p); normals.Add(n); colors.Add(c);
                uv.Add(Vector2.zero);
            }
            static Vector3 Direction(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            public void Tuft(Vector3 centre,float h,int count)
            {
                float angle = Between(0,6.28f);
                Color tint = Color.Lerp(new Color(.054f,.136f,.022f),new Color(.24f,.305f,.061f),Between(0,1));
                for (int i=0;i<count;i++)
                {
                    int start=points.Count;
                    var dir=Direction(angle+i*2.4f);
                    var side=Vector3.Cross(dir,Vector3.up)*Between(.0035f,.007f);
                    var root=centre+dir*Between(0,.036f)-Vector3.up*.003f;
                    var tip=root+dir*h*Between(.2f,.8f)+Vector3.up*h*Between(.72f,1);
                    var n=(Vector3.up+dir*.6f).normalized;
                    Point(root+side,n,tint*.31f);
                    Point(root-side,n,tint*.38f);
                    Point(tip,n,tint*1.35f);
                    faces.Add(start); faces.Add(start+1); faces.Add(start+2);
                }
            }
            public void Footing(Vector3 at, float tallest)
            {
                Pool(at,.39f,.39f,130);
                float phase=Between(0,6.28f);
                for (int j=0;j<63;j++)
                {
                    var dir=Direction(j*2.4f+phase);
                    Tuft(at+dir*Between(.14f,.37f),Between(.037f,tallest),5);
                }
                for (int i=0;i<4;i++)
                    Leaf(at+Direction(i*2.1f+phase)*Between(.27f,.52f));
            }

            public void Pool(Vector3 p,float rx,float rz,byte alpha)
            {
                int k=points.Count;
                for(int j=0;j<4;j++)
                {
                    var st = new Vector2(j==0 || j==3 ? -1:1,j<2?-1:1);
                    points.Add(p+new Vector3(rx*st.x,.003f,rz*st.y));
                    normals.Add(Vector3.up);
                    colors.Add(new Color32(0,0,0,alpha));
                    uv.Add(st);
                }
                shadow.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Blossoms(Vector3 p,Color petals)
            {
                for (int i=0;i<3;i++)
                {
                    Vector3 basePoint=p+Direction(i*2.4f)*Between(.03f,.12f);
                    Vector3 head=basePoint+Vector3.up*Between(.16f,.28f);
                    int k=points.Count;
                    var green=new Color(.07f,.14f,.03f);
                    Point(basePoint+Vector3.right*.004f,Vector3.up,green);
                    Point(basePoint-Vector3.right*.004f,Vector3.up,green);
                    Point(head,Vector3.up,green);
                    faces.Add(k); faces.Add(k+1); faces.Add(k+2);
                    for(int j=0;j<5;j++)
                        Frond(head,Direction(j*1.2566f+i),.033f,.013f,Between(.009f,.021f),petals);
                }
            }
            void Frond(Vector3 p,Vector3 dir,float length,float width,float rise,Color paint)
            {
                int k=points.Count;
                Vector3 n=Vector3.up;
                var side=Vector3.Cross(dir,n)*width;
                Vector3 knee=p+dir*(length*.54f)+n*rise;
                Point(p,n,paint*.33f);
                Point(knee+side,(n+side.normalized*.46f).normalized,paint*.86f);
                Point(knee+n*width*.36f,n,paint*1.2f);
                Point(knee-side,(n-side.normalized*.46f).normalized,paint);
                Point(p+dir*length+n*rise*.72f,n,paint*1.07f);
                faces.AddRange(new[]{k,k+1,k+2,k,k+2,k+3,k+1,k+4,k+2,k+2,k+4,k+3});
            }
            public void Leaf(Vector3 p)
            {
                Frond(p+Vector3.up*.003f,Direction(Between(0,6.28f)),Between(.065f,.115f),.019f,.01f,
                    Color.Lerp(new Color(.135f,.06f,.012f),new Color(.44f,.26f,.053f),Between(0,1)));
            }
            public void Rosette(Vector3 p)
            {
                Color tint=Color.Lerp(new Color(.035f,.125f,.042f),new Color(.19f,.295f,.073f),Between(0,1));
                for(int k=0;k<13;k++)
                {
                    float radius=Between(.118f,.285f);
                    Frond(p,Direction(k*2.4f),radius,radius*.14f,Between(.09f,.25f),tint);
                }
            }
        }
    }
}
