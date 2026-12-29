using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class DogfightRuleStateTests
    {
        DogfightTuning tuning;

        [SetUp] public void SetUp() => tuning = ScriptableObject.CreateInstance<DogfightTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(tuning);

#if UNITY_EDITOR
        [Test] public void ImportedEncounterAssetCanEnableAllRulesTogether()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<DogfightTuning>(
                "Assets/SpaceDragon/Dogfight/Generated/DogfightTuning.asset");
            Assert.That(asset, Is.Not.Null);
            var r = DogfightRuleState.FromArguments(asset, "-mariaShield", "-flyerSwarm", "-flyerDefense",
                "-cabinRepairs", "-cabinPower", "-hyperspaceRings", "-dogfightViews");
            Assert.That(r.Shield.Capacity(ShieldArc.Front), Is.EqualTo(asset.MariaShield.ArcCapacity));
            Assert.That(r.Flyer.SuitCharge, Is.EqualTo(asset.Flyer.SuitCharge));
            Assert.That(r.Defense.DodgeCharges, Is.EqualTo(asset.Flyer.DodgeCharges));
            Assert.That(r.Power.Total, Is.EqualTo(asset.Cabin.PowerPips));
            Assert.That(r.Hyperspace.RingCount, Is.EqualTo(asset.Cabin.RingCount));
            Assert.That(r.Repairs.Enter(DragonSystem.Hull), Is.True);
            Assert.That(r.Views.ToggleInside(), Is.True);
        }
