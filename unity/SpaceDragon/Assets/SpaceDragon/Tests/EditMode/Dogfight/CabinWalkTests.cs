using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class CabinWalkTests
    {
        static void Hold(CabinWalk walk, Vector2 move, int frames, int hz = 60)
        {
            for (int i = 0; i < frames; ++i)
                walk.Tick(move, Vector2.zero, 1f / hz);
        }

        [Test]
        public void HatchViewReturnsOnResetAndStarboardShieldIsReachable()
        {
            var walk = new CabinWalk();
            Assert.That(walk.Walking, Is.False);
            Assert.That(walk.Nearby, Is.Zero);
            walk.Tick(Vector2.zero, new Vector2(90, 0), 1f/60);
            Assert.That(walk.Nearby, Is.EqualTo(6));
            Hold(walk, Vector2.up, 90);
            Assert.That(walk.Position.x, Is.EqualTo(.425f).Within(.001f));
            walk.Reset();
            Assert.That(walk.Walking, Is.False);
            Assert.That(walk.Position, Is.EqualTo(CabinWalk.Location(0)));
            Assert.That(walk.Yaw, Is.Zero);
            Assert.That(walk.Pitch, Is.EqualTo(-8));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        [TestCase(240)]
        public void StraightWalkClearsPilotAndCanUseDriveThenReturnToNose(int hz)
        {
            var walk = new CabinWalk();
            for (int i = 0; i < 3*hz; ++i)
            {
                walk.Tick(Vector2.up, Vector2.zero, 1f/hz);
                var p = walk.Position;
                if (p.z >= 1.5f && p.z <= 2.1f)
                    Assert.That(p.x, Is.LessThanOrEqualTo(-.4899f));
                if (p.z >= 3.6f && p.z <= 4.2f)
                    Assert.That(Mathf.Abs(p.x), Is.LessThanOrEqualTo(.5601f));
            }
            Assert.That(walk.Position.z, Is.EqualTo(6.274f).Within(.004f));
            Assert.That(walk.Nearby, Is.EqualTo(5));
            Hold(walk, Vector2.up, hz, hz);
            Assert.That(walk.Position.z, Is.EqualTo(7.21f).Within(.001f));
            Assert.That(walk.Nearby, Is.EqualTo(5));
            Hold(walk, Vector2.down, 4*hz, hz);
            Assert.That(walk.Position.z, Is.EqualTo(.4f).Within(.001f));
        }

        [TestCase(65, -90, 1)]
        [TestCase(65, 90, 2)]
        [TestCase(129, -90, 3)]
        [TestCase(129, 90, 4)]
        public void SideConsoleRequiresWalkingIntoRangeAndFacingIt(int frames, int yaw, int station)
        {
            var walk = new CabinWalk();
            Hold(walk, Vector2.up, frames);
            Hold(walk, Vector2.right, 16);
            Hold(walk, Vector2.zero, 25);
            Assert.That(walk.Nearby, Is.Zero);
            walk.Tick(Vector2.zero, new Vector2(yaw, 0), 1f/60);
            Assert.That(walk.Nearby, Is.EqualTo(station));
            Hold(walk, Vector2.up, 90);
            Assert.That(Mathf.Abs(walk.Position.x), Is.EqualTo(1.19f).Within(.001f));
            walk.Tick(Vector2.zero, new Vector2(0, 130), 1f/60);
            Assert.That(walk.Pitch, Is.EqualTo(65));
            Assert.That(walk.Nearby, Is.Zero);
        }

        [Test]
        public void ShieldOperatorLeavesAPathAroundThePilot()
        {
            var walk = new CabinWalk();
            Hold(walk, Vector2.down, 60);
            Hold(walk, Vector2.right, 60);
            Assert.That(walk.Position.x, Is.EqualTo(.425f).Within(.001f));
            Assert.That(walk.Position.z, Is.EqualTo(.4f).Within(.001f));
            for (int i = 0; i < 120; ++i)
            {
                walk.Tick(Vector2.up, Vector2.zero, 1f/60);
                var p = walk.Position;
                Assert.That(new Vector2(p.x-1.1f,p.z-1.8f).magnitude, Is.AtLeast(.5549f));
            }
            Assert.That(walk.Position.z, Is.GreaterThan(3));
        }

        [Test]
        public void OccupiedHatchAndSeatedFeetStayClearOfTheWalk()
        {
            var walk=new CabinWalk();
            for (int step=0;step<470;step++)
            {
                walk.Tick(step<230 ? Vector2.up : Vector2.down,Vector2.zero,1f/60);
                Vector3 p=walk.Position;
                if (p.z>=1.08f && p.z<=2.1f) Assert.That(Mathf.Abs(p.x),Is.AtLeast(.4899f));
                if (p.z>=3.33f && p.z<=4.2f || p.z>=5.32f && p.z<=6.3f)
                    Assert.That(Mathf.Abs(p.x),Is.AtMost(.5601f));
                Assert.That(new Vector2(p.x-.987f,p.z-.91f).magnitude,Is.GreaterThan(.47f));
            }
        }

        [Test]
        public void ShortcutClearsOccupiedPilotHead()
        {
            for (int i=0;i<=120;i++)
            {
                Vector3 eye=CabinWalk.Transfer(new Vector3(.29f,1.23f,.91f), new Vector3(0,1.46f,6.45f),i/120f);
                if (eye.z>1.38f && eye.z<1.98f) Assert.That(eye.y,Is.GreaterThan(1.65f));
            }
        }

        [Test]
        public void StoppingForAStationKeepsTheWalkPose()
        {
            var walk = new CabinWalk();
            Hold(walk, Vector2.up, 50);
            walk.Tick(Vector2.zero, new Vector2(80, 5), 1f/60);
            Vector3 before = walk.Position;
            walk.Stop();
            Hold(walk, Vector2.zero, 60);
            Assert.That(walk.Position, Is.EqualTo(before));
            Assert.That(walk.Yaw, Is.EqualTo(80));
            Assert.That(walk.Pitch, Is.EqualTo(-3));
        }

        [Test]
        public void ShortcutPassesOverThePilotAndAroundTheCore()
        {
            var shield = new Vector3(.29f, 1.23f, .91f);
            var drive = new Vector3(0, 1.46f, 6.45f);
            var corner = new Vector3(1.03f, CabinWalk.Eye, 1.24f);
            for (int i = 0; i <= 240; ++i)
            {
                float t = i/240f;
                Vector3 eye = CabinWalk.Transfer(shield, drive, t);
                if (eye.z > 1.4f && eye.z < 2.2f)
                    Assert.That(eye.y, Is.AtLeast(1.37f));
                eye = CabinWalk.Transfer(corner, drive, t);
                Assert.That(new Vector2(eye.x-1.1f,eye.z-1.8f).magnitude, Is.AtLeast(.43f));
            }
        }
    }
}
