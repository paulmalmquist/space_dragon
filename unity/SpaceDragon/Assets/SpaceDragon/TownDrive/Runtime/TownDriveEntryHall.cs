using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>Drop-in replacement for just the sealed exterior batch during
    /// the walk. The garage, yard, road and rest of the district stay live.
    /// One mesh per moving part, shared paint per finish and no colliders.</summary>
    internal sealed class TownDriveEntryHall : IDisposable
    {
        private readonly GameObject hall;
        private readonly Transform closeDetails;
        private readonly Transform hinge;
        private readonly Material clearFinish;
        private readonly Light daylight;
        private readonly Texture2D grain, weave;
        private readonly List<Renderer> shell = new List<Renderer>();
        private readonly Dictionary<int,Material> finishes = new Dictionary<int,Material>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> surfaceUv = new List<Vector2>();
        private readonly Dictionary<int,List<int>> groups = new Dictionary<int,List<int>>();
        private const int Plaster=0xe9d9bd, Linen=0xf5f0e2, Oak=0xa57650, Walnut=0x674434, Brass=0xc49350,
            Pool=0x205056, Shadow=0x31363a, Sand=0xcfb996, Stone=0xb3aca0, Glass=0x557780, Herb=0x557441,
            Sun=0xffc478, Rug=0x436772, Clay=0xb96948, Stucco=0xe8d9bf, Roof=0xb46946;
        private static readonly int[] Corners = {
            0,2,3,1, 4,5,7,6, 0,4,6,2, 1,3,7,5, 0,1,5,4, 2,6,7,3
        };
        public TownDriveEntryHall(Transform host)
        {
            hall = new GameObject("TownDrive.EntryHall");
            hall.transform.SetParent(host, true);
            hall.SetActive(false);
            var scene = host.gameObject.scene;
            foreach (var root in scene.GetRootGameObjects())
            {
                var house = root.transform.Find("TownDrive.Asset.home-neighborhood");
                if (house == null) continue;
                foreach (var renderer in house.GetComponentsInChildren<Renderer>(true))
                    if (renderer.enabled && renderer.name.StartsWith("drive.home.exterior.",StringComparison.Ordinal))
                    {
                        shell.Add(renderer);
                        // Reuse this particular house's scanned finishes, including
                        // their normal and roughness maps. Leave source assets alone.
                        foreach(var m in renderer.sharedMaterials)
                        {
                            if(m==null)continue;
                            int key=m.name.StartsWith("TownDrive.Art.Stucco", StringComparison.Ordinal)?Stucco:
                                m.name.StartsWith("TownDrive.Art.Roof", StringComparison.Ordinal)?Roof:
                                m.name=="drive.pbr.concrete.surface-art"?Stone:0;
                            if(key!=0&&!finishes.ContainsKey(key)) finishes.Add(key,new Material(m));
                        }
                    }
            }
            grain = TownDriveLightPass.Grain(false);
            weave = TownDriveLightPass.Grain(true);
            BuildShell();
            BuildHall();
            BuildCourt();
            Submit(hall);
            hinge = new GameObject("Entry · brass hinge").transform;
            hinge.SetParent(hall.transform, false);
            hinge.localPosition = new Vector3(13.29f,.256f,-10.35f);
            BuildDoor();
            Submit(hinge.gameObject);
            closeDetails = new GameObject("Entry · close detail").transform;
            closeDetails.SetParent(hall.transform, false);
            clearFinish = TownDriveLightPass.FitEntry(closeDetails, hinge, meshes);
            daylight = TownDriveLightPass.EntrySky(closeDetails);
            // A warm overhead practical. Limit its influence to the entry.
            var fixture = new GameObject("Entry · ceiling fixture").AddComponent<Light>();
            fixture.transform.SetParent(closeDetails, false);
            fixture.transform.localPosition = new Vector3(16.25f,2.83f,-10.99f);
            fixture.type = LightType.Point;
            fixture.color = new Color(1,.81f,.61f);
            fixture.intensity = 2.4f;
            fixture.range = 4.9f;
            fixture.shadows = LightShadows.None;
        }

        private void Box(int color,float x,float y,float z,float w,float h,float d,float roll=0,float yaw=0)
        {
            if (!groups.TryGetValue(color,out var indices))
            {
                indices = new List<int>();
                groups.Add(color,indices);
            }
            var rotation = Quaternion.Euler(0,yaw,roll);
            var center = new Vector3(x,y,z);
            for(int f=0;f<24;f+=4)
            {
                int v = vertices.Count;
                for(int j=0;j<4;j++)
                {
                    int c = Corners[f+j];
                    vertices.Add(center + rotation * new Vector3((c&1)==0?-w:w,(c&2)==0?-h:h,(c&4)==0?-d:d) * .5f);
                }
                MapSurface(v,4,color);
                indices.Add(v);indices.Add(v+1);indices.Add(v+2);
                indices.Add(v);indices.Add(v+2);indices.Add(v+3);
            }
        }
        private void MapSurface(int first,int count,int finish)
        {
            // Metre scale matches the UVs on the surrounding neighborhood.
            var a=vertices[first];
            var normal=Vector3.Cross(vertices[first+1]-a,vertices[first+2]-a).normalized;
            var right=Vector3.Cross(Vector3.up,normal);
            if(right.sqrMagnitude<.001f)right=Vector3.right;
            right.Normalize();
            var rise=Vector3.Cross(normal,right);
            float period=finish==Roof?2.5f:2f;
            for(int i=0;i<count;i++)
            {
                var p=vertices[first+i];
                surfaceUv.Add(new Vector2(Vector3.Dot(p,right),Vector3.Dot(p,rise))/period);
            }
        }

        private void RoofFace(Vector3 a,Vector3 b,Vector3 c,Vector3? d=null)
        {
            var triangles=groups[Roof];
            int i=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            if(d.HasValue)
            {
                vertices.Add(d.Value);
                triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
            }
            MapSurface(i,d.HasValue?4:3,Roof);
        }

        private void Submit(GameObject go)
        {
            var mesh = new Mesh { name = go.name + ".batched" };
            meshes.Add(mesh);
            mesh.SetVertices(vertices);mesh.SetUVs(0,surfaceUv);mesh.subMeshCount=groups.Count;
            var materials = new Material[groups.Count];
            int slot=0;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var pair in groups)
            {
                int c = pair.Key;
                if(!finishes.TryGetValue(c,out var surface))
                {
                    surface = new Material(shader){ name = "Entry." + c.ToString("X6") };
                    var color = new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                    surface.SetColor("_BaseColor",color);
                    surface.SetFloat("_Smoothness",c==Glass?.92f:c==Brass?.58f:c==Pool?.37f:.18f);
                    surface.SetFloat("_Metallic",c==Brass?.77f:c==Glass?.3f:0);
                    if (c == Oak || c == Walnut || c == Rug)
                    {
                        surface.SetTexture("_BaseMap", c == Rug ? weave : grain);
                        surface.SetTextureScale("_BaseMap", c == Rug ? new Vector2(5, 5) : new Vector2(3, 1));
                        surface.SetFloat("_Smoothness", c == Rug ? .11f : .33f);
                    }
                    if(c==Sun){surface.EnableKeyword("_EMISSION");surface.SetColor("_EmissionColor",new Color(1,.59f,.28f)*1.4f);}
                    finishes.Add(c,surface);
                }
                materials[slot]=surface;
                mesh.SetTriangles(pair.Value,slot++,false);
            }
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            groups.Clear();vertices.Clear();surfaceUv.Clear();
        }

        private void BuildShell()
        {
            // All dimensions in metres. The visible reference facade sits on
            // x=13.34. Preserve a real opening on the street and hall sides.
            Box(Stucco,13.34f,1.82f,-9.985f,.22f,3.3f,.69f);
            Box(Stucco,13.34f,1.82f,-16.41f,.22f,3.3f,9.50f);
            Box(Stucco,13.34f,3.08f,-11,.22f,.78f,1.36f);
            Box(Stucco,18,1.82f,-9.64f,9.55f,3.3f,.19f);
            Box(Stucco,18,1.82f,-21.16f,9.55f,3.3f,.19f);
            Box(Stucco,22.66f,1.82f,-15.4f,.20f,3.3f,11.52f);
            Box(Linen,18,3.28f,-15.4f,10,.20f,12);
            Box(Stucco,18.35f,4.74f,-15.4f,8.55f,2.86f,10.44f);
            Box(Linen,18.35f,6.12f,-15.4f,9.16f,.22f,11.14f);
            Box(Roof,18.35f,6.26f,-15.4f,9.28f,.08f,11.22f);
            var a=new Vector3(13.71f,6.30f,-21.01f);
            var b=new Vector3(13.71f,6.30f,-9.79f);
            var c=new Vector3(22.99f,6.30f,-9.79f);
            var d=new Vector3(22.99f,6.30f,-21.01f);
            var north=new Vector3(18.35f,7.66f,-14.43f);
            var south=new Vector3(18.35f,7.66f,-16.37f);
            RoofFace(a,b,north,south);RoofFace(b,c,north);
            RoofFace(c,d,south,north);RoofFace(d,a,south);
            Box(Roof,18.35f,7.66f,-15.4f,.15f,.10f,2.06f);
            for(int floor=0;floor<2;floor++)
            {
                float x=floor==0?13.20f:14.04f,y=floor==0?1.9f:4.72f;
                for(int column=0;column<3;column++)
                {
                    if(column==0&&floor==0)continue;
                    float z=-11.92f-column*3.42f;
                    Box(Linen,x,y,z,.15f,1.63f,1.86f);
                    Box(Glass,x-.082f,y,z,.022f,1.44f,1.65f);
                    Box(Linen,x-.11f,y,z,.055f,.055f,1.65f);
                    Box(Linen,x-.11f,y,z,.055f,1.44f,.05f);
                    Box(Linen,x-.08f,y-.82f,z,.3f,.11f,2.01f);
                    for(int side=-1;side<=1;side+=2)Box(Pool,x,y,z+side*1.155f,.08f,1.60f,.39f);
                }
            }
        }

        private void BuildHall()
        {
            Box(Sand,17.97f,.205f,-15.4f,9.37f,.08f,11.5f);
            for(int i=0;i<15;i++)for(int j=0;j<5;j++)
                Box(((j+i*5)%7)==0?Plaster:Linen,13.70f+i*.615f,.247f,-9.96f-j*.613f,.611f,.006f,.609f);
            Box(Plaster,17.8f,1.72f,-12.29f,8.77f,3.02f,.17f);
            Box(Oak,18.04f,.32f,-12.195f,9.1f,.15f,.025f);
            Box(Oak,18.04f,.32f,-9.748f,9.1f,.15f,.025f);
            for(int side=-1;side<=1;side+=2)
            {
                Box(Linen,13.34f,1.5f,-11+side*.702f,.38f,2.54f,.103f);
                Box(Walnut,13.34f,1.5f,-11+side*.648f,.30f,2.46f,.018f);
                Box(Linen,18,3.11f,side>0?-9.78f:-12.14f,9.2f,.13f,.105f);
            }
            Box(Linen,13.34f,2.74f,-11,.38f,.15f,1.515f);
            Box(Brass,13.34f,.253f,-11,.31f,.006f,1.31f);
            // Recessed seals and a worn raised lip each side of the sill.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(Shadow,13.34f+.104f*side,.256f,-11,.012f,.002f,1.28f);
                Box(Brass,13.34f+.14f*side,.257f,-11,.014f,.003f,1.28f);
            }
            Box(Rug,15.91f,.254f,-11,4.12f,.008f,1.12f);
            for(int i=0;i<2;i++)
            {
                Box(Sand,15.91f,.260f,-11+(i==0?-.48f:.48f),3.96f,.003f,.024f);
                Box(Sand,i==0?14.04f:17.78f,.260f,-11,.024f,.003f,.94f);
            }
            for(int i=0;i<8;i++)
            {
                Box(Plaster,14.25f+i*.47f,.261f,-11,.185f,.003f,.185f,0,45);
                Box(Rug,14.25f+i*.47f,.264f,-11,.122f,.003f,.122f,0,45);
            }
            // Hall table with a catch tray, mail, an open shelf and small leaves.
            Box(Walnut,16.45f,1.03f,-11.97f,1.6f,.08f,.42f);
            Box(Oak,16.45f,.51f,-11.97f,1.54f,.055f,.40f);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                Box(Walnut,16.45f+i*.735f,.63f,-11.97f+j*.154f,.056f,.78f,.056f);
            Box(Brass,16.6f,1.105f,-11.96f,.26f,.044f,.16f);
            Box(Linen,16.16f,1.082f,-11.91f,.29f,.018f,.17f,0,-8);
            Box(Sand,16.16f,1.096f,-11.91f,.26f,.009f,.14f,0,12);
            Plant(17,1.07f,-11.985f,.57f);
            Plant(14.08f,.25f,-9.985f,1);
            // Three framed horizon studies and a woven bench against the opposite wall.
            for(int i=0;i<3;i++)
            {
                float x=15.84f+.61f*i;
                Box(Walnut,x,1.8f,-12.17f,.54f,.75f,.065f);
                Box(Linen,x,1.8f,-12.129f,.49f,.70f,.016f);
                Box(i==1?Sand:Glass,x,1.8f,-12.116f,.38f,.56f,.014f);
                Box(i==1?Clay:Pool,x,1.69f,-12.105f,.38f,.24f,.01f);
                Box(Sun,x-.055f,1.88f,-12.092f,.062f,.062f,.01f,45);
            }
            Box(Oak,17.9f,.64f,-9.99f,1.71f,.10f,.46f);
            for(int i=-1;i<=1;i+=2)Box(Walnut,17.9f+i*.73f,.44f,-9.99f,.08f,.38f,.41f);
            Box(Rug,17.9f,.74f,-9.99f,1.68f,.105f,.43f);
            for(int i=0;i<3;i++)
            {
                Box(Brass,15.4f+1.6f*i,3.16f,-11,.29f,.05f,.29f);
                Box(Sun,15.4f+1.6f*i,3.122f,-11,.23f,.035f,.23f);
            }
        }

        private void Plant(float x,float y,float z,float scale)
        {
            Box(Clay,x,y+.145f*scale,z,.30f*scale,.29f*scale,.30f*scale);
            Box(Walnut,x,y+.29f*scale,z,.27f*scale,.016f,.27f*scale);
            for(int i=0;i<11;i++)
            {
                float angle=i*2.4f, length=(.44f+.07f*(i%4))*scale;
                Box(i%2==1?Herb:0x335b3f,x+.09f*scale*Mathf.Cos(angle),y+scale*.28f+length*.36f,z-.09f*scale*Mathf.Sin(angle),
                    .062f*scale,length,.021f*scale,-18-i%4*7,angle*Mathf.Rad2Deg);
            }
        }

        private void BuildCourt()
        {
            Box(Stone,12.04f,.125f,-11,2.6f,.25f,3.5f);
            Box(Linen,12.04f,3.10f,-11,2.85f,.28f,3.76f);
            Box(Clay,12.04f,3.28f,-11,2.96f,.12f,3.87f);
            for(int side=-1;side<=1;side+=2)
            {
                float z=-11+side*1.52f;
                Box(Linen,11.09f,1.6f,z,.24f,2.95f,.24f);
                Box(Plaster,11.09f,.51f,z,.39f,.53f,.39f);
                Box(Plaster,11.09f,2.81f,z,.4f,.18f,.4f);
                Box(Shadow,13.11f,2.08f,-11+side*1.03f,.14f,.37f,.17f);
                Box(Sun,13.02f,2.08f,-11+side*1.03f,.054f,.27f,.139f);
            }
            Box(Walnut,12.63f,.26f,-11,.75f,.02f,1.14f);
            for(int i=0;i<6;i++)Box(Oak,12.36f+i*.11f,.271f,-11,.019f,.006f,1.1f);
            Box(Stone,10.52f,.134f,-11,.60f,.064f,1.42f,18);
            for(int i=0;i<10;i++)
                Box(Stone,10.12f,.056f,-10.89f-i*1.245f,1.56f,.056f,1.239f);
            for(int i=0;i<5;i++)
            {
                Box(Walnut,12.14f,.24f,-13.49f-i*1.38f,1.47f,.42f,1.36f);
                Box(0x392b22,12.14f,.448f,-13.49f-i*1.38f,1.38f,.012f,1.29f);
            }
            for(int i=0;i<5;i++)
                Box(Stone,7.16f+i*1.16f,.06f,-26.67f,1.155f,.050f,1.78f);
        }

        private void BuildDoor()
        {
            // Rails and stiles leave a real opening through the leaf. Keep the
            // original silhouette, pivot, sill clearance and latch position.
            Box(Pool,0,.6095f,-.646f,.106f,1.211f,1.28f);
            Box(Pool,0,2.2845f,-.646f,.106f,.279f,1.28f);
            for(int side=-1;side<=1;side+=2)
            {
                Box(Pool,0,1.68f,-.646f+side*.5325f,.106f,.93f,.215f);
                float x=side*.062f;
                for(int i=-1;i<=1;i+=2)
                {
                    Box(Linen,x,1.68f+i*.465f,-.646f,.026f,.044f,.89f);
                    Box(Linen,x,1.68f,-.646f+i*.425f,.026f,.886f,.04f);
                    Box(Shadow,x,.61f,-.646f+.249f*i,.012f,.75f,.39f);
                    Box(Pool,x*1.16f,.61f,-.646f+.249f*i,.018f,.672f,.327f);
                }
                Box(Brass,side*.09f,1.09f,-1.133f,.095f,.143f,.075f);
                Box(Brass,side*.149f,1.09f,-1.08f,.037f,.036f,.18f);
            }
            // Keep a clear eye line through the central pane on approach.
            for(int i=-1;i<=1;i+=2)Box(Linen,0,1.68f,-.646f+.14f*i,.032f,.93f,.024f);
            Box(Linen,0,1.68f,-.646f,.036f,.025f,.85f);
        }

        public void Show(bool active)
        {
            foreach(var source in shell) if(source!=null) source.enabled=!active;
            closeDetails.gameObject.SetActive(active);
            hall.SetActive(active);
        }

        public void SetNear(double distanceSquared)
        {
            // The sealed export stays hidden during the walk. Keep the shell
            // out to the 620 m far plane plus chase-camera and bounds margin.
            bool visible = distanceSquared < 650 * 650;
            bool close = distanceSquared < 55 * 55;
            if (closeDetails.gameObject.activeSelf != close) closeDetails.gameObject.SetActive(close);
            if (hall.activeSelf != visible) hall.SetActive(visible);
        }

        public void Pose(double opening)
        {
            float fraction = Mathf.SmoothStep(0,1,(float)opening);
            hinge.localRotation = Quaternion.Euler(0, 98*fraction, 0);
            daylight.intensity = Mathf.Lerp(.34f, 1.35f, fraction);
        }
        public void Dispose()
        {
            Show(false);
            Object.Destroy(hall);
            foreach(var m in meshes) Object.Destroy(m);
            foreach(var m in finishes.Values) Object.Destroy(m);
            if (clearFinish != null) Object.Destroy(clearFinish);
            Object.Destroy(grain);
            Object.Destroy(weave);
        }
    }
}
