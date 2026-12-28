using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class BoardingClipRouteTests
    {
        [TestCase(30)] [TestCase(60)] [TestCase(240)]
        public void LiveFormationDockWorkAndHalfwayRecall(int rate)
        {
            var tuning = ScriptableObject.CreateInstance<DogfightTuning>();
            try
            {
                var member = new BoardingState(tuning.Boarding);
                var flight = new FlightState();
                var pilot = new BoardingClipRoute();
                var first = new EnemyRoleState(EnemyRole.Fighter, tuning);
                var second = new EnemyRoleState(EnemyRole.Fighter, tuning);
                var a = new RolePilotState(0, first, tuning);
                var b = new RolePilotState(1, second, tuning);
                a.Reset(flight.Position);
                b.Reset(flight.Position);
                float dt = 1f / rate, time = 0, lastAboard = 0, leg = 0;
                for (int i = 0; i < rate * 50 && !pilot.Complete; i++)
                {
                    bool initial = member.Runs == 0 || (member.Runs == 1 && member.Outside);
                    var target = initial ? a : b;
                    string id = initial ? "one" : "two";
                    float gap = Vector3.Distance(member.Position, target.Position);
                    bool locked = time - lastAboard >= tuning.AcquireSecondsHealthy;
                    var action = pilot.Next(member, locked, gap);
                    if (action == BoardingClipAction.Deploy)
                    {
                        Assert.That(locked, Is.True);
                        Assert.That(member.Deploy("luke", id, BoardingDragon.From(flight)), Is.True);
                    }
                    if (member.Runs == 2 && member.Phase == BoardingPhase.Deploying) leg = gap;
                    if (action == BoardingClipAction.Recall)
                    {
                        Assert.AreEqual(BoardingPhase.Flying, member.Phase);
                        Assert.That(gap / leg, Is.InRange(.48f, .5f));
                    }
                    time += dt;
                    flight.Tick(dt, default);
                    if (!first.Dead) a.Tick(dt, time, flight);
                    b.Tick(dt, time, flight);
                    var input = new BoardingInput(Vector2.zero, action == BoardingClipAction.Work, action == BoardingClipAction.Recall);
                    bool outside = member.Outside;
                    member.Tick(dt, BoardingDragon.From(flight), new BoardingTarget(id, target.Position,
                        target.Velocity, target.Rotation, !initial || !first.Dead), input);
                    if (member.Dismantles == 1 && !first.Dead)
                    {
                        Assert.AreEqual("one", member.LastDismantledId);
                        Assert.IsFalse(member.Helped);
                        first.ApplyDamage(WeaponKind.Finisher, first.Health, member.Position - a.Position, a.Forward);
                    }
                    if (outside && !member.Outside) lastAboard = time;
                }
                Assert.IsTrue(first.Dead);
                Assert.IsFalse(second.Dead);
                Assert.IsTrue(pilot.Complete);
                Assert.AreEqual(BoardingPhase.Aboard, member.Phase);
                TestContext.Progress.WriteLine($"Boarding route at {rate} Hz finished in {time:F2} s.");
            }
            finally { Object.DestroyImmediate(tuning); }
        }

        [Test]
        public void AFailedFirstDockCannotMasqueradeAsTheSecondSortie()
        {
            var member = new BoardingState();
            var pilot = new BoardingClipRoute();
            var dragon = new BoardingDragon(Vector3.zero, Vector3.zero, Quaternion.identity);
            Assert.AreEqual(BoardingClipAction.Wait, pilot.Next(member, false, 0));
            Assert.AreEqual(BoardingClipAction.Deploy, pilot.Next(member, true, 0));
            member.Deploy("luke", "lost", dragon);
            for (int i = 0; i < 600; i++) member.Tick(1f / 60, dragon, null, default);
            Assert.AreEqual(BoardingPhase.Aboard, member.Phase);
            Assert.AreEqual(BoardingClipAction.Wait, pilot.Next(member, true, 0));
            Assert.AreEqual(BoardingClipAction.Wait, pilot.Next(member, true, 0));
            Assert.IsFalse(pilot.Complete);
        }
    }
}
