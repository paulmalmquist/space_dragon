using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    // The exported neighborhood has horizontal, double-sided public walks
    // and raised boxes for individual lots. Work in the original metre frame
    // and replace only the render mesh. Never change an imported mesh asset.
    internal sealed partial class TownDriveLawn
    {
        readonly Dictionary<MeshFilter, Mesh> originals = new Dictionary<MeshFilter, Mesh>();
        readonly Dictionary<Transform, Frontage> graded = new Dictionary<Transform, Frontage>();
        public bool HasGrade(Transform lot) => graded.ContainsKey(lot);
        int walks, banks, overlaps, beds;

        static bool Editable(MeshFilter filter)
        {
            if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable ||
                filter.sharedMesh.subMeshCount != 1 || !filter.gameObject.activeInHierarchy) return false;
            var t = filter.transform;
            return t.position.sqrMagnitude < .000001f && (t.lossyScale - Vector3.one).sqrMagnitude < .000001f &&
                Quaternion.Angle(t.rotation, Quaternion.identity) < .01f &&
                filter.TryGetComponent(out MeshRenderer renderer) && !renderer.isPartOfStaticBatch;
        }

        void Grade(Transform host, Transform lots, bool shortDrive)
        {
            var streets = new List<MeshFilter>();
            var strips = new List<MeshFilter>();
            var yards = new List<MeshFilter>();
            foreach (var root in host.gameObject.scene.GetRootGameObjects())
            {
                if (root.name != "TownDrive.World") continue;
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    string name = filter.name;
                    if (shortDrive && name.StartsWith("drive.home.context.", StringComparison.Ordinal) &&
                        name.EndsWith(".6", StringComparison.Ordinal) && Editable(filter))
                        streets.Add(filter);
                    if (shortDrive && name.StartsWith("drive.chunk.", StringComparison.Ordinal) &&
                        (name.Contains(".sidewalk.") || name.Contains(".verge.")) && Editable(filter))
                        strips.Add(filter);
                    if (name == "drive.development.-100.20.false" && Editable(filter))
                        yards.Add(filter);
                }
            }

            var parcels = new List<Frontage>();
            if (lots)
                foreach (Transform lot in lots)
                    if (lot.gameObject.activeInHierarchy && lot.name.StartsWith("TownDrive.House.", StringComparison.Ordinal))
                        parcels.Add(new Frontage(lot));
            foreach (var strip in strips) GradeRibbon(strip, parcels);
            foreach (var street in streets)
            {
                // The side streets include circular returns. Find the first
                // asphalt under each private approach in its local frame.
                var bounds = street.sharedMesh.bounds;
                var points = street.sharedMesh.vertices;
                var indices = street.sharedMesh.triangles;
                foreach (var plot in parcels)
                    if (bounds.SqrDistance(plot.lot.position) < 28*28)
                        plot.TraceStreet(points,indices);
            }
            foreach (var yard in yards) GradeYards(yard, parcels);
            Debug.Log($"Town Drive | Grade {graded.Count} lots, {walks} walks, {banks} verge strips, {overlaps} duplicate faces removed, {beds} bed batches trimmed");
        }

        // SurfaceArt emits two longitudinal rows, followed by their reverse
        // faces. A different topology stays untouched. Preserve every station,
        // including breaks in the ribbon at driveways and intersections.
        void GradeRibbon(MeshFilter filter, List<Frontage> parcels)
        {
            var mesh = filter.sharedMesh;
            var v = mesh.vertices;
            int n = v.Length / 4;
            if (n < 2 || n * 4 != v.Length || mesh.GetIndexCount(0) != (n-1)*12) return;
            bool walk = filter.name.Contains(".sidewalk.");
            float height = walk ? WalkTop : .025f;
            for (int i = 0; i < n; i++)
            {
                float width = (v[i+n]-v[i]).magnitude;
                if (Mathf.Abs(v[i].y-height) > .001f || Mathf.Abs(v[i+n].y-height) > .001f ||
                    (walk ? Mathf.Abs(width-2f) > .015f : Mathf.Abs(width-5.2f) > .015f) ||
                    v[i] != v[2*n+i] || v[n+i] != v[3*n+i]) return;
            }

            var surface = new GroundMesh(walk ? 2 : 2.51f);
            bool reverse = filter.name.Contains(".verge.1.");
            for (int i = 1; i < n; ++i)
            {
                Vector3 a = v[i-1], b = v[i-1+n], c = v[i], d = v[i+n];
                if (walk)
                {
                    surface.Slab(a,b,c,d,i == 1,i == n-1);
                    foreach (var lot in parcels)
                    {
                        lot.Crossing(a,c);
                        lot.Crossing(b,d);
                    }
                }
                else
                {
                    // The first two metres lie under the public walk. Raise
                    // the last handspan of sod towards the exposed concrete.
                    // The left bank runs house to street and the right
                    // runs street to house. Sample both from the walk.
                    if (reverse) { (a,b) = (b,a); (c,d) = (d,c); }
                    Vector3 In(Vector3 p, Vector3 q, float u) =>
                        Vector3.MoveTowards(p,q,u) + Vector3.up * (VergeHeight(u) - .025f);
                    Vector3 e = In(a,b,2), f = In(c,d,2);
                    Vector3 g = In(a,b,2.55f), h = In(c,d,2.55f);
                    surface.Quad(a,e,c,f);
                    surface.Quad(e,g,f,h);
                    surface.Quad(g,b,h,d);
                }
            }
            if (walk) walks++; else banks++;
            ReplaceGround(filter, surface);
        }

        // Verify each old turf pad and all three concrete boxes in its batch.
        // Matching corners also isolates the house from nearby rotated lots.
        void GradeYards(MeshFilter grass, List<Frontage> parcels)
        {
            var node = grass.transform.parent.Find("drive.development.-100.12.false");
            if (!node || !node.TryGetComponent(out MeshFilter concrete) || !Editable(concrete)) return;
            var pads = grass.sharedMesh.vertices;
            var slabs = concrete.sharedMesh.vertices;
            var batch = new List<Frontage>();
            foreach (var plot in parcels)
                if (!graded.ContainsKey(plot.lot) && plot.Matches(pads,slabs)) batch.Add(plot);
            if (batch.Count == 0 || batch.Count*24 != pads.Length || batch.Count*72 != slabs.Length) return;

            var turfMesh = new GroundMesh(2.51f);
            var pavement = new GroundMesh(2f);
            foreach (var plot in batch)
            {
                plot.Build(turfMesh,pavement);
                graded.Add(plot.lot,plot);
            }
            // The far skyline mesh includes occasional end caps from the
            // original sidewalk and drive. Only drop faces with all three
            // corners in the old paving or lawn from this exact batch.
            var parent = grass.transform.parent;
            var proxy = parent.Find("drive.development.-100.distant-proxy");
            if (proxy && proxy.TryGetComponent(out MeshFilter far) && Editable(far))
                TrimProxy(far,pads,slabs);
            var mulch = parent.Find("drive.development.-100.52.false");
            if (mulch && mulch.TryGetComponent(out MeshFilter bed) && Editable(bed))
                TrimBeds(bed,batch);

            ReplaceGround(grass,turfMesh);
            ReplaceGround(concrete,pavement);
        }

        void TrimProxy(MeshFilter filter, Vector3[] pads, Vector3[] slabs)
        {
            var old = filter.sharedMesh;
            var points = old.vertices;
            var faces = old.triangles;
            var original = new HashSet<Vector3>(pads);
            original.UnionWith(slabs);
            var keep = new List<int>(faces.Length);
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i+1], c = faces[i+2];
                if (original.Contains(points[a]) && original.Contains(points[b]) && original.Contains(points[c]))
                {
                    overlaps++;
                    continue;
                }
                keep.Add(a); keep.Add(b); keep.Add(c);
            }
            if (keep.Count == faces.Length) return;
            var copy = Keep(UnityEngine.Object.Instantiate(old));
            copy.SetTriangles(keep,0);
            copy.UploadMeshData(true);
            originals.Add(filter,old);
            filter.sharedMesh = copy;
        }

        void TrimBeds(MeshFilter filter, List<Frontage> batch)
        {
            var old = filter.sharedMesh;
            var points = old.vertices;
            if (points.Length != batch.Count*48) return;
            foreach (var lot in batch)
                if (!lot.ClearDriveway(points)) return;
            var copy = Keep(UnityEngine.Object.Instantiate(old));
            copy.vertices = points;
            copy.RecalculateBounds();
            copy.UploadMeshData(true);
            originals.Add(filter,old);
            filter.sharedMesh = copy;
            beds++;
        }

        void ReplaceGround(MeshFilter filter, GroundMesh surface)
        {
            var mesh = Keep(new Mesh { name = filter.sharedMesh.name + ".grade" });
            mesh.SetVertices(surface.vertices);
            mesh.SetUVs(0,surface.uv);
            mesh.SetTriangles(surface.triangles,0);
            mesh.RecalculateNormals();
            if (surface.sod)
            {
                // Keep the shading of the blades upright on the short roll
                // down to the terrain, avoiding a dark border around each lot.
                var normals = mesh.normals;
                for (int i = 0; i < normals.Length; i++)
                    normals[i] = Vector3.Lerp(Vector3.up,normals[i],.18f).normalized;
                mesh.normals = normals;
            }
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            originals.Add(filter,filter.sharedMesh);
            filter.sharedMesh = mesh;
        }

        sealed class Frontage
        {
            public readonly Transform lot;
            readonly Quaternion inverse;
            readonly float front, walk, drive;
            readonly float[] edge = new float[41]; // Every half metre along the lot
            float driveLength, pathLength;
            float driveRoad = float.MaxValue, pathRoad = float.MaxValue;
            bool hasPublicWalk;

            public Frontage(Transform lot)
            {
                this.lot = lot;
                inverse = Quaternion.Inverse(lot.rotation);
                float width = 15.65f*lot.localScale.x;
                front = 6.125f*lot.localScale.z;
                walk = -.29f*width;
                drive = .27f*width;
                Array.Fill(edge,4.25f);
            }

            Vector3 At(float x, float f, float y)
            {
                var point = lot.position + lot.rotation * new Vector3(x,0,-front-f);
                point.y = y;
                return point;
            }

            public void Crossing(Vector3 a, Vector3 b)
            {
                if ((a-lot.position).sqrMagnitude > 24*24) return;
                Vector3 p = inverse*(a-lot.position), q = inverse*(b-lot.position);
                if (Mathf.Abs(p.x-q.x) < .001f) return;
                int start = Mathf.Max(0, Mathf.CeilToInt(20+2*Mathf.Min(p.x,q.x)));
                int last = Mathf.Min(40, Mathf.FloorToInt(20+2*Mathf.Max(p.x,q.x)));
                for (int k = start; k <= last; ++k)
                {
                    float f = -Mathf.Lerp(p.z,q.z,(.5f*k-10-p.x)/(q.x-p.x))-front;
                    if (f > 0 && f < 6) hasPublicWalk = true;
                    if (f > 0) edge[k] = Mathf.Min(edge[k],f);
                }
            }

            public void TraceStreet(Vector3[] points, int[] indices)
            {
                void Scan(Vector3 a, Vector3 b, float x, float half, ref float nearest)
                {
                    float left = Mathf.Max(x-half,Mathf.Min(a.x,b.x));
                    float right = Mathf.Min(x+half,Mathf.Max(a.x,b.x));
                    if (left > right) return;
                    float AtEdge(float u) => -front-Mathf.Lerp(a.z,b.z,Mathf.InverseLerp(a.x,b.x,u));
                    float start = Mathf.Min(AtEdge(left),AtEdge(right));
                    if (start > CrossingStart) nearest = Mathf.Min(nearest,start);
                }
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = inverse*(points[indices[i+2]]-lot.position);
                    for (int j = 0; j < 3; j++)
                    {
                        Vector3 b = inverse*(points[indices[i+j]]-lot.position);
                        Scan(a,b,walk,.725f,ref pathRoad);
                        Scan(a,b,drive,2.9f,ref driveRoad);
                        a = b;
                    }
                }
            }

            public float Border(float x)
            {
                float index = Mathf.Clamp(20+2*x,0,40);
                int i = Mathf.Min(39,(int)index);
                return Mathf.Lerp(edge[i],edge[i+1],index-i);
            }

            public float Height(float x, float f) => YardHeight(x,f,Border(x));

            public bool Matches(Vector3[] pads, Vector3[] slabs)
            {
                bool Has(Vector3[] points, Vector3 corner)
                {
                    foreach (var p in points) if ((p-corner).sqrMagnitude < .0001f) return true;
                    return false;
                }
                if (!Has(pads,At(-10,4.25f,.18f)) || !Has(pads,At(10,-.25f,.18f))) return false;
                float Length(float x, float halfWidth, float y)
                {
                    foreach (var v in slabs)
                    {
                        if (Mathf.Abs(v.y-y) > .001f) continue;
                        var p = inverse*(v-lot.position);
                        float d = -p.z-front;
                        if (Mathf.Abs(p.x-x+halfWidth) < .01f && d > 4 && d < 18 &&
                            Has(slabs,At(x+halfWidth,d,y))) return d;
                    }
                    return 0;
                }
                driveLength = Length(drive,2.9f,.075f);
                pathLength = Length(walk,.725f,.135f);
                return driveLength > 0 && pathLength > 0 &&
                    Has(slabs,At(walk-2.9f,0,.255f)) && Has(slabs,At(walk+2.9f,3.2f,.255f));
            }

            public bool ClearDriveway(Vector3[] mulch)
            {
                // Match the garden dressing's clipping plane so the original
                // brown underlay cannot project through the sloping drive.
                float oldRight = -.02f * (15.65f*lot.localScale.x) + 2.35f;
                int moved = 0;
                for (int i = 0; i < mulch.Length; i++)
                {
                    var p = inverse*(mulch[i]-lot.position);
                    if (Mathf.Abs(p.x-oldRight) > .01f || Mathf.Abs(-p.z-front-2.4f) > .91f) continue;
                    p.x = drive-3.12f;
                    mulch[i] = lot.position + lot.rotation*p;
                    moved++;
                }
                return moved == 12;
            }

            static readonly float[] Rows = { -.25f,0,PadEnd,1.75f,2.1f,PathBend,3.2f,3.4f,3.8f,4.25f };

            public void Build(GroundMesh grass, GroundMesh concrete)
            {
                Vector3 Sod(float x, float f) => At(x,f,Height(x,f));
                for (int k = 1; k < edge.Length; k++)
                {
                    float x = .5f*k - 10;
                    for (int i = 1; i < Rows.Length; i++)
                        grass.Quad(Sod(x-.5f,Rows[i-1]),Sod(x,Rows[i-1]),
                            Sod(x-.5f,Rows[i]),Sod(x,Rows[i]));
                }

                void Pave(float x, float radius, float f0, float f1, float a, float b)
                {
                    concrete.Slab(At(x-radius,f0,a),At(x+radius,f0,a),
                        At(x-radius,f1,b),At(x+radius,f1,b),true,true);
                }
                // Keep the original pad width by the house. The two planting
                // beds begin at 1.76 m, leaving only the walk between them.
                Pave(walk,2.9f,0,PadEnd,.194f,PadHeight);
                Pave(walk,.725f,PadEnd,PathBend,PadHeight,BendHeight);
                Pave(walk,.725f,PathBend,CrossingStart,BendHeight,CrossingTop);
                Pave(drive,2.9f,0,PadEnd,.193f,DriveHeight);
                Pave(drive,2.9f,PadEnd,CrossingStart,DriveHeight,CrossingTop);
                void Approach(float x, float radius, float length, float road)
                {
                    if (!hasPublicWalk && road < float.MaxValue)
                    {
                        // Secondary roads have a 65 mm path and a lower
                        // street surface. Slip under the asphalt where it
                        // intersects, without moving an endpoint in plan.
                        float toe = Mathf.Min(length,road);
                        float level = Mathf.Min(6.37f,Mathf.Lerp(CrossingStart,toe,.75f));
                        float finish = toe;
                        float height = road <= length ? .014f : .056f;
                        Pave(x,radius,CrossingStart,level,CrossingTop,.057f);
                        Pave(x,radius,level,finish,.057f,height);
                        if (finish < length) Pave(x,radius,finish,length,.014f,.014f);
                        // Flare into the terrain below both long edges. Keep
                        // the turf below the 23 mm road surface at the toe.
                        foreach (int side in new[]{-1,1})
                        {
                            float lip = x + side*radius;
                            float outer = lip + side*.45f;
                            Vector3 A(float f, float h) => At(lip,f,h);
                            Vector3 B(float f) => At(outer,f,-.075f);
                            void Bank(float d0, float d1, float y0, float y1)
                            {
                                grass.Quad(A(d0,y0),B(d0),A(d1,y1),B(d1));
                            }
                            Bank(CrossingStart,level,.089f,.035f);
                            Bank(level,finish,.035f,height-.013f);
                            if (finish < length) Bank(finish,length,.001f,.001f);
                        }
                        return;
                    }
                    float flat = Mathf.Min(length-.45f,5.96f);
                    Pave(x,radius,CrossingStart,flat,CrossingTop,CrossingTop);
                    Pave(x,radius,flat,length,CrossingTop,RoadEnd);
                }
                Approach(drive,2.9f,driveLength,driveRoad);
                Approach(walk,.725f,pathLength,pathRoad);
            }
        }

        // All panels share the original XZ tile projection. A small arris on
        // the concrete catches sunlight. The skirt closes the previously open
        // underside. No separate trim object, draw call or collider.
        sealed class GroundMesh
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
            readonly float scale;
            public readonly bool sod;
            public GroundMesh(float metres) { scale = 1/metres; sod = metres == 2.51f; }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector3 normal = Vector3.Cross(b-a,c-a);
                if (normal.sqrMagnitude < 1e-12f) return;
                // A tight inside bend can fold one side of the ribbon
                // back on itself. Wind each face independently there.
                float second = Vector3.Cross(b-c,d-c).y;
                int n = vertices.Count;
                bool side = Mathf.Abs(normal.y) < .1f * normal.magnitude;
                bool alongX = Mathf.Abs(normal.x) < Mathf.Abs(normal.z);
                void Vertex(Vector3 p)
                {
                    vertices.Add(p);
                    uv.Add((side ? new Vector2(alongX ? p.x : p.z,p.y) : new Vector2(p.x,p.z))*scale);
                }
                Vertex(a); Vertex(b); Vertex(c); Vertex(d);
                void Face(int i, int j, int k, float up)
                {
                    triangles.Add(i);
                    triangles.Add(up < 0 ? k : j);
                    triangles.Add(up < 0 ? j : k);
                }
                Face(n,n+1,n+2,normal.y);
                if (normal.y * second < 0)
                {
                    Vertex(c); Vertex(b); Vertex(d);
                    Face(n+4,n+5,n+6,second);
                }
                else Face(n+2,n+1,n+3,second);
            }

            public void Slab(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool start, bool end)
            {
                Vector3 left = (b-a).normalized, right = (d-c).normalized;
                Vector3 first = a+left*.022f, second = b-left*.022f;
                Vector3 third = c+right*.022f, fourth = d-right*.022f;
                Quad(first,second,third,fourth);
                void Return(Vector3 p,Vector3 q,Vector3 innerP,Vector3 innerQ)
                {
                    var lowerP = Vector3.MoveTowards(p,innerP,.003f)-Vector3.up*.012f;
                    var lowerQ = Vector3.MoveTowards(q,innerQ,.003f)-Vector3.up*.012f;
                    Quad(innerP,innerQ,lowerP,lowerQ);
                    Vector3 Bottom(Vector3 foot)
                    {
                        foot.y = -.078f;
                        return foot;
                    }
                    Quad(lowerP,lowerQ,Bottom(p),Bottom(q));
                }
                Return(a,c,first,third);
                Return(b,d,second,fourth);
                if (start) Cap(first,second,third,fourth);
                if (end) Cap(third,fourth,first,second);
            }

            void Cap(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector3 footA = a+(a-c).normalized*.003f, footB = b+(b-d).normalized*.003f;
                footA.y = footB.y = -.078f;
                Quad(a,b,footA,footB);
            }
        }
    }
}
