using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>The member's closed workshop helmet, centred at the head joint's display point.</summary>
    public sealed class BoardingHelmet
    {
        public Transform Root { get; }
        readonly List<Object> owned = new List<Object>();

        public BoardingHelmet(string member, Transform parent, Material lit, byte[] data)
        {
            if (string.IsNullOrWhiteSpace(member)) throw new ArgumentException("Missing helmet member", nameof(member));
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (lit == null) throw new ArgumentNullException(nameof(lit));
            if (data == null || data.Length < 8 || data.Length > 8 * 1024 * 1024)
                throw new InvalidDataException("Invalid helmet file length");
            using var reader = new BinaryReader(new MemoryStream(data, false));
            if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "SDH1")
                throw new InvalidDataException("Expected SDH1 helmet");
            int parts = reader.ReadInt32();
            if (parts < 2 || parts > 16) throw new InvalidDataException("Invalid helmet part count");

            Root = new GameObject(member + ".helmet").transform;
            Root.SetParent(parent, false);
            try
            {
                int triangles = 0;
                bool shell = false, visor = false;
                for (int p = 0; p < parts; p++)
                {
                    string name = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadByte()));
                    if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException("Missing helmet part name");
                    shell |= name.EndsWith("shell", StringComparison.OrdinalIgnoreCase);
                    visor |= name.EndsWith("visor", StringComparison.OrdinalIgnoreCase);
                    var colour = ReadColour(reader, 1);
                    float metal = ReadChannel(reader, 1), rough = ReadChannel(reader, 1);
                    var emission = ReadColour(reader, 64);
                    // Earlier SDH1 exports have red paint. Match the real armour
                    // even on those players, keeping the sealed visor and gold collar.
                    if (string.Equals(member, "luke", StringComparison.OrdinalIgnoreCase) &&
                        name.EndsWith(".shell", StringComparison.OrdinalIgnoreCase))
                    {
                        // Paint takes linear SDH1 channels. Suit tints are sRGB.
                        colour = BoardingSuitFigure.Looks[member].plate.linear;
                        emission = colour * .09f;
                    }
                    var mesh = ReadMesh(reader, name);
                    var part = new GameObject(name);
                    part.transform.SetParent(Root, false);
                    part.AddComponent<MeshFilter>().sharedMesh = mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterial = Paint(lit, name, colour, metal, rough, emission);
                    triangles += (int)mesh.GetIndexCount(0) / 3;
                }
                if (!shell || !visor || reader.BaseStream.Position != data.Length)
                    throw new InvalidDataException("Expected a complete shell and visor with no trailing data");
                Debug.Log($"Boarding helmet {member} SDH1, {parts} parts, {triangles} triangles");
            }
            catch { Release(); throw; }
        }

        static float ReadChannel(BinaryReader reader, float limit)
        {
            float value = reader.ReadSingle();
            if (!(value >= 0 && value <= limit)) throw new InvalidDataException("Invalid helmet material");
            return value;
        }

        static Color ReadColour(BinaryReader reader, float limit) =>
            new Color(ReadChannel(reader, limit), ReadChannel(reader, limit), ReadChannel(reader, limit));

        static Vector3 ReadVector(BinaryReader reader) =>
            new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        Mesh ReadMesh(BinaryReader reader, string name)
        {
            int vertices = reader.ReadInt32(), count = reader.ReadInt32();
            if (vertices < 3 || vertices > ushort.MaxValue || count < 3 || count > 196608 || count % 3 != 0 ||
                vertices * 24 + count * 2 > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new InvalidDataException("Invalid helmet mesh size for " + name);
            var points = new Vector3[vertices];
            var normals = new Vector3[vertices];
            var indices = new int[count];
            for (int i = 0; i < vertices; i++)
            {
                points[i] = ReadVector(reader);
                if (!(points[i].sqrMagnitude < 1)) throw new InvalidDataException("Invalid helmet position");
            }
            for (int i = 0; i < vertices; i++)
            {
                Vector3 normal = ReadVector(reader);
                if (!(normal.sqrMagnitude > .01f && normal.sqrMagnitude < 4))
                    throw new InvalidDataException("Invalid helmet normal");
                normals[i] = normal.normalized;
            }
            for (int i = 0; i < count; i++)
            {
                indices[i] = reader.ReadUInt16();
                if (indices[i] >= vertices) throw new InvalidDataException("Invalid helmet triangle");
            }
            var mesh = new Mesh { name = name };
            owned.Add(mesh);
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.triangles = indices;
            mesh.RecalculateBounds();
            return mesh;
        }

        Material Paint(Material lit, string name, Color colour, float metal, float rough, Color emission)
        {
            // The scene supplies a textured rock. Clear its maps and variants, including normal,
            // detail, transparency and mask keywords, before applying the workshop's solid finish.
            var paint = new Material(lit) { name = name, shaderKeywords = Array.Empty<string>() };
            owned.Add(paint);
            foreach (string property in paint.GetTexturePropertyNames()) paint.SetTexture(property, null);
            paint.SetTexture("_BaseMap", Texture2D.whiteTexture);
            paint.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            paint.SetFloat("_Surface", 0);
            paint.SetFloat("_AlphaClip", 0);
            paint.SetFloat("_SrcBlend", 1);
            paint.SetFloat("_DstBlend", 0);
            paint.SetFloat("_ZWrite", 1);
            paint.SetOverrideTag("RenderType", "Opaque");
            paint.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            paint.SetColor("_BaseColor", colour.gamma);
            paint.SetFloat("_Metallic", metal);
            paint.SetFloat("_Smoothness", 1 - rough);
            // A little of the base tint stays visible on the unlit side of the craft.
            emission += colour * .15f;
            emission.a = 1;
            paint.SetColor("_EmissionColor", emission);
            paint.EnableKeyword("_EMISSION");
            paint.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return paint;
        }

        static void Dispose(Object item)
        {
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        public void Release()
        {
            if (Root != null) Dispose(Root.gameObject);
            foreach (var asset in owned) if (asset != null) Dispose(asset);
            owned.Clear();
        }
    }
}
