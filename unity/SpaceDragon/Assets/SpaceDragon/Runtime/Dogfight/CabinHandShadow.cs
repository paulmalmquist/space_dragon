using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Near-field occlusion on the four displays and the two relay lenses.
    /// A single transparent surface follows the shape of the glass. Its five
    /// rows of opacity come from the posed gloves, including in-between frames.
    /// </summary>
    internal sealed class CabinHandShadow : System.IDisposable
    {
        const int Width = 208, Row = 84;
        readonly int height = Row * CrewPost.Posts.Length;
        readonly Color32[] opacity;
        readonly GameObject surface;
        readonly Transform room;
        readonly Material material;
        readonly Texture2D map;
        readonly Mesh mesh;
        Matrix4x4 toRoom;

        // One coordinate system per display, in adult-sized metres. The
        // shield lenses have separate half-rows for finer contact detail.
        readonly struct Receiver
        {
            public readonly Vector3 Origin, X, Y, Z;
            public readonly int X0, X1, Y0;
            public readonly float Density;

            public Receiver(CrewPost post, int row, int side)
            {
                X = post.Across / post.Scale;
                Y = post.Normal / post.Scale;
                Z = post.Slope / post.Scale;
                Origin = post.Centre;
                X0 = 0;
                X1 = Width;
                Y0 = row * Row;
                Density = 396;
                if (post.Standing)
                {
                    // Match ShieldEmitter.BuildPads, including the offset of
                    // the two glass inserts from the centre of the housing.
                    Origin = post.Touch(new Vector2(.225f * side, .01f));
                    X0 = side < 0 ? 0 : Width / 2;
                    X1 = X0 + Width / 2;
                    Density = 720;
                }
            }

            public Vector3 Project(Vector3 local)
            {
                Vector3 v = local - Origin;
                return new Vector3(Vector3.Dot(v, X), Vector3.Dot(v, Y), Vector3.Dot(v, Z));
            }

            public Vector2 Pixel(float x, float z) =>
                new Vector2((X0 + X1) * .5f + x * Density, Y0 + Row * .5f + z * Density);
        }

        readonly Receiver[] receivers = new Receiver[CrewPost.Posts.Length * 2];

        public CabinHandShadow(Transform parent)
        {
            room = parent;
            opacity = new Color32[Width * height];
            map = new Texture2D(Width, height, TextureFormat.RGBA32, false, true)
            {
                name = "Cabin / hand contact", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = map.name };
            material.SetTexture("_BaseMap", map);
            material.SetColor("_BaseColor", Color.black);
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 0);
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            mesh = Glass();
            surface = new GameObject(map.name) { layer = parent.gameObject.layer };
            surface.transform.SetParent(parent, false);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.receiveShadows = false;
        }

        Mesh Glass()
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < CrewPost.Posts.Length; ++i)
            {
                var post = CrewPost.Posts[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    var receiver = new Receiver(post, i, side);
                    receivers[2*i + (side > 0 ? 1 : 0)] = receiver;
                    if (side > 0 && !post.Standing) continue;
                    void Point(float x, float z)
                    {
                        // Small depth bias to avoid coplanar flicker at a grazing view.
                        vertices.Add(receiver.Origin + post.Normal * .00032f +
                            (post.Across * x + post.Slope * z) * post.Scale);
                        Vector2 p = receiver.Pixel(x, z);
                        uv.Add(new Vector2(p.x / Width, p.y / height));
                    }

                    int start = vertices.Count;
                    if (post.Standing)
                    {
                        const int segments = 48;
                        Point(0, 0);
                        for (int j = 0; j < segments; j++)
                        {
                            float a = j * 2 * Mathf.PI / segments;
                            Point(.053f * Mathf.Cos(a), .053f * Mathf.Sin(a));
                            triangles.Add(start);
                            triangles.Add(start + 1 + (j + 1) % segments);
                            triangles.Add(start + 1 + j);
                        }
                    }
                    else
                    {
                        Point(-.251f, -.097f); Point(-.251f, .097f);
                        Point(.251f, .097f); Point(.251f, -.097f);
                        triangles.Add(start); triangles.Add(start+1); triangles.Add(start+2);
                        triangles.Add(start); triangles.Add(start+2); triangles.Add(start+3);
                    }
                }
            }
            var batch = new Mesh { name = map.name };
            batch.SetVertices(vertices);
            batch.SetUVs(0, uv);
            batch.SetTriangles(triangles, 0);
            batch.UploadMeshData(true);
            return batch;
        }

        public void Begin()
        {
            System.Array.Clear(opacity, 0, opacity.Length);
            toRoom = room.worldToLocalMatrix;
        }

        // Approximate distal phalanx lengths in the common display frame.
        // Use the exact measured pad vertex for the pressing index finger.
        static readonly float[] Tip = { .028f, 0, .024f, .021f, .018f };

        public void Hand(int row, bool left, CabinLimb limb)
        {
            ref readonly Receiver r = ref receivers[row * 2 + (left ? 0 : 1)];
            Vector3 wrist = r.Project(toRoom.MultiplyPoint3x4(limb.End.position));
            float size = CrewPost.Posts[row].Scale;
            Vector3 knuckle = r.Project(toRoom.MultiplyPoint3x4(limb.FingerJoint(2, 0).position));
            Dab(r, Vector3.Lerp(wrist, knuckle, .6f), .087f, .097f, .024f, .44f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 end = i == 1 ? limb.Contact :
                    limb.FingerJoint(i, 2).TransformPoint(Vector3.left * (Tip[i] * size));
                Vector3 tip = r.Project(toRoom.MultiplyPoint3x4(end));
                // The second phalanx travels below the straight line from the
                // knuckle to the tip when extending and above it when flexed.
                Vector3 joint = r.Project(toRoom.MultiplyPoint3x4(limb.FingerJoint(i, 1).position));
                Dab(r, joint, .021f, .052f, .009f, .38f);
                Dab(r, tip, .018f, .022f, i == 1 ? 0 : .004f, .78f);
            }
        }

        // Height widens the penumbra and lowers its density. A compact cubic
        // falls to zero with zero slope, avoiding a hard line around a hand.
        void Dab(in Receiver r, Vector3 p, float width, float depth, float pad, float strength)
        {
            float lift = Mathf.Max(0, p.y - pad);
            float weight = strength / (1 + lift * (37 + lift * 920));
            if (weight < .012f) return;
            Vector2 centre = r.Pixel(p.x, p.z);
            float rx = r.Density * (width + .61f * lift);
            float ry = r.Density * (depth + .59f * lift);
            int left = Mathf.Max(r.X0, Mathf.FloorToInt(centre.x - rx));
            int right = Mathf.Min(r.X1, Mathf.CeilToInt(centre.x + rx));
            int bottom = Mathf.Max(r.Y0, Mathf.FloorToInt(centre.y - ry));
            int top = Mathf.Min(r.Y0 + Row, Mathf.CeilToInt(centre.y + ry));
            if (left >= right || bottom >= top) return;
            float dx = 1 / rx, dy = 1 / ry;
            for (int y = bottom; y < top; ++y)
            {
                float v = (y + .5f - centre.y) * dy;
                float row = 1 - v * v;
                int index = y * Width + left;
                for (int x = left; x < right; ++x, ++index)
                {
                    float u = (x + .5f - centre.x) * dx;
                    float q = row - u * u;
                    if (q <= 0) continue;
                    byte previous = opacity[index].a;
                    opacity[index].a = (byte)(previous + (255 - previous) * weight * q * q * q + .5f);
                }
            }
        }

        public void Present()
        {
            map.SetPixelData(opacity, 0);
            map.Apply(false, false);
        }

        public void Dispose()
        {
            Object.Destroy(surface);
            Object.Destroy(mesh);
            Object.Destroy(material);
            Object.Destroy(map);
        }
    }
}
