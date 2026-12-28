using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Static scenery only. A missing optional scan leaves the caller free to
        // keep the existing shape. Neither detail level adds collision or logic.
        static readonly Dictionary<Scene, Dictionary<string, StreetModel>> streetModels = new();

        internal static GameObject PlaceStreetProp(Transform parent, string key, Vector3 localPosition,
            float yawDegrees, float scale = 1f)
        {
            if (!parent || string.IsNullOrEmpty(key) || scale <= 0) return null;
            Scene scene = parent.gameObject.scene;
            if (!streetModels.TryGetValue(scene, out var models))
            {
                if (streetModels.Count == 0) SceneManager.sceneUnloaded += ReleaseStreetModels;
                streetModels.Add(scene, models = new Dictionary<string, StreetModel>());
            }
            if (!models.TryGetValue(key, out var model))
            {
                var asset = Resources.Load<TextAsset>("StreetProps/" + key);
                if (asset)
                {
                    model = new StreetModel();
                    try { model.Load(asset.bytes, key); }
                    catch (Exception error)
                    {
                        model.Dispose();
                        model = null;
                        Debug.LogWarning($"Town Drive | Skipping {key} ({error.Message})");
                    }
                    finally { Resources.UnloadAsset(asset); }
                }
                models.Add(key, model);
            }
            return model?.Place(parent, localPosition, yawDegrees, scale);
        }

        static void ReleaseStreetModels(Scene scene)
        {
            if (!streetModels.TryGetValue(scene, out var models)) return;
            foreach (var model in models.Values) model?.Dispose();
            streetModels.Remove(scene);
            if (streetModels.Count == 0) SceneManager.sceneUnloaded -= ReleaseStreetModels;
        }

        // SDP1 is written by tools/tripo/streetscape.py. Every instance of a given
        // prop in the scene shares two meshes, one opaque material and one atlas.
        sealed class StreetModel : IDisposable
        {
            Mesh near, far;
            Material paint;
            Texture2D colour;

            public void Load(byte[] bytes, string key)
            {
                using var input = new BinaryReader(new MemoryStream(bytes, false));
                if (input.ReadUInt32() != 0x31504453) throw new InvalidDataException("Expected SDP1");
                near = ReadLevel(input, key + ".near");
                far = ReadLevel(input, key + ".far");
                int length = input.ReadInt32();
                if (length <= 0 || length > 4 * 1024 * 1024 || input.BaseStream.Position + length != bytes.Length)
                    throw new InvalidDataException("Invalid street colour map");
                colour = new Texture2D(2, 2, TextureFormat.RGB24, true, false) { name = key + ".colour" };
                if (!colour.LoadImage(input.ReadBytes(length), true)) throw new InvalidDataException("Invalid JPEG");
                colour.anisoLevel = 4;
                colour.filterMode = FilterMode.Trilinear;
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidDataException("URP Lit unavailable");
                paint = new Material(shader) { name = "TownDrive.Tripo." + key, enableInstancing = true };
                paint.SetTexture("_BaseMap", colour);
                paint.SetFloat("_Smoothness", .24f);
                paint.SetFloat("_Metallic", 0);
            }

            static Mesh ReadLevel(BinaryReader input, string name)
            {
                int count = input.ReadInt32(), length = input.ReadInt32();
                if (count < 3 || count > 65535 || length < 3 || length > 60000 || length % 3 != 0)
                    throw new InvalidDataException("Invalid street mesh count");
                var vertices = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                var indices = new int[length];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                    normals[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                    uv[i] = new Vector2(input.ReadSingle(), input.ReadSingle());
                }
                for (int i = 0; i < length; i++)
                {
                    indices[i] = input.ReadUInt16();
                    if (indices[i] >= count) throw new InvalidDataException("Invalid street mesh index");
                }
                var mesh = new Mesh { name = name, vertices = vertices, normals = normals, uv = uv, triangles = indices };
                mesh.UploadMeshData(true);
                return mesh;
            }

            public GameObject Place(Transform parent, Vector3 position, float yaw, float size)
            {
                var root = new GameObject(paint.name);
                root.transform.SetParent(parent, false);
                root.transform.localPosition = position;
                root.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                root.transform.localScale = Vector3.one * size;
                LOD Level(Mesh mesh, float cutoff, ShadowCastingMode shadows)
                {
                    var child = new GameObject(mesh.name);
                    child.transform.SetParent(root.transform, false);
                    child.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = paint;
                    renderer.shadowCastingMode = shadows;
                    return new LOD(cutoff, new Renderer[] { renderer });
                }
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(new[] { Level(near, .075f, ShadowCastingMode.On), Level(far, .014f, ShadowCastingMode.Off) });
                group.RecalculateBounds();
                return root;
            }

            public void Dispose()
            {
                if (near) Destroy(near);
                if (far) Destroy(far);
                if (paint) Destroy(paint);
                if (colour) Destroy(colour);
            }
        }
    }
}
