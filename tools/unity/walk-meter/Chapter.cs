using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    /// <summary>
    /// Chapter one, played by itself: the real scenes, the real recordings and the real places, a
    /// frame at a time. Nobody touches a button, so every wait ends the way it does for a child
    /// who only watches.
    /// </summary>
    internal sealed class Chapter
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private readonly StoryStage night;
        private readonly MethodInfo update;
        private readonly MethodInfo ground;
        private readonly FieldInfo beat, clock, step, over, shot, blend, cover, raised;
        public readonly StoryMotion motion;
        public readonly StoryRig[] family;
        public static readonly string[] Bodies = { "paul.sdm", "maria.sdm", "luke.sdm", "luna.sdm", "luna.sdm" };
        public Transform Lens { get; }

        /// <summary>With `film`, the chapter plays the take it records on Windows, which presses its own buttons.</summary>
        public Chapter(int from = 0, bool film = false)
        {
            OfflineFilm.Taking = film; OfflineFilm.Done = false; OfflineFilm.Trouble = null; OfflineFilm.Marks = 0;
            var house = new GameObject("FirstContact.Environment");
            house.AddComponent<Light>().type = LightType.Directional;
            Scene.Roots.Clear(); Scene.Roots.Add(house);
            var mirror = new GameObject("HomeNight.rotated-sky-reflection"); mirror.AddComponent<ReflectionProbe>(); Scene.Roots.Add(mirror);
            PlayerPrefs.DeleteAll(); PlayerPrefs.SetInt("SpaceDragon.Story.StoryNight.Beat", from);
            var lens = new GameObject("Lens").AddComponent<Camera>(); Lens = lens.transform;
            StoryStage.Begin(lens, new GameObject("Hero").transform);
            night = GameObject.Last.GetComponent<StoryStage>();
            var stage = typeof(StoryStage);
            update = stage.GetMethod("Update", Hidden);
            beat = stage.GetField("beat", Hidden); clock = stage.GetField("clock", Hidden); step = stage.GetField("step", Hidden); over = stage.GetField("handedOn", Hidden);
            shot = stage.GetField("shot", Hidden); blend = stage.GetField("blend", Hidden); cover = stage.GetField("cover", Hidden); raised = stage.GetField("raised", Hidden);
            ground = night.GetType().GetMethod("Floor", Hidden);
            Finish((IEnumerator)stage.GetMethod("Start", Hidden).Invoke(night, null));
            if (!film) stage.GetField("auto", Hidden).SetValue(night, true);
            var cast = (StoryCast)stage.GetField("cast", Hidden).GetValue(night); family = cast.all; motion = cast.motion;
        }

        private static void Finish(IEnumerator work) { while (work.MoveNext()) if (work.Current is IEnumerator inner) Finish(inner); }

        /// <summary>The chapter itself, for a test that reads what it says.</summary>
        public StoryStage Stage => night;
        public int Beat => (int)beat.GetValue(night);
        public string Scene_ => Beat < 0 ? "Title" : ((Func<IEnumerator>[])typeof(StoryStage).GetProperty("Scenes", Hidden).GetValue(night))[Beat].Method.Name;
        public double Clock => (double)clock.GetValue(night);
        /// <summary>How much story time the last frame covered. Slow motion makes it shorter than the frame.</summary>
        public float Step => (float)step.GetValue(night);
        public bool Over => (bool)over.GetValue(night);

        /// <summary>The camera just cut, or the screen is covered, so nobody would see a jump.</summary>
        public bool Unseen { get; private set; }
        private object lastShot;

        /// <summary>How high the ground is under this place, for someone the scene may have raised.</summary>
        public float Floor(StoryRig who, Vector3 at)
        {
            ((Dictionary<StoryRig, float>)raised.GetValue(night)).TryGetValue(who, out float up);
            return (float)ground.Invoke(night, new object[] { at.x, at.z }) + up;
        }

        /// <summary>How high the ground is here, before anyone is raised.</summary>
        public float Ground(Vector3 at) => (float)ground.Invoke(night, new object[] { at.x, at.z });

        /// <summary>One frame of this length.</summary>
        public void Frame(float seconds)
        {
            Time.deltaTime = Time.unscaledDeltaTime = seconds; Time.time += seconds; Time.realtimeSinceStartup += seconds; Time.frameCount++;
            try { update.Invoke(night, null); }
            catch (TargetInvocationException trouble) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(trouble.InnerException).Throw(); }
            object now = shot.GetValue(night);
            Unseen = now != lastShot && (float)blend.GetValue(night) >= 1 || (float)cover.GetValue(night) > .98f;
            lastShot = now;
        }
    }
}
