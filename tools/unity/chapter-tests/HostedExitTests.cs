using System.Collections;
using System.Reflection;
using UnityEngine;
using NUnit.Framework;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class HostedExitTests
    {
        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Exhaust(IEnumerator job) { while (job.MoveNext()) if (job.Current is IEnumerator child) Exhaust(child); }
        [TestCase(true, 1)]
        [TestCase(false, 0)]
        [TestCase(false, 8)]
        [TestCase(false, 9)]
        [TestCase(false, 10)]
        public void LeavingAnOpeningOrResumedChapterRestoresThePlayer(bool early, int from)
        {
            OfflineFilm.Taking = false;
            var house = new GameObject("FirstContact.Environment");
            house.AddComponent<Light>().type = LightType.Directional;
            Scene.Roots.Clear();
            Scene.Roots.Add(house);
            var lens = new GameObject("Lens").AddComponent<Camera>();
            int pods = 0, maps = 0, scans = 0, finishes = 0, last = -1;
            var opening = new StoryOpening
            {
                StartBeat = from,
                Rehearse = true,
                EnterBeat = b => last = b,
                Pod = () => pods++,
                Scan = () => scans++,
                Map = () => maps++,
                Finish = () => finishes++
            };
            // Sentinel values distinguish restoration from resetting a default.
            Physics.simulationMode = (SimulationMode)7;
            QualitySettings.skinWeights = (SkinWeights)6;
            QualitySettings.anisotropicFiltering = (AnisotropicFiltering)5;
            Application.runInBackground = false;
            var night = StoryStage.BeginHosted(lens, new GameObject("Hero").transform, opening);
            var type = typeof(StoryStage);
            Exhaust((IEnumerator)type.GetMethod("Start", Hidden).Invoke(night, null));
            var update = type.GetMethod("Update", Hidden);
            bool fell = false;
            int frame = 0;
            while (finishes == 0 && frame < 60 * 600)
            {
                Time.deltaTime = Time.unscaledDeltaTime = 1 / 20f;
                Time.time += Time.deltaTime;
                Time.realtimeSinceStartup += Time.deltaTime;
                Time.frameCount = ++frame;
                update.Invoke(night, null);
                if (frame == 1) Assert.That(lens.fieldOfView, Is.GreaterThan(25f));
                fell |= Physics.simulationMode == SimulationMode.Script;
                if (early && fell) break;
                if (last >= 2) Assert.That((int)Physics.simulationMode, Is.EqualTo(7));
            }
            Assert.That(fell, Is.EqualTo(from <= 1));
            Assert.That(finishes, Is.EqualTo(early ? 0 : 1));
            if (!early) Assert.That(last, Is.EqualTo(10));
            Assert.That(pods, Is.EqualTo(!early && from <= 7 ? 1 : 0));
            Assert.That(scans, Is.EqualTo(pods));
            Assert.That(maps, Is.EqualTo(scans));
            type.GetMethod("OnDestroy", Hidden).Invoke(night, null);
            Assert.That((int)Physics.simulationMode, Is.EqualTo(7));
            Assert.That((int)QualitySettings.skinWeights, Is.EqualTo(6));
            Assert.That((int)QualitySettings.anisotropicFiltering, Is.EqualTo(5));
            Assert.That(Application.runInBackground, Is.False);
        }
    }
}
