using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class NightShiftSlotsTests
    {
        private const string On = @"{""enabled"":true,""slots"":[
            {""name"":""home.sofa"",""version"":1},
            {""name"":""home.tv""},{""name"":""home.desk""},
            {""name"":""home.shelves""},{""name"":""traffic.suv""},{""name"":""dogfight.fighter""},
            {""name"":""traffic.sedan""},{""name"":""traffic.van""}]}";

#if UNITY_EDITOR
        [Test]
        public void NormalBuildUsesOnlyTheSelectedSlotAndRespectsTheKillSwitch()
        {
            var selected = new List<string>();
            NightShiftReview.ForScene(On, "home.", selected, false);
            Assert.That(selected, Is.EqualTo(new[] { "home.sofa" }));
            selected.Clear();
            NightShiftReview.ForScene(On.Replace("true", "false"), "home.", selected, false);
            Assert.That(selected, Is.Empty);
            NightShiftReview.ForScene(On, "traffic.", selected, false);
            Assert.That(selected, Is.Empty);
        }

        [TestCase("home.", 4)]
        [TestCase("traffic.", 3)]
        [TestCase("dogfight.", 1)]
        public void TrialSelectsOnlyThisSceneFromTheZeroList(string prefix, int count)
        {
            string original = On.Replace("true", "false").Replace(":1", ":0");
            var selected = new List<string>();
            var trial = NightShiftReview.ForScene(original, prefix, selected, true);
            Assert.That(selected.Count, Is.EqualTo(count));
            Assert.That(selected.TrueForAll(name => name.StartsWith(prefix, System.StringComparison.Ordinal)), Is.True);
            Assert.That(original, Does.Contain("\"enabled\":false"));
            Assert.That(trial, Does.Contain("\"enabled\":true"));
            Assert.That(trial.Split(new[] { "\"version\":1" }, System.StringSplitOptions.None).Length - 1,
                Is.EqualTo(count));
        }

        [Test]
        public void TrialRejectsDuplicateNamesAndProtectedTargets()
        {
            var selected = new List<string>();
            Assert.That(NightShiftReview.ForScene(On.Replace("home.tv", "home.sofa"), "home.", selected, true), Is.Null);
            Assert.That(NightShiftReview.ForScene(On.Replace("home.tv", "home.family"), "home.", selected, true), Is.Null);
            Assert.That(NightShiftReview.ForScene(On, "dragon.", selected, true), Is.Null);
            Assert.That(selected, Is.Empty);
        }

        [Test]
        public void SceneResolverFallsBackWhenThePrefabIsMissingOrUnverified()
        {
            var parent = new GameObject("Furniture");
            try
            {
                var original = GameObject.CreatePrimitive(PrimitiveType.Cube);
                original.transform.SetParent(parent.transform, false);
                original.transform.position = new Vector3(-4.6f, .4f, -1.8f);
                var location = original.transform.position;
                var renderer = original.GetComponent<MeshRenderer>();
                var resolver = parent.AddComponent<NightShiftModels>();
                resolver.Configure(On, new GameObject[0]);
                Assert.That(resolver.Apply("home.sofa", parent.transform, Vector3.zero, 0, new[] { renderer }), Is.Null);
                Assert.That(original.transform.parent, Is.EqualTo(parent.transform));
                var invalid = new GameObject("home.sofa.v1");
                invalid.transform.SetParent(parent.transform, false);
                resolver.Configure(On, new[] { invalid });
                var result = resolver.Apply("home.sofa", parent.transform, new Vector3(-4.6f, .087f, -1.804f),
                    0, new[] { renderer });
                Assert.That(result, Is.Null);
                Assert.That(renderer.enabled, Is.True);
                Assert.That(original.name, Is.EqualTo("home.sofa.v0"));
                Assert.That(original.transform.parent.name, Is.EqualTo("home.sofa"));
                Assert.That(Vector3.Distance(original.transform.position, location), Is.LessThan(.00001f));
            }
            finally { Object.DestroyImmediate(parent); }
        }

#endif
        [TestCase("off", false)]
        [TestCase("zero", false)]
        [TestCase("protected", false)]
        [TestCase("missing", true)]
        [TestCase("broken", true)]
        [TestCase("mixed", false)]
        public void PreservesVersionZero(string scenario, bool shouldResolve)
        {
            var anchor = new GameObject("Preview anchor");
            try
            {
                var original = GameObject.CreatePrimitive(PrimitiveType.Cube);
                original.name = scenario == "mixed" ? "Workstation and lounge" : "home.sofa.v0";
                original.transform.SetParent(anchor.transform, false);
                var visual = original.GetComponent<Renderer>();
                var collider = original.GetComponent<Collider>();
                var manifest = scenario == "off" ? On.Replace("true", "false") :
                               scenario == "zero" ? On.Replace(":1", ":0") : On;
                string slot = scenario == "protected" ? "dragon" : "home.sofa";
                NightShiftSlots.Swap current = null;
                bool lookedUp = false;
                bool applied = NightShiftSlots.TryApply(manifest, slot, anchor.transform,
                    new[] { visual }, (name, version) =>
                    {
                        lookedUp = true;
                        return scenario == "broken" ? original : null;
                    }, ref current);
                Assert.That(lookedUp, Is.EqualTo(shouldResolve));
                Assert.That(applied, Is.False);
                Assert.That(current, Is.Null);
                Assert.That(visual.enabled, Is.True);
                Assert.That(collider.enabled, Is.True);
                Assert.That(original.activeSelf, Is.True);
                Assert.That(anchor.transform.childCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(anchor);
            }
        }
    }
}
