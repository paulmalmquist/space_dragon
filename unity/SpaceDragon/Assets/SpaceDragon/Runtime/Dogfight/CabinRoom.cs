using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// The walkable volume in dragon_cabin/v1, looking aft down +Z. The camera,
    /// Core and interactive consoles belong to the encounter. No collision proxies.
    /// </summary>
    internal sealed partial class CabinRoom : IDisposable
    {
        readonly GameObject root;
        readonly Mesh shell, lamps;
        readonly Mesh contact;
        readonly Material shade;
        readonly Texture2D falloff;
        readonly Material alloy, pulse;
        readonly Texture2D paint, grain;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public CabinRoom(Transform parent,bool crew)
        {
            root = new GameObject("Evenfall / chest");
            root.transform.SetParent(parent, false);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            alloy = new Material(Resources.Load<Shader>("CabinPortrait")) { name = "Cabin / brushed metal and fabric" };
            paint = TrimSheet();
            grain = Grain();
            alloy.SetTexture("_BaseMap", paint);
            alloy.SetTexture("_Detail", grain);
            alloy.SetFloat("_Kind", 4);

            pulse = new Material(shader) { name = "Cabin / pulse guides" };
            pulse.SetColor("_BaseColor", Color.black);
            pulse.SetFloat("_Smoothness", .15f);
            pulse.EnableKeyword("_EMISSION");
            Tick(0, 0);

            var yard = new Shipyard();
            yard.Assemble();
            if (crew) foreach (var post in CrewPost.Posts) yard.FitSeat(post);
            shell = yard.Frame.Bake("Cabin / five seats and pressure shell");
            lamps = yard.Guides.Bake("Cabin / recessed light guides");
            Mount(shell, alloy);
            Mount(lamps, pulse);

            if (crew)
            {
                contact=ContactMesh();
                falloff=SoftEdge();
                shade=new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name="Crew / contact shadow" };
                shade.SetTexture("_BaseMap",falloff);
                shade.SetColor("_BaseColor",new Color(.01f,.014f,.028f,.70f));
                shade.SetFloat("_Surface",1);
                shade.SetFloat("_Blend",0);
                shade.SetFloat("_ZWrite",0);
                shade.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                shade.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                shade.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                shade.SetOverrideTag("RenderType","Transparent");
                shade.renderQueue=(int)RenderQueue.Transparent;
                Mount(contact,shade);
            }

            // Leave the clerestory, windows and spine glazing open to the same
            // infinite sky as the flight view. Borrow the original resources.
            var stars = GameObject.Find("Space.starfield.background-only");
            if (!OrbitDetail.Legacy && stars && stars.TryGetComponent<MeshFilter>(out var field)
                && stars.TryGetComponent<MeshRenderer>(out var starlight) && field.sharedMesh
                && field.sharedMesh.name == "Orbital starfield")
                Mount(field.sharedMesh, starlight.sharedMaterial);
        }

        Transform Mount(Mesh mesh, Material material)
        {
            var part = new GameObject(mesh.name);
            part.transform.SetParent(root.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = part.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return part.transform;
        }

        public void Tick(float clock, float hit01)
        {
            var calm = new Color(.19f, .78f, 1.05f) * (.86f + .14f * Mathf.Cos(clock * 2));
            pulse.SetColor(EmissionColor, Color.Lerp(calm, new Color(1.8f, .19f, .04f), hit01));
        }

        public void Dispose()
        {
            RemoveHardware();
            Release(root);
            Release(shell);
            Release(contact);
            Release(shade);
            Release(falloff);
            Release(lamps);
            Release(alloy);
            Release(pulse);
            Release(paint);
            Release(grain);
        }

        // Fixed contact patches under each boot and seat insert. One draw
        // for all five, without a second shadow pass over the skinned meshes.
        static Mesh ContactMesh()
        {
            var v=new List<Vector3>();
            var uv=new List<Vector2>();
            var tri=new List<int>();
            void Patch(Vector3 centre,float w,float d)
            {
                int start=v.Count;
                Vector3 x=Vector3.right*w,z=Vector3.forward*d;
                v.Add(centre-x-z); v.Add(centre-x+z); v.Add(centre+x+z); v.Add(centre+x-z);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                tri.Add(start); tri.Add(start+1); tri.Add(start+2);
                tri.Add(start); tri.Add(start+2); tri.Add(start+3);
            }
            foreach (var post in CrewPost.Posts)
            {
                var p=post.Hip;
                if (post.Standing) continue;
                float s=post.Scale;
                Patch(new Vector3(p.x,post.Pilot ? .495f : post.Id=="luke" ? .525f : .586f,p.z),.206f,.153f);
                for (int side=-1;side<=1;side+=2)
                    Patch(new Vector3(p.x+side*.136f*s,post.Step+.002f,p.z-.472f*s),.097f*s,.155f*s);
                Patch(new Vector3(p.x,.002f,p.z-.493f*s),.388f*s,.285f*s);
            }
            return new Mesh { name="Crew / grounded feet",vertices=v.ToArray(),uv=uv.ToArray(),triangles=tri.ToArray() };
        }

        static Texture2D SoftEdge()
        {
            var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);
            for(int y=0;y<32;y++)
            for(int x=0;x<32;x++)
            {
                float radius=new Vector2(x-15.5f,y-15.5f).magnitude/15.5f;
                tex.SetPixel(x,y,new Color(1,1,1,1-Mathf.SmoothStep(0,1,radius)));
            }
            tex.Apply(false,true);
            return tex;
        }

        static void Release(Object part)
        {
            if (part == null) return;
            if (Application.isPlaying) Object.Destroy(part);
            else Object.DestroyImmediate(part);
        }

        // Strips share the cockpit's blue steel, amber enamel and black rubber.
        enum Coat { Gap, Seal, Iron, Blue, Steel, Silver, Bronze, Brass, Rust, Leather, Shell, Gold, White, Pulse }
        static readonly int[] Colours =
        {
            0x080e17, 0x182130, 0x29354a, 0x445875, 0x788ba6, 0xbacbce,
            0x895132, 0xe4a560, 0xb94423, 0x34415a, 0xc8d5d9, 0xffac52, 0xffe3ae
        };

        const int Strip = 32;
        // Mipmapped linear grain. Tangent perturbations and reflectance
        // variation share one static tile, never screen-space or temporal noise.
        internal static Texture2D Grain()
        {
            const int n=128;
            var tex = new Texture2D(n,n,TextureFormat.RGBA32,true,true)
                { name="Cabin / grain", filterMode=FilterMode.Trilinear,anisoLevel=4 };
            var rng = new System.Random(314159);
            var texels = new Color32[n*n];
            var values = new byte[n*n];
            rng.NextBytes(values);
            for (int i=0;i<values.Length;i++)
            {
                int x=i%n;
                int row=i-x;
                int dx=values[row+(x+1)%n]-values[row+(x+n-1)%n];
                int dy=values[(i+n)%values.Length]-values[(i+values.Length-n)%values.Length];
                texels[i]=new Color32((byte)(128+dx/2),(byte)(128+dy/2),values[i],255);
            }
            tex.SetPixels32(texels);
            tex.Apply(true,true);
            return tex;
        }

        static Texture2D TrimSheet()
        {
            int width = Strip * Colours.Length;
            var texture = new Texture2D(width, Strip, TextureFormat.RGBA32, false)
            {
                name = "Cabin / alloy trim",
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * Strip];
            var random = new System.Random(606);
            for (int i = 0; i < Colours.Length; ++i)
            {
                int rgb = Colours[i];
                Color tint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                bool luminous = i >= (int)Coat.Gold;
                for (int y = 0; y < Strip; ++y)
                {
                    float v = y / (Strip - 1f);
                    float shade = .74f + .31f * v + .065f * (float)random.NextDouble();
                    for (int x = 0; x < Strip; ++x)
                    {
                        float edge = Mathf.Min(Mathf.Min(x, Strip - 1 - x), Mathf.Min(y, Strip - 1 - y));
                        float grain = ((float)random.NextDouble() - .5f) * .07f;
                        float value = luminous ? 1 : (shade + grain) * (edge < 3 ? .73f : 1);
                        Color pixel = tint * value;
                        pixel.a = 1;
                        pixels[y * width + i * Strip + x] = pixel;
                    }
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // Each face has its own normal, including the bevels. No per-seat,
        // per-rib or per-lamp transforms, colliders or material instances.
        sealed class Batch
        {
            readonly List<Vector3> positions;
            readonly List<Vector2> texels;
            readonly List<int> triangles;

            public Batch(int capacity)
            {
                positions = new List<Vector3>(capacity);
                texels = new List<Vector2>(capacity);
                triangles = new List<int>(capacity * 2);
            }

            public void Face(Coat coat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = positions.Count;
                positions.Add(a); positions.Add(b); positions.Add(c); positions.Add(d);
                int strip = coat == Coat.Pulse ? 0 : (int)coat;
                float u = (strip + .05f) / Colours.Length;
                float v = (strip + .95f) / Colours.Length;
                texels.Add(new Vector2(u, .05f)); texels.Add(new Vector2(u, .95f));
                texels.Add(new Vector2(v, .95f)); texels.Add(new Vector2(v, .05f));
                triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
                triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
            }

            public Mesh Bake(string name)
            {
                var mesh = new Mesh { name = name };
                if (positions.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(positions);
                mesh.SetUVs(0, texels);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        sealed partial class Shipyard
        {
            public readonly Batch Frame;
            public Shipyard(int capacity = 30000) { Frame = new Batch(capacity); }
            public readonly Batch Guides = new Batch(256);
            static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
            static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            Batch Surface(Coat paint) => paint == Coat.Pulse ? Guides : Frame;

            // a and b are half extents. Cross(b,a) faces the observer.
            void Tile(Coat paint, Vector3 p, Vector3 a, Vector3 b) =>
                Surface(paint).Face(paint, p-a-b, p-a+b, p+a+b, p+a-b);

            void Bar(Coat paint, Vector3 p, Vector3 a, Vector3 b, Vector3 c)
            {
                Tile(paint, p-c, a, b); Tile(paint, p+c, -a, b);
                Tile(paint, p-a, -c, b); Tile(paint, p+a, c, b);
                Tile(paint, p-b, a, -c); Tile(paint, p+b, a, c);
            }

            void Box(Coat paint, Vector3 p, float w, float h, float d) =>
                Bar(paint, p, X*(w/2), Y*(h/2), Z*(d/2));

            // Truncated corners and a sloping rim. This single profile is used
            // on turned seat shells, flush floor plates and wall cladding.
            readonly Vector3[] back = new Vector3[8], rim = new Vector3[8], face = new Vector3[8];

            static void Profile(Vector3[] points, Vector3 p, Vector3 a, Vector3 b, float w, float h, float cut)
            {
                points[0] = p-a*w-b*(h-cut); points[1] = p-a*w+b*(h-cut);
                points[2] = p-a*(w-cut)+b*h; points[3] = p+a*(w-cut)+b*h;
                points[4] = p+a*w+b*(h-cut); points[5] = p+a*w-b*(h-cut);
                points[6] = p+a*(w-cut)-b*h; points[7] = p-a*(w-cut)-b*h;
            }

            void Panel(Vector3 p, Vector3 a, Vector3 b, float width, float height, float depth,
                       float cut, Coat paint, Coat edge)
            {
                Vector3 n = Vector3.Cross(b, a);
                float bevel = Mathf.Min(.019f, Mathf.Min(depth * .45f, cut * .49f));
                float w = width / 2, h = height / 2;
                Profile(back, p-n*depth, a, b, w, h, cut);
                Profile(rim, p-n*bevel, a, b, w, h, cut);
                Profile(face, p, a, b, w-bevel, h-bevel, cut-.58f*bevel);
                for (int i = 0; i < 8; ++i)
                {
                    int j = (i+1) % 8;
                    Frame.Face(Coat.Seal, back[i], back[j], rim[j], rim[i]);
                    Frame.Face(edge, rim[i], rim[j], face[j], face[i]);
                }
                Frame.Face(paint, face[0], face[1], face[4], face[5]);
                Frame.Face(paint, face[1], face[2], face[3], face[4]);
                Frame.Face(paint, face[7], face[0], face[5], face[6]);
                Frame.Face(Coat.Iron, back[5], back[4], back[1], back[0]);
                Frame.Face(Coat.Iron, back[4], back[3], back[2], back[1]);
                Frame.Face(Coat.Iron, back[6], back[5], back[0], back[7]);
            }

            public void Assemble()
            {
                Deck();
                Roof();
                Bulkheads();
                Seat(0, 1.5f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Side(side);
                    Seat(side * 1.05f, 3.6f);
                    Seat(side * 1.05f, 5.7f);
                }
            }

            public void FitSeat(CrewPost post)
            {
                if (post.Standing) return;
                float s=post.Scale;
                Vector3 hip=post.Hip;
                Vector3 Up(float y) => new Vector3(hip.x,y,hip.z);
                if (!post.Pilot)
                {
                    // Fill the space between the child's back and the adult seat.
                    float height=post.Id=="luke" ? .5225f : .584f;
                    float depth=post.Id=="luke" ? .061f : .164f;
                    Panel(Up(height),X,Z,.359f,.304f,height-.49f,.044f,Coat.Leather,Coat.Steel);
                    Panel(hip+Y*(.21f*s)+Z*(.16f*s),X,Y,.348f,.65f*s,depth,.048f,Coat.Leather,Coat.Blue);
                }
                var step=Up(post.Step)-Z*(.45f*s+.012f);
                Panel(step, X,Z,.481f*s,.34f*s,.045f,.042f,Coat.Seal,Coat.Steel);
                for (int i=-1;i<=1;i+=2)
                {
                    Vector3 side=step+X*(.155f*s*i);
                    Box(Coat.Iron,side+Z*.045f-Y*(post.Step*.5f+.018f),.042f,post.Step-.036f,.115f);
                    for (int j=0;j<3;j++)
                        Tile(Coat.Brass,side+Y*.001f-Z*((.078f+j*.024f)*s),X*(.047f*s),Z*.005f);
                }

                // Sloped instrument glass, hinged on two side arms. All sizes
                // are derived from the same contact frame as the fingers.
                Vector3 c=post.Centre, a=post.Across,b=post.Slope,n=post.Normal;
                Panel(c-n*.005f,a,b,.565f*s,.261f*s,.047f*s,.028f*s,Coat.Iron,Coat.Silver);
                Panel(c-n*.002f,a,b,.524f*s,.222f*s,.018f*s,.017f*s,Coat.Gap,Coat.Steel);
                for (int i=-1;i<=1;i+=2)
                {
                    Vector3 anchor=c+a*(.261f*s*i)-n*(.024f*s);
                    var bottom=Up(.658f)+a*(.249f*i);
                    var z=(anchor-bottom).normalized;
                    var x=Vector3.Cross(z,Y).normalized;
                    var y=Vector3.Cross(x,z);
                    Bar(Coat.Iron,(anchor+bottom)*.5f,x*(.019f*s),y*(.026f*s),(anchor-bottom)*.5f);
                    Bar(Coat.Brass,anchor,a*(.014f*s),b*(.054f*s),n*(.024f*s));
                    for (int k=0;k<4;k++)
                        Tile(k==0 ? Coat.Gold : Coat.Blue,anchor+n*(.025f*s)+b*((k-1.5f)*.025f*s),a*(.01f*s),b*(.009f*s));
                }
            }

            void Deck()
            {
                Box(Coat.Gap, P(0, -.12f, 4), 3.6f, .2f, 8);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 8; ++i)
                    {
                        float centre = i+.5f;
                        Panel(P(side*1.176f, 0, centre), X, Z, 1.22f, .985f, .04f, .065f, Coat.Iron, Coat.Blue);
                        Panel(P(side*.508f, .004f, centre), X, Z, .092f, .992f, .04f, .022f, Coat.Blue, Coat.Steel);
                        Tile(Coat.Gap, P(side*.508f, .009f, centre), X*.018f, Z*.46f);
                        Tile(Coat.Pulse, P(side*.508f, .013f, centre), X*.007f, Z*.428f);
                        for (int j = -1; j <= 1; ++j)
                            Tile(Coat.Gap, P(side*1.46f, .004f, centre+j*.035f), X*.205f, Z*.009f);
                    }

                    Box(Coat.Iron, P(side*1.695f, .125f, 4), .225f, .25f, 8);
                    Box(Coat.Bronze, P(side*1.57f, .19f, 4), .04f, .055f, 8);
                    for (int i = 0; i < 7; ++i)
                    {
                        float centre = 1.86f+i*.9375f;
                        Panel(P(side*.214f, 0, centre), X, Z, .422f, .922f, .039f, .064f, Coat.Blue, Coat.Steel);
                        Tile(Coat.Seal, P(side*.362f, .004f, centre), X*.012f, Z*.35f);
                        for (int j = -1; j <= 1; ++j)
                        {
                            Vector3 u = P(.88f, 0, -side*.475f);
                            Tile(j == 0 ? Coat.Brass : Coat.Iron, P(side*.094f, .004f, centre+j*.061f),
                                u*.077f, Vector3.Cross(u, Y)*.013f);
                        }
                    }
                }

                // The forward hatch is shut during the service view.
                var hatch = P(0, 0, .75f);
                Panel(hatch, X, Z, 1, 1, .04f, .25f, Coat.Steel, Coat.Brass);
                Panel(hatch+Y*.015f, X, Z, .892f, .892f, .02f, .216f, Coat.Iron, Coat.Seal);
                Panel(hatch+Y*.024f, X, Z, .28f, .28f, .018f, .082f, Coat.Gap, Coat.Silver);
                Box(Coat.Brass, hatch+Y*.037f, .038f, .025f, .208f);
            }

            // Curved pressure ribs. The width and depth change along the arc.
            // The continuous lip is swept over a row of ovoid sections.
            static readonly Vector3[] Arch =
            {
                P(-1.82f, 2.1f, 1.3f), P(-1.71f, 2.32f, 1.55f), P(-1.5f, 2.49f, 1.36f),
                P(-1.22f, 2.615f, .92f), P(-.85f, 2.701f, .78f), P(-.43f, 2.758f, 1.04f),
                P(0, 2.79f, 1.56f), P(.43f, 2.758f, 1.04f), P(.85f, 2.701f, .78f),
                P(1.22f, 2.615f, .92f), P(1.5f, 2.49f, 1.36f), P(1.71f, 2.32f, 1.55f),
                P(1.82f, 2.1f, 1.3f)
            };
            static Vector3 Arc(int i, float z, float dz, float dy)
            {
                var p = Arch[i];
                var tangent = Arch[Math.Min(Arch.Length-1, i+1)] - Arch[Math.Max(0, i-1)];
                var inward = P(tangent.y, -tangent.x, 0).normalized;
                return P(p.x, p.y, z+p.z*dz) + inward * dy;
            }

            void ArcStrip(Coat paint, int i, float z, float z0, float y0, float z1, float y1) =>
                Surface(paint).Face(paint, Arc(i, z, z0, y0), Arc(i+1, z, z0, y0),
                    Arc(i+1, z, z1, y1), Arc(i, z, z1, y1));

            void Roof()
            {
                // Pair of continuous skylights between the keel and shoulders.
                for (int i = 0; i < Arch.Length-1; ++i)
                {
                    if (i != 3 && i != 4 && i != 7 && i != 8)
                        Frame.Face(Coat.Iron, Arc(i, 0, 0, -.017f), Arc(i+1, 0, 0, -.017f),
                            Arc(i+1, 8, 0, -.017f), Arc(i, 8, 0, -.017f));
                }

                foreach (float z in new[] { .12f, 1.08f, 1.91f, 3.53f, 4.02f, 5.63f, 6.47f, 7.87f })
                {
                    for (int i = 0; i < Arch.Length-1; ++i)
                    {
                        ArcStrip(Coat.Iron, i, z, -.093f, -.07f, -.093f, .014f);
                        ArcStrip(Coat.Steel, i, z, -.093f, .014f, -.071f, .058f);
                        ArcStrip(Coat.Silver, i, z, -.071f, .058f, -.059f, .064f);
                        ArcStrip(Coat.Blue, i, z, -.059f, .064f, -.025f, .064f);
                        ArcStrip(Coat.Seal, i, z, -.025f, .064f, -.014f, .055f);
                        ArcStrip((i == 1 || i == 10) ? Coat.White : Coat.Brass, i, z, -.014f, .055f, .014f, .055f);
                        ArcStrip(Coat.Seal, i, z, .014f, .055f, .025f, .064f);
                        ArcStrip(Coat.Blue, i, z, .025f, .064f, .063f, .064f);
                        ArcStrip(Coat.Steel, i, z, .063f, .064f, .093f, .014f);
                        ArcStrip(Coat.Iron, i, z, .093f, .014f, .093f, -.07f);
                    }
                }

                for (int s = -1; s <= 1; s += 2)
                {
                    Box(Coat.Seal, P(s*1.24f, 2.628f, 4), .11f, .12f, 8);
                    Box(Coat.Pulse, P(s*1.24f, 2.566f, 4), .026f, .016f, 8);
                    Box(Coat.Blue, P(s*.438f, 2.752f, 4), .085f, .112f, 8);
                    Box(Coat.Bronze, P(s*.386f, 2.734f, 4), .035f, .08f, 8);
                }
                for (int i = 0; i < 10; ++i)
                {
                    float z = .4f + .8f*i;
                    Panel(P(0, 2.705f, z), -X, Z, .69f, .774f, .105f, .138f, Coat.Blue, Coat.Steel);
                    Panel(P(0, 2.683f, z), -X, Z, .285f, .586f, .03f, .088f, Coat.Seal, Coat.Iron);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 axis = P(.64f, 0, s*.77f);
                        Tile(Coat.White, P(s*.071f, 2.676f, z), axis*.075f, Vector3.Cross(Y, axis)*.019f);
                        for (int k = 0; k < 5; ++k)
                            Tile(Coat.Seal, P(s*.228f, 2.7f, z+k*.047f-.094f), -X*.053f, Z*.012f);
                    }
                }
            }

            void Side(int s)
            {
                Vector3 across = -s*Z;
                Box(Coat.Seal, P(s*1.834f, .48f, 4), .075f, .96f, 8);
                Box(Coat.Iron, P(s*1.82f, 2.185f, 4), .08f, .15f, 8);
                Box(Coat.Steel, P(s*1.763f, 2.11f, 4), .12f, .058f, 8);
                Box(Coat.White, P(s*1.725f, 2.078f, 4), .038f, .012f, 8);
                Box(Coat.Blue, P(s*1.751f, .963f, 4), .108f, .065f, 8);
                Box(Coat.Brass, P(s*1.697f, .975f, 4), .022f, .022f, 8);

                foreach (float z in new[] { .09f, 1.08f, 1.91f, 3.53f, 4.02f, 5.63f, 6.47f, 7.87f })
                {
                    Panel(P(s*1.66f, 1.25f, z), across, Y, .158f, 2.14f, .18f, .065f, Coat.Blue, Coat.Steel);
                    Panel(P(s*1.642f, 1.48f, z), across, Y, .098f, 1.69f, .025f, .032f, Coat.Seal, Coat.Iron);
                    Tile(Coat.Pulse, P(s*1.637f, 1.933f, z), across*.011f, Y*.245f);
                    Tile(Coat.Gold, P(s*1.637f, .776f, z), across*.014f, Y*.061f);
                    for (int k = 0; k < 5; ++k)
                        Tile(Coat.Steel, P(s*1.637f, .98f+k*.041f, z), across*.033f, Y*.009f);
                }

                foreach (int station in s > 0 ? new[] { 2, 4, 6 } : new[] { 1, 3 })
                {
                    float z = CabinWalk.Location(station).z;
                    bool shield = station == 6;
                    // Recessed socket behind a freestanding instrument panel.
                    Box(Coat.Gap, P(s*1.818f, 1.54f, z), .065f, 1.24f, 1.586f);
                    Panel(P(s*1.702f, 1.39f, z), across, Y, 1.48f, 1.323f, .105f, .146f, shield ? Coat.Silver : Coat.Blue, Coat.Steel);
                    Panel(P(s*1.621f, 1.39f, z), across, Y, 1.38f, 1.138f, .105f, .12f, Coat.Seal, Coat.Bronze);
                    Tile(shield ? Coat.Pulse : Coat.Gold, P(s*1.614f, 1.904f, z), across*.305f, Y*.011f);
                    Panel(P(s*1.667f, .546f, z), across, Y, 1.37f, .49f, .138f, .066f, Coat.Iron, Coat.Blue);
                    for (int k = 0; k < 12; ++k)
                        Tile(Coat.Seal, P(s*1.66f, .55f, z-.501f+k*.091f), across*.025f, Y*.142f);
                }
                // Rear window sill and aft storage.
                Panel(P(s*1.68f, .552f, 7.16f), across, Y, 1.14f, .637f, .14f, .065f, Coat.Steel, Coat.Silver);
                Panel(P(s*1.649f, .578f, 7.16f), across, Y, 1.025f, .504f, .05f, .038f, Coat.Blue, Coat.Iron);
                Tile(Coat.Gap, P(s*1.642f, .69f, 7.16f), across*.213f, Y*.035f);
            }

            void Seat(float x, float front)
            {
                // 600 x 600 footprint. The pivot sits on a stepped turntable.
                Vector3 At(float dx, float y, float dz) => P(x+dx, y, front+dz);
                Panel(At(0,.03f,.3f), X,Z, .59f,.585f,.05f,.123f, Coat.Seal,Coat.Iron);
                Panel(At(0,.077f,.3f), X,Z, .469f,.469f,.054f,.135f, Coat.Blue,Coat.Steel);
                Panel(At(0,.12f,.3f), X,Z, .401f,.401f,.049f,.114f, Coat.Seal,Coat.Bronze);
                Panel(At(0,.357f,.3f), X,Z, .313f,.315f,.246f,.081f, Coat.Iron,Coat.Steel);
                Box(Coat.Blue, At(0,.204f,.142f), .213f,.145f,.024f);

                // The upper and lower cushions overlap at the back seam.
                Panel(At(0,.41f,.301f), X,Z, .587f,.576f,.106f,.081f, Coat.Blue,Coat.Silver);
                Panel(At(0,.493f,.244f), X,Z, .42f,.476f,.097f,.061f, Coat.Leather,Coat.Blue);
                for (int k = 0; k < 3; ++k)
                    Tile(Coat.Iron, At(0,.498f,.122f+k*.061f), X*.162f,Z*.005f);
                Panel(At(0,.824f,.481f), X,Y, .584f,.85f,.114f,.122f, Coat.Shell,Coat.Silver);
                Panel(At(0,.815f,.456f), X,Y, .507f,.791f,.041f,.111f, Coat.Seal,Coat.Blue);
                Panel(At(0,.728f,.407f), X,Y, .42f,.497f,.057f,.068f, Coat.Leather,Coat.Blue);
                Panel(At(0,1.094f,.411f), X,Y, .32f,.209f,.054f,.048f, Coat.Leather,Coat.Blue);
                Panel(At(0,1.095f,.389f), X,Y, .24f,.15f,.032f,.034f, Coat.Iron,Coat.Seal);

                for (int s = -1; s <= 1; s += 2)
                {
                    // Side bolsters, a padded armrest and the shoulder clasp.
                    Panel(At(s*.229f,.78f,.347f), X,Y, .088f,.597f,.121f,.036f, Coat.Blue,Coat.Steel);
                    Panel(At(s*.25f,.506f,.249f), X,Z, .096f,.411f,.153f,.041f, Coat.Iron,Coat.Blue);
                    Box(Coat.Steel, At(s*.253f,.548f,.269f), .068f,.154f,.195f);
                    Panel(At(s*.252f,.64f,.226f), X,Z, .095f,.403f,.081f,.031f, Coat.Seal,Coat.Blue);
                    Tile(Coat.Gold, At(s*.252f,.645f,.072f), X*.023f,Z*.009f);
                    Panel(At(s*.148f,.994f,.346f), X,Y, .105f,.081f,.092f,.02f, Coat.Steel,Coat.Silver);
                    Tile(Coat.Seal, At(s*.148f,.993f,.341f), X*.04f,Y*.018f);

                    // Four-point harness lies on top of the upholstery.
                    Vector3 start = At(s*.148f,.99f,.339f);
                    Vector3 end = At(s*.027f,.603f,.34f);
                    Vector3 along = end-start;
                    Vector3 across = Vector3.Cross(along, Z).normalized;
                    Tile(Coat.Rust, (start+end)/2, across*.032f, along/2);
                    Tile(Coat.Brass, (start+end)/2-Z*.004f, across*.021f, along/2);
                    Tile(Coat.Silver, start+along*.23f-Z*.008f, across*.042f, along*.036f);
                    Tile(Coat.Seal, start+along*.23f-Z*.011f, across*.029f, along*.016f);
                    start = At(s*.206f,.529f,.349f);
                    along = end-start;
                    across = Vector3.Cross(along, Z).normalized;
                    Tile(Coat.Rust, (start+end)/2, across*.029f, along/2);
                }
                Panel(At(0,.602f,.316f), X,Y, .122f,.11f,.081f,.038f, Coat.Seal,Coat.Steel);
                Panel(At(0,.602f,.302f), X,Y, .071f,.071f,.02f,.023f, Coat.Rust,Coat.Brass);
            }

            void Bulkheads()
            {
                // Fore glazing at the pilot station.
                Box(Coat.Iron, P(0,.466f,-.025f), 3.62f,.934f,.09f);
                Box(Coat.Blue, P(0,2.487f,-.024f), 3.62f,.581f,.09f);
                Box(Coat.Seal, P(0,.926f,.083f), 3.61f,.119f,.21f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 up = P(s*.232f,.973f,0);
                    Bar(Coat.Blue, P(s*.967f,1.56f,.018f), Vector3.Cross(up,Z)*.046f, up*.739f, Z*.073f);
                }

                // The drive sits in a split bulkhead between two windows.
                Box(Coat.Gap, P(0,.48f,8.03f), 3.64f,.97f,.12f);
                Box(Coat.Iron, P(0,1.641f,8.04f), 1.682f,1.579f,.125f);
                Box(Coat.Blue, P(0,2.434f,8.04f), 3.63f,.731f,.125f);
                Panel(P(0,1.474f,7.87f), X,Y, 1.539f,1.318f,.126f,.151f, Coat.Blue,Coat.Brass);
                Panel(P(0,1.462f,7.776f), X,Y, 1.42f,1.113f,.106f,.131f, Coat.Seal,Coat.Steel);
                const int segments = 22;
                for (int j = 0; j < segments; ++j)
                {
                    float angle = j * Mathf.PI / (segments-1);
                    Vector3 outwards = P(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    Vector3 tangent = Vector3.Cross(outwards,Z);
                    Vector3 hub = P(0,1.464f,7.849f);
                    float span = j%3 == 0 ? .169f : .089f;
                    Bar(Coat.Bronze, hub+outwards*.872f, tangent*.061f, outwards*span, Z*.061f);
                    Tile(j%3 == 0 ? Coat.White : Coat.Gold, hub+outwards*.891f-Z*.067f, tangent*.027f, outwards*span*.63f);
                }

                // A galley with storage bins, inset food dispenser and tumblers.
                Panel(P(0,.884f,7.697f), X,Z, 3.323f,.595f,.084f,.101f, Coat.Shell,Coat.Steel);
                Box(Coat.Seal, P(0,.432f,7.747f), 3.224f,.76f,.435f);
                Box(Coat.White, P(0,.784f,7.51f), 3.121f,.028f,.022f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(Coat.Steel, P(s*.813f,1.49f,7.962f), .118f,1.179f,.125f);
                    Box(Coat.Steel, P(s*1.313f,2.07f,7.962f), .937f,.08f,.125f);
                    for (int i = 0; i < 2; ++i)
                    {
                        float x = s*(.401f+i*.785f);
                        Panel(P(x,.434f,7.47f), X,Y, .762f,.634f,.091f,.061f, Coat.Blue,Coat.Steel);
                        Panel(P(x,.626f,7.447f), X,Y, .371f,.085f,.041f,.024f, Coat.Seal,Coat.Iron);
                        Box(Coat.Silver, P(x,.632f,7.426f), .249f,.021f,.052f);
                    }
                }

                Panel(P(-1.246f,1.154f,7.687f), X,Y, .524f,.575f,.274f,.063f, Coat.Silver,Coat.Blue);
                Panel(P(-1.246f,1.107f,7.669f), X,Y, .415f,.37f,.023f,.044f, Coat.Seal,Coat.Iron);
                Box(Coat.Pulse, P(-1.246f,1.231f,7.651f), .281f,.028f,.035f);
                Panel(P(-1.246f,.938f,7.617f), X,Z, .461f,.305f,.061f,.045f, Coat.Iron,Coat.Steel);
                for (int i = 0; i < 3; ++i)
                {
                    var foot = P(1.014f+.146f*i,.884f,7.598f+.031f*i);
                    float height = i == 1 ? .214f : .166f;
                    Panel(foot+Y*height, X,Z, .123f,.123f,height,.036f, Coat.Silver,Coat.Blue);
                    Panel(foot+Y*(height+.012f), X,Z, .127f,.127f,.032f,.037f, Coat.Brass,Coat.Bronze);
                }
            }
        }
    }
}
