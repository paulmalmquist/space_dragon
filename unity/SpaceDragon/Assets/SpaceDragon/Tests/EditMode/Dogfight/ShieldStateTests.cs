using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class ShieldStateTests
    {
        const ShieldArc Front = ShieldArc.Front, Back = ShieldArc.Back;
        const ShieldArc Left = ShieldArc.Left, Right = ShieldArc.Right;
        ShieldState shield;

        [SetUp]
        public void SetUp() => shield = new ShieldState();

        [Test]
        public void AHitMatchingPartiallyRegeneratedHealthCanAlwaysBeMended()
        {
            for (int frame=1; frame<60; frame++)
            {
                shield.Reset();
                shield.Absorb(Front, 45, false, out _);
                shield.Tick(3);
                for (int i=0; i<frame; i++) shield.Tick(1f/60);
                float damage=shield.Health(Front);
                Assert.That(shield.Absorb(Front, damage, false, out _), Is.Zero);
                Assert.That(shield.Health(Front), Is.Zero);
                Assert.That(shield.MendArc, Is.EqualTo(Front));
            }
        }

        [TestCase(.2f, 1f, Front)]
        [TestCase(.2f, -1f, Back)]
        [TestCase(-1f, -.4f, Left)]
        [TestCase(1f, -.4f, Right)]
        public void LocalBearingAbsorbsOnlyFromTheHitArc(float x, float z, ShieldArc expected)
        {
            var arc = ShieldState.Direction(new Vector3(x, 3, z));
            Assert.That(arc, Is.EqualTo(expected));
            Assert.That(shield.Absorb(arc, 35, true, out bool reflected), Is.Zero);
            Assert.That(reflected, Is.False);
            Assert.That(shield.Health(arc), Is.EqualTo(65));
            Assert.That(shield.Absorb(arc, 80, false, out _), Is.EqualTo(15));
            Assert.That(shield.Absorb(arc, 10, true, out _), Is.EqualTo(10));
            for (int i = 0; i < 4; i++)
                Assert.That(shield.Health((ShieldArc)i), Is.EqualTo(i == (int)expected ? 0 : 100));
        }

        [Test]
        public void FocusConservesCurrentChargeEvenWithDamageAndAugment()
        {
            Assert.That(shield.Focus(Front), Is.True);
            Assert.That(shield.Health(Front), Is.EqualTo(150));
            Assert.That(shield.Health(Back), Is.EqualTo(50));
            Assert.That(shield.Focus(Left), Is.False);
            Assert.That(shield.Focused, Is.EqualTo(Front));
            shield.Absorb(Front, 88, true, out _);
            shield.Absorb(Back, 45, true, out _);
            shield.SetCabin(true);
            shield.TryAugment();
            for (int i = 0; i < 12; i++)
            {
                var arc = i % 2 == 0 ? Back : Front;
                shield.Focus(arc);
                Assert.That(shield.Capacity(arc), Is.EqualTo(300));
                Assert.That(shield.Health(Front) + shield.Health(Back), Is.EqualTo(134));
                Assert.That(shield.Health(Front), Is.LessThanOrEqualTo(shield.Capacity(Front)));
                Assert.That(shield.Health(Back), Is.LessThanOrEqualTo(shield.Capacity(Back)));
                shield.Focus(arc);
                Assert.That(shield.Focused, Is.Null);
                Assert.That(shield.Health(Front) + shield.Health(Back), Is.EqualTo(134));
            }
            Assert.That(shield.Health(Left), Is.EqualTo(200));
        }

        [TestCase(60)]
        [TestCase(240)]
        public void DelayAndPowerRateApplyIndependentlyPerArc(int hz)
        {
            shield.Absorb(Front, 50, true, out _);
            for (int i = 0; i < hz * 2; i++) shield.Tick(1f / hz);
            shield.Absorb(Right, 50, true, out _);
            for (int i = 0; i < hz * 2; i++) shield.Tick(1f / hz);
            Assert.That(shield.Health(Front), Is.EqualTo(58).Within(.001));
            Assert.That(shield.Health(Right), Is.EqualTo(50));
            for (int i = 0; i < hz * 2; i++) shield.Tick(1f / hz, true);
            Assert.That(shield.Health(Front), Is.EqualTo(82).Within(.001));
            Assert.That(shield.Health(Right), Is.EqualTo(62).Within(.001));
            shield.Tick(10);
            Assert.That(shield.Health(Right), Is.EqualTo(100));
        }

        [Test]
        public void VisitorChargeAndThirtySecondCooldownAreIndependent()
        {
            Assert.That(shield.TryAugment(), Is.False);
            shield.SetCabin(true);
            Assert.That(shield.TryAugment(true), Is.False);
            Assert.That(shield.TryAugment(), Is.True);
            Assert.That(shield.Charged, Is.False);
            shield.SetCabin(true);
            shield.Tick(30);
            Assert.That(shield.TryAugment(), Is.False);
            shield.SetCabin(false);
            shield.SetCabin(true);
            Assert.That(shield.TryAugment(), Is.True);
            shield.SetCabin(false);
            shield.SetCabin(true);
            Assert.That(shield.Charged, Is.True);
            shield.Tick(29);
            Assert.That(shield.TryAugment(), Is.False);
            shield.Tick(1);
            Assert.That(shield.TryAugment(), Is.True);
        }

        [TestCase(60)]
        [TestCase(240)]
        public void AugmentDoublesExistingHealthAndRegeneratesImmediately(int hz)
        {
            shield.Absorb(Left, 75, true, out _);
            shield.SetCabin(true);
            shield.TryAugment();
            Assert.That(shield.Health(Left), Is.EqualTo(50));
            Assert.That(shield.Capacity(Left), Is.EqualTo(200));
            shield.SetCabin(false);
            Assert.That(shield.CoversFlyer(40), Is.True);
            Assert.That(shield.CoversFlyer(40.01f), Is.False);
            Assert.That(shield.CoversFlyer(-1), Is.False);
            for (int i = 0; i < hz; i++) shield.Tick(1f / hz);
            Assert.That(shield.Health(Left), Is.EqualTo(58).Within(.001));
            shield.Absorb(Left, 8, true, out _);
            for (int i = 0; i < hz * 5; i++) shield.Tick(1f / hz);
            Assert.That(shield.Augmented, Is.False);
            Assert.That(shield.CoversFlyer(0), Is.False);
            Assert.That(shield.Health(Left), Is.EqualTo(45).Within(.001));
            Assert.That(shield.Cooldown, Is.EqualTo(24).Within(.001));
        }

        [Test]
        public void EveryFourthInterceptedBoltReflectsAndOtherDamageDoesNotCount()
        {
            shield.SetCabin(true);
            shield.TryAugment();
            Assert.That(shield.Absorb(Right, 230, false, out _), Is.EqualTo(30));
            Assert.That(shield.Absorb(Right, 10, true, out bool bypass), Is.EqualTo(10));
            Assert.That(bypass, Is.False);
            for (int shot = 1; shot <= 8; shot++)
            {
                Assert.That(shield.Absorb(Front, 5, true, out bool reflected), Is.Zero);
                Assert.That(reflected, Is.EqualTo(shot % 4 == 0));
            }
            Assert.That(shield.Reflections, Is.EqualTo(2));
            Assert.That(shield.Health(Front), Is.EqualTo(170));
            shield.Tick(6);
            for (int i = 0; i < 4; i++)
            {
                shield.Absorb(Front, 5, true, out bool reflected);
                Assert.That(reflected, Is.False);
            }
        }

        [Test]
        public void ShortAugmentedBurstsStillReflectOneInFourAcrossVisits()
        {
            shield.SetCabin(true);
            shield.TryAugment();
            for (int i = 0; i < 3; i++) shield.Absorb(Left, 1, true, out _);
            shield.SetCabin(false);
            shield.Tick(30);
            shield.SetCabin(true);
            shield.TryAugment();
            shield.Absorb(Right, 1, true, out bool reflected);
            Assert.That(reflected, Is.True);
            shield.Reset();
            Assert.That(shield.Reflections, Is.Zero);
        }

        [Test]
        public void LateImpactPreservesTheRestOfItsDelayAfterAugmentEnds()
        {
            shield.SetCabin(true);
            shield.TryAugment();
            shield.Tick(5.5f);
            shield.Absorb(Front, 100, true, out _);
            shield.Tick(3.5f);
            // Half a second at doubled capacity, then a half-second after the delay.
            Assert.That(shield.Health(Front), Is.EqualTo(56));
            Assert.That(shield.Cooldown, Is.EqualTo(21));
        }

        [Test]
        public void FiveLitVerticesMendOneBrokenArcWithoutLosingProgress()
        {
            shield.Absorb(Right, 101, true, out _);
            shield.Tick(5);
            Assert.That(shield.Health(Right), Is.EqualTo(16));
            Assert.That(shield.MendArc, Is.EqualTo(Right));
            Assert.That(shield.Trace(shield.NextVertex), Is.False);
            shield.SetCabin(true);
            int start = shield.NextVertex;
            Assert.That(shield.Trace(start), Is.True);
            Assert.That(shield.Trace(start), Is.False);
            Assert.That(shield.Progress, Is.EqualTo(1));
            shield.Absorb(Front, 100, true, out _);
            shield.SetCabin(false);
            shield.SetCabin(true);
            for (int i = 1; i < 5; i++)
            {
                Assert.That(shield.MendArc, Is.EqualTo(Right));
                Assert.That(shield.Trace((start + i) % 6), Is.True);
            }
            Assert.That(shield.Health(Right), Is.EqualTo(100));
            Assert.That(shield.MendArc, Is.EqualTo(Front));
            Assert.That(shield.Progress, Is.Zero);
            Assert.That(shield.Mends, Is.EqualTo(1));
            shield.Tick(16);
            Assert.That(shield.MendArc, Is.Null);
            Assert.That(shield.Trace(-1), Is.False);
            Assert.That(shield.Mends, Is.EqualTo(1));
        }

        [TestCase(60)]
        [TestCase(240)]
        public void SidekickMendsOneArcEveryThreeSecondsAndOnlyAugmentsOnRequest(int hz)
        {
            shield.Reset(MariaRole.Sidekick);
            shield.Absorb(Back, 105, false, out _);
            shield.Absorb(Left, 105, false, out _);
            shield.SetCabin(true);
            Assert.That(shield.Trace(shield.NextVertex), Is.False);
            Assert.That(shield.TryAugment(), Is.False);
            shield.SetCabin(false);
            for (int i = 1; i < 3 * hz; i++) shield.Tick(1f / hz);
            Assert.That(shield.Mends, Is.Zero);
            Assert.That(shield.Progress, Is.EqualTo(4));
            shield.Tick(1f / hz);
            Assert.That(shield.Health(Back), Is.EqualTo(100));
            Assert.That(shield.Mends, Is.EqualTo(1));
            shield.Tick(3);
            Assert.That(shield.Mends, Is.EqualTo(2));
            Assert.That(shield.Augmented, Is.False);
            Assert.That(shield.TryAugment(true), Is.True);
        }

        [Test]
        public void ReturningSuitRestoresOneChargeWithoutClearingTheCooldown()
        {
            shield.Reset(MariaRole.Sidekick);
            Assert.That(shield.TryAugment(true), Is.True);
            shield.Tick(10, mariaAway: true);
            Assert.That(shield.Charged, Is.False);
            shield.RechargeOnReturn();
            shield.RechargeOnReturn();
            Assert.That(shield.Charged, Is.True);
            Assert.That(shield.Inside, Is.False);
            Assert.That(shield.Cooldown, Is.EqualTo(20));
            Assert.That(shield.TryAugment(true), Is.False);
            shield.Tick(20);
            Assert.That(shield.TryAugment(true), Is.True);
            shield.Tick(30);
            Assert.That(shield.TryAugment(true), Is.False);
            shield.Reset(MariaRole.Absent);
            shield.RechargeOnReturn();
            Assert.That(shield.Charged, Is.False);
        }

        [Test]
        public void DeployedSidekickPausesTraceWhileTheArcStillRegenerates()
        {
            shield.Reset(MariaRole.Sidekick);
            shield.Absorb(Front, 100, false, out _);
            shield.Tick(.75f);
            Assert.That(shield.Progress, Is.EqualTo(1));
            shield.Tick(4, powered: true, mariaAway: true);
            Assert.That(shield.Health(Front), Is.EqualTo(21));
            Assert.That(shield.Progress, Is.EqualTo(1));
            Assert.That(shield.Mends, Is.Zero);
            shield.Tick(2.25f);
            Assert.That(shield.Mends, Is.EqualTo(1));
            Assert.That(shield.Health(Front), Is.EqualTo(100));
        }

        [Test]
        public void ResetClearsDamageAndAbsentMariaLeavesOnlyOrdinaryShieldControls()
        {
            shield.Focus(Back);
            shield.SetCabin(true);
            shield.TryAugment();
            shield.Absorb(Front, 200, true, out _);
            shield.Trace(shield.NextVertex);
            shield.Reset(MariaRole.Absent);
            Assert.That(shield.Inside || shield.Augmented || shield.Charged, Is.False);
            Assert.That(shield.Cooldown, Is.Zero);
            Assert.That(shield.Focused, Is.Null);
            Assert.That(shield.MendArc, Is.Null);
            Assert.That(shield.Progress, Is.Zero);
            Assert.That(shield.Health(Front), Is.EqualTo(100));
            shield.SetCabin(true);
            Assert.That(shield.TryAugment() || shield.TryAugment(true), Is.False);
            shield.Absorb(Left, 100, true, out _);
            Assert.That(shield.MendArc, Is.Null);
            Assert.That(shield.Trace(0), Is.False);
            shield.Tick(4);
            Assert.That(shield.Health(Left), Is.EqualTo(8));
            Assert.That(shield.Focus(Front), Is.True);
        }

        [Test]
        public void SixthStationCannotRunARepairOrLaunchTheDrive()
        {
            var cabin = new CabinState();
            cabin.Select(5);
            cabin.Activate(0);
            cabin.Select(6);
            Assert.That(cabin.Station, Is.EqualTo(6));
            cabin.Move(1, 0);
            Assert.That(cabin.Cursor, Is.Zero);
            Assert.That(cabin.Activate(0), Is.EqualTo(CabinResult.None));
            Assert.That(cabin.Activate(3), Is.EqualTo(CabinResult.None));
            Assert.That(cabin.Cooldown, Is.Zero);
            Assert.That(cabin.Ring(0), Is.EqualTo(7));
        }
    }
}
