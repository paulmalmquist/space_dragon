using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class FlyerDefenseStateTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(240)]
        public void AimedRollTravelsTwelveMetresAndRechargesAtTheSameRate(int hz)
        {
            var defense = new FlyerDefenseState(new FlyerTuning());
            Assert.That(defense.TryDodge(Vector2.right, 1, 1), Is.False, "aboard");
            defense.BeginFlight();
            Assert.That(defense.TryDodge(Vector2.one, -1, .2f), Is.False, "no target");
            Assert.That(defense.TryDodge(Vector2.zero, 1, .2f), Is.False);
            Assert.That(defense.TryDodge(Vector2.one, 1, 1));
            Assert.That(defense.TryDodge(Vector2.up, 2, .2f), Is.False, "already moving");
            var travel = Vector2.zero;
            for (int i = 0; i < hz; i++) travel += defense.Tick(1f / hz);
            Assert.That(travel.magnitude, Is.EqualTo(12).Within(.0001));
            Assert.That(travel.x, Is.EqualTo(travel.y).Within(.0001));
            Assert.That(defense.TryDodge(Vector2.down, 2, .36f));
            Assert.That(defense.DodgeCharges, Is.Zero);
            defense.Tick(.25f);
            Assert.That(defense.TryDodge(Vector2.up, 3, .15f), Is.False, "empty");
            defense.Tick(.75f);
            Assert.That(defense.DodgeCharges, Is.EqualTo(1));
            defense.Tick(2);
            Assert.That(defense.DodgeCharges, Is.EqualTo(2));
        }

        [TestCase(FlyerHit.Missile)]
        [TestCase(FlyerHit.Bolt)]
        public void PerfectDodgeRefundsOnceAndOnlyProtectsAgainstThatShot(FlyerHit kind)
        {
            var tuning = new FlyerTuning();
            var defense = new FlyerDefenseState(tuning);
            var flyer = new FlyerState(tuning, DogfightDifficulty.Normal, defense);
            flyer.TryDeploy("lyla", 2);
            Assert.That(defense.TryDodge(Vector2.up, 1, .35f));
            Assert.That(defense.DodgeCharges, Is.EqualTo(2));
            Assert.That(defense.TimeScale, Is.LessThan(1));
            Assert.That(flyer.TryHit(kind, 1), Is.False);
            Assert.That(flyer.TryHit(kind, 2));
            flyer.Tick(.25f, 2);
            Assert.That(defense.DodgeActive, Is.False);
            Assert.That(defense.TryDodge(Vector2.up, 1, .02f), Is.False);
            Assert.That(defense.TimeScale, Is.LessThan(1));
            flyer.Tick(.05f, 2);
            Assert.That(defense.TimeScale, Is.EqualTo(1));
            Assert.That(flyer.TryHit(kind, 1), Is.False);
        }

        [Test]
        public void DecoyDrawsNewFireAndFlareOnlyBreaksExistingMissileLocks()
        {
            var tuning = new FlyerTuning();
            var defense = new FlyerDefenseState(tuning);
            var flyer = new FlyerState(tuning, DogfightDifficulty.Hard, defense);
            flyer.TryDeploy("luke", 4);
            flyer.Tick(7, 4);
            Assert.That(defense.TryFlare(new[] { 5, 6 }));
            Assert.That(flyer.TryHit(FlyerHit.Missile, 5), Is.False);
            Assert.That(flyer.TryHit(FlyerHit.Missile, 6), Is.False);
            Assert.That(flyer.TryHit(FlyerHit.Missile, 7));
            Assert.That(defense.TryFlare(new[] { 8 }));
            Assert.That(defense.TryFlare(new[] { 9 }), Is.False);
            Assert.That(defense.TryDecoy());
            Assert.That(flyer.TargetsDecoy);
            flyer.Tick(2.99f, 4);
            Assert.That(flyer.TargetsDecoy);
            flyer.Tick(.01f, 4);
            Assert.That(flyer.TargetsDecoy, Is.False);
            Assert.That(defense.TryDecoy(), Is.False);
            Assert.That(defense.FlareCharges, Is.Zero);
            Assert.That(flyer.Recall());
            Assert.That(flyer.ArriveHome());
            Assert.That(defense.FlareCharges, Is.EqualTo(2));
            Assert.That(defense.DecoyCharges, Is.EqualTo(1));
            Assert.That(defense.TryDecoy(), Is.False);
        }

        [Test]
        public void ForcedReturnDisablesControlsUntilHomeAndThenReplenishesCountermeasures()
        {
            var tuning = new FlyerTuning { SuitCharge = 5, FlareCharges = 3 };
            var defense = new FlyerDefenseState(tuning);
            var flyer = new FlyerState(tuning, DogfightDifficulty.Normal, defense);
            flyer.TryDeploy("paul", 5);
            defense.TryFlare(new[] { 1 });
            defense.TryDecoy();
            flyer.TryHit(FlyerHit.Bolt, 2);
            Assert.That(defense.TryFlare(new[] { 3 }), Is.False);
            Assert.That(defense.DecoyActive, Is.False);
            Assert.That(defense.FlareCharges, Is.EqualTo(2));
            flyer.Tick(2.5f, 0);
            Assert.That(defense.FlareCharges, Is.EqualTo(3));
            Assert.That(defense.DecoyCharges, Is.EqualTo(1));
        }

        [Test]
        public void TuningControlsDashDurationDistanceAndTimedRecharge()
        {
            var tuning = new FlyerTuning { DodgeCharges = 1, DodgeSeconds = 1, DodgeMetres = 4, DodgeRechargeSeconds = 3 };
            var defense = new FlyerDefenseState(tuning);
            defense.BeginFlight();
            defense.TryDodge(Vector2.left, 3, 1);
            Assert.That(defense.Tick(.5f).x, Is.EqualTo(-2).Within(.001));
            Assert.That(defense.DodgeProgress, Is.EqualTo(.5f));
            Assert.That(defense.IsHarmless(3), Is.False, "ordinary dodge must actually move clear");
            Assert.That(defense.Tick(.5f).x, Is.EqualTo(-2).Within(.001));
            Assert.That(defense.DodgeProgress, Is.EqualTo(1));
            Assert.That(defense.DodgeCharges, Is.Zero);
            defense.Tick(2);
            Assert.That(defense.DodgeCharges, Is.EqualTo(1));
        }
    }
}
