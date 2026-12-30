using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryRig
    {
        // The portrait chart stays in eye-relative millimetres through expressions.
        // Remap only the skin's baked occlusion. Keep hair, eyes and clothes intact.
        private static void GradePortrait(Mesh head)
        {
            var chart = new System.Collections.Generic.List<Vector3>(head.vertexCount);
            head.GetUVs(1, chart);
            var masks = head.colors32;
            if (chart.Count != head.vertexCount || masks.Length != chart.Count) return;
            for (int i = 0; i < masks.Length; i++)
            {
                var q = chart[i];
                var mask = masks[i];
                if (mask.b < 80 || mask.g > 100 || q.z < -45) continue;
                float x = Mathf.Abs(q.x);
                float Patch(float cx, float cy, float width, float height)
                {
                    float u = (x - cx) / width, v = (q.y - cy) / height;
                    return Mathf.Exp(-u*u - v*v);
                }
                float socket = Patch(31, 6, 21, 12);
                float crease = Patch(11, -39, 8, 6) + Patch(21, -64, 7, 6);
                float cheek = Patch(43, -24, 24, 17);
                float chin = Patch(0, -94, 42, 13);
                float skinWeight = mask.b / 255f * Mathf.InverseLerp(-45, -13, q.z);
                // Retain indirect light in deep shadows without bleaching the planes.
                float ao = mask.r / 255f;
                float soft = .065f + .9f * ao + .047f * cheek - .105f * socket - .095f * crease - .08f * chin;
                mask.r = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(Mathf.Lerp(ao, soft, skinWeight)));
                masks[i] = mask;
            }
            head.colors32 = masks;
        }

        private float actingTime, speechPhase, speechNod, nodVelocity, syllable, voiceLevel, speechPause = 1;
        private float lidLag, headTravel, cheek, lidFollow, emphasis, smileAge, surpriseAge, browAccent;
        private readonly float[] formed = new float[StoryVoice.Shapes.Length];

        private void Shape(string key, float amount)
        {
            if (shape.TryGetValue(key, out int index))
                skin.SetBlendShapeWeight(index, 100 * Mathf.Clamp01(amount));
        }

        // Distances along each suit were measured at the base of the neck.
        // Match the seal to the travelling front, including on replay and removal.
        internal void FitCollar(float progress)
        {
            float collar = member.Collar;
            float seal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(collar - .05f, collar + .006f, progress));
            Shape("suitFit", seal);
            clothing.SetBlendShapeWeight(0, seal * 100);
        }

        // Add only the motion missing from the clip. Both hands and feet
        // resolve their constraints after the ribcage moves.
        private Vector3 Bearing(float dt)
        {
            float syllableNow = 0;
            for (int i = 0; i < mouth.Length; i++)
            {
                // Form closures promptly. Ease vowels out across the next consonant.
                float rate = mouth[i] > formed[i] ? (i < 2 ? 90 : 50) : (i < 9 ? 36 : 23);
                formed[i] += (mouth[i] - formed[i]) * (1 - Mathf.Exp(-rate * dt));
                syllableNow = Mathf.Max(syllableNow, formed[i]);
            }
            if (syllableNow > .22f)
            {
                if (speechPause > .32f) syllable = 1;
                speechPause = 0;
            }
            else speechPause += dt;
            // A rise in articulation carries a small accent even inside a phrase.
            float accent = Mathf.Clamp01((syllableNow - voiceLevel - .10f) * 2);
            emphasis += (accent - emphasis) * (1 - Mathf.Exp(-(accent > emphasis ? 18 : 5) * dt));
            voiceLevel += (syllableNow - voiceLevel) * (1 - Mathf.Exp(-9 * dt));
            syllable *= Mathf.Exp(-6 * dt);
            if (cut) { speechNod = nodVelocity = 0; }
            else if (dt > 0) speechNod = Mathf.SmoothDamp(speechNod, 2.55f * syllable + .65f * voiceLevel + 1.4f * emphasis,
                                                         ref nodVelocity, .135f, 38, dt);
            actingTime += dt;
            speechPhase += dt * .32f * voiceLevel;
            var rhythm = member.Motion;
            float inhale = rhythm.Breath(actingTime, speechPhase);
            float breathPhase = rhythm.Phase + actingTime * rhythm.BreathRate + speechPhase;
            float still = 1 - Mathf.Clamp01(speed / .65f);
            // A restrained shoulder follow during a look across the room.
            float follow = Mathf.Clamp(headTurn.x * FamilyMotion.ShoulderFollow, -4.5f, 4.5f) * gazeNow * headFollow;
            float freeHands = 1 - Mathf.Max(left.weight, right.weight);
            return still * new Vector3(-.66f * inhale + .95f * voiceLevel, follow * freeHands,
                                       .32f * Mathf.Sin(breathPhase * .5f) * freeHands);
        }

        private float Mood(string id) => face.TryGetValue(id, out float value) ? value : 0;

        private void AnimateFace(float dt)
        {
            foreach (var pair in feeling)
            {
                float now = Mood(pair.Key);
                float speed = pair.Value > now ? 10 : 5.5f;
                face[pair.Key] = Mathf.Lerp(now, pair.Value, 1 - Mathf.Exp(-speed * dt));
            }

            // Blink during a large change of focus, with a refractory interval.
            // Keep a faster closing stroke, a short hold and a slower reopening.
            float scheduled = member.Motion.BlinkAge(actingTime);
            blinkAge += dt;
            headTravel += (Mathf.Abs(headSpeed.x) + Mathf.Abs(headSpeed.y) * .5f) * dt;
            if (Mathf.Abs(headSpeed.x) + Mathf.Abs(headSpeed.y) < 35 || cutNow) headTravel = 0;
            if ((scheduled < dt || headTravel > 18) && blinkAge > 1.4f)
            {
                blinkAge = scheduled < dt ? scheduled : 0; headTravel = 0;
                lidLag = .004f + .009f * (float)dice.NextDouble();
            }
            float Blink(float t) => asleep ? 1 : FamilyMotion.Lid(t);
            float l = Mathf.Max(Blink(blinkAge), Mood("blinkL"));
            float r = Mathf.Max(Blink(blinkAge - lidLag), Mood("blinkR"));
            // Lids trail downward gaze, cheeks trail a smile. Keep a full blink intact.
            float down = Mathf.InverseLerp(2, 20, -eyeTurn.y) * gazeNow;
            lidFollow = Mathf.Lerp(lidFollow, down, 1 - Mathf.Exp(-20 * dt));
            l += (1 - l) * .23f * lidFollow;
            r += (1 - r) * .23f * lidFollow;
            float open = FamilyMotion.Openness(l, r);
            Shape("blinkL", l); Shape("blinkR", r);
            // An expression is strongest on arrival. Ease the hold while the
            // listener is still attending, even when the cue lasts an entire shot.
            smileAge = Mood("smile") > .36f ? smileAge + dt : 0;
            surpriseAge = Mood("wide") > .18f ? surpriseAge + dt : 0;
            float smile = Mood("smile") * Mathf.Lerp(1, .61f, Mathf.SmoothStep(0, 1, (smileAge - .62f) / 2.1f));
            float settle = Mathf.SmoothStep(0, 1, (surpriseAge - .25f) / 1.45f);
            browAccent = Mathf.Lerp(browAccent, emphasis, 1 - Mathf.Exp(-13 * dt));
            cheek = Mathf.Lerp(cheek, smile, 1 - Mathf.Exp(-(smile > cheek ? 10 : 4) * dt));
            float wide = Mood("wide") * (1 - .3f * lidFollow) * (1 - .73f * settle);
            Shape("wide", open * wide);
            Shape("squint", FamilyMotion.Squint(open, wide, Mood("squint") + .055f * emphasis, cheek));
            Shape("browUp", Mood("browUp") * (1 - .44f * settle) + .12f * syllable + .21f * browAccent * (1 - Mood("browDown")));
            Shape("browSad", Mood("browSad")); Shape("browDown", Mood("browDown"));
            Shape("frown", Mood("frown")); Shape("smile", smile * (1 - .42f * voiceLevel));
            // Let bilabials close the mouth even under a surprised expression.
            float closure = Mathf.Clamp01(formed[0] * 1.6f);
            float vowel = Mathf.Max(formed[9], formed[12]);
            Shape("jaw", (Mood("jaw") * (1 - .55f * voiceLevel) + .09f * vowel) * (1 - closure));
            Shape("funnel", Mood("funnel") * (1 - closure));

            // Slide the gaze on the fitted corneas without dragging the lids.
            FamilyFigure.Gaze(iris, FamilyMotion.EyeTarget(eyeTurn.x, eyeTurn.y) * open);
            // Soften overlapping spread vowels under a rounded /o/ or /u/.
            float round = Mathf.Clamp01(formed[12] + formed[13]);
            float Weight(int i) => i < 9 ? formed[i] : formed[i] * (1 - closure)
                * ((i == 10 || i == 11) ? 1 - .7f * round : 1);
            float total = 0;
            for (int i = 0; i < formed.Length; i++) total += Weight(i);
            float gain = mouthGain / Mathf.Max(1, total);
            for (int i = 0; i < formed.Length; i++)
                if (mouthShape[i] >= 0) skin.SetBlendShapeWeight(mouthShape[i], 100 * Mathf.Clamp01(Weight(i) * gain));
        }
    }
}
