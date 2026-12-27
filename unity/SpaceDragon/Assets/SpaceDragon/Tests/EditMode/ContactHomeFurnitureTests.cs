using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    public sealed class ContactHomeFurnitureTests
    {
        private ContactHome home;
        private const string Desk = @"{""enabled"":true,""slots"":[
            {""name"":""home.sofa""},{""name"":""home.tv""},{""name"":""home.desk"",""version"":1},
            {""name"":""home.shelves""},{""name"":""traffic.suv""},{""name"":""dogfight.fighter""},
            {""name"":""traffic.sedan""},{""name"":""traffic.van""}]}";

        [SetUp]
        public void SetUp() => home = new GameObject("Room").AddComponent<ContactHome>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(home.gameObject);

        private GameObject Part(string name)
        {
            var part = new GameObject(name);
            part.transform.SetParent(home.transform, false);
            part.AddComponent<MeshRenderer>();
            return part;
        }

        [TestCase("home.sofa", -4.6f, .087f, -1.804f, 0f, 2.842f, 1.17f, 1.132f)]
        [TestCase("home.tv", -7.2315f, .08f, -.35f, 90f, 1.837f, 2.0495f, .312f)]
        [TestCase("home.desk", -4f, .08f, 1f, 180f, 2.6f, 1.72f, 1.1f)]
        [TestCase("home.shelves", -6.05f, .08f, 2.75175f, 180f, 1.424f, 2.375f, .2785f)]
        [TestCase("home.shelves", -1.95f, .08f, 2.75175f, 180f, 1.424f, 2.375f, .2785f)]
        public void AnchorKeepsOriginalPoseAndFitsReviewLens(string slot, float x, float y, float z, float yaw,
            float width, float height, float depth)
        {
            var original = Part(slot + ".v0");
            var position = slot == "home.tv" ? new Vector3(0, 0, -.35f) : Vector3.zero;
            original.transform.localPosition = position;
            var wall = Part("North wall");
            var anchor = home.AnchorFurniture(slot, original, slot == "home.shelves" ? wall.transform : null,
                second: slot == "home.shelves" && x == -1.95f).transform;
            Assert.That(anchor.localPosition, Is.EqualTo(new Vector3(x, y, z)));
            Assert.That(Quaternion.Angle(anchor.rotation, Quaternion.Euler(0, yaw, 0)), Is.LessThan(.1f));
            Assert.That(original.transform.parent, Is.SameAs(anchor));
            Assert.That(Vector3.Distance(original.transform.position, position), Is.LessThan(.0001f));
            Assert.That(Quaternion.Angle(original.transform.rotation, Quaternion.identity), Is.LessThan(.1f));
            wall.SetActive(false);
            Assert.That(original.activeInHierarchy, Is.EqualTo(slot != "home.shelves"));

            Assert.That(ContactHome.TryFurnitureView(slot, out var eye, out var target), Is.True);
            var camera = new GameObject("Furniture view").AddComponent<Camera>();
            camera.transform.SetParent(home.transform, false);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            camera.enabled = false;
            camera.fieldOfView = 45.8366f;
            camera.aspect = 16f / 9;
            foreach (float sx in new[] { -.5f, .5f })
            foreach (float sy in new[] { 0f, 1f })
            foreach (float sz in new[] { -.5f, .5f })
            {
                var world = anchor.TransformPoint(new Vector3(width * sx, height * sy, depth * sz));
                var point = camera.WorldToViewportPoint(world);
                Assert.That(point.z, Is.GreaterThan(camera.nearClipPlane));
                Assert.That(point.x, Is.InRange(.03f, .97f));
                Assert.That(point.y, Is.InRange(.03f, .97f));
            }
        }

        [Test]
        public void MissingOrDisabledDeskLeavesSignalAndProxyAlone()
        {
            var desk = Part("home.desk.v0");
            var screen = Part("Workstation signal").GetComponent<Renderer>();
            var collider = home.gameObject.AddComponent<BoxCollider>();
            var anchor = home.AnchorFurniture("home.desk", desk);
            int lookups = 0;
            GameObject Missing(string slot, int version) { lookups++; return null; }
            Assert.That(home.TryReviewFurniture("home.desk", Desk.Replace("true", "false"), Missing), Is.False);
            Assert.That(home.TryReviewFurniture("dragon", Desk, Missing), Is.False);
            Assert.That(lookups, Is.Zero);
            Assert.That(home.TryReviewFurniture("home.desk", Desk, Missing), Is.False);
            Assert.That(lookups, Is.EqualTo(1));
            Assert.That(anchor.transform.childCount, Is.EqualTo(1));
            Assert.That(desk.GetComponent<Renderer>().enabled, Is.True);
            Assert.That(screen.transform.parent, Is.SameAs(home.transform));
            Assert.That(screen.enabled, Is.True);
            Assert.That(collider.enabled, Is.True);
            Assert.That(ContactHome.TryFurnitureView("dragon", out _, out _), Is.False);
        }
    }
}
