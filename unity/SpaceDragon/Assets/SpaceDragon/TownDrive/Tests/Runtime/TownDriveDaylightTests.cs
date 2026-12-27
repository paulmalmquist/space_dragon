using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveDaylightTests
    {
        [Test]
        public void CloudCoverWrapsAcrossBothAxesWithClearAndShadedPatches()
        {
            float min = 1, max = 0;
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 24; x++)
            {
                float u = x/24f, v = y/24f;
                float cover = TownDriveDaylight.Cover(u, v);
                Assert.That(cover, Is.InRange(0f, 1f));
                Assert.That(TownDriveDaylight.Cover(u+1, v), Is.EqualTo(cover).Within(.0001f));
                Assert.That(TownDriveDaylight.Cover(u, v-1), Is.EqualTo(cover).Within(.0001f));
                min = Mathf.Min(min, cover);
                max = Mathf.Max(max, cover);
            }
            Assert.That(min, Is.LessThan(.1f));
            Assert.That(max, Is.GreaterThan(.9f));
        }

        [Test]
        public void AislePoolsLeaveOneLightForTheMovingSignalAndReleaseItAfterPickup()
        {
            var host = new GameObject("Garden lighting check");
            try
            {
                using var nursery = new TownDriveNursery(host.transform);
                nursery.Show(true);
                var lamps = host.GetComponentsInChildren<Light>();
                Assert.That(lamps.Length, Is.EqualTo(4));
                Light source = null;
                int pools = 0;
                foreach (var lamp in lamps)
                {
                    Assert.That(lamp.shadows, Is.EqualTo(LightShadows.None));
                    if (lamp.name == "Signal spill") { source = lamp; continue; }
                    Assert.That(lamp.type, Is.EqualTo(LightType.Spot));
                    Assert.That(lamp.transform.forward.y, Is.LessThan(-.99f));
                    Assert.That(lamp.range, Is.GreaterThan(lamp.transform.position.y));
                    pools++;
                }
                Assert.That(pools, Is.EqualTo(3));
                Assert.That(source, Is.Not.Null);
                nursery.Pose(2, 1, false, 0);
                float start = source.transform.position.y;
                nursery.Pose(2.50, 1, true, 2);
                Assert.That(source.transform.position.y, Is.GreaterThan(start + .15f));
                nursery.Pose(3, 1, true, 2);
                Assert.That(source.enabled, Is.False);
                nursery.Show(false);
                Assert.That(host.GetComponentsInChildren<Light>(), Is.Empty);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
