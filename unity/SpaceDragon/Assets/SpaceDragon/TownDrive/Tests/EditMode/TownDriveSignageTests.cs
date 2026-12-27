using System.Linq;
using NUnit.Framework;

namespace SpaceDragon.TownDrive.Tests
{
    /// <summary>MUTCD sizes and placements for the drive's signs (ECHO review, December 27).</summary>
    public sealed class TownDriveSignageTests
    {
        static RouteSection Section(string id, string label, string character, int lanes, double from, double to) => new RouteSection
        { id = id, label = label, character = character, lanes = lanes, laneWidth = 3.5, curbWidth = .3, medianWidth = lanes > 1 ? 5 : 0, startS = from, endS = to };

        static DriveRouteData Route() => new DriveRouteData
        {
            sections = new[] { Section("connector", "Court · Boulevard", "neighborhood", 1, 0, 400), Section("leg-1", "Main Road", "palms", 3, 400, 900) },
            turns = new[]
            {
                new RouteTurn { id = "court-boulevard", s = 30, approachS = 20, exitS = 40 },
                new RouteTurn { id = "boulevard-main", s = 390, approachS = 371, exitS = 408 },
                new RouteTurn { id = "turnaround", s = 380, approachS = 375, exitS = 385 },
            },
            streetSpans = new[]
            {
                new RouteStreetSpan { label = "Test Court", fromS = 0, toS = 30 },
                new RouteStreetSpan { label = "Test Boulevard", fromS = 30, toS = 390 },
                new RouteStreetSpan { label = "Main Road", fromS = 390, toS = 900 },
            },
        };

        [Test] public void AnUnsignalledTurnGetsAStopSignBarAndBlade()
        {
            var plan = DriveSignage.Plan(Route(), new[] { 375.0 });
            var stop = plan.Single(p => p.kind == DriveSignage.Kind.Stop);
            Assert.AreEqual(30 * DriveSignage.Inch, stop.width, 1e-9);
            Assert.AreEqual(7 * DriveSignage.Foot, stop.bottom, 1e-9);
            var bar = plan.Single(p => p.kind == DriveSignage.Kind.StopBar);
            Assert.AreEqual(24 * DriveSignage.Inch, bar.height, 1e-9);
            Assert.AreEqual(stop.s, bar.s, 1e-9);
            var blade = plan.Single(p => p.kind == DriveSignage.Kind.StreetName);
            Assert.AreEqual("Test Blvd", blade.text);
            Assert.AreEqual(6 * DriveSignage.Inch, blade.height, 1e-9, "4 in letters on a 25 mph street");
            Assert.Less(blade.width, 1.2, "a short blade, not the 2.2 m one in the ECHO clip");
            Assert.Greater(blade.bottom, stop.bottom + stop.height);
        }

        [Test] public void ASignalledTurnGetsTheOverheadNameInstead()
        {
            var plan = DriveSignage.Plan(Route(), new[] { 375.0 });
            var overhead = plan.Single(p => p.kind == DriveSignage.Kind.OverheadStreetName);
            Assert.AreEqual("Main Rd", overhead.text);
            Assert.AreEqual(18 * DriveSignage.Inch, overhead.height, 1e-9);
            Assert.Less(overhead.height, .94, "shorter than the 0.94 m checkpoint sign");
            Assert.IsFalse(plan.Any(p => p.kind == DriveSignage.Kind.Stop && p.s > 300));
        }

        [Test] public void SpeedLimitsFollowTheRoadAndTheMapWins()
        {
            var plan = DriveSignage.Plan(Route(), new[] { 375.0 });
            var limits = plan.Where(p => p.kind == DriveSignage.Kind.SpeedLimit).ToList();
            CollectionAssert.AreEqual(new[] { "SPEED LIMIT 25", "SPEED LIMIT 45" }, limits.Select(l => l.text).ToList());
            Assert.AreEqual(30 * DriveSignage.Inch, limits[1].width, 1e-9, "multi-lane size");
            var mapped = DriveSignage.Plan(Route(), new[] { 375.0 }, new System.Collections.Generic.Dictionary<string, double> { ["Main Road"] = 40 });
            Assert.IsTrue(mapped.Any(p => p.text == "SPEED LIMIT 40"));
        }

        [Test] public void TheSmallerStreetYieldsAndTheMapOverrides()
        {
            Assert.Less(DriveSignage.Rank("Starpass Court"), DriveSignage.Rank("Green Island Boulevard"));
            Assert.AreEqual(0, DriveSignage.Rank(null));
            var route = Route();
            route.streetSpans[0].label = "Big Boulevard";
            route.streetSpans[1].label = "Test Lane";
            Assert.IsFalse(DriveSignage.Plan(route, new[] { 375.0 }).Any(p => p.kind == DriveSignage.Kind.Stop), "boulevard into a lane doesn't stop");
            Assert.IsTrue(DriveSignage.Plan(route, new[] { 375.0 }, null, new[] { "court-boulevard" }).Any(p => p.kind == DriveSignage.Kind.Stop));
        }

        [Test] public void BladeSizesFollowTheLetterRules()
        {
            Assert.AreEqual(6 * DriveSignage.Inch, DriveSignage.BladeHeight(DriveSignage.LetterLocal), 1e-9);
            Assert.AreEqual(8 * DriveSignage.Inch, DriveSignage.BladeHeight(DriveSignage.LetterStandard), 1e-9);
            Assert.AreEqual(10 * DriveSignage.Inch, DriveSignage.BladeHeight(DriveSignage.LetterFast), 1e-9);
            Assert.AreEqual("Starpass Ct", DriveSignage.Abbreviate("Starpass Court"));
            Assert.AreEqual("Winston Trails S", DriveSignage.Abbreviate("Winston Trails South"));
            Assert.AreEqual("Green Island Blvd", DriveSignage.Abbreviate("Green Island Boulevard"));
            double len = DriveSignage.BladeLength("Starpass Ct", DriveSignage.LetterLocal);
            double steps = len / (6 * DriveSignage.Inch);
            Assert.AreEqual(System.Math.Round(steps), steps, 1e-6, "stock 6 in steps");
            Assert.That(len, Is.InRange(.75, 1.1));
        }

        [Test] public void APlanIsStableAndEmptyInputIsSafe()
        {
            var a = DriveSignage.Plan(Route(), new[] { 375.0 }).Select(p => p.ToString()).ToArray();
            var b = DriveSignage.Plan(Route(), new[] { 375.0 }).Select(p => p.ToString()).ToArray();
            CollectionAssert.AreEqual(a, b);
            Assert.IsEmpty(DriveSignage.Plan(null, null));
        }
    }
}
