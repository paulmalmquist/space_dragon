using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Family
{
    /// <summary>Same civilian body, face, bones and acting cues in every room or vehicle.</summary>
    public sealed class FamilyCivilian : IDisposable
    {
        public FamilyFigure Figure { get; }
        public FamilyWardrobe Costume { get; }
        public Transform Root { get; }
        public SkinnedMeshRenderer Face { get; }
        public SkinnedMeshRenderer Clothing { get; }
        public Material Eyes { get; }
        public float Height => Figure.Height;
        public Transform Bone(string suffix) => joints[suffix];

        static WeakReference<FamilyClips> travel;
        readonly Dictionary<string, Transform> joints = new Dictionary<string, Transform>();
        readonly Dictionary<string, int> shapes = new Dictionary<string, int>();
        readonly Transform[] bones;
        readonly List<Object> owned = new List<Object>();
        readonly float leg;
        FamilyClips clips;
        Quaternion[] pose;
        int[] mapping;
        bool disposed;

        public FamilyCivilian(FamilyMember member, Transform parent, bool includeSuit = false,
            Action<Object> owner = null, Material skin = null)
        {
            Figure = FamilyFigure.For(member.Id);
            Root = new GameObject("Family." + member.Name).transform;
            Root.SetParent(parent, false);
            Action<Object> keep = owner ?? owned.Add;
            try
            {
                int count = Figure.Joints.Count;
                bones = new Transform[count];
                var bind = new Matrix4x4[count];
                var rest = new Matrix4x4[count];
                for (int i = 0; i < count; i++)
                {
                    var info = Figure.Joints[i];
                    var bone = bones[i] = new GameObject(info.Name).transform;
                    bone.SetParent(info.Parent < 0 ? Root : bones[info.Parent], false);
                    bone.localPosition = info.Position;
                    bone.localRotation = info.Rotation;
                    var local = Matrix4x4.TRS(info.Position, info.Rotation, Vector3.one);
                    rest[i] = info.Parent < 0 ? local : rest[info.Parent] * local;
                    bind[i] = rest[i].inverse;
                    joints.Add(info.Name.Substring("Bip01 ".Length), bone);
                }
                leg = Bone("L Calf").localPosition.magnitude + Bone("L Foot").localPosition.magnitude;
                Costume = new FamilyWardrobe(Figure, bind, keep, includeSuit);
                var maps = Costume.model.Maps;
                var fabric = skin != null ? new Material(skin) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                keep(fabric);
                fabric.name = member.Id + ".clothes";
                fabric.SetTexture("_BaseMap", maps[0]);
                fabric.SetTextureScale("_BaseMap", Vector2.one);
                fabric.SetTextureOffset("_BaseMap", Vector2.zero);
                fabric.SetColor("_BaseColor", Color.white);
                fabric.SetTexture("_BumpMap", maps[1]);
                fabric.SetFloat("_BumpScale", .72f);
                fabric.SetTexture("_MetallicGlossMap", maps[2]);
                fabric.SetFloat("_Smoothness", .78f);
                fabric.SetFloat("_Metallic", 0);
                fabric.EnableKeyword("_NORMALMAP");
                fabric.EnableKeyword("_METALLICSPECGLOSSMAP");
                Clothing = Wear(Costume.body, new[] { fabric });

                var shader = Resources.Load<Shader>("CabinPortrait");
                var iris = Figure.IrisMap();
                keep(iris);
                Material Surface(string label, float kind, Texture2D image)
                {
                    var mat = new Material(shader) { name = member.Id + label };
                    keep(mat);
                    mat.SetFloat("_Story", 1);
                    mat.SetFloat("_Kind", kind);
                    mat.SetTexture("_BaseMap", image);
                    return mat;
                }
                Eyes = Surface(".eyes", 3, iris);
                var head = Surface(".head", 0, maps[0]);
                head.SetTexture("_SurfaceNormal", maps[1]);
                head.SetTexture("_SurfaceData", maps[2]);
                Figure.SetPortrait(head);
                Face = Wear(Costume.model.Head, new[] { head, Eyes });
                for (int i = 0; i < Face.sharedMesh.blendShapeCount; i++)
                    shapes.Add(Face.sharedMesh.GetBlendShapeName(i), i);
            }
            catch { Dispose(); throw; }
        }

        SkinnedMeshRenderer Wear(Mesh mesh, Material[] materials)
        {
            var skin = new GameObject(mesh.name + ".skin").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(Root, false);
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.sharedMaterials = materials;
            skin.quality = SkinQuality.Bone4;
            skin.updateWhenOffscreen = true;
            skin.shadowCastingMode = ShadowCastingMode.On;
            return skin;
        }

        public void Gaze(Vector2 eyes) => FamilyFigure.Gaze(Eyes, eyes);

        public void Shape(string key, float weight)
        {
            if (shapes.TryGetValue(key, out int index))
                Face.SetBlendShapeWeight(index, 100 * Mathf.Clamp01(weight));
        }

        // The town player needs only a few of the chapter recordings. They
        // come from the same SDA2 file and use the chapter's sampling code.
        public void Pose(string clip, float normalized, float weight, bool loop = true)
        {
            if (weight <= 0) return;
            if (clips == null)
            {
                if (travel == null || !travel.TryGetTarget(out clips))
                {
                    clips = new FamilyClips(FamilyFigure.ReadAsset("travel"));
                    travel = new WeakReference<FamilyClips>(clips);
                }
                pose = new Quaternion[clips.bones.Length];
                mapping = new int[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                    mapping[i] = Array.IndexOf(clips.bones, Figure.Joints[i].Name);
            }
            var take = clips[clip];
            clips.Sample(take, normalized * take.Seconds, loop, pose, out var hips);
            for (int i = 0; i < bones.Length; i++)
            {
                var target = mapping[i] < 0 ? Figure.Joints[i].Rotation : pose[mapping[i]];
                bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, target, weight);
            }
            bones[0].localPosition = Vector3.Lerp(bones[0].localPosition, hips * (leg / take.leg), weight);
        }

        // Add after the base pose so the breath can never accumulate.
        public void Idle(float seconds)
        {
            var rhythm = Figure.Member.Motion;
            float age = rhythm.BlinkAge(seconds);
            float l = FamilyMotion.Lid(age), r = FamilyMotion.Lid(age - .009f);
            Shape("blinkL", l); Shape("blinkR", r);
            float open = FamilyMotion.Openness(l, r);
            Gaze(new Vector2(.23f * Mathf.Sin(seconds * 1.6f + rhythm.Phase), .03f) * open);
            var chest = Bone("Spine2");
            chest.localRotation *= Quaternion.Euler(-.66f * rhythm.Breath(seconds), 0, 0);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (Root) Object.Destroy(Root.gameObject);
            foreach (var item in owned) if (item) Object.Destroy(item);
            owned.Clear();
        }
    }
}
