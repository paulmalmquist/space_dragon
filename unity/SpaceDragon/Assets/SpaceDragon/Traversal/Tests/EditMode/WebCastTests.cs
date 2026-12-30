using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    public sealed class WebCastTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(240)]
        public void CastLoadsAndReleasesAtDifferentFrameRates(int rate)
        {
            var web = new WebCast();
            double dt = 1.0 / rate;
            web.Step(true, dt, 12, 0);
            Assert.That(web.Reach, Is.GreaterThan(0).And.LessThan(1));
            for (int i = 1; i < rate; i++) web.Step(true, dt, 12, 0);
            Assert.That(web.Reach, Is.EqualTo(1).Within(1e-5));
            Assert.That(web.Slack, Is.LessThan(.001));
            for (int i = 0; i < rate; i++) web.Step(true, dt, 12, .2);
            Assert.That(web.Slack, Is.GreaterThan(.4));
            web.Step(false, dt, 12, 0);
            Assert.That(web.Reach, Is.GreaterThan(0).And.LessThan(1));
            for (int i = 0; i < rate; i++) web.Step(false, dt, 12, 0);
            Assert.That(web.Visible, Is.False);
        }

        [Test]
        public void EarlyReleaseOnlyRetractsWhatWasCast()
        {
            var web = new WebCast();
            web.Step(true, .023, 10, 0);
            double extent = web.Reach;
            web.Step(false, .01, 10, 0);
            Assert.That(web.Reach, Is.LessThan(extent));
            web.Step(true, .016, 4, 0);
            web.Reset();
            Assert.That(web.Visible, Is.False);
            Assert.That(web.Slack, Is.Zero);
        }
    }
}
