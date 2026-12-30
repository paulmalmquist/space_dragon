using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // Keep the room in its own render layer. The world and the chase spring still
    // advance, even while one of the six terminals has the player's attention.
    internal sealed class CabinConsole : System.IDisposable
    {
        const int Layer = 30;
        const float Distance = 1.20f;

        public CabinWalk Walk { get; } = new CabinWalk();
        public bool Walking => focused == 0 && Walk.Walking;
        public int Nearby => focused == 0 && Settled && !leaving ? Walk.Nearby : 0;
        public Transform ShieldMount => screens[6];

        int focused;
        readonly GameObject root;
        readonly CabinRoom room;
        readonly CabinCrew crew;
        bool shieldCut, shieldView;
        public int CrewCount => crew?.Count ?? 0;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        public string CrewDiagnostics() => crew?.Diagnostics() ?? "{\"people\":[]}";
#endif
        readonly CockpitRail core;
        readonly Transform[] screens = new Transform[CabinWalk.Stations + 1];
        readonly Texture2D[] glass = new Texture2D[CabinWalk.Stations + 1];
        readonly Material[] backlight = new Material[CabinWalk.Stations + 1];
        readonly Mesh panel;
        readonly Light reactor;
        Quaternion fromRotation, targetRotation, rotation, flightRotation;
        Vector3 from, target, position, flightPosition;
        float elapsed, duration, lens, fromLens, toLens, flightLens, flightNear;
        int mask;
        CameraClearFlags clear;
        bool entering, leaving, showing;

        public bool Settled => elapsed >= duration;
        public float Fade { get; private set; }

        public CabinConsole(TripoHullLibrary tripo, CockpitRail switches)
        {
            root = new GameObject("Evenfall / service deck");
            root.SetActive(false);
            // Keep the isolated room near the origin for sub-mm skinning.
            root.transform.position = new Vector3(0,-128,0);
            bool staffed=true;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            staffed=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-noCabinCrew")<0;
#endif
            room = new CabinRoom(root.transform,staffed);
            if (staffed)
            {
                crew=new CabinCrew(root.transform);
                LightAt(new Vector3(-.48f,1.88f,.24f),new Color(.94f,.93f,1),2.6f,1.55f);
                // Recessed light above the shield controls. All the aisle
                // lamps are behind Maria when she turns to read the screen.
                LightAt(new Vector3(1.70f,1.82f,.37f),new Color(1,.88f,.79f),1.38f,.47f);
            }
            LightAt(new Vector3(0,2.18f,3.35f),new Color(1,.82f,.7f),3.6f,1.4f);
            LightAt(new Vector3(0,2.18f,6.2f),new Color(.69f,.85f,1),3.6f,1.5f);
            reactor = LightAt(new Vector3(.74f,1.08f,1.44f),new Color(.25f,.94f,1),1.65f,1);
            var cradle = Child("Core", new Vector3(1.1f,0,1.8f));
            cradle.localRotation = Quaternion.Euler(0, 40, 0);
            core = new CockpitRail(cradle, true);
            var hatch = Child("Chest hatch",new Vector3(0,.052f,.75f));
            hatch.localScale = new Vector3(.68f,.24f,.68f);
            tripo.FitPressurePlate(hatch);
            panel = ScreenMesh();
            for (int i = 1; i <= CabinWalk.Stations; i++)
            {
                Transform anchor = screens[i] = Child("Station " + i, CabinWalk.Location(i));
                anchor.localRotation = i == 5 ? Quaternion.identity : Quaternion.Euler(0,i%2==1 ? -90 : 90,0);
                var mat = backlight[i] = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor",Color.black);
                mat.SetFloat("_Smoothness",.21f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",Color.white*.75f);
                mat.SetTexture("_EmissionMap",glass[i] = Standby(i));
                anchor.gameObject.AddComponent<MeshFilter>().sharedMesh = panel;
                var surface = anchor.gameObject.AddComponent<MeshRenderer>();
                surface.sharedMaterial = mat;
                surface.shadowCastingMode = ShadowCastingMode.Off;
                // The shield's physical yoke and hand grips replace the switch rails.
                if (i == 6) continue;
                for (int side=-1; side<=1; side+=2)
                    switches.Install(anchor, new Vector3(side*.373f,-.515f,-.015f),
                        Quaternion.Euler(-58,0,0),new Vector3(side*.46f,.38f,.36f));
            }
            room.Outfit(screens[1], screens[5]);
            foreach (var part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Layer;
        }

        Transform Child(string name, Vector3 local)
        {
            var part = new GameObject(name).transform;
            part.SetParent(root.transform,false);
            part.localPosition = local;
            return part;
        }

        Light LightAt(Vector3 at, Color color, float range, float intensity)
        {
            var light = Child("Recessed lamp",at).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << Layer;
            return light;
        }

        static Mesh ScreenMesh()
        {
            var mesh = new Mesh { name = "Cabin / instrument glass" };
            mesh.vertices = new [] { new Vector3(-.66f,-.42f,0),new Vector3(-.66f,.42f,0),
                new Vector3(.66f,.42f,0),new Vector3(.66f,-.42f,0) };
            mesh.uv = new [] {Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            mesh.triangles = new [] {0,1,2,2,3,0};
            mesh.RecalculateNormals();
            return mesh;
        }

        // Idle screens have independent luminous markings, visible down the aisle.
        static Texture2D Standby(int index)
        {
            // Double the panel sampling so tilted rings keep a smooth edge.
            const int scale=2, w=320*scale, h=200*scale;
            var display = new Texture2D(w,h,TextureFormat.RGBA32,true) {wrapMode=TextureWrapMode.Clamp};
            var pixels = new Color32[w*h];
            Color32 light = CabinLayout.Accent(index);
            Color32 dim = new Color32(24,73,91,255);
            for (int y=0; y<h; ++y)
            for (int x=0; x<w; ++x)
            {
                int column=x/scale, row=y/scale;
                float dx = (x-w*.5f)/scale, dy = (y-h*.5f)/scale;
                int r = (int)Mathf.Sqrt(dx*dx+dy*dy);
                int side = Mathf.Abs((int)dx);
                bool edge = column<6 || row<6 || column>=314 || row>=194;
                bool glyph;
                int rise = Mathf.Abs((int)dy);
                switch (index)
                {
                    case 1: // hexagonal hull plate
                        float edgeDistance = Mathf.Max(side, .5f*side+.866f*rise);
                        glyph = edgeDistance<37 && edgeDistance>29 || edgeDistance<14;
                        break;
                    case 2: // compressor
                        glyph = side<6 && rise<42 || side>13 && side<23 && rise<32 ||
                            side>30 && side<39 && rise<22;
                        break;
                    case 3: // tuning crosshair
                        glyph = (rise<3 || side<3) && r<45 && r>13 || r<8 || r>24 && r<29;
                        break;
                    case 4: // power routing
                        glyph = side<36 && side%28<10 && dy>=-32 && dy<(side<10 ? 42 : 12);
                        break;
                    case 6: // crested shield with a tapered lower edge
                        float width = dy < -10 ? 35 + (dy + 10) * .89f : 35;
                        float lip = 43 - side * .36f;
                        glyph = dy > -47 && dy <= lip && side <= width &&
                            (side >= width - 7 || dy > lip - 7 || (side < 4 && rise < 27));
                        break;
                    default:
                        glyph = r>=34 && r<38 || Mathf.Abs(side+rise-16)<3 || side<3 && dy>16 && dy<68;
                        break;
                }
                bool bright = row>182 && row<188 && column>15 && column<15+index*32 && (column-15)%32<26 ||
                    side>108 && side<136 && row>37 && row<146 && row%12<4 && row<108+index*7 ||
                    r>=57 && r<60 && (dx>4 || dy<0 || dx<-4) || glyph;
                bool ticks = r>64 && r<70 && Mathf.Abs(Mathf.Sin(32*Mathf.Atan2(dy,dx)))<.14f;
                bool trim = x%40==0 || y%40==0 || r==72 || row==14 ||
                    side>105 && side<139 && (row==34 || row==149);
                Color32 tone = edge ? new Color32(43,61,74,255) : bright || ticks ? light :
                    trim ? dim : new Color32(8,23,34,255);
                float gain = (1-.19f*(side/160f))*(.97f+(y%3)*.027f);
                pixels[y*w+x] = new Color32((byte)Mathf.Min(255,tone.r*gain),
                    (byte)Mathf.Min(255,tone.g*gain),(byte)Mathf.Min(255,tone.b*gain),255);
            }
            display.SetPixels32(pixels);
            display.Apply(true,true);
            return display;
        }

        public void Open(Camera camera, bool snap)
        {
            mask = camera.cullingMask;
            clear = camera.clearFlags;
            flightNear = camera.nearClipPlane;
            root.SetActive(true);
            shieldView=false;
            position = new Vector3(0,1.58f,.53f);
            rotation = Quaternion.Euler(12,78,0);
            lens = 64;
            Walk.Reset();
            Focus(0,snap);
            entering = !snap;
        }

        public void Focus(int station, bool snap)
        {
            leaving = entering = false;
            from = position; fromRotation = rotation; fromLens = lens;
            shieldCut = crew!=null && shieldView!=(station==6);
            focused = station;
            Walk.Stop();
            targetRotation = station == 0 ? Quaternion.Euler(-Walk.Pitch, Walk.Yaw, 0) : screens[station].localRotation;
            target = station == 0 ? Walk.Position : CabinWalk.Location(station) - targetRotation * Vector3.forward * Distance;
            // Keep the two hands and shield yoke visible under the screen.
            if (station == 6) target.y -= .15f;
            float pixelsPerMetre = station == 6 ? 610 : 790;
            toLens = station == 0 ? 65 : 2 * Mathf.Atan(450f / (Distance * pixelsPerMetre)) * Mathf.Rad2Deg;
            duration = station == 0 ? .6f : .45f;
            elapsed = snap ? duration : 0;
        }

        public void WalkInput(Vector2 move, Vector2 turnDegrees, float dt)
        {
            if (focused != 0 || !Settled || leaving) return;
            Walk.Tick(move, turnDegrees, dt);
            target = Walk.Position;
            targetRotation = Quaternion.Euler(-Walk.Pitch, Walk.Yaw, 0);
        }

        public void Return(bool snap)
        {
            Walk.Reset();
            Focus(0,snap);
            leaving = !snap;
            duration = .5f;
        }

        public void Show(DogfightEncounter game,Camera camera, float dt, float clock, float hit, bool reduced)
        {
            flightPosition = camera.transform.position;
            flightRotation = camera.transform.rotation;
            flightLens = camera.fieldOfView;
            showing = true;
            camera.cullingMask = 1 << Layer;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = .035f;
            elapsed = reduced ? duration : Mathf.Min(elapsed+dt,duration);
            float t = Mathf.SmoothStep(0,1,elapsed/duration);
            Fade = reduced ? 0 : entering ? 1-Mathf.Clamp01(t*3) : leaving ? Mathf.Clamp01(2*t-1) : 0;
            // The view takes the place of the operator at the shield panel.
            // Switch only behind the instrument transition, never show two Marias.
            if (shieldCut && !reduced)
                Fade=Mathf.Max(Fade,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.44f,Mathf.Abs(t-.5f))));
            if (t>=.5f) shieldView=focused==6;
            position = t >= 1 ? target : CabinWalk.Transfer(from,target,t);
            rotation = Quaternion.Slerp(fromRotation,targetRotation,t);
            lens = Mathf.Lerp(fromLens,toLens,t);
            float tilt = reduced ? 0 : hit*1.2f*Mathf.Sin(41*clock);
            float fit = Mathf.Min(1, camera.aspect * 900/1320);
            camera.transform.SetPositionAndRotation(root.transform.position+position,rotation*Quaternion.Euler(0,0,tilt));
            camera.fieldOfView = 2*Mathf.Atan(Mathf.Tan(lens*.5f*Mathf.Deg2Rad)/fit)*Mathf.Rad2Deg;
            room.Tick(clock,hit);
            room.Indicate(game.Cabin, game.Spool > 0);
            crew?.Tick(game,position,shieldView,dt,clock,reduced);
            reactor.intensity = .44f + .11f*Mathf.Sin(clock*3);
        }

        public int Pick(Vector2 pixel)
        {
            // The simulation has restored the flight lens for aiming. Pick against
            // the independently retained cabin pose and projection.
            var p = new Vector3(pixel.x-Screen.width*.5f, pixel.y-Screen.height*.5f,
                CabinLayout.Scale*450/Mathf.Tan(lens*.5f*Mathf.Deg2Rad));
            Vector3 dir = rotation*p.normalized;
            int picked = 0;
            float range = 10;
            for (int i=1;i<=CabinWalk.Stations;i++)
            {
                Vector3 normal = screens[i].forward;
                float dot = Vector3.Dot(dir,normal);
                if (dot <= .01f) continue;
                Vector3 to = CabinWalk.Location(i)-position;
                float d = Vector3.Dot(normal,to)/dot;
                Vector3 onGlass = Quaternion.Inverse(screens[i].localRotation)*(d*dir-to);
                if (d>0 && d<range && Mathf.Abs(onGlass.x)<.68f && Mathf.Abs(onGlass.y)<.47f)
                    { range=d; picked=i; }
            }
            return picked;
        }

        public void Restore(Camera camera)
        {
            if (!showing) return;
            showing = false;
            camera.transform.SetPositionAndRotation(flightPosition,flightRotation);
            camera.fieldOfView = flightLens;
            camera.cullingMask = mask;
            camera.clearFlags = clear;
            camera.nearClipPlane = flightNear;
        }

        public void Close(Camera camera)
        {
            Restore(camera);
            root.SetActive(false);
        }

        public void Dispose()
        {
            crew?.Dispose();
            room.Dispose();
            core.Dispose();
            for (int i=1; i<=CabinWalk.Stations; i++) { Object.Destroy(glass[i]); Object.Destroy(backlight[i]); }
            Object.Destroy(panel);
            Object.Destroy(root);
        }
    }
}
