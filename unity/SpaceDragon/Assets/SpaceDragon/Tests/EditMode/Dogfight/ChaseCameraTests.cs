using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class ChaseCameraTests
    {
        [Test] public void CruiseDoesNotAddSpeedDividedByResponseTrailingDistance()
        {
            var flight=new FlightState();var camera=new ChaseCameraState();camera.Tick(0,flight,true);
            for(int i=0;i<300;i++){flight.Tick(1f/60,new FlightInput());camera.Tick(1f/60,flight);}
            Assert.That(Vector3.Dot(flight.Position-camera.Position,flight.Forward),Is.EqualTo(6.95f).Within(.01f));
            Assert.That(camera.Position.y-flight.Position.y,Is.EqualTo(2.62f).Within(.01f));
            Assert.That(camera.Position.x-flight.Position.x,Is.EqualTo(.92f).Within(.01f));
        }
        [Test] public void BoostChangesPerspectiveByActualSpeedAndZoomWins()
        {
            var flight=new FlightState();var camera=new ChaseCameraState();camera.Tick(0,flight,true);
            for(int i=0;i<180;i++){flight.Tick(1f/60,new FlightInput(Vector2.zero,0,true));camera.Tick(1f/60,flight);}
            Assert.That(Vector3.Dot(flight.Position-camera.Position,flight.Forward),Is.EqualTo(8.05f).Within(.05f));
            Assert.That(camera.FieldOfView,Is.EqualTo(74).Within(.1f));
            camera.Tick(0,flight,true,true);Assert.That(camera.FieldOfView,Is.EqualTo(40));
        }

        [TestCase(-1)] [TestCase(1)]
        public void ZoomKeepsTheDragonClearOfTheLowerEdgeThroughARoll(int direction)
        {
            var flight = new FlightState();
            var camera = new ChaseCameraState();
            camera.Tick(0, flight, true, true);
            Assert.That(flight.RequestRoll(direction), Is.True);
            float bottom = 1;
            for (int frame = 0; frame < 100; ++frame)
            {
                flight.Tick(1f / 60, default);
                camera.Tick(1f / 60, flight, zoom: true);
                var ship = Quaternion.Inverse(camera.Rotation) * (flight.Position - camera.Position);
                float viewportY = .5f + .5f * ship.y / (ship.z * Mathf.Tan(.5f * camera.FieldOfView * Mathf.Deg2Rad));
                bottom = Mathf.Min(bottom, viewportY);
            }
            TestContext.WriteLine($"Lowest ship center: {bottom:P1} of the screen height");
            Assert.That(bottom, Is.GreaterThan(.18f), "leave space below the dragon's center for the visible airframe");
            Assert.That(flight.RollsCompleted, Is.EqualTo(1));
        }

        [Test]
        public void ZoomAccelerationDoesNotSpikeAtHighRefreshRates()
        {
            float Measure(int framesPerSecond)
            {
                var camera = new ChaseCameraState();
                var flight = new FlightState();
                camera.Tick(0, flight, true);
                float dt = 1f / framesPerSecond;
                float previousRate = 0, peak = 0;
                for (int frame = 0; frame < framesPerSecond; ++frame)
                {
                    float before = camera.FieldOfView;
                    camera.Tick(dt, flight, zoom: frame < framesPerSecond / 3);
                    float rate = (camera.FieldOfView - before) / dt;
                    peak = Mathf.Max(peak, Mathf.Abs(rate - previousRate) / dt);
                    previousRate = rate;
                }
                return peak;
            }
            float at60 = Measure(60), at240 = Measure(240);
            TestContext.WriteLine($"Peak zoom acceleration at 60/240 Hz: {at60:F0}/{at240:F0} deg/s²");
            // A 21° step at a rate of 12/s tops out at 3,024°/s² in the spring.
            Assert.That(Mathf.Max(at60, at240), Is.LessThan(3200));
        }

        [TestCase(false, true)] [TestCase(true, false)] [TestCase(false, false)]
        public void AimZoomKeepsTheSightlineAndRespectsComfortAndRollback(bool reduced, bool enabled)
        {
            var flight = new FlightState();
            var chase = new ChaseCameraState();
            var zoom = new ChaseCameraState { SmoothAimZoom = enabled };
            chase.Tick(0, flight, reducedMotion: reduced);
            zoom.Tick(0, flight, zoom: true, reducedMotion: reduced);
            var forward = chase.Rotation * Vector3.forward;
            var setback = chase.Position - zoom.Position;
            Assert.That(Vector3.Angle(zoom.Rotation * Vector3.forward, forward), Is.LessThan(.01f));
            Assert.That(Vector3.Cross(forward, setback).magnitude, Is.LessThan(.001f));
            Assert.That(setback.magnitude, Is.EqualTo(enabled && !reduced ? 4.5f : 0).Within(.001f));
            Assert.That(zoom.FieldOfView, Is.EqualTo(40));
            if (enabled) return;
            const float dt = 1f / 60;
            zoom.Tick(dt, flight, reducedMotion: reduced);
            Assert.That(zoom.FieldOfView, Is.EqualTo(61 - 21 * Mathf.Exp(-7 * dt)).Within(.001f));
        }

        [Test]
        public void ZoomAndReleaseFollowTheSamePathAcrossFrameLengths()
        {
            var flight = new FlightState();
            var whole = new ChaseCameraState();
            var split = new ChaseCameraState();
            whole.Tick(0, flight);
            split.Tick(0, flight);
            for (int frame = 0; frame < 60; ++frame)
            {
                bool zoom = frame < 9 || (frame >= 13 && frame < 24);
                whole.Tick(1f / 60, flight, zoom: zoom);
                split.Tick(1f / 240, flight, zoom: zoom);
                split.Tick(1f / 80, flight, zoom: zoom);
                Assert.That(split.FieldOfView, Is.EqualTo(whole.FieldOfView).Within(.001f));
                Assert.That(Vector3.Distance(split.Position, whole.Position), Is.LessThan(.001f));
            }
            Assert.That(whole.FieldOfView, Is.EqualTo(61).Within(.15f));
        }

        [Test]
        public void TurningOnReducedMotionWhileZoomedSettlesWithoutACameraCut()
        {
            var flight = new FlightState();
            var camera = new ChaseCameraState();
            camera.Tick(0, flight, zoom: true);
            Vector3 zoomedSeat = camera.Position;
            camera.Tick(1f / 60, flight, zoom: true, reducedMotion: true);
            Assert.That(Vector3.Distance(zoomedSeat, camera.Position), Is.LessThan(.1f));
            for (int frame = 0; frame < 60; ++frame)
                camera.Tick(1f / 60, flight, zoom: true, reducedMotion: true);
            Assert.That(camera.Position.z, Is.EqualTo(-ChaseCameraState.CruiseDistance).Within(.001f));
            Assert.That(camera.FieldOfView, Is.EqualTo(40));
        }
        [TestCase(-1, false)] [TestCase(1, false)] [TestCase(-1, true)] [TestCase(1, true)]
        public void ZoomDuringARollKeepsTheDragonCenterInViewWithoutFollowingTheLoop(int direction, bool reduced)
        {
            var flight = new FlightState();
            var camera = new ChaseCameraState();
            camera.Tick(0, flight, true, false, reduced);
            flight.RequestRoll(direction);
            for (int i = 0; i < 100; ++i)
            {
                flight.Tick(1f / 60, default);
                camera.Tick(1f / 60, flight, false, true, reduced);
                var view = Quaternion.Inverse(camera.Rotation) * (flight.Position - camera.Position);
                double halfHeight = view.z * System.Math.Tan(camera.FieldOfView * Mathf.Deg2Rad * .5);
                Assert.That(System.Math.Abs(view.y), Is.LessThan(halfHeight));
                Assert.That(camera.Anchor.x, Is.Zero.Within(.001f));
                Assert.That(camera.Anchor.y, Is.Zero.Within(.001f));
                if (reduced) Assert.That(camera.Lean, Is.Zero);
            }
            Assert.That(flight.RollsCompleted, Is.EqualTo(1));
        }
        [Test] public void CorkscrewDoesNotShakeCameraAnchorAndReducedMotionKeepsLens()
        {
            var flight=new FlightState();var camera=new ChaseCameraState();flight.RequestRoll(1);
            for(int i=0;i<30;i++){flight.Tick(1f/60,new FlightInput());camera.Tick(1f/60,flight,false,false,true);}
            Assert.That(flight.RollOffset.sqrMagnitude,Is.GreaterThan(1));
            Assert.That(camera.Anchor.x,Is.EqualTo(0).Within(.001f));Assert.That(camera.Anchor.y,Is.EqualTo(0).Within(.001f));
            Assert.That(camera.FieldOfView,Is.EqualTo(61));Assert.That(Vector3.Angle(camera.Rotation*Vector3.up,Vector3.up),Is.LessThan(5));
        }
    }
}
