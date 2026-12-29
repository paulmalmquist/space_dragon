using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    /// <summary>Scene-local sky replacements with a same-player comparison switch.</summary>
    public sealed class OrbitDetail : IDisposable
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        public static bool Legacy { get; } = Array.IndexOf(Environment.GetCommandLineArgs(), "-orbitLegacy") >= 0;
#else
        public static bool Legacy { get; } = false; // the web player has no command line
#endif
        static readonly int LegacyId = Shader.PropertyToID("_SDOrbitLegacy");
        readonly float priorMode;
        readonly MeshFilter filter;
        readonly MeshRenderer renderer;
        readonly Mesh original, stars;
        readonly Material priorSky, priorStars, sky, glow;

        internal OrbitDetail(Transform field)
        {
            priorMode = Shader.GetGlobalFloat(LegacyId);
            Shader.SetGlobalFloat(LegacyId, Legacy ? 1 : 0);
            if (Legacy || !field) return;

            filter = field.GetComponent<MeshFilter>();
            renderer = field.GetComponent<MeshRenderer>();
            Shader points = Resources.Load<Shader>("OrbitStars");
            if (points && points.isSupported && renderer && filter)
            {
                original = filter.sharedMesh;
                priorStars = renderer.sharedMaterial;
                glow = new Material(points) { name = "Stellar magnitudes" };
                stars = BuildStars();
                stars.UploadMeshData(true);
                filter.sharedMesh = stars;
                renderer.sharedMaterial = glow;
            }

            priorSky = RenderSettings.skybox;
            Shader backdrop = Resources.Load<Shader>("OrbitSky");
            var surface = GameObject.Find("Near orbit planet.visual-only")?.GetComponent<MeshRenderer>()?.sharedMaterial;
            if (!backdrop || !backdrop.isSupported || !priorSky || !surface ||
                !surface.HasProperty("_CloudDetailMap") || !priorSky.HasProperty("_MainTex")) return;
            var noise = surface.GetTexture("_CloudDetailMap");
            if (!noise) return;
            sky = new Material(backdrop) { name = "Orbital dust lanes" };
            sky.SetTexture("_MainTex", priorSky.GetTexture("_MainTex"));
            sky.SetTexture("_Billows", noise);
            RenderSettings.skybox = sky;
        }

        // One draw. A uniform sphere and a denser, inclined belt share the same
        // magnitude distribution. No frame-dependent noise or per-star objects.
        public static Mesh BuildStars()
        {
            const int count = 12288;
            var positions = new Vector3[count * 4];
            var tint = new Color32[positions.Length];
            var offsets = new Vector2[positions.Length];
            var indices = new int[count * 6];
            var rng = new System.Random(983);
            float Sample() => (float)rng.NextDouble();
            var tilt = Quaternion.FromToRotation(Vector3.up, new Vector3(.4f, 1f, -.31f).normalized);
            for (int i = 0; i < count; i++)
            {
                float angle = Sample() * Mathf.PI * 2;
                bool belt = i >= 8704;
                float y = belt ? (Sample() + Sample() + Sample() - 1.5f) * .22f : Sample() * 2 - 1;
                float r = Mathf.Sqrt(1 - y * y);
                var dir = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
                if (belt) dir = tilt * dir;
                float temperature = Sample();
                Color star = temperature < .23f
                    ? Color.Lerp(new Color(1, .53f, .29f), Color.white, temperature / .23f)
                    : Color.Lerp(Color.white, new Color(.36f, .62f, 1), (temperature - .23f) / .77f);
                star.a = Mathf.Pow(Sample(), 4) * (belt ? .66f : 1);
                int v = i * 4;
                for (int j = 0; j < 4; j++)
                {
                    positions[v+j] = dir * 20000;
                    tint[v+j] = star;
                    offsets[v+j] = new Vector2(j == 0 || j == 3 ? -1 : 1, j < 2 ? -1 : 1);
                }
                int k = i * 6;
                indices[k] = indices[k+3] = v;
                indices[k+1] = v+1;
                indices[k+2] = indices[k+4] = v+2;
                indices[k+5] = v+3;
            }
            return new Mesh { name = "Orbital starfield", vertices = positions, colors32 = tint,
                uv = offsets, triangles = indices, bounds = new Bounds(Vector3.zero, Vector3.one * 41000) };
        }

        public void Dispose()
        {
            Shader.SetGlobalFloat(LegacyId, priorMode);
            if (sky && RenderSettings.skybox == sky) RenderSettings.skybox = priorSky;
            if (renderer && glow && renderer.sharedMaterial == glow) renderer.sharedMaterial = priorStars;
            if (filter && stars && filter.sharedMesh == stars) filter.sharedMesh = original;
            if (sky) Object.Destroy(sky);
            if (glow) Object.Destroy(glow);
            if (stars) Object.Destroy(stars);
        }
    }
}
