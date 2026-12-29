using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    /// <summary>Small things most scenes use: screens, panes, paths, pointing, cards in the air.</summary>
    internal abstract partial class StoryStage
    {
        protected static readonly Color Ice = new Color(.36f, .78f, 1), Gold = new Color(1, .62f, .20f), Ember = new Color(1, .16f, .06f), Violet = new Color(.70f, .42f, 1), Rose = new Color(1, .42f, .70f);

        protected sealed class Reel
        {
            private readonly byte[] data; private readonly int[] at, size; public readonly int fps; private int shown = -1;
            public int Count => at.Length;
            public Reel(string name)
            {
                data = StoryFiles.Bytes(name);
                int n = BitConverter.ToInt32(data, 4); fps = BitConverter.ToInt32(data, 8);
                at = new int[n]; size = new int[n]; int p = 12;
                for (int i = 0; i < n; i++) { size[i] = BitConverter.ToInt32(data, p); at[i] = p + 4; p += 4 + size[i]; }
            }
            public void Show(int frame, Texture2D on)
            {
                frame = Mathf.Clamp(frame, 0, at.Length - 1);
                if (frame == shown) return;
                shown = frame;
                var bytes = new byte[size[frame]]; Buffer.BlockCopy(data, at[frame], bytes, 0, bytes.Length);
                ImageConversion.LoadImage(on, bytes, false);
            }
            public void Again() => shown = -1;
        }

        protected Transform Thing(string name, Mesh mesh, params Material[] looks)
        {
            var thing = new GameObject(name); thing.transform.SetParent(stage, false);
            thing.AddComponent<MeshFilter>().sharedMesh = mesh; thing.AddComponent<MeshRenderer>().sharedMaterials = looks;
            return thing.transform;
        }

        /// <summary>A flat picture facing back along its own forward.</summary>
        protected MeshRenderer Pane(string name, Vector3 at, Vector2 size, Quaternion turn, Material look)
        {
            var mesh = paint.Keep(new Mesh { name = name });
            float x = size.x / 2, y = size.y / 2;
            mesh.vertices = new[] { new Vector3(-x, -y, 0), new Vector3(x, -y, 0), new Vector3(x, y, 0), new Vector3(-x, y, 0) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            var thing = Thing(name, mesh, look);
            thing.SetPositionAndRotation(at, turn);
            var renderer = thing.GetComponent<MeshRenderer>(); renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        protected void Smile(float much, params StoryRig[] who) { foreach (var one in who) one.Feel("smile", much); }

        protected static float Length(Vector3[] path) { float sum = 0; for (int i = 1; i < path.Length; i++) sum += (path[i] - path[i - 1]).magnitude; return sum; }

        protected static Vector3 Along(Vector3[] path, float far, out Vector3 way)
        {
            far = Mathf.Max(far, -3);
            if (far < 0) { way = (path[1] - path[0]).normalized; return path[0] + way * far; }
            for (int i = 1; i < path.Length; i++)
            {
                float d = (path[i] - path[i - 1]).magnitude;
                if (far <= d || i == path.Length - 1)
                {
                    // Round the corners by leaning toward the next stretch.
                    float t = Mathf.Min(far / d, 1); var a = (path[i] - path[i - 1]).normalized;
                    var before = i > 1 ? (path[i - 1] - path[i - 2]).normalized : a; var next = i < path.Length - 1 ? (path[i + 1] - path[i]).normalized : a;
                    way = Vector3.Slerp((before + a).normalized, (a + next).normalized, Ease(t)).normalized;
                    return Vector3.Lerp(path[i - 1], path[i], t);
                }
                far -= d;
            }
            way = Vector3.forward; return path[path.Length - 1];
        }

        /// <summary>Walks toward a moving place, with feet that match.</summary>
        protected void Follow(StoryRig who, Vector3 place, Vector3 along, float pace, float most = 2.6f)
        {
            var need = place - who.root.position; need.y = 0;
            var go = along * pace + need * 3.2f;
            if (pace < .05f && need.magnitude < .07f) go = Vector3.zero;
            who.Move(Vector3.ClampMagnitude(go, most), step, false);
            if (StoryMoves.EasyTurns)
            {
                // Looks where it's going, and along the path again once it's nearly there.
                float path = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, way = Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg;
                // Nobody turns their back, or spins round, with a hand in theirs. They step across.
                bool together = StoryMoves.HeldThings && Holding(who); float aside = Mathf.DeltaAngle(path, way);
                float turn = path + (together ? Mathf.Clamp(aside, -60, 60) : aside) * Ease(Mathf.InverseLerp(.25f, .75f, go.magnitude));
                who.Face(Quaternion.Euler(0, turn, 0) * Vector3.forward, step, together ? 160 : 240);
                return;
            }
            var face = go.magnitude > .25f ? Vector3.Slerp(along, go.normalized, .35f) : along;
            who.Face(face, step, 240);
        }

        protected void Stand(StoryRig who, Vector3 where, Vector3 toward)
        {
            var way = toward - where;
            Put(who, where.x, where.z, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }

        protected readonly Dictionary<StoryRig, Action> pointing = new Dictionary<StoryRig, Action>();

        protected void Point(StoryRig who, Func<Vector3> at, bool left = false)
        {
            StopPointing(who);
            Action hold = () =>
            {
                var arm = left ? who.left : who.right; var shoulder = who.Bone(left ? "L UpperArm" : "R UpperArm").position; var way = (at() - shoulder).normalized;
                arm.To(shoulder + way * who.height * .285f); arm.hand = who.HandTurn(left, way, Vector3.down); arm.gripGoal = 0; arm.speed = 4;
            };
            pointing[who] = hold; after.Add(hold);
        }

        protected void StopPointing(StoryRig who)
        {
            if (!pointing.TryGetValue(who, out var old)) return;
            after.Remove(old); pointing.Remove(who); who.left.Rest(); who.right.Rest();
        }

        protected Transform Card(string picture)
        {
            // A rounded picture in the air, a little larger than a real one.
            const float w = .25f, h = .3125f, r = .030f; const int n = 6;
            var v = new List<Vector3> { Vector3.zero }; var u = new List<Vector2> { new Vector2(.5f, .5f) }; var f = new List<int>();
            foreach (var (cx, cy, a0) in new[] { (w / 2 - r, h / 2 - r, 0f), (-w / 2 + r, h / 2 - r, 90f), (-w / 2 + r, -h / 2 + r, 180f), (w / 2 - r, -h / 2 + r, 270f) })
                for (int i = 0; i <= n; i++) { float a = (a0 + 90f * i / n) * Mathf.Deg2Rad; var p = new Vector3(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a), 0); v.Add(p); u.Add(new Vector2(.5f + p.x / w, .5f + p.y / h)); }
            int k = v.Count - 1;
            for (int i = 0; i < k; i++) { f.AddRange(new[] { 0, 1 + (i + 1) % k, 1 + i }); f.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % k }); }
            var mesh = paint.Keep(new Mesh { name = picture }); mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(f, 0); mesh.RecalculateBounds();
            var normals = new Vector3[v.Count]; for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.back; mesh.normals = normals;
            var card = Thing("Story." + picture, mesh, paint.Lit(picture, Color.black, Color.white * .95f, .2f, 0, null, StoryFiles.Picture(picture)));
            card.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            card.gameObject.SetActive(false);
            return card;
        }

        protected void ShowCard(Transform card, float much, Vector3 at)
        {
            card.gameObject.SetActive(much > .01f);
            if (much <= .01f) return;
            float pop = 1 + .18f * Mathf.Sin(Mathf.Clamp01(much) * Mathf.PI) * (much < 1 ? 1 : 0);
            card.localScale = Vector3.one * (Ease(much) * pop);
            card.SetPositionAndRotation(at + Vector3.up * .012f * Mathf.Sin((float)clock * 1.7f + at.x), Quaternion.LookRotation(at - lens.transform.position) * Quaternion.Euler(0, 6 * Mathf.Sin((float)clock * 1.1f), 0));
            fx.Glow(card.position + (card.position - lens.transform.position).normalized * .03f, .24f * much, Ice * .22f);
        }

        /// <summary>A smooth way through the air, measured in metres.</summary>
        protected sealed class Way
        {
            private readonly Vector3[] p; private readonly float[] far; private const int Fine = 24;
            public float Total => far[far.Length - 1];
            public Way(params Vector3[] points)
            {
                p = points; far = new float[(p.Length - 1) * Fine + 1];
                var last = p[0];
                for (int i = 1; i < far.Length; i++) { var now = Raw(i / (float)Fine); far[i] = far[i - 1] + (now - last).magnitude; last = now; }
            }
            private Vector3 Raw(float t)
            {
                int i = Mathf.Clamp((int)t, 0, p.Length - 2); float u = t - i;
                Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
                return .5f * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * (u * u) + (3 * b - a - 3 * c + d) * (u * u * u));
            }
            public Vector3 At(float s)
            {
                s = Mathf.Clamp(s, 0, Total);
                int low = 0, high = far.Length - 1;
                while (high - low > 1) { int mid = (low + high) / 2; if (far[mid] <= s) low = mid; else high = mid; }
                return Raw((low + (s - far[low]) / Mathf.Max(1e-4f, far[high] - far[low])) / Fine);
            }
            public Vector3 Toward(float s) => (At(s + 2.5f) - At(s - 2.5f)).normalized;
            public float Point(int i) => far[Mathf.Min(i * Fine, far.Length - 1)];
        }

        protected MeshRenderer Sheet(string name, List<Vector3> v, List<int> f, Material look_, out Mesh mesh)
        {
            mesh = paint.Keep(new Mesh { name = name }); mesh.SetVertices(v); mesh.SetTriangles(f, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (mesh.normals[0].y < 0) { var t = mesh.triangles; for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); mesh.triangles = t; mesh.RecalculateNormals(); }
            var pane = Thing(name, mesh, look_).GetComponent<MeshRenderer>(); pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return pane;
        }

        // Looking toward the yard, screen right is -Z. Keep the glass, rings,
        // prompt, gaze and remote on one frame of reference.
        protected static readonly Vector3 Screen0 = new Vector3(-.835f, 1.44f, 1.96f);
        protected static readonly Quaternion ScreenTurn = Quaternion.Euler(0, 90, 0);
        protected static Vector3 OnScreen(float u, float v) =>
            Screen0 + ScreenTurn * new Vector3((u - .5f) * 1.2f, (v - .5f) * .69f, -.006f);

        // ---- who gets light from where -----------------------------------------------------

        /// <summary>Things that move take light from the scene's own lamps. A finished room already has its light painted on.</summary>
        protected static void Lit(Transform all, params StorySet[] inside)
        {
            Layer(all, StoryLook.Actors);
            foreach (var set in inside) Layer(set.root, Indoors);
        }
        /// <summary>Places outdoors, where the moon or the sun is live.</summary>
        protected static void Unlit(params StorySet[] outside) { foreach (var set in outside) Layer(set.root, 0); }
        protected static void Layer(Transform all, int layer) { foreach (var part in all.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer; }
        protected bool shadows;                    // once the places are up, shots choose how far shadows reach

        // Flying in a line. Hands need to know, because arms stretch out in the air.
        protected bool flying; protected Vector3 flockWay = Vector3.forward; protected float flockTilt;
    }
}
