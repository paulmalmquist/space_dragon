using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>One feathered footprint per vehicle, independent of the body LOD.
    /// The model owns the child. The fleet shares the meshes and material.</summary>
    internal sealed class TownDriveTrafficContacts : IDisposable
    {
        private readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private Material material;
        private bool initialized;

        internal Renderer Attach(Transform model, string kind, bool mapped)
        {
            if (model == null || string.IsNullOrEmpty(kind)) return null;
            if (!initialized)
            {
                initialized = true;
                var shader = Resources.Load<Shader>("TownDriveLightPass");
                if (shader != null && shader.isSupported)
                    material = new Material(shader) { name = "Traffic contacts", enableInstancing = true };
            }
            if (material == null) return null;
            if (!meshes.TryGetValue(kind, out var mesh))
            {
                // Local metres. Both rubber LODs share tire centres. A small
                // penumbra extends beyond the body on each side and at the bumpers.
                mesh = kind switch
                {
                    "sedan" => Build(kind, .8695f, -1.40f, 1.40f, 1.19f, 2.54f),
                    "suv" => Build(kind, .9071f, -1.38f, 1.38f, 1.23f, 2.52f),
                    "van" => Build(kind, .9165f, -1.49f, 1.49f, 1.25f, 2.67f),
                    "minivan" => Build(kind, .855f, -1.47f, 1.53f, 1.25f, 2.60f),
                    _ => null
                };
                if (mesh == null) return null;
                meshes.Add(kind, mesh);
            }

            var child = new GameObject("Traffic.Contacts") { layer = model.gameObject.layer };
            child.transform.SetParent(model, false);
            // Clear the opaque lane markings as well as the asphalt.
            child.transform.localPosition = Vector3.up * (mapped ? .063f : .035f);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return renderer;
        }

        private static Mesh Build(string kind, float halfTrack, float rear, float front,
            float halfWidth, float halfLength)
        {
            var vertices = new Vector3[20];
            var uv = new Vector2[20];
            var colors = new Color32[20];
            var indices = new int[30];
            int vertex = 0, index = 0;

            // Zero red and green select the shader's soft contact profile.
            // The five quads overlap with ZWrite off, deepening the tire patches.
            void Patch(float x, float z, float w, float d, byte opacity)
            {
                int start = vertex;
                for (int corner = 0; corner < 4; corner++)
                {
                    int u = corner < 2 ? -1 : 1;
                    int v = corner == 0 || corner == 3 ? -1 : 1;
                    vertices[vertex] = new Vector3(x + u * w, 0, z + v * d);
                    uv[vertex] = new Vector2(u, v);
                    colors[vertex++] = new Color32(0, 0, 0, opacity);
                }
                indices[index++] = start;
                indices[index++] = start + 1;
                indices[index++] = start + 2;
                indices[index++] = start;
                indices[index++] = start + 2;
                indices[index++] = start + 3;
            }

            Patch(0, 0, halfWidth, halfLength, 112);
            for (int side = -1; side <= 1; side += 2)
            {
                Patch(side * halfTrack, rear, .24f, .39f, 158);
                Patch(side * halfTrack, front, .24f, .39f, 158);
            }
            var mesh = new Mesh
            {
                name = "Traffic contacts " + kind, vertices = vertices, uv = uv,
                colors32 = colors, triangles = indices
            };
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            foreach (var mesh in meshes.Values) Release(mesh);
            meshes.Clear();
            Release(material);
            material = null;
        }

        private static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }
    }
}
