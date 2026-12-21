using System;
using NUnit.Framework;

namespace SpaceDragon.TownDrive.Runtime.Tests
{
    public sealed class TownDriveRideTests
    {
        private static DrivePose Pose(double speed, double yaw = 0, double x = 0)
            => new DrivePose { speed = speed, yaw = yaw, x = x };

        private static void Sample(DriveRide ride, double speed, double yaw = 0, double dt = 1.0 / 60)
            => ride.Update(Pose(speed, yaw), dt, false, false, false);

        private static void Flat(DriveRide ride)
        {
            Assert.That(ride.PitchDegrees, Is.Zero);
            Assert.That(ride.RollDegrees, Is.Zero);
            Assert.That(ride.LiftMetres, Is.Zero);
        }

        [Test] public void BrakingLowersNoseThenComesToRest()
        {
            var ride = new DriveRide();
            for (int i = 0; i <= 60; i++) Sample(ride, 8 * (1 - i / 60.0));
            Assert.That(ride.PitchDegrees, Is.InRange(.55, .6));
            Assert.That(ride.RollDegrees, Is.Zero);
            Assert.That(ride.LiftMetres, Is.LessThan(-.001));
            for (int i = 0; i < 240; i++) Sample(ride, 0);
            Flat(ride);
        }

        [Test] public void AcceleratingAndBrakingInReverseRaiseTheNose()
        {
            var forward = new DriveRide();
            var reverse = new DriveRide();
            for (int i = 0; i <= 60; i++)
            {
                Sample(forward, i / 15.0);
                Sample(reverse, -4 + i / 15.0);
            }
            Assert.That(forward.PitchDegrees, Is.InRange(-.30, -.28));
            Assert.That(reverse.PitchDegrees, Is.EqualTo(forward.PitchDegrees).Within(1e-10));
        }

        [Test] public void CorneringLeansOutwardEvenWhenHeadingWraps()
        {
            var right = new DriveRide();
            var left = new DriveRide();
            var reverse = new DriveRide();
            for (int i = 0; i <= 60; i++)
            {
                double turn = .5 * i / 60;
                double yaw = Math.IEEERemainder(Math.PI - .2 + turn, 2 * Math.PI);
                Sample(right, 6, yaw);
                Sample(left, 6, -turn);
                Sample(reverse, -6, -turn);
                Assert.That(right.RollDegrees, Is.EqualTo(-left.RollDegrees).Within(1e-10));
                Assert.That(right.RollDegrees, Is.EqualTo(reverse.RollDegrees).Within(1e-10));
            }
            Assert.That(right.RollDegrees, Is.InRange(.5, .52));
            Assert.That(right.PitchDegrees, Is.Zero);
        }

        [Test] public void PivotingAtRestOrCruisingStraightProducesNoVibration()
        {
            var parked = new DriveRide();
            var cruise = new DriveRide();
            for (int i = 0; i <= 300; i++)
            {
                Sample(parked, 0, i * .02);
                cruise.Update(Pose(18, 1, i * .3), 1.0 / 60, false, false, false);
            }
            Flat(parked);
            Flat(cruise);
        }

        [Test] public void PausingHoldsThePoseAndAResetClearsIt()
        {
            var ride = new DriveRide();
            Sample(ride, 7);
            Sample(ride, 6.5, .04, .1);
            var before = (ride.PitchDegrees, ride.RollDegrees, ride.LiftMetres);
            Assert.That(ride.RollDegrees, Is.Positive);
            ride.Update(Pose(6.5, .04), 0, true, true, false);
            ride.Update(Pose(6.5, .04), 2, true, false, false);
            Assert.That((ride.PitchDegrees, ride.RollDegrees, ride.LiftMetres), Is.EqualTo(before));
            ride.Update(Pose(0), 0, false, true, false);
            Flat(ride);
            Sample(ride, 1);
            ride.Update(Pose(19, 1, 230), .05, false, false, false);
            Flat(ride);
        }

        [Test] public void ReducedMotionSuppressesEffectsAndKeepsFreshTelemetry()
        {
            var ride = new DriveRide();
            Sample(ride, 1);
            Sample(ride, 3, .1);
            Assert.That(ride.PitchDegrees, Is.Negative);
            ride.Update(Pose(3, .1), 0, true, false, true);
            Flat(ride);
            ride.Update(Pose(15, .4), .1, false, false, true);
            Flat(ride);
            Sample(ride, 15, .4);
            Flat(ride);
        }

        [Test] public void DampingIsConsistentAcrossFrameRates()
        {
            DriveRide Ramp(int hz)
            {
                var ride = new DriveRide();
                for (int i = 0; i <= hz / 4; i++)
                    Sample(ride, 10 - 4.0 * i / hz, .35 * i / hz, 1.0 / hz);
                return ride;
            }
            var fast = Ramp(144);
            foreach (int hz in new[] { 12, 20, 60 })
            {
                var slow = Ramp(hz);
                Assert.That(slow.PitchDegrees, Is.EqualTo(fast.PitchDegrees).Within(1e-9));
                Assert.That(slow.RollDegrees, Is.EqualTo(fast.RollDegrees).Within(.002));
                Assert.That(slow.LiftMetres, Is.EqualTo(fast.LiftMetres).Within(.00001));
            }
        }

        [Test] public void BadSamplesAndHitchesCannotDestabilizeTheNextFrame()
        {
            var ride = new DriveRide();
            Sample(ride, 12);
            Sample(ride, 2, -.1, 0);
            Sample(ride, 4, .2, double.NaN);
            Sample(ride, double.NaN);
            Sample(ride, 4);
            Flat(ride);
            for (int i = 0; i < 140; i++)
            {
                double dt = i % 3 == 0 ? .45 : .001;
                Sample(ride, i % 2 == 0 ? 1 : 24, i % 2 == 0 ? .23 : -.23, dt);
                Assert.That(Math.Abs(ride.PitchDegrees), Is.LessThanOrEqualTo(.8));
                Assert.That(Math.Abs(ride.RollDegrees), Is.LessThanOrEqualTo(1));
                Assert.That(Math.Abs(ride.LiftMetres), Is.LessThanOrEqualTo(.006));
            }
        }
    }
}
