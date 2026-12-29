using System;
using NUnit.Framework;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class MariaShieldStateTests
    {
        MariaShieldState shield;
        [SetUp] public void SetUp() => shield = new MariaShieldState(new MariaShieldTuning());

        [TestCase(1, 5, ShieldArc.Front)]
        [TestCase(-2, -5, ShieldArc.Rear)]
        [TestCase(-5, 1, ShieldArc.Left)]
        [TestCase(5, -1, ShieldArc.Right)]
        public void SourceInDragonFrameSelectsOnlyOneArc(int x, int z, ShieldArc expected)
        {
            var arc = MariaShieldState.ArcFor(x, z);
            Assert.That(arc, Is.EqualTo(expected));
            var hit = shield.Hit(arc, 125);
            Assert.That(hit.Absorbed, Is.EqualTo(100));
            Assert.That(hit.HullDamage, Is.EqualTo(25));
            foreach (ShieldArc side in Enum.GetValues(typeof(ShieldArc)))
                Assert.That(shield.Points(side), Is.EqualTo(side == expected ? 0 : 100));
        }

        [Test] public void FocusReallocatesSurplusWithoutMakingFreeCharge()
        {
            shield.SetFocus(ShieldFocus.Front);
            Assert.That(shield.Points(ShieldArc.Front), Is.EqualTo(150));
            Assert.That(shield.Points(ShieldArc.Rear), Is.EqualTo(50));
            shield.Hit(ShieldArc.Front, 80);
            for (int n = 0; n < 4; ++n)
            {
                shield.SetFocus(ShieldFocus.Rear);
                Assert.That(shield.Capacity(ShieldArc.Rear), Is.EqualTo(150));
                Assert.That(shield.Capacity(ShieldArc.Front), Is.EqualTo(50));
                shield.SetFocus(ShieldFocus.Balanced);
                shield.SetFocus(ShieldFocus.Front);
                Assert.That(shield.Points(ShieldArc.Front) + shield.Points(ShieldArc.Rear), Is.EqualTo(120));
            }
        }

        [Test] public void RegenDelayIsPerArcAndOnlyEligibleTimeUsesCabinPower()
        {
            shield.Hit(ShieldArc.Front, 40);
            shield.Step(2);
            shield.Hit(ShieldArc.Rear, 40);
            shield.Step(1);
            Assert.That(shield.Points(ShieldArc.Front), Is.EqualTo(60));
            shield.Step(3, 1.5f);
            Assert.That(shield.Points(ShieldArc.Front), Is.EqualTo(96));
            Assert.That(shield.Points(ShieldArc.Rear), Is.EqualTo(72));
            shield.Step(50);
            Assert.That(shield.Points(ShieldArc.Front), Is.EqualTo(100));
        }

        [Test] public void OnlyStationAndMatchingInputCanSpendOneChargePerRealReturn()
        {
            Assert.That(shield.TryAugment(), Is.False);
            shield.SetMaria(MariaStationRole.Leader, false);
            Assert.That(shield.TryAugment(), Is.False);
            shield.SetMaria(MariaStationRole.Leader, true);
            Assert.That(shield.TryAugment(true), Is.False);
            Assert.That(shield.TryAugment(), Is.True);
            Assert.That(shield.SuitCharged, Is.False);
            shield.Step(30);
            shield.SetMariaAboard(true);
            shield.SetMaria(MariaStationRole.Sidekick, true);
            Assert.That(shield.TryAugment(true), Is.False);
            shield.SetMariaAboard(false);
            shield.SetMariaAboard(true);
            shield.SetMaria(MariaStationRole.Sidekick, true);
            Assert.That(shield.TryAugment(), Is.False);
            Assert.That(shield.TryAugment(true), Is.True);
            shield.Step(6);
            shield.SetMariaAboard(false);
            shield.SetMariaAboard(true);
            shield.SetMaria(MariaStationRole.Sidekick, true);
            shield.Step(23);
            Assert.That(shield.TryAugment(true), Is.False);
            shield.Step(1);
            Assert.That(shield.TryAugment(true), Is.True);
        }

        [Test] public void AugmentIsTemporaryAndReflectsOnlyEveryFourthBolt()
        {
            shield.SetFocus(ShieldFocus.Front);
            shield.SetMaria(MariaStationRole.Leader, true);
            shield.TryAugment();
            Assert.That(shield.CoversFlyer(40), Is.True);
            Assert.That(shield.CoversFlyer(40.01f), Is.False);
            Assert.That(shield.Points(ShieldArc.Front), Is.EqualTo(300));
            Assert.That(shield.Points(ShieldArc.Rear), Is.EqualTo(100));
            Assert.That(shield.Hit(ShieldArc.Left, 12).Reflected, Is.False);
            for (int i = 1; i <= 8; ++i)
                Assert.That(shield.Hit(ShieldArc.Left, 10, true).Reflected, Is.EqualTo(i % 4 == 0));
            Assert.That(shield.Points(ShieldArc.Left), Is.EqualTo(128));
            shield.Step(1);
            Assert.That(shield.Points(ShieldArc.Left), Is.EqualTo(136));
            shield.Step(5);
            Assert.That(shield.Augmented, Is.False);
            Assert.That(shield.CoversFlyer(0), Is.False);
            Assert.That(shield.Capacity(ShieldArc.Front), Is.EqualTo(150));
            Assert.That(shield.Points(ShieldArc.Left), Is.EqualTo(88));
        }

        [Test] public void AHitJustBeforeExpiryResumesTheOrdinaryRegenDelay()
        {
            shield.SetMaria(MariaStationRole.Leader, true);
            shield.TryAugment();
            shield.Step(5);
            shield.Hit(ShieldArc.Left, 100);
            shield.Step(4);
            Assert.That(shield.Points(ShieldArc.Left), Is.EqualTo(62));
        }

        [Test] public void WrongPointKeepsProgressAndFivePointsCannotSkipMendTime()
        {
            shield.Hit(ShieldArc.Right, 100);
            Assert.That(shield.TryBeginMend(ShieldArc.Right), Is.False);
            shield.SetMaria(MariaStationRole.Leader, true);
            Assert.That(shield.TryBeginMend(ShieldArc.Left), Is.False);
            Assert.That(shield.TryBeginMend(ShieldArc.Right), Is.True);
            Assert.That(shield.TraceMendPoint(0), Is.True);
            Assert.That(shield.TraceMendPoint(2), Is.False);
            Assert.That(shield.NextMendPoint, Is.EqualTo(1));
            for (int point = 1; point < 5; ++point) Assert.That(shield.TraceMendPoint(point), Is.True);
            shield.Step(2);
            Assert.That(shield.Points(ShieldArc.Right), Is.Zero);
            shield.Step(1);
            Assert.That(shield.Points(ShieldArc.Right), Is.EqualTo(100));
            Assert.That(shield.TraceMendPoint(4), Is.False);
        }

        [Test] public void AnUnfinishedTraceCannotBeSavedAgainstASecondBreach()
        {
            shield.SetMaria(MariaStationRole.Leader, true);
            shield.Hit(ShieldArc.Left, 100);
            shield.TryBeginMend(ShieldArc.Left);
            for (int i = 0; i < 4; ++i) shield.TraceMendPoint(i);
            shield.Step(4);
            Assert.That(shield.MendProgress, Is.EqualTo(.8f));
            shield.Step(20);
            shield.Hit(ShieldArc.Left, 100);
            Assert.That(shield.TraceMendPoint(4), Is.False);
            Assert.That(shield.Points(ShieldArc.Left), Is.Zero);
            Assert.That(shield.TryBeginMend(ShieldArc.Left), Is.True);
            shield.SetMaria(MariaStationRole.Leader, false);
            Assert.That(shield.TraceMendPoint(0), Is.False);
        }

        [Test] public void InvalidStepsAndDamageDoNotChangeProtectionOrMoveTheClock()
        {
            shield.SetMaria(MariaStationRole.Leader, true);
            shield.TryAugment();
            shield.Hit(ShieldArc.Front, 10);
            shield.Hit(ShieldArc.Front, -20);
            shield.Hit(ShieldArc.Front, float.NaN);
            shield.Step(-1);
            shield.Step(float.NaN);
            shield.Step(float.PositiveInfinity);
            Assert.That(shield.Points(ShieldArc.Front), Is.EqualTo(190));
            Assert.That(shield.AugmentRemaining, Is.EqualTo(6));
            Assert.That(shield.CoversFlyer(-1), Is.False);
        }

        [TestCase(1)] [TestCase(60)] [TestCase(240)]
        public void AutomaticMendHonoursTheTunedDurationAndStopsWhenMariaLeaves(int hz)
        {
            var state = new MariaShieldState(new MariaShieldTuning
                { ArcCapacity = 80, RegenDelay = 10, MendSeconds = 2 });
            state.SetMaria(MariaStationRole.Sidekick, true);
            state.Hit(ShieldArc.Left, 80);
            state.Hit(ShieldArc.Rear, 80);
            for (int i = 0; i < 3 * hz; ++i) state.Step(1f / hz);
            Assert.That(state.Points(ShieldArc.Rear), Is.EqualTo(80));
            Assert.That(state.Points(ShieldArc.Left), Is.Zero);
            state.SetMariaAboard(false);
            state.Step(3);
            Assert.That(state.Points(ShieldArc.Left), Is.Zero);
            Assert.That(state.TryAugment(true), Is.False);
        }
    }
}
