// The door from First Contact into the chapter, for checks that leave Runtime/Story out.
// The chapter itself is compiled by tools/unity/story-compile.
using System.Collections;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    internal static class StoryShots
    {
        public static string Argument(string flag) => null;
        public static IEnumerator Take(Camera lens, string list, Transform hero) { yield break; }
    }

    internal class StoryStage
    {
        public int CurrentBeat => -1;
        public float BeatSeconds => 0;
        public void SetMotion(bool lessMotion) { }
    }

    internal static class StoryNight
    {
        public static System.Action<float> Bedroom(Transform parent) => null;
        public static StoryStage BeginHosted(Camera lens, Transform hero, StoryOpening opening) => null;
        public static bool Wanted => false;
        public static void Begin(Camera lens, Transform hero) { }
    }
}
