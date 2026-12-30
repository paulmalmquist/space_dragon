using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        OscarOptics oscarOptics;

        // These are samples of the simulation's three phases. The effects never
        // advance a jump, supply a heading, move a collider or steer the camera.
        void PresentOscarEffects(float dt, string currentId, string courseId, float charge,
            float transit, float reveal, Vector3 planetWorld, float voice, bool active, bool reduced)
        {
            if (!gameCamera) return;
            bool visible = active || charge > 0 || transit > 0 || reveal > 0;
            if (!visible && oscarOptics == null) return;
            oscarOptics ??= new OscarOptics(this);
            oscarOptics.Draw(visible, dt, currentId, courseId, charge, transit, reveal,
                planetWorld, voice, reduced);
        }

        void DisposeOscarEffects()
        {
            oscarOptics?.Dispose();
            oscarOptics = null;
        }

        sealed partial class OscarOptics : IDisposable
        {
            readonly DogfightEncounter game;
            readonly Transform eye, scene, seatPanel, preview, bezel, meter;
            readonly MeshRenderer[] home;
            readonly bool[] homeHidden;
            readonly List<Object> resources = new List<Object>();
            readonly Material copper, jade;
            readonly Light lamp;
            readonly MeshRenderer previewLens;
            readonly Shader unlit;
            float clock, lastCharge, lastTransit, lastReveal, response;
            bool masked;

            T Own<T>(T asset) where T : Object { resources.Add(asset); return asset; }
            static Transform Node(string name, Transform parent)
            {
                var mount = new GameObject(name).transform;
                mount.SetParent(parent, false);
                return mount;
            }
            static MeshRenderer Part(string name, Transform parent, Mesh mesh, Material finish)
            {
                var mount = Node(name, parent);
                mount.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = mount.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = finish;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                return renderer;
            }
            static void Show(Transform t, bool state)
            {
                if (t.gameObject.activeSelf != state) t.gameObject.SetActive(state);
            }
            Material Paint(string name, Color color, Texture2D map = null, int queue = 0, bool add = false)
            {
                var m = Own(new Material(unlit) { name = "Oscar / " + name });
                m.SetColor("_BaseColor",color);
                if (map != null) m.SetTexture("_BaseMap",map);
                m.SetFloat("_Cull",(float)CullMode.Off);
                if (queue != 0)
                {
                    m.SetFloat("_Surface",1);
                    m.SetFloat("_Blend",add ? 2 : 0);
                    m.SetFloat("_ZWrite",0);
                    m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend",(float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetOverrideTag("RenderType","Transparent");
                    m.renderQueue = queue;
                }
                return m;
            }
            static float Ease(float x, float y, float v) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(x,y,v));
            static Vector3 DialPoint(float x, float y, float depth) =>
                new Vector3((x-800)*depth/900,(450-y)*depth/900,depth);

            public OscarOptics(DogfightEncounter encounter)
            {
                game = encounter;
                eye = game.gameCamera.transform;
                scene = Node("Oscar / orbital approach",null);
                unlit = Shader.Find("Universal Render Pipeline/Unlit");
                home = game.earth ? game.earth.GetComponentsInChildren<MeshRenderer>(true) : Array.Empty<MeshRenderer>();
                homeHidden = new bool[home.Length];
                InitOrbit();
                InitFold();

                seatPanel = Node("Oscar / instruments",eye);
                // Match the 1600 × 900 sight-line aperture of CockpitInterior.
                // A brass gimbal on the port brace encloses a miniature of the
                // actual course model. The reticle and target scanner stay clear.
                preview = Node("Wayfinder",seatPanel);
                preview.localPosition = DialPoint(190,516,.86f);
                preview.localScale = Vector3.one * .041f;
                previewLens = Part("Ephemeris",preview,globe,discs[0]);
                previewLens.transform.localScale = Vector3.one * .78f;
                copper = Paint("Inlaid brass",new Color(1.48f,.52f,.093f));
                jade = Paint("Dragon core",Color.white);
                var backing = Paint("Ceramic bezel",new Color(.022f,.048f,.078f));
                Part("Pressure case",preview,Hoop(.73f,1.108f,72,1),backing);
                bezel = Part("Heading teeth",preview,Hoop(.87f,1.04f,24,.72f),copper).transform;
                bezel.localPosition = Vector3.back*.055f;
                var halo = Part("Oscillator",preview,Hoop(.79f,.84f,96,1),jade).transform;
                halo.localPosition = Vector3.back*.078f;

                // The existing central row of indicators lights from the centre
                // outward under load. Keep its ends clear of cockpit alerts.
                var strips = new List<Vector3>();
                var faces = new List<int>();
                for (int i = 0; i < 22; i++)
                {
                    float x = (i - 10.5f) / 11;
                    int j = strips.Count;
                    strips.Add(new Vector3(x-.032f,-.034f,0)); strips.Add(new Vector3(x+.032f,-.034f,0));
                    strips.Add(new Vector3(x+.032f,.034f,0)); strips.Add(new Vector3(x-.032f,.034f,0));
                    Quad(faces,j);
                }
                meter = Part("Core level",seatPanel,Geometry("Core vanes",strips,faces),jade).transform;
                meter.localPosition = DialPoint(800,679,.968f);
                lamp = Node("Panel bounce",seatPanel).gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = .92f;
                lamp.shadows = LightShadows.None;
                lamp.transform.localPosition = DialPoint(800,653,.57f);
            }

            void Mask(bool hide)
            {
                if (hide == masked) return;
                masked = hide;
                for (int i = 0; i < home.Length; ++i)
                {
                    if (!home[i]) continue;
                    if (hide) homeHidden[i] = home[i].forceRenderingOff;
                    home[i].forceRenderingOff = hide || homeHidden[i];
                }
            }

            public void Draw(bool active, float dt, string current, string course, float charge,
                float transit, float reveal, Vector3 position, float voice, bool reduced)
            {
                Show(scene,active);
                bool instrument = active && game.InstrumentsVisible && !game.CabinActive;
                Show(seatPanel,instrument);
                if (!active)
                {
                    Mask(false);
                    Show(veilSpace,false);
                    lastCharge = lastTransit = lastReveal = response = 0;
                    return;
                }
                float drive = charge * (1 - Ease(0,.76f,reveal));
                float veil = Ease(0,.12f,transit) * (1 - Ease(.015f,.57f,reveal));
                clock += game.Paused ? 0 : Mathf.Max(0,dt);
                // Never double the old Earth horizon and the local orbital body.
                bool hasBody = (position - eye.position).sqrMagnitude > 1 && position != Vector3.zero;
                Mask(hasBody || veil >= .99f);
                DrawOrbit(current,course,position,hasBody,transit,reveal,reduced);
                DrawFold(charge,transit,reveal,drive,veil,reduced);

                if (instrument)
                {
                    float a = 2 * Mathf.Tan(game.gameCamera.fieldOfView*Mathf.Deg2Rad*.5f);
                    float mag = game.InstrumentScale;
                    seatPanel.localScale = new Vector3(a*game.gameCamera.aspect*9/16*mag,a*mag,1);
                    var shift = game.InstrumentShift;
                    seatPanel.localPosition = new Vector3(shift.x*.884f*a*game.gameCamera.aspect/1600,
                        -a*shift.y*.884f/900,0);
                    response = Mathf.Lerp(response,Mathf.Clamp01(voice),1-Mathf.Exp(-dt*19));
                    float pulse = Mathf.Clamp01(.12f+response*.77f+drive*.84f+.044f*Mathf.Sin(3*clock));
                    var cyan = new Color(.09f,.76f,.91f);
                    var gold = new Color(1,.43f,.08f);
                    var baseColor = Color.Lerp(cyan,gold,drive*drive);
                    lamp.color = baseColor;
                    lamp.intensity = .06f + .35f*pulse;
                    jade.SetColor("_BaseColor",baseColor*(1.05f+pulse*2.1f));
                    copper.SetColor("_BaseColor",gold*(.78f+pulse));
                    float span = reduced ? .56f : .18f+.82f*pulse;
                    meter.localScale = new Vector3(.156f*span,.145f,1);
                    bezel.localRotation = reduced ? Quaternion.identity :
                        Quaternion.AngleAxis(46*drive+7*response+3*clock,Vector3.forward);
                }
                Sound(charge,transit,reveal);
            }

            // FilmVoice and the in-game sound controls share this same bounded
            // effects bus. The two rising notes echo the Market Moon handshake.
            void Sound(float charge,float transit,float reveal)
            {
                var audio = game.sound;
                if (audio && !game.Paused)
                {
                    var rig = audio.Combat;
                    if (lastCharge <= 0 && charge > 0) rig?.RepairClick();
                    if (lastCharge < .26f && charge >= .26f) rig?.TuneStep(2);
                    if (lastCharge < .62f && charge >= .62f && rig?.HyperspaceSpool() != true) audio.PlayRoll();
                    if (lastTransit <= 0 && transit > 0 && rig?.HyperspaceJump() != true) audio.PlayPerfectRoll();
                    if (lastTransit < .77f && transit >= .77f) audio.PlayRoll();
                    if (lastReveal < .35f && reveal >= .35f) rig?.TuneStep(1);
                    if (lastReveal < .52f && reveal >= .52f && rig?.TuneStep(7) != true) audio.PlayLockConfirmed();
                    if (lastCharge > 0 && charge == 0 && lastTransit == 0) rig?.RepairClick();
                }
                lastCharge = charge; lastTransit = transit; lastReveal = reveal;
            }

            static void Quad(List<int> f,int a)
            {
                f.Add(a); f.Add(a+1); f.Add(a+2); f.Add(a); f.Add(a+2); f.Add(a+3);
            }
            Mesh Geometry(string name,List<Vector3> v,List<int> triangles,List<Vector2> uv = null)
            {
                var m = Own(new Mesh {name=name});
                m.SetVertices(v);
                if (uv != null) m.SetUVs(0,uv);
                m.SetTriangles(triangles,0);
                m.RecalculateBounds();
                m.UploadMeshData(true);
                return m;
            }
            Mesh Hoop(float r1,float r2,int steps,float fill)
            {
                var v = new List<Vector3>();
                var f = new List<int>();
                for (int i=0;i<steps;i++)
                {
                    float angle = i*2*Mathf.PI/steps, b = (i+fill)*2*Mathf.PI/steps;
                    var from = new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    var to = new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                    int j = v.Count;
                    v.Add(from*r1); v.Add(from*r2); v.Add(to*r2); v.Add(to*r1); Quad(f,j);
                }
                return Geometry("Concentric inlay",v,f);
            }
            public void Dispose()
            {
                Mask(false);
                if (scene) Object.Destroy(scene.gameObject);
                if (seatPanel) Object.Destroy(seatPanel.gameObject);
                if (veilSpace) Object.Destroy(veilSpace.gameObject);
                foreach (var item in resources) if (item) Object.Destroy(item);
                resources.Clear();
            }
        }
    }
}
