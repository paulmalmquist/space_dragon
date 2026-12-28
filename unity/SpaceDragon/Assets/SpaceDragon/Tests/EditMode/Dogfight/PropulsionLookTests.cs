using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>SD-155: boost, cruise and brake read differently in the wing engines.</summary>
    public sealed class PropulsionLookTests
    {
        static PropulsionLook Run(float seconds, float speed, bool boost, bool brake, PropulsionLook look = null)
        {
            look = look ?? new PropulsionLook();
            for (int i = 0; i < seconds * 60; i++) look.Tick(1f / 60, speed, boost, brake);
            return look;
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void BrakeJetLeavesTheCasingAndFlaresAwayFromTheNose(bool port, bool upper)
        {
            var (origin, rotation) = PropulsionLook.BrakeJetPose(port, upper);
            var axis = rotation * Vector3.back; // PlumeMesh extends along local -Z.
            Assert.That(axis.z, Is.GreaterThan(.8f));
            Assert.That(port ? -axis.x : axis.x, Is.GreaterThan(.3f));
            Assert.That(upper ? axis.y : -axis.y, Is.GreaterThan(.15f));

            // The casing tapers from 0.23 m at z=0.22 to 0.12 m at z=0.50.
            float shell = Mathf.Lerp(.23f, .12f, (origin.z - .22f) / .28f);
            float radius = new Vector2(origin.x, origin.y).magnitude;
            Assert.That(radius, Is.InRange(shell - .02f, shell), "No floating emitter");
            // A tilted plume cuts a wider ellipse in a constant-Z slice.
            float clearance = .18f * .32f / axis.z;
            var shoulder = origin + axis * ((.50f - origin.z) / axis.z);
            var lip = origin + axis * ((.65f - origin.z) / axis.z);
            Assert.That(new Vector2(shoulder.x, shoulder.y).magnitude, Is.GreaterThan(.12f + clearance));
            Assert.That(new Vector2(lip.x, lip.y).magnitude, Is.GreaterThan(.085f + clearance));
        }

        [Test] public void BoostCruiseAndBrakeAreClearlyDifferent()
        {
            var cruise = Run(2, .5f, false, false); var boost = Run(2, 1, true, false); var brake = Run(2, .3f, false, true);
            Assert.That(boost.Thrust, Is.GreaterThan(cruise.Thrust * 1.8f));
            Assert.That(brake.Thrust, Is.LessThan(cruise.Thrust * .5f));
            Assert.That(boost.Afterburn, Is.GreaterThan(.95f)); Assert.That(cruise.Afterburn, Is.LessThan(.01f));
            Assert.That(brake.Retro, Is.GreaterThan(.95f)); Assert.That(brake.Flaps, Is.GreaterThan(.95f));
            Assert.That(cruise.Retro + cruise.Flaps + boost.Retro + boost.Flaps, Is.LessThan(.01f));
            Assert.That(boost.Heat, Is.GreaterThan(cruise.Heat)); Assert.That(boost.Mode, Is.EqualTo(PropulsionMode.Boost));
            Assert.That(brake.Mode, Is.EqualTo(PropulsionMode.Brake)); Assert.That(cruise.Mode, Is.EqualTo(PropulsionMode.Cruise));
        }

        [Test] public void FasterCruiseBurnsHarderOnTheSameSpeedValueAsTheSound()
        {
            Assert.That(Run(2, 1, false, false).Thrust, Is.GreaterThan(Run(2, 0, false, false).Thrust + .3f));
        }

        [Test] public void BoostLightsWithOneIgnitionKickThatFades()
        {
            var look = Run(1, .5f, false, false);
            look.Tick(1f / 60, 1, true, false);
            Assert.That(look.Ignition, Is.GreaterThan(.9f));
            Run(.5f, 1, true, false, look);
            Assert.That(look.Ignition, Is.Zero, "fades while boost holds, and doesn't relight");
            Run(.5f, .5f, false, false, look); look.Tick(1f / 60, 1, true, false);
            Assert.That(look.Ignition, Is.GreaterThan(.9f), "relights on the next boost");
        }

        [Test]
        public void BrakeClearsBoostBeforeTheForwardJetsAreBright()
        {
            var look = Run(2, 1, true, false);
            Run(.1f, .95f, true, true, look);

            TestContext.WriteLine($"Boost to brake at 100 ms: main thrust {look.Thrust:F3}, rear burn {look.Afterburn:F3}, forward jets {look.Retro:F3}");
            Assert.That(look.Mode, Is.EqualTo(PropulsionMode.Brake));
            Assert.That(look.Retro, Is.GreaterThan(.65f));
            Assert.That(look.Afterburn, Is.LessThan(.15f));
            Assert.That(look.Thrust, Is.LessThan(.35f));
            Assert.That(look.MainOpacity, Is.LessThan(.25f));
        }

        [Test]
        public void BoostClearsTheForwardJetsBeforeTheRearBurnBuilds()
        {
            var look = Run(2, .25f, false, true);
            Run(.1f, .3f, true, false, look);

            TestContext.WriteLine($"Brake to boost at 100 ms: rear burn {look.Afterburn:F3}, forward jets {look.Retro:F3}");
            Assert.That(look.Mode, Is.EqualTo(PropulsionMode.Boost));
            Assert.That(look.Afterburn, Is.GreaterThan(.4f));
            Assert.That(look.Retro, Is.LessThan(.15f));
            Assert.That(look.Flaps, Is.InRange(.6f, .75f), "The plates still take time to fold.");
        }

        [Test] public void ChangesSpoolRatherThanSwitchAndIgnoreBadInput()
        {
            var look = Run(2, .5f, false, false);
            float before = look.Flaps; look.Tick(1f / 60, .5f, false, true);
            Assert.That(look.Flaps - before, Is.GreaterThan(0).And.LessThan(.2f), "air brakes open over several frames");
            float thrust = look.Thrust;
            look.Tick(float.NaN, float.NaN, false, false); look.Tick(-1, 2, true, false);
            Assert.That(look.Thrust, Is.EqualTo(thrust));
            look.Tick(1f / 60, float.NaN, false, false);
            Assert.That(float.IsNaN(look.Thrust), Is.False);
            look.Reset(); Assert.That(look.Retro + look.Flaps + look.Afterburn + look.Ignition, Is.Zero);
        }
    }
}
