using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // The dimensioned sight line is fixed while the outer windows, sill and
    // instruments occupy different depths. The glass graphics use the same
    // design aperture so zoom never cuts a dial off the bottom of the screen.
    internal sealed class CockpitInterior : IDisposable
    {
        readonly GameObject root;
        public float Magnification { get; private set; } = 1;
        public Vector2 Shift { get; private set; }
        readonly CockpitControls controls;
        readonly Material alloy, phosphor;
        readonly Mesh structure;
        readonly MeshFilter sight;
        readonly Texture2D paint, lights;
        readonly CockpitRail switches;
        internal CockpitRail Switches => switches;
        static Vector3 Point(float x,float y,float z) => new Vector3((x-800)*z/900,(450-y)*z/900,z);

        enum Finish { Seal, Rubber, Body, Blue, Steel, Lip, Gold, Bronze, Glass, Cyan, Amber, Lamp, Black }
        static readonly int[] tint = {0x0b1017,0x1c222c,0x323946,0x435363,0x758994,0xbec6c8,
            0xf1a644,0x8c5c33,0x071923,0x7eecff,0xff9a29,0xff5733,0x05070b};

        // A strip for each metal, sampled along each face. Keep the centre
        // of the instruments dark, even on the day side of the orbit.
        const int Strip = 64;
        static Texture2D Atlas(bool glow)
        {
            var map = new Texture2D(tint.Length*Strip,Strip,TextureFormat.RGBA32,false) {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels = new Color32[map.width*map.height];
            var noise = new System.Random(1731);
            for (int i=0;i<tint.Length;i++)
            {
                int v = tint[i];
                Color c = new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
                if (glow && i!=(int)Finish.Cyan && i!=(int)Finish.Amber && i!=(int)Finish.Lamp)
                    c *= i==(int)Finish.Glass ? .65f : .28f;
                for(int row=0;row<Strip;row++)
                {
                    float t=row/(Strip-1f);
                    float grain=(float)noise.NextDouble()-.5f;
                    for(int col=0;col<Strip;col++)
                    {
                        float u=col/(Strip-1f);
                        float rim=Mathf.Pow(Mathf.Abs(2*u-1),12);
                        float brushed=grain*.12f+.10f*((float)noise.NextDouble()-.5f);
                        float value=.66f+.49f*t+.18f*rim+brushed;
                        if (i==(int)Finish.Glass) value=.77f+.48f*t;
                        if (i>=(int)Finish.Cyan) value=1;
                        Color pixel=c*value;
                        pixel.a=1;
                        pixels[row*map.width+i*Strip+col]=pixel;
                    }
                }
            }
            map.SetPixels32(pixels);
            map.Apply(false,true);
            return map;
        }

        public CockpitInterior(Transform parent)
        {
            root = new GameObject("Dragon / Pilot station");
            root.transform.SetParent(parent,false);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            alloy = new Material(shader) {name="Machined canopy"};
            paint = Atlas(false); lights = Atlas(true);
            alloy.SetTexture("_BaseMap",paint);
            alloy.SetFloat("_Metallic",.29f);
            alloy.SetFloat("_Smoothness",.38f);
            alloy.EnableKeyword("_EMISSION");
            alloy.SetTexture("_EmissionMap",lights);
            alloy.SetColor("_EmissionColor",Color.white);
            structure = new Fabricator().Build();
            Mount("Pressure frame",alloy).sharedMesh=structure;
            phosphor = new Material(shader) {name="Identification scope"};
            phosphor.SetColor("_BaseColor",new Color(.25f,.93f,1));
            phosphor.SetFloat("_Smoothness",.36f);
            phosphor.EnableKeyword("_EMISSION");
            phosphor.SetColor("_EmissionColor",new Color(.01f,.19f,.22f));
            sight = Mount("Hull signature",phosphor);
            controls = new CockpitControls(root.transform);
            switches = new CockpitRail(root.transform);
            root.SetActive(false);
        }

        MeshFilter Mount(string name, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(root.transform,false);
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.AddComponent<MeshFilter>();
        }

        public void Present(float blend,float lens,float aspect,FlightState flight,Mesh hull,bool reduced)
        {
            bool show = blend > .48f;
            if (show != root.activeSelf) root.SetActive(show);
            if (!show) return;
            float a = 2 * Mathf.Tan(lens * Mathf.Deg2Rad * .5f);
            float open = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,1,blend));
            Magnification = 1+1.18f*(1-open);
            root.transform.localScale = new Vector3(a*aspect*9/16*Magnification,a*Magnification,1);
            // Move the eye a few millimetres against the turn. Foreground
            // grips travel more than the braces, without changing the aim ray.
            float x = reduced ? 0 : -7 * Mathf.Clamp(flight.YawRate,-1,1);
            float y = reduced ? 0 : 5 * Mathf.Clamp(flight.PitchRate,-1,1);
            Shift = new Vector2(x, y);
            root.transform.localPosition = new Vector3(x*.884f*a*aspect/1600,-a*y*.884f/900,0);
            float bank = Mathf.Clamp(flight.Bank,-1,1);
            controls.Pose(Mathf.Clamp(flight.YawRate,-1,1),Mathf.Clamp(flight.PitchRate,-1,1),flight.Speed/flight.Tuning.BoostSpeed);
            if (sight.sharedMesh != hull) sight.sharedMesh = hull;
            if (hull == null) return;
            // Reuse the active Tripo contact at distant LOD, with independent
            // transform and paint. The enemy's own LODGroup is untouched.
            Quaternion tilt = Quaternion.Euler(-55,-32,reduced ? 0 : bank*16);
            float size = .074f / hull.bounds.size.magnitude;
            sight.transform.localScale = Vector3.one*size;
            sight.transform.localRotation = tilt;
            sight.transform.localPosition = Point(686,799,.755f)-tilt*hull.bounds.center*size;
        }

        public void Dispose()
        {
            controls.Dispose(); switches.Dispose();
            Object.Destroy(root); Object.Destroy(structure); Object.Destroy(alloy);
            Object.Destroy(phosphor); Object.Destroy(paint); Object.Destroy(lights);
        }

        // Build one indexed batch. At each bevel the two lips have different
        // depths, hence distinct normals that pick up the moving sun.
        sealed class Fabricator
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            void Face(Finish paint, params Vector3[] points)
            {
                int start = vertices.Count;
                float loX=1, hiX=-1, loY=1, hiY=-1;
                foreach(var p in points)
                {
                    loX=Mathf.Min(loX,p.x/p.z); hiX=Mathf.Max(hiX,p.x/p.z);
                    loY=Mathf.Min(loY,p.y/p.z); hiY=Mathf.Max(hiY,p.y/p.z);
                }
                foreach(var p in points)
                {
                    vertices.Add(p);
                    float u=Mathf.InverseLerp(loX,hiX,p.x/p.z);
                    float v=Mathf.InverseLerp(loY,hiY,p.y/p.z);
                    uv.Add(new Vector2(((int)paint+.01f+u*.98f)/tint.Length,v));
                }
                for (int i=2;i<points.Length;i++)
                {
                    Vector3 a = points[0], b = points[i-1], c = points[i];
                    bool front = Vector3.Dot(a,Vector3.Cross(b-a,c-a)) < 0;
                    triangles.Add(start);
                    triangles.Add(start+(front?i-1:i));
                    triangles.Add(start+(front?i:i-1));
                }
            }

            void Bar(float x,float y,float w,float h,float z,Finish color) =>
                Face(color,Point(x,y,z),Point(x+w,y,z),Point(x+w,y+h,z),Point(x,y+h,z));

            static Vector3[] Oct(float x,float y,float w,float h,float r,float z)
            {
                return new[]{Point(x+r,y,z),Point(x+w-r,y,z),Point(x+w,y+r,z),Point(x+w,y+h-r,z),
                    Point(x+w-r,y+h,z),Point(x+r,y+h,z),Point(x,y+h-r,z),Point(x,y+r,z)};
            }
            void Join(Vector3[] outer,Vector3[] inner,Finish color)
            {
                for(int i=0;i<outer.Length;i++)
                {
                    int j=(i+1)%outer.Length;
                    Face(color,outer[i],outer[j],inner[j],inner[i]);
                }
            }

            void Case(float x,float y,float w,float h,float z)
            {
                Vector3[] Rim(float inset,float dz) => Oct(x+inset,y+inset,w-2*inset,h-2*inset,26-inset*.66f,z+dz);
                var a=Rim(0,.09f);var b=Rim(6,.025f);var c=Rim(9,0);var d=Rim(18,0);var e=Rim(23,.019f);
                Join(a,b,Finish.Blue);Join(b,c,Finish.Steel);Join(c,d,Finish.Rubber);Join(d,e,Finish.Seal);Face(Finish.Glass,e);
                for(int i=0;i<2;i++)
                {
                    float u=i==0?x+14:x+w-14;
                    Fastener(u,y+31,z-.002f);
                    Fastener(u,y+h-31,z-.002f);
                }
            }

            void Fastener(float x,float y,float z)
            {
                Face(Finish.Black,Oct(x-4,y-4,8,8,2,z));
                Face(Finish.Steel,Oct(x-3,y-3,6,6,1,z-.002f));
                Bar(x-2,y-1,4,2,z-.003f,Finish.Seal);
            }

            void Brace(bool mirror)
            {
                // Raked canopy arch. Its outside panes give a separate glimpse
                // of the moving horizon on either side.
                Vector3 P(float x,float y,float z) => Point(mirror?1600-x:x,y,z);
                var stations = new[] {
                    new Vector3(298,-50,.75f), new Vector3(196,84,.94f),
                    new Vector3(118,233,1.16f), new Vector3(85,420,1.27f),
                    new Vector3(109,554,1.14f), new Vector3(265,714,1.04f) };
                float[] dx = {-32,-25,-20,-10,10,14,20,24,28,31};
                float[] dz = {.05f,.012f,-.012f,-.024f,-.028f,-.027f,-.02f,-.01f,.015f,.05f};
                Finish[] tones = {Finish.Seal,Finish.Steel,Finish.Blue,Finish.Body,Finish.Rubber,Finish.Seal,Finish.Bronze,Finish.Lip,Finish.Seal};
                Vector3 At(Vector3 p,int k) => P(p.x+dx[k],p.y,p.z+dz[k]);
                for(int i=1;i<stations.Length;i++)
                {
                    var a=stations[i-1];var b=stations[i];
                    for(int k=0;k<tones.Length;k++)
                        Face(tones[k],At(a,k),At(a,k+1),At(b,k+1),At(b,k));
                    if(i==stations.Length-1)continue;
                    var near=Vector3.Lerp(b,a,.093f);
                    Face(Finish.Seal,P(near.x-31,near.y,near.z-.04f),P(near.x+31,near.y,near.z-.04f),
                        P(b.x+31,b.y,b.z-.04f),P(b.x-31,b.y,b.z-.04f));
                    Face(Finish.Steel,P(b.x-30,b.y-3,b.z-.05f),P(b.x+30,b.y-3,b.z-.05f),
                        P(b.x+30,b.y,b.z-.05f),P(b.x-30,b.y,b.z-.05f));
                    Fastener(mirror?1600-b.x:b.x,b.y-8,b.z-.06f);
                }
                Face(Finish.Body,P(-60,480,1.06f),P(165,554,1.06f),P(382,722,1.06f),P(-60,796,1.06f));
                void Trim(float x,float y,float endX,float endY,float w,float z,Finish tone) =>
                    Face(tone,P(x,y,z),P(endX,endY,z),P(endX,endY+w,z),P(x,y+w,z));
                Trim(-60,478,165,552,7,1.04f,Finish.Steel);
                Trim(165,552,382,720,7,1.04f,Finish.Steel);
                Trim(-60,487,165,561,12,1.035f,Finish.Rubber);
                Trim(165,561,382,729,12,1.035f,Finish.Rubber);
                Trim(165,574,362,726,3,1.03f,Finish.Bronze);
                Trim(-30,550,248,624,53,1.015f,Finish.Blue);
                Trim(-30,562,248,636,43,1.005f,Finish.Seal);
                Trim(-20,675,265,742,6,.963f,Finish.Blue);
                for(int j=0;j<14;j++)
                {
                    float x=j*10, y=508+x*.33f;
                    Trim(x,y,x+5,y+1.65f,16,1.018f,j==11||j==12?Finish.Gold:Finish.Seal);
                }
                for(int j=0;j<3;j++)
                {
                    float x=168+41*j;
                    Fastener(mirror?1600-x:x,586+j*30,.982f);
                }
                Face(Finish.Bronze,P(-60,510,1.03f),P(165,580,1.03f),P(165,589,1.03f),P(-60,519,1.03f));
                Face(Finish.Seal,P(-10,661,.975f),P(318,725,.975f),P(312,980,.975f),P(-10,980,.975f));
                for(int i=0;i<9;i++)
                {
                    float x=174+i*13,y=717+i*2;
                    Bar(mirror?1593-x:x,y,7,21,.949f,i==6?Finish.Amber:Finish.Blue);
                }
            }

            void Dial(float x,float y,float radius)
            {
                Vector3[] Circle(float r,float z)
                {
                    var v=new Vector3[56];
                    for (int i=0;i<v.Length;i++)
                    {
                        float a=i*2*Mathf.PI/v.Length;
                        v[i]=Point(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,z);
                    }
                    return v;
                }
                var a=Circle(radius,.844f);var b=Circle(radius-5,.812f);
                var c=Circle(radius-12,.805f);var d=Circle(radius-17,.82f);
                Join(a,b,Finish.Steel);Join(b,c,Finish.Rubber);
                Join(c,d,Finish.Bronze);Face(Finish.Glass,d);
            }

            public Mesh Build()
            {
                Brace(false);Brace(true);
                // The coaming follows the bottom of the windscreen. A recessed
                // strip of telltales separates the scope and the outside world.
                Face(Finish.Rubber,Oct(170,687,1260,330,86,1.21f));
                Face(Finish.Blue,Oct(199,692,1202,320,84,1.17f));
                Face(Finish.Body,Oct(200,697,1200,320,83,1.065f));
                Face(Finish.Seal,Oct(524,655,552,350,67,1.04f));
                Face(Finish.Steel,Oct(530,660,540,350,67,1.01f));
                Face(Finish.Body,Oct(530,664,540,350,67,.999f));
                Bar(608,671,384,18,.99f,Finish.Seal);
                for(int i=0;i<28;i++)
                    Bar(614+13.4f*i,674,10,11,.98f,i<3 || i>=25 ? Finish.Amber:Finish.Rubber);
                Case(266,727,290,222,.862f);
                Case(566,694,468,235,.866f);
                Case(1044,727,290,222,.862f);
                Dial(364,817,77);
                for(int side=0;side<2;side++)
                {
                    float x=side==0?222:1346;
                    for(int j=0;j<5;j++)
                    {
                        float y=762+j*31;
                        Face(Finish.Black,Oct(x,y,32,22,4,.694f));
                        Bar(x+4,y+4,24,14,.687f,j==1?Finish.Cyan:j==2?Finish.Amber:Finish.Steel);
                        Bar(x+4,y+4,24,3,.684f,Finish.Lip);
                    }
                }
                var mesh=new Mesh {name="Canopy / alloy ribs, cable chases and instrument wells"};
                mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
