using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// A suit that grows over its wearer from the place the light first touches.
    /// Clothes leave exactly where the bright edge passes.
    /// </summary>
    internal sealed class StorySuit
    {
        public readonly StoryRig wearer;
        public readonly SkinnedMeshRenderer layer;
        public readonly Material plate, under, glow, edge;
        public readonly Color light;
        private readonly Mesh mesh, body;
        private readonly int[] start = new int[3], total = new int[3];
        private readonly float[][] far = new float[3][];
        private readonly float[] clothes;
        private readonly int clothesCount;
        public readonly float reach;
        private float front = -1, pulse, shimmer;
        public float Brightness = 1;
        public bool On => front >= reach;
        public bool Growing => front >= 0 && front < reach;
        public float Front => front;

        public StorySuit(StoryRig wearer, string file, StoryPaint paint, Color color, Color light, Color cloth, float metal = 1)
        {
            this.wearer = wearer; this.light = light;
            var data = new StoryFiles.Reader(StoryFiles.Bytes(file), "SUIT");
            int count = data.One<int>(), parts = data.One<int>();
            mesh = paint.Keep(new Mesh { name = wearer.name + ".suit", indexFormat = IndexFormat.UInt32 });
            mesh.vertices = data.Many<Vector3>(count);
            var small = data.Many<Small4>(count);
            var normals = new Vector3[count];
            for (int i = 0; i < count; i++) normals[i] = new Vector3(small[i].x, small[i].y, small[i].z).normalized;
            mesh.normals = normals;
            small = data.Many<Small4>(count);
            var along = new Vector4[count];
            for (int i = 0; i < count; i++) { var t = new Vector3(small[i].x, small[i].y, small[i].z).normalized; along[i] = new Vector4(t.x, t.y, t.z, 1); }
            mesh.tangents = along;
            mesh.uv = data.Many<Vector2>(count);
            var who = data.Many<Byte4>(count);
            var how = data.Many<Byte4>(count);
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
                weights[i] = new BoneWeight
                {
                    boneIndex0 = who[i].x, boneIndex1 = who[i].y, boneIndex2 = who[i].z, boneIndex3 = who[i].w,
                    weight0 = how[i].x / 255f, weight1 = how[i].y / 255f, weight2 = how[i].z / 255f, weight3 = how[i].w / 255f
                };
            mesh.boneWeights = weights;
            mesh.bindposes = wearer.skin.sharedMesh.bindposes;
            var pieces = new int[parts][];
            int sum = 0;
            for (int k = 0; k < parts; k++)
            {
                pieces[k] = data.Many<int>(data.One<int>());
                far[k] = data.Many<float>(pieces[k].Length / 3);
                start[k] = sum; total[k] = pieces[k].Length; sum += total[k];
                if (far[k].Length > 0) reach = Mathf.Max(reach, far[k][far[k].Length - 1]);
            }
            reach += .12f;
            if (wearer.wardrobe != null)
                data = new StoryFiles.Reader(StoryFiles.Bytes(wearer.wardrobe), "WEAR");
            clothesCount = data.One<int>();
            var worn = data.Many<ushort>(clothesCount);
            clothes = data.Many<float>(clothesCount / 3);
            // The wearer's own body, with its triangles in the same order.
            body = wearer.skin.sharedMesh;
            if (clothesCount != body.GetIndexCount(0))
                throw new System.IO.InvalidDataException("Mismatched story clothing for " + wearer.name);
            body.SetIndices(worn, MeshTopology.Triangles, 0, false);

            var all = new int[sum];
            for (int k = 0; k < parts; k++) Array.Copy(pieces[k], 0, all, start[k], total[k]);
            // under, plates, light, and the hot edge over the plates and cloth
            mesh.subMeshCount = 1;
            mesh.SetTriangles(all, 0, true);
            mesh.subMeshCount = 5;
            under = paint.Textured("weave_c.jpg", "weave_n.jpg", "weave_m.png", 1, .8f);
            under.SetColor("_BaseColor", cloth); under.SetTextureScale("_BaseMap", new Vector2(3.2f, 3.2f));
            plate = paint.Textured("armor_c.jpg", "armor_n.jpg", "armor_m.png", 1, 1);
            plate.SetColor("_BaseColor", color);
            glow = paint.Lit(wearer.name + ".light", Color.black, light * 3, .6f);
            edge = paint.Lit(wearer.name + ".edge", Color.black, Color.white * 9, .6f);
            layer = new GameObject(wearer.name + ".suit").AddComponent<SkinnedMeshRenderer>();
            layer.transform.SetParent(wearer.root, false);
            layer.sharedMesh = mesh; layer.bones = wearer.Bones; layer.rootBone = wearer.Bones[0];
            layer.quality = SkinQuality.Bone4; layer.updateWhenOffscreen = true;
            layer.sharedMaterials = new[] { under, plate, glow, edge, edge };
            wearer.outfits.Add(layer);
            Show(-1);
        }

        private static int Upto(float[] sorted, float value)
        {
            int low = 0, high = sorted.Length;
            while (low < high) { int mid = (low + high) / 2; if (sorted[mid] <= value) low = mid + 1; else high = mid; }
            return low;
        }

        /// <summary>How far the suit has come, in metres along the body. Negative is not yet.</summary>
        public void Show(float distance)
        {
            front = distance;
            wearer.FitCollar(distance / reach);
            const float hot = .055f;
            bool whole = distance >= reach;
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            for (int k = 0; k < 3; k++)
            {
                int shown = distance < 0 ? 0 : whole ? far[k].Length : Upto(far[k], distance);
                int cool = distance < 0 || whole ? shown : Upto(far[k], distance - hot);
                // Release the previous glowing strip before those triangles become solid.
                if (k < 2) mesh.SetSubMesh(3 + k, new SubMeshDescriptor(start[k], 0), quiet);
                mesh.SetSubMesh(k, new SubMeshDescriptor(start[k], (k == 2 ? shown : cool) * 3), quiet);
                if (k < 2) mesh.SetSubMesh(3 + k, new SubMeshDescriptor(start[k] + cool * 3, (shown - cool) * 3), quiet);
            }
            layer.enabled = distance >= 0;
            int gone = distance < 0 ? 0 : whole ? clothes.Length : Upto(clothes, distance - .01f);
            body.SetSubMesh(0, new SubMeshDescriptor(0, 0), quiet);
            body.SetSubMesh(0, new SubMeshDescriptor(gone * 3, clothesCount - gone * 3), quiet);
        }

        public void Tick(float seconds, bool lessMotion)
        {
            pulse += seconds;
            float breath = lessMotion ? 1 : 1 + .16f * Mathf.Sin(pulse * 1.9f);
            shimmer = Mathf.MoveTowards(shimmer, Growing ? 1 : 0, seconds * .8f);
            glow.SetColor("_EmissionColor", light * (Brightness * (2.6f * breath + 3.5f * shimmer)));
            edge.SetColor("_EmissionColor", Color.Lerp(light, Color.white, .6f) * 8);
        }
    }
}
