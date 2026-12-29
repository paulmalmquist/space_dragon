using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class FlyerStateTests
    {
        [TestCase(DogfightDifficulty.Gentle, 4, 18)]
        [TestCase(DogfightDifficulty.Normal, 0, 20)]
        [TestCase(DogfightDifficulty.Normal, 1, 17.5f)]
        [TestCase(DogfightDifficulty.Normal, 4, 10)]
        [TestCase(DogfightDifficulty.Normal, 6, 6)]
        [TestCase(DogfightDifficulty.Normal, 40, 6)]
        [TestCase(DogfightDifficulty.Hard, 4, 7)]
        [TestCase(DogfightDifficulty.Ace, 4, 6)]
        public void ScanPredictsTheDepartureClock(DogfightDifficulty level, int seen, float seconds)
        {
            var flyer = new FlyerState(new FlyerTuning(), level);
            Assert.That(flyer.ClockSeconds(seen), Is.EqualTo(seconds).Within(.0001));
            Assert.That(flyer.TryDeploy("luna", seen), Is.True);
            Assert.That(flyer.SecondsLeft, Is.EqualTo(seconds).Within(.0001));
            flyer.Tick(seconds, seen);
            Assert.That(flyer.GroupTargeted, Is.EqualTo(level != DogfightDifficulty.Gentle));
        }

        [Test]
        public void MoreObserversOrHarderSettingsShortenTheOriginalDeadline()
        {
            var flyer = new FlyerState(new FlyerTuning(), DogfightDifficulty.Normal);
            var nearby = new FlyerContact(1, EnemyRole.Fighter, 300, true);
            var hidden = new FlyerContact(2, EnemyRole.Racer, 50, false);
            var distant = new FlyerContact(3, EnemyRole.Grappler, 301, true);
            int seen = flyer.CountObservers(new[] { nearby, hidden, distant });
            Assert.That(seen, Is.EqualTo(1));
            flyer.TryDeploy("luke", seen);
            flyer.Tick(2, 4);
            Assert.That(flyer.SecondsLeft, Is.EqualTo(8));
            flyer.Tick(1, 0);
            flyer.SetDifficulty(DogfightDifficulty.Hard);
            Assert.That(flyer.SecondsLeft, Is.EqualTo(4).Within(.0001));
            flyer.SetDifficulty(DogfightDifficulty.Normal);
            flyer.Tick(float.NaN, 100);
            flyer.Tick(0, 100);
            Assert.That(flyer.SecondsLeft, Is.EqualTo(4).Within(.0001));
            flyer.Tick(4, 0);
            Assert.That(flyer.GroupTargeted, Is.True);
            flyer.SetDifficulty(DogfightDifficulty.Gentle);
            Assert.That(flyer.GroupTargeted, Is.False);
        }

        [Test]
        public void ScoutsOnlyUntilExpiryThenNearbyRolesJoinEvenIfTheyHadNotSeenYou()
        {
            var flyer = new FlyerState(new FlyerTuning(), DogfightDifficulty.Normal);
            var fighter = new FlyerContact(1, EnemyRole.Fighter, 100, true);
            var racer = new FlyerContact(2, EnemyRole.Racer, 150, true);
            var gunship = new FlyerContact(3, EnemyRole.Gunship, 300, false);
            var grappler = new FlyerContact(4, EnemyRole.Grappler, 60, false);
            flyer.TryDeploy("luke", 2);
            Assert.That(flyer.TryAttack(fighter), Is.EqualTo(FlyerAttack.None));
            Assert.That(flyer.TryAttack(grappler), Is.EqualTo(FlyerAttack.None));
            Assert.That(flyer.TryAttack(racer), Is.EqualTo(FlyerAttack.Bolt));
            flyer.Tick(3.9f, 2);
            Assert.That(flyer.TryAttack(racer), Is.EqualTo(FlyerAttack.None));
            flyer.Tick(.1f, 2);
            Assert.That(flyer.TryAttack(racer), Is.EqualTo(FlyerAttack.Bolt));
            flyer.Tick(11, 2);
            Assert.That(flyer.TryAttack(new FlyerContact(5, EnemyRole.Fighter, 301, true)), Is.EqualTo(FlyerAttack.None));
            Assert.That(flyer.TryAttack(grappler), Is.EqualTo(FlyerAttack.Latch));
            Assert.That(flyer.TryAttack(gunship), Is.EqualTo(FlyerAttack.Missile));
            Assert.That(flyer.TryAttack(fighter), Is.EqualTo(FlyerAttack.Bolt));
            Assert.That(flyer.TryAttack(fighter), Is.EqualTo(FlyerAttack.None));
            flyer.Tick(1.2f, 2);
            Assert.That(flyer.TryAttack(fighter), Is.EqualTo(FlyerAttack.Bolt));
            Assert.That(flyer.TryAttack(gunship), Is.EqualTo(FlyerAttack.None));
            flyer.Tick(3.8f, 2);
            Assert.That(flyer.TryAttack(gunship), Is.EqualTo(FlyerAttack.Missile));
        }

        [Test]
        public void ExhaustionRecallsTheActualBoarderWithoutTakingTheirWork()
        {
            var run = new BoardingStateTests.Run();
            var flyer = new FlyerState(new FlyerTuning(), DogfightDifficulty.Normal);
            Assert.That(run.Deploy());
            Assert.That(flyer.TryDeploy("luke", 1, run.Boarding));
            run.Until(r => r.Boarding.Progress >= .5f, _ => 1 / 60f, _ => new BoardingInput(Vector2.zero, work: true));
            float work = run.Boarding.Progress;
            Assert.That(work, Is.GreaterThanOrEqualTo(.5f));
            Assert.That(flyer.TryHit(FlyerHit.Missile, 0));
            Assert.That(flyer.TryHit(FlyerHit.Missile, 0), Is.False);
            Assert.That(flyer.SuitCharge, Is.EqualTo(70));
            flyer.TryHit(FlyerHit.Bolt, 1);
            Assert.That(flyer.SuitCharge, Is.EqualTo(58));
            flyer.TryHit(FlyerHit.Missile, 2);
            flyer.TryHit(FlyerHit.Missile, 3);
            Assert.That(flyer.SuitCharge, Is.Zero);
            Assert.That(run.Boarding.Phase, Is.EqualTo(BoardingPhase.Returning));
            Assert.That(flyer.TryHit(FlyerHit.Missile, 4), Is.False);
            Assert.That(flyer.ArriveHome(), Is.False);
            flyer.Tick(2.49f, 0);
            Assert.That(flyer.Phase, Is.EqualTo(FlyerPhase.Tethered));
            Assert.That(flyer.TryDeploy("maria", 0), Is.False);
            flyer.Tick(.01f, 0);
            Assert.That(flyer.Phase, Is.EqualTo(FlyerPhase.Aboard));
            Assert.That(run.Boarding.Outside, Is.False, "Never launch a second crew member while the first is still outside");
            Assert.That(run.Boarding.Progress, Is.EqualTo(work));
            Assert.That(flyer.LockoutLeft("luke"), Is.EqualTo(25).Within(.0001));
            Assert.That(flyer.TryDeploy("luke", 0), Is.False);
            Assert.That(flyer.TryDeploy("maria", 0), Is.True);
            Assert.That(flyer.SuitCharge, Is.EqualTo(100));
            Assert.That(flyer.Recall());
            Assert.That(flyer.ArriveHome());
            flyer.Tick(25, 0);
            Assert.That(flyer.CanDeploy("luke"));
            Assert.That(run.Deploy());
            Assert.That(flyer.TryDeploy("luke", 1, run.Boarding));
            Assert.That(run.Boarding.Progress, Is.EqualTo(work));
        }

        [TestCase(30)] [TestCase(60)] [TestCase(240)]
        public void TetherReachesTheMovingCradleAndClosesItAtTheDeadline(int hz)
        {
            var run = new BoardingStateTests.Run();
            run.Boarding.UseHatch = true;
            var f = new FlyerState(new FlyerTuning { SuitCharge = 12 }, DogfightDifficulty.Normal);
            float dt = 1f / hz;
            Assert.That(run.Deploy(), Is.True);
            Assert.That(f.TryDeploy("luke", 4, run.Boarding), Is.False, "Still inside");
            run.Until(r => !r.Boarding.InBay, _ => dt, _ => default);
            Assert.That(f.TryDeploy("luke", 4, run.Boarding), Is.True);
            run.Until(r => r.Boarding.Progress >= .25f, _ => dt, _ => new BoardingInput(Vector2.zero, work:true));
            float work = run.Boarding.Progress;
            Assert.That(work, Is.Positive);
            Assert.That(f.TryHit(FlyerHit.Bolt, 1), Is.True);
            bool entered = false;
            for (int i = 0; i < hz * 5 / 2; i++)
            {
                Assert.That(run.Boarding.Outside, Is.True);
                run.Step(dt, default);
                f.Tick(dt, 4);
                entered |= run.Boarding.Captured;
            }
            Assert.That(entered, Is.True);
            Assert.That(run.Boarding.Door, Is.Zero);
            Assert.That(run.Boarding.Phase, Is.EqualTo(BoardingPhase.Aboard));
            var dragon = BoardingDragon.From(run.Dragon);
            Assert.That(run.Boarding.Position, Is.EqualTo(dragon.Hatch(run.Boarding.Tuning)));
            Assert.That(run.Boarding.Velocity, Is.EqualTo(dragon.Velocity));
            Assert.That(run.Boarding.Progress, Is.EqualTo(work));
            Assert.That(f.LockoutLeft("luke"), Is.EqualTo(25).Within(.001));
        }

        [Test]
        public void RescueLetsGoOfARacerAndNeverReplaysTheYank()
        {
            var run = new BoardingStateTests.Run();
            var flyer = new FlyerState(new FlyerTuning { SuitCharge = 12 }, DogfightDifficulty.Normal);
            Assert.That(run.Deploy() && flyer.TryDeploy("luke", 4, run.Boarding));
            const float dt = 1f / 60;
            void Advance()
            {
                run.Dragon.Tick(dt, new FlightInput(Vector2.zero));
                run.EnemyPosition += run.EnemyVelocity * dt;
                run.Boarding.Tick(dt, BoardingDragon.From(run.Dragon), run.Target.Pulled(), default);
                flyer.Tick(dt, 4);
            }
            for (int i = 0; i < 300 && run.Boarding.Pull < 1; i++) Advance();
            Assert.That(run.Boarding.Pull, Is.EqualTo(1f));
            Assert.That(flyer.TryHit(FlyerHit.Bolt, 1));
            Advance();
            Assert.That(run.Boarding.Pull, Is.InRange(.001f, .999f));
            for (int i = 0; i < 149; i++)
            {
                Advance();
                Assert.That(run.Boarding.Yank, Is.Zero);
            }
            Assert.That(run.Boarding.Pull, Is.Zero);
            Assert.That(run.Boarding.Outside, Is.False);
            Assert.That(run.Boarding.Dismantles, Is.Zero);
        }

        [Test]
        public void EmergencyReturnAtHatchExitKeepsTheOpenDoor()
        {
            var run = new BoardingStateTests.Run();
            run.Boarding.UseHatch = true;
            var flyer = new FlyerState(new FlyerTuning { SuitCharge = 12 }, DogfightDifficulty.Normal);
            Assert.That(run.Deploy());
            run.Until(r => !r.Boarding.InBay, _ => 1f / 60, _ => default);
            Assert.That(run.Boarding.Door, Is.GreaterThan(.95f));
            Assert.That(flyer.TryDeploy("luke", 1, run.Boarding));
            Assert.That(flyer.TryHit(FlyerHit.Bolt, 1));
            run.Step(1f / 60, default);
            flyer.Tick(1f / 60, 1);
            Assert.That(run.Boarding.Door, Is.GreaterThan(.95f));
        }

        [Test]
        public void ALongFrameSpendsTheRemainderOnTheLockout()
        {
            var tuning = new FlyerTuning { SuitCharge = 3, BoltCost = 3, TetherSeconds = 1, LockoutSeconds = 4 };
            var flyer = new FlyerState(tuning, DogfightDifficulty.Normal);
            Assert.That(flyer.TryDeploy("", 1), Is.False);
            Assert.That(flyer.TryHit(FlyerHit.Bolt, 1), Is.False);
            flyer.TryDeploy("luna", 1);
            flyer.TryHit(FlyerHit.Bolt, 1);
            flyer.Tick(3, 1);
            Assert.That(flyer.LockoutLeft("luna"), Is.EqualTo(2));
            flyer.Tick(2, 1);
            Assert.That(flyer.TryDeploy("luna", 1));
        }

        [Test]
        public void EarlyCompletionReturnsOneBonusAndOneDodgeExactlyOnce()
        {
            var tuning = new FlyerTuning();
            var defense = new FlyerDefenseState(tuning);
            var flyer = new FlyerState(tuning, DogfightDifficulty.Normal, defense);
            flyer.TryDeploy("luna", 4);
            defense.TryDodge(Vector2.up, 7, 1);
            Assert.That(defense.DodgeCharges, Is.EqualTo(1));
            Assert.That(flyer.CompleteWork(1), Is.EqualTo(1));
            Assert.That(defense.DodgeCharges, Is.EqualTo(2));
            Assert.That(flyer.CompleteWork(1), Is.Zero);
            flyer.Tick(10, 4);
            Assert.That(flyer.CompleteWork(2), Is.Zero);
            flyer.Recall();
            flyer.ArriveHome();
            flyer.TryDeploy("luna", 0);
            Assert.That(flyer.CompleteWork(1), Is.Zero);
            Assert.That(flyer.CompleteWork(2), Is.Zero);
        }
    }
}
