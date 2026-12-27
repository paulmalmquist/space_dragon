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

        private static DriveChase Cruise(double speed, double rate, int hz = 60)
        {
            var ride = new DriveRide();
            var chase = new DriveChase();
            for (int i = 0; i < 6 * hz; i++)
            {
                Sample(ride, speed, Math.IEEERemainder(3 + rate * i / hz, Math.PI * 2), 1.0 / hz);
                chase.Update(speed, ride.RollDegrees, 0, 1.0 / hz, true, false, false);
            }
            return chase;
        }

        [Test] public void ChaseFramesTheInsideOfEachBendWithoutMovingStraightAheadAim()
        {
            var left = Cruise(10, -.4);
            var right = Cruise(10, .4);
            Assert.That(left.AimX, Is.EqualTo(-1.2).Within(1e-8));
            Assert.That(right.AimX, Is.EqualTo(1.2).Within(1e-8));
            Assert.That(left.Rise, Is.EqualTo(.85).Within(1e-8));
            Assert.That(right.Rise, Is.EqualTo(left.Rise));
            Assert.That(Cruise(10, 0).AimX, Is.Zero);
            Assert.That(Cruise(5, .2).AimX, Is.EqualTo(.153).Within(1e-8));
            Assert.That(Cruise(5, .2).Rise, Is.EqualTo(.425).Within(1e-8));
        }

        [Test] public void ChaseDoesNotStartInReverseOrAtWalkingPace()
        {
            foreach (double speed in new[] { -8.0, 0, 1.5, 2 })
            {
                var view = Cruise(speed, .4);
                Assert.That((view.Rise, view.AimX), Is.EqualTo((0.0, 0.0)));
            }
        }

        [Test] public void ChaseHoldsDuringPauseAndClearsOnResetOrModeChange()
        {
            var view = Cruise(10, .4);
            var held = (view.Rise, view.AimX);
            view.Update(0, 0, 0, 1, true, true, true);
            Assert.That((view.Rise, view.AimX), Is.EqualTo(held));
            view.Update(5, 1, 0, 0, true, false, true);
            Assert.That((view.Rise, view.AimX), Is.EqualTo((.425, 0.0)));
            view.Update(10, 1, 0, .1, true, false, false);
            view.Update(10, 1, 0, 0, false, true, false);
            Assert.That((view.Rise, view.AimX), Is.EqualTo((0.0, 0.0)));
        }

        [Test] public void ChaseYieldsToManualLookAndChangesDirectionGradually()
        {
            var view = Cruise(10, .4);
            view.Update(10, -1, 0, 1.0 / 30, true, false, false);
            Assert.That(view.AimX, Is.InRange(.5, .7));
            for (int i = 0; i < 120; i++) view.Update(10, -1, -1.48, 1.0 / 60, true, false, false);
            Assert.That(Math.Abs(view.AimX), Is.LessThan(1e-7));
            for (int i = 0; i < 120; i++) view.Update(10, -1, 0, 1.0 / 60, true, false, false);
            Assert.That(view.AimX, Is.EqualTo(-1.2).Within(1e-7));
            for (int i = 0; i < 240; i++) view.Update(-4, 1, 0, 1.0 / 60, true, false, false);
            Assert.That(Math.Abs(view.AimX) + view.Rise, Is.LessThan(1e-6));
        }

        [Test] public void ChaseReleasesEvenOnTheFirstFrameLookingOutOfABend()
        {
            var view = Cruise(10, .4);
            view.Update(10, .68, -.125, 1.0 / 60, true, false, false);
            Assert.That(view.AimX, Is.EqualTo(.6).Within(1e-8));
            view.Update(10, .68, -.25, 1.0 / 60, true, false, false);
            Assert.That(view.AimX, Is.Zero);
            view.Update(10, .68, 1.48, 1.0 / 60, true, false, false);
            Assert.That(view.AimX, Is.Zero);
        }

        [Test] public void NarrowSideViewKeepsTheAimCloserToTheVanOnlyDuringManualLook()
        {
            var view = new DriveChase();
            view.Update(0, 0, 1.48, .02, true, false, false, 4.0 / 3);
            Assert.That(2.3 - view.Shorten, Is.EqualTo(2.001).Within(1e-8));
            view.Update(0, 0, -1.48, .02, true, false, false, 16.0 / 9);
            Assert.That(view.Shorten, Is.Zero);
            view.Update(0, 0, 0, .02, true, false, false, 4.0 / 3);
            Assert.That(view.Shorten, Is.Zero);
            view.Update(0, 0, 1.48, .02, false, false, false, 4.0 / 3);
            Assert.That(view.Shorten, Is.Zero);
        }

        [Test] public void PortraitLookGivesBothSidesRoomWithoutChangingTheForwardView()
        {
            var view = Cruise(10, .4);
            foreach (double sign in new[] { -1.0, 1.0 })
            {
                view.Update(10, .68, sign * .25, .02, true, false, false, 9.0 / 16);
                Assert.That(2.3 - view.Shorten, Is.EqualTo(1.0925).Within(1e-8));
                Assert.That(view.Pullback, Is.InRange(.67, .68));
                view.Update(10, .68, sign * .84, .02, true, false, false, 9.0 / 16);
                Assert.That(view.Pullback, Is.InRange(2.66, 2.67));
                view.Update(10, .68, sign * 1.48, .02, true, false, false, 9.0 / 16);
                Assert.That(view.Shorten, Is.EqualTo(2.3).Within(1e-8));
                Assert.That(view.Pullback, Is.InRange(3.17, 3.18));
                view.Update(10, .68, 0, .02, true, false, false, 9.0 / 16);
                Assert.That((view.Shorten, view.Pullback), Is.EqualTo((0.0, 0.0)));
                Assert.That(view.AimX, Is.EqualTo(1.2).Within(1e-8));
            }
        }

        [Test] public void PortraitArmEasesAndClearsWhenTheWindowWidensOrChaseEnds()
        {
            var view = new DriveChase();
            double yaw = 0, lookSpeed = 0;
            for (int i = 0; i < 60; i++)
            {
                double previous = view.Pullback;
                yaw = DriveChase.Look(yaw, ref lookSpeed, 1.48, 1.0 / 60);
                view.Update(0, 0, yaw, 1.0 / 60, true, false, false, 9.0 / 16);
                Assert.That(view.Pullback - previous, Is.InRange(0.0, .31));
            }
            view.Update(0, 0, 1.48, .02, true, false, false, 1);
            Assert.That(view.Pullback, Is.Zero);
            Assert.That(2.3 - view.Shorten, Is.InRange(.88, .90));
            foreach (double aspect in new[] { 4.0 / 3, 1.4, 16.0 / 9 })
            {
                view.Update(0, 0, 1.48, .02, true, false, false, aspect);
                Assert.That(view.Pullback, Is.Zero);
                Assert.That(view.Shorten, Is.EqualTo(.299 * Math.Max(0, (1.5 - aspect) * 6)).Within(1e-8));
            }
            view.Update(0, 0, 1.48, .02, true, false, false, 9.0 / 16);
            view.Update(0, 0, 1.48, .02, true, true, false, 9.0 / 16);
            Assert.That(view.Pullback, Is.GreaterThan(3));
            view.Update(0, 0, 0, 0, true, true, true, 9.0 / 16);
            Assert.That((view.Shorten, view.Pullback), Is.EqualTo((0.0, 0.0)));
            view.Update(0, 0, 1.48, 0, true, true, true, 9.0 / 16);
            Assert.That(view.Pullback, Is.GreaterThan(3));
            view.Update(0, 0, 1.48, 0, true, true, false, 16.0 / 9);
            Assert.That((view.Shorten, view.Pullback), Is.EqualTo((0.0, 0.0)));
            view.Update(0, 0, 1.48, .02, true, false, false, 9.0 / 16);
            view.Update(0, 0, 1.48, .02, false, true, false, 9.0 / 16);
            Assert.That((view.Shorten, view.Pullback), Is.EqualTo((0.0, 0.0)));
        }

        [Test] public void ChaseLookHasNoSingleFrameSnapAndEasesAtEveryRefreshRate()
        {
            foreach (int hz in new[] { 30, 60, 120 })
            {
                double yaw = 0, lookSpeed = 0, original = 0;
                var view = Cruise(10, .4);
                for (int i = 0; i < hz / 2; i++)
                {
                    original = DriveChase.Look(original, -1.48, 1.0 / hz);
                    double next = DriveChase.Look(yaw, ref lookSpeed, -1.48, 1.0 / hz);
                    Assert.That(yaw - next, Is.InRange(0, 4.0 / hz + 1e-10));
                    yaw = next;
                    view.Update(10, .68, yaw, 1.0 / hz, true, false, false);
                    if (i == 0) Assert.That(view.AimX, Is.GreaterThan(.55));
                }
                double arrival = (1.48 - 4.0 / 14) / 4;
                Assert.That(original, Is.EqualTo(-1.48 + 4.0 / 14 * Math.Exp(-14 * (.5 - arrival))).Within(1e-9));
                Assert.That(yaw, Is.EqualTo(original).Within(.001), "the spring keeps the half-second reach");
                Assert.That(view.AimX, Is.Zero);
                Assert.That(DriveChase.Look(yaw, ref lookSpeed, 1.48, 0), Is.EqualTo(yaw).Within(1e-10));
            }
        }

        [Test] public void ChaseDampingMatchesAcrossFrameRatesAndLimitsHitches()
        {
            foreach (int hz in new[] { 30, 60, 120 })
            {
                var view = new DriveChase();
                for (int i = 0; i < hz / 5; i++) view.Update(10, .5, 0, 1.0 / hz, true, false, false);
                Assert.That(view.Rise, Is.EqualTo(.85 * (1 - Math.Exp(-.8))).Within(1e-10));
                Assert.That(view.AimX, Is.EqualTo(.9 * (1 - Math.Exp(-1.8))).Within(1e-10));
            }
            var hitch = new DriveChase();
            hitch.Update(50, 100, 0, 2, true, false, false);
            Assert.That(hitch.AimX, Is.EqualTo(1.2 * (1 - Math.Exp(-.9))).Within(1e-10));
            hitch.Update(double.NaN, double.PositiveInfinity, double.NaN, .1, true, false, false);
            Assert.That(hitch.Rise, Is.InRange(0.0, .85));
            Assert.That(hitch.AimX, Is.InRange(0.0, 1.2));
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
