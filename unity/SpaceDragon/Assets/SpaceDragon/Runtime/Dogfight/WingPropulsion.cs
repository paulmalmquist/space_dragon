using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Reversible render-only Oscar spacecraft adapter. Two measured wing sockets
    /// carry physical nacelles, forward laser emitters and aft exhaust. No collider,
    /// Rigidbody, Animator, timer outside the presentation clock or state mutation.
    /// </summary>
    public sealed class WingPropulsion : IDisposable
    {
        public const string WingShader = "SpaceDragon/Dogfight/Spacecraft Wing";
        public const string ExhaustShader = "SpaceDragon/Dogfight/Wing Exhaust";
        readonly List<Object> resources = new List<Object>();
        readonly List<GameObject> roots = new List<GameObject>();
        readonly Dictionary<Renderer,Material[]> originals = new Dictionary<Renderer,Material[]>();
        readonly Transform[] exhaust = new Transform[2], cores = new Transform[2];
        readonly Renderer[] glow = new Renderer[2];
        readonly MaterialPropertyBlock glowBlock = new MaterialPropertyBlock();
        // SD-155: engine states and mecha surfaces. Built always, shown only when switched on.
        readonly Renderer[] plumes = new Renderer[2], coreRenderers = new Renderer[2], hazes = new Renderer[2];
        readonly Renderer[] retros = new Renderer[4], rings = new Renderer[6];
        readonly Transform[] flaps = new Transform[4];
        readonly List<Material> wingClones = new List<Material>();
        readonly Dictionary<Renderer,Material[]> bodyOriginals = new Dictionary<Renderer,Material[]>(), bodyMecha = new Dictionary<Renderer,Material[]>();
        readonly MaterialPropertyBlock tintBlock = new MaterialPropertyBlock();
        readonly PropulsionLook look = new PropulsionLook();
        float demand = .6f; bool reducedMotion, stateful, mecha;
        /// <summary>Boost, cruise and brake shown through the engines. Off is the earlier plume.</summary>
        public bool StatefulLook => stateful;
        /// <summary>Armor panel seams and glowing vents on the body and wings. Off is the earlier finish.</summary>
        public bool Mecha => mecha;
        public PropulsionLook Look => look;
        public int MechaBodyMaterialCount => bodyMecha.Count;
        public Transform LaserLeft { get; private set; }
        public Transform LaserRight { get; private set; }
        public Transform NozzleLeft { get; private set; }
        public Transform NozzleRight { get; private set; }
        public float Level { get; private set; }
        public bool Boosting { get; private set; }
        public bool Braking { get; private set; }
        public int Triangles { get; private set; }
        public int WingMaterialCount { get; private set; }

        public WingPropulsion(Transform model,Transform left,Transform right)
        {
            if(model==null || left==null || right==null || left==right || !left.IsChildOf(model) || !right.IsChildOf(model))
                throw new ArgumentException("Spacecraft engines require both measured wing attachments below the imported model.");
            Shader wingShader=Shader.Find(WingShader),exhaustShader=Shader.Find(ExhaustShader);
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(wingShader==null || exhaustShader==null || lit==null)
                throw new InvalidOperationException("Spacecraft presentation shaders must be retained in the player build.");
            try
            {
                ConvertWingMaterials(model,wingShader);
                var casing=Own(new Material(lit) {name="Spacecraft wing nacelle - brushed gunmetal"});
                casing.SetColor("_BaseColor",new Color(.24f,.29f,.34f)); casing.SetFloat("_Metallic",.86f);casing.SetFloat("_Smoothness",.64f);
                var plume=Own(new Material(exhaustShader) {name="Wing propulsion - blue plasma envelope"});
                plume.SetColor("_Tint",new Color(.055f,.50f,1.7f,.48f));
                var core=Own(new Material(exhaustShader) {name="Wing propulsion - hot white core"});
                core.SetColor("_Tint",new Color(.85f,1.8f,2.2f,.8f));
                var nozzle=Own(new Material(exhaustShader) {name="Wing propulsion - engine aperture"});
                nozzle.SetColor("_Tint",new Color(.12f,1.15f,1.7f,1));
                var body=Own(NacelleMesh()); var cone=Own(PlumeMesh()); var ring=Own(ApertureMesh());
                var disc=Own(ShockRingMesh()); var plate=Own(PlateMesh());
                var haze=Own(new Material(exhaustShader) {name="Wing propulsion - warm heat haze"});
                haze.SetColor("_Tint",new Color(1f,.55f,.35f,.05f));
                var retroMaterial=Own(new Material(exhaustShader) {name="Wing propulsion - retro jet"});
                retroMaterial.SetColor("_Tint",new Color(.4f,1.2f,2f,.6f));
                var ringMaterial=Own(new Material(exhaustShader) {name="Wing propulsion - shock ring"});
                ringMaterial.SetColor("_Tint",new Color(1.4f,1.9f,2.6f,.6f));
                for(int side=0;side<2;side++)
                {
                    var mount=new GameObject(side==0?"Port wing propulsion":"Starboard wing propulsion");roots.Add(mount);
                    mount.transform.SetParent(side==0?left:right,false);
                    mount.transform.localPosition=new Vector3(0,.18f,0);
                    Render(mount.transform,"Nacelle casing",body,casing,true);
                    Transform laser=Child(side==0?"socket_laser_l":"socket_laser_r",mount.transform,new Vector3(0,0,.66f));
                    Transform exit=Child(side==0?"socket_wing_exhaust_l":"socket_wing_exhaust_r",mount.transform,new Vector3(0,0,-.60f));
                    if(side==0){LaserLeft=laser;NozzleLeft=exit;}else{LaserRight=laser;NozzleRight=exit;}
                    glow[side]=Render(exit,"Engine aperture",ring,nozzle,false);
                    plumes[side]=Render(exit,"Exhaust envelope",cone,plume,false);exhaust[side]=plumes[side].transform;
                    coreRenderers[side]=Render(exit,"Exhaust core",cone,core,false);cores[side]=coreRenderers[side].transform;
                    hazes[side]=Render(exit,"Exhaust heat haze",cone,haze,false);
                    for(int k=0;k<3;k++)rings[side*3+k]=Render(exit,"Exhaust shock ring "+(k+1),disc,ringMaterial,false);
                    for(int k=0;k<2;k++)
                    {
                        // Retro jets near the nose, angled forward and outward; they fire only when braking.
                        var retro=Render(mount.transform,"Exhaust retro jet "+(k==0?"upper":"lower"),cone,retroMaterial,false);
                        var pose=PropulsionLook.BrakeJetPose(port:side==0,upper:k==0);
                        retro.transform.localPosition=pose.position;
                        retro.transform.localRotation=pose.rotation;
                        retros[side*2+k]=retro;
                        // Air brakes hinged at the rear of the nacelle, opening above and below.
                        var hinge=Child("Air brake hinge "+(k==0?"upper":"lower"),mount.transform,new Vector3(0,k==0?.21f:-.21f,-.30f));
                        var flap=Render(hinge,"Air brake plate",plate,casing,true);flap.transform.localPosition=new Vector3(0,0,.15f);
                        flaps[side*2+k]=hinge;
                    }
                }
                Triangles=2*(body.triangles.Length/3+ring.triangles.Length/3+3*cone.triangles.Length/3)
                    +6*disc.triangles.Length/3+4*cone.triangles.Length/3+4*plate.triangles.Length/3;
                Reset();
            }
            catch { Dispose(); throw; }
        }

        public static bool IsWingMaterial(string name) => name=="OscarGame_CUERPO_1031_512" || name=="OscarGame_CUERPO_1032_512";
        /// <summary>The body's own plates. Eyes, teeth, tongue and horns keep their materials.</summary>
        public static bool IsMechaBodyMaterial(string name) => name!=null && name.StartsWith("OscarGame_CUERPO",StringComparison.Ordinal) && !IsWingMaterial(name);

        /// <summary>Switch the engine states and the mecha surfaces. Both default off here; the encounter sets them from DogfightTuning.</summary>
        public void SetLook(bool engineStates,bool mechaSurfaces)
        {
            if(stateful==engineStates&&mecha==mechaSurfaces)return;
            stateful=engineStates;
            if(mecha!=mechaSurfaces)
            {
                mecha=mechaSurfaces;
                foreach(var pair in bodyMecha)if(pair.Key!=null)pair.Key.sharedMaterials=mecha?pair.Value:bodyOriginals[pair.Key];
                foreach(var clone in wingClones)if(clone!=null)clone.SetFloat("_Mecha",mecha?1:0);
            }
            Apply(0);
        }

        void ConvertWingMaterials(Transform model,Shader shader)
        {
            var clones=new Dictionary<Material,Material>();
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var source=renderer.sharedMaterials;Material[] replacements=null,body=null;
                for(int i=0;i<source.Length;i++)
                {
                    var material=source[i];
                    if(material!=null && IsMechaBodyMaterial(material.name))
                    {
                        if(body==null)body=(Material[])source.Clone();
                        if(!clones.TryGetValue(material,out var plated))
                        {
                            plated=Own(new Material(shader) {name=material.name+" - mecha armor instance"});
                            CopyTexture(material,"baseColorTexture","_BaseMap",plated);
                            CopyTexture(material,"normalTexture","_NormalMap",plated);
                            CopyTexture(material,"occlusionTexture","_MaskMap",plated);
                            CopyTexture(material,"emissiveTexture","_EmissionMap",plated);
                            // Keep the dragon's own color under the alloy, so he still reads as himself.
                            plated.SetFloat("_KeepHue",1);plated.SetFloat("_Mecha",1);plated.SetColor("_PlateColor",new Color(.30f,.31f,.34f));
                            plated.SetFloat("_Metallic",.62f);plated.SetFloat("_Smoothness",.46f);plated.SetFloat("_NormalStrength",.45f);
                            clones.Add(material,plated);
                        }
                        body[i]=plated;
                    }
                    if(material==null || !IsWingMaterial(material.name))continue;
                    if(replacements==null)replacements=(Material[])source.Clone();
                    if(!clones.TryGetValue(material,out var clone))
                    {
                        clone=Own(new Material(shader) {name=material.name+" - spacecraft metallic instance"});
                        CopyTexture(material,"baseColorTexture","_BaseMap",clone);
                        CopyTexture(material,"normalTexture","_NormalMap",clone);
                        // The measured Oscar maps pack roughness and occlusion
                        // into the same texture; both channels remain in use.
                        CopyTexture(material,"occlusionTexture","_MaskMap",clone);
                        CopyTexture(material,"emissiveTexture","_EmissionMap",clone);
                        // Actual chase screenshots exposed foil-like highlights
                        // from the organic normal relief. Broader alloy response
                        // keeps the wing readable while retaining its source maps.
                        clone.SetColor("_PlateColor",new Color(.32f,.36f,.40f));
                        clone.SetFloat("_Metallic",.72f); clone.SetFloat("_Smoothness",.45f);clone.SetFloat("_NormalStrength",.22f);
                        clones.Add(material,clone);WingMaterialCount++;wingClones.Add(clone);
                    }
                    replacements[i]=clone;
                }
                if(replacements!=null){originals.Add(renderer,source);renderer.sharedMaterials=replacements;}
                if(body!=null)
                {
                    // Body plating starts from whatever this renderer shows now, wing instances included.
                    var current=renderer.sharedMaterials;
                    for(int i=0;i<current.Length;i++)if(body[i]==source[i])body[i]=current[i];
                    bodyOriginals.Add(renderer,current);bodyMecha.Add(renderer,body);
                }
            }
        }
        static void CopyTexture(Material source,string original,string target,Material clone)
        {
            string property=source.HasProperty(original)?original:target;
            if(!source.HasProperty(property))return;
            clone.SetTexture(target,source.GetTexture(property));
            clone.SetTextureScale(target,source.GetTextureScale(property));clone.SetTextureOffset(target,source.GetTextureOffset(property));
        }
        public void SetDemand(float thrust01,bool boosting,bool braking,bool reduceMotion)
        {
            demand=float.IsNaN(thrust01)||float.IsInfinity(thrust01)?0:Mathf.Clamp01(thrust01);
            Boosting=boosting;Braking=braking;reducedMotion=reduceMotion;
        }
        public void Reset(){Level=.6f;demand=.6f;Boosting=Braking=false;look.Reset();Apply(0);}
        public void Shutdown(){Level=demand=0;Boosting=Braking=false;look.Reset();Apply(0);}
        public void Tick(float dt,float presentationSeconds)
        {
            if(dt<=0 || float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(stateful){look.Tick(dt,demand,Boosting,Braking);Level=look.Thrust*1.4f;Apply(presentationSeconds);return;}
            float target=demand*(Boosting?1.8f:Braking?.40f:1);
            Level=Mathf.Lerp(Level,target,1-Mathf.Exp(-dt*9));Apply(presentationSeconds);
        }
        void Apply(float time)
        {
            if(stateful){ApplyStates(time);return;}
            foreach(var extra in Extras())if(extra!=null)extra.enabled=false;
            foreach(var hinge in flaps)if(hinge!=null)hinge.localRotation=Quaternion.identity;
            for(int i=0;i<2;i++){if(plumes[i]!=null)plumes[i].SetPropertyBlock(null);if(coreRenderers[i]!=null)coreRenderers[i].SetPropertyBlock(null);}
            float pulse=reducedMotion?1:1+.035f*Mathf.Sin(time*23)+.02f*Mathf.Sin(time*37);
            float length=(.45f+Level*2.0f)*pulse;
            for(int i=0;i<2;i++)
            {
                bool enabled=Level>.025f;
                glow[i].enabled=enabled;
                exhaust[i].gameObject.SetActive(enabled);cores[i].gameObject.SetActive(enabled);
                exhaust[i].localScale=new Vector3(.90f+Level*.18f,.90f+Level*.18f,length);
                cores[i].localScale=new Vector3(.46f,.46f,length*.8f);
                glowBlock.SetColor("_Tint",new Color(.12f,1.15f,1.7f,1)*Mathf.Lerp(.22f,1.4f,Mathf.Clamp01(Level)));
                glow[i].SetPropertyBlock(glowBlock);
            }
        }
        IEnumerable<Renderer> Extras()
        {
            foreach(var r in hazes)yield return r;foreach(var r in retros)yield return r;foreach(var r in rings)yield return r;
        }
        void ApplyStates(float time)
        {
            float pulse=reducedMotion?1:1+.035f*Mathf.Sin(time*23)+.02f*Mathf.Sin(time*37);
            float burn=look.Afterburn,kick=reducedMotion?0:look.Ignition*(1-look.Retro);
            float opacity=look.MainOpacity;
            float length=(.35f+Level*2.1f)*pulse*(1+.3f*kick);
            float width=.85f+.25f*burn+.2f*kick;
            for(int i=0;i<2;i++)
            {
                bool enabled=Level>.025f;
                glow[i].enabled=enabled;
                exhaust[i].gameObject.SetActive(enabled);cores[i].gameObject.SetActive(enabled);
                exhaust[i].localScale=new Vector3(width,width,length);
                cores[i].localScale=new Vector3(.46f+.12f*burn,.46f+.12f*burn,length*.8f);
                // Cruise burns blue; boost whitens the core and lifts the envelope toward violet-white.
                var plumeTint=Color.Lerp(new Color(.055f,.50f,1.7f,.48f),new Color(.35f,.75f,2.2f,.6f),burn);
                plumeTint.a*=opacity;tintBlock.SetColor("_Tint",plumeTint);plumes[i].SetPropertyBlock(tintBlock);
                var coreTint=Color.Lerp(new Color(.85f,1.8f,2.2f,.8f),new Color(2.4f,2.4f,2.6f,.95f),burn)*(1+.6f*kick);
                coreTint.a*=opacity;tintBlock.SetColor("_Tint",coreTint);coreRenderers[i].SetPropertyBlock(tintBlock);
                var glowTint=new Color(.12f,1.15f,1.7f,1)*Mathf.Lerp(.22f,1.6f,Mathf.Clamp01(Level))*(1+kick);
                glowTint.a*=Mathf.Lerp(.3f,1,opacity);glowBlock.SetColor("_Tint",glowTint);
                glow[i].SetPropertyBlock(glowBlock);
                hazes[i].enabled=enabled&&look.Heat*opacity>.05f;
                if(hazes[i].enabled)
                {
                    hazes[i].transform.localScale=new Vector3(1.5f+.5f*look.Heat,1.5f+.5f*look.Heat,length*1.05f);
                    tintBlock.SetColor("_Tint",new Color(1f,.55f,.35f,.07f*look.Heat*opacity));hazes[i].SetPropertyBlock(tintBlock);
                }
                for(int k=0;k<3;k++)
                {
                    var ring=rings[i*3+k];ring.enabled=enabled&&burn>.05f;
                    // Shock rings sit along the plume and breathe slightly, like diamonds in a hot exhaust.
                    float breathe=reducedMotion?1:1+.08f*Mathf.Sin(time*31+k*1.7f);
                    ring.transform.localPosition=new Vector3(0,0,-length*(.22f+.22f*k));
                    ring.transform.localScale=Vector3.one*(1.1f-.22f*k)*breathe*width;
                    tintBlock.SetColor("_Tint",new Color(1.4f,1.9f,2.6f,.65f*burn*opacity*(1-.25f*k)));ring.SetPropertyBlock(tintBlock);
                }
                for(int k=0;k<2;k++)
                {
                    var retro=retros[i*2+k];retro.enabled=look.Retro>.03f;
                    if(retro.enabled)
                    {
                        float jetWidth=Mathf.Lerp(.13f,.32f,look.Retro);
                        retro.transform.localScale=new Vector3(jetWidth,jetWidth,(.2f+.9f*look.Retro)*pulse);
                        tintBlock.SetColor("_Tint",new Color(.4f,1.2f,2f,.7f*look.Retro));retro.SetPropertyBlock(tintBlock);
                    }
                    flaps[i*2+k].localRotation=Quaternion.Euler((k==0?-1:1)*55*look.Flaps,0,0);
                }
            }
            if(mecha)foreach(var clone in wingClones)if(clone!=null)clone.SetFloat("_SeamHeat",look.Heat);
            if(mecha)foreach(var pair in bodyMecha)foreach(var material in pair.Value)
                if(material!=null&&material.name.EndsWith("mecha armor instance",StringComparison.Ordinal))material.SetFloat("_SeamHeat",look.Heat);
        }
        T Own<T>(T value) where T:Object { resources.Add(value);return value; }
        static Transform Child(string name,Transform parent,Vector3 position)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;}
        static MeshRenderer Render(Transform parent,string name,Mesh mesh,Material material,bool shadows)
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;renderer.receiveShadows=shadows;return renderer;
        }
        static Mesh NacelleMesh()
        {
            // A recessed aft throat, rolled rim and tapered nose form a coherent
            // small engine, rather than attaching a primitive sphere to the wing.
            var radii=new[]{.105f,.13f,.19f,.24f,.23f,.12f,.085f};
            var zs=new[]{-.43f,-.58f,-.64f,-.48f,.22f,.50f,.65f};
            return Lathe("Wing nacelle with recessed nozzle",radii,zs,false);
        }
        static Mesh ShockRingMesh()=>Lathe("Wing exhaust shock ring",new[]{.10f,.075f,.0f},new[]{0f,0f,0f},true);
        static Mesh PlateMesh()
        {
            // A thin armored plate, 0.22 m wide and 0.28 m long, hinged at its rear edge.
            const float x=.11f,y=.006f,z=.14f;
            var v=new[]{new Vector3(-x,-y,-z),new Vector3(x,-y,-z),new Vector3(x,y,-z),new Vector3(-x,y,-z),new Vector3(-x,-y,z),new Vector3(x,-y,z),new Vector3(x,y,z),new Vector3(-x,y,z)};
            var t=new[]{0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5};
            var mesh=new Mesh{name="Air brake plate"};mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh PlumeMesh()=>Lathe("Wing exhaust tapered volume",new[]{.13f,.18f,.11f,.005f},new[]{0f,-.22f,-.65f,-1f},true);
        static Mesh ApertureMesh()=>Lathe("Wing nozzle luminous throat",new[]{.112f,.112f,.04f},new[]{.06f,0f,.035f},true);
        static Mesh Lathe(string name,float[] radii,float[] zs,bool emissive)
        {
            const int segments=20;var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            for(int ring=0;ring<radii.Length;ring++)for(int i=0;i<=segments;i++)
            {
                float angle=i*Mathf.PI*2/segments;vertices.Add(new Vector3(Mathf.Cos(angle)*radii[ring],Mathf.Sin(angle)*radii[ring],zs[ring]));
                uv.Add(new Vector2((float)i/segments,emissive?(float)ring/(radii.Length-1):0));
            }
            for(int ring=0;ring<radii.Length-1;ring++)for(int i=0;i<segments;i++)
            {
                int a=ring*(segments+1)+i,b=a+1,c=a+segments+1,d=c+1;
                indices.AddRange(new[]{a,b,c,b,d,c});
            }
            var mesh=new Mesh {name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        public void Dispose()
        {
            foreach(var pair in bodyOriginals)if(pair.Key!=null&&!originals.ContainsKey(pair.Key))pair.Key.sharedMaterials=pair.Value;
            foreach(var pair in originals)if(pair.Key!=null)pair.Key.sharedMaterials=pair.Value;
            originals.Clear();bodyOriginals.Clear();bodyMecha.Clear();wingClones.Clear();
            foreach(var root in roots)if(root!=null){root.SetActive(false);root.transform.SetParent(null,false);Release(root);}
            roots.Clear();foreach(var resource in resources)if(resource!=null)Release(resource);resources.Clear();
        }
        static void Release(Object value){if(Application.isPlaying)Object.Destroy(value);else Object.DestroyImmediate(value);}
    }
}
