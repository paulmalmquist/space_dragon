using UnityEngine;

namespace SpaceDragon.Dogfight
{
    internal static class ContactCue
    {
        internal static bool OnScreen(Vector3 viewport, bool cockpit) =>
            viewport.z > 0 &&
            (cockpit
                ? viewport.x > .11f && viewport.x < .89f && viewport.y > .31f && viewport.y < .94f
                : viewport.x > .035f && viewport.x < .965f && viewport.y > .10f && viewport.y < .90f);

        // Intersect a direction in HUD pixels with the safe rectangle. Camera-space X/Y
        // stay continuous at the eye plane, where perspective projection can flip or diverge.
        internal static bool TryPlace(Vector3 local, float width, float height, bool cockpit,
            out Vector2 point, out Vector2 direction)
        {
            point = default;
            direction = default;
            if (!FlightState.Finite(local.x) || !FlightState.Finite(local.y) || !FlightState.Finite(local.z) ||
                !(width > 0 && height > 0)) return false;

            var offset = new Vector2(local.x, -local.y);
            if (offset.sqrMagnitude <= .000001f)
            {
                if (local.z >= 0) return false;
                offset = new Vector2(0, 1); // Directly astern has no preferred turn side.
            }
            direction = offset.normalized;
            float horizontal = width * (cockpit ? .37f : .445f);
            float vertical = height * (cockpit
                ? (direction.y > 0 ? .17f : .42f)
                : (direction.y > 0 ? .34f : .38f));
            float edge = Mathf.Max(Mathf.Abs(direction.x) / horizontal, Mathf.Abs(direction.y) / vertical);
            point = new Vector2(width * .5f, height * .5f) + direction / edge;
            return true;
        }
    }
}
