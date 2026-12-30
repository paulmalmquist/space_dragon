using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryRig
    {
        // Restrict secondary motion to the ends of loose hair. The existing
        // skin weights continue to anchor the roots, neck and shoulder contact.
        private int tipStart = -1;
        private Vector3 lastForward;
        private Vector2 sway, swayRate;

        private void FitHairTips(Mesh mesh, System.Collections.Generic.List<Vector3> chart, Color32[] masks)
        {
            if (!figure.HasLooseHair) return;
            var length = new float[masks.Length];
            for (int i = 0; i < length.Length; i++)
            {
                var q = chart[i];
                float Ramp(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
                float free = member == FamilyMember.Maria
                    ? Ramp(30, 231, -q.y) * Ramp(110, 206, -q.z)
                    : member == FamilyMember.Lyla
                    ? Ramp(72, 139, Mathf.Abs(q.x)) * Ramp(90, 142, -q.z) * Ramp(-45, 98, -q.y)
                    : Ramp(204, 332, -q.z);
                float travel = member == FamilyMember.Maria ? .006f : .009f;
                length[i] = travel * free * Ramp(115, 214, masks[i].g);
            }
            var delta = new Vector3[length.Length];
            var vertices = mesh.vertices;
            var triangles = mesh.GetTriangles(0);
            var basis = PoseNormals(vertices, triangles, null);
            void Add(string id, Vector3 direction)
            {
                for (int i = 0; i < length.Length; i++) delta[i] = direction * length[i];
                var normals = PoseNormals(vertices, triangles, delta);
                for (int i = 0; i < length.Length; i++)
                    normals[i] = Vector3.ClampMagnitude(normals[i] - basis[i], .18f);
                mesh.AddBlendShapeFrame(id, 100, delta, normals, null);
            }
            tipStart = mesh.blendShapeCount;
            Add("tips.right", Vector3.right);
            Add("tips.left", Vector3.left);
            Add("tips.up", Vector3.up * .66f);
            Add("tips.down", Vector3.down * .66f);
        }

        private void SettleHair(float dt)
        {
            if (tipStart < 0) return;
            Vector3 forward = HeadForward;
            if (cutNow || lastForward == Vector3.zero || Vector3.Dot(forward, lastForward) < .75f)
                sway = swayRate = Vector2.zero;
            else if (dt > 0)
            {
                // A trailing lock moves opposite the skull's rearward sweep.
                var local = Quaternion.Inverse(Quaternion.LookRotation(forward, HeadUp)) * (forward - lastForward);
                var target = Vector2.ClampMagnitude(new Vector2(local.x, local.y) * (.29f / dt), 1);
                float frequency = member == FamilyMember.Maria ? 13 : 18;
                int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 120), 1, 12);
                float h = Mathf.Min(.1f, dt) / steps;
                for (int i = 0; i < steps; i++)
                {
                    swayRate += h * frequency * (frequency * (target - sway) - 1.32f * swayRate);
                    sway = Vector2.ClampMagnitude(sway + h * swayRate, 1);
                }
            }
            lastForward = forward;
            skin.SetBlendShapeWeight(tipStart, 100 * Mathf.Max(0, sway.x));
            skin.SetBlendShapeWeight(tipStart + 1, 100 * Mathf.Max(0, -sway.x));
            skin.SetBlendShapeWeight(tipStart + 2, 100 * Mathf.Max(0, sway.y));
            skin.SetBlendShapeWeight(tipStart + 3, 100 * Mathf.Max(0, -sway.y));
        }
    }
}
