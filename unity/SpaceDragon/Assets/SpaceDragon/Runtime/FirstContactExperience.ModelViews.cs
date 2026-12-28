#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.FirstContact
{
    public sealed partial class FirstContactExperience
    {
        private sealed class ViewStore : IContactPreferenceStore
        {
            private readonly Dictionary<string, string> values = new Dictionary<string, string>();
            public bool HasKey(string key) => values.ContainsKey(key);
            public string Read(string key) => values.TryGetValue(key, out var value) ? value : "";
            public void Write(string key, string value) => values[key] = value;
            public void Flush() { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void PrepareModelViews()
        {
            var scene = NightShiftViews.Requested<FirstContactExperience>();
            if (scene == null) return;
            // Reduced motion opens on the live signal instead of playing the launch.
            scene.UseStorySlot(new ViewStore(), false, true, false, false, null);
            NightShiftViews.Schedule(scene, scene.gameplayCamera, () =>
            {
                scene.CheckReflectionReadiness();
                return scene.IsVisualReady && scene.home != null;
            }, scene.HouseViews);
        }

        private void HouseViews(NightShiftViews shots)
        {
            var room = home.transform;
            // Look past the standing player. Use the same centre points for the
            // mixed baseline batches and for the separately mounted trial pieces.
            var desk = new Vector3(-4, .75f, .96f);
            shots.Add("home.desk", "near", room, new Vector3(-5.22f, 1.54f, -1.08f), desk, 59);
            shots.Add("home.desk", "room", room, new Vector3(-1.82f, 1.45f, -1.14f), desk, 53);

            var sofa = new Vector3(-4.6f, .53f, -1.80f);
            shots.Add("home.sofa", "near", room, new Vector3(-5.80f, 1.39f, .28f), sofa, 53);
            shots.Add("home.sofa", "room", room, new Vector3(-1.36f, 1.51f, -.29f), sofa, 43);

            var screen = new Vector3(-7.23f, 1.12f, -.35f);
            shots.Add("home.tv", "near", room, new Vector3(-5.07f, 1.32f, -.63f), screen, 56);
            shots.Add("home.tv", "room", room, new Vector3(-3.97f, 1.51f, -.96f), screen, 44);

            shots.Add("home.shelves", "near", room, new Vector3(-6.29f, 1.43f, .27f),
                new Vector3(-6.05f, 1.27f, 2.75f), 56);
            shots.Add("home.shelves", "room", room, new Vector3(-4.98f, 2.07f, -2.45f),
                new Vector3(-4, 1.43f, 2.69f), 47);
        }
    }
}
#endif
