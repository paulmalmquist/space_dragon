using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>One view-dependent mesh per rock. The encounter still owns every
    /// rock, collider, renderer, material and generated mesh.</summary>
    public sealed class AsteroidDetail : MonoBehaviour
    {
        public enum Tier { Far, Middle, Near }
        const int Variants = 8;
        Mesh[,] shapes;
        MeshFilter[] filters;
        Tier[] levels;
        Camera view;
        public int NearCount { get; private set; }
        public int MiddleCount { get; private set; }
        public int FarCount { get; private set; }
        public int Switches { get; private set; }

        public static void Install(List<GameObject> rocks, Camera camera, List<Mesh> owned)
        {
            var detail = camera.gameObject.AddComponent<AsteroidDetail>();
            detail.view = camera;
            detail.filters = new MeshFilter[rocks.Count];
            detail.levels = new Tier[rocks.Count];
            detail.shapes = new Mesh[Mathf.Min(rocks.Count, Variants), 3];
            for (int i = 0; i < rocks.Count; i++)
            {
                detail.filters[i] = rocks[i].GetComponent<MeshFilter>();
                if (i >= Variants) continue;
                for (int level = 0; level < 3; level++)
                {
                    var mesh = Build(i, (Tier)level);
                    owned.Add(mesh);
                    mesh.UploadMeshData(true);
                    detail.shapes[i, level] = mesh;
                }
            }
            detail.Refresh(true);
        }

        // A rock crossing a boundary must move another 20% before switching back.
        // Choose from projected height so boost FOV, boarding and zoom agree.
        public static Tier Choose(float heightFraction, Tier previous)
        {
            if (heightFraction >= (previous == Tier.Near ? .072f : .090f)) return Tier.Near;
            if (heightFraction >= (previous == Tier.Far ? .028f : .022f)) return Tier.Middle;
            return Tier.Far;
        }

        void LateUpdate() => Refresh(false);

        internal void Refresh(bool initial = false)
        {
            float projection = .5f / Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad);
            Vector3 eye = view.transform.position;
            NearCount = MiddleCount = FarCount = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                var filter = filters[i];
                Transform t = filter.transform;
                Vector3 scale = t.localScale;
                float diameter = Mathf.Max(scale.x, scale.y);
                float range = Mathf.Max(.01f, Vector3.Distance(eye, t.position));
                Tier next = Choose(diameter * projection / range, levels[i]);
                if (next == Tier.Near) NearCount++;
                else if (next == Tier.Middle) MiddleCount++;
                else FarCount++;
                if (!initial && next == levels[i]) continue;
                levels[i] = next;
                filter.sharedMesh = shapes[i % Variants, (int)next];
                if (!initial) Switches++;
            }
        }

        // Nested longitude and latitude grids keep the cuts in the same place at
        // each resolution. Spherical UVs match the existing regolith normal map.
        public static Mesh Build(int variant, Tier tier)
        {
            int rows = 8 << (int)tier, columns = 12 << (int)tier;
            int stride = columns + 1;
            var positions = new Vector3[(rows + 1) * stride];
            var uv = new Vector2[positions.Length];
            var triangles = new int[6 * columns * (rows - 1)];
            var planes = CleavagePlanes(variant);
            int index = 0;
            for (int y = 0; y <= rows; y++)
            {
                float v = (float)y / rows;
                float latitude = v * Mathf.PI;
                for (int x = 0; x <= columns; x++)
                {
                    float u = (float)x / columns;
                    float longitude = x == columns ? 0 : 2 * Mathf.PI * u;
                    Vector3 direction = y == 0 ? Vector3.up : y == rows ? Vector3.down :
                        new Vector3(Mathf.Sin(latitude) * Mathf.Cos(longitude), Mathf.Cos(latitude),
                            Mathf.Sin(latitude) * Mathf.Sin(longitude));
                    int top = y * stride + x, bottom = top + stride;
                    positions[top] = direction * Radius(direction, variant, planes);
                    uv[top] = new Vector2(u, v);
                    if (y == rows || x == columns) continue;
                    if (y != 0)
                    {
                        triangles[index++] = top;
                        triangles[index++] = top + 1;
                        triangles[index++] = bottom;
                    }
                    if (y != rows - 1)
                    {
                        triangles[index++] = top + 1;
                        triangles[index++] = bottom + 1;
                        triangles[index++] = bottom;
                    }
                }
            }
            var mesh = new Mesh { name = $"Fractured rock {variant} {tier}", vertices = positions, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            // Weld lighting across the longitude seam and both caps without
            // interpolating the texture across the map's wrap boundary.
            Vector3[] normals = mesh.normals;
            for (int y = 0; y <= rows; y++)
            {
                int left = y * stride, right = left + columns;
                if (y != 0 && y != rows)
                    normals[left] = normals[right] = (normals[left] + normals[right]).normalized;
                else
                {
                    Vector3 cap = Vector3.zero;
                    for (int i = left; i <= right; i++) cap += normals[i];
                    cap.Normalize();
                    for (int i = left; i <= right; i++) normals[i] = cap;
                }
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            return mesh;
        }

        // Each plane is a normal divided by its distance from the centre.
        // An isolated seed cannot perturb encounter positions or enemy rolls.
        static Vector3[] CleavagePlanes(int variant)
        {
            var random = new System.Random(8093 + variant);
            var planes = new Vector3[16];
            for (int i = 0; i < planes.Length; i++)
            {
                float angle = i * 2.39996f + variant * .79f;
                float y = 1 - (2f * i + 1) / planes.Length;
                float r = Mathf.Sqrt(1 - y * y);
                var n = new Vector3(r * Mathf.Cos(angle), y, r * Mathf.Sin(angle));
                planes[i] = n / (.338f + .145f * (float)random.NextDouble());
            }
            return planes;
        }

        static float Radius(Vector3 p, int variant, Vector3[] planes)
        {
            float inverse = 2;
            foreach (Vector3 normal in planes) inverse = Mathf.Max(inverse, Vector3.Dot(p, normal));
            // A pair of oblique erosion channels breaks the long faces into
            // shelves. The material supplies the finer pits and dust.
            float bed = p.y + .22f * p.x - .13f * p.z + .05f * Mathf.Sin(6 * p.z + variant);
            float groove = Mathf.Min(Mathf.Abs(bed + .31f), Mathf.Abs(bed - .24f));
            float cut = Mathf.Clamp01(1 - 8.5f * groove);
            float chip = Mathf.Sin(13 * p.x + 7 * p.y + variant) * Mathf.Cos(11 * p.z - 5 * p.x);
            return 1 / inverse - .045f * cut + .014f * chip;
        }
    }
}
