using System;
using System.Collections;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    /// <summary>Chapter one, "The Hum": the first night, played straight through.</summary>
    internal sealed partial class StoryNight : StoryStage
    {
        // Start the chapter's own room ambience on the upstairs walk.
        internal static StoryVoice OpeningVoice { get; private set; }
        internal static Action<float> Bedroom(Transform parent)
        {
            OpeningVoice = new StoryVoice(parent);
            OpeningVoice.Hold("amb_room", .4f, 2);
            return OpeningVoice.Tick;
        }

        private StorySet room, yard, blades, town;
        private void Shore(bool visible)
        {
            yard["far"].enabled = visible;
            yard["homes"].enabled = visible;
        }
        /// <summary>The way the moon shines, and the soft shade of the palm crowns in front of it.</summary>
        private static readonly Vector3 Moon = new Vector3(-.78f, -.50f, .36f);
        private Texture2D palms;
        private void PalmShade() => look.Shade(palms, StoryShade.Middle, StoryShade.Size);

        protected override Func<IEnumerator>[] Scenes => new Func<IEnumerator>[] { Title, Countdown, WalkOut, Lift, Shield, LakeRun, Puddle, Unfold, Fly, Home, Goodnight };

        protected override IEnumerator Build()
        {
            room = new StorySet("room", stage, paint, false, .8f);
            yield return null;
            yard = new StorySet("yard", stage, paint, true, 1, null, 1.25f, StoryEye.SoftMoon ? StoryShade.Crown : 0);
            if (yard.crownFaces != null) palms = paint.Keep(StoryShade.Picture(StoryShade.Past(yard.crownPoints, yard.crownFaces, Quaternion.LookRotation(Moon))));
            yard.crownPoints = null; yard.crownFaces = null;
            blades = new StorySet("yard_grass", yard.root, paint, false, 1, "yard_ground", 1.25f); blades.BothSides();
            foreach (string part in new[] { "far", "ground", "homes" }) yard[part].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            yield return null;
            town = new StorySet("town", stage, paint, false, .35f);
            yield return null;
            BuildRoom(); BuildBedroom(); yield return null;
            BuildYard(); BuildLimbs(); BuildPuddle(); yield return null;
            BuildTown(); BuildPod(); yield return null;
            Lit(stage, room); Unlit(yard, town);
            water.gameObject.layer = 0; screenPane.gameObject.layer = Indoors;
            shadows = true;
        }

        // ---- the ground -------------------------------------------------------

        public const float Lawn = -.10f;
        public static Vector3 Landing => new Vector3(5.55f, -.25f, 3.75f);

        /// <summary>The same lawn the yard was built with, dent and all.</summary>
        private static float Grass(float x, float z)
        {
            float d = Mathf.Sqrt((x - 5.55f) * (x - 5.55f) + (z - 3.75f) * (z - 3.75f));
            float dent = d < 1.02f ? -.15f * (1 - d / 1.02f * (d / 1.02f)) : 0;
            float rim = .055f * Mathf.Exp(-((d - 1.12f) / .17f) * ((d - 1.12f) / .17f));
            float lump = .012f * Mathf.Sin(x * 1.7f + z * .6f) + .010f * Mathf.Sin(z * 2.3f - x * .9f);
            float edge = Mathf.Abs(z) < 4 ? Mathf.Clamp01((x - 2.9f) / .8f) : 1;
            return Lawn + dent + rim + lump * edge;
        }

        protected override float Floor(float x, float z)
        {
            if (x < -.15f) return HomeFloor(x, z);
            if (x < 2.8f && Mathf.Abs(z) < 1.5f || x < 2.44f && z >= 1.5f && z < 3.82f || x < 1.5f && z <= -1.5f && z > -2.6f) return -.02f;
            return Grass(x, z);
        }

        protected override StoryRig Speaker(string id)
        {
            switch (id[0])
            {
                case 'l': return luke; case 'm': return maria; case 'p': return paul; case 'u': return luna; case 'y': return lyla;
                case 'c': return id[3] == 'a' ? luke : id[3] == 'b' ? maria : paul;
                case 'h': return id == "h01" || id == "h04" ? luke : id == "h02" || id == "h06" || id == "h07" ? maria : id == "h03" ? paul : luna;
            }
            return null;
        }

    }
}
