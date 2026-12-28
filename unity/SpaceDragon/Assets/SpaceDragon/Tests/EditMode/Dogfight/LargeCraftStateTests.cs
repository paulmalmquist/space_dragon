using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>SD-182: subsystem targeting on a large craft. The weak spot is armoured until a family member sabotages it.</summary>
    public sealed class LargeCraftStateTests
    {
        static LargeCraftState Craft(LargeCraftTuning tuning = null) => LargeCraftState.Lab(Vector3.zero, Quaternion.identity, tuning ?? new LargeCraftTuning { TurnDegrees = 0 });

        static void Scan(LargeCraftState craft, bool byLyla = true)
        {
            Assert.That(craft.Scan(byLyla), Is.True);
            for (int i = 0; i < 600 && !craft.Scanned; i++) craft.Tick(1 / 60f);
            Assert.That(craft.Scanned, Is.True);
        }

        /// <summary>A shot straight at a part from 40 m out along its surface direction.</summary>
        static CraftShot ShootAt(LargeCraftState craft, string id, float damage = 8)
        {
            var part = craft.Part(id); Vector3 at = craft.World(part);
            return craft.Shoot(at + craft.Rotation * part.Normal * 40, at, damage);
        }

        static void Destroy(LargeCraftState craft, string id, float damage = 8)
        {
            for (int i = 0; i < 200 && !craft.Part(id).Destroyed; i++) ShootAt(craft, id, damage);
            Assert.That(craft.Part(id).Destroyed, Is.True, id + " should fall to direct hits");
        }

        [Test]
        public void TheWeakSpotIsHiddenUntilAScanMarksIt()
        {
            var craft = Craft();
            Assert.That(craft.WeakSpot.Targetable, Is.False);
            Assert.That(craft.CanSabotage("heart"), Is.False, "a member can't be sent to a part nobody has found");
            for (int i = 0; i < 20; i++) craft.Cycle(1);
            Assert.That(craft.SelectedId, Is.Not.EqualTo("heart"));
            Scan(craft);
            Assert.That(craft.WeakSpot.Targetable && craft.CanSabotage("heart"), Is.True);
            Assert.That(craft.ScannedByLyla && !craft.Helped, Is.True);
        }

        [Test]
        public void LylaScansQuicklyAndTheSensorsStandInForHerAsHelp()
        {
            var lyla = Craft(); lyla.Scan(true);
            float t = 0; while (!lyla.Scanned) { lyla.Tick(1 / 60f); t += 1 / 60f; }
            Assert.That(t, Is.LessThan(.7f));
            var sensors = Craft(); sensors.Scan(false);
            t = 0; while (!sensors.Scanned) { sensors.Tick(1 / 60f); t += 1 / 60f; }
            Assert.That(t, Is.EqualTo(6).Within(.05f));
            Assert.That(sensors.Helped, Is.True, "the dragon's own sweep is help, not Lyla's mastery");
            var both = Craft(); both.Scan(false); both.Tick(1); both.Scan(true);
            for (int i = 0; i < 40; i++) both.Tick(1 / 60f);
            Assert.That(both.Scanned && both.ScannedByLyla, Is.True, "Lyla arriving mid-sweep finishes it");
        }

        [Test]
        public void TheDragonsWeaponsGlanceOffTheWeakSpotUntilItIsSabotaged()
        {
            var craft = Craft(); Scan(craft);
            for (int i = 0; i < 50; i++) Assert.That(ShootAt(craft, "heart", 50).Result, Is.EqualTo(CraftShotResult.Deflected));
            Assert.That(craft.WeakSpot.Health, Is.EqualTo(craft.WeakSpot.MaxHealth));
            Assert.That(craft.Sabotage("heart"), Is.True);
            Assert.That(craft.WeakSpot.Exposed, Is.True);
            Assert.That(ShootAt(craft, "heart").Result, Is.EqualTo(CraftShotResult.Damaged));
            Assert.That(craft.WeakSpot.Health, Is.EqualTo(52));
        }

        [Test]
        public void ShieldsSoftenHitsOnTurretsAndEngineUntilBothEmittersFall()
        {
            var craft = Craft();
            Assert.That(ShootAt(craft, "turret-port").Result, Is.EqualTo(CraftShotResult.Shielded));
            Assert.That(craft.Part("turret-port").Health, Is.EqualTo(18));
            Destroy(craft, "shield-port");
            Assert.That(craft.ShieldUp, Is.True, "one emitter still holds the shield");
            Destroy(craft, "shield-starboard");
            Assert.That(craft.ShieldUp, Is.False);
            Assert.That(ShootAt(craft, "turret-port").Result, Is.EqualTo(CraftShotResult.Damaged));
            Assert.That(craft.Part("turret-port").Health, Is.EqualTo(10));
        }

        [Test]
        public void LosingTheEngineSlowsTheCraftSmoothly()
        {
            var craft = Craft();
            craft.Tick(1 / 60f);
            Destroy(craft, "engine", 100);
            float before = craft.Speed, worstStep = 0;
            for (int i = 0; i < 600; i++) { float last = craft.Speed; craft.Tick(1 / 60f); worstStep = Mathf.Max(worstStep, Mathf.Abs(craft.Speed - last)); }
            Assert.That(before, Is.EqualTo(40).Within(.01f));
            Assert.That(craft.Speed, Is.EqualTo(18).Within(.2f));
            Assert.That(worstStep, Is.LessThan(.6f), "no sudden lurch for a member trying to land");
        }

        [Test]
        public void AnOpenWindowClosesButTheDamageStaysAndLongFightsGetHelp()
        {
            var craft = Craft(); Scan(craft);
            craft.Sabotage("heart");
            ShootAt(craft, "heart", 10);
            for (int i = 0; i < 13 * 60; i++) craft.Tick(1 / 60f);
            Assert.That(craft.WeakSpot.Exposed, Is.False);
            Assert.That(craft.ClosedWindows, Is.EqualTo(1));
            Assert.That(craft.WeakSpot.Health, Is.EqualTo(50), "nothing done in a window is lost");
            Assert.That(ShootAt(craft, "heart").Result, Is.EqualTo(CraftShotResult.Deflected));
            Assert.That(craft.CanSabotage("heart"), Is.True, "it can be opened again");
            craft.Sabotage("heart");
            for (int i = 0; i < 13 * 60; i++) craft.Tick(1 / 60f);
            Assert.That(craft.Helped, Is.True);
            craft.Sabotage("heart");
            Assert.That(ShootAt(craft, "heart", 10).Result, Is.EqualTo(CraftShotResult.Damaged));
            Assert.That(craft.WeakSpot.Health, Is.EqualTo(30), "after two closed windows each hit counts double");
            for (int i = 0; i < 20 && !craft.Defeated; i++) ShootAt(craft, "heart", 10);
            Assert.That(craft.Defeated, Is.True);
            Assert.That(craft.Sabotages, Is.EqualTo(3));
            Assert.That(ShootAt(craft, "engine").Result, Is.EqualTo(CraftShotResult.Miss), "a defeated craft takes no more fire");
        }

        [Test]
        public void TheAimPicksTheNearestPartAndDoesNotFlicker()
        {
            var craft = Craft(); Scan(craft);
            Vector3 Eye() => craft.Position + new Vector3(0, 30, 120);
            Vector3 Port() => craft.World(craft.Part("shield-port"));
            Vector3 Starboard() => craft.World(craft.Part("shield-starboard"));
            craft.Aim(Eye(), Port() - Eye()); craft.Tick(1 / 60f);
            Assert.That(craft.SelectedId, Is.EqualTo("shield-port"));
            // Halfway between, nudged a little toward starboard: inside the margin, the pick stays.
            int selections = craft.Selections;
            for (int i = 0; i < 60; i++) { Vector3 middle = Vector3.Lerp(Port(), Starboard(), .53f + (i % 2) * .02f); craft.Aim(Eye(), middle - Eye()); craft.Tick(1 / 60f); }
            Assert.That(craft.Selections, Is.EqualTo(selections));
            craft.Aim(Eye(), Starboard() - Eye()); craft.Tick(1 / 60f);
            Assert.That(craft.SelectedId, Is.EqualTo("shield-starboard"));
            Vector3 eye = Eye();
            craft.Aim(eye, Vector3.up); craft.Tick(1 / 60f);
            Assert.That(craft.SelectedId, Is.EqualTo("shield-starboard"), "looking away keeps the last pick for the reticle");
        }

        [Test]
        public void CyclingWalksBowToSternWrapsAndHoldsAgainstTheAim()
        {
            var craft = Craft(); Scan(craft);
            var seen = new List<string>();
            for (int i = 0; i < 6; i++) { craft.Cycle(1); seen.Add(craft.SelectedId); }
            Assert.That(seen, Is.EqualTo(new[] { "shield-port", "shield-starboard", "heart", "turret-port", "turret-starboard", "engine" }));
            craft.Cycle(1); Assert.That(craft.SelectedId, Is.EqualTo("shield-port"));
            craft.Cycle(-1); Assert.That(craft.SelectedId, Is.EqualTo("engine"));
            Vector3 Eye() => craft.Position + new Vector3(0, 30, 120);
            craft.Aim(Eye(), craft.World(craft.Part("shield-port")) - Eye()); craft.Tick(1 / 60f);
            Assert.That(craft.SelectedId, Is.EqualTo("engine"), "a manual pick holds for a moment");
            for (int i = 0; i < 160; i++) { craft.Aim(Eye(), craft.World(craft.Part("shield-port")) - Eye()); craft.Tick(1 / 60f); }
            Assert.That(craft.SelectedId, Is.EqualTo("shield-port"));
            Destroy(craft, "turret-port", 100);
            seen.Clear();
            for (int i = 0; i < 5; i++) { craft.Cycle(1); seen.Add(craft.SelectedId); }
            Assert.That(seen, Does.Not.Contain("turret-port"), "a destroyed part drops out of the cycle");
        }

        [Test]
        public void HoldingTheAimLocksThePartAndLeadsTheShot()
        {
            var craft = LargeCraftState.Lab(Vector3.zero, Quaternion.identity); Scan(craft);
            // From astern, where the engine is in plain sight.
            Vector3 Eye() => craft.Position + craft.Rotation * new Vector3(0, 8, -120);
            float t = 0;
            while (!craft.Locked && t < 2) { craft.Aim(Eye(), craft.World(craft.Part("engine")) - Eye()); craft.Tick(1 / 60f); t += 1 / 60f; }
            Vector3 eye = Eye();
            Assert.That(craft.SelectedId, Is.EqualTo("engine"));
            Assert.That(t, Is.EqualTo(.35f).Within(.03f));
            Assert.That(craft.TryAimPoint(eye, 330, out Vector3 point), Is.True);
            Vector3 world = craft.World(craft.Part("engine"));
            Assert.That(Vector3.Dot(point - world, craft.Velocity), Is.GreaterThan(0), "the shot is led ahead of a moving craft");
            for (int i = 0; i < 30; i++) { craft.Aim(Eye(), Vector3.up); craft.Tick(1 / 60f); }
            Assert.That(craft.Locked, Is.False, "the lock falls off once the aim leaves");
        }

        [Test]
        public void ABoardedMemberIsSentHomeOnceThePartNoLongerNeedsThem()
        {
            var craft = Craft(); Scan(craft);
            string id = LargeCraftState.BoardingId("heart");
            var target = craft.BoardingTarget(id);
            Assert.That(target.Alive && target.HasLatch, Is.True);
            Vector3 latch = target.Position + target.Rotation * target.LatchOffset;
            Assert.That(latch.y, Is.LessThan(craft.World(craft.WeakSpot).y - craft.WeakSpot.Radius), "they cling outside the belly, not inside it");
            craft.Sabotage("heart");
            Assert.That(craft.BoardingTarget(id).Alive, Is.False);
            Assert.That(craft.BoardingTarget(LargeCraftState.BoardingId("engine")).Alive, Is.False, "only armoured parts need a member");
            Assert.That(craft.BoardingTarget("fighter-1").Alive, Is.False);
        }

        [Test]
        public void TurretsFireAtTheDragonButHoldWhileAMemberIsOutside()
        {
            var craft = Craft();
            Vector3 dragon = new Vector3(0, 20, -150);
            int shots = 0, held = 0;
            for (int i = 0; i < 600; i++) shots += craft.Turrets(1 / 60f, dragon, false).Count;
            for (int i = 0; i < 600; i++) held += craft.Turrets(1 / 60f, dragon, true).Count;
            Assert.That(shots, Is.InRange(8, 10));
            Assert.That(held, Is.Zero);
            Destroy(craft, "turret-port", 100);
            Destroy(craft, "turret-starboard", 100);
            for (int i = 0; i < 600; i++) Assert.That(craft.Turrets(1 / 60f, dragon, false).Count, Is.Zero);
        }

        [Test]
        public void ShotsThatMissEveryPartStrikeTheHullOrNothing()
        {
            var craft = Craft();
            Assert.That(craft.Shoot(new Vector3(0, 40, -10), new Vector3(0, 0, -10), 8).Result, Is.EqualTo(CraftShotResult.Hull));
            Assert.That(craft.Shoot(new Vector3(40, 40, 0), new Vector3(40, -40, 0), 8).Result, Is.EqualTo(CraftShotResult.Miss));
            Assert.Throws<ArgumentException>(() => new LargeCraftTuning { ExposedSeconds = 0 }.Validate());
            Assert.Throws<ArgumentException>(() => new LargeCraftState(new[] { new CraftSubsystem("a", SubsystemKind.Engine, Vector3.zero, Vector3.up, 1, 1) }, Vector3.zero, Quaternion.identity));
        }
    }
}
