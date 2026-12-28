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

        // Reuse the three metre-scaled roof scans from the existing neighbourhood.
        // A stripped scan leaves its matte fallback in place.
        Material FrontageMaterial(Material[] roofs)
        {
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                switch (material.name)
                {
                    case "TownDrive.Art.RoofClay": roofs[0] = material; break;
                    case "TownDrive.Art.RoofPale": roofs[1] = material; break;
                    case "TownDrive.Art.RoofGrey": roofs[2] = material; break;
                }
            }
            var sheet = MakeFrontageSheet();
            var finish = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Town Drive · storefronts and arcades" };
            mapAssets.Add(sheet);
            mapAssets.Add(finish);
            finish.SetTexture("_BaseMap", sheet);
            finish.SetFloat("_Smoothness", .38f);
            Debug.Log($"Town Drive frontage | {roofs[0].name}, {roofs[1].name}, {roofs[2].name}", this);
            return finish;
        }

        // Seven framed panels and one cell of trim swatches share one draw per
        // map tile. The windows are opaque, with the interior behind the glass
        // baked into the mip chain. Leave the four original casements untouched.
        enum Accent { Linen, Sand, Clay, Pewter, Bronze, Pine, Sea, Brick,
            Soffit, Reveal, Paving, Stone, Copper, Chalk, Shade, Leaf }

        static Vector2 Swatch(Accent tone)
        {
            int chip = (int)tone;
            return new Vector2((3 + ((chip & 3) + .5f) * .25f) * .25f, (1 + ((chip >> 2) + .5f) * .25f) * .5f);
        }

        static Rect FrontagePane(int cell) =>
            new Rect(((cell & 3) + .055f) * .25f, ((cell >> 2) + .055f) * .5f, .89f * .25f, .89f * .5f);

        static Texture2D MakeFrontageSheet()
        {
            const int size = 128, width = size * 4;
            var texture = new Texture2D(width, size * 2, TextureFormat.RGBA32, true, false)
            {
                name = "Arcade glass and trim", filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp, anisoLevel = 4
            };
            var chips = new[] { 0xeee5ce, 0xd6c7ae, 0xb66d4c, 0x646f71, 0x574637, 0x28554d, 0x446c72, 0x924c3c,
                0xbfb4a2, 0x73695a, 0xc9c1af, 0x978972, 0xbd9567, 0xf1ecdf, 0x333637, 0x48693f };
            var pixels = new Color32[width * size * 2];
            for (int cell = 0; cell < 8; cell++)
            for (int i = 0; i < size; i++)
            {
                float u = (i - 7) / 113f;
                float side = Mathf.Min(u, 1-u), centre = Mathf.Abs(u-.5f);
                float folds = Mathf.Cos(u * 103f + cell);
                float trees = .35f + .064f * Mathf.Sin(16*u + cell) + .028f * Mathf.Sin(42*u) + .019f * Mathf.Sin(132*u);
                for (int j = 0; j < size; j++)
                {
                    int index = (j + (cell >> 2) * size) * width + (cell & 3) * size + i;
                    if (cell == 7)
                    {
                        int chip = chips[i / 32 + j / 32 * 4];
                        pixels[index] = new Color32((byte)(chip >> 16), (byte)(chip >> 8), (byte)chip, 255);
                        continue;
                    }
                    float v = (j - 7) / 113f;
                    bool door = cell == 6, shop = cell >= 3;
                    var metal = shop ? new Color32(55, 60, 57, 255) : new Color32(206, 201, 179, 255);
                    float end = Mathf.Min(v, 1 - v);
                    if (side < .036f || end < .041f || centre < .013f ||
                        Mathf.Abs(v - (shop ? .784f : .53f)) < .013f || (cell == 2 && Mathf.Abs(side-.24f)<.009f))
                    {
                        pixels[index] = metal;
                        continue;
                    }
                    // Reflected sky, a broken tree line and a shaded room.
                    Color glass = Color.Lerp(new Color32(32,49,53,255), new Color32(126,163,178,255), v*v);
                    if (v < trees) glass = Color.Lerp(glass, new Color32(31,45,36,255), .56f);
                    if (cell == 0 && side < .21f + .34f*(v-.44f)*(v-.44f))
                        glass = Color.Lerp(new Color32(116,111,98,255), new Color32(206,200,176,255), .5f+.4f*folds);
                    if ((cell == 1 && v > .28f) || (cell == 4 && v > .57f && v < .76f))
                        glass = Color.Lerp(new Color32(78,87,82,255), new Color32(169,170,150,255), Mathf.Repeat(v*19,1));
                    if (cell == 5 && v < .4f)
                    {
                        float shelf = Mathf.Repeat(v*7, 1);
                        if (shelf < .12f) glass *= .59f;
                        else if (shelf < .83f && Mathf.Repeat(u*13,1) < .86f)
                            glass = Color.Lerp(glass, new Color32(171,140,93,255), .21f + .13f*folds);
                    }
                    if (door && (v < .11f || centre < .032f)) glass = metal;
                    if (door && v > .31f && v < .55f && Mathf.Abs(centre-.073f) < .011f)
                        glass = new Color32(194,190,171,255);
                    glass *= Mathf.Lerp(.48f, 1, 12 * Mathf.Min(side-.036f,.96f-v));
                    glass.a = 1;
                    pixels[index] = glass;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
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

        static void ProjectingTrim(RoadTile batch, Vector3 a, Vector3 b, float height, Vector3 depth, Vector2? sample = null)
        {
            Vector3 up = Vector3.up * height, c = a + depth, d = b + depth;
            var swatch = sample ?? new Vector2(.125f,.985f);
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
