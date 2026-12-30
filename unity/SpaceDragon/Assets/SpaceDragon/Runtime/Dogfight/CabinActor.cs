using System;
using System.Collections.Generic;
using SpaceDragon.Family;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // Fully dressed KINSHIP rig from tools/tripo/cabin-crew.py. The cabin
    // drives local pose and expression independently of the story playback.
    internal sealed class CabinActor : IDisposable
    {
        public Transform Root { get; }
        public FamilyFigure Figure { get; }
        public Transform HairTip { get; }
        public float Height => Figure.Height;
        public Transform Bone(string suffix) => bones[suffix];
        public Vector3 FingerPad(bool left) => Figure.FingerPad(left); // Finger12 local
        public Vector3 Heel(bool left) => Figure.Heel(left);      // Foot local

        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Dictionary<string, int> expressions = new Dictionary<string, int>();
        readonly List<Object> owned = new List<Object>();
        readonly SkinnedMeshRenderer face;
        readonly Material eyes;
        static Texture2D[] suitMaps;
        static Texture2D detail;
        readonly Vector4 station;
        static int users;
        bool registered, disposed;

        public CabinActor(Transform parent, string id)
        {
            Root = Child(parent, "Crew." + id);
            try
            {
                Figure = FamilyFigure.For(id);
                foreach (var post in CrewPost.Posts)
                {
                    if (post.Id != id) continue;
                    station = post.Standing ? new Vector4(1.91f,2.21f,.44f,1)
                        : new Vector4(post.Hip.x*.5f-.44f,2.14f,post.Hip.z-1.11f,1);
                    break;
                }
                if (suitMaps == null)
                {
                    var maps = new List<Texture2D>(6);
                    try
                    {
                        suitMaps = FamilyFigure.SuitMaps(item => maps.Add((Texture2D)item));
                        detail = CabinRoom.Grain();
                    }
                    catch
                    {
                        foreach (var map in maps) if (map) Object.Destroy(map);
                        suitMaps = null;
                        throw;
                    }
                }
                users++;
                registered = true;

                // Build bind matrices in model space to keep millimetre contacts
                // accurate even when the cabin sits far from the flight origin.
                int count = Figure.Joints.Count;
                var joints = new Transform[count];
                var bind = new Matrix4x4[count];
                var rest = new Matrix4x4[count];
                for (int i = 0; i < count; i++)
                {
                    var info = Figure.Joints[i];
                    string name = info.Name;
                    int above = info.Parent;
                    var position = info.Position;
                    var rotation = info.Rotation;
                    var joint = joints[i] = Child(above < 0 ? Root : joints[above], name);
                    joint.localPosition = position;
                    joint.localRotation = rotation;
                    var local = Matrix4x4.TRS(position, rotation, Vector3.one);
                    rest[i] = above < 0 ? local : rest[above] * local;
                    bind[i] = rest[i].inverse;
                    bones.Add(name.Substring("Bip01 ".Length), joint);
                }

                var model = Figure.Instantiate(bind, owned.Add, includeSuit: true, movingTips: Figure.HasLooseHair);
                var faceJoints = joints;
                if (Figure.HasLooseHair)
                {
                    HairTip = Child(Bone("Head"), "Hair tip");
                    Array.Resize(ref faceJoints, count + 1);
                    faceJoints[count] = HairTip;
                }
                var look = Figure.Member;
                // Raise the luminance of dark cloth under the cabin's indirect
                // light without assigning a second palette to this character.
                var complexion = Surface(id + ".head", model.Maps, 0, Color.white, 0);
                Figure.SetPortrait(complexion);
                eyes = Finish(id + ".eyes", Color.white, 3);
                var iris = Own(Figure.IrisMap());
                eyes.SetTexture("_BaseMap", iris);

                var weave = Surface(id + ".weave", suitMaps, 0, FamilyFigure.FabricColor(look, false), 1);
                weave.SetTextureScale("_BaseMap", new Vector2(3.2f, 3.2f));
                var armor = Surface(id + ".armor", suitMaps, 3, FamilyFigure.FabricColor(look, true), 2);
                var lights = Lit(id + ".seams", Color.black, look.Light * 1.21f);
                face = Skin(model.Head, faceJoints, new[] { complexion, eyes });
                face.receiveShadows = false;
                for (int i = 0; i < model.Head.blendShapeCount; i++)
                    expressions.Add(model.Head.GetBlendShapeName(i), i);
                Skin(model.Suit, joints, new[] { weave, armor, lights });
            }
            catch { Dispose(); throw; }
        }

        public void Gaze(Vector2 direction) => FamilyFigure.Gaze(eyes, direction);

        public void Shape(string name, float weight)
        {
            if (expressions.TryGetValue(name, out int index))
                face.SetBlendShapeWeight(index, Mathf.Clamp01(weight) * 100);
        }

        static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name) { layer = 30 };
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        T Own<T>(T value) where T : Object { owned.Add(value); return value; }

        Material Lit(string name, Color tint, Color fill)
        {
            var material = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name });
            material.SetColor("_BaseColor", tint);
            material.SetColor("_EmissionColor", fill);
            material.EnableKeyword("_EMISSION");
            return material;
        }

        Material Finish(string name, Color tint, int kind)
        {
            var m = Own(new Material(Resources.Load<Shader>("CabinPortrait")) { name = name });
            m.SetVector("_Tint", tint.linear);
            m.SetVector("_Station", station);
            m.SetTexture("_Detail", detail);
            m.SetFloat("_Kind", kind);
            return m;
        }

        Material Surface(string name, Texture2D[] maps, int first, Color tint, int kind)
        {
            var m = Finish(name, tint, kind);
            m.SetTexture("_BaseMap", maps[first]);
            m.SetTexture("_SurfaceNormal", maps[first + 1]);
            m.SetTexture("_SurfaceData", maps[first + 2]);
            return m;
        }

        SkinnedMeshRenderer Skin(Mesh mesh, Transform[] joints, Material[] materials)
        {
            var skin = Child(Root, mesh.name).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = joints;
            skin.rootBone = Root;
            skin.localBounds = new Bounds(Vector3.up * (.48f * Height), Vector3.one * (1.8f * Height));
            skin.quality = SkinQuality.Bone4;
            skin.sharedMaterials = materials;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mesh.UploadMeshData(true);
            return skin;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (Root) Object.Destroy(Root.gameObject);
            foreach (var item in owned) if (item) Object.Destroy(item);
            if (registered && --users == 0)
            {
                foreach (var map in suitMaps) if (map) Object.Destroy(map);
                suitMaps = null;
                if (detail) Object.Destroy(detail);
                detail = null;
            }
        }
    }
}
