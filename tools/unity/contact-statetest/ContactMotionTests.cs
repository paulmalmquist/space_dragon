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
