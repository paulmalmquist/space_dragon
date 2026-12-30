using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    public sealed class ClimbStrokeTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(240)]
        public void PlantStaysOnWallRegardlessOfFrameRate(int hz)
        {
            foreach (double direction in new[] { -1.0, 1.0 })
            foreach (double shift in new[] { .0, .5, .27, .77 })
            {
                double previous = 0;
                bool gripping = false;
                int grips = 0;
                for (int i = 0; i <= hz * 2; i++)
                {
                    double travel = i * 3.4 / hz;
                    var limb = new ClimbStroke(travel / 1.35, shift);
                    double position = direction * (travel + limb.Offset * 1.35);
                    if (limb.Planted && !gripping) grips++;
                    if (limb.Planted && gripping)
                        Assert.That(position, Is.EqualTo(previous).Within(.000001));
                    if (limb.Planted) Assert.That(limb.Clearance, Is.Zero);
                    gripping = limb.Planted;
                    previous = position;
                }
                Assert.That(grips, Is.GreaterThanOrEqualTo(5));
            }
        }

        [Test]
        public void AlternatingHandsClearWallAndReturnAtRest()
        {
            var first = new ClimbStroke(.11, 0);
            var other = new ClimbStroke(.11, .5);
            Assert.That(first.Planted && !other.Planted);
            Assert.That(other.Clearance, Is.GreaterThan(.95));
            const double epsilon = .00001;
            var before = new ClimbStroke(1 - epsilon, 0);
            var after = new ClimbStroke(1 + epsilon, 0);
            Assert.That(before.Offset - epsilon, Is.EqualTo(after.Offset + epsilon).Within(1e-8));
        }
    }
}
