using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    // Private Windows overlay, installed once after GRADE resolves the short-drive lots.
    // Every addition is a renderer. The original obstacles and transforms are untouched.
    internal sealed partial class SidewalkTown : IDisposable
    {
        readonly List<Object> owned = new List<Object>();
        readonly List<Action> restore = new List<Action>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, Texture2D> maps = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly Dictionary<Mesh, Material[]> slots = new Dictionary<Mesh, Material[]>();
        readonly string[] lots = {"00.c10","01.c2","02.c4","03.tripo-h03","04.tripo-h03","05.c10"};
        readonly Transform[] sites = new Transform[6];
        GameObject root;
        Shader lit;
        Mesh footprint;
        int trees, shrubs, flowers, occluded, cars, islands;
        readonly List<CombineInstance> leafCluster = new List<CombineInstance>();
        readonly List<CombineInstance> highlights = new List<CombineInstance>();
        readonly List<CombineInstance> contactPool = new List<CombineInstance>();

        public void Apply()
        {
            if (root || TownDriveHouseKit.OldHouses) return;
            string path = Path.Combine(Application.streamingAssetsPath, "TownDriveLocal", "frontages.bin");
            if (!File.Exists(path)) { Debug.LogWarning("[SIDEWALK] frontages.bin missing, keeping GRADE"); return; }
            var kit = Object.FindAnyObjectByType<TownDriveHouseKit>();
            if (!kit || !kit.lotHouses || !kit.lotHouses.activeInHierarchy) return;
            for (int i=0; i<sites.Length; ++i)
            {
                Transform lot = kit.lotHouses.transform.Find("TownDrive.House." + lots[i]);
                if (!lot || lot.childCount<2 || lot.localScale.x<.9f || lot.localScale.x>1.1f ||
                    lot.localScale.z<.9f || lot.localScale.z>1.1f) return;
                if ((i==3 || i==4) && !lot.GetChild(0).GetComponent<MeshFilter>().sharedMesh.name
                    .StartsWith("TownDrive.Suburb.", StringComparison.Ordinal)) return;
                sites[i]=lot;
            }
            try
            {
                Read(path);
                root = Keep(new GameObject("Sidewalk.SixFrontages"));
                var renderers = kit.gameObject.scene.GetRootGameObjects();
                foreach (var obj in renderers)
                    foreach (var r in obj.GetComponentsInChildren<MeshRenderer>(true))
                        Existing(r);
                for (int i=0; i<sites.Length; ++i) Plant(i);
                FarBank();
                Debug.Log($"[SIDEWALK] six frontages | {islands} planting beds, {trees} coastal trees, {shrubs} shrubs, {flowers} flower groups, {occluded} clipped original parts hidden, {cars} parked sedan");
            }
            catch (Exception exception)
            {
                Dispose();
                Debug.LogWarning("[SIDEWALK] frontages reverted to GRADE. " + exception);
            }
        }

        T Keep<T>(T obj) where T : Object { owned.Add(obj); return obj; }

        static int Count(BinaryReader input, int limit)
        {
            int n = input.ReadInt32();
            if (n<=0 || n>limit) throw new InvalidDataException("Invalid frontage count");
            return n;
        }

        static string Label(BinaryReader input)
            => System.Text.Encoding.ASCII.GetString(input.ReadBytes(Count(input,64)));

        void Read(string path)
        {
            lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit || !lit.isSupported) throw new InvalidOperationException("Expected URP lit");
            using var input = new BinaryReader(File.OpenRead(path));
            if (input.BaseStream.Length > 16000000 || input.ReadUInt32()!=0x31465753)
                throw new InvalidDataException("Unknown frontage cache");
            var atlas = Keep(new Texture2D(16,16,TextureFormat.RGBA32,false,false) {
                name="Sidewalk.Trim", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp });
            var swatches = new Color32[256];
            int colors = Count(input,256);
            for (int i=0; i<colors; ++i)
                swatches[i]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),255);
            atlas.SetPixels32(swatches);
            atlas.Apply(false,true);
            maps.Add("trim",atlas);
            int mapCount = Count(input,12);
            for (int i=0;i<mapCount;++i)
            {
                string id = Label(input);
                byte[] data = input.ReadBytes(Count(input,3000000));
                var tex = Keep(new Texture2D(2,2,TextureFormat.RGBA32,true,id=="normal") {
                    name="Sidewalk."+id, filterMode=FilterMode.Trilinear, anisoLevel=4 });
                if (!tex.LoadImage(data,id!="spray") || tex.width>2048 || tex.height>2048)
                    throw new InvalidDataException("Bad map " + id);
                if(id=="spray")
                {
                    // The local atlas has binary alpha and black transparent pixels.
                    // Carry the mean leaf colour through alpha zero before mip filtering.
                    var pixels=tex.GetPixels32();
                    var padding=new Color32(67,88,38,0);
                    for(int j=0;j<pixels.Length;++j)if(pixels[j].a==0)pixels[j]=padding;
                    tex.SetPixels32(pixels);
                    tex.Apply(true,true);
                }
                maps.Add(id,tex);
            }
            Surfaces();
            int groups = Count(input,32);
            for (int i=0;i<groups;++i)
            {
                var name = Label(input);
                int n = Count(input,150000);
                var points = new Vector3[n];
                var normals = new Vector3[n];
                var uv = new Vector2[n];
                Vector3 V() => new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                for (int j=0;j<n;++j)
                {
                    points[j] = V();
                    normals[j] = V();
                    uv[j] = new Vector2(input.ReadSingle(),input.ReadSingle());
                    if (!(points[j].sqrMagnitude<512 && Mathf.Abs(normals[j].sqrMagnitude-1)<.01f && uv[j].sqrMagnitude<2048))
                        throw new InvalidDataException("Invalid geometry " + name);
                }
                int parts = Count(input,8);
                var mat = new Material[parts];
                var mesh = Keep(new Mesh {name="Sidewalk."+name, indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16});
                mesh.vertices=points;
                mesh.normals=normals;
                mesh.uv=uv;
                mesh.subMeshCount=parts;
                for (int s=0;s<parts;++s)
                {
                    mat[s]=materials[Label(input)];
                    int count = Count(input,450000);
                    if (count%3!=0) throw new InvalidDataException("Incomplete face");
                    int[] index = new int[count];
                    for (int j=0;j<count;++j)
                    {
                        int at = input.ReadInt32();
                        if (at<0 || at>=n) throw new InvalidDataException("Missing vertex");
                        index[j]=at;
                    }
                    if(name=="sedan" && s==0 && count==728*3)
                    {
                        // Continuous windshield normals across the individually projected quads.
                        foreach(int j in index)
                        {
                            Vector3 p=points[j];
                            normals[j]=new Vector3(p.x*.27f,1,.30f+.34f*p.z).normalized;
                        }
                        mesh.normals=normals;
                    }
                    // SWF1 trim contains 80 six-sided gasket tubes then the extra wiper pair.
                    // Keep the gasket alone. The source sedan already has blades.
                    if(name=="sedan" && s==1 && count==1276*3) Array.Resize(ref index,80*6*6);
                    mesh.SetTriangles(index,s);
                }
                if (name.StartsWith("house",StringComparison.Ordinal)) mesh.RecalculateTangents();
                mesh.UploadMeshData(!name.StartsWith("shrub",StringComparison.Ordinal));
                meshes.Add(name,mesh);
                slots.Add(mesh,mat);
            }
            if (input.BaseStream.Position!=input.BaseStream.Length) throw new InvalidDataException("Stray frontage data");
        }

        Material Surface(string id, int color, float gloss, string map=null)
        {
            var m = Keep(new Material(lit) {name="Sidewalk."+id, enableInstancing=true});
            m.SetColor("_BaseColor",new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
            m.SetFloat("_Smoothness",gloss);
            if (map!=null) m.SetTexture("_BaseMap",maps[map]);
            materials.Add(id,m);
            return m;
        }

        Texture2D Pane(bool car)
        {
            // A diffuse backing behind the glossy surface. Soft folds and a
            // darker reveal take the uniform gray out of the shaded apertures.
            var tex=Keep(new Texture2D(128,128,TextureFormat.RGBA32,true,false) {
                name=car?"Sidewalk.Tinted":"Sidewalk.Shades",wrapMode=TextureWrapMode.Clamp });
            var pixels=new Color32[128*128];
            for (int y=0;y<128;y++)
                for(int x=0;x<128;x++)
                {
                    float u=x/127f,v=y/127f;
                    float edge=Mathf.Pow(Mathf.Abs(2*u-1),3);
                    float stripe=Mathf.Sin(138*u+1.8f*v);
                    float skyline=.27f+.12f*Mathf.Sin(4.6f*u)+.05f*Mathf.Cos(19*u)+.02f*Mathf.Sin(48*u+v);
                    float sky=Mathf.SmoothStep(0,1,Mathf.InverseLerp(skyline-.13f,skyline+.14f,v));
                    Color baseTone=car?new Color(.105f,.137f,.176f):new Color(.115f,.145f,.146f);
                    Color tone=Color.Lerp(baseTone,new Color(.283f,.358f,.421f),sky*(.54f+.46f*v));
                    if (!car)tone=Color.Lerp(tone,new Color(.66f,.6f,.47f),edge*(.54f+.27f*stripe));
                    else tone*=.86f-.21f*edge;
                    pixels[128*y+x]=tone;
                }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        void Surfaces()
        {
            Surface("trim",0xffffff,.29f,"trim");
            maps.Add("pane",Pane(false));
            maps.Add("windscreen",Pane(true));
            Surface("glass",0xffffff,.76f,"pane").SetFloat("_Metallic",.22f);
            Surface("windscreen",0xffffff,.84f,"windscreen").SetFloat("_Metallic",.42f);
            foreach (var m in new [] {Surface("tile",0xfbf4de,.19f,"tiles"), Surface("sand",0xe0dac8,.16f,"tiles"),
                                        Surface("rose",0xd6af96,.18f,"tiles")})
            {
                m.SetTexture("_BumpMap",maps["normal"]);
                m.EnableKeyword("_NORMALMAP");
            }
            Surface("bark",0xdcd8c8,.09f,"bark");
            Surface("trunk",0xe6decf,.16f,"trunk");
            Surface("mulch",0x75483b,.08f,"bark");
            foreach (string id in new[]{"highlight","flower","spray"})
            {
                var m=Surface(id,0xffffff,.11f,id);
                m.SetFloat("_Cull",(float)CullMode.Off);
                m.SetFloat("_AlphaClip",1);
                m.SetFloat("_Cutoff",id=="spray"?.39f:.45f);
                m.SetOverrideTag("RenderType","TransparentCutout");
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue=(int)RenderQueue.AlphaTest;
            }
            var shade = Resources.Load<Shader>("TownDriveLightPass");
            if (!shade || !shade.isSupported) return;
            var shadow = Keep(new Material(shade) {name="Sidewalk.RootContacts",enableInstancing=true});
            footprint=Keep(new Mesh {name="Sidewalk.Contact"});
            footprint.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)};
            footprint.normals=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up};
            footprint.uv=new[]{new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)};
            var tint = new Color32(0,0,0,122);
            footprint.colors32=new[]{tint,tint,tint,tint};
            footprint.triangles=new[]{0,1,2,0,2,3};
            footprint.UploadMeshData(false);
            slots.Add(footprint,new[]{shadow});
        }

        GameObject Node(string name, Transform parent, Vector3 pos, float yaw, Vector3 size)
        {
            var item=new GameObject(name);
            item.transform.SetParent(parent,false);
            item.transform.localPosition=pos;
            item.transform.localRotation=Quaternion.Euler(0,yaw,0);
            item.transform.localScale=size;
            return item;
        }

        MeshRenderer Draw(GameObject item, Mesh mesh, bool cast)
        {
            item.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r = item.AddComponent<MeshRenderer>();
            r.sharedMaterials=slots[mesh];
            r.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
            return r;
        }

        void Place(Transform parent,string id,Vector3 pos,float yaw,Vector3 scale,float threshold)
        {
            var item=Node(id,parent,pos,yaw,scale);
            bool cast=id=="tree" || id.StartsWith("house",StringComparison.Ordinal) || id.StartsWith("shrub",StringComparison.Ordinal);
            var near=Draw(item,meshes[id],cast);
            var group=item.AddComponent<LODGroup>();
            if(id=="tree")
            {
                var far=Draw(Node("treeFar",item.transform,Vector3.zero,0,Vector3.one),meshes["treeFar"],false);
                group.SetLODs(new[]{new LOD(.41f,new Renderer[]{near}),new LOD(.064f,new Renderer[]{far})});
            }
            else group.SetLODs(new[]{new LOD(threshold,new Renderer[]{near})});
            group.RecalculateBounds();
        }

        void Contact(Transform parent,Vector3 at,float width,float depth)
        {
            if(!footprint)return;
            Draw(Node("Contact",parent,at+Vector3.up*.004f,0,new Vector3(width,1,depth)),footprint,false);
        }

        static bool At(Vector3 at, float x, float z)
            => Mathf.Abs(at.x-x)<.11f && Mathf.Abs(at.z-z)<.11f;

        void Hide(MeshRenderer r)
        {
            if(!r || r.forceRenderingOff)return;
            restore.Add(()=>{if(r)r.forceRenderingOff=false;});
            r.forceRenderingOff=true;
            occluded++;
        }

        void Existing(MeshRenderer r)
        {
            var t=r.transform;
            var p=t.parent;
            if(!p)return;
            // These two palms and one canopy rise through the roofs of lots 00 and 01.
            // Hide just their renderers, including their distant levels. No map mutation.
            if(r.name.StartsWith("RoyalPalm.",StringComparison.Ordinal) && r.name.EndsWith(".Trunk",StringComparison.Ordinal))
            {
                var at=r.bounds.center;
                if(At(at,-135.796f,-32.868f) || At(at,-131.797f,-64.373f))
                    foreach(var child in p.GetComponentsInChildren<MeshRenderer>(true))Hide(child);
            }
            if(r.name.StartsWith("canopy.",StringComparison.Ordinal) && At(p.position,-126.78f,-65.124f))
                Hide(r);
            if(p.name!="TownDrive.TripoCar.tripo-c01" || r.name!="LOD0" || !At(r.bounds.center,-20.722f,-45.996f))return;
            if(!p.parent || p.parent.name!="parked.development.11206913")return;
            // Rear wheels rest on the higher apron, front wheels at the public walk.
            // Offset only the two render meshes. The parked transform and obstacle stay put.
            var car=Node("Parked glass",root.transform,p.position+Vector3.up*.122f,0,Vector3.one);
            var tilt=Quaternion.Euler(.44f,0,0);
            car.transform.rotation=p.rotation*tilt;
            foreach(Transform level in p)
            {
                if (!level.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh || !filter.sharedMesh.isReadable) continue;
                var saved=filter.sharedMesh;
                var copy=Keep(Object.Instantiate(saved));
                var points=copy.vertices;
                for(int i=0;i<points.Length;i++)points[i]=tilt*points[i]+Vector3.up*.122f;
                copy.vertices=points;
                copy.RecalculateBounds();
                copy.UploadMeshData(true);
                restore.Add(()=>{if(filter)filter.sharedMesh=saved;});
                filter.sharedMesh=copy;
            }
            Contact(car.transform,new Vector3(0,.003f,0),1.15f,2.47f);
            Place(car.transform,"sedan",Vector3.zero,0,Vector3.one,.041f);
            var original=r.sharedMaterial;
            if(original && original.HasProperty("_Smoothness"))
            {
                var paint=Keep(new Material(original){name="Sidewalk.ParkedMetallic"});
                paint.SetFloat("_Smoothness",.67f);
                if(paint.HasProperty("_Metallic"))paint.SetFloat("_Metallic",.34f);
                restore.Add(()=>{if(r)r.sharedMaterial=original;});
                r.sharedMaterial=paint;
            }
            cars++;
        }

        public void Dispose()
        {
            for(int i=restore.Count-1;i>=0;--i)restore[i]();
            restore.Clear();
            for(int i=owned.Count-1;i>=0;--i)if(owned[i])Object.Destroy(owned[i]);
            owned.Clear(); maps.Clear(); meshes.Clear(); materials.Clear(); slots.Clear();
            root=null;
        }


        void Batch(Transform frame,string id,List<CombineInstance> stamps, Material material,bool cast)
        {
            if(stamps.Count==0)return;
            var mesh=Keep(new Mesh {name="Sidewalk."+id});
            mesh.CombineMeshes(stamps.ToArray(),true,true,false);
            stamps.Clear();
            mesh.UploadMeshData(true);
            slots.Add(mesh,new[]{material});
            var item=Node(id,frame,Vector3.zero,0,Vector3.one);
            var renderer=Draw(item,mesh,cast);
            var lod=item.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.29f,new Renderer[]{renderer})});
            lod.RecalculateBounds();
        }

        void FarBank()
        {
            // Follow the landward edge of the pond opposite the T junction.
            // Share the existing distant mesh and pair it with one low, shadowless batch.
            var bank=Node("Far bank",root.transform,Vector3.zero,0,Vector3.one).transform;
            var rng=new System.Random(123);
            float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            void Grove(float x,float z,float h)
            {
                float radius=Range(2.18f,2.97f);
                Place(bank,"treeFar",new Vector3(x,-.08f,z),Range(0,360),new Vector3(radius,h,radius),.042f);
                for(int j=-1;j<=1;++j)
                {
                    var pos=new Vector3(x+Range(-2f,2f),-.14f,z+j*3.73f);
                    var scale=new Vector3(Range(5.9f,9f),Range(3.6f,7.9f),Range(6f,10f));
                    leafCluster.Add(new CombineInstance{mesh=meshes["shrub_02_b"],subMeshIndex=0,
                        transform=Matrix4x4.TRS(pos,Quaternion.Euler(0,Range(0,360),0),scale)});
                }
            }
            Grove(-211,-122,1.54f);
            Grove(-220,-109,2.36f);
            Grove(-222,-96,1.72f);
            Grove(-230,-82,1.93f);
            Grove(-237,-71,1.52f);
            Grove(-242,-63,2.19f);
            Grove(-250,-51,1.66f);
            Grove(-244,-41,2.56f);
            Grove(-246,-32,1.98f);
            Grove(-235,-22,1.48f);
            Grove(-231,-9,2.17f);
            Grove(-218,4,1.93f);
            Grove(-222,16,1.35f);
            Batch(bank,"Thicket",leafCluster,materials["spray"],false);
        }

        void Plant(int index)
        {
            var lot=sites[index];
            Vector3 origin=lot.position-lot.up*lot.localPosition.y;
            Transform frame=Node("Lot "+index,root.transform,origin,0,Vector3.one).transform;
            frame.rotation=lot.rotation;
            Place(frame,"house"+index,Vector3.zero,0,Vector3.one,.092f);
            if(index==1) HouseDetails(frame,lot.localScale);
            Place(frame,"yard"+index,Vector3.zero,0,Vector3.one,.293f);
            var rng=new System.Random(229+index);
            float Sample(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            float width=lot.localScale.x*15.65f;
            float front=lot.localScale.z*6.125f;
            const float lawn=-.07f;

            void Shade(Vector3 position, float xRadius,float zRadius)
            {
                if(!footprint)return;
                contactPool.Add(new CombineInstance {mesh=footprint, transform=Matrix4x4.TRS(position+Vector3.up*.004f,
                    Quaternion.identity,new Vector3(xRadius,1,zRadius))});
            }
            void Tree(float x,float forward,float scale,float angle)
            {
                var at=new Vector3(x,lawn,-forward);
                Place(frame,"tree",at,angle,new Vector3(scale,scale*Sample(.92f,1.19f),scale),0);
                Shade(at,1.2f*scale,.92f*scale);
                trees++;
            }
            void Shrub(float x,float forward,float y,float s)
            {
                string key="shrub_02_"+"abddc"[rng.Next(5)];
                var at=new Vector3(x,y,-forward);
                var transform=Matrix4x4.TRS(at-Vector3.up*.03f,Quaternion.Euler(0,Sample(0,360),0),new Vector3(s,s*Sample(.71f,.98f),s));
                leafCluster.Add(new CombineInstance {mesh=meshes[key],subMeshIndex=0,transform=transform});
                highlights.Add(new CombineInstance {mesh=meshes[key],subMeshIndex=1,transform=transform});
                Shade(at,s*.74f,s*.58f);
                shrubs++;
            }
            // Mulch beds use the original anchors. Keep leaves clear of the public walk.
            for(int bed=0;bed<2;bed++)
            {
                float x=width*(bed==0?-.43f:-.02f);
                float span=bed==0?.67f:1.49f;
                for(int j=0;j<=(bed==0?1:2);j++)
                {
                    float offset=span*(j/(bed==0?1f:2f)*2-1);
                    if(index==4 && bed==1 && j==1)continue;
                    Shrub(x+offset,front+Sample(1.98f,2.33f),.175f,Sample(.64f,.93f));
                }
                for(int j=0;j<3;j++)
                {
                    var flowerPosition=new Vector3(x+span*(j-1f),.157f,-front-2.86f+Sample(-.16f,.16f));
                    Place(frame,"periwinkle_plant_0"+rng.Next(4,7)+"_LOD0",flowerPosition,Sample(0,360),
                        Vector3.one*Sample(1.27f,1.72f),.123f);
                    flowers++;
                }
            }
            // Staggered foundation shrubs, an open path to each porch and a deeper
            // garden on the exposed flanks of the two houses beside the walking path.
            float f=index==3?3.86f:index==4?3.53f:index==1?4.83f:index==2?5.22f:6.67f;
            if(index==4)
                for(int j=0;j<3;j++) Shrub(-3.82f+j*1.07f,3.53f+Sample(-.18f,.38f),lawn,Sample(.75f,1.19f));
            for(int j=0;j<3;j++) Shrub(-6.94f+j*1.08f,f+Sample(-.17f,.14f),f>front-.21f?.15f:lawn,Sample(.81f,1.18f));
            for(int j=0;j<5;j++)
            {
                float a=-3.55f+j*1.93f;
                float side=Sample(8.57f,9.26f);
                if(j!=3 || (index!=3&&index!=0&&index!=5))Shrub(side,a,lawn,Sample(1.42f,1.94f));
                if(j!=2) Shrub(-side-.51f,a+.45f,lawn,Sample(1.23f,1.62f));
            }
            if(index==0)Tree(-9.7f,-4.1f,1.32f,97);
            if(index==1)Tree(10.3f,-2.7f,1.74f,12);
            if(index==2)Tree(10.32f,2.1f,1.59f,252);
            if(index==3){Tree(-10.4f,.6f,1.75f,305);Tree(-6.2f,-8.3f,1.95f,56);}
            if(index==4){Tree(-9.65f,1.87f,1.48f,147);Tree(10.4f,-1.4f,1.85f,311);}
            if(index==5){Tree(10.9f,3.21f,1.67f,28);Tree(7.78f,-8.4f,1.74f,205);}

            // The long gap between 04 and 05 is in the walking camera's sightline.
            // Place low annuals by the walk, stagger taller foliage farther back.
            void Bed(int variant,float x,float forward,float turn,float size)
            {
                var at=new Vector3(x,lawn,-forward);
                Place(frame,"border"+variant,at,turn,Vector3.one*size,.16f);
                Shade(at,3.9f*size,1.52f*size);
                for(int i=-2;i<=2;i++)
                    Shrub(x+i*size*1.14f,forward+Sample(-.95f,-.24f)*size,.003f,Sample(.56f,1.13f)*size);
                islands++;
            }
            if(index==4)
            {
                Bed(0,-14.12f,4.68f,5,1.08f);
                Bed(1,-19.8f,3.1f,29,.83f);
                Bed(1,13.84f,5.62f,-14,.91f);
                Tree(-16.1f,-1.34f,1.58f,240);
                Tree(-22.27f,-4.25f,1.23f,74);
                Tree(16.33f,-.74f,1.49f,92);
                for(int j=0;j<10;j++)
                    Shrub(-11.72f-j*1.38f,Sample(-3.87f,-2.54f),lawn,Sample(1.61f,2.19f));
            }
            if(index==5)
            {
                Bed(1,14.36f,5.89f,17,1.09f);
                for(int j=0;j<5;j++)Shrub(11.16f+j*1.39f,Sample(.12f,1.53f),lawn,Sample(1.16f,1.79f));
            }
            if(index==3)
            {
                Bed(0,-13.7f,6.28f,-8,1.02f);
                Tree(-15.52f,3.31f,1.21f,78);
            }
            if(index==1)Bed(1,-10.6f,6.12f,-62,.57f);
            if(index==2)Bed(0,11.62f,5.21f,29,.68f);
            Batch(frame,"Shrub foliage",leafCluster,materials["spray"],true);
            Batch(frame,"Outer leaves",highlights,materials["highlight"],false);
            if(footprint)Batch(frame,"Root contacts",contactPool,slots[footprint][0],false);
        }
    }
}
