using System;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// How the family moves. Every part can be turned off, to compare it with how it was:
    /// SpaceDragon.exe -storyOldMotion all, or a list such as -storyOldMotion feet,turns.
    /// tools/unity/walk-meter watches what each one does.
    /// </summary>
    internal static class StoryMoves
    {
        /// <summary>A foot that carries weight stays where it was put down. One that can't takes a step.</summary>
        public static bool HeldFeet = true;
        /// <summary>Finish the swing before taking weight, including the last step of a walk.</summary>
        public static bool SoftLandings = true;
        /// <summary>A leg that is left behind comes up on the ball of its foot. The hips don't sink to let it reach the floor.</summary>
        public static bool RollingHeels = true;
        /// <summary>People turn toward where they're going, then go. Turns start and end gently.</summary>
        public static bool EasyTurns = true;
        /// <summary>One walk runs into another at the same point in the stride, and slow walking takes shorter steps.</summary>
        public static bool EvenSteps = true;
        /// <summary>Gestures, hands, nods and crouches ease from one to the next.</summary>
        public static bool SoftChanges = true;
        /// <summary>Shoulders stay on the body when the head turns.</summary>
        public static bool SteadyShoulders = true;
        /// <summary>A hand that reaches, points, holds or lets go travels at a person's speed: it speeds up, tops out and slows down, so it never flings out or drops back.</summary>
        public static bool CalmHands = true;
        /// <summary>Something in a hand stays in it, and two hands that hold each other close around each other.</summary>
        public static bool HeldThings = true;
        /// <summary>Arms take longer than legs to go over to another pace, so hands don't whip across.</summary>
        public static bool QuietArms = true;
        /// <summary>Everybody walks and runs as their own legs would: the girls the ordinary way, and children in shorter, quicker steps.</summary>
        public static bool FitGaits = true;
        /// <summary>A foot turns and rests on the part of its sole that really touches, on a doorstep and a curb too.</summary>
        public static bool SurePivots = true;

        static StoryMoves() => Old(StoryShots.Argument("-storyOldMotion"));

        /// <summary>Goes back to how it was: "all", or any of feet, landings, heels, pivots, turns, steps, gaits, changes, arms, shoulders, hands and touch. Nothing turns everything on.</summary>
        public static void Old(string parts)
        {
            bool Now(string part) => parts == null || parts != "all" && Array.IndexOf(parts.Split(','), part) < 0;
            HeldFeet = Now("feet"); EasyTurns = Now("turns"); EvenSteps = Now("steps"); SoftChanges = Now("changes"); SteadyShoulders = Now("shoulders");
            SoftLandings = Now("landings"); RollingHeels = Now("heels"); CalmHands = Now("hands"); HeldThings = Now("touch");
            QuietArms = Now("arms"); FitGaits = Now("gaits"); SurePivots = Now("pivots");
        }
    }
}
