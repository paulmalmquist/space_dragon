using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // Built once in metres. The approach axis is the heading on emergence,
    // not a follower. Banking, turning around and aiming all share this space.
    internal sealed class FoldRuins : System.IDisposable
    {
        readonly GameObject root = new GameObject("Fold / the broken meridian");
        readonly Mesh stone, inlay;
        readonly Material surface, light;
        readonly Texture2D strata;
        readonly Material oldSky, sky;
        readonly Texture2D dust;
        readonly System.Random random = new System.Random(642);
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> faces = new List<int>();
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        enum Finish { Obsidian, Slate, Edge, Brass, Seam, Cyan, Amber, Ivory }
        bool engraving;

        public FoldRuins()
        {
            if (root) root.SetActive(false);
            oldSky = RenderSettings.skybox;
            if (oldSky && oldSky.HasProperty("_Billows"))
            {
                sky = new Material(oldSky) {name="Meridian / copper nebula"};
                dust = Dust();
                sky.SetTexture("_MainTex",dust);
            }
            strata = Atlas();
            surface = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Striated basalt" };
            surface.SetTexture("_BaseMap",strata);
            surface.SetFloat("_Smoothness",.29f);
            surface.SetFloat("_Metallic",.32f);
            surface.EnableKeyword("_EMISSION");
            surface.SetTexture("_EmissionMap",strata);
            surface.SetColor("_EmissionColor",Color.white*.16f);
            light = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Luminous script" };
            light.SetTexture("_BaseMap",strata);
            light.SetColor("_BaseColor",Color.white*2);
            stone = Build("Meridian / stone",surface);
            engraving = true;
            inlay = Build("Meridian / inscriptions",light);
            points.Clear(); uv.Clear(); faces.Clear();
            points.TrimExcess(); uv.TrimExcess(); faces.TrimExcess();
        }

        public void Arrive(FlightState flight)
        {
            root.transform.SetPositionAndRotation(flight.Position,flight.Rotation);
            if (sky) RenderSettings.skybox = sky;
            root.SetActive(true);
        }

        public void Reset()
        {
            if (sky && RenderSettings.skybox == sky) RenderSettings.skybox = oldSky;
            if (root) root.SetActive(false);
        }

        // Periodic longitude. The existing sky shader adds the high-frequency
        // billows, so only the large-scale dust extinction is baked here.
        static Texture2D Dust()
        {
            const int w=512,h=256;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false,false)
                { name="Meridian / dust lanes",wrapModeV=TextureWrapMode.Clamp };
            var pixels=new Color32[w*h];
            for(int x=0;x<w;x++)
            {
                float lon=(.5f-x/(float)w)*2*Mathf.PI;
                float dx=Mathf.Cos(lon),dz=Mathf.Sin(lon);
                for(int y=0;y<h;y++)
                {
                    float v=(y/(float)h-.5f)*Mathf.PI;
                    float u=dx*2+dz*.38f;
                    float t=v+.14f*dz-.35f*dx;
                    float a=Mathf.PerlinNoise(7+u,7+t*4)-.5f;
                    float b=Mathf.PerlinNoise(5+u*3,9+t*8+a*2)-.5f;
                    float line=t+a*.31f+b*.09f;
                    float cloud=Mathf.Exp(-14*line*line)*Mathf.Clamp01(.61f+a+b*.65f);
                    float thread=Mathf.Exp(-850*line*line);
                    Color tone=Color.Lerp(new Color(.13f,.7f,.92f),new Color(1,.48f,.19f),
                        Mathf.SmoothStep(0,1,.52f+dx+a*.42f));
                    pixels[y*w+x]=new Color(.045f,.055f,.14f)+tone*(cloud*1.3f+thread*.32f);
                }
            }
            texture.SetPixels32(pixels);texture.Apply(false,true);
            return texture;
        }

        Texture2D Atlas()
        {
            const int w=512, h=256;
            var tile = new Texture2D(w,h,TextureFormat.RGBA32,true,false)
                {name="Meridian / mineral bands",filterMode=FilterMode.Trilinear,anisoLevel=4};
            var colours=new[]{0x22283e,0x566182,0x91a1b4,0xc27e48,0x0a0f20,0x42edff,0xff993d,0xffefc1};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    int band=x/64,hex=colours[band];
                    var c=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
                    float vein=Mathf.PerlinNoise(x*.12f,y*.018f);
                    float grain=(float)random.NextDouble();
                    float k=band>4 ? .96f+.04f*grain : .58f+.54f*vein+.16f*grain;
                    if (band<5 && (y%64==0 || x%32==0)) k*=.51f;
                    pixels[y*w+x]=new Color32((byte)Mathf.Min(255,c.r*k),(byte)Mathf.Min(255,c.g*k),(byte)Mathf.Min(255,c.b*k),255);
                }
            tile.SetPixels32(pixels); tile.Apply(true,true);
            return tile;
        }

        void Quad(Finish f, Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int i=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            float lo=((int)f+.065f)/8,hi=((int)f+.935f)/8;
            uv.Add(new Vector2(lo,.02f));uv.Add(new Vector2(lo,.98f));
            uv.Add(new Vector2(hi,.98f));uv.Add(new Vector2(hi,.02f));
            faces.Add(i);faces.Add(i+1);faces.Add(i+2);
            faces.Add(i);faces.Add(i+2);faces.Add(i+3);
        }

        void Block(Vector3 p,Quaternion q,Vector3 size,Finish f,bool solid=false)
        {
            if (engraving != (f>=Finish.Cyan)) return;
            Vector3 a=q*X*size.x*.5f,b=q*Y*size.y*.5f,c=q*Z*size.z*.5f;
            void Side(Vector3 v,Vector3 u,Vector3 w,Finish tone) =>
                Quad(tone,v-u-w,v-u+w,v+u+w,v+u-w);
            Side(p-c,a,b,f); Side(p+c,-a,b,f);
            Side(p+a,c,b,f); Side(p-a,-c,b,f);
            Side(p+b,a,c,solid ? Finish.Edge : f); Side(p-b,a,-c,f);
            if (solid)
            {
                var obstacle = new GameObject("Meridian / solid") { layer=8 };
                obstacle.transform.SetParent(root.transform,false);
                obstacle.transform.SetLocalPositionAndRotation(p,q);
                obstacle.AddComponent<BoxCollider>().size=size;
            }
        }

        // A long stone spine in a segmented bronze yoke. Each rune is cut
        // from the same lozenge and fork, with its own sequence of strokes.
        void Pillar(float x,float y,float z,float scale,float tilt,int id)
        {
            var p=new Vector3(x,y,z);
            var q=Quaternion.Euler(6, x<0 ? -17 : 17,tilt);
            void Slab(float u,float v,float d,float w,float h,float depth,Finish f,bool solid=false) =>
                Block(p+q*new Vector3(u,v,d)*scale,q,new Vector3(w,h,depth)*scale,f,solid);
            Slab(0,0,0,42,224,32,Finish.Slate,true);
            Slab(0,0,-16.6f,34,205,2,Finish.Obsidian);
            Slab(0,0,-18,23,184,1.5f,Finish.Seam);
            for(int side=-1;side<=1;side+=2)
            {
                Slab(side*18,0,-17,3,213,4,Finish.Brass);
                Slab(side*13,0,-18.4f,1,181,1,Finish.Edge);
                Slab(side*10,0,-19,.42f,136,.8f,Finish.Cyan);
                for(int j=-3;j<=3;j++)
                {
                    Slab(side*20,j*29,-3,4,24,32,Finish.Obsidian);
                    Slab(side*17,j*29,-20,6,2,3,Finish.Brass);
                    Slab(side*17,j*29,-22,4,.66f,1,Finish.Amber);
                }
                Slab(0,side*98,-2,47,8,39,Finish.Brass);
                Slab(0,side*98,-22,40,1.1f,1,Finish.Ivory);
                Slab(0,side*108,-3,34,7,33,Finish.Obsidian);
            }
            void Stroke(float x1,float y1,float x2,float y2,Finish f)
            {
                Vector3 a=new Vector3(x1,y1,-19.5f),b=new Vector3(x2,y2,-19.5f);
                var r=Quaternion.AngleAxis(Mathf.Atan2(y2-y1,x2-x1)*Mathf.Rad2Deg,Z);
                Block(p+q*((a+b)*(.5f*scale)),q*r,new Vector3((b-a).magnitude+.42f,1.22f,1)*scale,f);
            }
            for(int j=-2;j<=2;j++)
            {
                float v=j*32;
                bool fork=((id+5) & (1<<(j+2)))!=0;
                var f=j==0 ? Finish.Ivory : Finish.Cyan;
                Stroke(0,v-12,0,v+(fork?10:1),f);
                for(int s=-1;s<=1;s+=2)
                {
                    Stroke(0,v-3,7*s,v+4,f);
                    Stroke(7*s,v+4,fork?7*s:0,v+11,f);
                    if(j==0) Stroke(s*3,v-11,s*7,v-7,Finish.Amber);
                }
            }
        }

        void Arch(Vector3 centre,float radius,Quaternion pose,int count)
        {
            for(int j=0;j<count;j++)
            {
                if(j%17==4 || j%19==7 || j%23==9) continue;
                var q=pose*Quaternion.AngleAxis(360f*j/count,Z);
                Vector3 p=centre+q*Y*radius;
                float length=radius*6.15f/count;
                void Band(float y,float z,float w,float h,float d,Finish f,bool solid=false) =>
                    Block(p+q*new Vector3(0,y,z)*length,q,new Vector3(w,h,d)*length,f,solid);
                Band(0,0,1,1.6f,1.24f,j%4==0 ? Finish.Obsidian : Finish.Slate,true);
                Band(0,-.64f,.87f,1.27f,.1f,Finish.Obsidian);
                Band(-.65f,-.69f,.97f,.13f,.2f,Finish.Brass);
                Band(.6f,-.69f,.97f,.09f,.2f,Finish.Edge);
                Band(-.52f,-.73f,.91f,.043f,.1f,Finish.Cyan);
                Band(-.81f,0,.85f,.05f,.48f,Finish.Amber);
                Band(.15f,-.71f,.07f,j%4==0 ? .7f : .27f,.08f,Finish.Amber);
                if(j%4==0) Band(.88f,0,.42f,.7f,.82f,Finish.Brass);
            }
        }

        Mesh Build(string name,Material material)
        {
            points.Clear();uv.Clear();faces.Clear();
            Pillar(-64,-4,112,.62f,-9,0);
            Pillar(89,23,176,.93f,13,1);
            Pillar(-144,38,317,1.42f,8,2);
            Pillar(145,-36,427,1.8f,-12,3);
            Pillar(-110,-32,563,1.15f,-17,4);
            Pillar(268,138,781,2.8f,18,5);
            Pillar(-330,28,996,3.6f,-14,6);
            Arch(new Vector3(20,32,681),184,Quaternion.Euler(-18,28,9),60);
            Arch(new Vector3(-89,3,1340),315,Quaternion.Euler(25,-39,20),72);
            Arch(new Vector3(175,50,2380),710,Quaternion.Euler(58,36,0),88);
            if(!engraving)
            {
                for(int i=0;i<410;i++)
                {
                    float Roll()=> (float)random.NextDouble();
                    float a=Roll()*2*Mathf.PI,r=96+Roll()*570;
                    var p=new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),80+Roll()*2400);
                    float size=2+Roll()*Roll()*29;
                    Block(p,Quaternion.Euler(Roll()*180,Roll()*180,Roll()*180),
                        new Vector3(size*.57f,size*1.7f,size),i%5==0?Finish.Brass:Finish.Slate,true);
                }
            }
            var mesh=new Mesh {name=name};
            if(points.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();mesh.UploadMeshData(true);
            var obj=new GameObject(name);
            obj.transform.SetParent(root.transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return mesh;
        }

        public void Dispose()
        {
            Reset();
            Object.Destroy(sky);Object.Destroy(dust);
            Object.Destroy(root);Object.Destroy(stone);Object.Destroy(inlay);
            Object.Destroy(strata);Object.Destroy(surface);Object.Destroy(light);
        }
    }
}
