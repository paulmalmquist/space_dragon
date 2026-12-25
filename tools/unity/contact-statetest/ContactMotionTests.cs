using NUnit.Framework;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class ContactMotionTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void OpposingKeysCancelTravelButStillRequireRelease(int axis)
        {
            ContactMotion frame = default;
            frame.AddKeys(axis == 0, axis == 0, axis == 1, axis == 1, axis == 2, axis == 2, 1f / 60);
            Assert.That((frame.Side, frame.Forward, frame.Yaw), Is.EqualTo((0f, 0f, 0f)));
            Assert.That(frame.Held, Is.True);
            frame = default;
            frame.AddKeys(axis == 0, false, axis == 1, false, axis == 2, false, 1f / 60);
            Assert.That(frame.Held, Is.True);
            Assert.That(default(ContactMotion).Held, Is.False);
        }

        [Test] public void StickCannotCancelAKeyToBypassRelease()
        {
            ContactMotion frame = default;
            frame.AddKeys(false, false, true, false, false, false, 1f / 60);
            frame.AddSticks(0, -1, 0, 0, 1f / 60);
            Assert.That(frame.Forward, Is.Zero);
            Assert.That(frame.Held, Is.True);
        }

        [TestCase(0f)]
        [TestCase(1f / 30)]
        [TestCase(1f / 60)]
        [TestCase(1f / 240)]
        public void ReleaseTestsStickPositionBeforeApplyingFrameTime(float dt)
        {
            ContactMotion frame = default;
            frame.AddSticks(0, 0, .2f, 0, dt);
            Assert.That(frame.Held, Is.True);
            Assert.That(frame.Yaw, Is.EqualTo(20 * dt).Within(1e-6f));
            frame = default;
            frame.AddSticks(.05f, .05f, 0, -.05f, dt);
            Assert.That(frame.Held, Is.False);
        }

        [Test] public void StickThresholdUsesBothComponentsOfEachStick()
        {
            ContactMotion frame = default;
            frame.AddSticks(.08f, .08f, 0, 0, 1f / 60);
            Assert.That(frame.Held, Is.True);
            frame = default;
            frame.AddSticks(0, 0, -.08f, .08f, 1f / 60);
            Assert.That(frame.Held, Is.True);
        }

        [Test] public void ReleasedSticksProduceNeitherTravelNorLook()
        {
            ContactMotion frame = default;
            frame.AddSticks(.09f, .01f, -.01f, .09f, 1f / 60);
            Assert.That(frame.Held, Is.False);
            Assert.That((frame.Side, frame.Forward, frame.Yaw, frame.Pitch), Is.EqualTo((0f, 0f, 0f, 0f)));
        }

        [Test] public void ActiveStickDoesNotWakeDriftOnTheOtherStick()
        {
            ContactMotion frame = default;
            frame.AddSticks(.3f, -.4f, .09f, 0, .02f);
            Assert.That((frame.Side, frame.Forward, frame.Yaw, frame.Pitch), Is.EqualTo((.3f, -.4f, 0f, 0f)));
            frame = default;
            frame.AddSticks(.09f, 0, .5f, -.25f, .02f);
            Assert.That((frame.Side, frame.Forward, frame.Yaw, frame.Pitch), Is.EqualTo((0f, 0f, 1f, -.5f)));
        }

        [Test] public void AllThreeScanChoicesFitBetweenTheHintAndGuide()
        {
            foreach (int width in new[] { 320, 390, 470, 640, 800, 1280, 1920 })
            foreach (int height in new[] { 180, 240, 263, 264, 360, 720, 844, 1080 })
            foreach (bool measurements in new[] { false, true })
            {
                var panel = new ContactScanLayout(width, height, measurements);
                Assert.That(panel.Top, Is.GreaterThan(46), "Clear the sound and pause buttons.");
                Assert.That(panel.Top + panel.Height, Is.LessThanOrEqualTo(height));
                Assert.That(panel.ChoiceTop, Is.GreaterThan(panel.Top + 3 + panel.TitleHeight));
                Assert.That(panel.ChoiceWidth, Is.GreaterThanOrEqualTo(84));
                Assert.That(panel.ChoiceHeight, Is.GreaterThanOrEqualTo(32));
                for (int i = 0; i < 3; i++)
                {
                    Assert.That(panel.ChoiceLeft(i), Is.GreaterThanOrEqualTo(panel.ContentLeft));
                    int right = panel.ChoiceLeft(i) + panel.ChoiceWidth;
                    Assert.That(right, Is.LessThanOrEqualTo(panel.ContentLeft + panel.ContentWidth));
                    if (i < 2) Assert.That(right, Is.LessThan(panel.ChoiceLeft(i + 1)));
                }
                Assert.That(panel.GuideTop, Is.GreaterThanOrEqualTo(panel.ChoiceTop + panel.ChoiceHeight));
                Assert.That(panel.MetricsTop, Is.GreaterThanOrEqualTo(panel.GuideTop + panel.GuideHeight));
                Assert.That(panel.MetricsHeight > 0, Is.EqualTo(measurements));
                Assert.That(panel.MetricsTop + panel.MetricsHeight, Is.LessThanOrEqualTo(panel.Top + panel.Height));
            }
        }

        [Test] public void MixedInputsKeepTheirExistingSignsAndSpeeds()
        {
            ContactMotion frame = default;
            frame.AddKeys(false, true, true, false, false, true, .02f);
            frame.AddSticks(.4f, -.25f, .5f, -.3f, .02f);
            Assert.That(frame.Side, Is.EqualTo(-.6f).Within(1e-6f));
            Assert.That(frame.Forward, Is.EqualTo(.75f));
            Assert.That(frame.Yaw, Is.EqualTo(-.8f).Within(1e-6f));
            Assert.That(frame.Pitch, Is.EqualTo(-.6f).Within(1e-6f));
            Assert.That(frame.Held, Is.True);
        }
    }
}
