using System;
using System.IO;
using NUnit.Framework;
using SpaceDragon.TownDrive.UnityRuntime;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveAfternoonTests
    {
        TownDriveData data;
        static readonly DriveInput Gas = new DriveInput { throttle = 1 };

        [OneTimeSetUp]
        public void Load()
        {
            var json = Path.Combine(Application.dataPath, "SpaceDragon", "TownDrive", "Data", "town-drive-v002.json");
            data = TownDriveJson.Parse(File.ReadAllText(json));
        }

        TownDriveSession Open(string saved = null)
        {
            var session = new TownDriveSession(data);
            session.StartAfternoon(data.route.prologueStops, saved);
            return session;
        }

        [Test]
        public void TwoDriversLeavingTheSameStopLineCanMerge()
        {
            var route = new DriveRoute(data.route);
            var traffic = new DriveTraffic(route, 2);
            var section = Array.Find(data.route.sections, r => !r.oneWay && r.endS - r.startS > 140);
            Assert.That(section, Is.Not.Null);
            for (int i = 0; i < 2; ++i)
            {
                var car = traffic.Vehicles[i];
                car.s = section.startS + 24;
                car.lane = i;
                car.speed = 0;
            }
            var parked = new DriveState { x = 100000, z = 100000 };
            for (int i = 0; i < 200; ++i)
            {
                parked.elapsedSeconds += .1;
                traffic.AdvanceTo(parked);
                if (Math.Abs(traffic.Vehicles[0].s - traffic.Vehicles[1].s) >= 7.5) return;
            }
            Assert.Fail("Both drivers waited for the other after the light changed.");
        }

        [Test]
        public void DriveFromTheHallThroughBothPickupsWithTheActualPilotControls()
        {
            var session = Open();
            Assert.That(session.WalkFromHome(), Is.True);
            var trip = session.Afternoon;
            int released = 0, skipped = 0, presses = 0;
            int roadStart = -1, included = 0;
            for (int frame = 0; frame < 60 * 900; ++frame)
            {
                var path = session.Departure;
                if (path != null && (path.AtDoor || path.AtVan)) Assert.That(session.Interact(), Is.True);
                bool neutral = frame < 48 || (path != null && path.WaitingForPedals) || trip.WaitingForRelease;
                if (trip.WaitingForRelease) { roadStart = frame; ++released; }
                if (trip.Phase == AfternoonPhase.Buckling && trip.Belt.elapsed >= 2 && Math.Abs(trip.Belt.Tongue - .5) < .06)
                {
                    Assert.That(session.Interact(), Is.True);
                    ++presses;
                }
                if (trip.CanSkip(session.State.routeS) && trip.Seconds > 8.5)
                {
                    Assert.That(session.SkipToApproach(), Is.True);
                    ++skipped;
                }
                if (roadStart < 0 || trip.IncludeInFilm(session.State.routeS, (frame - roadStart) / 60.0))
                    ++included;
                session.Advance(1.0/60, neutral ? default : Gas);
                if (!trip.Progress.CanDrive && session.State.speed != 0) Assert.Fail("Drove with a belt open.");
                if (trip.Phase == AfternoonPhase.Home) break;
            }
            Assert.That(released, Is.EqualTo(1));
            Assert.That(skipped, Is.EqualTo(4));
            Assert.That(presses, Is.EqualTo(3));
            Assert.That(trip.Progress.Save(), Is.EqualTo("v1|5|Luna=L|Lyla=L|Luke=L"));
            Assert.That(session.State.x, Is.EqualTo(DriveDeparture.VanX).Within(.001));
            Assert.That(session.State.z, Is.EqualTo(DriveDeparture.VanZ).Within(.001));
            Assert.That(session.Guide, Is.Null);
            Assert.That(session.Garden, Is.Null);
            Assert.That(session.Find.Found, Is.False);
            Assert.That(session.State.completed, Is.True);
            TestContext.WriteLine($"Estimated capture {included + 240} frames, simulation {session.State.elapsedSeconds:F1} seconds.");
            Assert.That(included + 240, Is.InRange(7200,10800));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(240)]
        public void ResumeOpenBeltCannotSkipOrDriveAndHelpAdvancesIt(int fps)
        {
            var session = Open("v1|3|Luna=L|Lyla=O");
            var trip = session.Afternoon;
            Assert.That(trip.Rider, Is.EqualTo(1));
            Assert.That(session.SkipToApproach(), Is.False);
            session.SetPaused(true);
            session.Advance(.1, Gas);
            Assert.That(trip.Belt.elapsed, Is.Zero);
            session.SetPaused(false);
            double stop = session.State.routeS;
            for (int i = 0; i < fps * 15 + 4; ++i) session.Advance(1.0 / fps, Gas);
            Assert.That(session.State.speed, Is.Zero);
            Assert.That(session.State.routeS, Is.EqualTo(stop));
            Assert.That(trip.Progress.Save(), Is.EqualTo("v1|3|Luna=L|Lyla=L|help=Lyla"));
            Assert.That(trip.Progress.Belt("Lyla").assisted, Is.True);
            var resume = Open(trip.Progress.Save());
            Assert.That(resume.Afternoon.Progress.Belt("Lyla").assisted, Is.True);
            Assert.That(resume.Afternoon.Progress.Belt("Luna").assisted, Is.False);
            Assert.That(resume.Afternoon.Progress.Next.id, Is.EqualTo("school-luke"));
            Assert.That(resume.Afternoon.Progress.Aboard.Count, Is.EqualTo(2));
        }
    }
}
