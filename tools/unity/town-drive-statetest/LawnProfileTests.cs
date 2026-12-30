using NUnit.Framework;
using static SpaceDragon.TownDrive.Runtime.TownDriveLawn;

namespace SpaceDragon.TownDrive.Tests
{
    public class LawnProfileTests
    {
        [TestCase(3.076f)] // Left end of the bend in front of lot 04
        [TestCase(3.916f)] // Middle of the same lot
        [TestCase(4.25f)]  // No public walk over the turf
        public void GradingNeverCoversTheWalkOrDriveway(float border)
        {
            static float Slope(float d, float start, float end, float a, float b) =>
                a + (b-a)*(d-start)/(end-start);

            for (int i = 0; i <= 425; i++)
            {
                float d = i*.01f;
                float grass = YardHeight(0,d,border);
                float drive = d <= PadEnd ? DriveHeight : d >= CrossingStart ? CrossingTop :
                    Slope(d,PadEnd,CrossingStart,DriveHeight,CrossingTop);
                float path = d <= PadEnd ? PadHeight : d >= CrossingStart ? CrossingTop :
                    d <= PathBend ? Slope(d,PadEnd,PathBend,PadHeight,BendHeight) :
                    Slope(d,PathBend,CrossingStart,BendHeight,CrossingTop);
                Assert.That(drive-grass, Is.GreaterThan(.005f), $"drive at {d}");
                Assert.That(path-grass, Is.GreaterThan(.005f), $"path at {d}");
                if (d >= border) Assert.That(grass, Is.LessThan(WalkTop-.012f));
            }
        }

        [Test]
        public void RoadsideGrassRisesOnlyTowardsTheWalk()
        {
            Assert.That(VergeHeight(5.2f), Is.EqualTo(.025f).Within(.0001f));
            Assert.That(VergeHeight(3), Is.EqualTo(.025f).Within(.0001f));
            Assert.That(VergeHeight(2.3f), Is.InRange(.03f,.079f));
            Assert.That(VergeHeight(2), Is.LessThan(WalkTop-.012f));
            Assert.That(CrossingTop, Is.LessThan(WalkTop));
            Assert.That(RoadEnd, Is.InRange(.025f,.035f));
        }

        [Test]
        public void SodMeetsTheGroundAtOpenEnds()
        {
            Assert.That(YardHeight(0,1,4.25f), Is.EqualTo(.18f).Within(.0001f));
            Assert.That(YardHeight(-10,1,4.25f), Is.LessThan(-.07f));
            Assert.That(YardHeight(10,1,4.25f), Is.LessThan(-.07f));
            Assert.That(YardHeight(0,4.25f,4.25f), Is.LessThan(-.07f));
        }
    }
}
