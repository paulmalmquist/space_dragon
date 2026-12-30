using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        sealed partial class OscarOptics
        {
            // Orbital scenery. The flight adapter owns the exclusion sphere
            // and course. No child of this mount has a collider or a trigger.
            const float Radius = 475;
            const int MapWidth = 512, MapHeight = MapWidth / 2;
            const int Earth = 0, Market = 1, Hatchery = 2, Spires = 3, Forge = 4, Viera = 5;
            static readonly Color[] Air =
            {
                new Color(.24f,.68f,1), new Color(.08f,.9f,.95f), new Color(1,.6f,.32f),
                new Color(.65f,.78f,1), new Color(1,.41f,.067f), new Color(.43f,.34f,1)
            };
            static readonly Vector3 Sun = new Vector3(-.8f,.53f,-.29f).normalized;
            readonly Material[] discs = new Material[OscarWorlds.All.Length];
            readonly bool[] detailed = new bool[OscarWorlds.All.Length];
            readonly Color32[] texels = new Color32[MapWidth*MapHeight];
            Transform anchor, satellite, dock, atmosphere, landing;
            Material skyLight, rails;
            MeshRenderer sphere;
            MeshFilter port;
            Mesh globe;
            int shown = -1, generating = -1, row;
            Vector3 center;

            void InitOrbit()
            {
                anchor = Node("Ephemeris / fixed orbital position",scene);
                globe = Globe();
                sphere = Part("Day and night",anchor,globe,Map(Earth));
                var metal = Foundry();
                landing = Part("Approach deck",scene,LandingPad(),
                    Paint("Guidance lamps",new Color(1.2f,1.18f,1.1f),metal)).transform;
                dock = Part("Mooring and orbital yards",anchor,null,
                    rails = Paint("Harbour lights",Color.white,metal)).transform;
                port = dock.GetComponent<MeshFilter>();
                atmosphere = Part("Limb scattering",anchor,
                    Geometry("Limb",new List<Vector3> {new Vector3(-1,-1),new Vector3(1,-1),
                        new Vector3(1,1),new Vector3(-1,1)},new List<int>{0,1,2,0,2,3},
                        new List<Vector2>{Vector2.zero,Vector2.right,Vector2.one,Vector2.up}),
                    skyLight = Paint("Airglow",Air[0],Scattering(),2975,true)).transform;

                // Borrow the installed global satellite and cloud layers for
                // Earth, without parenting or cloning the moving gameplay sky.
                if (game.earth)
                {
                    satellite = Node("Earth / satellite layers",anchor);
                    satellite.localScale = Vector3.one*2;
                    satellite.localRotation = Quaternion.Euler(-17,101,0);
                    foreach (var r in home)
                    {
                        if (!r.enabled || r.sharedMaterial == null ||
                            !(r.transform == game.earth.transform || r.name.StartsWith("Cloud layer"))) continue;
                        var filter = r.GetComponent<MeshFilter>();
                        if (!filter || !filter.sharedMesh) continue;
                        var layer = Part(r.name,satellite,filter.sharedMesh,r.sharedMaterial);
                        if (r.transform != game.earth.transform)
                            layer.transform.localScale = r.transform.localScale;
                    }
                    if (satellite.childCount == 0) satellite = null;
                }
            }

            void DrawOrbit(string current,string course,Vector3 position,bool hasBody,
                float transit,float reveal,bool reduced)
            {
                int here = OscarWorlds.Find(current)?.Index ?? Earth;
                int there = OscarWorlds.Find(course)?.Index ?? here;
                var dial = Map(there);
                if (previewLens.sharedMaterial != dial) previewLens.sharedMaterial = dial;
                if (!detailed[there]) Detail(there);
                else if (hasBody && !detailed[here]) Detail(here);
                else if (there == Market || there == Viera || there == Forge) Port(there);

                bool clear = transit < .14f || reveal > 0;
                Show(landing,clear && game.PortAvailable);
                landing.position = game.oscarPad;
                Show(anchor,hasBody && clear);
                if (!hasBody) { shown = -1; return; }
                // Capture a meridian only on arrival. Flying round the planet
                // must reveal its other side, even at strafe speed.
                var delta = position-eye.position;
                if (shown != here || center != position)
                {
                    shown = here;
                    center = position;
                    anchor.SetPositionAndRotation(center,Quaternion.LookRotation(delta,game.Flight.Up));
                    sphere.sharedMaterial = Map(here);
                    bool earthLayer = here == Earth && satellite != null;
                    Show(sphere.transform,!earthLayer);
                    if (satellite) Show(satellite,earthLayer);
                    bool hasPort = here == Market || here == Forge || here == Viera;
                    Show(dock,hasPort);
                    if (hasPort) port.sharedMesh = Port(here);
                    dock.localRotation = here == Viera ? Quaternion.Euler(55,0,-28) :
                        here == Forge ? Quaternion.Euler(22,0,29) : Quaternion.Euler(-13,0,14);
                    rails.SetColor("_BaseColor",here == Viera ? new Color(.59f,.72f,1.37f) :
                        here == Forge ? new Color(.95f,.61f,.5f) : new Color(1.24f,1.07f,.89f));
                    skyLight.SetColor("_BaseColor",Air[here]);
                }
                float size = (!reduced && reveal > 0) ? Mathf.Lerp(.42f,1,Ease(0,.86f,reveal)) : 1;
                anchor.localScale = Vector3.one*(size*Radius);
                // A thin glow immediately outside the geometric limb. Correct
                // the apparent radius at all allowed distances, including orbit.
                float edge = Mathf.Sqrt(Mathf.Max(.12f,1-size*size*Radius*Radius/delta.sqrMagnitude));
                atmosphere.rotation = Quaternion.LookRotation(delta,eye.up);
                atmosphere.localScale = Vector3.one*(1.22f/edge);
            }

            Mesh Globe()
            {
                const int nx = 128, ny = nx/2;
                var vertices = new List<Vector3>();
                var uv = new List<Vector2>();
                var faces = new List<int>();
                for (int y=0;y<=ny;++y) for(int x=0;x<=nx;++x)
                {
                    float u = x/(float)nx, v = y/(float)ny;
                    int i = vertices.Count;
                    vertices.Add(Normal(u,v)); uv.Add(new Vector2(u,v));
                    if (x == nx || y == ny) continue;
                    faces.Add(i); faces.Add(i+nx+1); faces.Add(i+nx+2);
                    faces.Add(i); faces.Add(i+nx+2); faces.Add(i+1);
                }
                return Geometry("Longitudes",vertices,faces,uv);
            }

            static Vector3 Normal(float u,float v)
            {
                float a = (u-.5f)*2*Mathf.PI, b = (v-.5f)*Mathf.PI, cb = Mathf.Cos(b);
                return new Vector3(cb*Mathf.Sin(a),Mathf.Sin(b),-cb*Mathf.Cos(a));
            }

            Texture2D Texture(string name,int width,int height,Color32[] pixels,bool mip = true)
            {
                var map = Own(new Texture2D(width,height,TextureFormat.RGBA32,mip,true)
                    { name=name, wrapModeV=TextureWrapMode.Clamp });
                map.SetPixels32(pixels);
                map.Apply(mip,true);
                return map;
            }

            Texture2D Scattering()
            {
                const int size = 128;
                var data = new Color32[size*size];
                for(int i=0;i<data.Length;++i)
                {
                    float x = (i%size+.5f)*2/size-1, y = (i/size+.5f)*2/size-1;
                    float r = Mathf.Max(0,Mathf.Sqrt(x*x+y*y)*1.22f-1);
                    float a = .69f*Mathf.Exp(-86*r)+.19f*Mathf.Exp(-21*r);
                    data[i] = new Color(1,1,1,a);
                }
                return Texture("Upper atmosphere",size,size,data);
            }

            // The first frame needs only a thumbnail. Spread the full map
            // over the approach instead of baking six worlds on cockpit entry.
            Material Map(int index)
            {
                if (discs[index] != null) return discs[index];
                const int size = 64;
                var data = new Color32[size*size/2];
                for (int i=0;i<data.Length;++i)
                    data[i] = Terrain(index,(i%size+.5f)/size,(i/size+.5f)*2/size);
                var id = OscarWorlds.All[index].Id;
                var thumbnail = Texture(id,size,size/2,data);
                return discs[index] = Paint(id,index == Forge ? Color.white*1.28f : Color.white,thumbnail);
            }

            void Detail(int index)
            {
                if (generating != index) { generating = index; row = 0; }
                int target = Mathf.Min(row+4,MapHeight);
                for (;row<target;++row)
                    for (int x=0;x<MapWidth;++x)
                        texels[row*MapWidth+x] = Terrain(index,(x+.5f)/MapWidth,(row+.5f)/MapHeight);
                if (row < MapHeight) return;
                Map(index).SetTexture("_BaseMap",Texture(OscarWorlds.All[index].Id,MapWidth,MapHeight,texels));
                detailed[index] = true;
            }

            static Color32 Terrain(int world,float u,float v)
            {
                // All noise is sampled from the sphere, including longitude
                // zero. One prelit map, no layer of transparent cloud quads.
                Vector3 n = Normal(u,v);
                float x = n.x+.57f*n.z+world*2.81f, y = n.y-.31f*n.z;
                float broad = Mathf.PerlinNoise(13+x*3.1f,16+y*3.1f);
                float coast = Mathf.PerlinNoise(6+x*9,19+y*11+2*broad);
                float drift = Mathf.PerlinNoise(34+x*21+coast,19+y*39+broad*5);
                float detail = Mathf.PerlinNoise(5+x*117,6+y*147+drift*7);
                float land = .59f*broad+.26f*coast+.1f*drift+.05f*detail;
                float field = .41f*coast+.45f*drift+.14f*detail;
                float light = Vector3.Dot(n,Sun);
                float day = Ease(-.15f,.45f,light);
                float brightness = .027f+.15f*day+.92f*Mathf.Max(0,light);
                Color surface, glow = Color.black;
                if (world == Forge)
                {
                    float fire = Ease(.23f,.76f,field+.32f*land-.15f);
                    return new Color(.65f+.35f*fire,.103f+.65f*fire,.014f+.23f*fire*fire);
                }
                if (world == Market)
                {
                    // Blue waterways meet in gilded locks and tiny illuminated
                    // districts on the night side. Leave deep water between them.
                    float city = Ease(.419f,.51f,land);
                    float w = (u+.074f*n.y+.009f*coast)*28, h = (v+.021f*coast)*19;
                    float canal = Mathf.Min(Mathf.Abs(Mathf.Repeat(w,1)-.5f),
                        Mathf.Abs(Mathf.Repeat(h,1)-.5f));
                    float rail = 1-Ease(.005f,.066f,Mathf.Abs(canal-.061f));
                    float lamps = Ease(.48f,.73f,detail+.18f*drift);
                    var shallows = Color.Lerp(new Color(.008f,.095f,.16f),new Color(.06f,.55f,.48f),land);
                    var masonry = Color.Lerp(new Color(.071f,.17f,.26f),new Color(.92f,.56f,.19f),field);
                    surface = Color.Lerp(shallows,masonry,city*Ease(.014f,.059f,canal));
                    glow = new Color(1,.42f,.065f)*city*(.17f+.83f*lamps)*(.15f+.63f*rail);
                }
                else if (world == Hatchery)
                {
                    float bands = Mathf.Sin(n.y*21+4*coast+6*land);
                    surface = Color.Lerp(new Color(.33f,.081f,.18f),new Color(1,.72f,.29f),
                        Ease(.21f,.74f,field+.12f*bands));
                    glow = new Color(.31f,.1f,.017f)*Ease(.3f,.7f,land);
                }
                else if (world == Spires)
                {
                    float cliffs = Ease(.012f,.119f,Mathf.Abs(land-.488f));
                    surface = Color.Lerp(new Color(.047f,.037f,.092f),new Color(.67f,.41f,.39f),cliffs*drift);
                    surface = Color.Lerp(surface,new Color(.79f,.89f,.98f),Ease(.72f,.91f,cliffs*field));
                }
                else if (world == Viera)
                {
                    surface = Color.Lerp(new Color(.014f,.012f,.052f),new Color(.19f,.13f,.44f),land);
                    glow = new Color(.19f,.58f,1)*(1-Ease(.002f,.017f,Mathf.Abs(.52f-land)))*Ease(.42f,.7f,drift);
                }
                else
                {
                    surface = Color.Lerp(new Color(.025f,.099f,.31f),new Color(.21f,.36f,.16f),Ease(.5f,.55f,land));
                    surface = Color.Lerp(surface,Color.white,Ease(.72f,.96f,Mathf.Abs(n.y)+.12f*field));
                }
                var cloud = new Color(.92f,.95f,1);
                float coverage = (world == Viera ? .21f : .86f)*Ease(.563f,.764f,field);
                var lit = Color.Lerp(surface,cloud,coverage)*brightness + glow;
                lit += Air[world]*(.023f+.035f*day);
                lit.a = 1;
                return lit;
            }
        }
    }
}
