using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Family;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class TripoPerformanceTests
    {
        private static float Weight(StoryRig actor, string shape)
        {
            var mesh = actor.skin.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
                if (mesh.GetBlendShapeName(i) == shape)
                    return actor.skin.GetBlendShapeWeight(i);
            throw new AssertionException(actor.name + " missing " + shape);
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
            foreach (var actor in family)
            {
                var id = actor.name.ToLowerInvariant();
                var source = FamilyFigure.For(id);
                Assert.That(actor.figure, Is.SameAs(source), id);
                Assert.That(actor.wardrobe, Is.EqualTo("tripo_" + id + ".home"));
                Assert.That(actor.Bones.Select(b => b.name), Is.EqualTo(source.Joints.Select(j => j.Name)), id);
                Assert.That(actor.clothing.bones, Is.EqualTo(actor.skin.bones), id);
                var face = actor.skin.sharedMesh;
                var packed = source.Instantiate(face.bindposes, _ => { });
                Assert.That(face.subMeshCount, Is.EqualTo(2), id);
                Assert.That(face.GetTriangles(1), Is.Not.Empty, id);
                Assert.That(face.GetTriangles(1).SequenceEqual(packed.Head.GetTriangles(1)), Is.True, id);
                Assert.That(face.colors32.Length, Is.EqualTo(face.vertexCount), id);
                Assert.That(face.colors32.SequenceEqual(packed.Head.colors32), Is.True, id);
                Assert.That(face.blendShapeCount, Is.EqualTo(30), id);
                Assert.That(Weight(actor, "suitFit"), Is.Zero, id);
            }
        }

        [Test]
        public void AHomeWardrobeCannotBeUsedWithSomeoneElsesPack()
        {
            var wardrobe = StoryFiles.Bytes("tripo_maria.home").Skip(4).Take(32).ToArray();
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
                var suit = new StorySuit(actor, actor.figure.Id + ".suit", paint, Color.white, Color.white, Color.white);
                var armor = suit.layer.sharedMesh;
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
