using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Four original glass designs. The border around each cell extends the
        // surround into the mip chain. Its ivory top edge doubles as trim stock.
        internal const int PaneSize = 128;
        Material paneFinish;
        readonly List<(MeshRenderer renderer, Material original)> residentialPanes =
            new List<(MeshRenderer, Material)>();

        internal static Rect PaneRect(int style) =>
            new Rect(((style & 3) + .055f) / 4f, .055f, .89f / 4f, .89f);

        internal static Texture2D MakePaneSheet()
        {
            const int width = 4 * PaneSize;
            var sheet = new Texture2D(width, PaneSize, TextureFormat.RGBA32, true, false)
            {
                name = "Town Drive · four casements and limestone",
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            var pixels = new Color32[width * PaneSize];
            for (int style = 0; style < 4; style++)
            for (int j = 0; j < PaneSize; j++)
            for (int i = 0; i < PaneSize; i++)
            {
                float u = (i - 7f) / 113f, v = (j - 7f) / 113f;
                float side = Mathf.Min(u, 1f-u), end = Mathf.Min(v, 1f-v);
                Color32 pixel;
                if (side < .046f || end < .063f)
                    pixel = new Color32(224, 214, 192, 255);
                else if (side < .062f || end < .086f)
                    pixel = new Color32(93, 86, 77, 255);
                else if (Mathf.Abs(u-.5f) < .017f || Mathf.Abs(v-.56f) < .018f ||
                         (style == 2 && Mathf.Abs(Mathf.Abs(u-.5f)-.22f) < .011f))
                    pixel = new Color32(189, 187, 169, 255);
                else
                {
                    // Layer the view through the glass. Keep filters and folds
                    // in the sheet so distant panes can mip down to a few pixels.
                    Color glass = Color.Lerp(new Color32(35, 52, 54, 255),
                        new Color32(108, 145, 159, 255), v*v);
                    float fold = Mathf.Cos(96f*u + .9f*v);
                    if (style == 0 && side < .16f + .32f*(v-.43f)*(v-.43f))
                        glass = Color.Lerp(new Color32(120, 111, 96, 255), new Color32(205, 199, 173, 255), .5f + .45f*fold);
                    if (style == 1 && v > .36f || style == 3 && v > .68f)
                        glass = Color.Lerp(new Color32(78, 89, 88, 255), new Color32(171, 171, 147, 255),
                            Mathf.Repeat(15f*v,1f));
                    if (style == 2 && side < .23f)
                        glass = Color.Lerp(glass, new Color32(190, 158, 116, 255), .53f + .11f*fold);
                    if (v < .25f + .035f*Mathf.Sin(u*23f+style) + .052f*Mathf.Sin(8f*u))
                        glass = Color.Lerp(glass, new Color32(28, 45, 40, 255), .56f);
                    float edge = Mathf.Min(side-.062f, .914f-v);
                    glass *= Mathf.Lerp(.54f, 1f, edge*12f);
                    glass.a = 1;
                    pixel = glass;
                }
                pixels[j*width + style*PaneSize + i] = pixel;
            }
            sheet.SetPixels32(pixels);
            sheet.Apply(true, true);
            return sheet;
        }

        Material PaneFinish()
        {
            if (paneFinish) return paneFinish;
            var sheet = MakePaneSheet();
            mapAssets.Add(sheet);
            paneFinish = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Town Drive · casements" };
            mapAssets.Add(paneFinish);
            paneFinish.SetTexture("_BaseMap", sheet);
            paneFinish.SetFloat("_Smoothness", .36f);
            Debug.Log($"Town Drive casements | {sheet.width}x{sheet.height} {sheet.format} mips={sheet.mipmapCount} " +
                $"allocation={UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(sheet)} bytes", this);
            return paneFinish;
        }

        void InstallResidentialPanes(GameObject world)
        {
            Transform block = world.transform.Find("TownDrive.ResidentialArt");
            if (!block || !block.gameObject.activeInHierarchy) return;
            foreach (var renderer in block.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name != "drive.residential.panes") continue;
                residentialPanes.Add((renderer, renderer.sharedMaterial));
                renderer.sharedMaterial = PaneFinish();
                renderer.enabled = true;
            }
            Debug.Log($"Town Drive residential panes | cells={residentialPanes.Count}", this);
        }

        void RestoreResidentialPanes()
        {
            foreach (var (renderer, original) in residentialPanes)
            {
                if (!renderer) continue;
                renderer.enabled = false;
                renderer.sharedMaterial = original;
            }
            residentialPanes.Clear();
        }

        // Restrict extra relief to roadside lots. This sparse neighbourhood
        // lookup is built once at load. No distance tests run per window in Update.
        static HashSet<Vector2Int> Frontages(RouteSample[] samples)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var sample in samples)
                cells.Add(FacadeCell(MapPosition(sample)));
            var result = new HashSet<Vector2Int>();
            foreach (var cell in cells)
                for (int dx=-2; dx<=2; dx++)
                    for (int dz=-2; dz<=2; dz++)
                        result.Add(cell + new Vector2Int(dx,dz));
            return result;
        }

        static Vector2Int FacadeCell(Vector3 p) =>
            new Vector2Int(Mathf.FloorToInt(p.x / 40f), Mathf.FloorToInt(p.z / 40f));

        static void ProjectingTrim(RoadTile batch, Vector3 a, Vector3 b, float height, Vector3 depth)
        {
            Vector3 up = Vector3.up * height, c = a + depth, d = b + depth;
            var swatch = new Vector2(.125f,.985f);
            void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s) =>
                batch.Quad(p,q,r,s,swatch,swatch,swatch,swatch);
            Face(c,d,d+up,c+up);
            Face(c+up,d+up,b+up,a+up);
            Face(a,b,d,c);
            Face(a,c,c+up,a+up);
            Face(d,b,b+up,d+up);
        }

        void InstallTrim(Dictionary<Vector2Int,RoadTile> relief, Material finish)
        {
            int triangles = 0;
            foreach (var batch in relief.Values)
            {
                var mesh = batch.Mesh();
                triangles += (int)mesh.GetIndexCount(0)/3;
                mapAssets.Add(mesh);
                var node = new GameObject("drive.mapped.relief");
                node.transform.SetParent(mapRoot,false);
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = finish;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                // The flat surround remains in the long-range building mesh.
                // Cull the extra lips when 10 cm projects to about one pixel.
                var group = node.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.075f, new Renderer[] { renderer }) });
                group.localReferencePoint = mesh.bounds.center;
                group.size = 10f;
            }
            Debug.Log($"Town Drive mapped trim | cells={relief.Count} triangles={triangles}", this);
        }
    }
}
