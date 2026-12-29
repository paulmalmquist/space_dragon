using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>SD-185: Paul saw the left burner sit differently from the right. These keep the mirror honest.</summary>
    public sealed class WingMirrorMathTests
    {
        [Test] public void MirroringTwiceIsTheIdentity()
        {
            var q = Quaternion.Euler(23, -71, 140); var p = new Vector3(1.3f, -.4f, 2.2f);
            var qq = WingMirrorMath.Mirror(WingMirrorMath.Mirror(q));
            Assert.That(Quaternion.Angle(q, qq), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(p, WingMirrorMath.Mirror(WingMirrorMath.Mirror(p))), Is.LessThan(1e-6f));
        }

        [Test] public void AMirroredRotationMovesAMirroredPointToTheMirrorOfWhereTheOriginalGoes()
        {
            var rotations = new[] { Quaternion.Euler(10, 0, 0), Quaternion.Euler(0, 35, 0), Quaternion.Euler(0, 0, -60), Quaternion.Euler(33, -48, 116) };
            var point = new Vector3(.7f, .2f, -1.4f);
            foreach (var q in rotations)
            {
                Vector3 expected = WingMirrorMath.Mirror(q * point);
                Vector3 actual = WingMirrorMath.Mirror(q) * WingMirrorMath.Mirror(point);
                Assert.That(Vector3.Distance(expected, actual), Is.LessThan(1e-4f));
            }
        }

        [Test] public void ARestPairThatIsAlreadyMirroredHasNoGapAndAnOddOneIsCaught()
        {
            var left = Quaternion.Euler(12, 40, -25);
            Assert.That(WingMirrorMath.RestRotationGap(left, WingMirrorMath.Mirror(left)), Is.LessThan(.05f));
            Assert.That(WingMirrorMath.RestRotationGap(left, Quaternion.Euler(12, 40, -25)), Is.GreaterThan(WingMirrorMath.RestRotationToleranceDegrees));
            var p = new Vector3(1.5f, 1.4f, 1.15f);
            Assert.That(WingMirrorMath.RestPositionGap(p, new Vector3(-1.5f, 1.4f, 1.15f)), Is.LessThan(1e-6f));
            Assert.That(WingMirrorMath.RestPositionGap(p, new Vector3(-1.7f, 1.29f, .75f)), Is.GreaterThan(WingMirrorMath.RestPositionTolerance));
        }

        [Test] public void OnlyTheWingChainIsMirrored()
        {
            foreach (var name in new[] { "hand.l", "forearm.r", "arm_stretch.l", "c_hand_feather_master.r", "hand_feather_02.l", "shoulder.r" })
                Assert.True(WingMirrorMath.IsWingBone(name), name);
            foreach (var name in new[] { "socket_wing_l", "thigh_stretch.l", "foot.r", "tail_01.x", "head.x", "hand", "" })
                Assert.False(WingMirrorMath.IsWingBone(name), name);
        }
    }
}
