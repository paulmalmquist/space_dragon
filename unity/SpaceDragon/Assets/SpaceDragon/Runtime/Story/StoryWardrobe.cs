using System.IO;
using SpaceDragon.Family;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    // HOM1 contains only the parts of the performance missing from the dressed
    // figure. The compact clothing and the face have separate vertex indices.
    internal sealed class StoryWardrobe
    {
        public readonly FamilyFigure.Model model;
        public readonly Mesh body;
        public readonly float[] clothes;
        public readonly float[][] growth = new float[3][];

        public StoryWardrobe(FamilyFigure figure, string file, Matrix4x4[] bind, StoryPaint paint)
        {
            var data = new StoryFiles.Reader(StoryFiles.Bytes(file), "HOM1");
            figure.CheckWardrobe(data.Many<byte>(32));
            model = figure.Instantiate(bind, item => paint.Keep(item));
            body = paint.Keep(StoryRig.ReadVertices(data, figure.Id + ".clothes", bind, data.One<int>()));
            var worn = data.Many<ushort>(data.One<int>());
            body.subMeshCount = 1;
            body.SetIndices(worn, MeshTopology.Triangles, 0, true);
            clothes = data.Many<float>(worn.Length / 3);
            Fit(body, data, false);
            Fit(model.Head, data, true);

            // Restore the mouth-interior texels muted on silent cabin operators.
            var at = data.Many<ushort>(data.One<int>());
            var values = data.Many<Vector2>(at.Length);
            var uv = model.Head.uv;
            for (int i = 0; i < at.Length; i++) uv[at[i]] = values[i];
            model.Head.uv = uv;

            for (int i = 0; i < growth.Length; i++)
            {
                int count = data.One<int>();
                if (count != model.Pieces[i].Length / 3)
                    throw new InvalidDataException("Suit growth does not match " + figure.Id);
                growth[i] = data.Many<float>(count);
            }
            if (!data.Done) throw new InvalidDataException("Trailing wardrobe data for " + figure.Id);
        }

        static void Fit(Mesh mesh, StoryFiles.Reader data, bool dressed)
        {
            var indices = data.Many<ushort>(data.One<int>());
            var offsets = data.Many<Vector3>(indices.Length);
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
