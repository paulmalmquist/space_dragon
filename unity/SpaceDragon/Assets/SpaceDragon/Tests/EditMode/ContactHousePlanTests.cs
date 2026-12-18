using System;
using System.Collections.Generic;
using NUnit.Framework;
using Kind = SpaceDragon.FirstContact.ContactHousePlan.Kind;

namespace SpaceDragon.FirstContact.Tests
{
    // Horizontal clearance and floor continuity of the authored plan. Live
    // collision sweeps are covered separately by the Unity physics fixtures.
    public sealed class ContactHousePlanTests
    {
        private static string Obstruction(float x, float z, float bottom, float top, float radius)
        {
            foreach (var p in ContactHousePlan.Parts)
            {
                if (p.Y1 <= bottom || p.Y0 >= top) continue;
                float dx = Math.Max(0, Math.Max(p.X0 - x, x - p.X1));
                float dz = Math.Max(0, Math.Max(p.Z0 - z, z - p.Z1));
                if (dx * dx + dz * dz < radius * radius) return p.Name;
            }
            return null;
        }

        [Test]
        public void VolumeExtentsAndLabelsAreUnambiguous()
        {
            var names = new HashSet<string>();
            foreach (var p in ContactHousePlan.Parts)
            {
                Assert.That(names.Add(p.Name), Is.True, p.Name);
                Assert.That(p.X1 > p.X0 && p.Y1 > p.Y0 && p.Z1 > p.Z0, Is.True, p.Name);
            }
        }

        [Test]
        public void CharacterFitsFromTvToGarageAroundDriveAndBackThroughFrontDoor()
        {
            var path = new (float x, float z)[] {
                (-6.35f, 1.37f), (-8.15f, 1.37f), (-10.01f, .86f), (-12.42f, .91f),
                (-15.35f, .92f), (-15.35f, 5.45f), (-12.12f, 6.62f), (-13.07f, 7.38f),
                (-15.35f, 5.45f), (-20f, 5.45f), (-20f, .7f), (-15.35f, .7f),
                (-12.4f, .84f), (-8.1f, 1.34f), (-6.35f, 1.37f)
            };
            float prior = ContactHousePlan.Floor;
            for (int i = 1; i < path.Length; i++)
            for (int sample = 0; sample <= 100; sample++)
            {
                float u = sample / 100f;
                float x = path[i - 1].x * (1 - u) + path[i].x * u;
                float z = path[i - 1].z * (1 - u) + path[i].z * u;
                // The original living-room slab reaches the TV partition.
                float level = x >= -7.5f ? ContactHousePlan.Floor : float.NegativeInfinity;
                foreach (var p in ContactHousePlan.Parts)
                    if ((p.Surface == Kind.Floor || p.Surface == Kind.Drive) &&
                        x >= p.X0 && x <= p.X1 && z >= p.Z0 && z <= p.Z1)
                        level = Math.Max(level, p.Y1);

                Assert.That(Math.Abs(level - prior), Is.LessThan(.22f), $"Step at {x}, {z}");
                // Permit the .115 m threshold step. Include .025 m controller skin.
                Assert.That(Obstruction(x, z, level + .22f, level + 1.8f, .275f), Is.Null, $"Blocked at {x}, {z}");
                prior = level;
            }
        }

        [TestCase(-7.5f, 0f, "TV partition")]
        [TestCase(-8.5f, 1.73f, "Kitchen return")]
        [TestCase(-10.4f, -1.43f, "Dining group")]
        [TestCase(-16.5f, -.13f, "Open front door")]
        [TestCase(-15f, -2.61f, "Bench")]
        [TestCase(-11f, 5f, "Shelving")]
        [TestCase(-13f, 8.3f, "Bikes")]
        [TestCase(-22f, 3.6f, "Road border")]
        public void FurnitureAndBoundariesBlockTheBody(float x, float z, string expected)
        {
            Assert.That(Obstruction(x, z, .3f, 1.8f, .25f), Is.EqualTo(expected));
        }

        [Test]
        public void SoundAndBreadcrumbsMatchTheWalk()
        {
            Assert.That(ContactHousePlan.Indoors(-10, 1), Is.True);
            Assert.That(ContactHousePlan.Indoors(-15, 5), Is.True);
            Assert.That(ContactHousePlan.Indoors(-18, 5), Is.False);
            Assert.That(ContactHousePlan.Paved(-18, 5), Is.True);
            Assert.That(ContactHousePlan.Paved(4, 2), Is.False);
            Assert.That(ContactHousePlan.ReturnHint(-19, 2), Does.Contain("front door"));
            Assert.That(ContactHousePlan.ReturnHint(-14, 4), Does.Contain("hall"));
            Assert.That(ContactHousePlan.ReturnHint(-4, 0), Is.Empty);
        }

        [Test]
        public void TourVisitsAllViewsInOrderWithClearLensPositionsAndNoWrapGaps()
        {
            var tour = new ContactHouseTour();
            var ids = new[] { "lounge", "dining", "kitchen", "hall", "garage", "workshop", "porch",
                "front", "street", "workstation", "threshold", "lanai", "pool", "lakeside", "lawn" };
            Assert.That(tour.Count, Is.EqualTo(ids.Length));
            tour.Open();
            foreach (string expected in ids)
            {
                var view = tour.Current;
                var e = view.Eye;
                Assert.That(view.Id, Is.EqualTo(expected));
                Assert.That(view.Title, Is.Not.Empty);
                Assert.That(view.Fov, Is.InRange(.5f, 1.2f));
                Assert.That(view.Eye, Is.Not.EqualTo(view.Target));
                Assert.That(Obstruction(e.x, e.z, e.y - .11f, e.y + .11f, .11f), Is.Null, expected);
                tour.Step(1);
            }
            Assert.That(tour.Index, Is.Zero);
            tour.Step(-1);
            Assert.That(tour.Current.Id, Is.EqualTo("lawn"));
            tour.Close();
            tour.Step(1);
            Assert.That(tour.Active, Is.False);
            Assert.That(tour.Current.Id, Is.Null);
        }

        [Test]
        public void LaunchTimingStaysAlignedWithBrowserAndCanBeSkippedAtEveryCut()
        {
            Assert.That(FirstContactProgress.SignalAt, Is.EqualTo(.83f));
            Assert.That(FirstContactProgress.CutToYardAt, Is.EqualTo(1.18f));
            Assert.That(FirstContactProgress.ImpactAt, Is.EqualTo(1.65f));
            Assert.That(FirstContactProgress.RevealDurationSeconds, Is.EqualTo(2.35f));
            foreach (float seconds in new[] { 0, .83f, 1.18f, 1.65f, 2.34f })
            {
                var progress = new FirstContactProgress();
                progress.AdvanceReveal(seconds);
                Assert.That(progress.Phase, Is.EqualTo(ContactPhase.Reveal));
                progress.SkipReveal();
                Assert.That(progress.Phase, Is.EqualTo(ContactPhase.Play));
                Assert.That(progress.PodRewardCount, Is.Zero);
            }
        }
    }
}
