using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>Shared SDR1 loader for the Tripo switchboxes, Core and shield relay.</summary>
    internal sealed class CockpitRail : System.IDisposable
    {
        readonly Texture2D texture;
        readonly Material paint;
        readonly Mesh rail;
        readonly GameObject left, right;

        public CockpitRail(Transform parent, bool core = false, bool emitter = false, bool setter = false)
        {
            var file = Resources.Load<TextAsset>(setter ? "TripoHull/setter" : emitter ? "TripoHull/emitter" : core ? "TripoHull/core" : "TripoHull/rail");
            byte[] data;
            if (file != null)
            {
                data = file.bytes;
                Resources.UnloadAsset(file);
            }
            else if (setter)
            {
                // The prebuilt Windows player predates this Resources entry.
                using var packed = typeof(CockpitRail).Assembly.GetManifestResourceStream("Evenfall.Setter");
                if (packed == null) return;
                using var reader = new BinaryReader(packed);
                data = reader.ReadBytes((int)packed.Length);
            }
            else return;
            try
            {
                // Single-detail SDR1 from tools/tripo/cockpit-rail.cjs.
                using var input = new BinaryReader(new MemoryStream(data, false));
                if (input.ReadUInt32() != 0x31524453) throw new InvalidDataException("Unknown cockpit rail format");
                int size = input.ReadInt32(), count = input.ReadInt32(), indexCount = input.ReadInt32();
                if (size <= 0 || count <= 0 || count > 65535 || indexCount <= 0 || indexCount % 3 != 0 ||
                    16L + size + 16L * count + 2L * indexCount != data.Length)
                    throw new InvalidDataException("Invalid cockpit rail size");

                texture = new Texture2D(2, 2, TextureFormat.RGB24, true, false)
                    { name = "Tripo switchbox paint", filterMode = FilterMode.Trilinear, anisoLevel = 2 };
                if (!texture.LoadImage(input.ReadBytes(size), true)) throw new InvalidDataException(texture.name);
                var vertices = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                var indices = new int[indexCount];
                Vector3 Packed() => new Vector3(input.ReadInt16(), input.ReadInt16(), input.ReadInt16()) / 32767f;
                for (int i = 0; i < count; ++i)
                {
                    vertices[i] = Packed();
                    normals[i] = Packed().normalized;
                    uv[i] = new Vector2(input.ReadUInt16(), input.ReadUInt16()) / 65535f;
                }
                for (int i = 0; i < indexCount; ++i) indices[i] = input.ReadUInt16();
                rail = new Mesh { name = "Tripo switchbox", vertices = vertices, normals = normals, uv = uv, triangles = indices };
                rail.UploadMeshData(true);
                paint = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Tripo switchbox" };
                paint.SetTexture("_BaseMap", texture);
                paint.SetFloat("_Metallic", .32f);
                paint.SetFloat("_Smoothness", .4f);
                // A dim, texture-matched fill keeps the switches legible on the night side.
                paint.SetTexture("_EmissionMap", texture);
                paint.SetColor("_EmissionColor", Color.white * .26f);
                paint.EnableKeyword("_EMISSION");
                if (setter)
                {
                    rail.name = paint.name = "Tripo / scale setter";
                    var bounds = rail.bounds;
                    var fit = new Vector3(.49f,.49f,.29f);
                    left = Install(parent, new Vector3(-.82f,.03f,.107f) - Vector3.Scale(bounds.center,fit),
                        Quaternion.identity, fit);
                    return;
                }
                if (emitter)
                {
                    rail.name = paint.name = "Tripo / shield emitter";
                    var bounds = rail.bounds;
                    var scale = Vector3.Scale(new Vector3(.82f, .21f, .37f),
                        new Vector3(1/bounds.size.x, 1/bounds.size.y, 1/bounds.size.z));
                    left = Install(parent, -Vector3.Scale(bounds.center, scale), Quaternion.identity, scale);
                    return;
                }
                if (core)
                {
                    rail.name = paint.name = "Tripo / Evenfall Core";
                    var bounds = rail.bounds;
                    float factor = .59f / Mathf.Max(bounds.size.x, bounds.size.z);
                    left = Install(parent, Vector3.up * .06f - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * factor,
                        Quaternion.identity, Vector3.one * factor);
                    return;
                }
                left = Mount(parent, false);
                right = Mount(parent, true);
            }
            catch { Dispose(); throw; }
        }

        GameObject Mount(Transform parent, bool mirror)
        {
            // Aim the front face at the eye from the sill, then tip its top into view.
            // Project the desired 14 degree slope onto the plane normal to the viewing
            // ray so a wide lens doesn't shear the row of switches at the edges.
            const float z = .81f, scale = 210 * z / 900, slope = 14 * Mathf.Deg2Rad;
            Vector3 centre = new Vector3(157 - 800, 450 - 650, 900) * (z / 900);
            Vector3 along = new Vector3(Mathf.Cos(slope), -Mathf.Sin(slope), 0);
            Vector3 up = Vector3.Cross(centre, along);
            var rotation = Quaternion.LookRotation(centre, up) * Quaternion.AngleAxis(-58, Vector3.right);
            if (mirror)
            {
                centre.x = -centre.x;
                rotation = new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
            }
            return Install(parent, centre, rotation, new Vector3(mirror ? -scale : scale, scale, scale));
        }

        internal GameObject Install(Transform parent, Vector3 centre, Quaternion rotation, Vector3 scale)
        {
            if (!rail) return null;
            var box = new GameObject(rail.name);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = centre;
            box.transform.localRotation = rotation;
            box.transform.localScale = scale;
            box.AddComponent<MeshFilter>().sharedMesh = rail;
            var surface = box.AddComponent<MeshRenderer>();
            surface.sharedMaterial = paint;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return box;
        }

        public void Dispose()
        {
            Release(left); Release(right);
            Release(rail); Release(paint); Release(texture);
        }

        static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }
    }
}
