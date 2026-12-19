using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    internal sealed partial class TownDrivePlanting
    {
        // A patch is one opaque, two-sided mesh. Model the outlines rather than
        // stacking transparent cards, especially for the driver's low sight line.
        private sealed class Foliage
        {
            private readonly List<Vector3> points = new List<Vector3>(4096);
            private readonly List<Vector2> uv = new List<Vector2>(4096);
            private readonly List<int> indices = new List<int>(12288);
            private readonly System.Random rng = new System.Random(4087);
            private float Pick(float min, float max) => min + (max-min)*(float)rng.NextDouble();
            private static Vector3 Axis(float angle) => new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            private static Vector3 Right(Vector3 forward) => new Vector3(forward.z,0,-forward.x);
            private const float Spiral = 2.399963f;

            private const int Emerald=0, Lime=1, Croton=2, Coral=3,
                Sage=4, Silver=5, Grass=6, Straw=7, Rush=8, Moss=9,
                Pink=10, Violet=11, Mulch=12, Bark=13, Gold=14, Deep=15;
            private static readonly int[] Colours =
            {
                0x497844,0x8ca444,0x973f2e,0xd94831,
                0x658456,0x719477,0x778447,0xb3985c,
                0x486d37,0x657736,0xbb7a85,0x8c73bd,
                0x544032,0x73523a,0xf0a838,0x2e533a
            };

            // A dark petiole, midrib, veins and edge variation hold up at the
            // doorway. Leave a four-pixel gutter for the lower mip levels.
            public static Texture2D MakeAtlas()
            {
                const int tile = 64, size = tile*4;
                var tex = new Texture2D(size,size,TextureFormat.RGBA32,true)
                {
                    name="Town Drive · leaf surfaces", wrapMode=TextureWrapMode.Clamp,
                    filterMode=FilterMode.Trilinear
                };
                var pixels = new Color32[size*size];
                var random = new System.Random(223);
                for (int slot=0; slot<Colours.Length; slot++)
                for (int row=0; row<tile; row++)
                for (int col=0; col<tile; col++)
                {
                    int rgb = Colours[slot];
                    float x = Mathf.Abs(col-31.5f)/28f, t = Mathf.Clamp01((row-4)/55f);
                    float grain = (float)random.NextDouble()-.5f;
                    float light = .53f+.60f*t+.070f*grain;
                    if (slot==Bark || slot==Mulch)
                        light = .96f+.32f*grain+.06f*Mathf.Sin(.91f*row+.3f*col);
                    else
                    {
                        light += .23f*Mathf.Clamp01(1-9*x);
                        light += .052f*Mathf.Sin(t*71-10*x);
                        if (slot==Croton) light+=.15f*Mathf.Sin(19*x+17*t);
                        if (slot==Lime) light+=.11f*Mathf.Clamp01((x-.75f)*5);
                    }
                    int px=(slot%4)*tile+col, py=(slot/4)*tile+row;
                    pixels[px+py*size]=new Color32(Channel(rgb>>16,light),Channel(rgb>>8,light),Channel(rgb,light),255);
                }
                tex.SetPixels32(pixels);
                tex.Apply(true,true);
                return tex;
            }
            private static byte Channel(int value,float light) => (byte)Mathf.Clamp((value & 255)*light,0,255);

            private void Point(Vector3 p, int slot, float u, float v)
            {
                points.Add(p);
                uv.Add(new Vector2((slot%4+.07f+.86f*u)*.25f,(slot/4+.07f+.86f*v)*.25f));
            }

            private void Tri(int a,int b,int c)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            // Folded leaves follow an arch. The outer edges relax towards the
            // tip. Narrow grass and stems use a simpler ribbon cross-section.
            private void Blade(Vector3 root,Vector3 run,float rise,float bow,float width,
                               int slot,int steps=3,bool fold=false)
            {
                Vector3 across=Right(run).normalized * (.5f*width);
                int stride=fold ? 3 : 2;
                for (int k=0;k<=steps;k++)
                {
                    float t=(float)k/steps;
                    float swell = fold ? Mathf.Sin(t*Mathf.PI)*.965f+.035f : 1-.94f*t*t;
                    var p=root+run*t+Vector3.up*((rise+bow*(1-t))*t);
                    var edge=across*swell;
                    int i=points.Count;
                    Point(p-edge,slot,0,t);
                    if (fold) Point(p+Vector3.up*(swell*width*.115f),slot,.5f,t);
                    Point(p+edge,slot,1,t);
                    if (k==0) continue;
                    for (int j=i;j<i+stride-1;j++)
                    {
                        Tri(j-stride,j,j+1);
                        Tri(j-stride,j+1,j-stride+1);
                    }
                }
            }

            private void Rosette(Vector3 at,float scale,int tone,int heart)
            {
                float start=Pick(0,6);
                for(int i=0;i<15;i++)
                {
                    float inner=i/14f;
                    float length=Pick(.86f,1.09f)*scale;
                    var run=Axis(start+Spiral*i)*((.39f-.3f*inner)*length);
                    Blade(at,run,(.06f+.43f*inner)*length,.46f*length,
                        .105f*length,i>9?heart:(i%4==1?Emerald:tone),5,true);
                }
            }

            private void Fan(Vector3 at,float size)
            {
                for (int i=0;i<8;i++)
                {
                    var outwards=Axis(i*Spiral);
                    float length=size*Pick(.83f,1.06f);
                    float rise=(.2f+i*.059f)*length;
                    Vector3 run=outwards*((.41f-.039f*i)*length);
                    var hub=at+run+Vector3.up*rise;
                    Blade(at,run,rise,0,.038f*size,Sage,1);
                    // Radiating sectors overlap at the hub and split at the tips.
                    for (int j=-5;j<=5;j++)
                    {
                        float angle=j*.21f;
                        Vector3 ray=outwards*(Mathf.Cos(angle)*.65f)+Right(outwards)*Mathf.Sin(angle);
                        float r=length*Pick(.39f,.49f);
                        Blade(hub,ray*r,(.08f+i*.08f)*r*Mathf.Cos(angle),
                            .27f*r,.111f*length,(i+j)%3==0?Silver:Sage);
                    }
                }
            }

            private void Tuft(Vector3 at,float size,int baseTone,int tip,int strands)
            {
                float start=Pick(0,6);
                for(int i=0;i<strands;i++)
                {
                    var axis=Axis(start+i*Spiral);
                    float length=size*Pick(.78f,1.1f);
                    float spread=Pick(.12f,.94f);
                    Vector3 p=at+axis*(spread*size*.10f);
                    Blade(p,axis*(spread*length*.53f),length*(1-spread*.65f),
                        .47f*length,.046f*size,i%7==0?Straw:baseTone);
                    if (i%4!=0)continue;
                    var stalk=axis*(length*spread*.38f);
                    Blade(p,stalk,length,0,.022f*size,baseTone,1);
                    Blade(p+stalk+Vector3.up*length,stalk*.32f,.20f*size,.08f*size,.063f*size,tip,2,true);
                }
            }

            private void BarkRing(float radius)
            {
                for (int i=0;i<18;i++)
                {
                    var p=Axis(i*Mathf.PI/9f);
                    var q=Axis((i+1)*Mathf.PI/9f);
                    int slot=i%4==0 ? Bark : Mulch;
                    int n=points.Count;
                    Point(Vector3.up*.103f,slot,.5f,.5f);
                    Point(p*radius-Vector3.up*.005f,slot,0,1);
                    Point(q*radius-Vector3.up*.005f,slot,1,1);
                    Tri(n,n+1,n+2);
                }
            }

            public void WindowBox(int i)
            {
                Rosette(new Vector3(.18f,0,.10f),1.08f,i%2==0?Deep:Emerald,i%2==0?Croton:Lime);
                Rosette(new Vector3(-.32f,0,-.21f),.76f,Emerald,i==1?Gold:Coral);
                Tuft(new Vector3(-.36f,0,.32f),.40f,Lime,Straw,23);
                Tuft(new Vector3(.30f,0,-.40f),.32f,Sage,Gold,19);
            }

            public void PalmGarden()
            {
                BarkRing(1.65f);
                Fan(new Vector3(-.68f,0,.31f),.94f);
                Rosette(new Vector3(.88f,0,-.48f),.93f,Lime,Coral);
                Rosette(new Vector3(-.28f,0,-.94f),.85f,Emerald,Croton);
                Tuft(new Vector3(.24f,0,1.14f),.46f,Moss,Straw,25);
                Tuft(new Vector3(.05f,0,-1.48f),.51f,Sage,Pink,28);
            }

            public void TreeRing(int i)
            {
                BarkRing(1.03f);
                float shift=Pick(0,6);
                if(i%3==0) Fan(Axis(shift)*.57f,.92f);
                for(int j=1;j<7;j++)
                {
                    var p=Axis(shift+j*.9f)*Pick(.69f,1.10f);
                    if (j==3 && i%2==0)Rosette(p,.92f,Deep,Croton);
                    else Tuft(p,Pick(.33f,.69f),i%2==0?Moss:Sage,i%4==1?Pink:Straw,14);
                }
            }

            public void Reeds(int i)
            {
                for (int j=-3;j<=3;j++)
                {
                    var p=new Vector3(Pick(-.38f,.28f),0,j*.44f);
                    float h=Pick(.76f,1.23f)*(1-.10f*Mathf.Abs(j));
                    Tuft(p,h,j%3==0?Moss:Rush,i%3==1?Violet:Straw,20);
                    if (j==0 || j==2) Rosette(p+Vector3.right*.32f,h,Emerald,Lime);
                }
            }

            public void Island(int station,float heading)
            {
                var axis=Axis(heading);
                BarkRing(.98f);
                for (int i=-3;i<=3;i++)
                {
                    if (i==0)continue;
                    var p=axis*(i*.93f)+Right(axis)*Pick(-.49f,.49f);
                    Tuft(p,Pick(.38f,.59f),station%96==0?Sage:Grass,i%3==0?Straw:Pink,16);
                }
            }

            public Mesh Finish(string name)
            {
                var mesh=new Mesh { name=name };
                mesh.SetVertices(points);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                points.Clear(); uv.Clear(); indices.Clear();
                return mesh;
            }
        }
    }
}
