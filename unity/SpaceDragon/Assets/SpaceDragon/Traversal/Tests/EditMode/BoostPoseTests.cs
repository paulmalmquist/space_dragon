using NUnit.Framework;

namespace SpaceDragon.Traversal.Tests
{
    public sealed class BoostPoseTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(240)]
        public void BothFeetStayLoadedThroughoutThePush(int hz)
        {
            int held = 0;
            float lastSupport = 0, lastCarry = 1;
            float end = (float)LukeArenaData.Create().rules.tossPose;
            for (int frame = 0; frame <= hz; frame++)
            {
                float age = (float)frame / hz;
                var pose = new BoostPose(age);
                if (pose.Contact)
                {
                    held++;
                    Assert.AreEqual(1, pose.Support);
                    Assert.AreEqual(1, pose.Carry);
                    Assert.AreEqual(0, pose.FollowThrough);
                }
                if (age < BoostPose.CatchAt) Assert.GreaterOrEqual(pose.Support, lastSupport);
                if (age > BoostPose.ReleaseAt) Assert.LessOrEqual(pose.Support, lastSupport);
                Assert.LessOrEqual(pose.Carry, lastCarry);
                if (age >= end) Assert.AreEqual(0, pose.Carry);
                lastSupport = pose.Support;
                lastCarry = pose.Carry;
            }
            Assert.That((float)held / hz, Is.EqualTo(BoostPose.ReleaseAt - BoostPose.CatchAt).Within(1f / hz));
        }

        [Test]
        public void ParentStartsTheDriveBeforeLukeStraightensHisLegs()
        {
            var catchPose = new BoostPose(BoostPose.CatchAt);
            Assert.AreEqual(0, catchPose.Drive);
            Assert.AreEqual(0, catchPose.Push);
            var loaded = new BoostPose(.14f);
            Assert.Greater(loaded.Drive, 0);
            Assert.AreEqual(0, loaded.Push);
            var free = new BoostPose(.40f);
            Assert.AreEqual(0, free.Support);
            Assert.Greater(free.Carry, 0);
            Assert.AreEqual(0, new BoostPose(BoostPose.FreeAt).Carry);
        }
    }
}
