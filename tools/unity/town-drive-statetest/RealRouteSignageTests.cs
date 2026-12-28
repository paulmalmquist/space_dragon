using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;

namespace SpaceDragon.TownDrive.Tests
{
    /// <summary>The sign plan on the real Town Drive route data. Outside Unity only, because it
    /// reads the JSON with System.Text.Json; the Editor tests use small hand-made routes.</summary>
    public sealed class RealRouteSignageTests
    {
        static string Text() => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "town-drive-v001.json"));

        static TownDriveData Load() =>
            JsonSerializer.Deserialize<TownDriveData>(Text(), new JsonSerializerOptions { IncludeFields = true });

        static double[] Signals()
        {
            using var doc = JsonDocument.Parse(Text());
            return doc.RootElement.GetProperty("trafficSignals").EnumerateArray().Select(t => t.GetProperty("s").GetDouble()).ToArray();
        }

        [Test] public void MappedAfternoonCoversEveryStopAndPlansTheViews()
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "town-drive-v002.json");
            var data = JsonSerializer.Deserialize<TownDriveData>(File.ReadAllText(path),
                new JsonSerializerOptions { IncludeFields = true });
            var route = new DriveRoute(data.route);
            var traffic = new DriveTraffic(route);
            var stops = data.route.prologueStops;
            Assert.AreEqual(2, data.schemaVersion);
            Assert.AreEqual("town-drive-v2", data.routeId);
            Assert.AreEqual(1, data.route.estimatedDistanceScale);
            Assert.Greater(route.Length, 20000);
            Assert.IsFalse(data.route.streetSpans.Any(street => street.invented));
            CollectionAssert.AreEqual(DrivePrologue.DefaultPlan().Select(p => p.id), stops.Select(p => p.id));
            CollectionAssert.IsOrdered(stops.Select(p => p.s).ToArray());
            foreach (var stop in stops)
            {
                var p = route.PointAtDistance(stop.s);
                Assert.AreEqual(stop.x, p.x, .001);
                Assert.AreEqual(stop.z, p.z, .001);
                Assert.Greater(route.RecommendedSpeedAt(stop.s), 0);
                Assert.Less(stop.s, route.Length);
            }
            var placements = DriveSignage.Plan(data.route, traffic.Signals.Select(signal => signal.s).ToArray(),
                mappedStops: data.route.mappedStopTurns);
            foreach (DriveSignage.Kind kind in System.Enum.GetValues(typeof(DriveSignage.Kind)))
                Assert.IsTrue(placements.Any(sign => sign.kind == kind), kind.ToString());
            Assert.IsTrue(placements.Any(p => p.text == "SPEED LIMIT 45"));
            Assert.IsTrue(placements.Any(p => p.text == "Hypoluxo Rd"));
            Assert.IsTrue(placements.Any(p => p.kind == DriveSignage.Kind.Stop && p.s > 9 && p.s < 32));
            Assert.IsTrue(traffic.Vehicles.All(v => v.direction == 1));
            foreach (var section in data.route.sections)
                Assert.Less(DriveRoute.LaneOffset(section), DriveRoute.RoadHalfWidth(section));
            TestContext.WriteLine($"{placements.Count} placements, {traffic.Signals.Length} signals.");
        }

        [Test] public void TheRealRoutePlansStandardSigns()
        {
            var data = Load();
            var signals = Signals();
            var plan = DriveSignage.Plan(data.route, signals);
            foreach (var p in plan) TestContext.WriteLine(p);
            Assert.GreaterOrEqual(plan.Count(p => p.kind == DriveSignage.Kind.Stop), 2, "out of the court, and back in from the invented connector");
            Assert.IsFalse(plan.Any(p => p.kind == DriveSignage.Kind.Stop && p.s > 4300), "no stop turning into the court from the boulevard");
            var blades = plan.Where(p => p.kind == DriveSignage.Kind.StreetName || p.kind == DriveSignage.Kind.OverheadStreetName).ToList();
            Assert.IsNotEmpty(blades);
            Assert.IsTrue(blades.All(p => p.height <= 18 * DriveSignage.Inch + 1e-9), "no blade taller than 18 in");
            Assert.IsTrue(blades.Where(p => p.kind == DriveSignage.Kind.StreetName).All(p => p.width < 1.6), "post blades under 1.6 m");
            Assert.IsTrue(plan.Where(p => p.kind == DriveSignage.Kind.Stop).All(p => p.bottom >= 7 * DriveSignage.Foot - 1e-9));
            Assert.IsTrue(plan.Any(p => p.kind == DriveSignage.Kind.OverheadStreetName && p.text == "Hypoluxo Rd"));
            Assert.IsFalse(plan.Any(p => p.text != null && p.text.Contains("Invented")));
        }
    }
}
