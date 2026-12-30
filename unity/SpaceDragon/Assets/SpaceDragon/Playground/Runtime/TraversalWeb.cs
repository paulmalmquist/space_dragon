using SpaceDragon.Traversal;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.Playground
{
    /// <summary>One blue braided tether for the yard, relay, Arena and wrist snare.</summary>
    internal sealed class TraversalWeb
    {
        const int Segments = 48;
        readonly WebCast cast = new WebCast();
        readonly Vector3[] path = new Vector3[Segments + 1], braid = new Vector3[Segments + 1];
        LineRenderer core, strand;
        Vector3 tip, previous, trail, radial;
        string anchor;
        float age;
        public float Extent => (float)cast.Reach;
        public float Sag => (float)cast.Slack;
        public bool Returning => cast.Visible && !cast.Holding;

        static void Paint(LineRenderer line, Color color, float width)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            line.SetPropertyBlock(block);
            line.widthMultiplier = 1;
            line.widthCurve = new AnimationCurve(new Keyframe(0, width * 1.1f),
                new Keyframe(.4f, width * .76f), new Keyframe(.95f, width * .73f), new Keyframe(1, width * 1.35f));
            line.positionCount = Segments + 1;
            line.numCapVertices = 3;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        void Bind(LineRenderer line)
        {
            core = line;
            strand = new GameObject("Web.filament").AddComponent<LineRenderer>();
            strand.transform.SetParent(line.transform, false);
            strand.gameObject.layer = line.gameObject.layer;
            strand.sharedMaterial = core.sharedMaterial;
            Paint(core, new Color(.085f, .56f, 1.75f), .027f);
            Paint(strand, new Color(.48f, 1.33f, 2.35f), .011f);
        }

        public void Clear()
        {
            if (core != null) core.enabled = false;
            if (strand != null) strand.enabled = false;
            cast.Reset();
            anchor = null;
        }

        public void Present(LineRenderer line, PersonAvatar actor, HeroState hero, Vector3 target,
            bool snare, float dt, bool snap)
        {
            Present(line, actor, hero, target, snare ? "#snare" : hero.tetherId, snare, dt, snap);
        }

        public void Present(LineRenderer line, PersonAvatar actor, HeroState hero, Vector3 target,
            string key, bool snare, float dt, bool snap)
        {
            if (line == null) return;
            if (snap || actor == null) Clear();
            bool held = actor != null && !string.IsNullOrEmpty(key);
            if (!held && !cast.Visible) { line.enabled = false; return; }
            if (core == null) Bind(line);
            var hand = actor.GripPosition;
            if (held && (!cast.Holding || anchor != key))
            {
                cast.Reset();
                anchor = key;
                age = 0;
                previous = hand;
                trail = Vector3.zero;
                radial = Vector3.right;
            }
            // When released the free end peels back from the last actual catch.
            if (held) tip = target;
            age += dt;
            var span = tip - hand;
            float distance = span.magnitude;
            var origin = new Vector3((float)hero.x, (float)(hero.y + TraversalTuning.Default.handHeight), (float)hero.z);
            cast.Step(held, dt, distance, snare ? 0 : hero.ropeLength - Vector3.Distance(origin, tip));
            if (!cast.Visible) { Clear(); return; }
            core.enabled = strand.enabled = true;
            var axis = distance < .0001f ? Vector3.up : span / distance;
            if (dt > .00001f)
            {
                Vector3 lag = Vector3.ProjectOnPlane((previous - hand) / dt, axis);
                trail = Vector3.Lerp(trail, Vector3.ClampMagnitude(lag * .035f, .5f), 1 - Mathf.Exp(-16 * dt));
            }
            previous = hand;
            // Transport the strand basis instead of flipping at vertical.
            radial = Vector3.ProjectOnPlane(radial, axis);
            if (radial.sqrMagnitude < .0001f)
                radial = Vector3.Cross(axis, Mathf.Abs(axis.y) > .8f ? Vector3.forward : Vector3.up);
            radial.Normalize();
            Vector3 across = Vector3.Cross(axis, radial);
            float reach = Extent, length = distance * reach;
            float slack = Mathf.Min(Sag, length * .18f);
            float flex = Mathf.Min(1, slack * 2 + (held ? .06f : .74f));
            Vector3 bow = Vector3.ProjectOnPlane(Vector3.down, axis) * slack + trail * flex;
            for (int i = 0; i <= Segments; i++)
            {
                float t = (float)i / Segments, u = t * reach;
                float knot = 4 * t * (1 - t);
                float wave = Mathf.Sin(8 * u - 37 * age) * .34f * slack;
                path[i] = hand + span * u + (bow + radial * wave) * knot;
                float twist = u * Mathf.Min(76, distance * 6.1f);
                float radius = Mathf.Min(1, length * 2) * (.012f + slack * .035f) * Mathf.Min(1, knot * 4);
                braid[i] = path[i] + radius * (radial * Mathf.Cos(twist) + across * Mathf.Sin(twist));
            }
            core.SetPositions(path);
            strand.SetPositions(braid);
        }
    }
}
