using System;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// SD-185 (Paul, December 28): "instead of one long beam, make it a rapid laser shot. not repeating."
    /// One press of fire is one twin-wing shot. Holding the button does not repeat. A press that lands
    /// inside the short recovery time is kept and fires the moment the wings are ready, so fast tapping
    /// is never swallowed. Pure rules: no scene, no frame rate.
    /// </summary>
    public sealed class LaserTrigger
    {
        /// <summary>Fastest the wings can fire, about seven shots a second of hard tapping.</summary>
        public const float RecoverySeconds = .14f;
        /// <summary>A press this close to the end of recovery is kept, not dropped.</summary>
        public const float BufferSeconds = .12f;

        bool wasHeld;
        float recovery, buffered;
        public int Presses { get; private set; }
        public int Shots { get; private set; }
        public bool Ready => recovery <= 0;
        public float RecoveryFraction => recovery / RecoverySeconds;

        /// <summary>Advance one simulation step with the current button state. True means fire one shot now.</summary>
        public bool Tick(float dt, bool held, float rate = 1)
        {
            if (!FlightState.Finite(dt) || dt < 0) dt = 0;
            recovery = Math.Max(0, recovery - dt * rate);
            buffered = Math.Max(0, buffered - dt);
            if (held && !wasHeld) { Presses++; buffered = BufferSeconds; }
            wasHeld = held;
            if (buffered <= 0 || recovery > 0) return false;
            buffered = 0; recovery = RecoverySeconds; Shots++;
            return true;
        }

        public void CancelPress() { buffered = 0; wasHeld = false; }
        public void CoolDown() { recovery = 0; }

        /// <summary>A button already held when combat starts or resumes must be released first.</summary>
        public void Reset(bool heldNow = false)
        { wasHeld = heldNow; recovery = buffered = 0; Presses = Shots = 0; }
    }

    /// <summary>Where a short laser streak is drawn along its path. Damage is decided when the shot is
    /// fired and lands when the streak arrives (<see cref="TravelSeconds"/>), so what you see hit is what hit.</summary>
    public readonly struct LaserBoltSample
    {
        public readonly Vector3 Head, Tail;
        public readonly bool Visible, Arrived;
        public LaserBoltSample(Vector3 head, Vector3 tail, bool visible, bool arrived)
        { Head = head; Tail = tail; Visible = visible; Arrived = arrived; }
    }

    public static class LaserBolt
    {
        /// <summary>Metres per second. Fast enough that a 300 m hit lands in under a fifth of a second.</summary>
        public const float Speed = 1600f;
        /// <summary>Visible streak length. Longer than one 60 fps step (about 27 m) so it never strobes.</summary>
        public const float Length = 30f;
        /// <summary>The streak's head rests on the impact point this long before it goes out.</summary>
        public const float ImpactLinger = .05f;

        public static float TravelSeconds(Vector3 origin, Vector3 endpoint)
            => Vector3.Distance(origin, endpoint) / Speed;

        public static float Lifetime(Vector3 origin, Vector3 endpoint)
            => TravelSeconds(origin, endpoint) + ImpactLinger;

        public static LaserBoltSample Sample(Vector3 origin, Vector3 endpoint, float age)
            => Sample(origin, endpoint, age, TravelSeconds(origin, endpoint));

        /// <summary>Samples by fraction of the travel time, so a bolt whose endpoint follows a moving
        /// ship still lands exactly when the encounter applies its damage.</summary>
        public static LaserBoltSample Sample(Vector3 origin, Vector3 endpoint, float age, float travelSeconds)
        {
            if (!FlightState.Finite(age) || age < 0) return new LaserBoltSample(origin, origin, false, false);
            Vector3 path = endpoint - origin;
            float distance = path.magnitude;
            if (distance < .0001f || !FlightState.Finite(travelSeconds) || travelSeconds <= 0)
                return new LaserBoltSample(endpoint, endpoint, age <= ImpactLinger, true);
            if (age > travelSeconds + ImpactLinger) return new LaserBoltSample(endpoint, endpoint, false, true);
            Vector3 direction = path / distance;
            float travelled = age / travelSeconds * distance;
            bool arrived = age >= travelSeconds;
            float head = Mathf.Min(travelled, distance);
            // The tail keeps moving after the head lands, so the streak shortens into the impact.
            float tail = Mathf.Clamp(travelled - Length, 0, distance);
            return new LaserBoltSample(origin + direction * head, origin + direction * tail, true, arrived);
        }
    }
}
