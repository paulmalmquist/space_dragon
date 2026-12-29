using UnityEngine;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryRig
    {
        private readonly float breathRate;
        private float breathPhase, speechNod, nodVelocity, syllable, voiceLevel, speechPause = 1;
        private float lidLag, headTravel;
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
            if (wardrobe == null) return;
            float collar = name switch
            {
                "Paul" => .405f, "Maria" => .143f, "Luke" => .166f,
                "Luna" => .682f, "Lyla" => .388f, _ => .5f
            };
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
                float rate = mouth[i] > formed[i] ? (i < 2 ? 90 : 56) : 33;
                formed[i] += (mouth[i] - formed[i]) * (1 - Mathf.Exp(-rate * dt));
                syllableNow = Mathf.Max(syllableNow, formed[i]);
            }
            if (syllableNow > .22f)
            {
                if (speechPause > .32f) syllable = 1;
                speechPause = 0;
            }
            else speechPause += dt;
            voiceLevel += (syllableNow - voiceLevel) * (1 - Mathf.Exp(-9 * dt));
            syllable *= Mathf.Exp(-6 * dt);
            if (cut) { speechNod = nodVelocity = 0; }
            else if (dt > 0) speechNod = Mathf.SmoothDamp(speechNod, 4.6f * syllable + .85f * voiceLevel,
                                                         ref nodVelocity, .135f, 38, dt);
            breathPhase += dt * (breathRate + .32f * voiceLevel);
            float inhale = Mathf.Sin(breathPhase) + .15f * Mathf.Sin(2 * breathPhase);
            float still = 1 - Mathf.Clamp01(speed / .65f);
            // A restrained shoulder follow during a look across the room.
            float follow = Mathf.Clamp(headTurn.x * .095f, -4.5f, 4.5f) * gazeNow * headFollow;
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
            blinkIn -= dt; blinkAge += dt;
            headTravel += (Mathf.Abs(headSpeed.x) + Mathf.Abs(headSpeed.y) * .5f) * dt;
            if (Mathf.Abs(headSpeed.x) + Mathf.Abs(headSpeed.y) < 35 || cutNow) headTravel = 0;
            if (blinkIn <= 0 || (headTravel > 18 && blinkAge > 1.4f))
            {
                blinkIn = 2.1f + 3.3f * (float)dice.NextDouble();
                blinkAge = 0; headTravel = 0;
                lidLag = .004f + .009f * (float)dice.NextDouble();
            }
            float Blink(float t) => asleep ? 1 : Mathf.SmoothStep(0, 1, t / .067f)
                * (1 - Mathf.SmoothStep(0, 1, (t - .089f) / .123f));
            float l = Mathf.Max(Blink(blinkAge), Mood("blinkL"));
            float r = Mathf.Max(Blink(blinkAge - lidLag), Mood("blinkR"));
            float open = 1 - Mathf.Max(l, r);
            Shape("blinkL", l); Shape("blinkR", r);
            float smile = Mood("smile");
            float wide = Mood("wide");
            Shape("wide", open * wide);
            Shape("squint", open * (1 - wide) * (Mood("squint") + .33f * smile));
            Shape("browUp", Mood("browUp") + .22f * syllable + .08f * voiceLevel);
            Shape("browSad", Mood("browSad")); Shape("browDown", Mood("browDown"));
            Shape("frown", Mood("frown")); Shape("smile", smile * (1 - .42f * voiceLevel));
            Shape("jaw", Mood("jaw")); Shape("funnel", Mood("funnel"));

            // The Tripo irises share the facial surface. The separate eye
            // bones still supply the sight line and camera targets.
            if (iris != null)
                SpaceDragon.Family.FamilyFigure.Gaze(iris, new Vector2(eyeTurn.x / 17, eyeTurn.y / 12) * open);
            else
            {
                Shape("lookLeft", -eyeTurn.x / 17 * open); Shape("lookRight", eyeTurn.x / 17 * open);
                Shape("lookUp", eyeTurn.y / 12 * open); Shape("lookDown", -eyeTurn.y / 12 * open);
            }
            float total = 0;
            for (int i = 0; i < formed.Length; i++) total += formed[i];
            float gain = mouthGain / Mathf.Max(1, total);
            for (int i = 0; i < formed.Length; i++)
                if (mouthShape[i] >= 0) skin.SetBlendShapeWeight(mouthShape[i], 100 * Mathf.Clamp01(formed[i] * gain));
        }
    }
}
