using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // Both pressure wells on the Tripo housing sit 21 cm off the centreline.
    // The wrist and fingertips are modelled relative to each contact surface.
    internal sealed class ShieldEmitter : System.IDisposable
    {
        readonly CockpitRail housing;
        readonly Transform tray;
        readonly Transform[] hands=new Transform[2];
        readonly Material[] paint=new Material[4];
        readonly Mesh glove, pads;
        readonly Material crystal;
        readonly Texture2D lens;
        readonly Light glow;

        public ShieldEmitter(Transform mount)
        {
            tray=Child(mount,"Maria / shield relay");
            tray.localPosition=new Vector3(0,-.617f,-.16f);
            housing=new CockpitRail(tray,emitter:true);
            for (int i=0;i<tray.childCount;i++) tray.GetChild(i).gameObject.layer=mount.gameObject.layer;
            // The recessed Tripo wells are 20–27 mm below the control plane.
            // Fit the flat sensing surface inside their existing silver rims.
            var pad=Child(tray,"Pressure lenses").gameObject;
            pads=BuildPads();
            pad.AddComponent<MeshFilter>().sharedMesh=pads;
            crystal=Finish("Relay crystal",Color.white);
            lens=PressureMap();
            crystal.SetTexture("_BaseMap",lens);
            crystal.SetTexture("_EmissionMap",lens);
            crystal.SetFloat("_Metallic",.16f);
            crystal.SetColor("_EmissionColor",Color.white*.78f);
            var disk=pad.AddComponent<MeshRenderer>();
            disk.sharedMaterial=crystal;
            disk.shadowCastingMode=ShadowCastingMode.Off;
            glove=BuildGlove();
            paint[0]=Finish("Seals",new Color(.086f,.063f,.15f));
            paint[1]=Finish("Amethyst",new Color(.56f,.22f,.92f));
            paint[2]=Finish("Titanium",new Color(.79f,.78f,.98f));
            paint[3]=Finish("Sensing strips",new Color(.25f,.84f,1));
            for (int i=0;i<2;i++)
            {
                var hand=hands[i]=Child(tray,i==0 ? "Left gauntlet" : "Right gauntlet");
                hand.localScale=new Vector3(i==0 ? -1 : 1,1,1);
                hand.gameObject.AddComponent<MeshFilter>().sharedMesh=glove;
                var r=hand.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterials=paint;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.receiveShadows=false;
            }
            var lamp=Child(tray,"Pulse");
            lamp.localPosition=new Vector3(0,.32f,-.25f);
            glow=lamp.gameObject.AddComponent<Light>();
            glow.type=LightType.Point;
            glow.range=.91f;
            glow.cullingMask=1<<mount.gameObject.layer;
            glow.color=new Color(.74f,.5f,1);
            Reset();
        }

        static Transform Child(Transform parent,string name)
        {
            var child=new GameObject(name);
            child.layer=parent.gameObject.layer;
            child.transform.SetParent(parent,false);
            return child.transform;
        }

        static Material Finish(string name,Color color)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=name };
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Metallic",.35f);
            m.SetFloat("_Smoothness",.48f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color*.14f);
            return m;
        }

        public void Reset() => Pose(false,0,0,0,true);

        public void Pose(bool active,float augmentLeft,float mendGlow,float elapsed,bool reduced)
        {
            float press=Mathf.Clamp01(Mathf.Min(6-augmentLeft,augmentLeft)*5);
            if (augmentLeft>0 && reduced) press=1;
            float strength=Mathf.Max(press,Mathf.Clamp01(mendGlow));
            if (glow.enabled!=active) glow.enabled=active;
            bool visible=active && strength>0;
            for (int i=0;i<2;i++)
            {
                var hand=hands[i];
                if (hand.gameObject.activeSelf!=visible) hand.gameObject.SetActive(visible);
                if (!visible) continue;
                float lift=1-Mathf.SmoothStep(0,1,strength);
                hand.localPosition=new Vector3((i==0 ? -1 : 1)*(.21f+.10f*lift),.104f-.11f*lift,-.36f*lift);
            }
            if (!active) return;
            float power=strength*(reduced ? 1 : 1+.08f*Mathf.Sin(elapsed*7));
            glow.intensity=.18f+power*.58f;
            paint[3].SetColor("_EmissionColor",new Color(.27f,.9f,1)*power*2);
        }

        static Texture2D PressureMap()
        {
            const int n=128;
            var pixels=new Color32[n*n];
            for (int i=0;i<n*n;i++)
            {
                Vector2 p=new Vector2((i%n+.5f)*2/n-1,(i/n+.5f)*2/n-1);
                float r=p.magnitude;
                float core=Mathf.Exp(-r*r*4.8f);
                float ring=Mathf.Exp(-Mathf.Pow((r-.81f)*44,2));
                float edge=Mathf.Exp(-Mathf.Pow((r-.98f)*26,2));
                pixels[i]=Color.Lerp(new Color(.23f,.06f,.44f),new Color(.93f,.62f,1),core)
                    + new Color(.43f,.52f,.62f)*ring + new Color(.36f,.12f,.46f)*edge;
            }
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,false) {wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        static Mesh BuildPads()
        {
            const int count=48;
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var triangles=new List<int>();
            for (int side=-1;side<=1;side+=2)
            {
                var centre=new Vector3(.225f*side,0,.01f);
                int hub=vertices.Count;
                vertices.Add(centre+Vector3.up*CrewPost.PadTop);
                uv.Add(Vector2.one*.5f);
                for(int ring=0;ring<3;ring++)
                {
                    float radius=ring==0 ? .053f : .057f;
                    float y=ring==0 ? CrewPost.PadTop : ring==1 ? .097f : .065f;
                    int start=vertices.Count;
                    for(int i=0;i<count;i++)
                    {
                        float a=i*Mathf.PI*2/count;
                        var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        vertices.Add(centre+radial*radius+Vector3.up*y);
                        uv.Add(Vector2.one*.5f+new Vector2(radial.x,radial.z)*.5f);
                        int j=start+i,k=start+(i+1)%count;
                        if (ring==0) triangles.AddRange(new[]{hub,k,j});
                        else triangles.AddRange(new[]{j-count,k,j,j-count,k-count,k});
                    }
                }
            }
            var mesh=new Mesh { name="Maria / pressure lenses", vertices=vertices.ToArray(),
                uv=uv.ToArray(), triangles=triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        // One bevelled mesh shared by both hands. Four submeshes let the
        // pressure-strip light animate independently of the armour.
        static Mesh BuildGlove()
        {
            const int sides=10;
            var vertices=new List<Vector3>();
            var faces=new List<int>[4];
            for (int i=0;i<faces.Length;i++) faces[i]=new List<int>();
            void Piece(int surface,Vector3 a,Vector3 b,float width,float height)
            {
                Vector3 axis=(b-a).normalized;
                Vector3 x=Vector3.Cross(Vector3.up,axis).normalized;
                Vector3 y=Vector3.Cross(axis,x);
                var list=faces[surface];
                for (int k=0;k<4;k++)
                {
                    float t=k==0 ? 0 : k==1 ? .18f : k==2 ? .82f : 1;
                    float bevel=k==0 || k==3 ? .63f : 1;
                    int row=vertices.Count;
                    for (int i=0;i<sides;i++)
                    {
                        float angle=i*(Mathf.PI*2/sides);
                        vertices.Add(Vector3.Lerp(a,b,t)+bevel*(x*(width*Mathf.Cos(angle))+y*(height*Mathf.Sin(angle))));
                        int v=row+i,w=row+(i+1)%sides;
                        if (k>0)
                        {
                            list.Add(v-sides); list.Add(w-sides); list.Add(v);
                            list.Add(w-sides); list.Add(w); list.Add(v);
                        }
                        if (i>0 && i<sides-1 && (k==0 || k==3))
                        {
                            list.Add(row); list.Add(k==0 ? w : v); list.Add(k==0 ? v : w);
                        }
                    }
                }
            }
            Piece(0,new Vector3(.135f,-.16f,-.46f),new Vector3(0,.019f,-.045f),.055f,.045f);
            Piece(1,new Vector3(.11f,-.12f,-.395f),new Vector3(.022f,.017f,-.104f),.067f,.056f);
            Piece(0,new Vector3(.063f,-.042f,-.237f),new Vector3(.056f,-.031f,-.212f),.068f,.058f);
            Piece(2,new Vector3(.057f,-.032f,-.219f),new Vector3(.054f,-.026f,-.206f),.068f,.059f);
            Piece(0,new Vector3(.078f,.013f,-.262f),new Vector3(.047f,.056f,-.168f),.032f,.013f);
            Piece(3,new Vector3(.074f,.027f,-.253f),new Vector3(.051f,.06f,-.184f),.008f,.009f);
            Piece(2,new Vector3(.035f,-.001f,-.15f),new Vector3(.023f,.014f,-.111f),.065f,.053f);
            Piece(3,new Vector3(.03f,.005f,-.134f),new Vector3(.026f,.011f,-.124f),.066f,.054f);
            Piece(0,new Vector3(.012f,.021f,-.107f),new Vector3(0,.03f,.014f),.061f,.031f);
            Piece(1,new Vector3(.013f,.043f,-.096f),new Vector3(0,.05f,.004f),.059f,.023f);
            Piece(2,new Vector3(.01f,.063f,-.075f),new Vector3(0,.07f,-.025f),.028f,.006f);
            Piece(3,new Vector3(.009f,.069f,-.069f),new Vector3(.002f,.076f,-.031f),.013f,.003f);
            Piece(0,new Vector3(-.026f,.022f,-.079f),new Vector3(-.078f,.02f,-.016f),.022f,.019f);
            Piece(1,new Vector3(-.035f,.026f,-.071f),new Vector3(-.067f,.023f,-.029f),.023f,.021f);
            Piece(2,new Vector3(-.074f,.019f,-.026f),new Vector3(-.078f,.01f,.012f),.015f,.014f);
            for (int j=0;j<4;j++)
            {
                float x=(j-1.5f)*.028f,z=.090f-.011f*Mathf.Abs(j-1);
                var tip=new Vector3(x*1.18f,.012f,z);
                Piece(0,new Vector3(x,.031f,-.012f),tip,.0135f,.014f);
                Piece(1,new Vector3(x,.036f,-.01f),new Vector3(x*1.09f,.029f,z*.5f),.014f,.017f);
                Piece(2,new Vector3(x*1.1f,.022f,z*.56f),tip,.013f,.013f);
            }
            var mesh=new Mesh { name="Maria / pressure gloves",vertices=vertices.ToArray(),subMeshCount=4 };
            for (int i=0;i<4;i++) mesh.SetTriangles(faces[i],i);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            housing.Dispose();
            if (tray) Object.Destroy(tray.gameObject);
            Object.Destroy(pads);
            Object.Destroy(crystal);
            Object.Destroy(lens);
            Object.Destroy(glove);
            foreach (var m in paint) Object.Destroy(m);
        }
    }
}
