using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    internal static class SidewalkStreet
    {
        public static bool Active;
        public static bool Original;
        static readonly List<Vector3> path = new List<Vector3>();
        static readonly List<float> distance = new List<float>();
        public static float Length => distance[distance.Count - 1];

        public static void Register(MeshFilter filter, Vector3[] v, int n)
        {
            if (!Active || filter.name != "drive.chunk.0.sidewalk.-1.1") return;
            path.Clear();
            distance.Clear();
            for (int k=0;k<n;k++)
            {
                int i = v[0].x < v[n-1].x ? n-1-k : k;
                var p = (v[i] + v[i+n])*.5f;
                if(k>0 && Vector3.Distance(path[path.Count-1],p)<.001f)continue;
                distance.Add(path.Count==0 ? 0 : Length+Vector3.Distance(path[path.Count-1],p));
                path.Add(p);
            }
            Debug.Log($"SIDEWALK pavement {path[0]} to {path[path.Count-1]} length {Length}");
        }

        public static Vector3 Spine(float s)
        {
            int i = distance.BinarySearch(s);
            if (i >= 0) return path[i];
            i = Mathf.Clamp(~i,1,path.Count-1);
            return Vector3.LerpUnclamped(path[i-1],path[i],(s-distance[i-1])/(distance[i]-distance[i-1]));
        }

        public static Vector3 Along(float s) => (Spine(s+.7f)-Spine(s-.7f)).normalized;
        public static Vector3 Ground(float s,float lateral)
        {
            Vector3 p = Spine(s) + Vector3.Cross(Vector3.up, Along(s))*lateral;
            if (lateral > 1)
                p.y = lateral > 4.2f ? .014f : lateral > 3.96f ? .15f :
                    Mathf.Lerp(.08f,.025f,Mathf.InverseLerp(1,1.55f,lateral));
            if(lateral>1 && lateral<4.2f && s>16)
            {
                foreach(var ramp in ramps)
                {
                    // Test the driveway and walk at the house on the active path.
                    if(ramp.lot.position.x < -80 || ramp.lot.position.x > -40)continue;
                    var q=Quaternion.Inverse(ramp.lot.rotation)*(p-ramp.lot.position);
                    if(Mathf.Abs(q.x-ramp.x)>ramp.radius)continue;
                    float height=Mathf.Lerp(.117f,.036f,Mathf.InverseLerp(ramp.near,ramp.far-.24f,-q.z));
                    if(lateral<3.96f||ramp.radius>1)p.y=height;
                }
            }
            return p;
        }

        public static float Level(Vector3 point,float s)
        {
            float u=Vector3.Dot(point-Spine(s),Vector3.Cross(Vector3.up,Along(s)));
            return Ground(s,u).y;
        }

        static bool Selected(Transform lot)
        {
            string id = lot.name;
            return Active && !Original && id.StartsWith("TownDrive.House.0",StringComparison.Ordinal)
                && id.Length>18 && id[16]=='0' && id[17]>='0' && id[17]<='5';
        }

        public static Vector2 ApronUV(Transform lot, Vector3 p, float x, float depth)
        {
            if(!Selected(lot))return new Vector2(x,depth)*.29f;
            var q=lot.TransformPoint(p);
            return new Vector2(q.x,q.z)*.5f;
        }

        // Only change the visual pavement. Follow the measured road edge in
        // the original lot frame rather than extruding a constant length.
        static readonly List<(Vector3 a,Vector3 b)> edges = new List<(Vector3,Vector3)>();
        static readonly List<(Transform lot,float x,float radius,float near,float far)> ramps = new List<(Transform,float,float,float,float)>();
        public static void Road(MeshFilter strip)
        {
            if(!Active || Original || !(strip.name=="drive.chunk.0.road.0" || strip.name=="drive.chunk.1.road.0"))return;
            var v=strip.sharedMesh.vertices;
            int n=v.Length/4;
            if(n<2||Mathf.Abs((v[0]-v[n]).magnitude-7)>.1f)return;
            for(int i=1;i<n;i++)
                for(int j=0;j<=n;j+=n)edges.Add((v[i+j-1],v[i+j]));
        }

        public static bool Apron(Transform lot, float x, float radius,
            Func<float,float,float,Vector3> point, Action<Vector3,Vector3,Vector3,Vector3,bool,bool> slab)
        {
            if(!Selected(lot))return false;
            var inv = Quaternion.Inverse(lot.rotation);
            float AtEdge(float u)
            {
                var from=point(u,0,0);
                float closest=100;
                foreach(var edge in edges)
                {
                    var a=inv*(edge.a-from);
                    var b=inv*(edge.b-from);
                    if(a.x*b.x>0 || Mathf.Abs(b.x-a.x)<.001f)continue;
                    float d=-Mathf.Lerp(a.z,b.z,-a.x/(b.x-a.x));
                    if(d>5.75f)closest=Mathf.Min(closest,d);
                }
                return closest;
            }
            float left=AtEdge(x-radius),right=AtEdge(x+radius);
            if(left>13 || right>13)return false;
            float near=TownDriveLawn.CrossingStart;
            const float flat=6.08f, top=.117f;
            if (Mathf.Min(left,right)<flat+.35f)return false;
            ramps.Add((lot,x,radius,flat+lot.localScale.z*6.125f,(left+right)*.5f+lot.localScale.z*6.125f));
            int count=radius>1?12:3;
            for(int i=0;i<count;i++)
            {
                float a=x-radius+2*radius*i/count,b=x-radius+2*radius*(i+1)/count;
                float f=AtEdge(a),g=AtEdge(b);
                if(f>13)f=Mathf.Lerp(left,right,(float)i/count);
                if(g>13)g=Mathf.Lerp(left,right,(float)(i+1)/count);
                void Face(float l,float r,float nextL,float nextR,float y0,float y1)
                {
                    var p=point(a,l,y0); var q=point(b,r,y0);
                    var u=point(a,nextL,y1); var v=point(b,nextR,y1);
                    slab(p,q,u,v,i==0,i==count-1);
                }
                Face(near,near,flat,flat,top,top);
                Face(flat,flat,f-.24f,g-.24f,top,.036f);
                Face(f-.24f,g-.24f,f+.09f,g+.09f,.036f,.013f);
            }
            return true;
        }

        // Project the existing PALMETTO wear layer along the measured ribbon,
        // preserving lane markings, imported UVs and surface geometry underneath.
        public static Mesh WheelPaths()
        {
            var v=new List<Vector3>();
            var uv=new List<Vector4>();
            var triangles=new List<int>();
            float station=0;
            for(int i=0;i+1<edges.Count;i+=2)
            {
                var a=edges[i];var b=edges[i+1];
                var center=(a.a+b.a+a.b+b.b)*.25f;
                float length=((a.b+b.b-a.a-b.a)*.5f).magnitude;
                if(length<.01f || length>6 || Mathf.Abs((a.a-b.a).magnitude-7)>.06f ||
                    Mathf.Abs((a.b-b.b).magnitude-7)>.06f || center.x < -148 || center.x > -15)continue;
                void Pair(Vector3 left,Vector3 right)
                {
                    v.Add(left+Vector3.up*.005f);
                    v.Add(right+Vector3.up*.005f);
                    uv.Add(new Vector4(-3.5f,station,3.5f,3.5f));
                    uv.Add(new Vector4( 3.5f,station,3.5f,3.5f));
                }
                int j=v.Count;
                Pair(a.a,b.a);
                station+=length;
                Pair(a.b,b.b);
                triangles.AddRange(new[]{j,j+2,j+3,j,j+3,j+1});
            }
            if(v.Count==0)return null;
            var mesh=new Mesh {name="SIDEWALK wheel paths"};
            mesh.SetVertices(v);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            mesh.UploadMeshData(true);
            Debug.Log($"SIDEWALK weathered surface {station:F1} m");
            return mesh;
        }

        static bool InWalkArea(Bounds b) => b.center.x>=-145 && b.center.x<=-12 && b.center.z>=-67 && b.center.z<=-22;
        static void LowerCurb(MeshFilter filter)
        {
            // Leave the road and all colliders alone. Depress only the lip at
            // the measured width of a vehicle entrance, with a sloped wing.
            var v=filter.sharedMesh.vertices;
            bool edit=false;
            foreach(var ramp in ramps)
            {
                if(ramp.radius<1)continue;
                var inv=Quaternion.Inverse(ramp.lot.rotation);
                for(int i=0;i<v.Length;i++)
                {
                    if(v[i].y<.149f)continue;
                    var p=inv*(v[i]-ramp.lot.position);
                    if(Mathf.Abs(p.z+ramp.far)>1)continue;
                    float along=Mathf.Abs(p.x-ramp.x);
                    if(along>ramp.radius+1.45f)continue;
                    v[i].y=Mathf.Lerp(.024f,.15f,Mathf.InverseLerp(ramp.radius+.06f,ramp.radius+1.45f,along));
                    edit=true;
                }
            }
            if(!edit)return;
            var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);
            mesh.vertices=v;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            filter.sharedMesh=mesh;
        }

        static void ClearFence(MeshFilter filter)
        {
            // Identify only the stale white 3 m post/rail boxes in the
            // imported batch. VERANDA already places the replacement bays.
            var mesh=filter.sharedMesh;
            if(!mesh.isReadable || mesh.subMeshCount!=1 || mesh.vertexCount!=4392)return;
            var v=mesh.vertices;
            var duplicate=new bool[v.Length];
            int bars=0;
            for(int i=0;i+23<v.Length;i+=24)
            {
                var b=new Bounds(v[i],Vector3.zero);
                for(int k=1;k<24;k++)b.Encapsulate(v[i+k]);
                var p=b.center;
                if(p.z < -246 || p.z > -192 || Mathf.Abs(p.x+135.547f-.03427f*(p.z+205.128f))>.02f)continue;
                if(b.size.x>.23f || b.size.y>1.45f || b.size.z>3.16f)continue;
                for(int j=0;j<24;j++)duplicate[i+j]=true;
                bars++;
            }
            if(bars!=45) {Debug.LogWarning("SIDEWALK unrecognized gate "+bars);return;}
            var kept=new List<int>();
            int[] ix=mesh.triangles;
            for(int i=0;i<ix.Length;i+=3)
                if(!duplicate[ix[i]] || !duplicate[ix[i+1]] || !duplicate[ix[i+2]])
                {kept.Add(ix[i]);kept.Add(ix[i+1]);kept.Add(ix[i+2]);}
            var copy=UnityEngine.Object.Instantiate(mesh);
            copy.SetTriangles(kept,0);
            filter.sharedMesh=copy;
            Debug.Log("SIDEWALK removed duplicate gate pieces "+bars);
        }

        // Keep fine pores in the original concrete scan, compress the brown
        // low-frequency blotches and restore the pale aggregate of a sunlit walk.
        static Material Concrete(Material source)
        {
            var copy = new Material(source){name="SIDEWALK brushed concrete"};
            var map=source.GetTexture("baseColorTexture");
            if(!map)return copy;
            int size=Mathf.Min(1024,map.width);
            var target=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var active=RenderTexture.active;
            var read=new Texture2D(size,size,TextureFormat.RGBA32,true,false);
            try {
                Graphics.Blit(map,target);
                RenderTexture.active=target;
                read.ReadPixels(new Rect(0,0,size,size),0,0,false);
            } finally {RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);}
            var bytes=read.GetPixels32();
            float mean=0;
            foreach(var p in bytes)mean+=p.g/(float)bytes.Length;
            for(int i=0;i<bytes.Length;i++)
            {
                var p=bytes[i];
                float grey=Mathf.Clamp(175+.37f*(p.g-mean),90,218);
                bytes[i]=new Color32((byte)(grey+4),(byte)(grey+2),(byte)(grey-2),p.a);
            }
            read.SetPixels32(bytes);
            read.anisoLevel=8;read.filterMode=FilterMode.Trilinear;read.Apply(true,true);
            copy.SetTexture("baseColorTexture",read);
            if(copy.HasProperty("normalTextureScale"))copy.SetFloat("normalTextureScale",.46f);
            return copy;
        }

        public static void Apply()
        {
            Material concrete=null,road=null;
            foreach(var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(!filter.sharedMesh || !filter.TryGetComponent(out MeshRenderer renderer))continue;
                string id=filter.name;
                if(id=="drive.home.authored.drive.pbr.paint-white")ClearFence(filter);
                if(!InWalkArea(renderer.bounds))continue;
                if(id.StartsWith("drive.chunk.") && id.Contains(".curb") && filter.sharedMesh.isReadable)LowerCurb(filter);
                var materials=renderer.sharedMaterials;
                if(materials.Length==0||!materials[0])continue;
                if(materials[0].name=="drive.pbr.concrete.surface-art")
                {
                    if(!concrete)concrete=Concrete(materials[0]);
                    materials[0]=concrete;
                    renderer.sharedMaterials=materials;
                }
                if(materials[0].name=="drive.pbr.asphalt.surface-art.after-rain")
                {
                    if(!road)
                    {
                        road=new Material(materials[0]);
                        road.SetColor("baseColorFactor",road.GetColor("baseColorFactor")*1.94f);
                        road.SetFloat("roughnessFactor",.84f);
                        Debug.Log("SIDEWALK wet aggregate on "+id);
                    }
                    if(materials.Length>1 && materials[1] && materials[1].HasProperty("_RoadContrast"))
                    {
                        materials[1]=new Material(materials[1]);
                        materials[1].SetFloat("_RoadContrast",.68f);
                    }
                    materials[0]=road;renderer.sharedMaterials=materials;
                }
            }
            var sun=RenderSettings.sun;
            if(sun)
            {
                sun.transform.rotation=Quaternion.Euler(32,136,0);
                sun.color=new Color(1,.905f,.78f);
                sun.shadows=LightShadows.Soft;
                sun.shadowStrength=.82f;
                sun.intensity=1.77f;
            }
            RenderSettings.ambientSkyColor=new Color(.59f,.675f,.79f);
            RenderSettings.ambientEquatorColor=new Color(.48f,.49f,.51f);
            RenderSettings.ambientGroundColor=new Color(.37f,.32f,.255f);
            Debug.Log($"SIDEWALK edges={edges.Count} junctions={ramps.Count} concrete={concrete!=null}");
        }
    }
}
