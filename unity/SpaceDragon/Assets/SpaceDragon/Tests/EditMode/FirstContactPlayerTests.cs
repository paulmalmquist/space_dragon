using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.FirstContact.Tests
{
    // These exercise the actual physics sweep in the Unity Editor. The external
    // C# reference build checks their syntax only.
    public sealed class FirstContactPlayerTests
    {
        private GameObject root;
        private CharacterController actor;
        private Camera camera;
        private Transform pod;
        private FirstContactPlayer movement;

        private GameObject Child(string name, Vector3 position)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root.transform, false);
            obj.transform.localPosition = position;
            return obj;
        }

        [SetUp]
        public void Setup()
        {
            root = new GameObject("First Contact shoulder fixture");
            root.transform.position = new Vector3(1500, 0, 1500);
            foreach (float z in new[] { -1f, 1f })
                Child("Jamb", new Vector3(-.5f, 1.3f, z)).AddComponent<BoxCollider>().size = new Vector3(.22f, 2.6f, .15f);
            Child("Header", new Vector3(-.5f, 2.65f, 0)).AddComponent<BoxCollider>().size = new Vector3(.25f, .18f, 2.15f);
            pod = Child("Pod", new Vector3(3.5f, -.09f, 0)).transform;
            actor = Child("Actor", new Vector3(-4, .1f, 0)).AddComponent<CharacterController>();
            actor.height = 1.8f;
            actor.radius = .25f;
            actor.center = new Vector3(0, .9f, 0);
            actor.transform.rotation = Quaternion.Euler(0, 90, 0);
            camera = Child("Lens", Vector3.zero).AddComponent<Camera>();
            camera.fieldOfView = 45.8366f;
            camera.aspect = 16f / 9;
            camera.enabled = false;
            Physics.SyncTransforms();
            movement = new FirstContactPlayer(actor, camera, pod);
        }

        [TearDown]
        public void Teardown() => Object.DestroyImmediate(root);

        [TestCase(0f)]
        [TestCase(-.60f)]
        public void CrossingTheDoorPreservesCameraDistanceAndLensClearance(float lateral)
        {
            // Sample the camera at controlled poses. Input-driven route and
            // return-leg checks live in the browser movement suite.
            for (int i = 0; i < 125; i++)
            {
                actor.transform.localPosition = new Vector3(-4 + i * .05f, .1f, lateral);
                Physics.SyncTransforms();
                movement.UpdateCamera(1f / 60f, i == 0);
                var eye = camera.transform.position;
                Assert.That(actor.transform.position.x - eye.x, Is.GreaterThan(2.4f));
                Assert.That(Physics.CheckSphere(eye, .10f, ~0, QueryTriggerInteraction.Ignore), Is.False);
                var beacon = camera.WorldToViewportPoint(pod.position + Vector3.up * 1.05f);
                Assert.That(beacon.z, Is.GreaterThan(0));
                Assert.That(beacon.x, Is.InRange(.22f, .78f));
                Assert.That(beacon.y, Is.InRange(.15f, .86f));
            }
        }

        [Test]
        public void TurnHomeStartsFromTheScannerView()
        {
            actor.transform.localPosition = new Vector3(1.65f, -.03f, 0);
            Physics.SyncTransforms();
            movement.UpdateCamera(0, true);
            var eye = root.transform.position + new Vector3(.1f, 1.96f, -2.15f);
            var aim = Quaternion.LookRotation(pod.position + Vector3.up * 2.05f - eye);
            camera.transform.SetPositionAndRotation(eye, aim);
            movement.FaceObjective(root.transform.position + Vector3.left * 4);
            movement.UpdateCamera(0);
            Assert.That(Vector3.Distance(eye, camera.transform.position), Is.LessThan(.002f));
            Assert.That(Quaternion.Angle(aim, camera.transform.rotation), Is.LessThan(.1f));
            for (int i = 0; i < 45; i++) movement.UpdateCamera(1f / 60f);
            Assert.That(camera.transform.forward.x, Is.LessThan(-.9f));
        }

        [Test]
        public void FacingHomeClearsTheLidAndRestoresDistanceWithoutAJump()
        {
            actor.transform.localPosition = new Vector3(1.65f, -.03f, -.12f);
            Physics.SyncTransforms();
            movement.FaceObjective(root.transform.position + new Vector3(-4, 0, 0));
            movement.UpdateCamera(0, true);
            Assert.That(camera.transform.localPosition.x, Is.LessThan(2.40f));
            Assert.That(camera.transform.forward.x, Is.LessThan(-.9f));
            var previous = camera.transform.position;
            for (int i = 0; i < 100; i++)
            {
                actor.transform.localPosition += Vector3.left * .035f;
                Physics.SyncTransforms();
                movement.UpdateCamera(1f / 60f);
                Assert.That(Vector3.Distance(camera.transform.position, previous), Is.LessThan(.11f));
                previous = camera.transform.position;
            }
            Assert.That(camera.transform.position.x - actor.transform.position.x, Is.GreaterThan(2.4f));
        }
    }
}
