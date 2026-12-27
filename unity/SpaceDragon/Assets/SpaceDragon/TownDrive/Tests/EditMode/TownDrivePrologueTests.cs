using System;
using NUnit.Framework;

namespace SpaceDragon.TownDrive.Tests
{
    /// <summary>The prologue's errands, school pickups and buckling challenge (December 27).
    /// Engine-free: runs in the Editor and in tools/unity/town-drive-statetest.</summary>
    public sealed class TownDrivePrologueTests
    {
        const double Dt = 1.0 / 60;

        static double Finish(BuckleChallenge belt, Func<int, double, bool> press)
        {
            for (int i = 0; i < 60 * 30; i++)
                if (belt.Step(Dt, press(i, belt.Tongue))) return belt.elapsed;
            return double.PositiveInfinity;
        }

        [Test] public void ErrandsComeBeforeTheGirlsThenLukeThenHome()
        {
            var p = new DrivePrologue();
            CollectionAssert.AreEqual(new[] { "errand-groceries", "errand-garden-center", "school-girls", "school-luke", "home" },
                Array.ConvertAll(DrivePrologue.DefaultPlan(), s => s.id));
            Assert.IsFalse(p.Arrive("school-girls"), "can't skip the errands");
            Assert.IsTrue(p.Arrive("errand-groceries"));
            Assert.IsFalse(p.Arrive("errand-groceries"), "a repeated trigger doesn't count twice");
            Assert.IsTrue(p.Arrive("errand-garden-center"));
            Assert.IsTrue(p.Arrive("school-girls"));
            CollectionAssert.AreEqual(new[] { "Luna", "Lyla" }, p.Aboard);
            Assert.AreEqual(3, p.ArrivalsRecorded);
        }

        [Test] public void TheVanWaitsUntilEveryoneAboardIsBuckled()
        {
            var p = new DrivePrologue();
            p.Arrive("errand-groceries"); p.Arrive("errand-garden-center"); p.Arrive("school-girls");
            Assert.IsFalse(p.CanDrive);
            Assert.IsFalse(p.Arrive("school-luke"));
            Finish(p.Belt("Luna"), (_, t) => Math.Abs(t - .5) < .05);
            Assert.IsFalse(p.CanDrive, "one of two buckled");
            Finish(p.Belt("Lyla"), (_, t) => Math.Abs(t - .5) < .05);
            Assert.IsTrue(p.CanDrive);
            Assert.IsTrue(p.Arrive("school-luke"));
            Assert.IsFalse(p.CanDrive, "Luke climbs in unbuckled");
        }

        [Test] public void OneWellTimedPressLatchesWithoutHelp()
        {
            var belt = new BuckleChallenge();
            double t = Finish(belt, (_, tongue) => Math.Abs(tongue - .5) < .05);
            Assert.Less(t, BuckleChallenge.Period, "inside the first pass");
            Assert.AreEqual(1, belt.presses);
            Assert.IsFalse(belt.assisted);
        }

        [Test] public void AMissCostsNothingAndHelpAlwaysFinishes()
        {
            // Mashing at the worst moment, an idle child, and a random presser all finish in time.
            var mash = new BuckleChallenge();
            Assert.LessOrEqual(Finish(mash, (i, tongue) => i % 20 == 0 && (Math.Abs(tongue - .5) > .3 || tongue == .5)), BuckleChallenge.GuideAfter + .5);
            Assert.IsTrue(mash.assisted);
            var idle = new BuckleChallenge();
            Assert.LessOrEqual(Finish(idle, (_, __) => false), BuckleChallenge.AutoAfter + Dt);
            Assert.IsTrue(idle.assisted);
            var rng = new Random(7);
            for (int child = 0; child < 200; child++)
            {
                var belt = new BuckleChallenge();
                Assert.LessOrEqual(Finish(belt, (_, __) => rng.NextDouble() < 1.0 / 60), BuckleChallenge.AutoAfter + Dt);
                Assert.AreEqual(BeltState.Latched, belt.state);
            }
        }

        [Test] public void TheWindowWidensThenSettles()
        {
            var belt = new BuckleChallenge();
            Assert.AreEqual(BuckleChallenge.Window, belt.HalfWindow);
            belt.misses = BuckleChallenge.WidenMisses;
            Assert.AreEqual(BuckleChallenge.WiderWindow, belt.HalfWindow);
            belt.misses = BuckleChallenge.GuideMisses;
            Assert.AreEqual(.5, belt.Tongue);
            Assert.IsTrue(belt.Step(Dt, true));
        }

        [Test] public void TheWindowIsTheSameAtEveryFrameRate()
        {
            foreach (double rate in new[] { 30.0, 60, 144, 240 })
            {
                var belt = new BuckleChallenge();
                double t = 0; bool latched = false;
                while (t < 1.6 && !latched) { t += 1 / rate; latched = belt.Step(1 / rate, Math.Abs(belt.Tongue - .5) < .05); }
                Assert.IsTrue(latched, $"{rate} Hz");
                Assert.AreEqual(.4, belt.elapsed, 1 / rate + .03, $"{rate} Hz: same moment in the swing");
            }
        }

        [Test] public void AReloadKeepsWhoIsAboardWithoutDuplicates()
        {
            var p = new DrivePrologue();
            p.Arrive("errand-groceries"); p.Arrive("errand-garden-center"); p.Arrive("school-girls");
            Finish(p.Belt("Luna"), (_, t) => Math.Abs(t - .5) < .05);
            string saved = p.Save();
            Assert.AreEqual("v1|3|Luna=L|Lyla=O", saved);
            var back = DrivePrologue.Load(saved + "|Lyla=L|Luke=L|Nobody=L");
            CollectionAssert.AreEqual(new[] { "Luna", "Lyla" }, back.Aboard);
            Assert.AreEqual(BeltState.Latched, back.Belt("Luna").state);
            Assert.AreEqual(BeltState.Open, back.Belt("Lyla").state);
            Assert.AreEqual("school-luke", back.Next.id);
            Assert.AreEqual(0, DrivePrologue.Load("garbage").StopIndex);
            Assert.AreEqual(2, DrivePrologue.Load("v1|3").Aboard.Count, "riders of passed stops come back");
        }

        [Test] public void NoRealSchoolIsNamed()
        {
            foreach (var stop in DrivePrologue.DefaultPlan())
                if (stop.kind == PrologueStopKind.SchoolPickup)
                    Assert.That(stop.label, Is.EqualTo("The girls' school").Or.EqualTo("Luke's school"));
        }
    }
}
