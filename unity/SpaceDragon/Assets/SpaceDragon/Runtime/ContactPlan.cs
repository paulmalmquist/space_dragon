using System;

namespace SpaceDragon.FirstContact
{
    // Shared export. x,d are plan feet, positive d runs toward negative Unity z.
#pragma warning disable CS0649 // These fields are populated by Unity's JsonUtility.
    [Serializable]
    internal sealed class ContactPlan
    {
        [Serializable] public struct Dot
        {
            public float x, d;
            public Dot(float x, float d) { this.x = x; this.d = d; }
            public float Squared(Dot other) => (x - other.x) * (x - other.x) + (d - other.d) * (d - other.d);
        }
        [Serializable] public struct Line
        {
            public Dot a, b;
            public float DistanceSquared(Dot p)
            {
                float u = b.x - a.x, v = b.d - a.d;
                float t = ((p.x - a.x) * u + (p.d - a.d) * v) / Math.Max(.000001f, u * u + v * v);
                t = Math.Max(0, Math.Min(1, t));
                return p.Squared(new Dot(a.x + t * u, a.d + t * v));
            }
        }
        [Serializable] public struct BoundsBox { public float x1, d1, x2, d2; }
        [Serializable] public struct Room { public string name; public Dot at; public BoundsBox[] areas; }
        [Serializable] public struct Part { public string kind, color; public float x, y, d, w, h, l, yaw; }
        [Serializable] public struct Polygon
        {
            public Dot[] points;
            public bool Contains(Dot p)
            {
                bool inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                {
                    Dot a = points[i], b = points[j];
                    if ((a.d > p.d) != (b.d > p.d) && p.x < (b.x - a.x) * (p.d - a.d) / (b.d - a.d) + a.x)
                        inside = !inside;
                }
                return inside;
            }
        }

        [Serializable]
        public sealed class Floor
        {
            public Part[] parts;
            public int[] treads;
            public Line[] walls;
            public BoundsBox[] furnishings;
            public Polygon[] polygons;
            public Room[] rooms;
            public Dot stairs;

            // Visual marker only. Follow the highest step under the disc without
            // moving the camera, the feet used for collision, or the floor trigger.
            public float MarkerHeight(Dot p, float radius)
            {
                float top = 0;
                if (treads == null) return top;
                foreach (int index in treads)
                {
                    if ((uint)index >= parts.Length) continue;
                    var step = parts[index];
                    float dx = Math.Max(0, Math.Abs(step.x - p.x) - step.w / 2);
                    float dd = Math.Max(0, Math.Abs(step.d - p.d) - step.l / 2);
                    if (dx * dx + dd * dd <= radius * radius)
                        top = Math.Max(top, step.y + step.h / 2);
                }
                return top;
            }

            public bool CanStand(Dot p)
            {
                const float radius = .7f;
                bool inside = false;
                foreach (var polygon in polygons) if (polygon.Contains(p)) { inside = true; break; }
                if (!inside) return false;
                foreach (var line in walls)
                    if (line.DistanceSquared(p) < radius * radius) return false;
                foreach (var item in furnishings)
                {
                    float x = Math.Max(item.x1 - p.x, Math.Max(0, p.x - item.x2));
                    float d = Math.Max(item.d1 - p.d, Math.Max(0, p.d - item.d2));
                    if (x * x + d * d < radius * radius) return false;
                }
                return true;
            }

            public bool Landing(Dot at, out Dot result)
            {
                result = at;
                if (CanStand(at)) return true;
                // A room label may be centred on a table. Find a nearby clear landing.
                for (int ring = 1; ring <= 18; ring++)
                for (int i = 0; i < 24; i++)
                {
                    double a = Math.PI * i / 12;
                    result = new Dot(at.x + ring * .25f * (float)Math.Cos(a), at.d + ring * .25f * (float)Math.Sin(a));
                    if (CanStand(result)) return true;
                }
                return false;
            }

            public string Nearest(Dot p)
            {
                string label = "";
                float best = float.PositiveInfinity;
                foreach (var room in rooms)
                {
                    // The shared plan owns the room boundaries. Keep the nearest
                    // anchor as a fallback for older exports without label areas.
                    if (room.areas != null)
                        foreach (var area in room.areas)
                            if (p.x >= area.x1 && p.x < area.x2 && p.d >= area.d1 && p.d < area.d2)
                                return room.name;
                    float distance = room.at.Squared(p);
                    if (distance < best) { best = distance; label = room.name; }
                }
                return label;
            }
        }

        public Floor[] floors;
        public Dot spawn, goal;
        public bool Usable()
        {
            if (floors == null || floors.Length != 2) return false;
            foreach (var f in floors)
            {
                if (f == null || f.parts == null || f.parts.Length == 0 || f.walls == null || f.furnishings == null ||
                    f.polygons == null || f.polygons.Length == 0 || f.rooms == null || f.rooms.Length == 0) return false;
                foreach (var polygon in f.polygons) if (polygon.points == null || polygon.points.Length < 3) return false;
                if (!f.Landing(f.stairs, out _)) return false;
            }
            return floors[0].Landing(spawn, out _) && floors[0].Landing(goal, out _);
        }
    }

#pragma warning restore CS0649

    /// <summary>Separate review lens. Never touches the live player or a checkpoint.</summary>
    internal sealed class ContactPlanWalk
    {
        private readonly ContactPlan plan;
        public int Level { get; private set; }
        public ContactPlan.Dot Feet { get; private set; }
        public ContactPlan.Floor Current => plan.floors[Level];
        public bool OnStairs => Feet.Squared(Current.stairs) <= 16;
        public bool OnPorch => Level == 0 && Feet.Squared(plan.goal) <= 10;
        public string Room => Current.Nearest(Feet);

        public ContactPlanWalk(ContactPlan source) { plan = source; Reset(); }
        public void Reset() => GoTo(0, plan.spawn);
        public bool ChangeFloor() => OnStairs && GoTo(1 - Level, plan.floors[1 - Level].stairs);
        public bool VisitStairs() => GoTo(Level, Current.stairs);
        public bool VisitPorch() => GoTo(0, plan.goal);
        public bool VisitRoom(int index) => index >= 0 && index < Current.rooms.Length && GoTo(Level, Current.rooms[index].at);

        private bool GoTo(int level, ContactPlan.Dot at)
        {
            if (!plan.floors[level].Landing(at, out var landing)) return false;
            Feet = landing;
            Level = level;
            return true;
        }

        public void Move(float x, float d)
        {
            if (float.IsNaN(x) || float.IsNaN(d) || Math.Abs(x) > 100 || Math.Abs(d) > 100) return;
            // Sweep in small increments to avoid crossing a thin or angled wall.
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(x), Math.Abs(d)) / .2f));
            for (int i = 0; i < steps; i++)
            {
                var candidate = new ContactPlan.Dot(Feet.x + x / steps, Feet.d);
                if (Current.CanStand(candidate)) Feet = candidate;
                candidate = new ContactPlan.Dot(Feet.x, Feet.d + d / steps);
                if (Current.CanStand(candidate)) Feet = candidate;
            }
        }
    }
}
