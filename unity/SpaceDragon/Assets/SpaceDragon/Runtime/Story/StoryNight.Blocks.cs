using System;
using System.Collections;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Lyla's tower. A block she moves is in her hand the whole way: the hand goes to it and closes, the block rides
    /// wherever the hand really is, and it is let go in its place. Her arm is only 26 centimetres long, so the rest of
    /// her helps: she leans over to the pile, and gets up on her legs as the tower grows past her shoulders.
    /// tools/unity/walk-meter measures the space between her skin and the block (TouchTests).
    /// </summary>
    internal sealed partial class StoryNight
    {
        /// <summary>Where she crouches: an arm's length from the tower.</summary>
        private static readonly Vector2 Builder = new Vector2(-3.444f, -.437f);
        /// <summary>
        /// Her pile, seen from her: beside her on the right. The ones in front go first, because later the tower is in the
        /// way of her head there. The last two are never used.
        /// </summary>
        private static readonly Vector2[] Pile =
        {
            new Vector2(.310f, .180f), new Vector2(.225f, .125f), new Vector2(.325f, .080f), new Vector2(.235f, .025f), new Vector2(.330f, -.025f),
            new Vector2(.225f, -.080f), new Vector2(.320f, -.130f), new Vector2(.425f, .130f), new Vector2(.430f, .020f)
        };

        private Vector3 PileSpot(int spot)
        {
            var at = lyla.root.TransformPoint(new Vector3(Pile[spot].x, 0, Pile[spot].y));
            return new Vector3(at.x, .097f + Cube / 2, at.z);
        }

        /// <summary>
        /// How her hand sits on a block, worked out on her skin: the palm on top, the fingertips down over the far edge and the
        /// thumb down one side. `way` is the way her fingers point, along one of the block's sides.
        /// </summary>
        private void Grip(Vector3 block, Vector3 way, out Vector3 wrist, out Quaternion hand)
        {
            float down = Mathf.Sin(20 * Mathf.Deg2Rad), flat = Mathf.Cos(20 * Mathf.Deg2Rad);
            Vector3 fingers = way * flat + Vector3.down * down, palm = Vector3.down * flat - way * down, thumb = new Vector3(-way.z, 0, way.x);
            hand = lyla.HandTurn(false, fingers, palm);
            wrist = block - fingers * .030f - palm * .052f + thumb * .020f;
        }

        /// <summary>The side of an upright block that faces most nearly this way.</summary>
        private static Vector3 Side(Quaternion block, Vector3 way)
        {
            var best = Vector3.zero; float most = -1;
            foreach (var axis in new[] { block * Vector3.right, block * Vector3.up, block * Vector3.forward })
            {
                if (Mathf.Abs(axis.y) > .5f) continue;
                var flat = new Vector3(axis.x, 0, axis.z).normalized; float along = Vector3.Dot(flat, way);
                if (Mathf.Abs(along) > most) { most = Mathf.Abs(along); best = along < 0 ? -flat : flat; }
            }
            return best;
        }

        private Vector3 crouched;                 // her right shoulder, seen from her feet, when she sits still
        private bool handThere;
        private const float Pace = .85f;          // metres a second at the most, her hand and her body together

        /// <summary>
        /// What the rest of her does for a hand that has to be here: her shoulders turn that way, she gets up on her legs for
        /// what is high, and leans over for what is low or far, no further than she needs.
        /// </summary>
        private void Lend(Vector3 wrist, out Vector3 hips, out Vector3 back)
        {
            const float arm = .2455f;             // as far as her arm goes with a little bend left in it
            var to = lyla.root.InverseTransformPoint(wrist);
            float up = Mathf.Clamp(to.y - .36f, 0, .30f); to.y -= up;
            float round = Mathf.Clamp((Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - 25) * .55f, -12, 38);
            float straight = Mathf.Atan2(to.x - crouched.x + .02f, to.z - crouched.z), least = 50; var best = Vector2.zero;
            for (int turn = -4; turn <= 4; turn++)
            {
                var way = new Vector2(Mathf.Sin(straight + turn * .17f), Mathf.Cos(straight + turn * .17f));
                float low = 0, high = 50;
                for (int i = 0; i < 9; i++)
                {
                    float half = (low + high) / 2;
                    if ((to - Shift(half, way) - Shoulder(half * way, round)).magnitude > arm) low = half; else high = half;
                }
                if (high < least - .05f) { least = high; best = way; }
            }
            if (least < .2f) least = 0;
            hips = Shift(least, best) + Vector3.up * up; back = new Vector3(least * best.y, round, -least * best.x);
        }

        /// <summary>Leaning over takes some of her weight along.</summary>
        private static Vector3 Shift(float lean, Vector2 way) => new Vector3(way.x, 0, way.y) * (.075f * Mathf.Min(1, lean / 32));

        /// <summary>Where her right shoulder is when her back bends over and turns by this much: a third of it at each of three joints.</summary>
        private Vector3 Shoulder(Vector2 over, float round)
        {
            var part = Quaternion.Euler(over.y / 3, round / 3, -over.x / 3);
            Vector3 a = new Vector3(.016f, .202f, -.036f), b = new Vector3(.017f, .267f, -.035f), c = new Vector3(.018f, .329f, -.020f);
            return a + part * (b - a + part * (c - b + part * (crouched - c)));
        }

        /// <summary>
        /// Her other hand stays on her knee, the way it lies there when she sits still. As she gets up it slides up her
        /// thigh, because her arm isn't long enough for the knee any more.
        /// </summary>
        private void Lean()
        {
            Transform thigh = lyla.Bone("L Thigh"), palm = lyla.Bone("L Hand"); var knee = lyla.Bone("L Calf").position;
            if (!leaning) { leaning = true; onThigh = thigh.InverseTransformPoint(palm.position); onThighTurn = Quaternion.Inverse(thigh.rotation) * palm.rotation; }
            Vector3 place = thigh.TransformPoint(onThigh), shoulder = lyla.Bone("L UpperArm").position, up = (thigh.position - knee).normalized, off = place - shoulder;
            float over = off.sqrMagnitude - .238f * .238f, along = Vector3.Dot(off, up);
            if (over > 0) place += up * Mathf.Clamp(-along - Mathf.Sqrt(Mathf.Max(along * along - over, 0)), 0, .10f);
            lyla.left.To(place); lyla.left.hand = thigh.rotation * onThighTurn; lyla.left.speed = 4;
        }
        private bool leaning; private Vector3 onThigh; private Quaternion onThighTurn;

        /// <summary>Her elbow stays up and out, so her arm goes over the blocks and not through them.</summary>
        private void Elbow() => lyla.right.pole = lyla.root.rotation * new Vector3(1, .35f, -.35f);

        /// <summary>From here to there along a curve, gathering speed and slowing down like a hand does.</summary>
        private IEnumerator Along(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float top, Action<float, Vector3> each)
        {
            const int parts = 24;
            const float push = 4.5f;
            Vector3 At(float s) { float r = 1 - s; return a * (r * r * r) + b * (3 * r * r * s) + c * (3 * r * s * s) + d * (s * s * s); }
            var far = new float[parts + 1];
            for (int i = 1; i <= parts; i++) far[i] = far[i - 1] + (At((float)i / parts) - At((float)(i - 1) / parts)).magnitude;
            float length = far[parts], ramp = 1.5f * top / push;
            if (length < top * ramp) { top = Mathf.Sqrt(length * push / 1.5f); ramp = 1.5f * top / push; }
            float whole = length / top + ramp;
            // How far a smooth start of this length has come.
            float Start(float t) { float s = Mathf.Clamp01(t / ramp); return top * ramp * (s * s * s - .5f * s * s * s * s); }
            for (float t = step; ; t += step)
            {
                t = Mathf.Min(t, whole);
                float gone = t < ramp ? Start(t) : t > whole - ramp ? length - Start(whole - t) : top * (t - ramp / 2);
                int i = 1; while (i < parts && far[i] < gone) i++;
                float s = (i - 1 + Mathf.Clamp01((gone - far[i - 1]) / Mathf.Max(far[i] - far[i - 1], 1e-6f))) / parts;
                each(gone / Mathf.Max(length, 1e-6f), At(s));
                if (t >= whole) yield break;
                yield return null;
            }
        }

        private static Vector3 Flat(Vector3 way) { way.y = 0; return way; }
        /// <summary>Her right hand is where it was sent, and turned that way.</summary>
        private bool Arrived
        {
            get { var palm = lyla.Bone("R Hand"); return (palm.position - lyla.right.target).magnitude < .004f && Quaternion.Angle(palm.rotation, lyla.right.hand ?? palm.rotation) < 2; }
        }

        /// <summary>The way her fingers point when she picks this one up: from her shoulder, and a little ahead.</summary>
        private Vector3 Reaching(Transform block) => Side(block.rotation, (Flat(block.position - lyla.root.TransformPoint(crouched)) + lyla.root.forward * .12f).normalized);

        /// <summary>Her hand goes to the next block, over the top of whatever is in between, and opens on the way.</summary>
        private IEnumerator Fetching(int k)
        {
            handThere = false;
            var palm = lyla.Bone("R Hand"); var block = cubes[k];
            Grip(block.position, Reaching(block), out var wrist, out var hand);
            var from = lyla.right.goal > 0 ? lyla.right.target : palm.position; var turn = lyla.right.hand ?? palm.rotation;
            Vector3 hips = lyla.hipOffset, back = lyla.lean; Lend(wrist, out var hipsThere, out var backThere);
            lyla.right.speed = 6; lyla.right.gripGoal = 0; lyla.right.brisk = 1.35f;
            // Straight up first, until her fingertips are clear of the tower.
            yield return Along(from, from + Vector3.up * (from.y > wrist.y + .05f ? .17f : .09f), wrist + Vector3.up * .10f, wrist, Pace, (e, p) =>
            {
                Elbow();
                float s = Ease(e);
                lyla.right.To(p); lyla.right.hand = Quaternion.Slerp(turn, hand, Ease(Mathf.InverseLerp(.12f, 1, e)));
                lyla.hipOffset = Vector3.Lerp(hips, hipsThere, s); lyla.lean = Vector3.Lerp(back, backThere, s);
            });
            for (float t = 0; t < .5f && !Arrived; t += step) yield return null;
            lyla.right.gripGoal = .2f;
            handThere = true;
        }

        /// <summary>One number, one block, held all the way.</summary>
        private IEnumerator OneBlockHeld(int n)
        {
            int k = built;
            var block = cubes[k];
            var from = block.position; var turn = block.rotation;
            bool said = false;
            pressed = false;
            var mine = Ask("space", () => Top(k) + Vector3.up * .16f);
            if (n == 10) { crouched = lyla.root.InverseTransformPoint(lyla.Bone("R UpperArm").position); leaning = false; after.Add(Lean); Send(lyla, Fetching(k)); }
            Watch(lyla, () => block.position);
            float limit = n == 10 ? 6 : 1.9f;
            while (!Press && mine.age < limit)
            {
                if (n == 10 && mine.age > 4.2f && !said) { said = true; Talk("h01"); }
                yield return null;
            }
            Asked();
            float whole = Mathf.Max(1.17f, 2.02f - mine.age); double since = clock;
            // Her hand is nearly always there by now. Whatever happens to it, the count goes on.
            for (float t = 0; t < 2.5f && !handThere; t += step) yield return null;
            if (!handThere) errand[lyla].Stop();
            var palm = lyla.Bone("R Hand");
            Vector3 way = Reaching(block), last = Side(Set(k), Flat(Top(k) - lyla.root.position).normalized);
            float round = Vector3.SignedAngle(way, last, Vector3.up);
            // The block, seen from the hand that holds it.
            Grip(from, way, out var wrist, out var hand); Grip(Top(k), last, out var end, out _);
            Vector3 hips = lyla.hipOffset, back = lyla.lean; Lend(end, out var hipsThere, out var backThere);
            var seat = Quaternion.Inverse(hand) * (from - wrist); var seatTurn = Quaternion.Inverse(hand) * turn;
            Vector3 at = from; Quaternion turned = turn; float held = 0;
            Action ride = () =>
            {
                float much = Mathf.SmoothStep(0, 1, held);
                block.SetPositionAndRotation(Vector3.Lerp(at, palm.position + palm.rotation * seat, much), Quaternion.Slerp(turned, palm.rotation * seatTurn, much));
            };
            after.Add(ride);
            var top = Top(k);
            // Up beside her, not through her: a little away from her on the way.
            var past = Flat(from - lyla.root.position).normalized * (.10f * Mathf.InverseLerp(.2f, .6f, top.y - from.y));
            yield return Along(from, from + past + Vector3.up * (.08f + .45f * (top.y - from.y)), top + Vector3.up * .10f, top, Pace, (e, p) =>
            {
                float s = Ease(e), spun = round * s; Elbow();
                at = p; turned = Quaternion.AngleAxis(spun, Vector3.up) * turn;
                Grip(p, Quaternion.AngleAxis(spun, Vector3.up) * way, out var there, out var facing);
                lyla.right.To(there); lyla.right.hand = facing;
                lyla.hipOffset = Vector3.Lerp(hips, hipsThere, s); lyla.lean = Vector3.Lerp(back, backThere, s);
                held = Mathf.Min(1, e / .06f);
            });
            // It's let go when her hand is really there, and settles the last few millimetres.
            for (float t = 0; t < .35f && !Arrived; t += step) yield return null;
            for (float t = 0; t < .07f; t += step) { held = 1 - t / .07f; yield return null; }
            after.Remove(ride);
            block.SetPositionAndRotation(top, Quaternion.AngleAxis(round, Vector3.up) * turn);
            built++;
            voice.Play("block" + k % 4, .8f, 1 + .03f * (k - 3));
            fx.Burst(Top(k) - Vector3.up * Cube * .5f, 6, new Color(.35f, .26f, .12f), .35f, .006f, .5f, .4f);
            Talk(n % 3 == 0 ? "y7b" : n % 2 == 0 ? "y7a" : "y7c", .95f);
            lyla.Feel("smile", .9f);
            // Her hand opens and is off to the next one before she's asked.
            Send(lyla, n > 4 ? Fetching(k + 1) : Resting());
            float rest = Mathf.Max(.12f, whole - (float)(clock - since));
            yield return Wait(rest);
        }

        /// <summary>That was the last one. Her hand comes off the top and round the side, and she sits back down.</summary>
        private IEnumerator Resting()
        {
            lyla.right.gripGoal = 0;
            Vector3 up = lyla.hipOffset, over = lyla.lean, from = lyla.right.target;
            var side = lyla.root.TransformPoint(new Vector3(.27f, .40f, .08f)); var turn = lyla.right.hand ?? lyla.Bone("R Hand").rotation;
            Grip(side, Flat(lyla.root.forward + lyla.root.right).normalized, out var wrist, out var hand);
            yield return Along(from, from + Vector3.up * .12f, wrist + Vector3.up * .16f, wrist, Pace, (e, p) =>
            {
                float s = Ease(e), down = 1 - Ease(Mathf.InverseLerp(.35f, 1, e)); Elbow();
                lyla.right.To(p); lyla.right.hand = Quaternion.Slerp(turn, hand, s); lyla.hipOffset = up * down; lyla.lean = over * down;
            });
            lyla.right.Rest(); lyla.right.pole = Vector3.zero;
            after.Remove(Lean); lyla.left.Rest();
        }
    }
}
