using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Dot = SpaceDragon.FirstContact.ContactPlan.Dot;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class ContactPlanTests
    {
        private ContactPlan data;

        [OneTimeSetUp]
        public void Load()
        {
#if UNITY_EDITOR
            string text = Resources.Load<TextAsset>("ContactPlan").text;
#else
            string text = System.IO.File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "ContactPlan.json"));
#endif
            data = JsonUtility.FromJson<ContactPlan>(text);
            Assert.That(data.Usable(), Is.True);
        }

        [Test]
        public void BothLevelsHaveRenderablePartsAndUnobstructedLandings()
        {
            Assert.That(new ContactPlan().Usable(), Is.False);
            var walk = new ContactPlanWalk(data);
            foreach (var level in data.floors)
            {
                Assert.That(walk.Current, Is.SameAs(level));
                foreach (var part in level.parts)
                {
                    Assert.That(part.kind, Is.EqualTo("box").Or.EqualTo("ball").Or.EqualTo("cylinder"));
                    Assert.That(part.color, Does.StartWith("#"));
                    Assert.That(Math.Min(part.w, Math.Min(part.h, part.l)), Is.GreaterThan(0));
                }
                for (int i = 0; i < level.rooms.Length; i++)
                {
                    Assert.That(walk.VisitRoom(i), Is.True, level.rooms[i].name);
                    Assert.That(level.CanStand(walk.Feet), Is.True);
                    Assert.That(walk.Room, Is.EqualTo(level.rooms[i].name));
                }
                Assert.That(walk.VisitStairs(), Is.True);
                Assert.That(walk.ChangeFloor(), Is.True);
            }
            Assert.That(walk.Level, Is.Zero);
            Assert.That(walk.VisitPorch(), Is.True);
            Assert.That(walk.OnPorch, Is.True);
            Assert.That(walk.ChangeFloor(), Is.False);
            walk.Reset();
            Assert.That(walk.Room, Is.EqualTo("Entry"));
        }

        [TestCase(1, 12, 6, "Primary bedroom")]
        [TestCase(1, 6, 10, "Primary bedroom")]
        [TestCase(1, 7.5f, 13, "Walk-in closet")]
        [TestCase(1, 11, 13, "Hall")]
        [TestCase(1, 14.5f, 29.25f, "Loft playroom")]
        [TestCase(1, 16, 24.75f, "Loft playroom")]
        [TestCase(1, 18, 24.75f, "Kids bath")]
        [TestCase(1, 18, 30, "Laundry")]
        [TestCase(1, 13.5f, 31.75f, "Stairs")]
        [TestCase(1, 8, 31.75f, "Girls bedroom")]
        [TestCase(0, 14.5f, 30, "Theater room")]
        [TestCase(0, 15, 11.25f, "Kids playroom")]
        [TestCase(0, 17, 11.25f, "Porch")]
        [TestCase(0, 18, 36, "Stairs")]
        [TestCase(0, 20, 36, "Powder room")]
        public void LabelsRespectWallsAndThresholds(int level, float x, float d, string room)
        {
            var point = new Dot(x, d);
            Assert.That(data.floors[level].CanStand(point), Is.True, "Check an actual walk position");
            Assert.That(data.floors[level].Nearest(point), Is.EqualTo(room));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void StairMarkerClearsTheTreadsWithoutMovingTheWalker(int floor)
        {
            var level = data.floors[floor];
            Assert.That(level.MarkerHeight(level.stairs, 1.18f), Is.Positive);
            Assert.That(level.MarkerHeight(new Dot(12, 25), 1.18f), Is.Zero);
            foreach (int index in level.treads)
            {
                var step = level.parts[index];
                Assert.That(level.MarkerHeight(new Dot(step.x, step.d), 0),
                    Is.EqualTo(step.y + step.h / 2).Within(.001));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        public void EveryRoomIsWalkableFromStairsWithoutTeleport(int floor)
        {
            var level = data.floors[floor];
            var queue = new Queue<(int x, int d)>();
            var seen = new HashSet<(int x, int d)>();
            var connected = new List<Dot>();
            void Visit(int x, int d)
            {
                if (!seen.Add((x, d))) return;
                var at = new Dot(x * .5f, d * .5f);
                if (!level.CanStand(at)) return;
                connected.Add(at);
                queue.Enqueue((x, d));
            }
            Visit((int)(level.stairs.x * 2), (int)(level.stairs.d * 2));
            while (queue.Count > 0)
            {
                var (x, d) = queue.Dequeue();
                Visit(x + 1, d); Visit(x - 1, d); Visit(x, d - 1); Visit(x, d + 1);
            }
            foreach (var room in level.rooms)
            {
                Assert.That(level.Landing(room.at, out Dot landing), Is.True);
                Assert.That(connected.Exists(point => point.Squared(landing) < .65f), Is.True, room.name);
            }
        }

        [Test]
        public void LargeMovementsCannotCrossWallsOrFurniture()
        {
            var walk = new ContactPlanWalk(data);
            var start = walk.Feet;
            walk.Move(float.NaN, 0);
            walk.Move(0, float.PositiveInfinity);
            Assert.That(walk.Feet.Squared(start), Is.Zero);
            foreach (var level in data.floors)
            {
                foreach (var wall in level.walls)
                    Assert.That(level.CanStand(wall.a), Is.False);
                foreach (var item in level.furnishings)
                    Assert.That(level.CanStand(new Dot((item.x1 + item.x2) / 2, (item.d1 + item.d2) / 2)), Is.False);
            }
            walk.Move(0, -80);
            Assert.That(walk.Current.CanStand(walk.Feet), Is.True);
            Assert.That(walk.Feet.d, Is.GreaterThan(18.9f), "Must stop before kitchen island.");
            Assert.That(walk.Feet.d, Is.LessThan(start.d));
        }
    }
}
