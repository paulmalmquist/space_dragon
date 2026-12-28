using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// How the story is filmed, and three new looks for it. The camera rule is on; SpaceDragon.exe -storyOldShots heads
    /// films it the way it was. The looks wait, switched off, until they win against the old ones in a Windows player:
    /// -storyNewLooks all, or a list such as -storyNewLooks moon,puddle, turns them on.
    /// tools/unity/walk-meter watches both, and its storyboard draws any shot without Unity.
    /// </summary>
    internal static class StoryEye
    {
        /// <summary>Whoever is in the picture keeps their head.</summary>
        public static bool KeepHeads = true;

        /// <summary>The palms' shade is as soft as the real moon makes it. Without it, every leaflet draws a hard stripe.</summary>
        public static bool SoftMoon;
        /// <summary>The pink puddle has a smooth outline and a round wet rim, and glows less. Without it, it's a flat zigzag.</summary>
        public static bool RoundPuddle;
        /// <summary>The flames under the boots taper, with a hot core. Without it, each is two flat strips.</summary>
        public static bool RealFlames;

        static StoryEye() { Old(StoryShots.Argument("-storyOldShots")); New(StoryShots.Argument("-storyNewLooks")); }

        private static bool Named(string part, string parts) => parts != null && (parts == "all" || Array.IndexOf(parts.Split(','), part) >= 0);

        /// <summary>Films it the way it was: "heads", or "all". Nothing keeps today's camera.</summary>
        public static void Old(string parts) => KeepHeads = !Named("heads", parts);

        /// <summary>Tries the new looks: "all", or any of moon, puddle and flames. Nothing turns them all off.</summary>
        public static void New(string parts) { SoftMoon = Named("moon", parts); RoundPuddle = Named("puddle", parts); RealFlames = Named("flames", parts); }

        /// <summary>Somebody in the shot, in degrees above its middle line: the top of the head, and the shoulders.</summary>
        public struct Head { public float top, low; }

        public const float MostTilt = 18, MostWider = 12, Middle = .62f;

        /// <summary>
        /// The smallest change that brings every head in: tilt up, and if that would drop somebody small off the bottom,
        /// or push what the shot is about too far down, a wider lens as well. Somebody too near to fit is left out.
        /// </summary>
        /// <param name="half">Degrees from the middle line to the top of the picture, inside any black bar.</param>
        /// <param name="wider">Degrees to add to that half.</param>
        public static void Fit(List<Head> heads, float half, out float tilt, out float wider)
        {
            heads.Sort((a, b) => a.top.CompareTo(b.top));
            for (int n = heads.Count; n > 0; n--)
            {
                float top = heads[n - 1].top, low = 0;
                if (top <= half) break;
                for (int i = 0; i < n; i++) low = Mathf.Min(low, heads[i].low);
                float needed = Mathf.Max(half, Mathf.Max((top - low) * .5f, top / (1 + Middle)));
                wider = needed - half; tilt = top - needed;
                if (tilt <= MostTilt && wider <= MostWider) return;
            }
            tilt = wider = 0;
        }
    }
}
