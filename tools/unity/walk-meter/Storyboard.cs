using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// Writes down everything a picture of one moment needs: the chapter's own camera, its real places and
    /// people, their paint and the lights. storyboard.mjs draws it. It is a sketch of the shot, not Unity.
    /// </summary>
    internal sealed class Storyboard
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private readonly MemoryStream body = new MemoryStream(); private readonly BinaryWriter data;
        private readonly Dictionary<(Mesh, int), int> known = new Dictionary<(Mesh, int), int>();
        private readonly List<object> meshes = new List<object>(), stills = new List<object>();
        private readonly Chapter chapter;
        public int Count => stills.Count;

        public Storyboard(Chapter chapter) { this.chapter = chapter; data = new BinaryWriter(body); }

        private static T Field<T>(object of, string name) => (T)Find(of.GetType(), name).GetValue(of);
        private static FieldInfo Find(Type type, string name) { for (; type != null; type = type.BaseType) { var one = type.GetField(name, Hidden | BindingFlags.DeclaredOnly); if (one != null) return one; } throw new MissingFieldException(name); }
        private static float[] A(Vector3 v) => new[] { v.x, v.y, v.z };
        private static float[] A(Color c) => new[] { c.r, c.g, c.b };
        private static float[] A(Quaternion q) => new[] { q.x, q.y, q.z, q.w };

        private int Shape(string name, Vector3[] at, Vector3[] normals, Vector2[] uv, IEnumerable<int[]> parts)
        {
            long from = body.Position;
            for (int i = 0; i < at.Length; i++)
            {
                data.Write(at[i].x); data.Write(at[i].y); data.Write(at[i].z);
                var n = i < normals.Length ? normals[i] : Vector3.up; data.Write(n.x); data.Write(n.y); data.Write(n.z);
                var t = uv != null && i < uv.Length ? uv[i] : new Vector2(0, 0); data.Write(t.x); data.Write(t.y);
            }
            var faces = parts.Select(all => { long here = body.Position; foreach (int i in all) data.Write(i); return new { at = here, count = all.Length }; }).ToArray();
            meshes.Add(new { name, at = from, points = at.Length, parts = faces });
            return meshes.Count - 1;
        }

        /// <summary>Points and faces the story hands to the graphics card as raw numbers.</summary>
        private object Live(Mesh mesh)
        {
            if (mesh.RawPoints == 0 || mesh.RawFaces == null) return null;
            var raw = mesh.Raw; int wide = System.Runtime.InteropServices.Marshal.SizeOf(raw.GetType().GetElementType()) / 4, count = mesh.LiveFaces;
            var pin = System.Runtime.InteropServices.GCHandle.Alloc(raw, System.Runtime.InteropServices.GCHandleType.Pinned);
            var numbers = new float[mesh.RawPoints * wide];
            try { System.Runtime.InteropServices.Marshal.Copy(pin.AddrOfPinnedObject(), numbers, 0, numbers.Length); } finally { pin.Free(); }
            long at = body.Position; foreach (float n in numbers) data.Write(n);
            long faces = body.Position; for (int i = 0; i < count; i++) data.Write(mesh.RawFaces[i]);
            return new { mesh.name, at, wide, points = mesh.RawPoints, faces, count };
        }

        private static object Paint(Material one)
        {
            Color C(string slot, Color otherwise) => one.Colors.TryGetValue(slot, out var c) ? c : otherwise;
            float F(string slot, float otherwise) => one.Numbers.TryGetValue(slot, out var n) ? n : otherwise;
            string P(string slot) => one.Pictures.TryGetValue(slot, out var p) && p != null ? p.name ?? "live" : null;
            var scale = one.Scales.TryGetValue("_BaseMap", out var by) ? by : Vector2.one;
            return new { one.name, picture = P("_BaseMap"), color = A(C("_BaseColor", Color.white)), glowPicture = P("_EmissionMap"), glow = A(C("_EmissionColor", Color.black)), bumps = P("_BumpMap"), shine = P("_MetallicGlossMap"), smooth = F("_Smoothness", .3f), metal = F("_Metallic", 0), thin = F("_Cull", 2) == 0, scale = new[] { scale.x, scale.y } };
        }

        /// <summary>This frame, as a picture to draw.</summary>
        public void Still(string label = null)
        {
            var night = chapter.Stage; var lens = Field<Camera>(night, "lens"); var look = Field<object>(night, "look");
            var things = new List<object>(); var live = new List<object>();
            void Look(Transform at)
            {
                if (!at.gameObject.activeSelf) return;
                var skin = at.gameObject.GetComponent<SkinnedMeshRenderer>(); var plain = at.gameObject.GetComponent<MeshRenderer>(); var mesh = at.gameObject.GetComponent<MeshFilter>()?.sharedMesh;
                if (skin != null && skin.enabled)
                {
                    var shape = skin.sharedMesh; var from = shape.vertices; var normals = new Vector3[from.Length]; var to = new Vector3[from.Length];
                    var bones = skin.bones.Select((bone, i) => bone.localToWorldMatrix * shape.bindposes[i]).ToArray();
                    for (int i = 0; i < from.Length; i++)
                    {
                        var w = shape.boneWeights[i]; Vector3 p = Vector3.zero, n = Vector3.zero;
                        void Add(int bone, float much) { if (much <= 0) return; p += bones[bone].MultiplyPoint3x4(from[i]) * much; n += bones[bone].MultiplyVector(shape.normals[i]) * much; }
                        Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
                        to[i] = p; normals[i] = n.normalized;
                    }
                    int id = Shape(shape.name, to, normals, shape.uv, Enumerable.Range(0, skin.sharedMaterials.Length).Select(shape.Drawn));
                    things.Add(new { name = at.name, mesh = id, at = A(Vector3.zero), turn = A(Quaternion.identity), size = A(Vector3.one), at.gameObject.layer, painted = false, shadow = skin.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On, looks = skin.sharedMaterials.Select(Paint).ToArray() });
                }
                if (plain != null && plain.enabled && mesh != null)
                {
                    if (mesh.Raw != null) { var one = Live(mesh); if (one != null) live.Add(one); }
                    else if (mesh.vertexCount > 0)
                    {
                        if (!known.TryGetValue((mesh, mesh.Edition), out int id)) known[(mesh, mesh.Edition)] = id = Shape(mesh.name, mesh.vertices, mesh.normals, mesh.uv, Enumerable.Range(0, plain.sharedMaterials.Length).Select(mesh.Drawn));
                        Vector3 size = at.localScale; for (var up = at.parent; up != null; up = up.parent) size = Vector3.Scale(size, up.localScale);
                        things.Add(new { name = at.name, mesh = id, at = A(at.position), turn = A(at.rotation), size = A(size), at.gameObject.layer, painted = plain.lightProbeUsage == UnityEngine.Rendering.LightProbeUsage.CustomProvided, shadow = plain.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On, looks = plain.sharedMaterials.Where(m => m != null).Select(Paint).ToArray() });
                    }
                }
                foreach (var child in at.Children) Look(child);
            }
            var top = Field<Transform>(night, "stage"); while (top.parent != null) top = top.parent;
            Look(top); var stageTop = night.transform; while (stageTop.parent != null) stageTop = stageTop.parent; if (stageTop != top) Look(stageTop);
            foreach (var one in chapter.family) { var up = one.root; while (up.parent != null) up = up.parent; if (up != top && up != stageTop) { Look(up); top = up; } }
            var key = Field<Light>(look, "key"); var lamps = Field<Dictionary<string, Light>>(look, "lamps").Values.Where(one => one.enabled).ToArray();
            object Lamp(Light one) => new { one.name, at = A(one.transform.position), way = A(one.transform.forward), color = A(one.color), power = one.intensity, one.range, mask = one.cullingMask, spot = one.type == LightType.Spot ? one.spotAngle : 0, inner = one.innerSpotAngle };
            var grade = Field<UnityEngine.Rendering.Universal.ColorAdjustments>(look, "grade");
            stills.Add(new
            {
                label, clock = chapter.Clock, scene = chapter.Scene_, eye = A(lens.transform.position), turn = A(lens.transform.rotation), fov = lens.fieldOfView, far = lens.farClipPlane,
                bars = Mathf.SmoothStep(0, 1, Field<float>(night, "bars")) * .085f, cover = Field<float>(night, "cover"),
                exposure = grade.postExposure.value, contrast = grade.contrast.value, saturation = grade.saturation.value,
                key = new { way = A(key.transform.forward), color = A(key.color), power = key.enabled ? key.intensity : 0, shadow = key.shadowStrength, mask = key.cullingMask, reach = Reach(night), shade = Shade(key) },
                lamps = lamps.Select(Lamp).ToArray(), sky = A(RenderSettings.ambientSkyColor), side = A(RenderSettings.ambientEquatorColor), floor = A(RenderSettings.ambientGroundColor),
                mirror = Mirrored(night), fog = RenderSettings.fog, fogNear = RenderSettings.fogStartDistance, fogFar = RenderSettings.fogEndDistance, fogColor = A(RenderSettings.fogColor), things, live
            });
        }

        /// <summary>The soft shade in front of the moon, once in the file however many moments use it.</summary>
        private object Shade(Light key)
        {
            if (!(key.cookie is Texture2D picture) || picture.Pixels == null) return null;
            if (!shades.TryGetValue(picture, out long at)) { at = shades[picture] = body.Position; foreach (var one in picture.Pixels) data.Write(one.r); while (body.Position % 4 != 0) data.Write((byte)0); }
            var size = UnityEngine.Rendering.Universal.LightExtensions.GetUniversalAdditionalLightData(key).lightCookieSize;
            return new { at, wide = picture.width, high = picture.height, size = new[] { size.x, size.y }, middle = A(key.transform.position), right = A(key.transform.right), up = A(key.transform.up) };
        }
        private readonly Dictionary<Texture2D, long> shades = new Dictionary<Texture2D, long>();

        /// <summary>Where the game last pictured its surroundings for shiny things to mirror.</summary>
        private static object Mirrored(object night) { var one = Field<ReflectionProbe>(night, "mirror"); return one == null || !one.enabled || one.Taken == null ? null : new { at = A(one.Taken.Value), size = one.size.x, power = one.intensity }; }

        /// <summary>How far this shot asked its shadows to reach. The stand-in has no render pipeline to ask.</summary>
        private static float Reach(object night)
        {
            object shot = Field<Delegate>(night, "shot").DynamicInvoke(); var eye = (Vector3)shot.GetType().GetField("eye").GetValue(shot); var aim = (Vector3)shot.GetType().GetField("aim").GetValue(shot);
            return Mathf.Clamp((aim - eye).magnitude * 2.4f + 4, 8, 26);
        }

        public void Save(string file)
        {
            var head = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { meshes, stills });
            using var to = File.Create(file); var all = new BinaryWriter(to);
            all.Write(head.Length); all.Write(head); all.Write(new byte[(4 - head.Length % 4) % 4]); body.Position = 0; body.CopyTo(to);
        }
    }
}
