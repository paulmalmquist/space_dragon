using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>
    /// A compressed shopping plaza behind the closed arm of Jog. The only
    /// reference for the *inside* of this garden department is NR-10. The
    /// forecourt and parking layout are original staging, not a survey.
    /// The supplied transform is the nursery threshold, with +Z into the shop.
    /// </summary>
    public sealed class TownDriveStorefront : IDisposable
    {
        readonly List<Object> owned = new List<Object>();
        readonly GameObject root;

        public TownDriveStorefront(Transform parent)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            root = new GameObject("Home Depot · Lake Worth");
            root.transform.SetParent(parent, false);
            try { new Plaza(root.transform, owned).Build(); }
            catch { Dispose(); throw; }
        }

        public void Show(bool visible)
        {
            if (root && visible != root.activeSelf) root.SetActive(visible);
        }

        static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        public void Dispose()
        {
            Show(false);
            Release(root);
            foreach (var item in owned) Release(item);
            owned.Clear();
        }

        // One-time construction. The batches share a point-sampled paint atlas,
        // so adding a new finish does not add a draw call. No per-prop objects.
        sealed class Plaza
        {
            const int Cream = 0xd6c6aa, Stucco = 0xb6a58e, Orange = 0xf96411, Burnt = 0xb84811,
                Green = 0x15543d, Steel = 0x454b4c, Glass = 0x273c43, Silver = 0xb0b6b3,
                Concrete = 0xc2beb1, Shadow = 0x292926, White = 0xfff9e8, Yellow = 0xffb819;
            readonly Transform parent;
            readonly List<Object> owned;
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            readonly Dictionary<int,Vector2> swatches = new Dictionary<int,Vector2>();
            readonly Color32[] pixels = new Color32[16 * 16];
            readonly Material paint;
            // "signs" in SD_TOWN_FIXES bends the letters where they cut their corners, and paints the back of the tall sign.
            readonly bool signs = Fixes("signs");

            static bool Fixes(string key)
            {
                string asked = Environment.GetEnvironmentVariable("SD_TOWN_FIXES") ?? TownDriveExperience.OriginalRouteFixes;
                return asked == "1" || Array.IndexOf(asked.Split(','), key) >= 0;
            }

            public Plaza(Transform parent, List<Object> owned)
            {
                this.parent = parent;
                this.owned = owned;
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("The Town Drive lit shader is unavailable.");
                paint = new Material(shader) { name = "Plaza · architectural finishes" };
                owned.Add(paint);
                paint.SetFloat("_Smoothness", .27f);
            }

            public void Build()
            {
                Pavement();
                Warehouse();
                Submit("Warehouse · pickup and entrance");
                Portal();
                Submit("Garden center · shade and annuals");
                AccessLanes(true);
                if (Environment.GetEnvironmentVariable("SD_TOWN_FIXES") == "1") RoadBend();
                Lot();
                Submit("Forecourt · parking and lights");
                var texture = new Texture2D(16,16,TextureFormat.RGBA32,false)
                    { name = "Plaza · swatches", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                owned.Add(texture);
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                paint.SetTexture("_BaseMap", texture);
            }

            void Submit(string title, Material surface = null)
            {
                if (vertices.Count == 0) return;
                var mesh = new Mesh { name = title };
                owned.Add(mesh);
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                var go = new GameObject(title);
                go.transform.SetParent(parent,false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = surface ?? paint;
                vertices.Clear();
                triangles.Clear();
                uv.Clear();
            }

            Vector2 Sample(int color)
            {
                if (swatches.TryGetValue(color,out var coord)) return coord;
                int slot = swatches.Count;
                pixels[slot] = new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
                coord = new Vector2(((slot % 16)+.5f)/16,((slot / 16)+.5f)/16);
                swatches.Add(color,coord);
                return coord;
            }

            void Face(int color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                if (vertices.Count > 64000) Submit("Plaza · details");
                int i = vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                var st = Sample(color);
                for(int j=0;j<4;j++) uv.Add(st);
                triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
                triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
            }

            void Panel(int color, Vector3 center, Vector3 right, Vector3 up)
            {
                Face(color,center-right-up,center-right+up,center+right+up,center+right-up);
            }

            void Box(int color,float x,float y,float z,float w,float h,float d,float roll=0)
            {
                var p = new Vector3(x,y,z);
                var right = new Vector3(Mathf.Cos(roll),Mathf.Sin(roll),0)*(w*.5f);
                var up = new Vector3(-Mathf.Sin(roll),Mathf.Cos(roll),0)*(h*.5f);
                var depth = new Vector3(0,0,d*.5f);
                Panel(color,p-depth,right,up);
                Panel(color,p+depth,-right,up);
                Panel(color,p+up,right,depth);
                Panel(color,p-up,-right,depth);
                Panel(color,p+right,depth,up);
                Panel(color,p-right,-depth,up);
            }

            void Round(int color,float x,float y,float z,float r0,float r1,float height)
            {
                var p = new Vector3(x,y,z);
                var rise = new Vector3(0,height,0);
                var previous = Vector3.right;
                for(int i=1;i<=12;i++)
                {
                    float a = i*(Mathf.PI/6);
                    var dir = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    Face(color,p+previous*r0,p+rise+previous*r1,p+rise+dir*r1,p+dir*r0);
                    previous = dir;
                }
                // A closed top using six non-degenerate kites.
                for(int i=0;i<6;i++)
                {
                    float a = (2*i+1)*(Mathf.PI/6);
                    Vector3 Edge(float angle) => p+rise+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*r1;
                    Face(color,p+rise,Edge(a+Mathf.PI/6),Edge(a),Edge(a-Mathf.PI/6));
                }
            }

            // Each letter is drawn as a set of straight strokes on a 6x8 grid.
            // This avoids runtime font lookup and stays sharp on the approach.
            static string Glyph(char c)
            {
                switch(c)
                {
                    case 'A': return "080210506268 0464";
                    case 'C': return "601001071868";
                    case 'D': return "08004062664808";
                    case 'E': return "60000868 0454";
                    case 'G': return "6010010718686444";
                    case 'H': return "0008 6068 0464";
                    case 'I': return "0060 3038 0868";
                    case 'K': return "0008 6005 2468";
                    case 'M': return "0008 003460 6068";
                    case 'N': return "0008 0068 6068";
                    case 'O': return "105061675818070110";
                    case 'P': return "08005061635404";
                    case 'R': return "08005061635404 3468";
                    case 'T': return "0060 3038";
                    case 'U': return "000718586760";
                    default: throw new ArgumentException("Missing plaza letter: "+c);
                }
            }

            /// <summary>With `about`, the sign is read from behind: it's turned half round the upright line through here.</summary>
            void Sign(string text, float x,float y,float z,float width,float height,Vector2? about=null)
            {
                Vector3 Turned(Vector3 at) => about.HasValue ? new Vector3(2*about.Value.x-at.x,at.y,2*about.Value.y-at.z) : at;
                float sx=width/(text.Length*10-2);
                float sy=height/10;
                x-=width*.5f-sx;
                foreach(char c in text)
                {
                    if(c!=' ')
                    {
                        foreach(string stroke in Glyph(c).Split(' '))
                        {
                            double[] trace=DriveLettering.Points(stroke,signs);
                            Vector3 Point(int j) => new Vector3(x+(float)trace[j]*sx,y+(4-(float)trace[j+1])*sy,z);
                            float radius=.94f*Mathf.Min(sx,sy);
                            // Miter the channel-letter corners. Adjacent strokes
                            // share edges, including the seam on a closed O or D.
                            int last=trace.Length-2;
                            bool closed=trace[0]==trace[last]&&trace[1]==trace[last+1];
                            Vector3 Normal(Vector3 direction) => new Vector3(-direction.y,direction.x,0);
                            Vector3 Join(int j)
                            {
                                if(!closed && j==0)return Normal((Point(2)-Point(0)).normalized)*radius;
                                if(!closed && j==last)return Normal((Point(last)-Point(last-2)).normalized)*radius;
                                var a=(Point(j)-Point(j==0?last-2:j-2)).normalized;
                                var b=(Point(j==last?2:j+2)-Point(j)).normalized;
                                return Normal(a+b)*(radius/(1+a.x*b.x+a.y*b.y));
                            }
                            for(int k=2;k<trace.Length;k+=2)
                            {
                                var a=Point(k-2);var b=Point(k);
                                var before=Join(k-2);var after=Join(k);
                                var along=(b-a).normalized;
                                if(!closed && (along.x==0||along.y==0))
                                {
                                    if(k==2)a-=along*radius;
                                    if(k==last)b+=along*radius;
                                }
                                Face(White,Turned(a-before),Turned(a+before),Turned(b+after),Turned(b-after));
                            }
                        }
                    }
                    x+=sx*10;
                }
            }

            // Width and crowns in scene metres. The existing through road
            // ends at a police cordon. Both turns use the shopping side.
            static Vector3 LanePoint(double x,double z,float raise=0) =>
                new Vector3((float)(x-DrivePlazaLane.OriginX),(float)DrivePlazaLane.Height(x,z)+raise,
                    (float)(z-DrivePlazaLane.OriginZ));

            void AccessLanes(bool paintLines)
            {
                // Driveway cuts slope up over the existing pavement and then
                // run beside the original plaza parking, west of the lamp.
                foreach(double z in new[] { DrivePlazaLane.InCut, DrivePlazaLane.OutCut })
                {
                    double[] xs = { -643, -640, -634, -631, -626 };
                    for(int i=1;i<xs.Length;i++)
                    {
                        double a=xs[i-1], b=xs[i];
                        double w=i==1?4.7:3.32;
                        if (!paintLines)
                            Face(Steel,LanePoint(a,z-w),LanePoint(a,z+w),LanePoint(b,z+3.32),LanePoint(b,z-3.32));
                        else foreach (int side in new[] {-1,1})
                        {
                            double u=z+side*(w-.24),v=z+side*3.08;
                            Face(White,LanePoint(a,u-.055,.009f),LanePoint(a,u+.055,.009f),
                                LanePoint(b,v+.055,.009f),LanePoint(b,v-.055,.009f));
                        }
                    }
                }

                // The crossing over the closed arm is a raised asphalt table.
                // Sloping both ends avoids revealing the imported median.
                const double west=DrivePlazaLane.OutX-2.8, east=DrivePlazaLane.InX+2.8;
                double[] stations = { 158.18, 191, 202, 206, 210, 214, 218, 223, 231, 253, 256 };
                double[] left  = { -626, -626, -626, -626, -625, -623, -620, -618, west, west, west };
                double[] right = { -617.5, -617.5, -617.5, -615, -610, -604, -600, east, east, east, east };
                for(int i=1;i<stations.Length;i++)
                {
                    double a=stations[i-1],b=stations[i];
                    if (!paintLines)
                    {
                        Face(Steel,LanePoint(left[i-1],a),LanePoint(left[i],b),LanePoint(right[i],b),LanePoint(right[i-1],a));
                        // Fill the raised edges so road-level sightlines never
                        // show a hovering deck. Leave both kerb cuts open.
                        void Edge(double x0,double z0,double x1,double z1)
                        {
                            var start=LanePoint(x0,z0);
                            var end=LanePoint(x1,z1);
                            Face(Steel,start-Vector3.up*.32f,start,end,end-Vector3.up*.32f);
                        }
                        if (a>=191) Edge(left[i-1],a,left[i],b);
                        Edge(right[i],b,right[i-1],a);
                    }
                    else
                    {
                        // A centre stripe carries the eye through the bend.
                        void Stripe(double x0,double x1,int color)
                        {
                            Face(color,LanePoint(x0-.06,a,.011f),LanePoint(x1-.06,b,.011f),
                                LanePoint(x1+.06,b,.011f),LanePoint(x0+.06,a,.011f));
                        }
                        if (a>=191) Stripe(left[i-1]+.33,left[i]+.33,White);
                        Stripe(right[i-1]-.33,right[i]-.33,White);
                        if (a>=191) Stripe((left[i-1]+right[i-1])*.5,(left[i]+right[i])*.5,Yellow);
                    }
                }
                if (!paintLines) return;
                foreach(double z in new[] {DrivePlazaLane.InCut,DrivePlazaLane.OutCut})
                {
                    var p=LanePoint(-635.4,z);
                    for(int i=-3;i<=3;i++)
                        Box(White,p.x,p.y+.008f,p.z+i*.86f,1.75f,.015f,.35f);
                    var post=LanePoint(-632,z-4);
                    Round(Concrete,post.x,0,post.z,.205f,.205f,.52f);
                    Round(Yellow,post.x,.52f,post.z,.094f,.094f,.67f);
                    Round(White,post.x,1.02f,post.z,.099f,.099f,.052f);
                }
                // Chevron arrowheads lie flat on the drive. The van can
                // pull through and loop around the outer end of the row.
                void Arrow(float x,float y,float z,int direction)
                {
                    Box(White,x,y,z,.19f,.012f,1.68f);
                    var p=new Vector3(x,y+.008f,z+direction*.69f);
                    var across=Vector3.right*direction;
                    var ahead=new Vector3(0,0,direction);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var wing=p+across*(side*.83f)-ahead*.26f;
                        var v=p+ahead*.62f;
                        if(side==1) Face(White,wing,v,v+ahead*.31f,wing+ahead*.31f);
                        else Face(White,wing+ahead*.31f,v+ahead*.31f,v,wing);
                    }
                }
                foreach (double x in new[]{DrivePlazaLane.InX,DrivePlazaLane.OutX})
                {
                    int direction=x==DrivePlazaLane.InX?1:-1;
                    foreach(double z in new[]{240,267,287,303})
                    {
                        var p=LanePoint(x,z);
                        Arrow(p.x,p.y+.009f,p.z,direction);
                    }
                }
                // Stucco wayfinder panels framed in orange at the turn in.
                var sign=LanePoint(-614,187);
                foreach(float dx in new[]{-2f,2f})
                    Box(Steel,sign.x+dx,.88f,sign.z,.096f,1.76f,.096f);
                Box(Orange,sign.x,1.84f,sign.z,5.18f,1.48f,.14f);
                Box(Green,sign.x,1.84f,sign.z-.09f,5,.13f*10,.07f);
                Sign("GARDEN",sign.x,1.84f,sign.z-.131f,3.65f,.96f);
            }

            // Scenery beyond the closed Lantana arm. Continue the existing road
            // section tangent to its end, curving behind a stand of roadside trees.
            // Keep the crossing, barricades, route and physical boundaries intact.
            void RoadBend()
            {
                const float radius = 105f;
                Vector3 At(float s, float offset, float y)
                {
                    float angle = s / radius;
                    return new Vector3(40.634f + (radius + offset) * Mathf.Sin(angle), y,
                        -107.5f - radius + (radius + offset) * Mathf.Cos(angle));
                }
                for (int i = 0; i < 28; i++)
                {
                    float a = i * 6, b = a + 6;
                    void Strip(int color, float offset, float width, float y, float length = 6f)
                    {
                        float near = offset - width * .5f, far = offset + width * .5f;
                        Face(color, At(a, near, y), At(a, far, y),
                            At(a + length, far, y), At(a + length, near, y));
                    }
                    Strip(0x333842, 0, 26, .023f);
                    Strip(0x627044, 0, 5, .14f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Strip(Concrete, side * 13.14f, .28f, .18f);
                        Strip(Concrete, side * 17.1f, 2, .13f);
                        Strip(White, side * 12.45f, .13f, .034f);
                        if (i % 2 == 0)
                        {
                            Strip(White, side * 6, .13f, .036f, 4.5f);
                            Strip(White, side * 9.5f, .13f, .036f, 4.5f);
                        }
                        var p = At(b, side * (21 + i % 4), 0);
                        float crown = 3 + i % 3 * .6f;
                        Round(0x574535, p.x, -.1f, p.z, .26f, .16f, crown + 1);
                        Round(0x354828, p.x, crown - 1, p.z, 1.8f, 3.5f, 2);
                        Round(i % 2 == 0 ? 0x586833 : 0x4c612d, p.x, crown + 1, p.z, 3.5f, .9f, 2.4f);
                    }
                }
            }

            void Pavement()
            {
                // The existing terrain sits at -7 cm. Keep the pedestrian path,
                // the parked tyres and the nursery floor on a common zero datum.
                const int size=128;
                var pixels = new Color32[size*size];
                var rng = new System.Random(6316);
                for(int i=0;i<pixels.Length;i++)
                {
                    int shade=87+rng.Next(-18,19)+rng.Next(-9,10);
                    pixels[i]=new Color32((byte)shade,(byte)(shade+1),(byte)(shade+3),255);
                }
                var asphalt=new Texture2D(size,size,TextureFormat.RGBA32,true) {name="Plaza · aggregate"};
                owned.Add(asphalt);
                asphalt.SetPixels32(pixels);
                asphalt.Apply(true,true);
                var surface=new Material(paint) {name="Plaza · asphalt"};
                owned.Add(surface);
                surface.SetTexture("_BaseMap",asphalt);
                surface.SetFloat("_Smoothness",.17f);
                void Slab(float a,float b,float front,float back)
                {
                    Panel(Steel,new Vector3((a+b)*.5f,0,(front+back)*.5f),
                        new Vector3((b-a)*.5f,0,0),new Vector3(0,0,(back-front)*.5f));
                }
                // Stop east of the Jog continuation and its closed sidewalk.
                AccessLanes(false);
                Slab(-28,35,-88,-4);
                Slab(-92,-28,-16,-4);
                for(int j=0;j<vertices.Count;j++)uv[j]=new Vector2(vertices[j].x,vertices[j].z)/3;
                Submit("Plaza · asphalt",surface);
                Box(Concrete,-28.5f,-.036f,-2,127,.072f,4);
                for(int i=-29;i<=11;i++)Box(0x847f73,i*3+.34f,.003f,-2,.016f,.006f,4);
                Box(0x847f73,-28.5f,.003f,-2.25f,127,.006f,.016f);
                for(int i=0;i<10;i++)
                    Box(i%3==0?0xe1ddcd:0xebe7d8,0,.006f,-4.47f-i*.86f,3.62f,.012f,.43f);
                foreach(int side in new[]{-1,1})
                {
                    Box(White,side*1.87f,.007f,-10,.1f,.014f,12);
                    Box(0xf1b636,side*14.7f,.008f,-4.18f,24.9f,.016f,.13f);
                    Box(0x8e8a7e,side*2.59f,.006f,-3.6f,.75f,.012f,.47f);
                    for(int j=0;j<7;j++)Box(Steel,side*2.59f,.014f,-3.78f+j*.06f,.71f,.012f,.028f);
                }
            }

            void Warehouse()
            {
                // The large sign is on axis with the driver's view on Jog.
                // The garden entrance occupies its own bay to the right.
                Box(Cream,-50.5f,6,21,83,12,42);
                Box(Stucco,-50.5f,12.18f,21,83.5f,.36f,42.5f);
                Box(Orange,-50.5f,9.62f,-.18f,83,.85f,.4f);
                Box(Stucco,-50.5f,.58f,-.16f,83,1.16f,.41f);
                for(int i=-89;i<=-13;i+=7)
                {
                    Box(Stucco,i,5.9f,-.24f,.58f,11.8f,.6f);
                    if(i%3==0) Box(Silver,i,13.1f,7,5.4f,1.6f,3.1f);
                }

                for(int i=-84;i<=-68;i+=8)
                {
                    Box(Steel,i,2.93f,-.65f,7,5.86f,.18f);
                    Box(0x918b7d,i,2.8f,-.78f,6.61f,5.6f,.1f);
                    for(int j=1;j<12;j++) Box(0x6c6b60,i,j*.46f,-.86f,6.6f,.06f,.09f);
                    Box(0x333b3c,i,2.65f,-.89f,5.8f,.45f,.08f);
                }
                Box(Orange,-76,6.12f,-2,25.1f,.74f,4);
                Box(Steel,-76,7.78f,-.49f,14,2.48f,.85f);
                Sign("PICKUP",-76,7.78f,-.939f,10,1.78f);

                Box(Burnt,-42,11.52f,-1.75f,39,8.44f,5.25f);
                Box(Orange,-42,11.54f,-4.45f,38.7f,7.95f,.34f);
                Box(0x913b19,-42,15.89f,-1.75f,39.6f,.31f,6.02f);
                Sign("HOME DEPOT",-42,11.53f,-4.68f,34.6f,4.7f);
                Box(Glass,-42,3.6f,-.34f,34,7.2f,.62f);
                for(int j=0;j<16;j++)
                {
                    float x=-57.47f+j*2.06f;
                    Box(j%4==0?0x465d64:0x384f56,x,3.9f,-.7f,1.99f,6,.11f);
                    Box(0x617982,x,5.3f,-.77f,1.99f,1.3f,.055f);
                    Box(Silver,x-1,3.23f,-.76f,.081f,6.46f,.11f);
                }
                Box(Silver,-42,3.54f,-.83f,32.8f,.14f,.14f);
                Box(Orange,-42,1.23f,-.83f,32.8f,.11f,.15f);
                Box(Steel,-42,6.97f,-3.98f,34,.92f,8);
                Box(Orange,-42,7.06f,-8,34.2f,.83f,.35f);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(Burnt,-42+side*18,3.66f,-2.51f,3,7.32f,5);
                    Box(Orange,-42+side*18,3.6f,-5.06f,2.92f,7.2f,.16f);
                    Box(Steel,-42+side*8,3.29f,-7,.44f,6.58f,.48f);
                    Box(Yellow,-42+side*8,.6f,-7,.53f,1.2f,.58f);
                }
                for(int i=-90;i<-10;i+=3)Box(Yellow,i,.56f,-3.64f,.18f,1.12f,.18f);
                // Service wing and metal fence on the east end of the nursery.
                Box(Stucco,20,4.3f,22,22,8.6f,39);
                Box(Orange,20,7.68f,2.4f,22,.57f,.32f);
                Box(Steel,20,8.68f,22,22.4f,.21f,39.4f);
                for(int i=0;i<10;i++)
                {
                    var at=new Vector3(9.1f+TownDriveStreetProps.GardenBay*(i+.5f),0,.24f);
                    if(!TownDriveStreetProps.Place(TownDriveStreetProps.GardenFence,parent,at,Vector3.back)) { OldFence(); break; }
                }
            }

            void OldFence()
            {
                for(int j=0;j<=40;j++)
                    Box(Steel,9.1f+.53f*j,2.67f,.24f,j%4==0?.13f:.052f,5.34f,.13f);
                for(int j=1;j<6;j+=2) Box(Steel,19.7f,j,.24f,21.4f,.076f,.23f);
            }

            void Portal()
            {
                // The planted forecourt echoes the nursery. The actual opening
                // remains unobstructed for 5.8 m between these two side gates.
                const float front=-3.06f;
                Box(Steel,0,5.73f,-1.78f,18.4f,.38f,3.56f);
                Box(Green,0,5.96f,-3.59f,18.4f,.59f,.18f);
                Box(Orange,0,5.63f,-3.62f,18.4f,.13f,.23f);
                Box(Steel,0,6.02f,-3.75f,13.4f,2,.29f);
                Box(Green,0,6.02f,-3.93f,13.16f,1.84f,.09f);
                Sign("GARDEN CENTER",0,6.02f,-4.007f,12.08f,1.29f);
                for(int i=-8;i<=8;i++)
                    Box(0x6e7370,i,5.48f,-1.78f,.061f,.14f,3.56f);
                Box(Silver,0,5.36f,-1.87f,4.65f,.15f,.42f);
                Box(White,0,5.26f,-1.87f,4.51f,.077f,.32f);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(Steel,side*3.1f,2.77f,front,.4f,5.54f,.4f);
                    Box(Orange,side*3.1f,1.43f,front,.44f,2.86f,.44f);
                    Box(Concrete,side*3.1f,.13f,front,.59f,.26f,.59f);
                    Box(Steel,side*8.74f,2.77f,front,.28f,5.54f,.28f);
                    Box(Steel,side*5.97f,2.7f,-.23f,6.05f,5.4f,.45f);
                    Box(0x354642,side*5.97f,2.68f,-.52f,5.84f,5.28f,.14f);
                    for(int j=0;j<=25;j++)
                        Box(Silver,side*(3.04f+j*.233f),2.68f,-.61f,.027f,5.32f,.041f);
                    for(int j=0;j<=7;j++)
                        Box(Steel,side*5.96f,.4f+j*.68f,-.65f,5.93f,.045f,.072f);
                    // Removable posts with cast bases, black caps and reflective stripes.
                    float bx=side*2.22f;
                    Round(Steel,bx,0,-3.23f,.17f,.17f,.064f);
                    Round(Yellow,bx,.064f,-3.23f,.112f,.112f,1.08f);
                    Round(White,bx,.89f,-3.23f,.114f,.114f,.086f);
                    Round(Steel,bx,1.144f,-3.23f,.114f,.086f,.036f);
                    for(int j=0;j<3;j++) Planter(side*(4.1f+j*1.49f),-2.71f,.96f-j*.085f,j);
                }
                // A stack of strapped cartons and a nested row of carts.
                for(int i=0;i<5;i++)Box(0xad8051,-7.85f+i*.21f,.1f,-1.6f,.166f,.2f,1.1f);
                for(int i=0;i<3;i++)
                {
                    Box(0xcaa472,-7.43f,.45f+i*.51f,-1.6f,1,.482f,1.05f);
                    Box(White,-7.43f,.47f+i*.51f,-2.14f,.26f,.16f,.04f);
                }
                foreach(float x in new[]{-7.76f,-7.1f})Box(0x2e639b,x,.966f,-1.6f,.052f,1.56f,1.13f);
                for(int i=0;i<3;i++)
                {
                    float z=-2.3f-i*.35f;
                    Box(Orange,7.81f,.86f,z,.72f,.064f,1.01f);
                    Box(Orange,7.81f,.71f,z,.7f,.32f,.061f);
                    Box(Steel,7.81f,1.03f,z-.68f,.69f,.056f,.064f);
                    foreach(float x in new[]{7.51f,8.11f})
                    {
                        Box(Orange,x,.71f,z,.04f,.32f,1.09f);
                        Box(Silver,x,.6f,z-.67f,.04f,.87f,.04f);
                        Box(Silver,x,.19f,z,.039f,.04f,1.37f);
                        Box(Shadow,x,.089f,z-.68f,.072f,.17f,.17f);
                    }
                }
            }

            void Planter(float x,float z,float h,int variant)
            {
                Round(0x764636,x,0,z,.29f,.4f,h*.61f);
                Round(0xb56243,x,h*.56f,z,.428f,.422f,h*.1f);
                Round(0x493a2d,x,h*.66f,z,.38f,.38f,.015f);
                for(int i=0;i<15;i++)
                {
                    float angle=i*2.4f+variant;
                    float dx=Mathf.Cos(angle),dz=Mathf.Sin(angle);
                    var core=new Vector3(x,h*.69f,z);
                    var rim=core+new Vector3(dx*.32f,.29f+i%4*.056f,dz*.32f);
                    var span=new Vector3(-dz*.12f,0,dx*.12f);
                    var tip=rim+new Vector3(dx*.25f,-.17f,dz*.25f);
                    Face(i%3==0?0x719335:0x3e7239,core,rim+span,tip,rim-span);
                    Face(0x346139,core,rim-span,tip,rim+span);
                    if(i%2==0)
                    {
                        var c=rim+new Vector3(0,.089f,0);
                        int petals=variant==0?0xffc91d:variant==1?0xf3eae3:0xaf2b61;
                        Box(petals,c.x,c.y,c.z,.155f,.074f,.105f,dx);
                        Box(petals,c.x,c.y,c.z,.095f,.155f,.114f,dx);
                        Box(0xf69823,c.x,c.y,c.z-.057f,.046f,.046f,.02f);
                    }
                }
            }

            void Lot()
            {
                // The monument sits east of the closed Jog arm. Raised letters
                // are visible through the windshield before the turn signal.
                Box(Concrete,-21,1.12f,-82,12.6f,2.24f,2);
                for(int i=-1;i<=1;i+=2) Box(Steel,-21+i*4,6,-82,.87f,12,.83f);
                Box(Steel,-21,11.2f,-82,15,8,1.36f);
                Box(Orange,-21,12.6f,-82.73f,14.72f,4.91f,.17f);
                Box(Green,-21,8.79f,-82.73f,14.72f,2.44f,.17f);
                Sign("HOME DEPOT",-21,12.6f,-82.89f,13.54f,2.48f);
                Sign("GARDEN CENTER",-21,8.79f,-82.89f,13.56f,1.47f);
                if(signs)
                {
                    // A tall road sign is painted on both sides. This one's back faces the parking.
                    var middle=new Vector2(-21,-82);
                    Box(Orange,-21,12.6f,-81.27f,14.72f,4.91f,.17f);
                    Box(Green,-21,8.79f,-81.27f,14.72f,2.44f,.17f);
                    Sign("HOME DEPOT",-21,12.6f,-82.89f,13.54f,2.48f,middle);
                    Sign("GARDEN CENTER",-21,8.79f,-82.89f,13.56f,1.47f,middle);
                }
                foreach(float x in new[]{-27,34})
                {
                    Box(Concrete,x,.11f,-51,1.66f,.22f,72);
                    for(int j=0;j<33;j++)
                    {
                        float z=-85+j*2.1f;
                        Box(j%3==0?0x5b743e:0x445e38,x,.69f,z,1.46f,.94f+.18f*Mathf.Cos(j),2.11f);
                    }
                    foreach(float z in new[]{-20,-46,-72})
                    {
                        Box(Concrete,x,1,z,.82f,2,.82f);
                        Box(Steel,x,6.2f,z,.2f,12.4f,.2f);
                        Box(Steel,x,12.1f,z,4.2f,.12f,.23f);
                        foreach(float dx in new[]{-1.84f,1.84f})
                        {
                            Box(Steel,x+dx,12.22f,z,.98f,.24f,.64f);
                            Box(White,x+dx,12.057f,z,.89f,.09f,.57f);
                        }
                    }
                }
                Box(Concrete,-21.5f,.11f,-87,10,.22f,1.55f);
                Box(Concrete,24,.11f,-87,18,.22f,1.55f);
                const float pitch=3.2f;
                var rng=new System.Random(55);
                int[] finishes = { 0xe3e0d8,0x788e9b,0x3a454d,0x9a2d24,0x938c7d,0x183c56 };
                for(int row=0;row<4;row++)
                {
                    float z=-16.42f-16*row;
                    for(int side=-1;side<=1;side+=2)
                    {
                        for(int i=0;i<=7;i++)
                        {
                            float line=side*(1.85f+i*pitch);
                            // The inbound aisle ends at the open drive-through bay.
                            // The western aisle stays clear through all four rows.
                            bool inbound = side>0 && row>0;
                            if (!(inbound && i==1 || side<0 && i==2))
                                Box(0xe4e2d5,line,.006f,z,.089f,.012f,6.13f);
                            if(i==7)continue;
                            if (side>0 && (i==0 || inbound && i==1) || side<0 && (i==1 || i==2)) continue;
                            float x=line+side*pitch*.5f;
                            Box(Concrete,x,.069f,z+2.75f,1.7f,.138f,.19f);
                            if(rng.Next(10)<4)continue;
                            Car(x+(float)(rng.NextDouble()-.5)*.27f,z+(float)(rng.NextDouble()-.5)*.37f,
                                finishes[rng.Next(finishes.Length)],rng.Next(3)==0,rng.Next(2)==0);
                        }
                    }
                    if(row==1) Submit("Parking stalls · near");
                }
            }

            void Car(float x,float z,int color,bool high,bool facing)
            {
                float h=high?1.69f:1.41f;
                Box(Shadow,x,.014f,z,1.91f,.019f,4.24f);
                Box(Shadow,x,.35f,z,1.74f,.25f,4.08f);
                Box(color,x,.69f,z,1.94f,.73f,4.41f);
                Box(color,x,h,z,1.65f,.116f,high?2.84f:2.29f);
                foreach(int side in new[]{-1,1})
                {
                    float top=high?1.42f:1.145f;
                    Face(Glass,new Vector3(x+side*.93f,1.04f,z-side*1.67f),
                        new Vector3(x+side*.82f,h,z-side*top),
                        new Vector3(x+side*.82f,h,z+side*top),new Vector3(x+side*.93f,1.04f,z+side*1.67f));
                    Face(Glass,new Vector3(x+side*.93f,1.04f,z+side*1.67f),
                        new Vector3(x+side*.82f,h,z+side*top),
                        new Vector3(x-side*.82f,h,z+side*top),new Vector3(x-side*.93f,1.04f,z+side*1.67f));
                    Box(Steel,x+side*.879f,(h+1.04f)*.5f,z,.126f,h-1.04f,.113f);
                    if(z>-24)
                    {
                        // The player passes these cars at walking distance.
                        Box(Steel,x+side*.974f,.425f,z,.028f,.074f,2.24f);
                        Box(Glass,x+side*.976f,.72f,z,.015f,.58f,.012f);
                        Box(Silver,x+side*.974f,1.04f,z,.024f,.03f,3.27f);
                        Box(Steel,x+side*1.03f,1.09f,z+(facing?1:-1),.23f,.14f,.21f);
                        Box(color,x+side*1.035f,1.16f,z+(facing?1:-1),.23f,.048f,.21f);
                        Box(0x2f3234,x,.69f,z+side*2.206f,1.02f,.295f,.03f);
                        for(int j=0;j<2;j++)
                            Box(Silver,x+side*.993f,.935f,z+(j*1.23f-.22f)*(facing?-1:1),.059f,.039f,.166f);
                    }
                    Box(Steel,x,.411f,z+2.218f*side,1.84f,.116f,.069f);
                    Box(0xc8c3b2,x,.648f,z+2.238f*side,.4f,.2f,.045f);
                    for(int end=-1;end<=1;end+=2)
                    {
                        Box((end>0)==facing?White:0xaa2016,x+side*.69f,.84f,z+2.21f*end,.49f,.188f,.06f);
                        float axle=z+end*1.44f;
                        for(int j=0;j<8;j++)
                        {
                            float angle=j*Mathf.PI/4;
                            Vector3 Tire(float radius,float turn,float distance) =>
                                new Vector3(x+side*distance,.35f+radius*Mathf.Cos(turn),
                                    axle+side*radius*Mathf.Sin(turn));
                            const float step=Mathf.PI/4;
                            Face(Shadow,Tire(.35f,angle,1.007f),Tire(.35f,angle,.79f),
                                Tire(.35f,angle+step,.79f),Tire(.35f,angle+step,1.007f));
                            Face(Shadow,Tire(.35f,angle,1.007f),Tire(.35f,angle+step,1.007f),
                                Tire(.211f,angle+step,1.007f),Tire(.211f,angle,1.007f));
                        }
                        Panel(Silver,new Vector3(x+side, .35f,axle),
                            new Vector3(0,0,side*.21f),new Vector3(0,.21f,0));
                        if(z>-24)
                        {
                            for(int i=0;i<5;i++)
                            {
                                float a=i*Mathf.PI*.4f;
                                var spoke=new Vector3(x+side*1.004f,.35f+.121f*Mathf.Cos(a),axle+.121f*Mathf.Sin(a));
                                Panel(Steel,spoke,new Vector3(0,0,side*.04f),new Vector3(0,.04f,0));
                            }
                        }
                    }
                }
            }
        }
    }
}
