using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class CabinStateTests
    {
        CabinState cabin;

        [SetUp]
        public void SetUp() => cabin = new CabinState();

        [Test]
        public void GridWrapsAlongEachAxisAndSingleRowAcceptsEitherAxis()
        {
            cabin.Select(1);
            cabin.Move(-1, 0);
            Assert.That(cabin.Cursor, Is.EqualTo(2));
            cabin.Move(0, -1);
            Assert.That(cabin.Cursor, Is.EqualTo(5));
            cabin.Select(2);
            cabin.Move(-1, 0);
            cabin.Move(0, -1);
            Assert.That(cabin.Cursor, Is.EqualTo(15));
            cabin.Select(3);
            cabin.Move(0, -1);
            Assert.That(cabin.Cursor, Is.EqualTo(2));
            cabin.Move(1, 0);
            Assert.That(cabin.Cursor, Is.Zero);
            cabin.Select(5);
            cabin.Move(-1, 0);
            Assert.That(cabin.Cursor, Is.EqualTo(3));
        }

        [Test]
        public void EmptyCabinAndOutsideClicksDoNothing()
        {
            cabin.Move(1, 1);
            Assert.That(cabin.Activate(0), Is.EqualTo(CabinResult.None));
            cabin.Select(1);
            cabin.Select(-1);
            cabin.Select(6);
            Assert.That(cabin.Station, Is.EqualTo(1));
            Assert.That(cabin.Activate(-1), Is.EqualTo(CabinResult.None));
            Assert.That(cabin.Activate(6), Is.EqualTo(CabinResult.None));
            Assert.That(cabin.Held, Is.EqualTo(-1));
        }

        [Test]
        public void WrongPlateReturnsToTrayAndPartialWorkSurvivesStationChanges()
        {
            cabin.Select(1);
            Assert.That(cabin.Activate(0), Is.EqualTo(CabinResult.Click));
            Assert.That(cabin.Held, Is.Zero);
            Assert.That(cabin.Activate(3), Is.EqualTo(CabinResult.Wrong));
            Assert.That(cabin.Held, Is.EqualTo(-1));
            Assert.That(cabin.Placed(0), Is.False);
            cabin.Activate(0);
            Assert.That(cabin.Activate(4), Is.EqualTo(CabinResult.Click));
            Assert.That(cabin.Placed(0) && cabin.Placed(4), Is.True);
            Assert.That(cabin.Activate(0), Is.EqualTo(CabinResult.None));
            cabin.Activate(1);
            cabin.Select(0);
            cabin.Select(1);
            Assert.That(cabin.Held, Is.EqualTo(-1));
            Assert.That(cabin.Cursor, Is.EqualTo(1));
            Assert.That(cabin.Placed(4), Is.True);
            cabin.Activate(1);
            cabin.Activate(5);
            Assert.That(cabin.Complete, Is.False);
            cabin.Activate(2);
            Assert.That(cabin.Activate(3), Is.EqualTo(CabinResult.Hull));
            Assert.That(cabin.Complete, Is.True);
            cabin.Select(1);
            Assert.That(cabin.Activate(3), Is.EqualTo(CabinResult.None));
            cabin.Select(4);
            cabin.Select(1);
            Assert.That(cabin.Complete, Is.False);
            for (int i = 0; i < 6; i++) Assert.That(cabin.Placed(i), Is.False);
            Assert.That(cabin.Shape(3), Is.Not.EqualTo(2));
        }

        [Test]
        public void FlowLightsOnlyReciprocalPipesAndMustReachAnOpenOutlet()
        {
            cabin.Select(2);
            Assert.That(cabin.Lit(0), Is.True);
            Assert.That(cabin.Lit(1), Is.False);
            cabin.Activate(1);
            Assert.That(cabin.Lit(1) && cabin.Lit(5), Is.True);
            cabin.Activate(5);
            Assert.That(cabin.Lit(6), Is.True);
            Assert.That(cabin.Lit(10), Is.False);
            cabin.Activate(10);
            Assert.That(cabin.Lit(14), Is.True);
            Assert.That(cabin.Lit(15), Is.False);
            cabin.Activate(15);
            Assert.That(cabin.Activate(14), Is.EqualTo(CabinResult.Click));
            Assert.That(cabin.Lit(14), Is.True);
            Assert.That(cabin.Lit(15), Is.False);
            cabin.Select(0);
            cabin.Select(2);
            Assert.That(cabin.Activate(15, -1), Is.EqualTo(CabinResult.Engine));
            Assert.That(cabin.Lit(15), Is.True);
            Assert.That(cabin.Activate(15), Is.EqualTo(CabinResult.None));
            cabin.Select(0);
            cabin.Select(2);
            Assert.That(cabin.Lit(0), Is.False);
            cabin.Activate(0);
            cabin.Activate(6);
            cabin.Activate(10);
            Assert.That(cabin.Activate(15), Is.EqualTo(CabinResult.Engine));
        }

        [Test]
        public void TuneWrapsAndReportsOneRepairOnlyWhenEveryNoteMatches()
        {
            cabin.Select(3);
            cabin.Activate(0, -1);
            Assert.That(cabin.Dial(0), Is.EqualTo(7));
            cabin.Activate(0);
            cabin.Activate(0);
            cabin.Activate(0);
            Assert.That(cabin.Cursor, Is.EqualTo(1));
            cabin.Select(2);
            cabin.Select(3);
            Assert.That(cabin.Dial(0), Is.EqualTo(cabin.Target(0)));
            cabin.Activate(1);
            cabin.Activate(1);
            Assert.That(cabin.Activate(1), Is.EqualTo(CabinResult.Click));
            Assert.That(cabin.Cursor, Is.EqualTo(2));
            Assert.That(cabin.Activate(2), Is.EqualTo(CabinResult.Weapon));
            Assert.That(cabin.Activate(2), Is.EqualTo(CabinResult.None));
            cabin.Select(0);
            cabin.Select(3);
            for (int i = 0; i < 3; i++) Assert.That(cabin.Target(i), Is.Not.EqualTo(cabin.Dial(i)));
        }

        [Test]
        public void PowerRedistributesSixPipsUntilBalancedByASecondTap()
        {
            cabin.Select(4);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(cabin.Activate(i), Is.EqualTo(CabinResult.Power));
                cabin.Select(0);
                Assert.That(cabin.Power, Is.EqualTo(i + 1));
                Assert.That(cabin.Pips(i), Is.EqualTo(4));
                Assert.That(cabin.Pips(0) + cabin.Pips(1) + cabin.Pips(2), Is.EqualTo(6));
                cabin.Select(4);
            }
            cabin.Activate(2);
            Assert.That(cabin.Power, Is.Zero);
            for (int i = 0; i < 3; i++) Assert.That(cabin.Pips(i), Is.EqualTo(2));
        }

        [Test]
        public void ImpactsCanSlowAlignmentButCannotSolveOrCancelALockedDrive()
        {
            cabin.Select(5);
            Assert.That(cabin.Hit(), Is.False);
            cabin.Activate(0);
            Assert.That(cabin.Hit(), Is.True);
            Assert.That(cabin.Ring(0), Is.EqualTo(6));
            Assert.That(cabin.Disruption, Is.EqualTo(.5f));
            cabin.Tick(.5f);
            Assert.That(cabin.Disruption, Is.Zero);
            Assert.That(cabin.Hit(), Is.False);
            cabin.Tick(2.5f);
            cabin.Select(0);
            Assert.That(cabin.Hit(), Is.False);
            cabin.Select(5);
            cabin.Activate(2);
            cabin.Activate(2);
            Assert.That(cabin.Ring(2), Is.EqualTo(1));
            Assert.That(cabin.Hit(), Is.True);
            Assert.That(cabin.Ring(2), Is.EqualTo(2));
            for (int ring = 0; ring < 3; ring++)
                for (int step = 0; step < 8 && cabin.Ring(ring) != 0; step++) cabin.Activate(ring);
            cabin.Tick(3);
            Assert.That(cabin.Aligned, Is.True);
            Assert.That(cabin.Hit(), Is.False);
            cabin.Select(0);
            cabin.Select(5);
            Assert.That(cabin.Cursor, Is.EqualTo(3));
        }

        [TestCase(50)]
        [TestCase(60)]
        [TestCase(240)]
        public void JumpRequiresExplicitLaunchAndCoolDownElapsesOutsideCabin(int hz)
        {
            cabin.Select(5);
            Assert.That(cabin.Activate(3), Is.EqualTo(CabinResult.Wrong));
            for (int i = 0; i < 6; i++) Assert.That(cabin.Activate(cabin.Cursor), Is.EqualTo(CabinResult.Click));
            Assert.That(cabin.Cursor, Is.EqualTo(3));
            Assert.That(cabin.Aligned, Is.True);
            Assert.That(cabin.Cooldown, Is.Zero);
            Assert.That(cabin.Activate(3), Is.EqualTo(CabinResult.Jump));
            Assert.That(cabin.Aligned, Is.False);
            Assert.That(cabin.Activate(3), Is.EqualTo(CabinResult.None));
            Assert.That(cabin.Activate(0), Is.EqualTo(CabinResult.None));
            cabin.Select(0);
            for (int i = 1; i < 60 * hz; i++) cabin.Tick(1f / hz);
            Assert.That(cabin.Cooldown, Is.GreaterThan(0));
            cabin.Tick(1f / hz);
            Assert.That(cabin.Cooldown, Is.Zero);
            cabin.Select(5);
            Assert.That(cabin.Activate(0), Is.EqualTo(CabinResult.Click));
        }

        [TestCase(DragonSystem.Hull, 35)]
        [TestCase(DragonSystem.Propulsion, 40)]
        [TestCase(DragonSystem.Weapons, 40)]
        public void StationRestoresOnlyMissingHealthAndPreservesQuickRepairKit(DragonSystem system, int amount)
        {
            var tuning = ScriptableObject.CreateInstance<DogfightTuning>();
            try
            {
                var tactics = new TacticalState(tuning);
                int salvage = tactics.Salvage, repairs = tactics.RepairsRemaining;
                tactics.ApplyDamage(system, 50);
                Assert.That(tactics.RestoreAtStation(system), Is.True);
                Assert.That(tactics.GetHealth(system), Is.EqualTo(tuning.MaxSystemHealth - 50 + amount));
                Assert.That(tactics.RestoreAtStation(system), Is.True);
                Assert.That(tactics.RestoreAtStation(system), Is.False);
                Assert.That(tactics.GetHealth(system), Is.EqualTo(tuning.MaxSystemHealth));
                Assert.That(tactics.PatchCount(system), Is.EqualTo(2));
                Assert.That(tactics.Salvage, Is.EqualTo(salvage));
                Assert.That(tactics.RepairsRemaining, Is.EqualTo(repairs));
                tactics.ApplyDamage(DragonSystem.Hull, tuning.MaxSystemHealth);
                Assert.That(tactics.RestoreAtStation(DragonSystem.Hull), Is.False);
            }
            finally { Object.DestroyImmediate(tuning); }
        }

        [Test]
        public void FoldMovesAlongTheCurrentNoseAndPreservesMomentum()
        {
            var flight = new FlightState();
            for (int i = 0; i < 60; i++) flight.Tick(1f / 60, new FlightInput(new Vector2(.6f, -.4f)));
            var from = flight.Position;
            var nose = flight.Forward;
            var velocity = flight.Velocity;
            flight.FoldForward();
            Assert.That((flight.Position - from - nose * 2400).magnitude, Is.LessThan(.002f));
            Assert.That((flight.Velocity - velocity).magnitude, Is.Zero);
        }

        [Test]
        public void WeaponPriorityReducesRecoveryWithoutRepeatingAHeldShot()
        {
            var laser = new LaserTrigger();
            Assert.That(laser.Tick(0, true), Is.True);
            Assert.That(laser.Tick(.101f, true, 1.4f), Is.False);
            Assert.That(laser.Ready, Is.True);
            laser.Tick(0, false);
            Assert.That(laser.Tick(0, true), Is.True);
            laser.Tick(.101f, false);
            Assert.That(laser.Ready, Is.False);
            laser.CoolDown();
            Assert.That(laser.Ready, Is.True);
            Assert.That(laser.Shots, Is.EqualTo(2));
        }

        [Test]
        public void RestartClearsPowerCooldownAndWorkInProgress()
        {
            cabin.Select(1);
            cabin.Activate(0);
            cabin.Activate(4);
            cabin.Select(2);
            cabin.Activate(1);
            cabin.Select(3);
            cabin.Activate(0);
            cabin.Select(4);
            cabin.Activate(0);
            cabin.Select(5);
            for (int i = 0; i < 7; i++) cabin.Activate(cabin.Cursor);
            Assert.That(cabin.Cooldown, Is.EqualTo(60));
            cabin.Reset();
            Assert.That(cabin.Station, Is.Zero);
            Assert.That(cabin.Power, Is.Zero);
            Assert.That(cabin.Cooldown, Is.Zero);
            Assert.That(cabin.Placed(0) || cabin.Lit(1), Is.False);
            Assert.That(cabin.Dial(0), Is.Zero);
            Assert.That(cabin.Ring(0), Is.EqualTo(6));
        }
    }
}
