#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using SpaceDragon.FirstContact;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void PrepareModelViews()
        {
            var scene = NightShiftViews.Requested<DogfightEncounter>();
            if (scene == null) return;
            NightShiftViews.Schedule(scene, scene.gameCamera, () => scene.initialized, scene.FighterViews);
        }

        private void FighterViews(NightShiftViews shots)
        {
            GetComponent<DogfightHud>().enabled = false;
            var fighter = enemies.Find(e => e.Combat.Role == EnemyRole.Fighter && !e.Dead);
            if (fighter == null) throw new InvalidOperationException("No fighter in the opening wave.");
            var body = fighter.Visual;
            // Visual is already tripled. Express camera distance in world metres
            // using its unscaled basis. Nose is -Z for both hulls.
            void View(string angle, Vector3 offset, float fov) =>
                shots.Add("dogfight.fighter", angle, body, body.position + body.rotation * offset,
                    body.position, fov, fighter.Id);
            View("near", new Vector3(5.3f, 4.2f, -10.2f), 40);
            View("rear", new Vector3(-7.0f, 5.5f, 12.5f), 38);
            View("orbit", new Vector3(-10, 7.5f, -19), 40);
        }
    }
}
#endif