#endif

        [Test] public void NewRulesAreOffByDefaultAndIgnoreExistingSwitches()
        {
            Assert.That(DogfightRuleState.FromArguments(tuning), Is.Null);
            Assert.That(DogfightRuleState.FromArguments(tuning, "-largeCraft", "-cockpit",
                "-flyerSwarmExtra", "-mariaShield=false", "-lukePlate"), Is.Null);
        }

        [Test] public void InvalidTuningForAnInactiveFeatureDoesNotDisableAnother()
        {
            tuning.Flyer.DodgeSeconds = 0;
            Assert.That(DogfightRuleState.FromArguments(tuning, "-flyerSwarm").Flyer, Is.Not.Null);
            tuning.Flyer.DodgeSeconds = .25f;
            tuning.Flyer.BaseSeconds = float.NaN;
            Assert.That(DogfightRuleState.FromArguments(tuning, "-flyerDefense").Defense, Is.Not.Null);
        }

        [TestCase("-mariaShield", 0)]
        [TestCase("-flyerSwarm", 1)]
        [TestCase("-flyerDefense", 2)]
        [TestCase("-cabinRepairs", 3)]
        [TestCase("-cabinPower", 4)]
        [TestCase("-hyperspaceRings", 5)]
        [TestCase("-dogfightViews", 6)]
        public void SwitchesAreIndependent(string flag, int enabled)
        {
            var r = DogfightRuleState.FromArguments(tuning, flag, flag);
            var features = new object[] { r.Shield, r.Flyer, r.Defense, r.Repairs, r.Power, r.Hyperspace, r.Views };
            for (int i = 0; i < features.Length; i++)
                Assert.That(features[i] != null, Is.EqualTo(i == enabled));
        }

        [Test] public void RoutedPowerUsesAssetValuesAndRestartOnlyResetsTheEncounter()
        {
            tuning.Cabin.ShieldRegen = 2;
            tuning.MariaShield.ArcCapacity = 120;
            var r = DogfightRuleState.FromArguments(tuning, "-mariaShield", "-cabinPower");
            r.Power.Tap(PowerBar.Shields);
            r.Power.Tap(PowerBar.Shields);
            r.Shield.Hit(ShieldArc.Left, 30);
            r.Step(0);
            r.Step(float.NaN);
            r.Step(4);
            Assert.That(r.Shield.Points(ShieldArc.Left), Is.EqualTo(106));
            var again = DogfightRuleState.FromArguments(tuning, "-mariaShield");
            Assert.That(again.Shield.Points(ShieldArc.Left), Is.EqualTo(120));
            Assert.That(r.Shield.Points(ShieldArc.Left), Is.EqualTo(106));
        }

        [Test] public void GuardedDepartureAndForcedReturnShareOneDefenseClock()
        {
            var r = DogfightRuleState.FromArguments(tuning, "-cockpit", "-dogfightViews",
                "-flyerSwarm", "-flyerDefense", "-cabinRepairs");
            Assert.That(r.Views.Selected, Is.EqualTo(DogfightView.Cockpit));
            r.SetDifficulty(DogfightDifficulty.Hard);
            Assert.That(r.Repairs.Enter(DragonSystem.Hull), Is.True);
            Assert.That(r.Repairs.Plates.Holes, Is.EqualTo(6));
            Assert.That(r.TryDeploy("luke", 4), Is.True);
            Assert.That(r.Repairs.Active, Is.Null);
            Assert.That(r.Flyer.SecondsLeft, Is.EqualTo(7).Within(.001));
            Assert.That(r.Defense.TryDodge(Vector2.right, 1, .6f), Is.True);
            r.Step(1, 4, 1);
            Assert.That(r.Defense.DodgeCharges, Is.EqualTo(1));
            for (int i = 2; i < 6; i++) r.Flyer.TryHit(FlyerHit.Missile, i);
            r.Step(2, 4, 1);
            Assert.That(r.Views.Selected, Is.EqualTo(DogfightView.Flyer));
            r.Step(.5f, 4, 0);
            Assert.That(r.Views.Selected, Is.EqualTo(DogfightView.Chase));
            Assert.That(r.Views.TogglePilot(), Is.False, "The home handoff starts a fresh guard");
            Assert.That(r.Flyer.CanDeploy("luke"), Is.False);
            r.Step(.25f);
            Assert.That(r.TryDeploy("Luke", 4), Is.False);
            Assert.That(r.Views.Selected, Is.EqualTo(DogfightView.Chase));
            Assert.That(r.TryDeploy("luna", 4), Is.True);
        }

        [Test] public void RejectedLaunchLeavesStationUntouchedAndDeploymentSuspendsAssistance()
        {
            var r = DogfightRuleState.FromArguments(tuning, "-flyerSwarm", "-dogfightViews", "-cabinRepairs");
            r.SetDifficulty(DogfightDifficulty.Gentle);
            Assert.That(r.Views.ToggleInside());
            Assert.That(r.Repairs.Enter(DragonSystem.Hull));
            var plates = r.Repairs.Plates;
            Assert.That(r.Repairs.FitPlate(0, plates.Shape(0)));
            Assert.That(r.CanDeploy("luna"), Is.False);
            Assert.That(r.TryDeploy("luna", 4), Is.False);
            Assert.That(r.Flyer.Phase, Is.EqualTo(FlyerPhase.Aboard));
            Assert.That(r.Repairs.Active, Is.EqualTo(DragonSystem.Hull));
            r.Step(.25f);
            Assert.That(r.TryDeploy("luna", 4));
            r.Step(10, 4, 1);
            Assert.That(plates.Fitted(0), Is.True);
            Assert.That(plates.Fitted(1), Is.False);
        }

        [Test] public void ExtendedDomeInterceptsOnlyInRangeAndOnlyMariaRechargesHerSuitOnReturn()
        {
            var r = DogfightRuleState.FromArguments(tuning, "-flyerSwarm", "-mariaShield");
            r.Shield.SetMaria(MariaStationRole.Sidekick, true);
            Assert.That(r.Shield.TryAugment(true));
            Assert.That(r.TryDeploy("luke", 2));
            Assert.That(r.Flyer.TryHit(FlyerHit.Missile, 11, 40), Is.False);
            Assert.That(r.Flyer.TryHit(FlyerHit.Missile, 11, 41), Is.False);
            Assert.That(r.Flyer.TryHit(FlyerHit.Bolt, 12, 40.1f));
            Assert.That(r.Flyer.SuitCharge, Is.EqualTo(88));
            Assert.That(r.Flyer.Recall() && r.Flyer.ArriveHome());
            Assert.That(r.Shield.SuitCharged, Is.False);
            Assert.That(r.TryDeploy("Maria", 4));
            for (int i = 13; i < 17; ++i) r.Flyer.TryHit(FlyerHit.Missile, i, 100);
            r.Step(2.4f);
            Assert.That(r.Shield.SuitCharged, Is.False);
            r.Step(.1f);
            Assert.That(r.Shield.SuitCharged, Is.True);
            r.Shield.SetMaria(MariaStationRole.Sidekick, true);
            Assert.That(r.Shield.TryAugment(true), Is.False, "Returning cannot clear cooldown");
            r.Step(27.5f);
            Assert.That(r.Shield.TryAugment(true));
        }

        [Test] public void VoluntaryReturnReleasesTheViewAndAnEarlyRecallRearmsDuringTheApproach()
        {
            var r = DogfightRuleState.FromArguments(tuning, "-flyerSwarm", "-flyerDefense", "-dogfightViews");
            Assert.That(r.TryDeploy("luke", 4));
            r.Step(1, 4, 1);
            r.Defense.TryFlare(new[] { 1 });
            r.Defense.TryDecoy();
            Assert.That(r.Flyer.Recall());
            Assert.That(r.Defense.FlareCharges, Is.EqualTo(2));
            Assert.That(r.Defense.DecoyCharges, Is.EqualTo(1));
            Assert.That(r.Flyer.ArriveHome());
            r.Step(.01f);
            Assert.That(r.Views.Selected, Is.EqualTo(DogfightView.Chase));
            r.Step(.25f);
            Assert.That(r.Views.ToggleInside(), Is.True);
        }
    }
}
