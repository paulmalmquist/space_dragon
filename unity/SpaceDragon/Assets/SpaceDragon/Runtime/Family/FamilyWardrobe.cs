using System.IO;
using System.Collections.Generic;
using System;
using Object = UnityEngine.Object;
using UnityEngine;

namespace SpaceDragon.Family
{
    // HOM1 contains only the parts of the performance missing from the dressed
    // figure. The compact clothing and the face have separate vertex indices.
    public sealed class FamilyWardrobe
    {
        public readonly FamilyFigure.Model model;
        public readonly Mesh body;
        public readonly float[] clothes;
        public readonly float[][] growth = new float[3][];

        public FamilyWardrobe(FamilyFigure figure, Matrix4x4[] bind, Action<Object> keep, bool includeSuit)
        {
            var file = figure.Member.Wardrobe;
            var data = new FamilyFigure.Reader(FamilyFigure.ReadAsset(file), false);
            if (data.Get<uint>() != 0x314d4f48) throw new InvalidDataException("Expected HOM1 in " + file);
            figure.CheckWardrobe(data.Array<byte>(32));
            model = figure.Instantiate(bind, keep, includeSuit);
            int count = data.Get<int>();
            body = new Mesh { name = figure.Id + ".clothes" };
            keep(body);
            var points = data.Array<Vector3>(count);
            float scale = figure.Member.BodyScale;
            if (scale != 1)
                for (int i = 0; i < points.Length; i++) points[i] *= scale;
            body.vertices = points;
            FamilyFigure.Attributes(data, body, count, bind, true);
            var worn = data.Array<ushort>(data.Get<int>());
            body.subMeshCount = 1;
            body.SetIndices(worn, MeshTopology.Triangles, 0, true);
            clothes = data.Array<float>(worn.Length / 3);
            Fit(body, data, false, scale);
            Fit(model.Head, data, true, scale);

            // Restore the mouth-interior texels muted on silent cabin operators.
            var at = data.Array<ushort>(data.Get<int>());
            var values = data.Array<Vector2>(at.Length);
            var uv = model.Head.uv;
            for (int i = 0; i < at.Length; i++) uv[at[i]] = values[i];
            model.Head.uv = uv;
            JoinNeckline(figure, model.Head, body);

            if (!includeSuit) return;
            for (int i = 0; i < growth.Length; i++)
            {
                int faces = data.Get<int>();
                if (faces != model.Pieces[i].Length / 3)
                    throw new InvalidDataException("Suit growth does not match " + figure.Id);
                growth[i] = data.Array<float>(faces);
            }
            if (!data.Done) throw new InvalidDataException("Trailing wardrobe data for " + figure.Id);
        }

        // SCC1 visibility is baked with the helmet liner in place. On a
        // civilian the liner is open. Remove its shadow below the chin and
        // carry the exact shading frame across the duplicated wear boundary.
        static void JoinNeckline(FamilyFigure figure, Mesh head, Mesh clothes)
        {
            var top = head.vertices;
            var atlas = head.uv;
            var light = head.colors32;
            var seam = new Dictionary<Vector2, int>();
            for (int i = 0; i < top.Length; i++)
            {
                float y = figure.PortraitPoint(top[i]).y;
                seam[atlas[i]] = i;
                if (y >= -90) continue;
                float t = Mathf.SmoothStep(0, 1, (-y - 90) / 55);
                light[i].r = (byte)Mathf.RoundToInt(Mathf.Lerp(light[i].r, 255, t));
                light[i].a = (byte)Mathf.RoundToInt(Mathf.Lerp(light[i].a, 255, t));
            }
            head.colors32 = light;

            var normals = clothes.normals;
            var tangents = clothes.tangents;
            var headNormals = head.normals;
            var headTangents = head.tangents;
            var weights = clothes.boneWeights;
            var headWeights = head.boneWeights;
            var uv = clothes.uv;
            var points = clothes.vertices;
            var colors = new Color32[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = figure.PortraitPoint(points[i]);
                // Diffuse fabric away from the throat. Fade the scattering
                // contribution over the clavicle, before painted shirt folds.
                float neck = Mathf.SmoothStep(0, 1, (p.y + 295) / 80)
                    * Mathf.SmoothStep(0, 1, (125 - Mathf.Abs(p.x)) / 56);
                colors[i] = new Color32(255, 0, (byte)Mathf.RoundToInt(255 * neck), 255);
                // These are the same original vertices in two index buffers.
                // The jaw fit can move them and change their neck weights.
                // Copy both, so a head turn cannot pull the two edges apart.
                if (seam.TryGetValue(uv[i], out int j) && (top[j] - points[i]).sqrMagnitude < .000625f)
                {
                    points[i] = top[j];
                    weights[i] = headWeights[j];
                    colors[i] = light[j];
                    normals[i] = headNormals[j];
                    tangents[i] = headTangents[j];
                }
            }
            clothes.vertices = points;
            clothes.boneWeights = weights;
            clothes.RecalculateBounds();
            for (int i = 0; i < points.Length; i++) points[i] = figure.PortraitPoint(points[i]);
            clothes.normals = normals;
            clothes.tangents = tangents;
            clothes.colors32 = colors;
            clothes.SetUVs(1, points);
        }

        static void Fit(Mesh mesh, FamilyFigure.Reader data, bool dressed, float scale)
        {
            var indices = data.Array<ushort>(data.Get<int>());
            var offsets = data.Array<Vector3>(indices.Length);
            var points = mesh.vertices;
            var delta = new Vector3[points.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                delta[indices[i]] = offsets[i] * scale;
                // Open the fitted seal. At 100% it returns to the exact cabin fit.
                if (dressed) points[indices[i]] -= delta[indices[i]];
            }
            if (dressed) mesh.vertices = points;
            mesh.AddBlendShapeFrame("suitFit", 100, delta, null, null);
            mesh.RecalculateBounds();
        }
    }
}
