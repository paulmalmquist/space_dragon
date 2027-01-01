using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class GooPressureTests
    {
        [Test]
        public void ThreeDistinctStrokesFillTheSeamBeforeExpansion()
        {
            int peaks = 0;
            GooPressure last = default;
            for (int i = 0; i <= 1000; i++)
            {
                var p = new GooPressure(i / 1000f);
                Assert.That(p.Fill, Is.GreaterThanOrEqualTo(last.Fill));
                Assert.That(p.Swell, Is.GreaterThanOrEqualTo(last.Swell));
                if (p.Stroke >= .95f && last.Stroke < .95f) peaks++;
                if (p.Swell > 0) Assert.That(p.Pumps, Is.EqualTo(3));
                last = p;
            }
            Assert.That(peaks, Is.EqualTo(3));
            Assert.That(last.Fill, Is.EqualTo(1));
            Assert.That(last.Swell, Is.EqualTo(1));
            Assert.That(last.Grip, Is.Zero);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void ReleasingWorkHoldsPressureAndOnlyCompletionKicksTheSuitClear(int hz)
        {
            var run = new BoardingStateTests.Run();
            var b = run.Boarding;
            b.UseHatch = true;
            var dt = 1f / hz;
            string id = LargeCraftState.BoardingId("heart");
            var dragon = new BoardingDragon(Vector3.zero, Vector3.zero, Quaternion.identity);
            var t = new BoardingTarget(id, new Vector3(0, -8, 65), Vector3.zero,
                Quaternion.identity, true, Vector3.down * 3.3f);
            b.Deploy("luna", id, dragon, SabotageStyle.Luna.WorkScale);
            for (int i = 0; i < hz * 12 && b.Progress < .53f; i++)
                b.Tick(dt, dragon, t, new BoardingInput(Vector2.zero, work: true));
            float fill = new GooPressure(b.Progress).Fill;
            Assert.That(fill, Is.InRange(.65f, .69f));
            for (int i = 0; i < hz / 2; i++) b.Tick(dt, dragon, t, default);
            Assert.That(new GooPressure(b.Progress).Fill, Is.EqualTo(fill));
            Assert.That(b.ClearingPlate, Is.False);
            for (int i = 0; i < hz * 2 && b.Dismantles == 0; i++)
                b.Tick(dt, dragon, t, new BoardingInput(Vector2.zero, work: true));
            Assert.That(b.ClearingPlate, Is.True);
            float y = b.Position.y;
            for (int i = 0; i < hz / 3; i++) b.Tick(dt, dragon, null, default);
            Assert.That(b.Position.y, Is.LessThan(y - .25f));
            for (int i = 0; i < hz * 10 && b.Outside; i++) b.Tick(dt, dragon, null, default);
            Assert.That(b.Dismantles, Is.EqualTo(1));
            Assert.That(b.Outside, Is.False);
            b.Deploy("luna", id, dragon);
            b.Recall();
            Assert.That(b.ClearingPlate, Is.False);
        }
    }
}
