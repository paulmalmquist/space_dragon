using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class ThreatBearingTests
    {
        [TestCase(0, 0, -50, "BEHIND", 0, 1)]
        [TestCase(0, 0, 50, "AHEAD", 0, -1)]
        [TestCase(0, 80, 2, "ABOVE", 0, -1)]
        [TestCase(0, -80, -2, "BELOW", 0, 1)]
        [TestCase(-35, 0, -5, "LEFT", -1, 1)]
        [TestCase(35, 0, 5, "RIGHT", 1, -1)]
        [TestCase(25, 0, -25, "REAR RIGHT", 1, 1)]
        [TestCase(-25, 0, -25, "REAR LEFT", -1, 1)]
        [TestCase(25, 0, 25, "FRONT RIGHT", 1, -1)]
        [TestCase(-25, 0, 25, "FRONT LEFT", -1, -1)]
        public void FollowsTheRelativeRadarIncludingTheBlindSpot(float x,float y,float z,string label,int right,int down)
        {
            var cue = ThreatBearing.Locate(Vector3.zero,Quaternion.identity,null,new Vector3(x,y,z));
            Assert.AreEqual(label, cue.Label);
            Assert.AreEqual(1, cue.Direction.magnitude, 1e-5f);
            Assert.AreEqual(right, System.Math.Sign(cue.Direction.x));
            Assert.AreEqual(down, System.Math.Sign(cue.Direction.y));
            Assert.IsFalse(cue.Missile);
        }

        [Test]
        public void SeekerTakesPriorityOverALockAndClearsWithoutStaleBearing()
        {
            var ship = new Vector3(200, 110, 30);
            var turn = Quaternion.Euler(15, 90, 0);
            var incoming = ship + turn * new Vector3(0, 0, -70);
            var tracker = ship + turn * new Vector3(40, 0, 0);
            var launched = ThreatBearing.Locate(ship, turn, incoming, tracker);
            Assert.AreEqual("BEHIND", launched.Label);
            Assert.IsTrue(launched.Missile);
            var evaded = ThreatBearing.Locate(ship, turn, null, tracker);
            Assert.AreEqual("RIGHT", evaded.Label);
            Assert.IsFalse(evaded.Missile);
            Assert.IsNull(ThreatBearing.Locate(ship, turn, null, null).Label);
        }

        [Test]
        public void InvalidAndCoincidentSamplesDoNotCreateFalseDirection()
        {
            Assert.IsNull(ThreatBearing.Locate(Vector3.zero, Quaternion.identity, Vector3.zero, null).Label);
            Assert.IsNull(ThreatBearing.Locate(Vector3.zero, Quaternion.identity, null, new Vector3(float.NaN,0,0)).Label);
        }
    }
}
