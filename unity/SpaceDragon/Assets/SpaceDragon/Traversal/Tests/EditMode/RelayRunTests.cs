using System;
using System.Collections.Generic;
using NUnit.Framework;
#if UNITY_EDITOR
using System.Reflection;
using SpaceDragon.Playground;
using UnityEngine;
#endif

namespace SpaceDragon.Traversal.Tests
{
    public sealed class RelayRunTests
    {
        private static PlaygroundSession Create() =>
            new PlaygroundSession(RelayRunData.Create(), collect: RelayRunProgress.Collect);

#if UNITY_EDITOR
        sealed class PracticeStore : Dictionary<string, string>, IPlaygroundStore
        {
            public string Read(string key) => TryGetValue(key, out var text) ? text : "";
            public void Write(string key, string value) => this[key] = value;
            public void Flush() { }
        }

        [Test]
        public void RelayUnloadKeepsBothSaveSlotsAndBestWhenDistrictIsDestroyedFirst()
        {
            const string key = "space-dragon.relay-run.v1";
            var world = RelayRunData.Create();
            var original = PlaygroundSession.Encode(new PlaygroundSave
            {
                world = world.id, collected = Array.ConvertAll(world.sparks, spot => spot.id)
            }) + "gates=5\n";
            var store = new PracticeStore
            {
                [key] = original, [PlaygroundGame.SaveKey] = "other practice", [PlaygroundGame.BackupKey] = "other backup"
            };
            var host = new GameObject("Relay save test");
            var district = host.AddComponent<RelayRunDistrict>();
            var game = host.AddComponent<PlaygroundGame>();
            // SendMessage asserts on a runtime-only behaviour outside Play Mode.
            void Call(string name) => typeof(PlaygroundGame)
                .GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, null);
            try
            {
                district.Configure(Array.Empty<Transform>(), null, host.transform, Array.Empty<GameObject>());
                game.UseRelayDistrict(district);
                game.UseStore(store);
                Call("Awake");
                Call("LoadSave");
                Assert.That(district.Best, Is.EqualTo(5));
                game.Session.Place(1, 0, 0);
                UnityEngine.Object.DestroyImmediate(district);
                Call("SaveNow");
                var saved = PlaygroundSession.Decode(store[key], out var status);
                Assert.That(status, Is.EqualTo(PlaygroundSaveStatus.Restored));
                Assert.That(saved.x, Is.EqualTo(1));
                Assert.That(saved.collected.Length, Is.EqualTo(4));
                Assert.That(store[key], Does.Contain("\ngates=5\n"));
                Assert.That(store[key + ".backup"], Is.EqualTo(original));
                Assert.That(store[PlaygroundGame.SaveKey], Is.EqualTo("other practice"));
                Assert.That(store[PlaygroundGame.BackupKey], Is.EqualTo("other backup"));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }
#endif

        [Test]
        public void AStreetSignalCanBeCaughtDuringASwingOnlyOnce()
        {
            var world = RelayRunData.Create();
            var collected = new HashSet<string>();
            var hero = new HeroState { x = 0, y = 9, z = 10, mode = HeroMode.Swing };
            Assert.That(RelayRunProgress.Collect(world, hero, collected), Is.True);
            Assert.That(RelayRunProgress.Collect(world, hero, collected), Is.False);
            Assert.That(collected, Is.EquivalentTo(new[] { "relay-1" }));
            hero.x = -3; hero.z = 37;
            Assert.That(RelayRunProgress.Collect(world, hero, collected), Is.False);
        }

        [Test]
        public void ReceiverRequiresEverySignalAndLandingOnTheRoof()
        {
            var world = RelayRunData.Create();
            var collected = new HashSet<string> { "relay-1", "relay-2" };
            var hero = new HeroState { x = 0, y = 6, z = 80, mode = HeroMode.Ground, groundId = "tower" };
            Assert.That(RelayRunProgress.Collect(world, hero, collected), Is.False);
            collected.Add("relay-3");
            hero.mode = HeroMode.Air;
            Assert.That(RelayRunProgress.Collect(world, hero, collected), Is.False);
            hero.mode = HeroMode.Ground;
            Assert.That(RelayRunProgress.Collect(world, hero, collected), Is.True);
            Assert.That(RelayRunProgress.Collect(world, hero, collected), Is.False);
        }

        [Test]
        public void ReturnFlightMatchesTheBrowserSteeringTrace()
        {
            var flight = new RelayReturnFlight();
            for (int i = 0; i < 900; i++)
                flight.Advance(TraversalTuning.Step, i < 240 ? -0.85 : 0.6, i < 180 ? 0.5 : -0.7, i > 330);
            Assert.That(flight.X, Is.EqualTo(RelayRunData.ReferenceX).Within(1e-8));
            Assert.That(flight.Y, Is.EqualTo(RelayRunData.ReferenceY).Within(1e-8));
            Assert.That(flight.Z, Is.EqualTo(RelayRunData.ReferenceZ).Within(1e-8));
            Assert.That(flight.Hits, Is.EqualTo(RelayRunData.ReferenceHits));
            Assert.That(flight.Passed, Is.EqualTo(RelayRunData.ReferencePassed));
        }

        [Test]
        public void AllRingsCanBeReachedAndAnyMissesStillArriveSafely()
        {
            var pilot = new RelayReturnFlight();
            var idle = new RelayReturnFlight();
            for (int i = 0; i < 2200 && !pilot.Finished; i++)
            {
                var target = RelayRunData.Gates[Math.Min(pilot.Passed, RelayRunData.Gates.Length - 1)];
                pilot.Advance(TraversalTuning.Step, (pilot.X - target.x) * 0.7, (target.y - pilot.Y) * 0.7, false);
                idle.Advance(TraversalTuning.Step, 1, 0, false);
            }
            Assert.That(pilot.Finished && idle.Finished, Is.True);
            Assert.That(pilot.Hits, Is.EqualTo(5));
            Assert.That(idle.Hits, Is.LessThan(5));
            double finalZ = pilot.Z;
            pilot.Advance(1, 0, 0, true);
            Assert.That(pilot.Z, Is.EqualTo(finalZ));
            var saved = RelayReturnFlight.Completed(3);
            Assert.That(saved.Finished && saved.Hits == 3 && saved.Passed == 5, Is.True);
        }

        [Test]
        public void AFullGroundRouteClimbsMantlesTransmitsAndRestores()
        {
            var session = Create();
            var events = HeroEvent.None;
            foreach (var spot in session.World.sparks)
            {
                for (int step = 0; step < 2000 && !session.IsCollected(spot.id); step++)
                {
                    var hero = session.Hero;
                    double x = spot.x - hero.x, z = spot.z - hero.z;
                    double distance = Math.Sqrt(x * x + z * z);
                    session.Advance(TraversalTuning.Step, x / Math.Max(1, distance), z / Math.Max(1, distance), false, true);
                    events |= session.FrameEvents;
                }
                Assert.That(session.IsCollected(spot.id), Is.True, spot.id);
            }
            Assert.That(events.HasFlag(HeroEvent.Climb), Is.True);
            Assert.That(events.HasFlag(HeroEvent.Mantle), Is.True);
            var restored = Create();
            restored.Restore(PlaygroundSession.Encode(session.Snapshot()));
            Assert.That(restored.SparkCount, Is.EqualTo(4));
            Assert.That(restored.IsCollected(RelayRunData.Receiver), Is.True);
            restored.Reset();
            Assert.That(restored.SparkCount, Is.Zero);
        }
    }
}
