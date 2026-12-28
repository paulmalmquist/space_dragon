using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// How bright each direction is when a sunlit Earth lies below. Pure arithmetic, so the checks can run it
    /// outside Unity. Light is a Vector3 of red, green and blue, in the units of the scene's own lights:
    /// a matte white wall that faces a lamp of strength 1 is 1 bright.
    /// </summary>
    public readonly struct EarthSky
    {
        /// <summary>
        /// The share of sunlight the Earth sends back. The average, .29, is measured (NASA gives about .30). It is
        /// even from green to red and rises into the blue; how much it rises here is an estimate.
        /// </summary>
        public static readonly Vector3 Share = new Vector3(.27f, .29f, .36f);

        /// <summary>
        /// The haze over the ground, as light: what clean air scatters back under this scene's sun, spread the way
        /// the Earth's shaders thicken it with distance. The materials' own haze is 11 to 33 times darker.
        /// </summary>
        public static readonly Vector3 Haze = new Vector3(.42f, .66f, .95f);
        /// <summary>The thin blue line along the horizon, and how strongly it shows. Chosen by eye in a sketch.</summary>
        public static readonly Vector3 Edge = new Vector3(.25f, .45f, .70f);
        public const float EdgeStrength = .6f;

        readonly Vector3 middle, sun, ground, space;

        /// <param name="middle">From the eye to the middle of the Earth, in metres.</param>
        /// <param name="sun">The way to the sun.</param>
        /// <param name="ground">Light sent up by ground that has the sun straight overhead.</param>
        /// <param name="space">Light from everywhere else.</param>
        public EarthSky(Vector3 middle, float radius, Vector3 sun, Vector3 ground, Vector3 space)
        {
            // In Earth radii, because squares of 26,000 m lose too much of a float.
            this.middle = middle / radius; this.sun = sun.normalized; this.ground = ground; this.space = space;
        }

        /// <summary>The light that comes from one direction.</summary>
        public Vector3 From(Vector3 way)
        {
            float near = Vector3.Dot(way, middle), miss = middle.sqrMagnitude - near * near;
            if (near <= 0 || miss >= 1) return space;
            Vector3 up = way * (near - Mathf.Sqrt(1 - miss)) - middle;
            return ground * Mathf.Max(0, Vector3.Dot(up, sun));
        }

        /// <summary>The same light as a surface this rough mirrors it: the blur Unity gives an imported sky.</summary>
        public Vector3 Mirrored(Vector3 way, float roughness, int looks)
        {
            if (looks <= 1) return From(way);
            Turn(way, out var side, out var other);
            float a = roughness * roughness, all = 0; Vector3 sum = Vector3.zero;
            for (int i = 0; i < looks; i++)
            {
                float u = (i + .5f) / looks, facet = (1 - u) / (1 + (a * a - 1) * u); // GGX, as in the shaders
                float along = 2 * facet - 1, across = 2 * Mathf.Sqrt(facet * (1 - facet));
                if (along <= 0) continue;
                sum += From(way * along + Round(side, other, i) * across) * along; all += along;
            }
            return sum / all;
        }

        /// <summary>The light that lands on a matte surface facing this way.</summary>
        public Vector3 Falling(Vector3 facing, int looks = 512)
        {
            Turn(facing, out var side, out var other);
            var sum = Vector3.zero;
            for (int i = 0; i < looks; i++)
            {
                float u = (i + .5f) / looks;
                sum += From(facing * Mathf.Sqrt(1 - u) + Round(side, other, i) * Mathf.Sqrt(u));
            }
            return sum / looks;
        }

        /// <summary>
        /// How far the Earth has turned under a ship that has flown this far, so the ground passes at the ship's own
        /// speed. It depends only on where the ship is: flying back brings the same ground back.
        /// </summary>
        public static Quaternion Passing(Vector3 flown, float radius)
        {
            flown.y = 0; float far = flown.magnitude;
            return far < .001f ? Quaternion.identity : Quaternion.AngleAxis(-far / radius * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, flown / far));
        }

        /// <summary>The way a cube picture's dot looks. Rows start at the top; right and down run from -1 to 1.</summary>
        public static Vector3 Way(int face, float right, float down)
        {
            switch (face)
            {
                case 0: return new Vector3(1, -down, -right).normalized;
                case 1: return new Vector3(-1, -down, right).normalized;
                case 2: return new Vector3(right, 1, down).normalized;
                case 3: return new Vector3(right, -1, -down).normalized;
                case 4: return new Vector3(right, -down, 1).normalized;
                default: return new Vector3(-right, -down, -1).normalized;
            }
        }

        /// <summary>The roughness Unity's shaders expect in each smaller copy of a sky (six halvings).</summary>
        public static float Roughness(int copy) => Mathf.Clamp01(1.7f / 1.4f - Mathf.Sqrt(2.89f / 1.96f - 2.8f / 1.96f * copy / 6f));

        static void Turn(Vector3 way, out Vector3 side, out Vector3 other)
        {
            side = Vector3.Cross(Mathf.Abs(way.y) < .9f ? Vector3.up : Vector3.right, way).normalized;
            other = Vector3.Cross(way, side);
        }
        // Evenly spread round the circle: each step turns by the golden angle.
        static Vector3 Round(Vector3 side, Vector3 other, int step) => side * Mathf.Cos(step * 2.399963f) + other * Mathf.Sin(step * 2.399963f);
    }
}
