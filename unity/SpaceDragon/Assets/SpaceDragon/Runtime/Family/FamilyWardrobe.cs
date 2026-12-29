using System.IO;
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
            body.vertices = data.Array<Vector3>(count);
            FamilyFigure.Attributes(data, body, count, bind, true);
            var worn = data.Array<ushort>(data.Get<int>());
            body.subMeshCount = 1;
            body.SetIndices(worn, MeshTopology.Triangles, 0, true);
            clothes = data.Array<float>(worn.Length / 3);
            Fit(body, data, false);
            Fit(model.Head, data, true);

            // Restore the mouth-interior texels muted on silent cabin operators.
            var at = data.Array<ushort>(data.Get<int>());
            var values = data.Array<Vector2>(at.Length);
            var uv = model.Head.uv;
            for (int i = 0; i < at.Length; i++) uv[at[i]] = values[i];
            model.Head.uv = uv;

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

        static void Fit(Mesh mesh, FamilyFigure.Reader data, bool dressed)
        {
            var indices = data.Array<ushort>(data.Get<int>());
            var offsets = data.Array<Vector3>(indices.Length);
            var points = mesh.vertices;
            var delta = new Vector3[points.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                delta[indices[i]] = offsets[i];
                // Open the fitted seal. At 100% it returns to the exact cabin fit.
                if (dressed) points[indices[i]] -= offsets[i];
            }
            if (dressed) mesh.vertices = points;
            mesh.AddBlendShapeFrame("suitFit", 100, delta, null, null);
            mesh.RecalculateBounds();
        }
    }
}
