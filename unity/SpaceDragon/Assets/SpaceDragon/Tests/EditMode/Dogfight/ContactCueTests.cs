using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class ContactCueTests
    {
        [TestCase(false, 640, 360, 604.8f, 180)]
        [TestCase(false, 2560, 1080, 2419.2f, 540)]
        [TestCase(true, 640, 360, 556.8f, 180)]
        [TestCase(true, 2560, 1080, 2227.2f, 540)]
        public void RightContactUsesSideAtEveryDepth(bool cockpit, int width, int height, float x, float y)
        {
            foreach (float depth in new[] { 100f, 0f, -100f })
            {
                Assert.That(ContactCue.TryPlace(new Vector3(40, 0, depth), width, height, cockpit,
                    out var point, out var direction), Is.True);
                AssertPoint(point, x, y);
                AssertPoint(direction, 1, 0);
            }
        }

        [TestCase(false, 302.4f)]
        [TestCase(true, 241.2f)]
        public void DirectlyAsternUsesLowerEdgeInsteadOfCenter(bool cockpit, float edgeY)
        {
            Assert.That(ContactCue.TryPlace(new Vector3(0, 0, -40), 640, 360, cockpit,
                out var point, out var direction), Is.True);
            AssertPoint(point, 320, edgeY);
            AssertPoint(direction, 0, 1);
        }

        [TestCase(false, 183.2f, 43.2f)]
        [TestCase(true, 168.8f, 28.8f)]
        public void HighLeftContactKeepsItsBearingInAShortWindow(bool cockpit, float x, float y)
        {
            Assert.That(ContactCue.TryPlace(new Vector3(-40, 40, 10), 640, 360, cockpit,
                out var point, out var direction), Is.True);
            AssertPoint(point, x, y);
            AssertPoint(direction, -.707107f, -.707107f);
        }

        [Test]
        public void AheadBehindAndBelowTheCockpitSillUseDifferentHudPaths()
        {
            Assert.That(ContactCue.OnScreen(new Vector3(.5f, .5f, 20), true), Is.True);
            Assert.That(ContactCue.OnScreen(new Vector3(.5f, .5f, -20), true), Is.False);
            Assert.That(ContactCue.OnScreen(new Vector3(.5f, .25f, 20), true), Is.False);
            Assert.That(ContactCue.OnScreen(new Vector3(.5f, .25f, 20), false), Is.True);
        }

        [Test]
        public void InvalidOrCoincidentContactsProduceNoArrow()
        {
            Assert.That(ContactCue.TryPlace(new Vector3(float.NaN, 0, -20), 640, 360, false, out _, out _), Is.False);
            Assert.That(ContactCue.TryPlace(Vector3.zero, 640, 360, false, out _, out _), Is.False);
            Assert.That(ContactCue.TryPlace(new Vector3(0, 0, -20), 0, 360, false, out _, out _), Is.False);
        }

        static void AssertPoint(Vector2 point, float x, float y)
        {
            Assert.That(point.x, Is.EqualTo(x).Within(.001f));
            Assert.That(point.y, Is.EqualTo(y).Within(.001f));
        }
    }
}
