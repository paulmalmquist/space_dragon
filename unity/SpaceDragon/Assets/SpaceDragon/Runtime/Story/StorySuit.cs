using System;
using SpaceDragon.Family;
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

        public StorySuit(StoryRig wearer, StoryPaint paint)
        {
            this.wearer = wearer;
            var member = wearer.member;
            light = member.Light;
            const int parts = 3;
            var pieces = new int[parts][];
            body = wearer.clothing.sharedMesh;
            var home = wearer.costume;
            mesh = home.model.Suit;
            for (int k = 0; k < parts; k++)
            {
                pieces[k] = Array.ConvertAll(home.model.Pieces[k], index => (int)index);
                far[k] = home.growth[k];
            }
            clothes = home.clothes;
            clothesCount = clothes.Length * 3;
            int sum = 0;
            for (int k = 0; k < parts; k++)
            {
                start[k] = sum; total[k] = pieces[k].Length; sum += total[k];
                if (far[k].Length > 0) reach = Mathf.Max(reach, far[k][far[k].Length - 1]);
            }
            reach += .12f;
            var all = new int[sum];
            for (int k = 0; k < parts; k++) Array.Copy(pieces[k], 0, all, start[k], total[k]);
            // under, plates, light, and the hot edge over the plates and cloth
            mesh.subMeshCount = 1;
            mesh.SetTriangles(all, 0, true);
            mesh.subMeshCount = 5;
            under = paint.SuitSurface("weave", 0, .8f);
            FamilyFigure.FitFabric(under, member, false); under.SetTextureScale("_BaseMap", new Vector2(3.2f, 3.2f));
            plate = paint.SuitSurface("armor", 3, 1);
            FamilyFigure.FitFabric(plate, member, true);
            glow = paint.Lit(wearer.name + ".light", Color.black, light * 1.7f, .45f);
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
            float breath = FamilyMember.SeamPulse(pulse, lessMotion);
            shimmer = Mathf.MoveTowards(shimmer, Growing ? 1 : 0, seconds * .8f);
            glow.SetColor("_EmissionColor", light * (Brightness * (1.7f * breath + 3.5f * shimmer)));
            edge.SetColor("_EmissionColor", Color.Lerp(light, Color.white, .6f) * 8);
        }
    }
}
