using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryRig
    {
        // Optional local Unity animation pack. Only rotations cross between rigs.
        // Keep the actor's segment lengths, root travel and contact constraints.
        private sealed class Performance
        {
            public static readonly Performance Local = StoryFiles.Has("acting.bin") ? new Performance() : null;
            public readonly float[] face;
            private readonly Quaternion[][] poses = new Quaternion[5][];
            private readonly float[] rate = new float[5];
            private const int Channels = 23;

            private Performance()
            {
                var data = new StoryFiles.Reader(StoryFiles.Bytes("acting.bin"), "ACT1");
                face = data.Many<float>(12);
                for (int i = 0; i < poses.Length; i++)
                {
                    int count = data.One<int>();
                    rate[i] = data.One<float>();
                    if (count < 2 || count > 600 || !(rate[i] > 0 && rate[i] <= 120))
                        throw new System.IO.InvalidDataException("Invalid acting clip");
                    poses[i] = data.Many<Quaternion>(count * Channels);
                }
            }

            public float Duration(int clip) => (poses[clip].Length / Channels - 1) / rate[clip];

            public Quaternion Sample(int clip, int channel, float time)
            {
                var frames = poses[clip];
                float frame = Mathf.Clamp(time * rate[clip], 0, frames.Length / Channels - 1);
                int lo = Mathf.Min((int)frame, frames.Length / Channels - 2);
                int first = lo * Channels + channel;
                return Quaternion.Slerp(frames[first], frames[first + Channels], frame - lo);
            }

            public float Blink(float t)
            {
                if (t < 0) return 0;
                float close = .48f * face[2];
                float time = t < close ? t / .48f : face[2] + (t - close) / .82f;
                int i = time < face[2] ? 0 : 2;
                return Mathf.SmoothStep(face[i+1], face[i+3], Mathf.InverseLerp(face[i], face[i+2], time));
            }
        }

        private float phraseWeight;
        private int sampled;

        private void Retarget(float dt)
        {
            var pack = Performance.Local;
            if (pack == null || stack.Count == 0) return;
            bool seated = Playing == "m.sittable" || Playing == "f.sit2" || Playing == "f.sit";
            int pair = member == FamilyMember.Paul || member == FamilyMember.Luke ? 0 : 2;
            int talk = seated ? pair : 4;
            float duration = pack.Duration(talk);
            float t = Mathf.Repeat(actingTime + member.Motion.Phase, duration);
            float available = Mathf.InverseLerp(.65f, .96f, root.up.y) * (1 - Mathf.Clamp01(Mathf.Abs(speed)));
            float target = asleep || speechPause > .22f ? 0 : available;
            phraseWeight = cut ? 0 : Mathf.Lerp(phraseWeight, target, 1 - Mathf.Exp(-(target > phraseWeight ? 7 : 4) * dt));
            float w = phraseWeight * Mathf.SmoothStep(0, 1, Mathf.Min(t, duration - t) / .32f);
            var basis = root.rotation;
            var inv = Quaternion.Inverse(basis);
            void Apply(int joint, int clip, int channel, float time, float weight, float limit)
            {
                if (weight < .001f || joint < 0) return;
                if ((sampled & (1 << clip)) == 0)
                {
                    sampled |= 1 << clip;
                    Debug.Log("[Acting] " + name + " track " + clip);
                }
                // Both captures lead with the right arm. Reflect its rotation
                // across the sagittal plane for the other side of a pair.
                bool mirror = (clip == 1 || clip == 3) && channel < 14;
                var q = pack.Sample(clip, mirror ? channel + 9 : channel, time);
                if (mirror) q = new Quaternion(q.x, -q.y, -q.z, q.w);
                var delta = Quaternion.RotateTowards(Quaternion.identity, q, limit);
                var tr = bone[joint];
                tr.rotation = basis * Quaternion.Slerp(Quaternion.identity, delta, weight) * inv * tr.rotation;
            }
            float body = w * (1 - Mathf.Max(left.tied, right.tied));
            Apply(spine, talk, 0, t, body * .22f, 10);
            Apply(spine1, talk, 1, t, body * .22f, 10);
            Apply(spine2, talk, 2, t, body * .22f, 12);
            Apply(neck, talk, 3, t, body * .17f, 12);
            Apply(head, talk, 4, t, body * .17f, 16);
            void Arm(Reach reach, int[] arm, int[][] fingers, int start)
            {
                float free = w * (1 - Mathf.Clamp01(Mathf.Max(reach.weight, reach.goal)));
                Apply(arm[3], talk, start, t, free * .30f, 17);
                Apply(arm[0], talk, start + 1, t, free * .26f, 45);
                Apply(arm[1], talk, start + 2, t, free * .30f, 52);
                Apply(arm[2], talk, start + 3, t, free * .25f, 38);
                for (int j = 0; j < fingers.Length; j++)
                    Apply(fingers[j][0], talk, start + 4 + j, t, free * .32f, 30);

                // Borrow the shoulder lead into a clasp. The fitted wrist takes
                // over at contact, with no handshake oscillation during flight.
                float u = reach.greeting;
                float lead = 4 * u * (1 - u);
                float at = u * pack.Duration(pair + 1) * .55f;
                Apply(arm[3], pair + 1, start, at, lead * .34f, 14);
                Apply(arm[0], pair + 1, start + 1, at, lead * .19f, 38);
            }
            Arm(left, armL, fingersL, 5);
            Arm(right, armR, fingersR, 14);
        }


        // The same fitted deltas drive the original bilateral pose and its two
        // independently timed halves. Cross-fade through the facial midline so
        // equal left/right weights recover the source exactly, including Luke.
        private static readonly string[] paired = { "smile", "frown", "browUp", "browDown", "browSad", "squint" };
        private readonly Vector2[] sides = new Vector2[paired.Length];

        // Compute a change in surface direction rather than replacing the
        // fitted normals. This keeps authored seams and hair shading intact.
        private static Vector3[] PoseNormals(Vector3[] vertices, int[] triangles, Vector3[] delta)
        {
            var n = new Vector3[vertices.Length];
            Vector3 At(int i) => delta == null ? vertices[i] : vertices[i] + delta[i];
            for (int j = 0; j < triangles.Length; j += 3)
            {
                int a = triangles[j], b = triangles[j + 1], c = triangles[j + 2];
                var v = Vector3.Cross(At(b) - At(a), At(c) - At(a));
                n[a] += v; n[b] += v; n[c] += v;
            }
            for (int i = 0; i < n.Length; i++) n[i] = n[i].normalized;
            return n;
        }

        private void FinishSkin()
        {
            string id = member.Id;
            var surface = skin.sharedMaterial;
            string eyeMap = member == FamilyMember.Paul ? "iris_hazel.png" : "iris_brown.png";
            if (iris != null && StoryFiles.Has(eyeMap))
            {
                var eyePage = StoryFiles.Picture(eyeMap, false, true);
                eyePage.wrapMode = TextureWrapMode.Clamp;
                eyePage.filterMode = FilterMode.Trilinear;
                iris.SetTexture("_BaseMap", eyePage);
            }
            if (surface.HasProperty("_PortraitMap") && StoryFiles.Has("hair_weave.png"))
            {
                var hair = StoryFiles.Picture("hair_weave.png", true, true);
                hair.wrapMode = TextureWrapMode.Repeat;
                hair.filterMode = FilterMode.Trilinear;
                surface.SetTexture("_PortraitMap", hair);
            }
            if (!StoryFiles.Has(id + "_tone.png") || !StoryFiles.Has(id + "_relief.png") ||
                !StoryFiles.Has(id + "_finish.png")) return;
            void Bind(string slot, string suffix, bool linear)
            {
                var page = StoryFiles.Picture(id + suffix, linear, true);
#if !UNITY_WEBGL || UNITY_EDITOR
                // Preserve fine normals without runtime block compression.
                // These story-only pages never need CPU sampling after upload.
                if (page.isReadable) page.Apply(false, true);
#endif
                surface.SetTexture(slot, page);
            }
            Bind("_BaseMap", "_tone.png", false);
            Bind("_SurfaceNormal", "_relief.png", true);
            Bind("_SurfaceData", "_finish.png", true);
            Debug.Log("[Skin] " + id + " local portrait maps");
        }


        private static void SplitPortrait(Mesh mesh, System.Collections.Generic.List<Vector3> chart)
        {
            if (mesh.GetBlendShapeIndex("smile.L") >= 0) return;
            var delta = new Vector3[mesh.vertexCount];
            var part = new Vector3[mesh.vertexCount];
            var other = new Vector3[mesh.vertexCount];
            var vertices = mesh.vertices;
            var triangles = mesh.GetTriangles(0);
            var baseline = PoseNormals(vertices, triangles, null);
            void AddSide(string label, Vector3[] displacement)
            {
                var normals = PoseNormals(vertices, triangles, displacement);
                for (int i = 0; i < normals.Length; i++)
                    normals[i] = Vector3.ClampMagnitude(normals[i] - baseline[i], .32f);
                mesh.AddBlendShapeFrame(label, 100, displacement, normals, null);
            }
            int count = 0;
            foreach (string key in paired)
            {
                int index = mesh.GetBlendShapeIndex(key);
                if (index < 0) continue;
                mesh.GetBlendShapeFrameVertices(index, 0, delta, null, null);
                for (int i = 0; i < delta.Length; i++)
                {
                    float share = Mathf.SmoothStep(0, 1, (chart[i].x + 12) / 24);
                    part[i] = delta[i] * share;
                    other[i] = delta[i] - part[i];
                }
                AddSide(key + ".L", part);
                AddSide(key + ".R", other);
                count++;
            }
            Debug.Log("[Portrait] " + mesh.name + " paired shapes " + count);
        }

        private void Express(int channel, float amount, float bias, float dt)
        {
            string key = paired[channel];
            if (!shape.TryGetValue(key + ".L", out int l) || !shape.TryGetValue(key + ".R", out int r))
            {
                Shape(key, amount);
                return;
            }
            // Bias follows the listener and the stressed syllable. The leading
            // side arrives sooner, the answering side eases out more slowly.
            float weight = Mathf.Clamp01(amount);
            float split = Mathf.Clamp(bias, -.38f, .38f);
            var target = new Vector2(Mathf.Clamp01(weight * (1 + split)), Mathf.Clamp01(weight * (1 - split)));
            var old = sides[channel];
            float Follow(float a, float b, float lead)
            {
                float rate = (b > a ? 23 : 14) * (1 + lead);
                return cutNow ? b : Mathf.Lerp(a, b, 1 - Mathf.Exp(-dt * rate));
            }
            var current = new Vector2(Follow(old.x, target.x, split), Follow(old.y, target.y, -split));
            sides[channel] = current;
            Shape(key, 0);
            skin.SetBlendShapeWeight(l, current.x * 100);
            skin.SetBlendShapeWeight(r, current.y * 100);
        }


        // The portrait chart stays in eye-relative millimetres through expressions.
        // Remap only the skin's baked occlusion. Keep hair, eyes and clothes intact.
        // HOM1 restores the two mouth strips muted in the cabin. The enamel
        // samples the shirt atlas, so add lip shadow on the head vertices only.
        // Centres match tools/tripo/cabin_eyes.py in the fitted crew source.
        private readonly System.Collections.Generic.List<(int index, Color32 shade, Color32 exposed)> enamelStrip =
            new System.Collections.Generic.List<(int, Color32, Color32)>();
        private Color32[] portraitColors;
        private int shadowStep;
        private float mouthLight;

        private void LightMouth(float projectedIris)
        {
            // At conversational distance the upper lip screens the incisors.
            // Fade back to the occluded pose once the teeth become subpixel.
            int level = Mathf.RoundToInt(12 * mouthLight * Mathf.InverseLerp(2, 6, projectedIris));
            if (level == shadowStep || enamelStrip.Count == 0) return;
            shadowStep = level;
            foreach (var point in enamelStrip)
                portraitColors[point.index] = Color32.Lerp(point.shade, point.exposed, level / 12f);
            skin.sharedMesh.colors32 = portraitColors;
        }

        private Vector2 EnamelCentre()
        {
            switch (member.Id)
            {
                case "paul": return new Vector2(405, 751);
                case "maria": return new Vector2(1065, 1042);
                case "luke": return new Vector2(459, 261);
                case "luna": return new Vector2(1766, 1477);
                case "lyla": return new Vector2(963, 1416);
                default: return new Vector2(-100, -100);
            }
        }

        private void GradePortrait(Mesh head, bool trial)
        {
            var chart = new System.Collections.Generic.List<Vector3>(head.vertexCount);
            head.GetUVs(1, chart);
            var masks = head.colors32;
            if (chart.Count != head.vertexCount || masks.Length != chart.Count) return;
            Vector2 enamel = EnamelCentre();
            var atlas = trial ? head.uv : null;
            for (int i = 0; i < masks.Length; i++)
            {
                var q = chart[i];
                var mask = masks[i];
                if (q.z < -45) continue;
                float x = Mathf.Abs(q.x);
                if (trial && x < 46 && q.y < -32 && q.y > -96 && i < atlas.Length &&
                    Mathf.Abs(atlas[i].x * 2048 - enamel.x) <= 4.1f &&
                    Mathf.Abs((1 - atlas[i].y) * 2048 - enamel.y) <= 3.1f)
                {
                    // Light reaches the incisors more readily than the corners.
                    Color32 exposed = mask;
                    exposed.r = (byte)(exposed.r * Mathf.Lerp(.87f, .44f, Mathf.InverseLerp(4, 25, x)));
                    mask.r = (byte)Mathf.RoundToInt(mask.r * Mathf.Lerp(.21f, .035f, Mathf.InverseLerp(4, 25, x)));
                    mask.a = (byte)(mask.a / 2);
                    enamelStrip.Add((i, mask, exposed));
                    masks[i] = mask;
                    continue;
                }
                if (mask.b < 80 || mask.g > 100) continue;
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
            if (trial) portraitColors = masks;
            head.colors32 = masks;
            SplitPortrait(head, chart);
            if (trial) FitHairTips(head, chart, masks);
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

        private float cheekLift, release, orient;
        private float lowerLid, attentionPulse, lastFocus, jawRest, browRest, previousVoice;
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
            var local = Performance.Local;
            float Blink(float t) => asleep ? 1 : (local?.Blink(t) ?? FamilyMotion.Lid(t));
            float l = Mathf.Max(Blink(blinkAge), Mood("blinkL"));
            float r = Mathf.Max(Blink(blinkAge - lidLag), Mood("blinkR"));
            // Lids trail downward gaze, cheeks trail a smile. Keep a full blink intact.
            float down = Mathf.InverseLerp(2, 20, -eyeTurn.y) * gazeNow;
            lidFollow = Mathf.Lerp(lidFollow, down, 1 - Mathf.Exp(-20 * dt));
            l += (1 - l) * .23f * lidFollow;
            r += (1 - r) * .23f * lidFollow;
            // Briefly narrow the eyes on a change of focus. Let the lids
            // relax more slowly than the eyes, with a slight left/right lead.
            float effort = Mathf.Clamp01(eyeSpeed.magnitude / 230f) * gazeNow;
            // A smile carries through the cheek and lower eyelid after the
            // mouth has already returned to a consonant. Preserve full closure.
            float energy = Mathf.Clamp01(cheek * 1.28f) * (1 - Mood("frown"));
            if (asleep || cutNow || cornea == null) cheekLift = release = orient = 0;
            else
            {
                cheekLift = Mathf.Lerp(cheekLift, energy, 1 - Mathf.Exp(-(energy > cheekLift ? 8 : 3.8f) * dt));
                orient = Mathf.Lerp(orient, effort, 1 - Mathf.Exp(-(effort > orient ? 17 : 5) * dt));
                release = Mathf.Lerp(release, orient, 1 - Mathf.Exp(-5 * dt));
            }
            float targetLid = .069f * cheekLift + .12f * effort + .085f * cheek + .05f * emphasis;
            if (cutNow || asleep) lowerLid = 0;
            else lowerLid = Mathf.Lerp(lowerLid, targetLid, 1 - Mathf.Exp(-(targetLid > lowerLid ? 22 : 6) * dt));
            float narrow = lowerLid * (1 - Mathf.Clamp01(Mood("wide")));
            float bias = .18f * Mathf.Clamp(eyeTurn.x / 12, -1, 1);
            l += (1 - l) * narrow * (1 + bias);
            r += (1 - r) * narrow * (1 - bias);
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
            float brow = 0;
            if (local != null)
            {
                var f = local.face;
                float sad = Mood("frown");
                brow = .12f * (cheek * f[6] + wide * f[8] + sad * f[10]);
                wide += .16f * (cheek * f[7] + wide * f[9] + sad * f[11]);
                wide = Mathf.Clamp01(wide);
            }
            Shape("wide", open * wide);
            float look = Mathf.Clamp(eyeTurn.x / 17, -1, 1) * gazeNow;
            float lead = member == FamilyMember.Maria || member == FamilyMember.Luke ? -1 : 1;
            // Eye travel precedes the brow response. A held expression
            // relaxes between lines and briefly returns on a new fixation.
            float shift = Mathf.Abs(look - lastFocus);
            lastFocus = look;
            float recovery = Mathf.Clamp01(previousVoice - voiceLevel);
            previousVoice = voiceLevel;
            if (cutNow || asleep) attentionPulse = jawRest = browRest = 0;
            else if (dt > 0)
            {
                attentionPulse = Mathf.Clamp01(attentionPulse * Mathf.Exp(-4.4f * dt)
                    + shift * 1.8f + recovery * .32f);
                jawRest = Mathf.Lerp(jawRest, .085f * attentionPulse + .06f * wide + .045f * voiceLevel,
                    1 - Mathf.Exp(-10 * dt));
                browRest = Mathf.Lerp(browRest, .18f * attentionPulse + .08f * (1 - open),
                    1 - Mathf.Exp(-9 * dt));
            }
            float interest = asleep ? 0 : (.11f * lead + .15f * look + .12f * attentionPulse * lead);
            float lift = browRest + brow + Mood("browUp") * (1 - .57f * settle)
                + .12f * syllable + .21f * browAccent * (1 - Mood("browDown"));
            float follow = Mathf.Max(0, release - .34f * orient);
            lift += (.26f * follow + .065f * cheekLift) * (1 - Mood("browDown"));
            interest += lead * (.14f * follow + .08f * cheekLift);
            float lipSeal = Mathf.Clamp01(formed[0] * 1.6f);
            float grin = Mathf.Lerp(smile, cheek, .26f) * (1 - .49f * voiceLevel)
                * (1 - .31f * lipSeal) * (.91f + .09f * attentionPulse);
            Express(0, grin * (1 - .09f * cheekLift), interest + .10f * lead * (1 - Mathf.Clamp01(smileAge * 2)), dt);
            Express(1, Mood("frown"), -.72f * interest, dt);
            Express(2, lift, interest + .15f * lead * emphasis, dt);
            Express(3, Mood("browDown"), -interest, dt);
            Express(4, Mood("browSad"), .67f * interest, dt);
            Express(5, FamilyMotion.Squint(open, wide, Mood("squint") + .055f * emphasis + .17f * cheekLift + .095f * orient, cheek),
                .8f * interest, dt);
            // Let bilabials close the mouth even under a surprised expression.
            // Let the mouth settle once a line ends. Keep deliberate gasps.
            float rest = Mathf.SmoothStep(0, 1, (speechPause - .08f) / .31f)
                * (1 - Mathf.Clamp01(wide * 2 + Mood("jaw") * 2));
            // Ease into the lip contact pose only in quiet pauses. Do not
            // spread the mouth on top of a closed bilabial or a rounded vowel.
            float quiet = rest * (1 - Mathf.Clamp01(voiceLevel * 4)) * (1 - grin);
            float closure = Mathf.Max(lipSeal, quiet * .26f);
            float vowel = Mathf.Max(formed[9], formed[12]);
            float jaw = (Mood("jaw") * (1 - .55f * voiceLevel) + .09f * vowel + jawRest * (1 - rest)) * (1 - closure);
            float exposed = Mathf.SmoothStep(0, 1, (jaw * 2 + vowel + .55f * formed[10] + .2f * grin - .12f) / .63f);
            mouthLight = Mathf.Lerp(mouthLight, exposed * (1 - closure), cutNow ? 1 : 1 - Mathf.Exp(-30 * dt));
            Shape("jaw", jaw);
            Shape("funnel", Mood("funnel") * (1 - closure));

            // Slide the gaze on the fitted corneas without dragging the lids.
            var direction = FamilyMotion.EyeTarget(eyeTurn.x, eyeTurn.y) * open;
            if (cornea != null) cornea.Aim(iris, direction, l, r);
            else FamilyFigure.Gaze(iris, direction);
            // Soften overlapping spread vowels under a rounded /o/ or /u/.
            float round = Mathf.Clamp01(formed[12] + formed[13]);
            float Weight(int i) => i == 0 ? Mathf.Max(formed[0], quiet * .20f) : i < 9 ? formed[i] : formed[i] * (1 - closure)
                * ((i == 10 || i == 11) ? 1 - .7f * round : 1);
            float total = 0;
            for (int i = 0; i < formed.Length; i++) total += Weight(i);
            float gain = mouthGain / Mathf.Max(1, total);
            for (int i = 0; i < formed.Length; i++)
                if (mouthShape[i] >= 0) skin.SetBlendShapeWeight(mouthShape[i], 100 * Mathf.Clamp01(Weight(i) * gain));
        }
    }
}
