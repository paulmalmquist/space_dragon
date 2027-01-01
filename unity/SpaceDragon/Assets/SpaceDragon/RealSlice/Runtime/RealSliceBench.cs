using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.RealSlice
{
    /// <summary>
    /// Asset bench (SD-198). Moves the main camera along a fixed path and records frame intervals
    /// at a few resolutions, then writes one JSON file and three stills per pass and quits.
    /// Self-contained on purpose: the same file is copied into a scratch Unity project to measure
    /// the Asset Store town, so it may only depend on UnityEngine and URP.
    ///
    /// Runs only when the player is started with -assetBench, so adding it to a scene changes nothing.
    /// Optional: -benchOut &lt;folder&gt; -benchLabel &lt;name&gt; -benchSeconds &lt;n&gt; -benchPasses 1080,1080s,720
    /// Pass codes: 1080 = 1920x1080 at full scale, 1080s = 1920x1080 at 0.67 scale with STP,
    /// 720 = 1280x720 at full scale, 900 = 1600x900 at full scale.
    /// </summary>
    public sealed class RealSliceBench : MonoBehaviour
    {
        [Tooltip("Points the camera visits in order. Empty: orbit the scene's renderers at eye height.")]
        public Transform[] path = Array.Empty<Transform>();
        [Tooltip("Where the camera looks while it moves. Empty: the centre of the scene's renderers.")]
        public Transform lookAt;
        public float eyeHeight = 1.7f;
        [Tooltip("Optional pipeline this scene renders with; restored when the scene unloads.")]
        public RenderPipelineAsset pipeline;
        RenderPipelineAsset previousDefault, previousQuality;

        Camera cam;
        Vector3[] points;
        Vector3 focus;
        readonly List<double> samples = new List<double>(8192);

        public static bool Requested(string[] args) => Array.IndexOf(args, "-assetBench") >= 0;

        static string Arg(string[] args, string name, string fallback)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }

        void Awake()
        {
            if (pipeline == null) return;
            previousDefault = GraphicsSettings.defaultRenderPipeline;
            previousQuality = QualitySettings.renderPipeline;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }

        void OnDestroy()
        {
            if (pipeline == null) return;
            if (GraphicsSettings.defaultRenderPipeline == pipeline) GraphicsSettings.defaultRenderPipeline = previousDefault;
            if (QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previousQuality;
        }

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!Requested(args)) return;
            StartCoroutine(Run(args));
        }

        IEnumerator Run(string[] args)
        {
            string label = Arg(args, "-benchLabel", gameObject.scene.name);
            string outDir = Arg(args, "-benchOut", Path.Combine(Application.persistentDataPath, "asset-bench"));
            float seconds = float.Parse(Arg(args, "-benchSeconds", "30"), CultureInfo.InvariantCulture);
            string[] passes = Arg(args, "-benchPasses", "1080,1080s,720").Split(',');
            Directory.CreateDirectory(outDir);

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            if (cam == null) { Debug.LogError("[AssetBench] No camera in scene."); Application.Quit(2); yield break; }
            BuildPath();

            var json = new StringBuilder();
            json.Append("{\n");
            Field(json, "label", label);
            Field(json, "scene", gameObject.scene.name);
            Field(json, "measurement", "Player Update wall-clock frame intervals, vsync off, uncapped; not GPU time");
            Field(json, "gpu", SystemInfo.graphicsDeviceName);
            Field(json, "gpuApi", SystemInfo.graphicsDeviceType.ToString());
            Field(json, "gpuMemoryMB", SystemInfo.graphicsMemorySize);
            Field(json, "cpu", SystemInfo.processorType);
            Field(json, "systemMemoryMB", SystemInfo.systemMemorySize);
            Field(json, "unity", Application.unityVersion);
            Field(json, "pipeline", GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "built-in");
            AppendSceneStats(json);
            json.Append("  \"passes\": [\n");

            for (int p = 0; p < passes.Length; p++)
            {
                string code = passes[p].Trim();
                Configure(code, out int w, out int h, out float scale);
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
                yield return new WaitForSecondsRealtime(2f);
                samples.Clear();
                float start = Time.realtimeSinceStartup;
                double last = start;
                int shot = 0;
                float[] shots = { .15f, .5f, .85f };
                while (Time.realtimeSinceStartup - start < seconds)
                {
                    float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / seconds);
                    Place(t);
                    if (shot < shots.Length && t >= shots[shot])
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, $"{Safe(label)}-{code}-{shot + 1}.png"));
                        shot++;
                    }
                    yield return null;
                    double now = Time.realtimeSinceStartup;
                    samples.Add((now - last) * 1000.0);
                    last = now;
                }
                AppendPass(json, code, Screen.width, Screen.height, scale, samples);
                json.Append(p + 1 < passes.Length ? ",\n" : "\n");
            }
            json.Append("  ]\n}\n");
            string file = Path.Combine(outDir, Safe(label) + ".json");
            File.WriteAllText(file, json.ToString());
            Debug.Log("[AssetBench] wrote " + file);
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit(0);
        }

        static void Configure(string code, out int w, out int h, out float scale)
        {
            scale = 1f;
            bool stp = false;
            switch (code)
            {
                case "720": w = 1280; h = 720; break;
                case "900": w = 1600; h = 900; break;
                case "1080s": w = 1920; h = 1080; scale = .67f; stp = true; break;
                default: w = 1920; h = 1080; break;
            }
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = scale;
                urp.upscalingFilter = stp ? UpscalingFilterSelection.STP : UpscalingFilterSelection.Auto;
            }
        }

        void BuildPath()
        {
            var bounds = SceneBounds();
            focus = lookAt != null ? lookAt.position : bounds.center;
            var list = new List<Vector3>();
            foreach (var t in path) if (t != null) list.Add(t.position);
            if (list.Count < 2)
            {
                // Orbit at eye height, well inside the scene so the camera sees dressed ground.
                float r = Mathf.Max(6f, Mathf.Min(bounds.extents.x, bounds.extents.z) * .55f);
                float y = Ground(bounds.center) + eyeHeight;
                list.Clear();
                for (int i = 0; i <= 12; i++)
                {
                    float a = i / 12f * Mathf.PI * 2f;
                    list.Add(new Vector3(bounds.center.x + Mathf.Cos(a) * r, y, bounds.center.z + Mathf.Sin(a) * r));
                }
                focus = new Vector3(bounds.center.x, y - .3f, bounds.center.z);
            }
            points = list.ToArray();
        }

        static float Ground(Vector3 at)
        {
            return Physics.Raycast(at + Vector3.up * 500f, Vector3.down, out var hit, 1000f) ? hit.point.y : at.y;
        }

        void Place(float t)
        {
            float f = t * (points.Length - 1);
            int i = Mathf.Min((int)f, points.Length - 2);
            var pos = Vector3.Lerp(points[i], points[i + 1], f - i);
            cam.transform.position = pos;
            var dir = focus - pos;
            if (dir.sqrMagnitude > .01f) cam.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        static Bounds SceneBounds()
        {
            var renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            var b = new Bounds(Vector3.zero, Vector3.one * 20f);
            bool first = true;
            foreach (var r in renderers)
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (r.bounds.size.magnitude > 5000f) continue; // skip sky domes and giant ground planes
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static void AppendSceneStats(StringBuilder json)
        {
            long tris = 0;
            int renderers = 0;
            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                renderers++;
                Mesh mesh = null;
                if (r is SkinnedMeshRenderer s) mesh = s.sharedMesh;
                else if (r.TryGetComponent<MeshFilter>(out var mf)) mesh = mf.sharedMesh;
                if (mesh != null) tris += EstimateTriangles(mesh);
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !materials.Add(m)) continue;
                    foreach (int id in m.GetTexturePropertyNameIDs())
                    {
                        var tex = m.GetTexture(id);
                        if (tex != null) textures.Add(tex);
                    }
                }
            }
            long texBytes = 0;
            foreach (var tex in textures) texBytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex);
            Field(json, "renderers", renderers);
            Field(json, "trianglesAllLods", tris);
            Field(json, "lodGroups", FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length);
            Field(json, "materials", materials.Count);
            Field(json, "textures", textures.Count);
            Field(json, "textureMB", Math.Round(texBytes / 1048576.0, 1));
            Field(json, "lightmaps", LightmapSettings.lightmaps.Length);
        }

        static long EstimateTriangles(Mesh mesh)
        {
            long total = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) total += mesh.GetIndexCount(i) / 3;
            return total;
        }

        static void AppendPass(StringBuilder json, string code, int w, int h, float scale, List<double> raw)
        {
            var s = raw.ToArray();
            Array.Sort(s);
            double sum = 0; int over33 = 0, over16 = 0;
            foreach (var v in s) { sum += v; if (v > 33.4) over33++; if (v > 16.7) over16++; }
            json.Append("    {\n");
            Field(json, "pass", code, 3);
            Field(json, "width", w, 3);
            Field(json, "height", h, 3);
            Field(json, "renderScale", scale, 3);
            Field(json, "frames", s.Length, 3);
            Field(json, "fps", s.Length == 0 ? 0 : Math.Round(1000.0 * s.Length / sum, 1), 3);
            Field(json, "medianMs", Pct(s, .5), 3);
            Field(json, "p95Ms", Pct(s, .95), 3);
            Field(json, "p99Ms", Pct(s, .99), 3);
            Field(json, "worstMs", s.Length == 0 ? 0 : Math.Round(s[s.Length - 1], 2), 3);
            Field(json, "over16_7ms", over16, 3);
            json.Append($"      \"over33ms\": {over33}\n    }}");
        }

        public static double Pct(double[] sorted, double q)
        {
            if (sorted.Length == 0) return 0;
            int i = (int)Math.Ceiling(sorted.Length * q) - 1;
            return Math.Round(sorted[Mathf.Clamp(i, 0, sorted.Length - 1)], 2);
        }

        static string Safe(string s)
        {
            var b = new StringBuilder();
            foreach (char c in s) b.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '-');
            return b.ToString();
        }

        static void Field(StringBuilder json, string key, object value, int indent = 1)
        {
            json.Append(' ', indent * 2).Append('"').Append(key).Append("\": ");
            switch (value)
            {
                case string str: json.Append('"').Append(str.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"'); break;
                case float f: json.Append(f.ToString("0.###", CultureInfo.InvariantCulture)); break;
                case double d: json.Append(d.ToString("0.###", CultureInfo.InvariantCulture)); break;
                default: json.Append(Convert.ToString(value, CultureInfo.InvariantCulture)); break;
            }
            json.Append(",\n");
        }
    }
}
