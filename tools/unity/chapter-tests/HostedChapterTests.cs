using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    // Run the actual story and pilot with inert scene objects. This checks
    // event timing and the handoff, never the picture, mix or storage device.
    public class HostedChapterTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        static void Load(IEnumerator work)
        {
            while (work.MoveNext())
                if (work.Current is IEnumerator nested) Load(nested);
        }

        [Test]
        public void LeavingDuringTheFallRestoresAutomaticPhysics()
        {
            var night = new GameObject("Tower").AddComponent<StoryNight>();
            var initial = Physics.simulationMode;
            try
            {
                // The shim only names Script. Use another value to test restoration.
                Physics.simulationMode = (SimulationMode)123;
                typeof(StoryStage).GetMethod("BeginFall", Hidden).Invoke(night, null);
                Assert.That(Physics.simulationMode, Is.EqualTo(SimulationMode.Script));
                typeof(StoryStage).GetMethod("OnDestroy", Hidden).Invoke(night, null);
                Assert.That(Physics.simulationMode, Is.EqualTo((SimulationMode)123));
            }
            finally { Physics.simulationMode = initial; }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OpeningFinishesAfterTheFlightAndBedtime(bool record)
        {
            var save = new FirstContactProgress();
            var beats = new List<int>();
            bool done = false;
            var opening = new StoryOpening
            {
                Capture = record,
                EnterBeat = beat => { Assert.That(save.StartHumBeat(beat)); beats.Add(beat); },
                Pod = () => Assert.That(save.OpenHumPod()),
                Scan = () => Assert.That(save.StoreHumScan()),
                Map = () => { Assert.That(save.RevealHumMap()); Assert.That(save.OpeningComplete, Is.False); },
                Finish = () => { Assert.That(save.FinishHum()); done = true; }
            };
            var house = new GameObject("FirstContact.Environment");
            house.AddComponent<Light>().type = LightType.Directional;
            Scene.Roots.Clear();
            Scene.Roots.Add(house);
            OfflineFilm.Taking = record;
            OfflineFilm.Trouble = null;
            OfflineFilm.Marks = 0;
            PlayerPrefs.SetInt("SpaceDragon.Story.StoryNight.Beat", 9);
            var lens = new GameObject("Lens").AddComponent<Camera>();
            var stage = StoryStage.BeginHosted(lens, new GameObject("Hero").transform, opening);
            var type = typeof(StoryStage);
            var update = type.GetMethod("Update", Hidden);
            var initialMode = Physics.simulationMode;
            Physics.simulationMode = (SimulationMode)123;
            int frames = 0;
            try
            {
                Load((IEnumerator)type.GetMethod("Start", Hidden).Invoke(stage, null));
                float dt = record ? 1f / 60 : 1f / 30;
                int marks = 0;
                while (!done && OfflineFilm.Trouble == null && frames * dt < 480)
                {
                    Time.deltaTime = Time.unscaledDeltaTime = dt;
                    Time.time += dt;
                    Time.realtimeSinceStartup += dt;
                    Time.frameCount++;
                    update.Invoke(stage, null);
                    if (marks != OfflineFilm.Marks)
                    {
                        marks = OfflineFilm.Marks;
                        TestContext.WriteLine($"Marker {marks} at {frames}");
                    }
                    frames++;
                }
                TestContext.WriteLine($"{(record ? "film" : "idle")}: ended after {frames * dt:F1} s of game time");
                Assert.That(Physics.simulationMode, Is.EqualTo((SimulationMode)123));
                Assert.That(OfflineFilm.Trouble, Is.Null, $"beat {stage.CurrentBeat} at frame {frames}");
                Assert.That(done && save.OpeningComplete && save.PodRewardCount == 1);
                Assert.That(beats, Is.EqualTo(new[] {1,2,3,4,5,6,7,8,9,10}));
                Assert.That(OfflineFilm.Marks, Is.EqualTo(record ? 27 : 0));
                Assert.That(PlayerPrefs.GetInt("SpaceDragon.Story.StoryNight.Beat"), Is.EqualTo(9));
            }
            finally
            {
                OfflineFilm.Taking = false;
                OfflineFilm.MixStory = null;
                type.GetMethod("OnDestroy", Hidden).Invoke(stage, null);
                Physics.simulationMode = initialMode;
            }
        }
    }
}
