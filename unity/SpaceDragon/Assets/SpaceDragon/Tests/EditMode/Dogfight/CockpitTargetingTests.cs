using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class CockpitTargetingTests
    {
        readonly int[] live = { 0, 1, 2, 3 };
        CockpitTargeting targets;
        DogfightTuning tuning;

        [SetUp] public void Enter()
        {
            tuning = ScriptableObject.CreateInstance<DogfightTuning>();
            targets = new CockpitTargeting();
            targets.Switch(true);
        }

        [TearDown] public void Leave() => Object.DestroyImmediate(tuning);

        void TagThree()
        {
            for (int i = 0; i < 3; i++) targets.Step(live, 0, i == 0 ? 0 : 1, true, .01f);
        }

        [Test] public void StartsAtBestContactAndWrapsBothWaysWithoutMovingAnExistingPick()
        {
            targets.Step(live, 3, 0, false, 0);
            Assert.That(targets.Pick, Is.EqualTo(3));
            targets.Step(live, 1, 1, true, .01f);
            Assert.That(targets.Pick, Is.Zero);
            targets.Step(live, 2, -1, false, .01f);
            Assert.That(targets.Pick, Is.EqualTo(3));
            Assert.That(targets.TagNumber(0), Is.EqualTo(1));
        }

        [Test] public void FourthTagCannotDisplaceThreeAndRetaggingTogglesWithoutDuplicates()
        {
            TagThree();
            targets.Step(live, 0, 1, true, .01f);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, targets.Tags);
            targets.Step(live, 0, -1, true, .01f);
            CollectionAssert.AreEqual(new[] { 0, 1 }, targets.Tags);
            targets.Step(live, 0, 0, true, .01f);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, targets.Tags);
        }

        [Test] public void DeadContactsDropOutAndAReusedWaveIdCannotInheritATag()
        {
            TagThree();
            targets.Step(new[] { 1, 3 }, 3, 0, false, .1f);
            Assert.That(targets.Pick, Is.EqualTo(3));
            CollectionAssert.AreEqual(new[] { 1 }, targets.Tags);
            targets.ClearWave();
            targets.Step(live, 1, 0, false, 0);
            Assert.That(targets.TagNumber(1), Is.Zero);
            targets.Step(new int[0], 0, 1, true, .01f);
            Assert.That(targets.Pick, Is.EqualTo(-1));
        }

        [Test] public void AFirstRealLaunchStartsARippleAndEachFollowUpNeedsItsOwnLockAndCharge()
        {
            TagThree();
            var weapons = new TacticalState(tuning);
            weapons.TickLock(new LockCandidate("a"));
            weapons.Tick(weapons.AcquireSeconds);
            Assert.That(weapons.TryLaunch(true), Is.True);
            targets.Launched(0, weapons);
            Assert.That(targets.Remaining, Is.EqualTo(1), "only one charge remains");
            Assert.That(targets.Next, Is.EqualTo(1));
            Assert.That(targets.CanFollowUp(weapons, 1, new LockCandidate("b")), Is.False);
            weapons.TickLock(new LockCandidate("b"));
            weapons.Tick(weapons.AcquireSeconds * .5f);
            Assert.That(targets.CanFollowUp(weapons, 1, new LockCandidate("b")), Is.False);
            weapons.Tick(weapons.AcquireSeconds * .5f);
            Assert.That(targets.CanFollowUp(weapons, 1, new LockCandidate("b")), Is.True);
            Assert.That(weapons.TryLaunch(true), Is.True);
            targets.Launched(1, weapons);
            Assert.That(targets.Remaining, Is.Zero);
            Assert.That(weapons.MissileCharges, Is.Zero);
            weapons.Tick(weapons.RechargeSeconds);
            Assert.That(targets.CanFollowUp(weapons, 1, new LockCandidate("b")), Is.False);
        }

        [Test] public void AQueuedShotNeedsTheCurrentAimEvenWhileTheHudStillShowsLock()
        {
            TagThree();
            var weapons = new TacticalState(tuning);
            weapons.TickLock(new LockCandidate("a"));
            weapons.Tick(weapons.AcquireSeconds);
            Assert.That(weapons.TryLaunch(true), Is.True);
            targets.Launched(0, weapons);
            var priorAim = new LockCandidate("b");
            weapons.TickLock(priorAim);
            weapons.Tick(weapons.AcquireSeconds);
            Assert.That(targets.CanFollowUp(weapons, 1, priorAim), Is.True);

            // A quick turn or obstruction invalidates this frame's shot even
            // when the charge from the preceding frame is still displayed.
            weapons.TickLock(default);
            weapons.Tick(.001f);
            Assert.That(weapons.HasConfirmedLock, Is.True);
            Assert.That(targets.CanFollowUp(weapons, 1, default), Is.False);
            Assert.That(targets.CanFollowUp(weapons, 1, new LockCandidate("c")), Is.False);
            Assert.That(weapons.MissileCharges, Is.EqualTo(1));
        }

        [Test] public void AQueuedShotCannotUseTheLockFromASkippedContact()
        {
            TagThree();
            var weapons = new TacticalState(tuning);
            targets.Launched(0, weapons);
            var formerPick = new LockCandidate("b");
            weapons.TickLock(formerPick);
            weapons.Tick(weapons.AcquireSeconds);

            targets.Skip();
            Assert.That(targets.Next, Is.EqualTo(2));
            Assert.That(targets.CanFollowUp(weapons, 1, formerPick), Is.False);
            var current = new LockCandidate("c");
            weapons.TickLock(current);
            weapons.Tick(weapons.AcquireSeconds);
            Assert.That(targets.CanFollowUp(weapons, 2, current), Is.True);
        }

        [Test] public void SwappingViewsKeepsCardsButNeverQueuesAFutureShot()
        {
            TagThree();
            targets.Launched(0, new TacticalState(tuning));
            targets.Switch(false);
            Assert.That(targets.Remaining, Is.Zero);
            targets.Step(live, 3, 1, true, .01f);
            targets.Switch(true);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, targets.Tags);
            Assert.That(targets.Next, Is.EqualTo(-1));
        }

        [Test] public void RepairOrLossOfTargetCannotSpendACharge()
        {
            TagThree();
            var weapons = new TacticalState(tuning);
            targets.Launched(0, weapons);
            targets.Step(new[] { 0, 2 }, 0, 0, false, .1f);
            Assert.That(targets.Next, Is.EqualTo(2));
            weapons.TickLock(new LockCandidate("c"));
            weapons.Tick(weapons.AcquireSeconds);
            weapons.ApplyDamage(DragonSystem.Hull, 20);
            Assert.That(weapons.TryStartRepair(DragonSystem.Hull), Is.True);
            Assert.That(targets.CanFollowUp(weapons, 2, new LockCandidate("c")), Is.False);
            targets.Step(live, 0, 0, false, 20);
            Assert.That(targets.Remaining, Is.Zero);
            Assert.That(weapons.MissileCharges, Is.EqualTo(2));
        }

        [Test] public void BreathPrefersTaggedShipsOnlyAfterChargingAndNormalDwell()
        {
            TagThree();
            var breath = new BreathState(3);
            void Tick()
            {
                var frame = new List<BreathCandidate> { new BreathCandidate(3, 100, 0),
                    new BreathCandidate(0, 200, .11f), new BreathCandidate(1, 150, .07f), new BreathCandidate(2, 100, .05f) };
                targets.PrioritizeBreath(frame, breath);
                breath.Tick(.1f, frame);
            }
            for (int i = 0; i < 10; i++) Tick();
            Assert.That(breath.RequestFire(), Is.False);
            breath.Assist();
            for (int i = 0; i < 6; i++) Tick();
            Assert.That(breath.LockedIds, Is.Empty);
            for (int i = 0; i < 25; i++) Tick();
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, breath.LockedIds);
            Assert.That(breath.RequestFire(), Is.True);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, breath.Burst.TargetIds);
        }

        [Test] public void TagsCannotBypassBreathRangeScreenRadiusBlockersOrDeath()
        {
            TagThree();
            var breath = new BreathState(1);
            breath.Assist();
            var contacts = new List<BreathCandidate> { new BreathCandidate(0, 100, .13f),
                new BreathCandidate(1, 651, .01f), new BreathCandidate(2, 100, 0, false), new BreathCandidate(3, 120, .11f) };
            for (int i = 0; i < 8; i++)
            {
                if (i == 3) contacts[2] = new BreathCandidate(2, 100, 0, dead:true);
                targets.PrioritizeBreath(contacts, breath);
                breath.Tick(.1f, contacts);
            }
            CollectionAssert.AreEqual(new[] { 3 }, breath.LockedIds);
        }

        [Test] public void LeadUsesTheBoltArrivalTimeAndStopsAtTheWingRange()
        {
            var ship = new Vector3(0, 0, 320);
            var velocity = new Vector3(50, 0, 0);
            Assert.That(CockpitTargeting.Lead(Vector3.zero, ship, velocity), Is.EqualTo(new Vector3(10, 0, 320)));
            Assert.That(CockpitTargeting.Lead(Vector3.zero, ship*3, velocity), Is.Null);
        }
    }
}
