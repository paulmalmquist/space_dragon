using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        sealed partial class OscarOptics
        {
            // A small palette: bottom, side, roof, pipes, lit windows, signal
            // lamps. Oriented boxes and rail sections share one mesh and draw.
            Texture2D Foundry()
            {
                Color32[] colors =
                {
                    new Color32(2,4,9,255), new Color32(10,14,22,255),
                    new Color32(37,48,58,255), new Color32(144,73,21,255),
                    new Color32(255,162,39,255), new Color32(79,227,255,255),
                    new Color32(198,50,36,255), new Color32(206,189,123,255)
                };
                var atlas = Texture("Foundry",colors.Length,1,colors,false);
                atlas.filterMode = FilterMode.Point;
                return atlas;
            }

            Mesh LandingPad()
            {
                var v = new List<Vector3>();
                var f = new List<int>();
                var uv = new List<Vector2>();
                void Surface(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tint)
                {
                    Quad(f,v.Count);
                    v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                    var sample = new Vector2((tint+.5f)/8,.5f);
                    uv.Add(sample); uv.Add(sample); uv.Add(sample); uv.Add(sample);
                }
                const int count = 72;
                for (int i=0;i<count;++i)
                {
                    float a = i*2*Mathf.PI/count, b = (i+1)*2*Mathf.PI/count;
                    var left = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var right = new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                    void Band(float r1,float y1,float r2,float y2,int tint)
                    {
                        Surface(left*r1+Vector3.up*y1,right*r1+Vector3.up*y1,
                            right*r2+Vector3.up*y2,left*r2+Vector3.up*y2,tint);
                    }
                    bool light = i%9 == 4;
                    Band(0,0,10,0,1);
                    Band(10,0,10.73f,0,i%6 < 5 ? 7 : 1);
                    Band(10.73f,0,16,0,1);
                    Band(16,0,16.3f,0,0);
                    Band(16.3f,0,24,0,i%9 == 0 ? 1 : 2);
                    Band(24,0,24.86f,0,i%9 == 0 ? 0 : 5);
                    Band(24.86f,0,28,0,i%2 == 0 ? 0 : 3);
                    Band(28,0,30,-1,light ? 5 : 2);
                    Band(30,-1,30,-1.7f,i%3 == 0 ? 4 : 1);
                    Band(30,-1.7f,28,-4.2f,i%2 == 0 ? 1 : 2);
                    Band(28,-4.2f,22,-4.2f,0);
                    Band(22,-4.2f,20,-6,i%18 < 4 ? 3 : 1);
                    Band(20,-6,16,-6,0);
                    Band(16,-6,15,-7,5);
                    Band(15,-7,0,-7.5f,1);
                    if (light)
                    {
                        Band(26.5f,0,26.5f,1.55f,2);
                        Band(26.5f,1.55f,26.5f,2.3f,5);
                        Band(26.5f,2.3f,25.5f,2.3f,7);
                        Band(25.5f,2.3f,25.5f,1.55f,5);
                        Band(25.5f,1.55f,25.5f,0,2);
                    }
                }
                // Two cuts of the central landing chevron meet on the surface
                // centreline. Its paint is offset a centimetre from the deck.
                for (int s=-1;s<=1;s+=2)
                    Surface(new Vector3(0,.01f,5),new Vector3(s*6,.01f,-3),
                        new Vector3(s*6,.01f,-6),new Vector3(0,.01f,2),7);
                return Geometry("Landing deck / 30m",v,f,uv);
            }

            readonly Mesh[] harbours = new Mesh[OscarWorlds.All.Length];
            Mesh Port(int world)
            {
                if (harbours[world]) return harbours[world];
                var v = new List<Vector3>();
                var f = new List<int>();
                var uv = new List<Vector2>();

                void Face(int color,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
                {
                    Quad(f,v.Count);
                    v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                    var swatch = new Vector2((color+.5f)/8,.5f);
                    uv.Add(swatch); uv.Add(swatch); uv.Add(swatch); uv.Add(swatch);
                }

                // Units are fractions of the world radius. The exclusion
                // sphere is r=1.47, including roofs and navigation beacons.
                const float loop = 1.229f;
                static Vector3 Ray(float angle) => new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                void Box(float angle,float distance,float bottom,float width,float height,
                    float length,int wall,int roof)
                {
                    var dir = Ray(angle);
                    var left = Vector3.Cross(Vector3.up,dir)*(.5f*width);
                    var far = dir*(.5f*length);
                    var top = Vector3.up*height;
                    var p = dir*distance+Vector3.up*bottom;
                    var a = p+left-far; var b = p-left-far; var c = p-left+far; var d = p+left+far;
                    Face(0,a,b,c,d);
                    Face(roof,d+top,c+top,b+top,a+top);
                    Face(wall,a,b,b+top,a+top);
                    Face(1,b,c,c+top,b+top);
                    Face(wall,c,d,d+top,c+top);
                    Face(0,d,a,a+top,d+top);
                }
                void Rail(float r,float h,float width,int metal)
                {
                    const int n = 192;
                    float half = width*.5f;
                    for (int i=0;i<n;++i)
                    {
                        var a = Ray(i*2*Mathf.PI/n);
                        var b = Ray((i+1)*2*Mathf.PI/n);
                        var cap = Vector3.up*(h+half); var keel = Vector3.up*(h-half);
                        Face(metal,a*(r-half)+cap,b*(r-half)+cap,b*(r+half)+cap,a*(r+half)+cap);
                        Face(metal,a*(r+half)+cap,b*(r+half)+cap,b*(r+half)+keel,a*(r+half)+keel);
                        Face(metal,a*(r-half)+cap,b*(r-half)+cap,b*(r-half)+keel,a*(r-half)+keel);
                    }
                }

                Rail(loop,0,.023f,2);
                Rail(loop-.034f,.015f,.009f,world == Viera ? 5 : 4);
                Rail(loop+.047f,-.008f,.012f,world == Viera ? 2 : 3);
                int stops = world == Viera ? 8 : world == Forge ? 12 : 18;
                var random = new System.Random(487);
                for (int i=0;i<stops;i++)
                {
                    float a = (i+.56f)*2*Mathf.PI/stops;
                    Box(a,loop,-.051f,.172f,.067f,.183f,1,2);
                    Box(a,loop,-.024f,.151f,.009f,.187f,4,2);
                    Box(a+.11f,loop,-.019f,.019f,.04f,.118f,3,4);
                    Box(a-.11f,loop,-.019f,.019f,.04f,.118f,3,4);
                    if (world == Market)
                    {
                        // The floating bazaar is a chain of shaded stalls.
                        // Each quay climbs in steps towards a gilded clock spire.
                        for (int j=-2;j<=2;++j)
                        {
                            float lane = a+j*.025f;
                            float deck = loop+(float)(random.NextDouble()-.5)*.098f;
                            float h = .021f+.092f*(1-Mathf.Abs(j)*.47f)*(float)(.5+random.NextDouble());
                            Box(lane,deck,.016f,.029f,h,.058f,2,3);
                            Box(lane,deck,h+.007f,.025f,.006f,.059f,4,1);
                            Box(lane,deck,h+.017f,.037f,.011f,.067f,3,j == 0 ? 4 : (j+i)%2 == 0 ? 6 : 7);
                            if (j == 0)
                            {
                                Box(a,deck,h+.028f,.008f,.054f,.008f,3,4);
                                Box(a,deck,h+.082f,.013f,.012f,.013f,5,5);
                            }
                        }
                    }
                    else if (world == Forge)
                    {
                        // Slipways and crane booms above an open keel.
                        for (int j=-1;j<=1;j+=2)
                        {
                            float edge = a+j*.054f;
                            Box(edge,loop,.016f,.037f,.147f,.05f,2,3);
                            Box(edge,loop-.032f,.13f,.033f,.023f,.244f,2,7);
                            Box(edge,loop-.15f,.121f,.024f,.034f,.026f,4,4);
                        }
                        Box(a,loop,.026f,.062f,.035f,.195f,3,3);
                    }
                    else
                    {
                        // Paired docking jaws on Viera's mooring ring.
                        for(int j=-1;j<=1;j+=2)
                        {
                            float side = a+j*.075f;
                            Box(side,loop,-.124f,.052f,.248f,.114f,2,7);
                            Box(side,loop,-.045f,.056f,.09f,.12f,5,5);
                        }
                    }
                }
                return harbours[world] = Geometry("Port / "+OscarWorlds.All[world].Id,v,f,uv);
            }
        }
    }
}
