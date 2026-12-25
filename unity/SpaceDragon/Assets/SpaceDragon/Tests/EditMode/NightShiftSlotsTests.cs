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
