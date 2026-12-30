#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    public sealed partial class FirstContactExperience
    {
        // Walk the upper floor in the game's cutaway before the chapter takes
        // over. Live movement, collisions and the stairs action all run here.
        IEnumerator FromBedroom()
        {
            if (!StoryNight.Wanted || planData == null || home == null)
            {
                OfflineFilm.Fail("Missing the home walk or chapter");
                yield break;
            }
            BeginWalk(fromBedroom: true);
            int bedroom = Array.FindIndex(planData.floors[1].rooms, room => room.name == "Girls bedroom");
            if (walk == null || !walk.VisitStairs() || !walk.ChangeFloor() || !walk.VisitRoom(bedroom))
            {
                OfflineFilm.Fail("Bedroom unavailable");
                yield break;
            }
            var ambience = StoryNight.Bedroom(transform);
            const float dt = 1f / 60;
            TickWalk(default, dt);
            yield return null;
            OfflineFilm.Begin();
            OfflineFilm.Mark("bedroom");
            for (int i = 0; i < 90; i++)
            {
                TickWalk(new Controls { look = new Vector2(.12f, -.08f) }, dt);
                ambience(dt);
                yield return null;
            }
            foreach (Vector2 point in new[] {
                // Out of the girls' room at the top of the stairs, down, then over to the TV.
                new Vector2(8, 32), new Vector2(13.4f, 31.75f),
                // Pass the chaise along the banister, then turn into the aisle facing the TV.
                new Vector2(15.5f, 36), new Vector2(15.5f, 33),
                new Vector2(23.7f, 33), new Vector2(23.7f, 29) })
            {
                for (int i = 0; i < 160; ++i)
                {
                    Vector2 remaining = point - new Vector2(walk.Feet.x, walk.Feet.d);
                    if (remaining.sqrMagnitude < .025f * .025f) break;
                    var direction = Quaternion.Euler(0, -walkYaw, 0) * new Vector3(remaining.x, 0, -remaining.y).normalized;
                    float amount = Mathf.Min(1, remaining.magnitude / (6.9f * dt));
                    TickWalk(new Controls { movement = new Vector2(direction.x, direction.z) * amount }, dt);
                    ambience(dt);
                    yield return null;
                }
                if (Vector2.Distance(point, new Vector2(walk.Feet.x, walk.Feet.d)) > .025f)
                {
                    OfflineFilm.Fail("Missed a waypoint on the house walk");
                    yield break;
                }
                if (walk.Level == 1 && walk.OnStairs)
                {
                    TickWalk(new Controls { interact = true }, dt);
                    if (walk.Level != 0) { OfflineFilm.Fail("Stairs unavailable"); yield break; }
                    OfflineFilm.Mark("downstairs");
                    ambience(dt);
                    yield return null;
                }
            }
            if (walk.Level != 0 || walk.Room != "Theater room") { OfflineFilm.Fail("Missed the theater room"); yield break; }
            for (int i = 0; i < 36; ++i) { ambience(dt); yield return null; }
            OfflineFilm.Pause();
            EndWalk(false);
            StoryNight.Begin(gameplayCamera, player.transform);
        }
    }
}
#endif
