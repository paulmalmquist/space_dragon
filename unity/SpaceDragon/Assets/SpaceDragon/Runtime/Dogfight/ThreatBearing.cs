using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>Origin of the highest-priority warning, in the pilot's relative radar frame.
    /// A missile passing the camera must not flip sides, and visual rolls or shake must
    /// not rotate a threat that is still on the dragon's tail. HUD coordinates are Y down.</summary>
    public readonly struct ThreatBearing
    {
        public readonly Vector2 Direction;
        public readonly string Label;
        public readonly bool Missile;

        ThreatBearing(Vector2 direction, string label, bool missile)
        {
            Direction = direction;
            Label = label;
            Missile = missile;
        }

        public static ThreatBearing Locate(Vector3 position, Quaternion rotation, Vector3? missile, Vector3? tracker)
        {
            Vector3? source = missile ?? tracker;
            if (!source.HasValue) return default;
            Vector3 relative = Quaternion.Inverse(rotation) * (source.Value - position);
            if (!FlightState.Finite(relative.x) || !FlightState.Finite(relative.y) ||
                !FlightState.Finite(relative.z) || relative.sqrMagnitude < 0.0001f) return default;

            var planar = new Vector2(relative.x, -relative.z);
            if (relative.y * relative.y > planar.sqrMagnitude)
                return relative.y > 0
                    ? new ThreatBearing(Vector2.down, "ABOVE", missile.HasValue)
                    : new ThreatBearing(Vector2.up, "BELOW", missile.HasValue);

            // Eight equal 45-degree sectors with a continuous arrow between their centers.
            const float boundary = 0.41421356f; // tan(22.5 degrees)
            float x = Mathf.Abs(relative.x), z = Mathf.Abs(relative.z);
            string label;
            if (x <= z * boundary) label = relative.z > 0 ? "AHEAD" : "BEHIND";
            else if (z <= x * boundary) label = relative.x > 0 ? "RIGHT" : "LEFT";
            else if (relative.z > 0) label = relative.x > 0 ? "FRONT RIGHT" : "FRONT LEFT";
            else label = relative.x > 0 ? "REAR RIGHT" : "REAR LEFT";
            return new ThreatBearing(planar.normalized, label, missile.HasValue);
        }
    }
}
