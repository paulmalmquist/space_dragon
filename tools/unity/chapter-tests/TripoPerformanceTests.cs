using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Family;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class TripoPerformanceTests
    {
        private static float Weight(StoryRig actor, string shape) => Weight(actor.skin, shape);

        private static float Weight(SkinnedMeshRenderer skin, string shape)
        {
            var mesh = skin.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
                if (mesh.GetBlendShapeName(i) == shape)
                    return skin.GetBlendShapeWeight(i);
            throw new AssertionException(mesh.name + " missing " + shape);
        }

        private static StoryCast Load()
        {
            var stage = new GameObject("Cast").transform;
            return new StoryCast(stage, new StoryPaint(stage, stage));
        }

        [Test]
        public void ChapterUsesTheFiveFlightDeckActorsAndTheirFittedEyes()
        {
            var family = Load().all;
            Assert.That(family.Select(a => a.name), Is.EquivalentTo(new[] { "Paul", "Maria", "Luke", "Luna", "Lyla" }));
            Assert.That(FamilyMember.ById.Count, Is.EqualTo(family.Length));
            Assert.That(family.Select(a => a.member.Motion).Distinct().Count(), Is.EqualTo(family.Length));
            foreach (var actor in family)
            {
                var id = actor.name.ToLowerInvariant();
                var member = FamilyMember.ById[id];
                var source = FamilyFigure.For(id);
                Assert.That(FamilyMember.ById[actor.name], Is.SameAs(member));
                Assert.That(FamilyFigure.For(id.ToUpperInvariant()), Is.SameAs(source));
                Assert.That(actor.member, Is.SameAs(member), id);
                Assert.That(source.Member, Is.SameAs(member), id);
                Assert.That(actor.member.Motion, Is.SameAs(source.Member.Motion), id);
                Assert.That(actor.figure, Is.SameAs(source), id);
                Assert.That(actor.wardrobe, Is.EqualTo(member.Wardrobe));
                Assert.That(member.Wardrobe, Is.EqualTo(id + ".home"));
                Assert.That(actor.gaitIdle, Is.EqualTo(member.Idle));
                Assert.That(actor.gaitWalk, Is.EqualTo(member.Walk));
                Assert.That(actor.Bones.Select(b => b.name), Is.EqualTo(source.Joints.Select(j => j.Name)), id);
                Assert.That(actor.clothing.bones, Is.EqualTo(actor.skin.bones), id);
                var face = actor.skin.sharedMesh;
                var packed = source.Instantiate(face.bindposes, _ => { });
                Assert.That(face.subMeshCount, Is.EqualTo(2), id);
                Assert.That(face.GetTriangles(1), Is.Not.Empty, id);
                Assert.That(face.GetTriangles(1).SequenceEqual(packed.Head.GetTriangles(1)), Is.True, id);
                Assert.That(face.colors32.Length, Is.EqualTo(face.vertexCount), id);
                var actual = face.colors32;
                var baked = packed.Head.colors32;
                Assert.That(actual.Length, Is.EqualTo(baked.Length));
                Assert.That(actual.Zip(baked, (a, b) => a.g == b.g && a.b == b.b && a.a >= b.a && a.r >= b.r).All(ok => ok), Is.True, id);
                Assert.That(actor.clothing.sharedMaterials[0], Is.SameAs(actor.skin.sharedMaterials[0]), id);
                var cloth = actor.clothing.sharedMesh;
                Assert.That(cloth.colors32.Length, Is.EqualTo(cloth.vertexCount));
                var anchor = new Dictionary<Vector2, int>();
                var upper = face.vertices;
                var lower = cloth.vertices;
                var uv = face.uv;
                for (int i = 0; i < uv.Length; i++) anchor[uv[i]] = i;
                int common = 0;
                for (int i = 0; i < lower.Length; i++)
                {
                    if (!anchor.TryGetValue(cloth.uv[i], out int j)) continue;
                    Assert.That(lower[i], Is.EqualTo(upper[j]), id);
                    Assert.That(cloth.boneWeights[i], Is.EqualTo(face.boneWeights[j]), id);
                    Assert.That(cloth.colors32[i], Is.EqualTo(actual[j]), id);
                    Assert.That(cloth.normals[i], Is.EqualTo(face.normals[j]), id);
                    Assert.That(cloth.tangents[i], Is.EqualTo(face.tangents[j]), id);
                    common++;
                }
                Assert.That(common, Is.GreaterThan(40), id);
                Assert.That(face.blendShapeCount, Is.EqualTo(30), id);
                Assert.That(Weight(actor, "suitFit"), Is.Zero, id);
            }
        }

        [Test]
        public void HairTipsMoveWithoutAddingABoneToTheSuitOrTheStoredPose()
        {
            foreach (var actor in Load().all)
            {
                var source = actor.figure;
                var rest = actor.skin.sharedMesh.bindposes;
                var moving = source.Instantiate(rest, _ => { }, true, true);
                var count = source.Joints.Count;
                bool loose = source.Id == "maria" || source.Id == "luna" || source.Id == "lyla";
                Assert.That(moving.Suit.bindposes.Length, Is.EqualTo(count), source.Id);
                Assert.That(moving.Head.bindposes.Length, Is.EqualTo(count + (loose ? 1 : 0)));
                // The civilian wardrobe appends suitFit after importing the face.
                var dressed = actor.skin.sharedMesh;
                Assert.That(Enumerable.Range(0, moving.Head.blendShapeCount).Select(moving.Head.GetBlendShapeName),
                    Is.EqualTo(Enumerable.Range(0, dressed.blendShapeCount).Select(dressed.GetBlendShapeName)
                        .Where(label => label != "suitFit")), source.Id);
                var mask = moving.Head.colors32;
                var weights = moving.Head.boneWeights;
                int ends = 0;
                for (int i = 0; i < weights.Length; i++)
                {
                    var w = weights[i];
                    if (w.boneIndex0 != count && w.boneIndex1 != count &&
                        w.boneIndex2 != count && w.boneIndex3 != count) continue;
                    Assert.That(mask[i].g, Is.GreaterThanOrEqualTo(128));
                    Assert.That(w.weight0 + w.weight1 + w.weight2 + w.weight3, Is.EqualTo(1).Within(.00001f));
                    Assert.That(w.weight0 >= w.weight1 && w.weight1 >= w.weight2 && w.weight2 >= w.weight3, Is.True);
                    if (w.boneIndex0 == count) ends++;
                }
                Assert.That(ends > 10, Is.EqualTo(loose), source.Id);
            }
        }

        [Test]
        public void LukeKeepsHisChildProportionsWhenHeDressesAndTravels()
        {
            var luke = Load().luke;
            var figure = luke.figure;
            var crown = luke.skin.sharedMesh.vertices.Max(v => v.y);
            Assert.That(crown, Is.InRange(1.15f, 1.18f));
            Assert.That(figure.Height, Is.EqualTo(crown).Within(.0001f));
            Assert.That(luke.RestPlace("LEye").y, Is.InRange(1.03f, 1.05f));
            Assert.That(crown - luke.RestPlace("LEye").y, Is.InRange(.124f, .129f));

            // Both contact probes must stay on the actual scaled boot and glove.
            var suit = luke.costume.model.Suit.vertices;
            foreach (bool left in new[] { true, false })
            {
                string side = left ? "L " : "R ";
                Vector3 At(string bone, Vector3 point) =>
                    luke.RestPlace(side + bone) + luke.RestTurn(side + bone) * point;
                var heel = At("Foot", figure.Heel(left));
                Assert.That(heel.y, Is.EqualTo(suit.Min(v => v.y)).Within(.0002f));
                var finger = At("Finger12", figure.FingerPad(left));
                Assert.That(suit.Min(v => (v - finger).magnitude), Is.LessThan(.0002f));
            }
            using var town = new FamilyCivilian(FamilyMember.Luke, new GameObject("Town").transform);
            Assert.That(town.Figure, Is.SameAs(figure));
            Assert.That(town.Face.sharedMesh.vertices.SequenceEqual(luke.skin.sharedMesh.vertices), Is.True);
            Assert.That(FamilyMember.ById.Values.Where(m => m != FamilyMember.Luke)
                .All(m => m.BodyScale == 1f), Is.True);
        }

        [Test]
        public void AHomeWardrobeCannotBeUsedWithSomeoneElsesPack()
        {
            var wardrobe = FamilyFigure.ReadAsset(FamilyMember.Maria.Wardrobe).Skip(4).Take(32).ToArray();
            FamilyFigure.For("maria").CheckWardrobe(wardrobe);
            Assert.Throws<InvalidDataException>(() => FamilyFigure.For("paul").CheckWardrobe(wardrobe));
        }

        [Test]
        public void GrowingTheFlightSuitAndRemovingItPreservesTheHomeOutfit()
        {
            var stage = new GameObject("Suit").transform;
            var paint = new StoryPaint(stage, stage);
            foreach (var actor in new StoryCast(stage, paint).all)
            {
                var body = actor.clothing.sharedMesh;
                var clothes = body.GetTriangles(0);
                Assert.That(clothes, Is.Not.Empty, actor.name);
                var suit = new StorySuit(actor, paint);
                var armor = suit.layer.sharedMesh;
                Assert.That(suit.wearer.member, Is.SameAs(actor.figure.Member));
                Assert.That(suit.light, Is.EqualTo(actor.member.Light));
                Assert.That(suit.plate.Colors["_BaseColor"], Is.EqualTo(FamilyFigure.FabricColor(actor.member, true)));
                Assert.That(suit.under.Colors["_BaseColor"], Is.EqualTo(FamilyFigure.FabricColor(actor.member, false)));
                foreach (Material layer in new[] { suit.under, suit.plate })
                {
                    Assert.That(layer.Colors["_BaseColor"].a, Is.EqualTo(1));
                    Assert.That(layer.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), Is.False);
                    Assert.That(layer.Numbers["_Metallic"], Is.LessThan(.05f));
                    Assert.That(layer.Numbers["_Smoothness"], Is.InRange(.2f, .4f));
                }
                Assert.That(suit.layer.bones, Is.EqualTo(actor.Bones), actor.name);
                suit.Show(suit.reach);
                Assert.That(body.Drawn(0), Is.Empty, actor.name);
                for (int part = 0; part < 3; part++)
                {
                    var expected = actor.costume.model.Pieces[part].Select(index => (int)index);
                    Assert.That(armor.Drawn(part).SequenceEqual(expected), Is.True, actor.name + " part " + part);
                }
                suit.Show(-1);
                Assert.That(suit.layer.enabled, Is.False, actor.name);
                Assert.That(body.Drawn(0).SequenceEqual(clothes), Is.True, actor.name);
            }
        }

        [Test]
        public void BreathingUsesOneRhythmWithAnIndependentSpeechPhase()
        {
            foreach (var member in FamilyMember.ById.Values)
            {
                var motion = member.Motion;
                var period = 2 * Mathf.PI / motion.BreathRate;
                Assert.That(period, Is.Positive);
                for (int i = 0; i < 24; i++)
                {
                    float t = i * period / 24;
                    Assert.That(motion.Breath(t + period), Is.EqualTo(motion.Breath(t)).Within(.00005f), member.Name);
                    Assert.That(motion.Breath(t, Mathf.PI / 2),
                        Is.EqualTo(motion.Breath(t + period / 4)).Within(.00005f), member.Name);
                }
                Assert.That(motion.Breath(0), Is.EqualTo(Mathf.Sin(motion.Phase) + .15f * Mathf.Sin(2 * motion.Phase)).Within(.00005f));
            }
            Assert.That(FamilyMember.SeamPulse(.4f, true), Is.EqualTo(1f));
            Assert.That(FamilyMember.SeamPulse(.4f, false), Is.GreaterThan(1f));
        }

        [Test]
        public void BlinksAreStaggeredAndTheLidsOpenMoreSlowlyThanTheyClose()
        {
            Assert.That(FamilyMotion.Lid(-.01f), Is.Zero);
            Assert.That(FamilyMotion.Lid(.035f), Is.InRange(.4f, .6f));
            Assert.That(FamilyMotion.Lid(.075f), Is.EqualTo(1f));
            Assert.That(FamilyMotion.Lid(.125f), Is.GreaterThan(.65f));
            Assert.That(FamilyMotion.Lid(.22f), Is.Zero);
            Assert.That(FamilyMotion.Openness(1, .8f), Is.Zero);
            Assert.That(FamilyMotion.Squint(0, 0, .8f, 1), Is.Zero);
            var starts = new HashSet<int>();
            foreach (var member in FamilyMember.ById.Values)
            {
                var blinks = new List<int>();
                bool closed = false;
                for (int frame = 0; frame < 20 * 60; frame++)
                {
                    var age = member.Motion.BlinkAge(frame / 60f);
                    bool now = FamilyMotion.Lid(age) > .95f && FamilyMotion.Lid(age - .009f) > .95f;
                    if (now && !closed) blinks.Add(frame);
                    closed = now;
                }
                Assert.That(blinks.Count, Is.GreaterThanOrEqualTo(3), member.Name);
                starts.Add(blinks[0]);
                // The second gap should differ by more than a frame of sample jitter.
                Assert.That(Mathf.Abs((blinks[2] - blinks[1]) - (blinks[1] - blinks[0])), Is.GreaterThan(2), member.Name);
            }
            Assert.That(starts.Count, Is.EqualTo(FamilyMember.ById.Count));
        }

        [Test]
        public void EveryTravelClipIsTheSameRecordingAndResetsBeforeIdle()
        {
            var master = new StoryMotion();
            var travel = new FamilyClips(FamilyFigure.ReadAsset("travel"));
            Assert.That(travel.bones, Is.EqualTo(master.bones));
            foreach (var member in new[] { FamilyMember.Paul, FamilyMember.Maria, FamilyMember.Luke, FamilyMember.Luna, FamilyMember.Lyla })
            {
                var stage = new GameObject("Van").transform;
                using var person = new FamilyCivilian(member, stage);
                string[] clips = member == FamilyMember.Paul || member == FamilyMember.Maria
                    ? new[] { member.Idle, member.Walk, member.Run } :
                    new[] { member.Run, member == FamilyMember.Luke ? "m.sittable" : "f.sit2" };
                foreach (var clip in clips)
                {
                    Assert.That(travel[clip].frames, Is.EqualTo(master[clip].frames), clip);
                    Assert.That(travel[clip].root, Is.EqualTo(master[clip].root), clip);
                    Assert.That(travel[clip].turns.SequenceEqual(master[clip].turns), Is.True, clip);
                    if (clip == member.Run || clip == member.Walk)
                        Assert.That(person.CycleDistance(clip), Is.InRange(.2f, 5f), member.Id + " " + clip);
                    person.PoseTimed(clip, master[clip].Seconds * .42f, 1);
                    person.Idle(.7f);
                    var chest = person.Bone("Spine2").localRotation;
                    person.Pose(clip, .42f, 1);
                    person.Idle(.7f);
                    Assert.That(Quaternion.Angle(chest, person.Bone("Spine2").localRotation), Is.LessThan(.1f), clip);
                    Assert.That(person.Figure.Member, Is.SameAs(member));
                }
            }
        }

        [Test]
        public void SpeakingAndLookingDoNotChangeAnotherPerformanceOfTheSameMember()
        {
            var first = Load().maria;
            using var other = new FamilyCivilian(FamilyMember.Maria, new GameObject("Town").transform);
            Assert.That(first.figure, Is.SameAs(other.Figure));
            var rhythm = other.Figure.Member.Motion;
            Assert.That(first.member.Motion, Is.SameAs(rhythm));
            var breath = rhythm.Breath(2);
            var blink = rhythm.BlinkAge(2);
            var sample = new float[StoryVoice.Shapes.Length];
            sample[System.Array.IndexOf(StoryVoice.Shapes, "aa")] = 1;
            first.Speak(sample);
            first.gaze = new Vector3(3, 2, 1);
            first.FitCollar(1);
            for (int i = 0; i < 12; i++) first.Tick(1f / 60);
            Assert.That(Weight(first, "aa"), Is.GreaterThan(90f));
            Assert.That(Weight(other.Face, "aa"), Is.Zero);
            Assert.That(Weight(other.Face, "suitFit"), Is.Zero);
            Assert.That(other.Eyes.GetTextureOffset("_BaseMap"), Is.EqualTo(Vector2.zero));
            Assert.That(rhythm.Breath(2), Is.EqualTo(breath));
            Assert.That(rhythm.BlinkAge(2), Is.EqualTo(blink));
        }

        [Test]
        public void SealCanReverseAndResetWithoutChangingTheFace()
        {
            foreach (var actor in Load().all)
            {
                float last = 0;
                actor.Feel("smile", .5f);
                actor.Tick(1f / 60);
                float smile = Weight(actor, "smile");
                for (int i = 0; i <= 100; i++)
                {
                    actor.FitCollar(i * .01f);
                    var shown = Weight(actor, "suitFit");
                    Assert.That(shown, Is.InRange(last, 100f), actor.name);
                    Assert.That(actor.clothing.GetBlendShapeWeight(0), Is.EqualTo(shown), actor.name);
                    last = shown;
                }
                Assert.That(last, Is.EqualTo(100), actor.name);
                actor.FitCollar(-1);
                Assert.That(Weight(actor, "suitFit"), Is.Zero, actor.name);
                Assert.That(Weight(actor, "smile"), Is.EqualTo(smile), actor.name);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        public void SpeechEasesOutAndClosedEyesDoNotTrackOrWiden(int rate)
        {
            foreach (var actor in Load().all)
            {
                float dt = 1f / rate;
                var sample = new float[StoryVoice.Shapes.Length];
                sample[System.Array.IndexOf(StoryVoice.Shapes, "aa")] = 1;
                actor.Speak(sample);
                actor.Feel("wide", .9f);
                actor.gaze = new Vector3(3, 2, 1);
                var eyes = actor.skin.sharedMaterials[1];
                for (int i = 0; i < rate / 3; i++) actor.Tick(dt);
                Assert.That(Weight(actor, "aa"), Is.GreaterThan(90f));
                Assert.That(eyes.GetTextureOffset("_BaseMap").sqrMagnitude, Is.Positive, actor.name);
                actor.Speak(null);
                actor.asleep = true;
                actor.Tick(dt);
                Assert.That(Weight(actor, "aa"), Is.InRange(1f, 85f));
                Assert.That(eyes.GetTextureOffset("_BaseMap"), Is.EqualTo(Vector2.zero), actor.name);
                foreach (string key in new[] { "wide", "lookLeft", "lookRight", "lookUp", "lookDown" })
                    Assert.That(Weight(actor, key), Is.Zero, key);
                for (int i = 0; i < rate / 2; i++) actor.Tick(dt);
                Assert.That(Weight(actor, "aa"), Is.LessThan(.01f));
                Assert.That(Weight(actor, "blinkL"), Is.EqualTo(100));
                Assert.That(Weight(actor, "blinkR"), Is.EqualTo(100));
            }
        }
    }
}
