using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public readonly struct WingLaserTarget
    {
        public readonly int Index;
        public readonly Vector3 Position;
        public readonly float Radius;
        public WingLaserTarget(int index, Vector3 position, float radius = 5)
        { Index = index; Position = position; Radius = radius; }
    }

    public readonly struct WingLaserHit
    {
        public readonly int TargetIndex;
        public readonly Vector3 Endpoint;
        public readonly bool Blocked;
        public WingLaserHit(int targetIndex, Vector3 endpoint, bool blocked)
        { TargetIndex = targetIndex; Endpoint = endpoint; Blocked = blocked; }
    }

    /// <summary>Instant geometric query, independent of visual bolt lifetime or frame time.
    /// Caller supplies the nearest environment distance and resolves BOTH wings when the shot is fired;
    /// damage lands when the visible bolt arrives (LaserBolt.TravelSeconds).</summary>
    public static class WingLaserQuery
    {
        public const float Range = 650;
        // SD-185: one press is one twin shot (no held repeat), so each shot carries 12. Casual tapping
        // at four a second matches the old held stream; hard tapping tops out near 85 a second.
        public const float DamagePerWing = 6;
        public static WingLaserHit Resolve(Vector3 origin, Vector3 direction,
            IReadOnlyList<WingLaserTarget> targets, float environmentDistance = Range)
        {
            if (!Finite(origin) || !Finite(direction) || direction.sqrMagnitude < .000001f
                || float.IsNaN(environmentDistance) || float.IsInfinity(environmentDistance))
                throw new ArgumentException("Laser query requires finite origins, direction and obstruction distance.");
            direction.Normalize();
            float limit = Mathf.Clamp(environmentDistance, 0, Range);
            float nearest = limit / Range;
            int hit = -1;
            Vector3 end = origin + direction * Range;
            if (targets != null) foreach (var target in targets)
            {
                if (target.Index < 0 || !Finite(target.Position) || !FlightState.Finite(target.Radius) || target.Radius <= 0) continue;
                if (CombatGeometry.SegmentSphere(origin, end, target.Position, target.Radius, out float t) && t < nearest)
                { nearest = t; hit = target.Index; }
            }
            return new WingLaserHit(hit, origin + direction * (nearest * Range), hit < 0 && limit < Range);
        }
        static bool Finite(Vector3 p) => FlightState.Finite(p.x) && FlightState.Finite(p.y) && FlightState.Finite(p.z);
    }
}
