using NUnit.Framework;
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
                for (int i = 0; i < rate / 3; i++) actor.Tick(dt);
                Assert.That(Weight(actor, "aa"), Is.GreaterThan(90f));
                actor.Speak(null);
                actor.gaze = new Vector3(3, 2, 1);
                actor.asleep = true;
                actor.Tick(dt);
                Assert.That(Weight(actor, "aa"), Is.InRange(1f, 85f));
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
