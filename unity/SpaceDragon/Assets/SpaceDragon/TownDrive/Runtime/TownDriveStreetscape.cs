using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>First journey set dressing. All pieces are static, uncollidable
    /// and independent of the driving clock. One paint atlas, one renderer per
    /// cluster of lots, and a model of its own for each prop the asset workshop
    /// has won. Only the distance check runs during play.</summary>
    internal sealed class TownDriveStreetscape : IDisposable
    {
        readonly List<(MeshRenderer renderer, Mesh mesh, bool walkOnly)> batches = new List<(MeshRenderer, Mesh, bool)>();
        readonly List<(GameObject model, Vector3 at)> props = new List<(GameObject, Vector3)>();
        readonly Dictionary<(Material, int), Material> cans = new Dictionary<(Material, int), Material>();
        readonly GameObject root;
        readonly TownDriveSuburb suburb;
        readonly TownDriveLawn lawn;
        readonly Texture2D atlas;
        readonly Material paint;

        public TownDriveStreetscape(Transform host, DriveRoute route, Vector3 gardenOrigin, Transform map = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || route == null) return;
            lawn = TownDriveLawn.Open(host, map, route);
            suburb = TownDriveSuburb.Open(map, lawn);
            if (route.Data.id != "town-drive-v1") return;
            root = new GameObject("Town Drive · neighborhood details");
            root.transform.SetParent(host, true); // Map coordinates are world space.
            try
            {
                atlas = new Texture2D(16,16,TextureFormat.RGBA32,false) {
                    name="Street furniture · paint", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
                paint = new Material(shader) { name="Street furniture · powder coat" };
                paint.SetTexture("_BaseMap", atlas);
                paint.SetFloat("_Smoothness", .29f);
                new Builder(this).Build(route, gardenOrigin);
            }
            catch { Dispose(); throw; }
        }

        public void Tick(Vector3 eye, bool homeWalk = false)
        {
            foreach (var (renderer, mesh, walkOnly) in batches)
            {
                // A 25 m margin prevents toggling when stopped near a boundary.
                float reach = renderer.enabled ? 205 : 180;
                bool visible = (!walkOnly || homeWalk) && mesh.bounds.SqrDistance(eye) <= reach * reach;
                if (renderer.enabled != visible) renderer.enabled = visible;
            }
            foreach (var (model, at) in props)
            {
                float reach = model.activeSelf ? 205 : 180;
                bool visible = (at - eye).sqrMagnitude <= reach * reach;
                if (model.activeSelf != visible) model.SetActive(visible);
            }
        }

        static void Release(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }

        public void Dispose()
        {
            if (root) root.SetActive(false);
            foreach (var pair in batches) Release(pair.mesh);
            batches.Clear();
            props.Clear();
            Release(root);
            foreach (var paint in cans.Values) Release(paint);
            cans.Clear();
            Release(paint);
            Release(atlas);
            lawn?.Dispose();
            suburb?.Dispose();
        }

        sealed class Builder
        {
            const int Iron=0x384546, Charcoal=0x202d34, Alloy=0x98a6a5, Chalk=0xebe9db,
                Sand=0xafa998, Brass=0xc49244, Red=0xb73927, Gold=0xefaa29,
                Pine=0x205745, Blue=0x245884, Jade=0x327572, Oak=0x9b704b;
            readonly TownDriveStreetscape owner;
            readonly Dictionary<int,Vector2> palette = new Dictionary<int,Vector2>();
            readonly Color32[] swatches = new Color32[16*16];
            readonly List<Vector3> vertices = new List<Vector3>(8192);
            readonly List<Vector2> uv = new List<Vector2>(8192);
            readonly List<int> indices = new List<int>(12288);
            Vector3 origin, xAxis, zAxis;

            public Builder(TownDriveStreetscape owner) { this.owner=owner; }

            public void Build(DriveRoute route, Vector3 garden)
            {
                House();
                Submit("Starpass · porch and garage", true);
                // +/- metres along the route indicate right/left when outbound.
                // Clusters occupy the exported grass strips (y=.025), never the
                // raised pavements. Gaps follow the aprons, branches, bird sites
                // and pedestrian turns. No prop enters the retail turn-in.
                void Place(int signedMetres, Action build, bool reverse=false)
                {
                    var sample = route.PointAtDistance(Math.Abs(signedMetres));
                    var section = route.Data.sections[sample.sectionIndex];
                    double offset = DriveRoute.RoadHalfWidth(section) + 1.36;
                    var outward = Math.Sign(signedMetres)*new Vector3((float)Math.Cos(sample.yaw),0,-(float)Math.Sin(sample.yaw));
                    var p = new Vector3((float)sample.x,.025f,(float)sample.z) + outward*(float)offset;
                    Frame(p,reverse ? outward : -outward);
                    build();
                }

                Place(-6, () => Mailbox(0x2a5462, true));
                Submit("Starpass · delivery box");
                Place(55, () => Collection(true));
                Place(-58, Hydrant);
                Place(64, () => Mailbox(Iron,false));
                Place(-68, () => Mailbox(Pine,true));
                Place(79, () => Collection(false));
                Place(-84, () => Mailbox(Chalk,false));
                Place(110, () => Mailbox(0x34505d,false));
                Place(-110, () => Collection(true));
                Place(-119, () => Mailbox(Iron,false));
                Place(131, () => Mailbox(Pine,true));
                Place(-132, Hydrant);
                Submit("Green Island · collection day");

                Place(177, Cabinet);
                Place(-198, () => Bench(Pine), true);
                Place(-205, Dispenser, true);
                Place(240, Hydrant);
                Place(-249, () => Bench(Pine), true);
                Place(-252, Dispenser, true);
                Submit("Winston Trails · lakeside");
                Place(274, Cabinet);
                Place(-303, Hydrant);
                Place(351, Lamp);
                foreach (var (at, front) in TownDriveStreetProps.GateBays())
                {
                    Frame(at, front);
                    if (!Prop(TownDriveStreetProps.GateFence)) break;
                }
                Place(-357, Cabinet);
                Submit("Winston Trails · gate");

                Place(445, Cabinet); Place(-481, Hydrant); Place(516, Shelter);
                Submit("Hypoluxo · westbound stop");
                Place(-546, Lamp); Place(582, Hydrant); Place(-594, Cabinet);
                Place(649, Lamp); Place(-673, Hydrant);
                Submit("Hypoluxo · service strips");
                Place(729, Lamp); Place(-756, Cabinet); Place(-808, Shelter);
                Place(815, Hydrant); Place(844, Lamp);
                Submit("Hypoluxo · eastbound stop");

                Place(950, Lamp); Place(-976, Cabinet); Place(994, Hydrant);
                Place(-1038, Shelter); Place(1064, Lamp);
                Submit("Jog · southbound stop");
                Place(1092, Cabinet); Place(-1127, Hydrant);
                Place(1155, Hydrant); Place(-1167, Lamp);
                Submit("Jog · retail frontage");
                Place(1204, Shelter); Place(-1232, Cabinet); Place(1250, Lamp);
                Submit("Jog · northbound stop");

                Forecourt(garden);
                Submit("Garden center · patio stock");
                owner.atlas.SetPixels32(swatches);
                owner.atlas.Apply(false,true);
            }

            // A workshop model in the current frame, or null for today's shape. Its pivot is the
            // middle of its footprint, `z` metres nearer the road than the frame's own origin.
            GameObject Prop(string slot, float z = 0, float x = 0, float turn = 0)
            {
                var at = origin + xAxis*x + zAxis*z;
                var model = TownDriveStreetProps.Place(slot, owner.root.transform, at, Quaternion.AngleAxis(turn, Vector3.up)*zAxis);
                if (!model) return null;
                model.SetActive(false);
                owner.props.Add((model, at));
                return model;
            }

            void Submit(string name, bool walkOnly = false)
            {
                if (vertices.Count == 0) return; // models only
                var go = new GameObject(name);
                go.transform.SetParent(owner.root.transform,false);
                var mesh = new Mesh { name = name };
                var renderer = go.AddComponent<MeshRenderer>();
                owner.batches.Add((renderer,mesh,walkOnly));
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer.sharedMaterial=owner.paint;
                renderer.enabled=false;
                vertices.Clear();
                indices.Clear();
                uv.Clear();
            }

            // Local +Z is the front of each object. The basis is always level.
            void Frame(Vector3 p,Vector3 front)
            {
                origin=p;
                zAxis=front;
                xAxis=Vector3.Cross(Vector3.up,front);
            }

            void Face(int color, Vector3 a, Vector3 b, Vector3 c, Vector3? d=null)
            {
                if (!palette.TryGetValue(color,out var st))
                {
                    int i=palette.Count;
                    swatches[i]=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
                    palette.Add(color,st=new Vector2((i%16+.5f)/16,(i/16+.5f)/16));
                }
                void Vertex(Vector3 v)
                {
                    vertices.Add(origin+xAxis*v.x+Vector3.up*v.y+zAxis*v.z);
                    uv.Add(st);
                }
                int n=vertices.Count;
                Vertex(a); Vertex(b); Vertex(c);
                indices.Add(n); indices.Add(n+1); indices.Add(n+2);
                if (!d.HasValue) return;
                Vertex(d.Value);
                indices.Add(n); indices.Add(n+2); indices.Add(n+3);
            }

            void Box(int color,float x,float y,float z,float w,float h,float d)
            {
                var p=new Vector3(x,y,z);
                var right=Vector3.right*(w*.5f);
                var up=Vector3.up*(h*.5f);
                var depth=Vector3.forward*(d*.5f);
                void Pair(Vector3 n, Vector3 u, Vector3 v)
                {
                    Face(color,p+n-u-v,p+n+u-v,p+n+u+v,p+n-u+v);
                    Face(color,p-n+u-v,p-n-u-v,p-n-u+v,p-n+u+v);
                }
                Pair(depth,right,up);
                Pair(up,depth,right);
                Pair(right,up,depth);
            }

            void Tube(int color,Vector3 from,Vector3 to,float r,float top,int sides=8)
            {
                var axis=(to-from).normalized;
                var a=Vector3.Cross(axis,Mathf.Abs(axis.y)>.8f ? Vector3.forward : Vector3.up).normalized;
                var b=Vector3.Cross(axis,a);
                var prev=a;
                for(int i=1;i<=sides;i++)
                {
                    float theta=2*Mathf.PI*i/sides;
                    var next=i==sides ? a : a*Mathf.Cos(theta)+b*Mathf.Sin(theta);
                    Face(color,from+prev*r,from+next*r,to+next*top,to+prev*top);
                    Face(color,from,from+next*r,from+prev*r);
                    Face(color,to,to+prev*top,to+next*top);
                    prev=next;
                }
            }

            void Post(int color,float x,float z,float y0,float y1,float r)
                => Tube(color,new Vector3(x,y0,z),new Vector3(x,y1,z),r,r);

            void House()
            {
                // A parcel kept clear of the mat, the hinge and the walking arc.
                Frame(new Vector3(12.49f,.25f,-12.19f),-Vector3.right);
                Box(0xb98555,0,.14f,0,.44f,.28f,.36f);
                Box(0xd6a978,0,.281f,0,.062f,.003f,.363f);
                Box(0xd6a978,0,.24f,.181f,.062f,.079f,.003f);
                Box(Chalk,-.12f,.281f,0,.115f,.003f,.16f);
                for (int i=0;i<6;i++) Box(Charcoal,-.155f+i*.014f,.283f,.04f,i%2==1?.004f:.008f,.002f,.043f);

                // Recessed bracket, wound garden hose and brass nozzle below the garage eave.
                Frame(new Vector3(13.23f,1.21f,-20.55f),-Vector3.right);
                Box(Iron,0,0,.015f,.23f,.26f,.045f);
                Tube(Charcoal,new Vector3(0,0,.025f),new Vector3(0,0,.21f),.17f,.17f,16);
                Tube(Iron,new Vector3(0,0,.21f),new Vector3(0,0,.24f),.20f,.20f,16);
                Vector3 Coil(int step)
                {
                    float t=step*Mathf.PI/12;
                    return new Vector3(.234f*Mathf.Cos(t),.234f*Mathf.Sin(t),.048f+step*.0012f);
                }
                Vector3 Strand(int step,int side)
                {
                    float a=step*Mathf.PI/12, b=side*Mathf.PI/3;
                    var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    return Coil(step)+.015f*(radial*Mathf.Cos(b)-Vector3.forward*Mathf.Sin(b));
                }
                for (int i=0;i<120;i++)
                    for (int j=0;j<6;j++)
                        Face(j<3?Pine:Jade,Strand(i,j),Strand(i,j+1),Strand(i+1,j+1),Strand(i+1,j));
                Tube(Pine,Coil(120),new Vector3(.234f,-.52f,.20f),.015f,.015f);
                Post(Brass,.234f,.2f,-.62f,-.52f,.028f);
                Box(Red,.234f,-.57f,.23f,.018f,.078f,.014f);
            }

            void Mailbox(int enamel, bool raised)
            {
                var model = Prop(TownDriveStreetProps.Mailbox, .060f);
                if (model)
                {
                    TownDriveStreetProps.Paint(model, "street.paint", enamel, owner.cans);
                    if (!raised) TownDriveStreetProps.LowerFlag(model);
                    return;
                }
                Box(Sand,0,.03f,0,.31f,.06f,.32f);
                Box(Chalk,0,.58f,-.10f,.115f,1.10f,.115f);
                Box(Chalk,0,1.06f,.04f,.14f,.085f,.53f);
                Tube(Chalk,new Vector3(0,.80f,-.10f),new Vector3(0,1.06f,.22f),.045f,.045f,4);
                // An arched rural delivery box, front latch and delivery flag.
                Box(enamel,0,1.18f,.043f,.248f,.16f,.51f);
                Tube(enamel,new Vector3(0,1.258f,-.21f),new Vector3(0,1.258f,.30f),.126f,.126f,12);
                Tube(Charcoal,new Vector3(0,1.258f,.30f),new Vector3(0,1.258f,.32f),.124f,.124f,12);
                Box(Charcoal,0,1.183f,.31f,.248f,.155f,.02f);
                Box(Alloy,0,1.37f,.323f,.052f,.027f,.045f);
                Box(Chalk,0,1.207f,.322f,.124f,.037f,.006f);
                Box(Red,.135f,raised?1.36f:1.21f,raised?.12f:-.03f,.019f,raised?.305f:.03f,raised?.03f:.305f);
                Box(Red,.135f,raised?1.49f:1.235f,raised?.086f:-.156f,.023f,.073f,.095f);
            }

            void Collection(bool pair)
            {
                void Bin(float x,int color,int lid)
                {
                    // Nobody lines a bin up perfectly.
                    var model = Prop(TownDriveStreetProps.Bin, -.038f, x, 4*Mathf.Sin(origin.x*3+x*9));
                    if (model)
                    {
                        TownDriveStreetProps.Paint(model, "street.paint", color, owner.cans);
                        TownDriveStreetProps.Paint(model, "street.lid", lid, owner.cans);
                        return;
                    }
                    Box(color,x,.52f,0,.55f,.81f,.54f);
                    Box(Charcoal,x,.93f,0,.57f,.042f,.56f);
                    Box(lid,x,.984f,0,.602f,.081f,.59f);
                    Box(Chalk,x,.73f,.273f,.20f,.072f,.01f);
                    Box(Iron,x,.92f,-.337f,.53f,.053f,.086f);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Tube(Charcoal,new Vector3(x+j*.24f,.113f,-.197f),
                            new Vector3(x+j*.325f,.113f,-.197f),.113f,.113f,10);
                        Box(color,x+j*.185f,.44f,.275f,.031f,.53f,.029f);
                        Box(color,x+j*.217f,.87f,-.29f,.045f,.161f,.116f);
                    }
                }
                Bin(pair?-.36f:0, Pine,0x317347);
                if (pair) Bin(.36f,Blue,0x3f7eb4);
            }

            void Hydrant()
            {
                var model = owner.suburb?.Hydrant(owner.root.transform, origin, zAxis);
                if (model)
                {
                    model.SetActive(false);
                    owner.props.Add((model, origin));
                    return;
                }
                Post(Iron,0,0,0,.11f,.178f);
                Post(Gold,0,0,.11f,.674f,.139f);
                Post(Brass,0,0,.646f,.698f,.174f);
                Tube(Gold,new Vector3(0,.698f,0),new Vector3(0,.806f,0),.16f,.079f);
                Post(Red,0,0,.806f,.862f,.049f);
                for(int i=-1;i<=1;i++)
                {
                    var n=i==0 ? Vector3.forward : Vector3.right*i;
                    var p=Vector3.up*(i==0?.424f:.50f);
                    float radius=i==0?.102f:.073f;
                    Tube(Gold,p+n*.06f,p+n*.208f,radius,radius);
                    Tube(Red,p+n*.208f,p+n*.257f,radius+.019f,radius);
                    Tube(Iron,p+n*.257f,p+n*.28f,.036f,.036f,6);
                }
            }

            void Cabinet()
            {
                Box(Sand,0,.084f,0,1.23f,.168f,.86f);
                Box(Charcoal,0,.20f,0,1.07f,.09f,.72f);
                Box(0x637465,0,.75f,0,1.04f,1.03f,.68f);
                Box(0x758574,0,1.286f,0,1.105f,.075f,.738f);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(0x72846f,side*.251f,.762f,.351f,.482f,.97f,.034f);
                    Box(Iron,side*.05f,.765f,.38f,.028f,.121f,.027f);
                    for(int i=0;i<4;i++) Box(Iron,side*.26f,.387f+i*.048f,.375f,.307f,.023f,.021f);
                }
                Box(Gold,.25f,1.069f,.377f,.157f,.105f,.021f);
                Box(Chalk,-.25f,1.069f,.377f,.195f,.105f,.021f);
                Box(Iron,-.25f,1.069f,.39f,.125f,.035f,.008f);
            }

            void Lamp()
            {
                // Set the post back so the whole arm clears the curb.
                origin-=zAxis*.39f;
                if (Prop(TownDriveStreetProps.Pole, .448f)) return;
                Post(Sand,0,0,0,.26f,.24f);
                Post(Iron,0,0,.26f,.59f,.162f);
                Tube(Alloy,new Vector3(0,.59f,0),new Vector3(0,7.25f,0),.112f,.064f);
                Tube(Alloy,new Vector3(0,7.12f,0),new Vector3(0,7.43f,.51f),.053f,.039f);
                Box(Iron,0,7.455f,.79f,.42f,.104f,.69f);
                Box(Chalk,0,7.384f,.81f,.35f,.04f,.58f);
                Box(Iron,0,.89f,.104f,.083f,.225f,.016f);
            }

            void Bench(int finish)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    float x=j*.68f;
                    Box(Iron,x,.035f,0,.18f,.07f,.60f);
                    Box(Iron,x,.23f,0,.08f,.36f,.46f);
                    Box(Iron,x,.593f,-.26f,.079f,.694f,.068f);
                    Box(Iron,x,.398f,0,.096f,.066f,.58f);
                    Box(Iron,x,.53f,.19f,.047f,.253f,.048f);
                    Box(Iron,x,.662f,-.014f,.071f,.054f,.526f);
                }
                for(int i=0;i<4;i++)
                {
                    Box(finish,0,.453f,-.15f+i*.12f,1.76f,.048f,.105f);
                    Box(finish,0,.571f+i*.109f,-.21f,1.76f,.09f,.047f);
                }
            }

            void Dispenser()
            {
                Post(Iron,0,-.12f,0,1.89f,.044f);
                Box(Pine,0,1.65f,-.07f,.416f,.45f,.036f);
                // Paw pictogram over the roll slot. No texture or text lookup.
                for(int i=-1;i<=1;i++)
                    Tube(Chalk,new Vector3(.086f*i,1.766f-.029f*Math.Abs(i),-.055f),
                        new Vector3(.086f*i,1.766f-.029f*Math.Abs(i),-.04f),.036f,.033f,6);
                Tube(Chalk,new Vector3(0,1.615f,-.055f),new Vector3(0,1.615f,-.04f),.085f,.082f);
                Box(Pine,0,1.209f,.007f,.31f,.315f,.208f);
                Box(Charcoal,0,1.143f,.116f,.214f,.062f,.021f);
                Post(Pine,0,.025f,.164f,.742f,.184f);
                Post(Charcoal,0,.025f,.741f,.803f,.196f);
            }

            void Shelter()
            {
                Box(Sand,0,.04f,0,3.56f,.08f,1.43f);
                var basePoint=origin;
                origin+=Vector3.up*.08f;
                Bench(Jade);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(Iron,side*1.37f,1.16f,-.48f,.085f,2.35f,.085f);
                    Box(Jade,side*1.37f,2.26f,0,.127f,.126f,1.27f);
                    Tube(Iron,new Vector3(side*1.37f,1.8f,-.48f),new Vector3(side*1.37f,2.27f,.29f),.042f,.042f);
                }
                for(int i=0;i<5;i++) Box(Jade,0,.23f+i*.14f,-.48f,2.68f,.08f,.062f);
                Box(Jade,0,2.374f,0,3.215f,.128f,1.36f);
                Box(Gold,0,2.4f,.685f,3.24f,.069f,.035f);
                // Timetable frame and a high-contrast bus pictogram.
                Box(Charcoal,-1.05f,1.418f,-.49f,.638f,1.117f,.088f);
                Box(Chalk,-1.05f,1.418f,-.435f,.538f,1.007f,.037f);
                for(int i=0;i<5;i++) Box(i==0?Jade:Alloy,-1.05f,1.765f-i*.149f,-.41f,.435f,.065f,.023f);
                Post(Iron,1.46f,.44f,0,2.07f,.041f);
                Box(Blue,1.46f,1.883f,.491f,.47f,.496f,.056f);
                Box(Chalk,1.46f,1.891f,.526f,.313f,.281f,.02f);
                Box(Blue,1.46f,1.927f,.541f,.257f,.105f,.012f);
                for(int i=-1;i<=1;i+=2) Box(Chalk,1.46f+i*.101f,1.73f,.531f,.057f,.062f,.023f);
                origin=basePoint;
            }

            void Forecourt(Vector3 garden)
            {
                // Both displays sit against the wall or fence on the 4 m slab.
                // Leave the garden crossing and the full 18 m entrance bay clear.
                for(int side=-1;side<=1;side+=2)
                {
                    Frame(garden+new Vector3(11.27f*side,0,-1.44f),-Vector3.forward);
                    for(int i=-1;i<=1;i++) Box(Oak,i*1.01f,.052f,0,.125f,.104f,1.31f);
                    for(int i=-3;i<=3;i++) Box(0xb58756,0,.122f,i*.193f,2.45f,.045f,.168f);
                    for(int row=0;row<2;row++)
                        for(int column=0;column<4;column++)
                        {
                            float x=-.89f+column*.59f,z=row==0?-.306f:.306f;
                            int clay=side<0 ? (column%2==0?0xb66645:0xc17b56) : (column%2==0?0x526c65:0x5c6258);
                            int count=3+((column+row)%3)+(row==0?3:0);
                            Tube(clay,new Vector3(x,.144f,z),new Vector3(x,.54f,z),.164f,.23f,12);
                            for(int i=0;i<count;i++)
                            {
                                float y=.506f+i*.113f;
                                Post(clay,x,z,y,y+.066f,.25f);
                                Post(clay,x,z,y+.066f,y+.116f,.223f);
                            }
                            float rim=.506f+(count-1)*.113f+.117f;
                            Post(Charcoal,x,z,rim-.006f,rim,.193f);
                        }
                }
            }
        }
    }
}
