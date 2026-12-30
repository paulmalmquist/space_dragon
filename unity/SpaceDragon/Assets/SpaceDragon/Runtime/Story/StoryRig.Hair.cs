using System.Collections.Generic;
using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryRig
    {
        private MeshRenderer wisps;

        // Follow the portrait chart in bind space. Restrict the loose fibres
        // to hair carried by the skull, away from the moving shoulder locks.
        private void CombEdges(StoryPaint paint)
        {
            var mesh = skin.sharedMesh;
            var chart = new List<Vector3>();
            mesh.GetUVs(1, chart);
            var masks = mesh.colors32;
            var weights = mesh.boneWeights;
            var normals = mesh.normals;
            var points = mesh.vertices;
            var atlas = mesh.uv;
            int count = points.Length;
            if (chart.Count != count || masks.Length != count || weights.Length != count ||
                normals.Length != count || atlas.Length != count || head < 0) return;
            // Share some light across adjacent sculpted ridges. Sample a
            // smooth field at each point to keep the effect continuous at seams.
            var field = new Dictionary<Vector3Int, Vector3>();
            const float cell = 13f;
            for (int i = 0; i < count; i++)
            {
                if (masks[i].g < 192 || (chart[i].y < 20 && Mathf.Abs(chart[i].x) < 54)) continue;
                var key = Vector3Int.RoundToInt(chart[i] / cell);
                field.TryGetValue(key, out var sum);
                field[key] = sum + normals[i];
            }
            var comb = new List<Vector3>(chart);
            for (int i = 0; i < count; i++)
            {
                var q = chart[i];
                if (masks[i].g < 192 || (q.y < 20 && Mathf.Abs(q.x) < 54)) continue;
                var p = q / cell;
                var corner = Vector3Int.FloorToInt(p);
                var sum = Vector3.zero;
                for (int k = 0; k < 8; k++)
                {
                    var key = corner + new Vector3Int(k & 1, (k >> 1) & 1, k >> 2);
                    if (!field.TryGetValue(key, out var group)) continue;
                    var d = p - (Vector3)key;
                    sum += group.normalized * ((1-Mathf.Abs(d.x))*(1-Mathf.Abs(d.y))*(1-Mathf.Abs(d.z)));
                }
                float wave = Mathf.Sin(.104f*q.y + .067f*q.z + Mathf.Sin(.185f*q.x));
                float across = Mathf.Sin(.19f*q.x - .14f*q.z + wave);
                if (Vector3.Dot(sum, normals[i]) > .06f)
                    normals[i] = Vector3.Lerp(normals[i], sum.normalized, .51f + .12f*across).normalized;
                comb[i] = q + new Vector3(1.65f*wave, 1.2f*across, 1.8f*wave + .7f*across);
            }
            mesh.normals = normals;
            mesh.SetUVs(1, comb);
            var seeds = new List<int>();
            for (int i = 0; i < count; i++)
            {
                var q = chart[i];
                if (masks[i].g < 205 || weights[i].boneIndex0 != head || weights[i].weight0 < .92f ||
                    q.y < -28 || (q.y < 34 && Mathf.Abs(q.x) < 57) || normals[i].y < -.65f) continue;
                seeds.Add(i);
            }
            if (seeds.Count == 0) return;

            var pos = new List<Vector3>();
            var uv = new List<Vector2>();
            var mm = new List<Vector3>();
            var norm = new List<Vector3>();
            var colour = new List<Color32>();
            var tri = new List<int>();
            var rng = new System.Random(194 + member.Portrait);
            float Pick() => (float)rng.NextDouble();
            float scale = .001f * member.FaceScale;
            var bind = mesh.bindposes[head];
            int clumps = Mathf.Min(520, seeds.Count);
            for (int k = 0; k < clumps; k++)
            {
                int at = rng.Next(k, seeds.Count);
                int i = seeds[at];
                seeds[at] = seeds[k];
                var q = chart[i];
                var n = normals[i].normalized;
                bool temple = Mathf.Abs(q.x) > 58;
                if (q.z > -23 && !temple && q.y < 39) continue;
                Vector3 sweep = member == FamilyMember.Paul ? new Vector3(.42f, .65f, -1) :
                    member == FamilyMember.Luna ? new Vector3(.25f, .48f, -1) :
                    member == FamilyMember.Maria ? new Vector3(.45f * Mathf.Sign(q.x + 11), -1, -.25f) :
                    new Vector3(.24f + .45f * Mathf.Sin(q.x * .08f), -.92f, .75f);
                if (temple) sweep = Vector3.Lerp(sweep, new Vector3(0, -.95f, -.42f), .64f);
                var flow = Vector3.ProjectOnPlane(sweep, n).normalized;
                if (flow.sqrMagnitude < .5f) continue;
                var side = Vector3.Cross(n, flow);
                float length = (8 + 12 * Pick()) * (member == FamilyMember.Paul && temple ? .58f : 1);
                float bend = (Pick() - .5f) * 2.4f;
                float lift = 1.15f + 2.35f * Pick();
                for (int lockIndex = 0; lockIndex < 2; lockIndex++)
                {
                    float fan = (Pick() - .5f) * 3;
                    float reach = length * (.72f + .38f * Pick());
                    float width = .24f + .25f * Pick();
                    var mask = masks[i];
                    mask.r = (byte)Mathf.Min(255, mask.r * (.86f + .37f * Pick()));
                    for (int step = 0; step <= 4; step++)
                    {
                        float t = step / 4f;
                        float arch = t * (1 - t) * 4;
                        var centre = flow * (t * reach) + side * (bend * arch + fan * t)
                            + n * (-.7f + lift * arch - t * t * reach * .04f);
                        int a = pos.Count;
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            var d = centre + (side + n * fan * .55f) * (sign * width * (1 - .96f*t));
                            pos.Add(bind.MultiplyPoint3x4(points[i] + d * scale));
                            mm.Add(comb[i] + d);
                            uv.Add(atlas[i] + new Vector2(sign * .00009f, .00015f * t));
                            norm.Add(bind.MultiplyVector(n).normalized);
                            colour.Add(mask);
                        }
                        if (step == 0) continue;
                        tri.Add(a-2); tri.Add(a); tri.Add(a-1);
                        tri.Add(a-1); tri.Add(a); tri.Add(a+1);
                    }
                }
            }
            if (pos.Count == 0) return;
            var fibres = paint.Keep(new Mesh { name = member.Id + " hair edges" });
            fibres.SetVertices(pos);
            fibres.SetNormals(norm);
            fibres.SetUVs(0, uv);
            fibres.SetUVs(1, mm);
            fibres.SetColors(colour);
            fibres.SetTriangles(tri, 0);
            fibres.RecalculateTangents();
            var go = new GameObject(fibres.name) { layer = skin.gameObject.layer };
            go.transform.SetParent(bone[head], false);
            go.AddComponent<MeshFilter>().sharedMesh = fibres;
            wisps = go.AddComponent<MeshRenderer>();
            wisps.sharedMaterial = skin.sharedMaterial;
            wisps.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wisps.enabled = false;
        }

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
