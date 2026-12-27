using System;
using System.Linq;
using NUnit.Framework;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class LylaScannerTests
    {
        [Test]
        public void EveryOpenAreaHasThreeDistinctNonCombatAnswers()
        {
            foreach (var area in new[] { LylaScans.Walk(), LylaScans.Classroom(), LylaScans.Playground(), LylaScans.ParkingLot() })
            {
                var answers = area.Points.Select(area.Scan).Where(answer =>
                    answer.Kind == ScanKind.Route || answer.Kind == ScanKind.Place || answer.Kind == ScanKind.Mechanism).ToArray();
                Assert.That(answers.Select(a => a.Main.Picture).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
                foreach (var answer in answers)
                {
                    Assert.That(answer.Main.Complete);
                    Assert.That(answer.Spot, Is.EqualTo(GoldSpot.None));
                    Assert.That(area.IsMarked(answer.Point) || area.Free(answer.Point), Is.False);
                }
            }
        }

        [Test]
        public void NearbyObjectsAndPointsFromAnotherAreaCannotAnswer()
        {
            var room = LylaScans.Classroom();
            foreach (var point in new[] { ScanPoint.None, ScanPoint.Slide, ScanPoint.PlaygroundIguana, (ScanPoint)999 })
            {
                var miss = room.Scan(point);
                Assert.That(miss.Kind, Is.EqualTo(ScanKind.None));
                Assert.That(miss.Main.Picture, Is.EqualTo(ScanPicture.None));
                Assert.That(miss.Main.Sound, Is.EqualTo(ScanSound.NothingHere));
                Assert.That(room.Help(15, false, point), Is.EqualTo(default(ScanReading)));
                Assert.That(room.IsMarked(point), Is.False);
            }
            Assert.That(room.Scan(ScanPoint.BlockBin).Main.Picture, Is.EqualTo(ScanPicture.ShimmeringBlocks));
            Assert.That(LylaScans.Playground().Scan(ScanPoint.Slide).Kind, Is.EqualTo(ScanKind.Route));
            Assert.That(LylaScans.ParkingLot().Scan(ScanPoint.CartGap).Main.Picture, Is.EqualTo(ScanPicture.IceMachineShortcut));
        }

        [Test]
        public void AllEarthMachinesHaveAGoldRingATellAndAnEmptyInside()
        {
            var school = LylaScans.Playground();
            var lot = LylaScans.ParkingLot();
            var machines = new[] { school, lot }.SelectMany(area =>
                area.Points.Select(area.Scan).Where(a => a.Kind == ScanKind.Machine)).ToArray();
            CollectionAssert.AreEquivalent(new[] { ScanPoint.PlaygroundIguana, ScanPoint.FirstIguana,
                ScanPoint.SecondIguana, ScanPoint.ThirdIguana, ScanPoint.MosquitoDrones }, machines.Select(a => a.Point));
            foreach (var answer in machines)
            {
                Assert.That(answer.Spot, Is.Not.EqualTo(GoldSpot.None));
                Assert.That(answer.Main.Picture, Is.EqualTo(ScanPicture.Ring));
                Assert.That(answer.Main.Sound, Is.EqualTo(ScanSound.RisingDing));
                Assert.That(answer.Tell.Complete && answer.Inside.Complete);
                Assert.That(answer.Inside.Picture, Is.EqualTo(ScanPicture.EmptyMachine));
            }
            Assert.That(school.Scan(ScanPoint.PlaygroundIguana).Tell.Picture, Is.EqualTo(ScanPicture.RunsAndHides));
            Assert.That(lot.Scan(ScanPoint.FirstIguana).Tell.Picture, Is.EqualTo(ScanPicture.PassesWing));
            Assert.That(lot.Scan(ScanPoint.MosquitoDrones).Tell, Is.EqualTo(new ScanCue(ScanPicture.Dives, ScanSound.Whine)));
        }

        [Test]
        public void SweepMarksEachIguanaUntilItsOwnSpotIsHitOrItLeaves()
        {
            var lot = LylaScans.ParkingLot();
            Assert.That(lot.Hit(ScanPoint.FirstIguana, GoldSpot.Back), Is.False);
            Assert.That(LylaScans.HedgeSweep(lot).Count(r => r.Main.Picture == ScanPicture.Ring), Is.EqualTo(3));
            Assert.That(lot.IsMarked(ScanPoint.MosquitoDrones), Is.False);
            lot.Help(60, false, ScanPoint.BluePole);
            Assert.That(lot.Hit(ScanPoint.FirstIguana, GoldSpot.Casing), Is.False);
            Assert.That(lot.IsMarked(ScanPoint.FirstIguana));
            Assert.That(lot.Hit(ScanPoint.FirstIguana, GoldSpot.Back));
            Assert.That(lot.Hit(ScanPoint.FirstIguana, GoldSpot.Back), Is.False);
            Assert.That(lot.Free(ScanPoint.SecondIguana));
            Assert.That(lot.Free(ScanPoint.SecondIguana), Is.False);
            Assert.That(lot.IsMarked(ScanPoint.FirstIguana) || lot.IsMarked(ScanPoint.SecondIguana), Is.False);
            Assert.That(lot.IsMarked(ScanPoint.ThirdIguana));
            Assert.That(lot.Scan(ScanPoint.SecondIguana).Kind, Is.EqualTo(ScanKind.None));
            Assert.That(lot.Help(60, false, ScanPoint.FirstIguana).Kind, Is.EqualTo(ScanKind.None));
            Assert.That(LylaScans.ParkingLot().IsMarked(ScanPoint.ThirdIguana), Is.False);
        }

        [Test]
        public void TheCoreSymbolOnlyAppearsAtTheLaterInsideScan()
        {
            var lot = LylaScans.ParkingLot();
            Assert.That(lot.Scan(ScanPoint.OverturnedIguana).Kind, Is.EqualTo(ScanKind.None));
            var after = LylaScans.AfterWing();
            var clue = after.Scan(ScanPoint.OverturnedIguana);
            Assert.That(clue.Kind, Is.EqualTo(ScanKind.Inside));
            Assert.That(clue.Main.Picture, Is.EqualTo(ScanPicture.CoreSymbol));
            Assert.That(clue.Main.Complete);
            Assert.That(after.IsMarked(clue.Point) || after.Hit(clue.Point, GoldSpot.Back), Is.False);
        }

        [Test]
        public void ABoundMachineShowsItsSleeperWithoutMarkingTheSleeper()
        {
            // SD-147 and CH11 give a concrete occupied example for the rule.
            var helper = new ScanReading(ScanPoint.TidyBot, GoldSpot.Back,
                new ScanCue(ScanPicture.ReachingHands, ScanSound.Hum),
                new ScanCue(ScanPicture.SleepingOtter, ScanSound.Chime));
            var scan = new LylaScanner(helper);
            Assert.That(scan.Scan(helper.Point).Inside, Is.EqualTo(helper.Inside));
            Assert.That(scan.IsMarked(helper.Point));
            Assert.That(scan.Free(helper.Point));
            Assert.That(scan.IsMarked(helper.Point) || scan.Hit(helper.Point, GoldSpot.Back), Is.False);
        }

        [Test]
        public void MissingSpotTellInsideOrSoundCannotBecomeAnAuthoredTarget()
        {
            var cue = new ScanCue(ScanPicture.EmptyMachine, ScanSound.Ding);
            foreach (var invalid in new[]
            {
                new ScanReading(ScanPoint.FirstIguana, GoldSpot.None, cue, cue),
                new ScanReading(ScanPoint.FirstIguana, GoldSpot.Back, default, cue),
                new ScanReading(ScanPoint.FirstIguana, GoldSpot.Back, cue, default),
                new ScanReading(ScanPoint.Rock, ScanKind.Place, ScanPicture.Rock, ScanSound.None)
            })
                Assert.Throws<ArgumentException>(() => new LylaScanner(invalid));
        }

        [TestCase(false, 10)]
        [TestCase(true, 14)]
        public void HumHelpFindsTheSameAnswerOnceAndKeepsTheMark(bool steering, int delay)
        {
            var scan = LylaScans.Playground();
            const ScanPoint target = ScanPoint.PlaygroundIguana;
            Assert.That(scan.Help(delay - .25f, steering, target), Is.EqualTo(default(ScanReading)));
            Assert.That(scan.Help(.25f, steering, target), Is.EqualTo(LylaScans.Playground().Scan(target)));
            Assert.That(scan.IsMarked(target));
            Assert.That(scan.Help(20, steering, target), Is.EqualTo(default(ScanReading)));
            Assert.That(scan.Help(3, true, ScanPoint.Slide), Is.EqualTo(default(ScanReading)));
            scan.Scan(target); // Repeating a find must not stall the next hint.
            Assert.That(scan.Help(1, true, ScanPoint.Slide), Is.EqualTo(LylaScans.Playground().Scan(ScanPoint.Slide)));
            Assert.That(scan.IsMarked(target));
        }
    }
}
