using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// First-person movement in the measured cabin frame (+Z aft). The deck is
    /// level, so a swept footprint suffices. No reliance on scene colliders,
    /// the flight camera or the physics clock.
    /// </summary>
    public sealed class CabinWalk
    {
        public const int Stations = 6;
        public const float Eye = 1.67f;
        public const float Speed = 2.05f;
        public const float Radius = .19f;
        const float CoreRadius = .365f;
        static readonly Vector2 Core = new Vector2(1.1f, 1.8f);
        static readonly Vector3[] Locations =
        {
            new Vector3(0, Eye, .53f),
            new Vector3(-1.48f, 1.38f, 2.73f), new Vector3(1.48f, 1.38f, 2.73f),
            new Vector3(-1.48f, 1.38f, 4.83f), new Vector3(1.48f, 1.38f, 4.83f),
            new Vector3(0, 1.46f, 7.65f), new Vector3(1.49f, 1.38f, .91f)
        };

        public static Vector3 Location(int station) => Locations[station];
        public Vector3 Position => new Vector3(foot.x, Eye, foot.y);
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool Walking { get; private set; }
        public int Nearby { get; private set; }

        Vector2 foot, velocity;

        public CabinWalk() => Reset();

        public void Reset()
        {
            foot = new Vector2(Locations[0].x, Locations[0].z);
            Yaw = 0;
            Pitch = -8;
            Nearby = 0;
            Walking = false;
            Stop();
        }

        public void Stop() => velocity = Vector2.zero;

        /// <param name="move">Local strafe and forward input, unit disc.</param>
        /// <param name="turnDegrees">Look right and up, already integrated over this frame.</param>
        /// <param name="dt">Active gameplay seconds.</param>
        public void Tick(Vector2 move, Vector2 turnDegrees, float dt)
        {
            if (dt <= 0) return;
            if (move.sqrMagnitude < 1e-6f && turnDegrees.sqrMagnitude < 1e-8f && velocity.sqrMagnitude < 1e-6f)
                return;

            Walking = true;
            move = Vector2.ClampMagnitude(move, 1);
            Pitch = Mathf.Clamp(Pitch + turnDegrees.y, -65, 65);
            // At most 1.71 cm per collision step even on a missed frame.
            // Integrate the velocity spring analytically and turn at the
            // midpoint bearing so a moving arc matches at 30, 60 or 240 Hz.
            dt = Mathf.Min(dt, 1);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 120 - .00001f));
            float h = dt / steps;
            const float response = 21;
            float rise = 1 - Mathf.Exp(-response * h);
            for (int i = 0; i < steps; ++i)
            {
                float angle = (Yaw + turnDegrees.x * ((i + .5f) / steps)) * Mathf.Deg2Rad;
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                Vector2 goal = new Vector2(cos * move.x + sin * move.y, cos * move.y - sin * move.x) * Speed;
                goal = PassPilot(goal);
                Vector2 change = (goal - velocity) * rise;
                Vector2 travel = goal * h - change / response;
                velocity += change;
                foot = Slide(foot + travel);
            }
            Yaw = Mathf.Repeat(Yaw + turnDegrees.x + 180, 360) - 180;
            Nearby = FacingStation();
        }

        // The establishing view starts in the hatch directly ahead of the
        // pilot chair. A straight walk should pass a shoulder, not dead-end.
        // Pick the nearer side and keep explicit strafe in the player's hands.
        Vector2 PassPilot(Vector2 goal)
        {
            if (Mathf.Abs(goal.x) > .15f * Mathf.Abs(goal.y) || goal.y == 0) return goal;
            float room = goal.y > 0 ? 1.08f - Radius - foot.y : foot.y - (2.1f + Radius);
            float across = .3f + Radius + .018f - Mathf.Abs(foot.x);
            if (room > .7f || room < -.015f || across <= 0) return goal;
            float lane = goal.y>0 ? -1 : foot.x > 0 ? 1 : -1;
            return new Vector2(lane * across, Mathf.Sign(goal.y) * Mathf.Max(.045f, room - .035f))
                .normalized * Mathf.Abs(goal.y);
        }

        // The disc slides round the corners of the actual seat rectangles.
        // Keep room for the switch rails, shield yoke, foot ledges and galley.
        static Vector2 Slide(Vector2 p)
        {
            p.x = Mathf.Clamp(p.x, -1.55f + Radius, 1.55f - Radius);
            p.y = Mathf.Clamp(p.y, .21f + Radius, 7.4f - Radius);
            // The rails continue along the wall to meet the next seat.
            if (p.y >= 2.07f && p.y <= 5.7f)
                p.x = Mathf.Clamp(p.x, -1.38f + Radius, 1.38f - Radius);
            // Include the pilot pedals and the shield operator beside the hatch.
            if (p.y<1.28f) p.x=Mathf.Min(p.x,.425f);
            PushBox(ref p, 0, 1.59f, .3f, .51f);
            // The 20 cm outboard gaps cannot admit the 38 cm footprint.
            float side = p.x < 0 ? -1 : 1;
            PushBox(ref p, side * 1.275f, 3.765f, .525f, .435f);
            PushBox(ref p, side * 1.275f, 5.81f, .525f, .49f);
            if (p.y < 2.07f) PushBox(ref p, side * 1.59f, Locations[1].z, .21f, .66f);
            if (p.y <= Locations[6].z) p.x = Mathf.Min(p.x, 1.22f - Radius);
            else PushBox(ref p, 1.51f, Locations[6].z, .29f, .4f);
            // The core has a round base and sits beside the forward console.
            if (p.x > .5f && p.y < 2.4f)
            {
                PushDisc(ref p, Core, Radius + CoreRadius);
                // The Core abuts two consoles. Resolve the intersection
                // along the shell edge so the disc can't slip behind either.
                p.x = Mathf.Min(p.x, (p.y > Core.y ? 1.38f : 1.22f) - Radius);
                float dx = Core.x - p.x;
                float clearance = Radius + CoreRadius;
                if (dx < clearance)
                {
                    float dz = Mathf.Sqrt(clearance * clearance - dx * dx);
                    if (p.y > Core.y) p.y = Mathf.Max(p.y, Core.y + dz);
                    else p.y = Mathf.Min(p.y, Core.y - dz);
                }
            }
            return p;
        }

        static void PushBox(ref Vector2 p, float x, float z, float halfX, float halfZ)
        {
            if (Mathf.Abs(p.x - x) >= halfX + Radius || Mathf.Abs(p.y - z) >= halfZ + Radius) return;
            PushDisc(ref p, new Vector2(Mathf.Clamp(p.x, x - halfX, x + halfX),
                Mathf.Clamp(p.y, z - halfZ, z + halfZ)), Radius);
        }

        static void PushDisc(ref Vector2 p, Vector2 nearest, float radius)
        {
            Vector2 offset = p - nearest;
            float d = offset.sqrMagnitude;
            if (d < radius * radius && d > 0)
                p = nearest + offset * (radius / Mathf.Sqrt(d));
        }

        int FacingStation()
        {
            float angle = Yaw * Mathf.Deg2Rad;
            Vector2 look = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            int nearby = 0;
            float best = .72f;
            for (int i = 1; i <= Stations; ++i)
            {
                Vector3 glass = Locations[i];
                Vector2 to = new Vector2(glass.x, glass.z) - foot;
                float range = to.magnitude;
                if (range > 1.72f || Mathf.Abs(Pitch + Mathf.Atan2(Eye - glass.y, range) * Mathf.Rad2Deg) > 52) continue;
                // Near a wide display, let the player face the visible half
                // instead of requiring them to back up to see the centre.
                Vector2 aim = to;
                if (i == 5) aim.x -= Mathf.Clamp(aim.x, -.34f, .34f);
                else aim.y -= Mathf.Clamp(aim.y, -.34f, .34f);
                float facing = Mathf.Max(Vector2.Dot(to, look) / range, Vector2.Dot(aim.normalized, look));
                if (facing <= best || (i == 5 ? to.y : Mathf.Abs(to.x)) < range * .4f) continue;
                Vector2 axis = Core - foot;
                Vector2 closest = axis - to * Mathf.Clamp01(Vector2.Dot(axis, to) / to.sqrMagnitude);
                if (closest.sqrMagnitude < CoreRadius * CoreRadius) continue;
                nearby = i;
                best = facing;
            }
            return nearby;
        }

        // The shield close-up is low enough to see the controls. Rise
        // over the pilot seat on the way out, curving round the taller
        // Core on any route which would otherwise pass through it.
        public static Vector3 Transfer(Vector3 from, Vector3 to, float t)
        {
            Vector2 a = new Vector2(from.x, from.z);
            Vector2 path = new Vector2(to.x, to.z) - a;
            Vector3 p = Vector3.Lerp(from, to, t);
            if (path.sqrMagnitude > .0001f)
            {
                float closest = Mathf.Clamp01(Vector2.Dot(Core - a, path) / path.sqrMagnitude);
                if ((a + path * closest - Core).sqrMagnitude < .52f * .52f)
                {
                    // Two cubic control points tuck the camera inside the aisle.
                    float v = 1 - t;
                    p.x = from.x * v * v * v + to.x * t * t * t - 1.2f * t * v;
                    p.z = Mathf.Lerp(from.z, to.z, t * t * (3 - 2 * t));
                }
            }
            float rise = Mathf.InverseLerp(.93f, 1.36f, p.z);
            float fall = Mathf.InverseLerp(2.62f, 2.04f, p.z);
            p.y = Mathf.Max(p.y, Mathf.SmoothStep(1.23f, 1.747f, rise*fall));
            return p;
        }
    }
}
