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
    internal sealed class SidewalkTown : IDisposable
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
        int trees, shrubs, flowers, occluded, cars;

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
                Debug.Log($"[SIDEWALK] six frontages | {trees} coastal trees, {shrubs} shrubs, {flowers} flower groups, {occluded} clipped original parts hidden, {cars} parked sedan");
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
                if (!tex.LoadImage(data,true) || tex.width>2048 || tex.height>2048)
                    throw new InvalidDataException("Bad map " + id);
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
                    mesh.SetTriangles(index,s);
                }
                if (name.StartsWith("house",StringComparison.Ordinal)) mesh.RecalculateTangents();
                mesh.UploadMeshData(true);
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

        void Surfaces()
        {
            Surface("trim",0xffffff,.29f,"trim");
            Surface("glass",0x526571,.84f).SetFloat("_Metallic",.22f);
            Surface("windscreen",0x374755,.91f).SetFloat("_Metallic",.42f);
            foreach (var m in new [] {Surface("tile",0xfbf4de,.19f,"tiles"), Surface("sand",0xe0dac8,.16f,"tiles"),
                                        Surface("rose",0xd6af96,.18f,"tiles")})
            {
                m.SetTexture("_BumpMap",maps["normal"]);
                m.EnableKeyword("_NORMALMAP");
            }
            Surface("bark",0xdcd8c8,.09f,"bark");
            foreach (string id in new[]{"leaf","flower","spray"})
            {
                var m=Surface(id,0xffffff,.11f,id);
                m.SetFloat("_Cull",(float)CullMode.Off);
                m.SetFloat("_AlphaClip",1);
                m.SetFloat("_Cutoff",id=="spray"?.26f:.42f);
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
            footprint.UploadMeshData(true);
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
            var near=Draw(item,meshes[id],true);
            var group=item.AddComponent<LODGroup>();
            if(id=="tree")
            {
                var far=Draw(Node("treeFar",item.transform,Vector3.zero,0,Vector3.one),meshes["treeFar"],false);
                group.SetLODs(new[]{new LOD(.235f,new Renderer[]{near}),new LOD(.031f,new Renderer[]{far})});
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
            var car=Node("Parked glass",root.transform,p.position,0,Vector3.one);
            car.transform.rotation = p.rotation;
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


        void Plant(int index)
        {
            var lot=sites[index];
            Vector3 origin=lot.position-lot.up*lot.localPosition.y;
            Transform frame=Node("Lot "+index,root.transform,origin,0,Vector3.one).transform;
            frame.rotation=lot.rotation;
            Place(frame,"house"+index,Vector3.zero,0,Vector3.one,.092f);
            Place(frame,"yard"+index,Vector3.zero,0,Vector3.one,.172f);
            var rng=new System.Random(229+index);
            float Sample(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            float width=lot.localScale.x*15.65f;
            float front=lot.localScale.z*6.125f;
            const float lawn=-.07f;

            void Tree(float x,float forward,float scale,float angle)
            {
                var at=new Vector3(x,lawn,-forward);
                Place(frame,"tree",at,angle,new Vector3(scale,scale*Sample(.92f,1.19f),scale),0);
                Contact(frame,at,1.2f*scale,.92f*scale);
                trees++;
            }
            void Shrub(float x,float forward,float y,float s)
            {
                string key="shrub_02_"+"abddc"[rng.Next(5)];
                var at=new Vector3(x,y,-forward);
                Place(frame,key,at-Vector3.up*.03f,Sample(0,360),new Vector3(s,s*Sample(.71f,.98f),s),.042f);
                Contact(frame,at,s*.74f,s*.58f);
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
                for(int j=0;j<4;j++)
                {
                    var flowerPosition=new Vector3(x+span*(j/1.5f-1),.157f,-front-2.86f+Sample(-.16f,.16f));
                    Place(frame,"periwinkle_plant_0"+rng.Next(4,7)+"_LOD0",flowerPosition,Sample(0,360),
                        Vector3.one*Sample(1.27f,1.72f),.058f);
                    flowers++;
                }
            }
            // Staggered foundation shrubs, an open path to each porch and a deeper
            // garden on the exposed flanks of the two houses beside the walking path.
            float f=index==3?3.86f:index==4?3.53f:index==1?4.83f:index==2?5.22f:6.27f;
            for(int j=0;j<3;j++) Shrub(-6.94f+j*1.08f,f+Sample(-.17f,.14f),f>front-.21f?.15f:lawn,Sample(.81f,1.18f));
            for(int j=0;j<5;j++)
            {
                float a=-3.55f+j*1.93f;
                float side=Sample(8.63f,9.72f);
                if(j!=3 || (index!=3&&index!=0&&index!=5))Shrub(side,a,lawn,Sample(1.31f,1.77f));
                if(j!=2) Shrub(-side-.51f,a+.45f,lawn,Sample(.87f,1.46f));
            }
            if(index==0)Tree(-9.7f,-4.1f,1.32f,97);
            if(index==1)Tree(10.3f,-2.7f,1.74f,12);
            if(index==2)Tree(10.32f,2.1f,1.59f,252);
            if(index==3){Tree(-10.4f,.6f,1.75f,305);Tree(-6.2f,-8.3f,1.95f,56);}
            if(index==4){Tree(-9.65f,1.87f,1.48f,147);Tree(10.4f,-1.4f,1.85f,311);}
            if(index==5){Tree(10.9f,3.21f,1.67f,28);Tree(7.78f,-8.4f,1.74f,205);}
        }
    }
}
