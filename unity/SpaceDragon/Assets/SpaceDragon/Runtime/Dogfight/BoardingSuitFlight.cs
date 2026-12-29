using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.Dogfight
{
    public sealed partial class BoardingSuitFigure
    {
        readonly Quaternion[] travelFrom;
        float headLift, railHold;
        public Quaternion HelmetRotation { get; private set; } = Quaternion.identity;
        // The workshop skeleton has -X along the fingers and -Z out through the palm.
        public Vector3 TetherAnchor => HandPoint(handR);
        public Vector3 LeftGrip => HandPoint(handL);
        Vector3 RailCentre => Vector3.left * (.034f * height) + Vector3.back * (.024f + .014f * height);
        Vector3 HandPoint(Transform hand) =>
            hand.TransformPoint(Vector3.Lerp(Vector3.left * (.044f * height), RailCentre, railHold));

        // The thumb opposes the curled fingers. Leave its authored pose intact.
        readonly System.Collections.Generic.List<int> knuckles = new System.Collections.Generic.List<int>(24);
        void FindKnuckles(string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                int start = names[i].IndexOf(" Finger", System.StringComparison.Ordinal);
                if (start >= 0 && names[i].Length > start + 7 && names[i][start + 7] != '0') knuckles.Add(i);
            }
        }

        // Root pitch and bank come from the flight presentation. In the prone
        // pose local up points along the run and local forward is chest-down.
        // The skeleton still glides head first with the engines at idle.
        void PoseTravel(float prone, float thrust, float brake, float yank, float bank, float cradle,
            float extension, float overhead, float deck, bool reduced)
        {
            float total = Mathf.Clamp01(prone + cradle);
            float blend = total * (1 - overhead);
            if (blend <= 0) return;
            float catchRail = cradle / total;
            float reach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, 1, extension));
            railHold = reach * blend * catchRail;
            headLift = (1 - catchRail) * blend * (1 - deck);
            if (blend < 1 || deck > 0)
                for (int i = 0; i < bone.Length; i++)
                {
                    travelFrom[i] = bone[i].localRotation;
                    bone[i].localRotation = rest[i];
                }

            // Arc the upper back and let the helmet lead into the turn. Keep
            // the visor up even when the thrust line runs nearly horizontal.
            Vector3 up = root.up, ahead = root.forward;
            Quaternion frame = root.rotation;
            float flight = 1 - catchRail;
            float load = reduced ? .45f * yank : yank;
            Vector3 body = root.parent == null ? Vector3.up : root.parent.localRotation * Vector3.up;
            float pitch = Mathf.Asin(Mathf.Clamp(body.z, 0, 1)) * Mathf.Rad2Deg;
            HelmetRotation = frame * Quaternion.Euler(-headLift * Mathf.Max(0, pitch - 5), bank * headLift * 9, 0);
            spine2.rotation = frame * Quaternion.Euler(-flight * (9 + 4 * brake), 0, flight * (5 + load * 9))
                * Quaternion.Inverse(frame) * spine2.rotation;

            for (int s = 0; s < 2; s++)
            {
                bool lead = s == 1;
                float sign = lead ? 1 : -1;
                Vector3 outward = root.right * sign;
                Transform upper = lead ? upperR : upperL, fore = lead ? foreR : foreL, hand = lead ? handR : handL;
                Transform thigh = lead ? thighR : thighL, calf = lead ? calfR : calfL, foot = lead ? footR : footL;
                // Right arm reaches past the visor. The line straightens this
                // elbow and pulls the shoulder ahead while the free arm trails.
                Vector3 arm = lead ? up * .95f + outward * (.60f - load * .22f) + ahead * .12f
                    : -up * .9f + outward * (.46f + load * .28f - bank * .15f) - ahead * .16f;
                arm = Vector3.Lerp(arm, outward * .88f + ahead * .46f + up * .12f, brake);
                arm = Vector3.Lerp(arm, up * .76f + ahead * .38f + outward * .57f, catchRail);
                float elbow = Mathf.Lerp(lead ? 20 - 16 * load : 21 + 7 * bank, 54, brake);
                Vector3 bend = lead ? ahead * .3f - outward : ahead;
                bend = Vector3.Lerp(bend, up, brake);
                bend = Vector3.Lerp(bend, up - outward * .55f, catchRail);
                Aim(upper, fore, arm);
                Bend(fore, hand, (fore.position - upper.position).normalized, bend, Mathf.Lerp(elbow, 34, catchRail));
                Vector3 fingers = (hand.position - fore.position).normalized;
                // Roll outboard to clear the suit. On the reach arm the wrist
                // flexes the opposite way to the trailing one to fire aft.
                Vector3 cue = ahead * .55f + outward * .84f;
                cue = Vector3.Lerp(cue, ahead - outward * 1.2f, brake);
                cue = Vector3.Lerp(cue, ahead - outward * .92f, catchRail);
                Vector3 palm = Vector3.ProjectOnPlane(cue, fingers).normalized;
                Quaternion twist = Quaternion.FromToRotation(Vector3.ProjectOnPlane(-hand.forward, fingers), palm);
                fore.rotation = Quaternion.Slerp(Quaternion.identity, twist, .65f) * fore.rotation;
                float bendBack = Mathf.Lerp(lead ? -52 : 55, 58, brake) * flight * Mathf.Deg2Rad;
                Vector3 normal = palm * Mathf.Cos(bendBack) + fingers * Mathf.Sin(bendBack);
                hand.rotation = Quaternion.LookRotation(-normal, Vector3.Cross(palm, fingers));
                if (catchRail > 0) CatchGrip(upper, fore, hand, outward, catchRail, reach);

                // Staggered, slightly bent legs in a coast, straighter under
                // power, then fold both knees to clear the receiving collar.
                float tuck = (lead ? .02f : .17f) * (1 - thrust) + .34f * brake;
                Vector3 leg = -up + ahead * tuck + outward * (.055f + .13f * brake + sign * bank * .04f);
                leg = Vector3.Lerp(leg, -up * .84f + ahead * (.65f + .16f * sign) + outward * .14f, catchRail);
                float knee = 6 + (lead ? 4 : 17) * (1 - thrust) + 27 * brake + 8 * load;
                Aim(thigh, calf, leg);
                Bend(calf, foot, (calf.position - thigh.position).normalized, -ahead, Mathf.Lerp(knee, 72, catchRail));
                Vector3 toes = ahead + outward * .13f - up * (.25f * flight);
                foot.rotation = Quaternion.LookRotation(-toes, Vector3.Cross(-toes, up));
            }
            float squeeze = catchRail * reach + flight * load * .45f;
            if (squeeze > 0)
                foreach (int i in knuckles) bone[i].localRotation *= Quaternion.Euler(0, -36 * squeeze, 0);
            if (blend < 1)
                for (int i = 0; i < bone.Length; i++)
                    bone[i].localRotation = Quaternion.Slerp(travelFrom[i], bone[i].localRotation, blend);
            ShowExhaust(thrust * (1 - brake), brake, bank, reduced);
        }

        // Hips are .48 suit heights under the full-extension bars. Tuck both
        // arms in front of the chest as the cylinders retract into the sill.
        void CatchGrip(Transform upper, Transform fore, Transform hand, Vector3 outward, float weight, float reach)
        {
            Quaternion a = upper.localRotation, b = fore.localRotation, c = hand.localRotation;
            Vector3 up = root.up, ahead = root.forward;
            Quaternion glove = Quaternion.LookRotation(outward, Vector3.Cross(up, outward));
            Vector3 centre = pelvis.position + up * (.48f * height) + outward * BoardingHatch.GripHalfWidth(height);
            Vector3 folded = pelvis.position + (up * .21f + outward * .11f + ahead * .15f) * height;
            Vector3 wrist = Vector3.Lerp(folded, centre - glove * RailCentre, reach);
            Reach(upper, fore, hand, wrist, outward - up * 1.5f + ahead * .35f, glove);
            upper.localRotation = Quaternion.Slerp(a, upper.localRotation, weight);
            fore.localRotation = Quaternion.Slerp(b, fore.localRotation, weight);
            hand.localRotation = Quaternion.Slerp(c, hand.localRotation, weight);
        }

        // Four nozzles in one dynamic mesh. Two draws for the luminous cores
        // and softer envelopes, using the retained wing engine's UV falloff.
        const int Sides = 10, Rings = 7, Jets = 4, LayerSize = Jets * Rings * Sides;
        MeshRenderer exhaustRenderer;
        Mesh exhaust;
        Vector3[] plume;
        Vector2[] circle;

        void CreateExhaust()
        {
            var shader = Shader.Find(WingPropulsion.ExhaustShader);
            if (shader == null) return;
            var material = Own(new Material(shader) { name = "Suit exhaust sheath" });
            material.SetColor("_Tint", new Color(.035f, .52f, 1.85f, .44f));
            var core = Own(new Material(shader) { name = "Suit nozzle core" });
            core.SetColor("_Tint", new Color(1.1f, 1.85f, 2.1f, .75f));
            exhaust = Own(new Mesh { name = "Boot and palm jets" });
            exhaust.MarkDynamic();
            plume = new Vector3[LayerSize * 2];
            circle = new Vector2[Sides];
            var uv = new Vector2[plume.Length];
            var indices = new int[Jets * (Rings - 1) * Sides * 6];
            int next = 0;
            for (int k = 0; k < Sides; k++)
            {
                float angle = k * (2 * Mathf.PI / Sides);
                circle[k] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (int j = 0; j < Jets; j++)
                    for (int r = 0; r < Rings; r++)
                    {
                        int a = (j * Rings + r) * Sides + k;
                        float fade = r <= 1 ? 0 : (r - 1) / (Rings - 2f);
                        uv[a] = new Vector2(0, fade);
                        uv[a + LayerSize] = new Vector2(0, fade * fade);
                        if (r == Rings - 1) continue;
                        int b = k + 1 == Sides ? a - k : a + 1;
                        indices[next++] = a; indices[next++] = b; indices[next++] = a + Sides;
                        indices[next++] = b; indices[next++] = b + Sides; indices[next++] = a + Sides;
                    }
            }
            exhaust.vertices = plume;
            exhaust.uv = uv;
            exhaust.subMeshCount = 2;
            exhaust.SetTriangles(indices, 0);
            exhaust.SetTriangles(indices, 1, true, LayerSize);
            var body = new GameObject("Suit propulsion");
            body.transform.SetParent(root, false);
            body.AddComponent<MeshFilter>().sharedMesh = exhaust;
            exhaustRenderer = body.AddComponent<MeshRenderer>();
            exhaustRenderer.sharedMaterials = new[] { material, core };
            exhaustRenderer.shadowCastingMode = ShadowCastingMode.Off;
            exhaustRenderer.receiveShadows = false;
            exhaustRenderer.enabled = false;
        }

        void ShowExhaust(float thrust, float brake, float bank, bool reduced)
        {
            if (exhaustRenderer == null) return;
            bool burning = headLift > .025f;
            exhaustRenderer.enabled = burning;
            if (!burning) return;
            // A short ion glow remains on the ports in a coast. Power extends
            // the boot plumes, braking puts the longer exhaust on the palms.
            float pulse = reduced ? 1 : 1 + .045f * Mathf.Sin(time * 19) + .025f * Mathf.Sin(time * 31);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float steer = -side * bank;
                Transform boot = i == 0 ? footL : footR, palm = i == 0 ? handL : handR;
                Vector3 sole = boot.position - (boot.right * .064f + boot.forward * .025f) * height;
                Vector3 reaction = -root.up + root.right * (bank * .17f + side * .055f) + root.forward * .12f;
                float bootPower = (.27f + .73f * thrust) * (1 - .23f * steer) * (1 - .44f * brake);
                float palmPower = .35f + .45f * thrust + .65f * brake + .29f * Mathf.Max(0, steer);
                Jet(i, sole, reaction, .049f, .51f * pulse, bootPower);
                Vector3 port = (i == 0 ? LeftGrip : TetherAnchor) - palm.forward * (.016f * height);
                Jet(i + 2, port, -palm.forward, .035f, .37f * pulse, palmPower);
            }
            exhaust.vertices = plume;
        }

        void Jet(int index, Vector3 origin, Vector3 axis, float radius, float length, float intensity)
        {
            float force = Mathf.Clamp01(intensity * headLift);
            Vector3 start = root.InverseTransformPoint(origin);
            Vector3 flow = root.InverseTransformDirection(axis).normalized;
            Vector3 across = Vector3.Cross(flow, Mathf.Abs(flow.x) < .8f ? Vector3.right : Vector3.up).normalized;
            Vector3 around = Vector3.Cross(flow, across);
            radius *= height * Mathf.Sqrt(force);
            length *= height * force;
            for (int i = 0; i < Sides; i++)
            {
                Vector3 ray = radius * (across * circle[i].x + around * circle[i].y);
                int k = index * Rings * Sides + i;
                // The two coaxial shells narrow, flare and taper continuously
                // from the same port. The hot stream ends inside the blue gas.
                for (int layer = 0; layer < 2; layer++, k += LayerSize)
                {
                    Vector3 axisLength = flow * (layer == 0 ? length : length * .65f);
                    Vector3 rim = layer == 0 ? ray : ray * .54f;
                    plume[k] = start;
                    plume[k + Sides] = start + rim * .72f;
                    plume[k + 2 * Sides] = start + axisLength * .10f + rim;
                    plume[k + 3 * Sides] = start + axisLength * .29f + rim * .58f;
                    plume[k + 4 * Sides] = start + axisLength * .42f + rim * .73f;
                    plume[k + 5 * Sides] = start + axisLength * .69f + rim * .36f;
                    plume[k + 6 * Sides] = start + axisLength;
                }
            }
        }
    }
}
