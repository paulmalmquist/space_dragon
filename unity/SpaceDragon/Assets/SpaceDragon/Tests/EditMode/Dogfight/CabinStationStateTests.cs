using NUnit.Framework;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class CabinStationStateTests
    {
        [Test]
        public void RejectUnsolvableAndNonFiniteSettingsBeforeAStationOpens()
        {
            var bad = new CabinStationTuning { DialStops = 1, EngineSpeed = float.NaN, RingSeconds = 0 };
            Assert.Throws<System.ArgumentException>(() => new CabinStationState(bad, DogfightDifficulty.Normal));
            Assert.Throws<System.ArgumentException>(() => new CabinPowerState(bad));
            Assert.Throws<System.ArgumentException>(() => new HyperspaceState(bad, DogfightDifficulty.Normal));
        }

        [TestCase(DogfightDifficulty.Gentle, 3, 3, 1, false)]
        [TestCase(DogfightDifficulty.Normal, 4, 4, 2, false)]
        [TestCase(DogfightDifficulty.Hard, 6, 4, 3, true)]
        [TestCase(DogfightDifficulty.Ace, 6, 4, 3, true)]
        public void StationBoardsFollowDifficulty(DogfightDifficulty difficulty, int holes, int grid, int dials, bool two)
        {
            var stations = new CabinStationState(new CabinStationTuning(), difficulty);
            stations.Enter(DragonSystem.Hull);
            Assert.That(stations.Plates.Holes, Is.EqualTo(holes));
            stations.Enter(DragonSystem.Propulsion);
            Assert.That(stations.Flow.Size, Is.EqualTo(grid));
            Assert.That(stations.Flow.TwoEngines, Is.EqualTo(two));
            Assert.That(stations.Flow.Leak >= 0, Is.EqualTo(two));
            stations.Enter(DragonSystem.Weapons);
            Assert.That(stations.Tune.Dials, Is.EqualTo(dials));
        }

        [Test]
        public void WrongShapeAndLeavingCannotUndoWorkOrPayTwice()
        {
            var stations = new CabinStationState(new CabinStationTuning(), DogfightDifficulty.Normal);
            Assert.That(stations.FitPlate(0, 0), Is.False);
            stations.Enter(DragonSystem.Hull);
            PlatePuzzle board = stations.Plates;
            Assert.That(stations.FitPlate(-1, -1), Is.False);
            Assert.That(stations.FitPlate(0, board.Shape(0)), Is.True);
            Assert.That(stations.FitPlate(0, board.Shape(0)), Is.False);
            Assert.That(stations.FitPlate(1, board.Shape(0)), Is.False);
            stations.Leave();
            stations.Step(100);
            stations.SetDifficulty(DogfightDifficulty.Hard);
            stations.Enter(DragonSystem.Hull);
            Assert.That(stations.Plates, Is.SameAs(board));
            Assert.That(board.Fitted(0), Is.True);
            Assert.That(stations.TryTakeRepair(out _), Is.False);
            for (int i = 1; i < board.Holes; i++) stations.FitPlate(i, board.Shape(i));
            Assert.That(stations.Enter(DragonSystem.Weapons), Is.False);
            Assert.That(stations.TryTakeRepair(out var result), Is.True);
            Assert.That(result.System, Is.EqualTo(DragonSystem.Hull));
            Assert.That(result.Amount, Is.EqualTo(35));
            Assert.That(result.Assisted || result.RefillBoost || result.ClearHeat, Is.False);
            Assert.That(stations.TryTakeRepair(out _), Is.False);
            stations.Enter(DragonSystem.Hull);
            Assert.That(stations.Plates.Holes, Is.EqualTo(6));
        }

        [TestCase(DogfightDifficulty.Gentle)]
        [TestCase(DogfightDifficulty.Normal)]
        [TestCase(DogfightDifficulty.Hard)]
        public void AConnectedPathMustReachTheEngineOutletsAndStopTheLeak(DogfightDifficulty level)
        {
            var stations = new CabinStationState(new CabinStationTuning(), level);
            stations.Enter(DragonSystem.Propulsion);
            var flow = stations.Flow;
            Assert.That(flow.Lit(0), Is.False);
            Assert.That(stations.TurnPipe(-1), Is.False);
            Assert.That(stations.TurnPipe(0), Is.True);
            Assert.That(flow.Lit(0), Is.True);
            Assert.That(flow.Lit(1), Is.True);
            Assert.That(stations.TryTakeRepair(out _), Is.False);
            for (int i = 0; !flow.Powered && i < flow.Size * flow.Size * 4; i++)
                Assert.That(stations.TurnPipe(flow.HintCell), Is.True);
            Assert.That(flow.Powered, Is.True);
            Assert.That(flow.Lit(flow.Outlet), Is.True);
            if (flow.TwoEngines)
            {
                Assert.That(flow.Lit(flow.Size - 1), Is.True);
                Assert.That(stations.TryTakeRepair(out _), Is.False);
                Assert.That(stations.SealLeak(flow.Leak + 1), Is.False);
                Assert.That(stations.SealLeak(flow.Leak), Is.True);
            }
            Assert.That(stations.TryTakeRepair(out var result), Is.True);
            Assert.That(result.System, Is.EqualTo(DragonSystem.Propulsion));
            Assert.That(result.Amount, Is.EqualTo(40));
            Assert.That(result.RefillBoost, Is.True);
            Assert.That(result.ClearHeat || result.Assisted, Is.False);
            Assert.That(stations.TryTakeRepair(out _), Is.False);
        }

        [Test]
        public void TuneRequiresAllDialsAndWrapsInEitherDirection()
        {
            var tuning = new CabinStationTuning { DialStops = 3, WeaponsRepair = 29 };
            var stations = new CabinStationState(tuning, DogfightDifficulty.Normal);
            stations.Enter(DragonSystem.Weapons);
            Assert.That(stations.TurnDial(0, -1), Is.True);
            Assert.That(stations.Tune.Note(0), Is.EqualTo(stations.Tune.TargetNote));
            Assert.That(stations.TurnDial(0, -1), Is.True);
            Assert.That(stations.Tune.Note(0), Is.EqualTo(2));
            Assert.That(stations.TurnDial(1, 1), Is.True);
            Assert.That(stations.TryTakeRepair(out _), Is.False);
            Assert.That(stations.TurnDial(0, 1), Is.True);
            Assert.That(stations.TryTakeRepair(out var result), Is.True);
            Assert.That(result.Amount, Is.EqualTo(29));
            Assert.That(result.ClearHeat, Is.True);
            Assert.That(result.RefillBoost, Is.False);
        }

        [TestCase(DragonSystem.Hull, 35)]
        [TestCase(DragonSystem.Propulsion, 40)]
        [TestCase(DragonSystem.Weapons, 40)]
        public void GentleAutoSolveActsOnlyWhilePresentAndRecordsHelp(DragonSystem system, int amount)
        {
            var stations = new CabinStationState(new CabinStationTuning(), DogfightDifficulty.Gentle);
            stations.Enter(system);
            stations.Leave();
            stations.Step(100);
            stations.Enter(system);
            stations.Step(7.9f);
            Assert.That(stations.TryTakeRepair(out _), Is.False);
            stations.Step(.1f);
            Assert.That(stations.TryTakeRepair(out var result), Is.True);
            Assert.That(result.Assisted, Is.True);
            Assert.That(result.Amount, Is.EqualTo(amount));
            Assert.That(stations.TryTakeRepair(out _), Is.False);
        }

        [TestCase(DogfightDifficulty.Normal, 6)]
        [TestCase(DogfightDifficulty.Hard, 12)]
        public void AHintPointsToRemainingWorkAndDifficultyCanChange(DogfightDifficulty level, float delay)
        {
            var stations = new CabinStationState(new CabinStationTuning(), level);
            stations.Enter(DragonSystem.Hull);
            stations.Step(delay - .5f);
            Assert.That(stations.HintIndex, Is.EqualTo(-1));
            stations.Step(.5f);
            Assert.That(stations.HintIndex, Is.Zero);
            Assert.That(stations.Complete, Is.False);
            stations.FitPlate(0, stations.Plates.Shape(0));
            Assert.That(stations.HintIndex, Is.EqualTo(-1));
            stations.SetDifficulty(DogfightDifficulty.Ace);
            stations.Step(100);
            Assert.That(stations.HintIndex, Is.EqualTo(-1));
            Assert.That(stations.Complete, Is.False);
            stations.SetDifficulty(DogfightDifficulty.Gentle);
            stations.Step(.1f);
            Assert.That(stations.TryTakeRepair(out var result), Is.True);
            Assert.That(result.Assisted, Is.True);
            stations.Reset();
            Assert.That(stations.Active, Is.Null);
            Assert.That(stations.Plates, Is.Null);
        }

        [Test]
        public void TwoPipsMoveWithoutCreatingEnergyAndOnlyOneSystemCanBeBoosted()
        {
            var panel = new CabinPowerState(new CabinStationTuning());
            Assert.That(panel.Tap(PowerBar.Engines), Is.True);
            Assert.That(new[] { panel.Engines, panel.Weapons, panel.Shields }, Is.EqualTo(new[] { 4, 1, 1 }));
            Assert.That(panel.SpeedMultiplier, Is.EqualTo(1));
            panel.Tap(PowerBar.Engines);
            Assert.That(panel.SpeedMultiplier, Is.EqualTo(1.25f));
            Assert.That(panel.Tap(PowerBar.Engines), Is.False);
            for (int i = 0; i < 3; i++) panel.Tap(PowerBar.Weapons);
            Assert.That(panel.SpeedMultiplier, Is.EqualTo(1));
            Assert.That(panel.FireRateMultiplier, Is.EqualTo(1.4f));
            for (int i = 0; i < 3; i++) panel.Tap(PowerBar.Shields);
            Assert.That(panel.FireRateMultiplier, Is.EqualTo(1));
            Assert.That(panel.ShieldRegenMultiplier, Is.EqualTo(1.5f));
            panel.Reset();
            Assert.That(panel.ShieldRegenMultiplier, Is.EqualTo(1));
            for (int i = 0; i < 50; i++)
            {
                panel.Tap((PowerBar)((i * i + 1) % 3));
                Assert.That(panel.Engines + panel.Weapons + panel.Shields, Is.EqualTo(6));
                Assert.That(new[] { panel.Engines, panel.Weapons, panel.Shields }, Has.All.GreaterThanOrEqualTo(0));
            }
        }

        [TestCase(30)]
        [TestCase(240)]
        public void ACombatFoldBreaksLocksAndShedsMissilesOnce(int rate)
        {
            var rings = new HyperspaceState(new CabinStationTuning(), DogfightDifficulty.Normal);
            Assert.That(rings.Start(), Is.True);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(rings.SelectRing(i), Is.True);
                for (int f = 0; f < rate * 2; f++) rings.Step(1f / rate);
                Assert.That(rings.Alignment(i), Is.EqualTo(1));
            }
            Assert.That(rings.TryTakeFold(out var fold), Is.True);
            Assert.That(fold.ForwardMetres, Is.InRange(2000, 4000));
            Assert.That(fold.BreakLocks && fold.ShedMissiles, Is.True);
            Assert.That(fold.RegroupSeconds, Is.EqualTo(6));
            Assert.That(fold.Assisted, Is.False);
            Assert.That(rings.TryTakeFold(out _), Is.False);
            rings.Step(59.5f);
            Assert.That(rings.Start(), Is.False);
            rings.Step(.5f);
            Assert.That(rings.Start(), Is.True);
        }

        [Test]
        public void AceHitOnlyCostsOneRingAndWaveNotificationsCannotRefillTwice()
        {
            var rings = new HyperspaceState(new CabinStationTuning(), DogfightDifficulty.Ace);
            rings.BeginWave(1);
            rings.Start();
            rings.SelectRing(0); rings.Step(2);
            rings.SelectRing(1); rings.Step(2);
            rings.Hit();
            Assert.That(rings.Alignment(0), Is.EqualTo(1));
            Assert.That(rings.Alignment(1), Is.Zero);
            rings.SelectRing(1); rings.Step(1);
            rings.Leave();
            rings.Step(100);
            Assert.That(rings.Alignment(1), Is.EqualTo(.5f));
            rings.Start(); rings.SelectRing(1); rings.Step(1);
            rings.SelectRing(2); rings.Step(2);
            Assert.That(rings.TryTakeFold(out _), Is.True);
            rings.Step(60);
            rings.BeginWave(1);
            Assert.That(rings.Start(), Is.False);
            rings.BeginWave(2);
            Assert.That(rings.Start(), Is.True);
        }

        [Test]
        public void HardHintsAndWaveLimitSurviveLeavingAndReentering()
        {
            var rings = new HyperspaceState(new CabinStationTuning(), DogfightDifficulty.Hard);
            rings.BeginWave(1);
            rings.Start();
            rings.Step(12);
            Assert.That(rings.HintRing, Is.EqualTo(0));
            for (int i = 0; i < rings.RingCount; i++)
            {
                rings.SelectRing(i);
                rings.Step(2);
            }
            rings.Leave();
            rings.Step(60);
            Assert.That(rings.TryTakeFold(out var fold), Is.True);
            Assert.That(fold.Assisted, Is.True);
            Assert.That(rings.CanStart, Is.False);
            rings.BeginWave(2);
            Assert.That(rings.CanStart, Is.True);
        }

        [Test] public void ChangingDifficultyDuringAFoldEnforcesTheWaveLimitWithoutLosingAlignment()
        {
            var settings = new CabinStationTuning { RingCount = 1 };
            var fold = new HyperspaceState(settings, DogfightDifficulty.Normal);
            fold.BeginWave(1);
            fold.Start(); fold.SelectRing(0); fold.Step(2);
            Assert.That(fold.TryTakeFold(out _));
            fold.Step(60);
            fold.Start(); fold.SelectRing(0); fold.Step(1);
            fold.SetDifficulty(DogfightDifficulty.Hard);
            fold.Step(1);
            Assert.That(fold.TryTakeFold(out _), Is.False);
            Assert.That(fold.Alignment(0), Is.EqualTo(.5f));
            fold.BeginWave(2);
            Assert.That(fold.Start() && fold.SelectRing(0));
            fold.Step(1);
            Assert.That(fold.TryTakeFold(out _));
        }

        [Test]
        public void GentleFoldRespectsCustomValuesAndIdleTime()
        {
            var settings = new CabinStationTuning { RingCount = 2, GentleSolveSeconds = 4, FoldCooldown = 15,
                FoldMinMetres = 240, FoldMaxMetres = 260 };
            var rings = new HyperspaceState(settings, DogfightDifficulty.Gentle);
            Assert.That(rings.RingCount, Is.EqualTo(2));
            rings.Start();
            rings.Step(5);
            Assert.That(rings.Cooldown, Is.EqualTo(14));
            Assert.That(rings.TryTakeFold(out var fold), Is.True);
            Assert.That(fold.Assisted, Is.True);
            Assert.That(fold.ForwardMetres, Is.EqualTo(250));
        }
    }
}
