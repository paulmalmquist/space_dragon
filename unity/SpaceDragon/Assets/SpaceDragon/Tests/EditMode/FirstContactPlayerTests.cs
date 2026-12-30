using System.Reflection;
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

        [TestCase(.98f, 1.27f, 0f)]
        [TestCase(.82f, .96f, .36f)]
        public void FollowViewShowsTheWholeChildAtRest(float pivot, float height, float spacing)
        {
            movement.FollowHeight = pivot;
            movement.UpdateCamera(0, true);
            foreach (float side in new[] { -spacing, spacing })
            foreach (float y in new[] { 0, height })
            {
                var point = actor.transform.TransformPoint(side, y, 0);
                var visible = camera.WorldToViewportPoint(point);
                Assert.That(visible.z, Is.Positive);
                Assert.That(visible.x, Is.InRange(.03f, .97f));
                Assert.That(visible.y, Is.InRange(.03f, .97f));
            }
        }

        [Test]
        public void RoomAndSchoolFollowTheControllerWithTheCorrectCast()
        {
            // Exercise the committed scene's fallback path without loading a save.
            var capsule = Child("Capsule avatar (provisional)", Vector3.zero);
            capsule.transform.SetParent(actor.transform, false);
            var scene = root.AddComponent<FirstContactExperience>();
            scene.Configure(actor, pod, null, camera);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo Field(string name) => typeof(FirstContactExperience).GetField(name, flags);
            Field("movement").SetValue(scene, movement);
            Field("home").SetValue(scene, root.AddComponent<ContactHome>());
            var room = FirstContactProgress.Restore(new FirstContactCheckpoint());
            Field("progress").SetValue(scene, room);
            var present = typeof(FirstContactExperience).GetMethod("PresentWalkers", flags);
            void Step() => present.Invoke(scene, new object[] { 1f / 60 });
            try
            {
                typeof(FirstContactExperience).GetMethod("DressWalkers", flags).Invoke(scene, null);
                Step();
                Assert.That(capsule.activeSelf, Is.False);
                var luke = actor.transform.Find("Family.Luke");
                Assert.That(luke.gameObject.activeInHierarchy, Is.True);
                var leg = System.Array.Find(luke.GetComponentsInChildren<Transform>(), t => t.name == "Bip01 L Calf");
                var rest = leg.localRotation;
                float swing = 0;
                for (int i = 0; i < 36; i++)
                {
                    actor.transform.position += Vector3.right * .035f;
                    var at = actor.transform.position;
                    Step();
                    Assert.That(actor.transform.position, Is.EqualTo(at));
                    swing = Mathf.Max(swing, Quaternion.Angle(rest, leg.localRotation));
                }
                Assert.That(swing, Is.GreaterThan(10f), "The running pose must reach the shared legs.");

                var school = FirstContactProgress.Restore(new FirstContactCheckpoint {
                    podOpened = true, podRewardCount = 1, scanStored = true, mapOnline = true,
                    blocksStage = (int)BlocksStage.Scan, fittedShapes = FirstContactProgress.AllShapes
                });
                Field("progress").SetValue(scene, school);
                actor.transform.position = ContactHome.SchoolTarget(BlocksStage.Scan) + Vector3.up * 1.89f;
                Step();
                var lyla = actor.transform.Find("Family.Lyla");
                var luna = actor.transform.Find("Family.Luna");
                Assert.That(luke.gameObject.activeSelf, Is.False);
                Assert.That(lyla.gameObject.activeInHierarchy && luna.gameObject.activeInHierarchy, Is.True);
                Assert.That(lyla.position.y - luna.position.y, Is.GreaterThan(1.5f), "Only Lyla rides the ramp.");
                Assert.That(school.Stage, Is.EqualTo(BlocksStage.Scan));
                Field("progress").SetValue(scene, room);
                Step();
                Assert.That(luke.gameObject.activeSelf, Is.True);
                Assert.That(lyla.gameObject.activeSelf || luna.gameObject.activeSelf, Is.False);
            }
            finally
            {
                // Runtime disposal queues destruction for the end of a frame.
                // This fixture has no frame. Release only these actors' owned assets.
                foreach (string name in new[] { "luke", "lyla", "luna" })
                {
                    var walker = Field(name).GetValue(scene);
                    if (walker == null) continue;
                    Field(name).SetValue(scene, null);
                    var model = walker.GetType().GetField("actor", flags).GetValue(walker);
                    var owned = (System.Collections.Generic.List<Object>)model.GetType().GetField("owned", flags).GetValue(model);
                    foreach (var asset in owned) if (asset) Object.DestroyImmediate(asset);
                }
            }
        }

        // Exercise the real save and focus callbacks without installing the
        // generated house, opening a family slot or running a Windows player.
        private FirstContactExperience DayTwo(FirstContactProgress progress, FirstContactProgressTests.MemoryStore store)
        {
            actor.transform.position = new Vector3(-4, .1f, 0);
            var scene = root.AddComponent<FirstContactExperience>();
            scene.Configure(actor, pod, null, camera);
            scene.UseStorySlot(store, false, false, false, false, null);
            var storage = new FirstContactStorage(store);
            storage.Load();
            void Set(string name, object value) => typeof(FirstContactExperience)
                .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(scene, value);
            Set("storage", storage);
            Set("progress", progress);
            Set("movement", movement);
            Set("metrics", new FirstContactMetrics());
            Set("initialized", true);
            progress.SkipReveal();
            Assert.That(scene.FlushStory(), Is.True);
            return scene;
        }

        private sealed class NightStore : IWorkerContactStore
        {
            public string Data;
            public int Thread;
            public bool Fail;
            public bool HasKey(string key) => Data != null;
            public string Read(string key) => Data;
            public void Write(string key, string value)
            {
                Thread = System.Threading.Thread.CurrentThread.ManagedThreadId;
                if (Fail) throw new System.IO.IOException("Synthetic write failure");
                Data = value;
            }
            public void Flush() { }
        }

        private FirstContactExperience Night(NightStore store, out FirstContactProgress progress)
        {
            var scene = root.AddComponent<FirstContactExperience>();
            scene.UseStorySlot(store, false, false, true, false, null);
            var storage = new FirstContactStorage(store);
            var old = storage.Load();
            progress = FirstContactProgress.Restore(old);
            void Set(string name, object value) => typeof(FirstContactExperience)
                .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(scene, value);
            Set("storage", storage);
            Set("progress", progress);
            typeof(FirstContactExperience).GetProperty("StoryCheckpoint")
                .SetValue(scene, FirstContactProgress.Restore(old));
            return scene;
        }

        private static void Record(FirstContactExperience scene, bool changed)
        {
            Assert.That(changed, Is.True);
            typeof(FirstContactExperience).GetMethod("RecordNight", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(scene, new object[] { changed });
        }

        [Test]
        public void NightCheckpointsStayOrderedAndFlushJoinsBeforePublishing()
        {
            var store = new NightStore();
            var scene = Night(store, out var progress);
            Record(scene, progress.StartHumBeat(1));
            Assert.That(scene.StoryCheckpoint.HumBeat, Is.Zero);
            Record(scene, progress.StartHumBeat(2));
            Assert.That(scene.StoryCheckpoint.HumBeat, Is.EqualTo(1));
            Assert.That(scene.FlushStory(), Is.True);
            Assert.That(store.Thread, Is.Not.EqualTo(System.Threading.Thread.CurrentThread.ManagedThreadId));
            Assert.That(scene.StoryCheckpoint.HumBeat, Is.EqualTo(2));
            Assert.That(new FirstContactStorage(store).Load().humBeat, Is.EqualTo(2));
        }

        [Test]
        public void FailedNightWritePreservesPriorMilestoneAndRetries()
        {
            var store = new NightStore { Fail = true };
            var scene = Night(store, out var progress);
            Record(scene, progress.StartHumBeat(1));
            Assert.That(scene.FlushStory(), Is.False);
            Assert.That(scene.StoryWritePending, Is.True);
            Assert.That(scene.StoryCheckpoint.HumBeat, Is.Zero);
            store.Fail = false;
            Assert.That(scene.FlushStory(), Is.True);
            Assert.That(scene.StoryWritePending, Is.False);
            Assert.That(scene.StoryCheckpoint.HumBeat, Is.EqualTo(1));
        }

        [Test]
        public void NightWriteNeverOverwritesAnotherSessionsSave()
        {
            var store = new NightStore();
            var scene = Night(store, out var progress);
            store.Data = "External change";
            Record(scene, progress.StartHumBeat(1));
            Assert.That(scene.FlushStory(), Is.False);
            Assert.That(scene.StorySaveBlocked, Is.True);
            Assert.That(store.Data, Is.EqualTo("External change"));
        }

        [Test]
        public void FailedFinalInstallationRequestsRetryWithoutPublishingTheReward()
        {
            var store = new FirstContactProgressTests.MemoryStore();
            var state = FirstContactProgress.Restore(new FirstContactCheckpoint
            {
                humBeat = FirstContactProgress.Finished, podOpened = true, podRewardCount = 1,
                scanStored = true, mapOnline = true, blocksStage = (int)BlocksStage.Install,
                fittedShapes = FirstContactProgress.AllShapes
            });
            var scene = DayTwo(state, store);
            Assert.That(state.TryMissionAction(BlocksStage.Install, true), Is.True);
            store.FailWrites = true;
            Assert.That(scene.FlushStory(), Is.False);
            Assert.That(scene.StoryWritePending, Is.True);
            Assert.That(scene.StoryCheckpoint.InstallCount, Is.Zero);
            store.FailWrites = false;
            Assert.That(scene.FlushStory(), Is.True);
            Assert.That(scene.StoryWritePending, Is.False);
            Assert.That(scene.StoryCheckpoint.InstallCount, Is.EqualTo(1));
            Assert.That(new FirstContactStorage(store).Load().blocksStage, Is.EqualTo((int)BlocksStage.Complete));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FocusAndSuspensionLeaveOnlyTheDisposableDayTwoMapRunning(bool rehearsal)
        {
            var store = new FirstContactProgressTests.MemoryStore();
            var state = FirstContactProgress.Restore(new FirstContactCheckpoint
            {
                humBeat = FirstContactProgress.Finished, podOpened = true, podRewardCount = 1,
                scanStored = true, mapOnline = true
            });
            var scene = DayTwo(state, store);
            // The host sets this flag only after validating Windows rehearsal arguments.
            typeof(FirstContactExperience).GetProperty(nameof(scene.StoryRehearsing)).SetValue(scene, rehearsal);
            int before = store.Writes;
            // EditMode has no running MonoBehaviour loop. Exercise the callbacks
            // directly so SendMessage does not assert ShouldRunBehaviour().
            const BindingFlags callback = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(FirstContactExperience).GetMethod("OnApplicationFocus", callback).Invoke(scene, new object[] { false });
            typeof(FirstContactExperience).GetMethod("OnApplicationPause", callback).Invoke(scene, new object[] { true });
            Assert.That(state.Paused, Is.EqualTo(!rehearsal));
            Assert.That(store.Writes, Is.EqualTo(before + (rehearsal ? 0 : 1)));
        }

        [TestCase(0f)]
        [TestCase(-.60f)]
        public void CrossingTheDoorPreservesCameraDistanceAndLensClearance(float lateral)
        {
            movement = new FirstContactPlayer(actor, camera, pod, smoothMotion: true);
            movement.UpdateCamera(0, true);
            var eye = camera.transform.position;
            actor.transform.position += Vector3.right * .12f;
            movement.UpdateCamera(1f / 60);
            Assert.That(camera.transform.position, Is.EqualTo(eye));
            movement.LateUpdate();
            Assert.That(camera.transform.position.x, Is.InRange(eye.x + .001f, eye.x + .119f));
            for (int i = 0; i < 30; ++i)
            {
                float prior = camera.transform.position.x;
                movement.UpdateCamera(1f / 60);
                movement.LateUpdate();
                Assert.That(camera.transform.position.x, Is.InRange(prior - .001f, eye.x + .121f));
            }
            Assert.That(camera.transform.position.x, Is.EqualTo(eye.x + .12f).Within(.001f));
            movement.UpdateCamera(1f / 60);
            actor.transform.position += Vector3.right;
            movement.UpdateCamera(0, true);
            var cut = camera.transform.position;
            movement.LateUpdate();
            Assert.That(camera.transform.position, Is.EqualTo(cut));
            Assert.That(cut.x, Is.EqualTo(eye.x + 1.12f).Within(.001f));
            movement.ReducedMotion = true;
            actor.transform.position += Vector3.right * .05f;
            movement.UpdateCamera(1f / 60);
            Assert.That(camera.transform.position.x, Is.EqualTo(cut.x + .05f).Within(.001f));
        }

        [TestCase(0f, false)]
        [TestCase(-.60f, false)]
        [TestCase(0f, true)]
        [TestCase(-.60f, true)]
        public void CrossingTheDoorPreservesCameraDistanceAndLensClearance(float lateral, bool smooth)
        {
            movement = new FirstContactPlayer(actor, camera, pod, smoothMotion: smooth);
            // Sample the camera at controlled poses. Input-driven route and
            // return-leg checks live in the browser movement suite.
            for (int i = 0; i < 125; i++)
            {
                actor.transform.localPosition = new Vector3(-4 + i * .05f, .1f, lateral);
                Physics.SyncTransforms();
                movement.UpdateCamera(1f / 60f, i == 0);
                movement.LateUpdate();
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
        public void LandingMovesTheVisualOnlyAndReturnsExactlyToRest()
        {
            var art = Child("Imported mesh branch", Vector3.zero);
            art.transform.SetParent(pod, false);
            art.transform.localPosition = new Vector3(.2f, .3f, .4f);
            art.AddComponent<MeshRenderer>();
            var rest = art.transform.localPosition;
            var collision = Child("Pod collision proxy", Vector3.zero);
            collision.transform.SetParent(pod, false);
            collision.AddComponent<BoxCollider>();
            var at = pod.position;
            var presentation = new PodPresentation(pod, null, null, null, Vector3.zero);
            presentation.SetDescentOffset(new Vector3(1, 5, -1));
            Assert.That(art.transform.localPosition.y, Is.GreaterThan(5));
            Assert.That(pod.position, Is.EqualTo(at));
            Assert.That(collision.transform.position, Is.EqualTo(at));
            presentation.SetDescentOffset(Vector3.zero);
            Assert.That(art.transform.localPosition, Is.EqualTo(rest));
        }

        [Test]
        public void NewDoorwaysAcceptTheControllerAndContactCameraInBothDirections()
        {
            var walls = Child("Walkable house fixture", Vector3.zero);
            foreach (var p in ContactHousePlan.Parts) ContactHome.AddWalkSurface(walls, p);
            var route = new [] {
                new Vector3(-6.4f, .1f, 1.36f), new Vector3(-10.7f, .1f, 1.01f),
                new Vector3(-15.35f, .1f, .89f), new Vector3(-15.35f, .1f, 3.5f),
                new Vector3(-15.35f, -.02f, 5.63f), new Vector3(-20, -.02f, 5.63f),
                new Vector3(-20, -.02f, .73f), new Vector3(-18, .1f, .73f), new Vector3(-15.35f, .1f, .73f)
            };
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 1; i < route.Length; i++)
                {
                    var destination = root.transform.position + route[i];
                    movement.FaceObjective(destination);
                    for (int n = 0; n < 20; n++)
                    {
                        var position = root.transform.position + Vector3.Lerp(route[i - 1], route[i], n / 20f);
                        Assert.That(ContactSpawnValidation.TryPlace(actor, position), Is.True, $"Rejected at {position}");
                        Physics.SyncTransforms();
                        movement.UpdateCamera(1f / 60f, true);
                        var eye = camera.transform.position;
                        foreach (var hit in Physics.OverlapSphere(eye, .09f, ~0, QueryTriggerInteraction.Ignore))
                            Assert.That(hit, Is.EqualTo(actor), $"Obstruction near {eye}");
                    }
                }
                System.Array.Reverse(route);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TurnHomeStartsFromTheScannerView(bool smooth)
        {
            movement = new FirstContactPlayer(actor, camera, pod, smoothMotion: smooth);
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
            for (int i = 0; i < 45; i++)
            {
                movement.UpdateCamera(1f / 60f);
                movement.LateUpdate();
            }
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
