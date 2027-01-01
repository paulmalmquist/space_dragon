// Local Windows player only. The two SDC1 streams stay off Git and off the network.
// The Avatar maps the same hierarchy as the sampled pose. We apply the captured
// transforms directly so ankle placement survives IK and a controller switch.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class SidewalkChild : IDisposable
{
    public Transform Root { get; private set; }
    public Transform Head { get; private set; }
    public Animator Animator { get; private set; }
    public Transform Bone(string name) => byName[name];
    public Transform Bone(HumanBodyBones id) => byName[humanoid[id]];

    readonly bool luke;
    readonly Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
    readonly Dictionary<string, Texture2D> maps = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    readonly List<SkinnedMeshRenderer> expressions = new List<SkinnedMeshRenderer>();
    readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    readonly Vector3[][] tread = {new Vector3[54],new Vector3[54]};
    readonly float[][] bend = {new float[54],new float[54]};
    readonly int[] foot = new int[2], toe = new int[2];
    Transform[] bones;
    Matrix4x4[] bind;
    Vector3[] position, idlePos;
    Quaternion[] rotation, idleRot;
    bool[] glance, hair, eye;
    Transform chest, hem, leftEye, rightEye;
    readonly List<Vector3> details = new List<Vector3>();
    int lastLook = -1, focusIndex = -1;
    const int FrameCount = 186;

    static readonly Dictionary<HumanBodyBones, string> humanoid = new Dictionary<HumanBodyBones, string>
    {
        {HumanBodyBones.Hips,"hip"}, {HumanBodyBones.Spine,"spine1"},
        {HumanBodyBones.Chest,"spine3"}, {HumanBodyBones.UpperChest,"spine4"},
        {HumanBodyBones.Neck,"neck1"}, {HumanBodyBones.Head,"head"},
        {HumanBodyBones.LeftEye,"l_eye"}, {HumanBodyBones.RightEye,"r_eye"},
        {HumanBodyBones.LeftShoulder,"l_shoulder"}, {HumanBodyBones.RightShoulder,"r_shoulder"},
        {HumanBodyBones.LeftUpperArm,"l_upperarm"}, {HumanBodyBones.RightUpperArm,"r_upperarm"},
        {HumanBodyBones.LeftLowerArm,"l_forearm"}, {HumanBodyBones.RightLowerArm,"r_forearm"},
        {HumanBodyBones.LeftHand,"l_hand"}, {HumanBodyBones.RightHand,"r_hand"},
        {HumanBodyBones.LeftUpperLeg,"l_thigh"}, {HumanBodyBones.RightUpperLeg,"r_thigh"},
        {HumanBodyBones.LeftLowerLeg,"l_shin"}, {HumanBodyBones.RightLowerLeg,"r_shin"},
        {HumanBodyBones.LeftFoot,"l_foot"}, {HumanBodyBones.RightFoot,"r_foot"},
        {HumanBodyBones.LeftToes,"l_toes"}, {HumanBodyBones.RightToes,"r_toes"}
    };

    T Keep<T>(T obj) where T : UnityEngine.Object { owned.Add(obj); return obj; }
    static int Count(BinaryReader r, int max)
    {
        int n = r.ReadInt32();
        if (n < 1 || n > max) throw new InvalidDataException("Invalid SDC1 count");
        return n;
    }
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    static Vector3[] Vectors(BinaryReader r, int n)
    {
        var v = new Vector3[n];
        for (int i=0;i<n;i++) v[i] = V(r);
        return v;
    }

    public SidewalkChild(Transform parent, bool luke)
    {
        this.luke = luke;
        string label = luke ? "Luke" : "Lyla";
        Root = new GameObject(label).transform;
        try
        {
            string file = Path.Combine(Application.streamingAssetsPath,"TownDriveLocal",luke ? "luke.bin" : "lyla.bin");
            using (var r = new BinaryReader(File.OpenRead(file)))
            {
                if (new string(r.ReadChars(4)) != "SDC1") throw new InvalidDataException(label);
                Skeleton(r);
                AvatarSetup();
                Textures(r);
                var lods = new[] { ReadLod(r,.135f), ReadLod(r,.007f) };
                var group = Root.gameObject.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.localReferencePoint = new Vector3(0,.56f,0);
                group.size = 1.18f;
                for (int side=0;side<2;side++)
                {
                    string prefix = side==0 ? "l_" : "r_";
                    foot[side] = Array.IndexOf(bones, Bone(prefix+"foot"));
                    toe[side] = Array.IndexOf(bones, Bone(prefix+"toes"));
                    for (int i=0;i<54;i++)
                    {
                        tread[side][i] = V(r);
                        bend[side][i] = r.ReadSingle();
                    }
                }
                if (new string(r.ReadChars(4))!="DONE" || r.BaseStream.Position!=r.BaseStream.Length)
                    throw new InvalidDataException("Truncated or trailing child data");
            }
            Root.SetParent(parent,false);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    void Skeleton(BinaryReader r)
    {
        int n = Count(r,128);
        bones = new Transform[n];
        bind = new Matrix4x4[n];
        position = new Vector3[n*FrameCount];
        rotation = new Quaternion[n*FrameCount];
        idlePos = new Vector3[n];
        idleRot = new Quaternion[n];
        glance = new bool[n];
        hair = new bool[n];
        eye = new bool[n];
        for (int i=0;i<n;i++)
        {
            string name = r.ReadString();
            int p = r.ReadInt32();
            if (p < -1 || p>=i) throw new InvalidDataException("SDC1 joint order");
            var t = bones[i] = new GameObject(name).transform;
            t.SetParent(p<0 ? Root : bones[p],false);
            t.localPosition = V(r);
            bind[i] = t.worldToLocalMatrix;
            byName.Add(name,t);
            glance[i] = name=="neck1" || name=="neck2" || name=="head" || name=="l_eye" || name=="r_eye";
            hair[i] = name=="ponytail";
            eye[i] = name=="l_eye" || name=="r_eye";
        }
        Head = Bone("head");
        leftEye = Bone("l_eye");
        rightEye = Bone("r_eye");
        // Cache static points on the installed frontages once. The original
        // route, marker positions and person controllers stay independent.
        var street = GameObject.Find("Sidewalk.SixFrontages");
        if (street)
            foreach (var detail in street.GetComponentsInChildren<Transform>())
            {
                string label = detail.name;
                if (label.StartsWith("periwinkle_",StringComparison.Ordinal))
                    details.Add(detail.position+Vector3.up*.25f);
                else if (label=="tree" || label=="Parked glass")
                    details.Add(detail.position+Vector3.up*(label=="tree" ? 1.65f : .93f));
            }
        chest = Bone("spine3");
        hem = Bone("hem");
        for (int i=0;i<position.Length;i++)
        {
            position[i] = V(r);
            rotation[i] = new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        }
        // Start from the time-average of the two strides, but take each leg
        // from its mid-stance. The locomotion pass fits both feet to the curb.
        for (int j=0;j<n;j++)
        {
            string name = bones[j].name;
            bool leg = name.EndsWith("_thigh") || name.EndsWith("_shin") || name.EndsWith("_foot") || name.EndsWith("_toes");
            if (leg)
            {
                int i = (name[0]=='l' ? 1 : 17)*n+j;
                idlePos[j] = position[i];
                idleRot[j] = rotation[i];
                continue;
            }
            idleRot[j] = rotation[j];
            for (int k=0;k<62;k++)
            {
                idlePos[j] += position[k*n+j]/62;
                idleRot[j] = Quaternion.Lerp(idleRot[j],rotation[k*n+j],1f/(k+1));
            }
        }
    }

    void AvatarSetup()
    {
        // Resolve the A-pose shoulders into a T for Mecanim calibration. Restore
        // the exact rest transforms before binding the skinned renderers.
        foreach (string side in new[]{"l_","r_"})
        {
            Vector3 axis = side=="l_" ? Vector3.left : Vector3.right;
            var arm = Bone(side+"upperarm");
            var elbow = Bone(side+"forearm");
            arm.rotation = Quaternion.FromToRotation(elbow.position-arm.position,axis);
            elbow.rotation = Quaternion.FromToRotation(Bone(side+"hand").position-elbow.position,axis)*elbow.rotation;
        }
        var links = new List<HumanBone>();
        foreach (var item in humanoid)
            links.Add(new HumanBone { humanName = HumanTrait.BoneName[(int)item.Key],
                boneName = item.Value, limit = new HumanLimit {useDefaultValues=true} });
        var skeleton = new SkeletonBone[bones.Length+1];
        for (int i=0;i<skeleton.Length;i++)
        {
            var b = i==0 ? Root : bones[i-1];
            skeleton[i] = new SkeletonBone {name=b.name,position=b.localPosition,
                rotation=b.localRotation,scale=Vector3.one};
        }
        var desc = new HumanDescription {human=links.ToArray(),skeleton=skeleton,
            upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,
            armStretch=.01f,legStretch=.01f,feetSpacing=0,hasTranslationDoF=false};
        var avatar = Keep(AvatarBuilder.BuildHumanAvatar(Root.gameObject,desc));
        bool valid = avatar && avatar.isValid && avatar.isHuman;
        Debug.Log("SIDEWALK "+Root.name+" Humanoid="+valid+" bones="+bones.Length);
        Animator = Root.gameObject.AddComponent<Animator>();
        Animator.enabled = false;
        if (valid) Animator.avatar = avatar;
        foreach (var b in bones) b.localRotation = Quaternion.identity;
    }

    void Textures(BinaryReader r)
    {
        int count = Count(r,12);
        for (int i=0;i<count;i++)
        {
            string key = r.ReadString();
            int size = Count(r,2048);
            var data = r.ReadBytes(4*size*size);
            if (data.Length!=4*size*size) throw new EndOfStreamException(key);
            if (key=="Head" && size==1024) FeatherRoots(data);
            var texture = Keep(new Texture2D(size,size,TextureFormat.RGBA32,true,key=="Normal")
                {name=Root.name+"."+key,filterMode=FilterMode.Trilinear,anisoLevel=2});
            texture.SetPixelData(data,0);
            texture.Apply(true,true);
            maps.Add(key,texture);
        }
    }

    // Soften the edge where the projected roots meet skin. These windows
    // follow the fitted head atlas and stop above the eyebrow and eye islands.
    // Work once before mip generation, with a consistent comb direction and
    // small variations in the distance that individual strands reach.
    static void FeatherRoots(byte[] rgba)
    {
        var source = (byte[])rgba.Clone();
        for (int y=482;y<748;y++)
        for (int x=166;x<858;x++)
        {
            int dx = x-512;
            int side = Math.Abs(dx);
            if ((y<612 && side<160) || (y<566 && side<196)) continue;
            int i = 4*(y*1024+x);
            int right = dx<0 ? -1 : 1;
            // Short strokes point back at the temples, upward at the part.
            int u = side>170 ? 1 : 0;
            int v = side>170 && y>566 ? 1 : 2;
            int comb = x - (u==0 ? right*(y/4) : right*y);
            int grain = unchecked((comb*747796405+289133645) ^ (comb*9107));
            int reach = 2+((grain>>14)&3);
            int along = (v*1024+right*u)*4;
            int cross = (u*1024-right*v)*4;
            int edge = Math.Abs(source[i+along*5]-source[i-along*5])
                     + Math.Abs(source[i+cross*4]-source[i-cross*4]);
            if (edge<35) continue;
            float t = Mathf.Min(.74f,(edge-35)*.0068f);
            for (int k=i;k<i+3;k++)
            {
                int sum = 4*source[k] + 3*source[k+reach*along] + 2*source[k-4*along]
                        + source[k+7*along] + source[k-6*along]
                        + source[k+cross*3] + source[k-cross*3]
                        + source[k+cross*5] + source[k-cross*5];
                rgba[k]=(byte)Mathf.Lerp(source[k],sum/15f,t);
            }
        }
    }

    // The loose locks are paired vertices along one curve. Pin the tied
    // lengths to their original animation, softening only roots and temples.
    void Groom(Vector3[] points, Vector2[] uv)
    {
        int stride = luke ? 10 : 16;
        if (points.Length%stride!=0) return;
        for (int i=0;i<points.Length;i+=stride)
        {
            if (uv[i].y>.05f) continue;
            Vector3 root = (points[i]+points[i+1])*.5f;
            if (root.z<.008f) continue;
            float part = Mathf.InverseLerp(.041f,.073f,root.z)
                       * Mathf.InverseLerp(1.066f,1.038f,root.y);
            float temple = Mathf.InverseLerp(.052f,.066f,Mathf.Abs(root.x))
                         * Mathf.InverseLerp(1.027f,.993f,root.y);
            if (part+temple<.01f) continue;
            float phase = (i/stride*73%101)/101f;
            // Distinguish hair swept into the elastic from the vertical locks
            // in front of the ears. The lowest sweep used to cross the ear.
            bool swept = !luke && temple>.12f &&
                .5f*(points[i+4].z+points[i+5].z)<root.z-.012f;
            for (int j=0;j<stride;j+=2)
            {
                int a = i+j;
                float t = j/(stride-2f);
                Vector3 center = .5f*(points[a]+points[a+1]);
                Vector3 half = points[a+1]-center;
                if (!luke)
                {
                    float edge = part*Mathf.Max(0,1-t*3.2f);
                    center += new Vector3(.0013f*Mathf.Sign(root.x),
                        -.002f-.0032f*phase,.0008f)*edge;
                    half *= 1-.65f*edge;
                    if (swept)
                    {
                        // Carry the low strands over the pinna, then ease them
                        // back into the main mass before the tie. Thin only
                        // the roots that would otherwise leave a flat shelf.
                        float reach = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.60f,t));
                        float edgeHeight = 1.0085f+.004f*phase-.013f*t;
                        center.y += reach*Mathf.Max(0,edgeHeight-center.y);
                        center.x -= Mathf.Sign(root.x)*reach*.0026f;
                        center.z -= reach*(.001f+.004f*phase);
                        half *= 1-reach*(.61f-.19f*phase);
                    }
                }
                else
                {
                    // Ease the abrupt vertical edge above each ear.
                    center.y += .0025f*temple*t;
                    half *= 1-.32f*temple*t;
                    // Very thin tapered ends break into isolated dark pixels
                    // at the close camera. Keep a short, rounded tuft instead.
                    float tip = part*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.37f,1,t));
                    center.y += tip*(.0009f+.0022f*phase);
                    if (tip>0 && half.sqrMagnitude>1e-12f)
                    {
                        float width = half.magnitude;
                        half *= Mathf.Lerp(1,Mathf.Max(1,.00036f/width),tip);
                    }
                }
                points[a]=center-half;
                points[a+1]=center+half;
            }
        }
    }

    Material Surface(string key)
    {
        if (materials.TryGetValue(key,out var found)) return found;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!lit || !lit.isSupported) throw new InvalidOperationException("SIDEWALK requires URP Lit");
        var mat = Keep(new Material(lit){name=Root.name+"."+key});
        mat.SetTexture("_BaseMap",maps[key]);
        mat.SetFloat("_Smoothness",key=="Eye" ? .74f : key=="Head" ? .26f : key=="Hair" ? .14f : .19f);
        if (key=="Head" || key=="Eye" || key=="Arms")
        {
            mat.SetTexture("_EmissionMap",maps[key]);
            mat.SetColor("_EmissionColor",key=="Eye" ? new Color(.11f,.11f,.11f)
                : new Color(.115f,.106f,.097f));
            mat.EnableKeyword("_EMISSION");
        }
        if (key=="Hair")
        {
            mat.SetFloat("_SpecularHighlights",0);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        }
        if (key=="Head")
        {
            mat.SetTexture("_BumpMap",maps["Normal"]);
            mat.SetFloat("_BumpScale",.32f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (key=="Lash" || key=="Hair" || key=="Cloth") mat.SetFloat("_Cull",0);
        if (key=="Lash")
        {
            mat.SetFloat("_AlphaClip",1);
            mat.SetFloat("_Cutoff",.50f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType","TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
        }
        materials.Add(key,mat);
        return mat;
    }


    LOD ReadLod(BinaryReader r, float threshold)
    {
        int count = Count(r,12);
        var renderers = new Renderer[count];
        int triangles = 0;
        for (int m=0;m<count;m++)
        {
            string key = r.ReadString();
            int n = Count(r,65534);
            var mesh = Keep(new Mesh { name = Root.name+"."+key });
            var vertices = Vectors(r,n);
            var normals = Vectors(r,n);
            var uv = new Vector2[n];
            for (int i=0;i<n;i++) uv[i] = new Vector2(r.ReadSingle(),r.ReadSingle());
            if (key=="Eye")
            {
                // Offset the iris islands outwards by just over one percent
                // of the atlas. Preserve socket geometry and eye-led glances.
                for (int j=0;j<n;j++)
                    uv[j].x += uv[j].x<.5f ? .0155f : -.013f;
            }
            if (key=="Hair" && threshold>.1f) Groom(vertices,uv);
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.bindposes = bind;
            var ids = r.ReadBytes(n*4);
            var weights = new BoneWeight[n];
            for (int i=0;i<n;i++)
            {
                int j = 4*i;
                weights[i] = new BoneWeight {boneIndex0=ids[j],boneIndex1=ids[j+1],
                    boneIndex2=ids[j+2],boneIndex3=ids[j+3], weight0=r.ReadSingle(),
                    weight1=r.ReadSingle(), weight2=r.ReadSingle(),weight3=r.ReadSingle()};
            }
            mesh.boneWeights = weights;
            var index = new int[Count(r,600000)];
            Buffer.BlockCopy(r.ReadBytes(index.Length*4),0,index,0,index.Length*4);
            triangles += index.Length/3;
            mesh.triangles = index;
            if (key=="Head") mesh.RecalculateTangents();
            bool shapes = r.ReadBoolean();
            if (shapes)
            {
                mesh.AddBlendShapeFrame("Blink",100,Vectors(r,n),null,null);
                mesh.AddBlendShapeFrame("Smile",100,Vectors(r,n),null,null);
            }
            mesh.UploadMeshData(false);
            var go = new GameObject(key);
            go.transform.SetParent(Root,false);
            var renderer = go.AddComponent<SkinnedMeshRenderer>();
            renderer.quality = SkinQuality.Bone4;
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.rootBone = Root;
            renderer.localBounds = new Bounds(new Vector3(0,.57f,0),new Vector3(1.2f,1.55f,1.45f));
            renderer.sharedMaterial = Surface(key);
            if (key=="Lash" || key=="Eye") renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (shapes) expressions.Add(renderer);
            renderers[m] = renderer;
        }
        Debug.Log("SIDEWALK "+Root.name+" LOD "+threshold+" triangles="+triangles);
        return new LOD(threshold,renderers);
    }

    static float Pulse(float frame, float onset, float peak, float relax, float release)
    {
        float t = Mathf.Clamp01(Mathf.Min((frame-onset)/(peak-onset),(release-frame)/(release-relax)));
        return t*t*(3f-2f*t);
    }

    // Brief attention to a detail ahead. Fix one world point for a whole
    // glance, including the eye lead and the slower head release. When
    // passing a subject or running, fade out before it pulls the head back.
    void Notice(float time, float running)
    {
        if (details.Count==0) return;
        float period = luke ? 4.83f : 5.57f;
        int cycle = Mathf.FloorToInt(time/period);
        float elapsed = time-cycle*period-(luke ? 2.1f : 3.32f);
        if (elapsed<0 || elapsed>1.45f)
        {
            if (elapsed<0) lastLook=-1;
            return;
        }
        if (lastLook!=cycle)
        {
            lastLook = cycle;
            int previous = focusIndex;
            focusIndex = -1;
            float best = float.MaxValue;
            for (int i=0;i<details.Count;i++)
            {
                var local = Root.InverseTransformPoint(details[i]);
                if (local.z<1.15f || local.z>9 || Mathf.Abs(local.x)>local.z*1.36f) continue;
                float score = local.sqrMagnitude + (i==previous ? 10 : 0);
                if (score<best) { focusIndex=i; best=score; }
            }
        }
        if (focusIndex<0) return;
        var delta = Head.InverseTransformDirection(details[focusIndex]-Head.position);
        float strength = Mathf.InverseLerp(.28f,1.7f,delta.z)*(1-.66f*running);
        float yaw = Mathf.Clamp(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,-18,18);
        float pitch = Mathf.Clamp(-Mathf.Atan2(delta.y,delta.z)*Mathf.Rad2Deg,-8,9);
        float eyes = strength*Pulse(elapsed,0,.11f,.86f,1.18f);
        float head = strength*Pulse(elapsed,.13f,.55f,.95f,1.45f);
        float aim = .49f*eyes-.19f*head;
        var shift = Quaternion.Euler(pitch*aim,yaw*aim,0);
        leftEye.localRotation = shift*leftEye.localRotation;
        rightEye.localRotation = shift*rightEye.localRotation;
        Head.localRotation *= Quaternion.Euler(pitch*head*.47f,yaw*head*.46f,0);
    }

    // walkFrame 0..62 is the distance-driven two-stride clip. The head and
    // expression have their own clock so they continue when the child stops.
    public void Pose(float walkFrame, float time, float idleBlend, float runWeight)
    {
        float gait = Mathf.Repeat(walkFrame,62);
        float habit = Mathf.Max(0,time-3);
        float drift = 5.2f*Mathf.Sin(habit*(luke ? 1.13f : .86f))+3.3f*Mathf.Sin(habit*.51f);
        float look = Mathf.Repeat(time*(luke ? 34.6f : 31.8f)+(luke ? 0 : 83)+drift,FrameCount);
        float phase = time*(luke ? 2.20f : 1.95f) + (luke ? 0 : 2.2f);
        float breath = Mathf.Sin(phase) + .17f*Mathf.Sin(2*phase);
        int n = bones.Length;
        for (int j=0;j<n;j++)
        {
            float clock = glance[j] ? look : gait;
            int a = (int)clock;
            float t = clock-a;
            int b = (a+1)%(glance[j] ? FrameCount : 62);
            Vector3 p = Vector3.LerpUnclamped(position[a*n+j],position[b*n+j],t);
            Quaternion q = Quaternion.LerpUnclamped(rotation[a*n+j],rotation[b*n+j],t);
            if (idleBlend>0 && !glance[j])
            {
                p = Vector3.Lerp(p,idlePos[j],idleBlend);
                q = Quaternion.Lerp(q,idleRot[j],idleBlend);
            }
            if (eye[j]) q = Quaternion.Lerp(Quaternion.identity,q,.80f);
            if (hair[j])
                q *= Quaternion.Euler(5*runWeight + 1.5f*breath,0,3.5f*Mathf.Sin(phase*.84f));
            bones[j].SetLocalPositionAndRotation(p,q);
        }
        Notice(time,runWeight);
        chest.localRotation *= Quaternion.Euler(-breath*(.55f+.24f*runWeight),0,0);
        float follow = Mathf.Sin((gait-2.4f)*Mathf.PI/15.5f)*(1-idleBlend);
        hem.localRotation *= Quaternion.Euler(follow*(1.7f+1.4f*runWeight),0,1.4f*follow);
        float blink = Mathf.Max(Pulse(look,36,39,40,45),Pulse(look,103,106,107,113));
        float smile = Pulse(look,13,29,38,67)*(luke ? .72f : .56f)*(1-.42f*runWeight);
        foreach (var face in expressions)
        {
            face.SetBlendShapeWeight(0,16+84*blink);
            face.SetBlendShapeWeight(1,100*smile*(1-blink*.16f));
        }
    }

    // Same 54 tread vertices as the offline check. Compute the actual blended
    // world positions, including the toe roll, without a GPU mesh readback.
    public void FillTread(bool left, Vector3[] output)
    {
        int s = left ? 0 : 1;
        var a = bones[foot[s]].localToWorldMatrix * bind[foot[s]];
        var b = bones[toe[s]].localToWorldMatrix * bind[toe[s]];
        for (int i=0;i<54;i++)
        {
            var p = tread[s][i];
            output[i] = Vector3.LerpUnclamped(a.MultiplyPoint3x4(p),b.MultiplyPoint3x4(p),bend[s][i]);
        }
    }

    public Vector3 Tread(bool left, int i)
    {
        int s = left ? 0 : 1;
        var p = tread[s][i];
        return Vector3.LerpUnclamped(bones[foot[s]].TransformPoint(bind[foot[s]].MultiplyPoint3x4(p)),
            bones[toe[s]].TransformPoint(bind[toe[s]].MultiplyPoint3x4(p)),bend[s][i]);
    }

    public void Dispose()
    {
        if (Root) UnityEngine.Object.Destroy(Root.gameObject);
        foreach (var asset in owned) if (asset) UnityEngine.Object.Destroy(asset);
        owned.Clear();
    }
}
