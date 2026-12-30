using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class CabinHardwareTests
    {
        [Test]
        public void SpareRackAndDriveFollowTheEncounterIncludingResetAndDamage()
        {
            var root = new GameObject("Hardware fixture");
            Transform Station(string name)
            {
                var post = new GameObject(name).transform;
                post.SetParent(root.transform, false);
                return post;
            }
            // Transform.Find treats slash characters in the part names as hierarchy separators.
            Transform Part(Transform parent, string name)
            {
                foreach (Transform child in parent)
                    if (child.name == name) return child;
                throw new AssertionException("Missing part " + name);
            }
            try
            {
                var hull = Station("Hull");
                var drive = Station("Drive");
                using var room = new CabinRoom(root.transform, false);
                room.Outfit(hull, drive);
                var state = new CabinState();
                state.Select(1);
                room.Indicate(state, false);

                var tool = hull.GetComponentInChildren<MeshFilter>();
                foreach (var part in hull.GetComponentsInChildren<MeshFilter>())
                    if (part.name == "Tripo / scale setter") tool = part;
                Assert.That(tool.name, Is.EqualTo("Tripo / scale setter"));
                var box = tool.GetComponent<Renderer>().bounds;
                Assert.That(box.max.x, Is.LessThan(-.66f));
                Assert.That(box.min.z + Mathf.Abs(CabinWalk.Location(1).x), Is.GreaterThanOrEqualTo(1.55f));

                Transform spare = Part(hull, "Hull / spare 0");
                float rest = spare.localPosition.z;
                state.Activate(0);
                room.Indicate(state, false);
                Assert.That(spare.localPosition.z, Is.LessThan(rest));
                Assert.That(state.Activate(3), Is.EqualTo(CabinResult.Wrong));
                room.Indicate(state, false);
                Assert.That(spare.localPosition.z, Is.EqualTo(rest));
                state.Activate(0);
                state.Activate(4);
                room.Indicate(state, false);
                Assert.That(spare.gameObject.activeSelf, Is.False);
                Assert.That(Part(hull, "Hull / spare 1").gameObject.activeSelf, Is.True);

                state.Select(5);
                var wheel = Part(drive, "Drive / lock 0");
                state.Activate(0);
                room.Indicate(state, false);
                Assert.That(wheel.up.x, Is.EqualTo(-.7071f).Within(.001f));
                Assert.That(state.Hit(), Is.True);
                room.Indicate(state, false);
                Assert.That(wheel.up.x, Is.EqualTo(-1f).Within(.001f));
                room.Indicate(state, true);
                Assert.That(wheel.up, Is.EqualTo(Vector3.up));
                Assert.That(state.Ring(0), Is.EqualTo(6));
                state.Reset();
                room.Indicate(state, false);
                Assert.That(spare.gameObject.activeSelf, Is.True);
                Assert.That(wheel.up.x, Is.EqualTo(-1f).Within(.001f));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
