using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SpaceDragon.Family;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace SpaceDragon.FirstContact
{
    [Serializable]
    public sealed class FirstContactRuntimeSnapshot
    {
        public bool ready;
        public int frame;
        public bool reflectionReady;
        public string reflectionStatus;
        public int reflectionCaptureRequests;
        public double reflectionCaptureMs;
        public string scene = "unity-first-contact-candidate";
        public string phase;
        public bool paused;
        public bool benchmarkMode;
        public string benchmarkShot;
        public string houseView;
        public bool houseWalk;
        public int houseLevel;
        public string houseRoom;
        public bool podOpened;
        public int podRewardCount;
        public bool nearPod;
        public bool nearDesk;
        public bool scanStored;
        public bool mapOnline;
        public string missionStage;
        public string missionCheckpoint;
        public string componentId;
        public string[] unlockedMoves;
        public int fittedShapes, robotSparks, installCount, sosNotesRestored;
        public bool carryingAssembly, builderBugsUnlocked, blocksOpen, teamMovesUnlocked, gnomeBadge;
        public int scanPanel;
        public bool moving;
        public bool controlsReady;
        public float cinematicFraction;
        public Vector3 playerPosition;
        public Vector3 cameraPosition;
        public Vector3 cameraEuler;
        public string lidPresentation;
        public string checkpointStatus;
        public string positionRestoreStatus;
        public string controller;
        public string controllerCoverage = "Bindings implemented; physical PlayStation controller NOT TESTED";
        public ContactMetricsSnapshot performance;
    }

    /// <summary>Local Unity opening and proposed first retrieval. No network or Babylon save access.</summary>
    public sealed partial class FirstContactExperience : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void SDPublishSnapshot(string json);
#endif
        [SerializeField] private CharacterController player;
        [SerializeField] private Transform podRoot;
        [SerializeField] private Transform podLid;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Animator podAnimator;
        [SerializeField] private AnimationClip podOpenClip;
        [SerializeField] private ReflectionProbe reflectionProbe;
        [SerializeField] private Vector3 lidOpenEuler = new Vector3(-62, 0, 0);
        [SerializeField] private float interactionDistance = 2.1f;
        private FirstContactProgress progress;
        private FirstContactStorage storage;
        private FirstContactPlayer movement;
        private PodPresentation pod;
        [SerializeField] private Behaviour playerPose;
        public void ConfigurePose(Behaviour pose) => playerPose = pose;
        private ContactWalker luke, lyla, luna;
        private bool sawOpenPod;
        private float greeting;
        private ContactHome home;
        private readonly ContactHouseTour tour = new ContactHouseTour();
        private readonly List<Renderer> hiddenForTour = new List<Renderer>();
        private Vector3 pausedEye;
        private Quaternion pausedAim;
        private float pausedFov;
        private bool stickArmed;
        private ContactSound sound;
        private ContactProjection projection;
        private static readonly Vector3 Desk = new Vector3(-4, 1.44f, 1.22f);
        private int panel;
        private int missedPulses;
        private bool selecting;
        private bool reducedMotion;
        private float scanTime;
        private float answerTime;
        private float hintTime;
        private bool signalHeard;
        private bool impactHeard;
        private bool InScanner => progress.PodOpened && !progress.ScanStored && NearPod();
        private bool NearDesk => player.transform.position.z < .34f &&
            new Vector2(player.transform.position.x - Desk.x, player.transform.position.z).sqrMagnitude < 1.65f;
        private FirstContactMetrics metrics;
        private bool initialized;
        private bool nativeBenchmarkRun;
        private bool reflectionReady;
        private string reflectionStatus = "not requested";
        private int reflectionRenderId = -1;
        private int reflectionCaptureRequests;
        private double reflectionRequestedAt;
        private double reflectionCaptureMs;
        private bool suppressInputUntilNeutral;
        private bool benchmarkMode;
        private string benchmarkShot = "";
        private string positionRestoreStatus = "new starting place";
        private bool showMetrics;
        private string metricLabel = "Warming up";
        private float nextMetricUpdate;
        private string message = "";
        private bool launchActive;
        private float gameplayFov;
        private Vector3 introPosition;
        private Quaternion introRotation;
        private Vector3 introEndPosition;
        private Quaternion introEndRotation;

        public bool IsVisualReady => initialized && reflectionReady;
        internal bool HomeDetailReady => home != null && home.isActiveAndEnabled && NearDesk;

        // Optional host injection between Awake and Start. A standalone launch
        // continues to use the original store and the scene's own controls.
        private IContactPreferenceStore storyStore;
        private Func<Rect, Rect> storyLayout;
        private bool storySound, humOpening;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_WEBGL
        private StoryStage night;
        public int StoryBeat => night != null ? night.CurrentBeat : -1;
        public float StoryBeatSeconds => night != null ? night.BeatSeconds : 0;
#else
        public int StoryBeat => -1;
        public float StoryBeatSeconds => 0;
#endif
        public bool StoryWritePending { get; private set; }
        public bool StorySaveBlocked => nightWrite == null && storyStore != null && storage?.Blocked == true;
        private System.Threading.Tasks.Task<bool> nightWrite;
        private FirstContactCheckpoint writingNight;
        public FirstContactProgress StoryCheckpoint { get; private set; }
        public bool StoryReady => storyStore != null && !StorySaveBlocked && (initialized || (humOpening && StoryCheckpoint != null));
        // On a cold Day 2 resume, the durable map flag can precede the
        // installed house and the release of the input that opened the scene.
        public bool StoryMapReady => StoryReady && initialized && !humOpening && MissionAvailable &&
            home.isActiveAndEnabled && progress.Stage == BlocksStage.Map && progress.Phase == ContactPhase.Play &&
            !progress.Paused && !suppressInputUntilNeutral;
        public bool StoryRehearsing { get; private set; }

        public void UseStorySlot(IContactPreferenceStore store, bool audio, bool lessMotion, bool opening, bool rehearse, Func<Rect, Rect> layout)
        {
            if (initialized) throw new InvalidOperationException("Set the story slot before Start.");
            storyStore = store ?? throw new ArgumentNullException(nameof(store));
            storyLayout = layout;
            humOpening = opening;
            SetStoryOptions(audio, lessMotion);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            StoryRehearsing = rehearse && Array.IndexOf(Environment.GetCommandLineArgs(), "-frontDoorRehearsal") >= 0;
#endif
        }

        public void SetStoryOptions(bool audio, bool lessMotion)
        {
            storySound = audio;
            sound?.SetEnabled(audio);
            reducedMotion = lessMotion;
            if (movement != null) movement.ReducedMotion = lessMotion;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_WEBGL
            if (night != null) night.SetMotion(lessMotion);
#endif
        }

        public bool FlushStory()
        {
            CompleteNightWrite();
            return !StorySaveBlocked && (!StoryReady ||
                (humOpening ? !StoryWritePending || WriteCheckpoint(progress.CreateCheckpoint()) : SaveCheckpoint()));
        }

        // Both chapters publish only after write, flush and read-back. Keep
        // the last verified milestone while the title retries from live state,
        // even when the last action of the day was the one that failed.
        private bool WriteCheckpoint(FirstContactCheckpoint checkpoint)
        {
            return PublishCheckpoint(checkpoint, storage.Save(checkpoint));
        }

        private bool PublishCheckpoint(FirstContactCheckpoint checkpoint, bool saved)
        {
            if (storyStore != null)
            {
                StoryWritePending = !saved && !storage.Blocked;
                if (saved) StoryCheckpoint = FirstContactProgress.Restore(checkpoint);
            }
            return saved;
        }

        private void RecordNight(bool changed)
        {
            if (!changed) return;
            CompleteNightWrite();
            var checkpoint = progress.CreateCheckpoint();
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            // The film is deterministic and has no live IO budget. Preserve
            // its original ordering, as well as WebGL and PlayerPrefs stores.
            if (storyStore is IWorkerContactStore && !OfflineFilm.Requested("first-contact"))
            {
                if (!storage.Prepare(checkpoint)) { PublishCheckpoint(checkpoint, false); return; }
                writingNight = checkpoint;
                nightWrite = System.Threading.Tasks.Task.Run(storage.RetryPending);
                return;
            }
#endif
            WriteCheckpoint(checkpoint);
        }

        // Only promote progress after the exact bytes survive flush and read-back.
        // Keep serving the previous verified checkpoint while a write is in flight.
        private void CompleteNightWrite()
        {
            if (nightWrite == null) return;
            bool saved = nightWrite.GetAwaiter().GetResult();
            nightWrite = null;
            PublishCheckpoint(writingNight, saved);
            writingNight = null;
        }
        public bool StoryViewOpen => walk != null || tour.Active;

        public void ResumeStory()
        {
            if (!StoryReady || humOpening) return;
            // Focus loss can also open this scene's own pause panel. Returning
            // to a house walk or a camera tour should keep that view intact.
            if (walk == null && !tour.Active) SetPaused(false);
            suppressInputUntilNeutral = true;
        }

        public void Configure(CharacterController character, Transform podTransform, Transform lid, Camera camera, Animator animator = null, AnimationClip clip = null)
        {
            player = character; podRoot = podTransform; podLid = lid; gameplayCamera = camera;
            podAnimator = animator; podOpenClip = clip;
        }

        public void ConfigureReflectionProbe(ReflectionProbe probe) { reflectionProbe = probe; }

        private void Start()
        {
            nativeBenchmarkRun = FirstContactNativeBenchmark.Requested;
            if (player == null || podRoot == null || gameplayCamera == null)
            {
                Debug.LogError("First Contact candidate requires its generated player, pod and camera.", this);
                enabled = false;
                return;
            }
            gameplayFov = gameplayCamera.fieldOfView;
            IContactPreferenceStore preferences = storyStore ?? new ContactPlayerPrefsStore();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (storyStore == null && !nativeBenchmarkRun && Array.IndexOf(Environment.GetCommandLineArgs(), "-phase0Journey") >= 0)
            {
                Application.runInBackground = true;
                preferences = new JourneyStore();
                journey = ReviewContact().GetEnumerator();
            }
#endif
            storage = new FirstContactStorage(preferences);
            var checkpoint = nativeBenchmarkRun ? new FirstContactCheckpoint() : storage.Load();
            if (StorySaveBlocked) return;
            progress = FirstContactProgress.Restore(checkpoint);
            if (storyStore != null) StoryCheckpoint = FirstContactProgress.Restore(checkpoint);
            if (!nativeBenchmarkRun || FirstContactNativeBenchmark.HomeReview)
            {
                home = ContactHome.Install(transform, gameplayCamera);
                home?.SetMapActive(progress.MapOnline);
                if (NightShiftReview.Selected != null || GetComponent<NightShiftModels>() != null) RestoreSelectedFurniture();
                if (home != null) ReadPlan();
                player.enabled = false;
                player.transform.SetPositionAndRotation(new Vector3(-4, .1f, 0), Quaternion.Euler(0, 90, 0));
                player.enabled = true;
                sound = new ContactSound(gameObject);
                projection = new ContactProjection(podRoot, gameplayCamera);
            }
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            // A direct benchmark invocation must also bypass the saved chapter
            // when the caller did not use the launcher's -storyOff switch.
            if (!nativeBenchmarkRun)
            {
                string pictures = StoryShots.Argument("-storyShots");
                if (pictures != null) { StartCoroutine(StoryShots.Take(gameplayCamera, pictures, player.transform)); return; }
                if (storyStore == null && OfflineFilm.Requested("first-contact"))
                {
                    StartCoroutine(FromBedroom());
                    return;
                }
                if (storyStore == null && StoryNight.Wanted) { StoryNight.Begin(gameplayCamera, player.transform); return; }
            }
#endif
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_WEBGL
            if (humOpening)
            {
                // A quit after saving the night but before updating the campaign
                // needs only the normal bridge retry, never a second playthrough.
                if (progress.OpeningComplete) return;
                var opening = new StoryOpening
                {
                    StartBeat = progress.ResumeHum(), Rehearse = StoryRehearsing, LessMotion = reducedMotion,
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    Capture = OfflineFilm.Requested("first-contact"),
#endif
                    EnterBeat = b => RecordNight(progress.StartHumBeat(b)),
                    Pod = () => RecordNight(progress.OpenHumPod()),
                    Scan = () => RecordNight(progress.StoreHumScan()),
                    Map = () => RecordNight(progress.RevealHumMap()),
                    Finish = () => RecordNight(progress.FinishHum())
                };
                night = StoryNight.BeginHosted(gameplayCamera, player.transform, opening);
                return;
            }
#endif
            bool smoothMotion = !nativeBenchmarkRun && Environment.GetEnvironmentVariable("SD_HOUSE_MOTION") == "1";
            // Only the direct playable room reaches here. The Hum and the
            // reference benchmark keep their own presentation.
            if (!nativeBenchmarkRun) DressWalkers();
            movement = new FirstContactPlayer(player, gameplayCamera, podRoot, playerPose, smoothMotion);
            if (luke != null) movement.FollowHeight = progress.AtSchool ? .82f : .98f;
            if (smoothMotion && home != null)
            {
                // Rasterizing the map and icons and building both floor meshes
                // on the action frame stalls the trip. Cache the same presentation
                // objects during scene loading, without opening any interaction.
                home.PrepareMap();
                blockPanel = new ContactBlockPanel();
                if (planData != null)
                {
                    home.OpenPlan(planData);
                    home.ClosePlan();
                }
            }
            if (storyStore != null) SetStoryOptions(storySound, reducedMotion);
            if (checkpoint.hasPosition)
            {
                var restored = movement.RestorePosition(new Vector3(checkpoint.playerX, checkpoint.playerY, checkpoint.playerZ));
                positionRestoreStatus = restored.ToString();
                if (restored != ContactPositionRestoreResult.Restored)
                    storage.ReportPositionRecovery(restored == ContactPositionRestoreResult.RecoveredToSpawn);
            }
            pod = new PodPresentation(podRoot, podLid, podAnimator, podOpenClip, lidOpenEuler);
            pod.SetOpen(progress.PodOpened, true);
            metrics = new FirstContactMetrics();
            initialized = true;
            if (checkpoint.hasPosition || progress.PodOpened)
            {
                // Continue never replays the crash or reissues a reward.
                progress.SkipReveal();
                movement.FaceObjective(progress.ScanStored ? new Vector3(-4, 0, 0) : podRoot.position);
                RestoreMission();
                FinishHandoff();
            }
            else PrepareReveal();
            RequestInitialReflection();
        }

        private void RequestInitialReflection()
        {
            if (reflectionProbe == null)
            {
                reflectionStatus = "missing configured reflection probe";
                return;
            }
            // Runtime owns exactly one request; never also refresh OnAwake or EveryFrame.
            reflectionProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            reflectionRequestedAt = Time.realtimeSinceStartupAsDouble;
            reflectionCaptureRequests++;
            try
            {
                reflectionRenderId = reflectionProbe.RenderProbe();
                reflectionStatus = reflectionRenderId >= 0 ? "capture requested" : "capture request failed";
            }
            catch (Exception error)
            {
                reflectionStatus = "capture request failed: " + error.Message;
                Debug.LogWarning(reflectionStatus, this);
            }
        }

        private void CheckReflectionReadiness()
        {
            if (reflectionReady || reflectionProbe == null || reflectionRenderId < 0) return;
            if (!reflectionProbe.IsFinishedRendering(reflectionRenderId) || reflectionProbe.texture == null) return;
            reflectionReady = true;
            reflectionStatus = "single rotated-sky capture finished";
            reflectionCaptureMs = (Time.realtimeSinceStartupAsDouble - reflectionRequestedAt) * 1000;
            metrics.Reset();
        }

        private struct Controls
        {
            public Vector2 movement;
            public Vector2 look;
            public bool interact;
            public bool interactHeld;
            public bool pause;
            public bool recenter;
            public bool toggleSound;
            public int reviewStep;
            public bool metrics;
            // Scripted journeys supply semantic vectors instead of devices.
            public bool? directionsReleased;
            public bool Neutral => !interactHeld && (directionsReleased ??
                (movement.sqrMagnitude < .01f && look.sqrMagnitude < .01f));
        }

        private Controls ReadControls(float seconds)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (journey != null) return JourneyControls(seconds);
#endif
            var input = new Controls();
            var motion = new ContactMotion();
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                motion.AddKeys(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                    keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed,
                    keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                    keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed,
                    keyboard.eKey.isPressed, keyboard.qKey.isPressed, seconds);
                input.interact = keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame;
                input.interactHeld = keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed;
                input.pause = (storyStore == null || StoryViewOpen) && keyboard.escapeKey.wasPressedThisFrame;
                input.recenter = keyboard.rKey.wasPressedThisFrame;
                input.reviewStep = (keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0)
                    - (keyboard.leftArrowKey.wasPressedThisFrame ? 1 : 0);
                input.toggleSound = keyboard.mKey.wasPressedThisFrame;
                input.metrics = keyboard.f3Key.wasPressedThisFrame;
            }
            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                Vector2 aim = gamepad.rightStick.ReadValue();
                motion.AddSticks(stick.x, stick.y, aim.x, aim.y, seconds);
                if (Mathf.Abs(stick.x) < .3f) stickArmed = true;
                if (tour.Active && stickArmed && Mathf.Abs(stick.x) > .6f)
                {
                    stickArmed = false;
                    input.reviewStep = Math.Sign(stick.x);
                }
                input.interact |= gamepad.buttonSouth.wasPressedThisFrame;
                input.interactHeld |= gamepad.buttonSouth.isPressed;
                input.pause |= (storyStore == null || StoryViewOpen) && gamepad.startButton.wasPressedThisFrame;
                input.recenter |= gamepad.rightStickButton.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            bool dragging = mouse != null && mouse.rightButton.isPressed;
            input.directionsReleased = !motion.Held && !dragging;
            input.movement = Vector2.ClampMagnitude(new Vector2(motion.Side, motion.Forward), 1);
            input.look = new Vector2(motion.Yaw, motion.Pitch);
            if (dragging) input.look += Vector2.ClampMagnitude(mouse.delta.ReadValue(), 150) * 0.16f;
            return input;
        }

        private void Update()
        {
            if (nightWrite != null && nightWrite.IsCompleted) CompleteNightWrite();
            if (!initialized) return;
            CheckReflectionReadiness();
            if (reflectionReady) metrics.Record();
            float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var input = ReadControls(seconds);
            if (walk != null) { TickWalk(input, seconds); return; }
            if (input.metrics) showMetrics = !showMetrics;
            if (input.toggleSound && sound != null && !benchmarkMode) ToggleSound();
            if (tour.Active)
            {
                if (input.pause || input.interact) CloseTour();
                else if (input.reviewStep != 0) ShowView(input.reviewStep);
                return;
            }
            if (input.pause) { SetPaused(!progress.Paused); return; }
            if (progress.Paused)
            {
                if (input.recenter) OpenTour();
                return;
            }
            if (benchmarkMode) return;
            if (suppressInputUntilNeutral)
            {
                // A direction pressed during the scan response belongs to the scanner.
                // Wait for release when the walk home actually becomes available.
                bool answering = turningHome && progress.Phase == ContactPhase.Play && answerTime > seconds;
                if (!answering && input.Neutral) suppressInputUntilNeutral = false;
                input = new Controls();
            }
            if (progress.Phase == ContactPhase.Reveal)
            {
                if (input.recenter && planData != null) BeginWalk();
                else if (input.interact) SkipReveal();
                else
                {
                    progress.AdvanceReveal(seconds);
                    if (!signalHeard && progress.RevealSeconds >= FirstContactProgress.SignalAt)
                    {
                        home?.ShowLaunch(false);
                        sound?.Signal();
                        signalHeard = true;
                    }
                    if (!impactHeard && progress.RevealSeconds >= FirstContactProgress.ImpactAt)
                    {
                        sound?.Impact();
                        impactHeard = true;
                    }
                    FrameReveal();
                    if (progress.Phase == ContactPhase.Play) FinishHandoff();
                }
            }
            else
            {
                hintTime = Mathf.Max(0, hintTime - seconds);
                answerTime = Mathf.Max(0, answerTime - seconds);
                if (answerTime == 0 && progress.ScanStored && !progress.MapOnline && turningHome)
                {
                    movement.FaceObjective(new Vector3(-4, 0, 0));
                    turningHome = false;
                }
                if (unstick > 0) TickCubby(input, seconds);
                else if (MissionAvailable && progress.Stage == BlocksStage.Scan) TickLift(input, seconds);
                else if (board != null) TickBoard(input, seconds);
                else if (InScanner)
                {
                    scanTime += seconds;
                    bool pointed = Mathf.Abs(input.movement.x) > .45f;
                    if (pointed && !selecting) panel = (panel + (input.movement.x > 0 ? 1 : 2)) % 3;
                    selecting = pointed;
                    if (scanTime > 12) { panel = 1; scanTime = 0; }
                    movement.Stop();
                    // Keep the blueprint in frame while the player selects a return frequency.
                    Vector3 target = podRoot.position + Vector3.up * 2.05f;
                    Vector3 offset = player.transform.position - podRoot.position;
                    offset.y = 0;
                    Vector3 eye = target + (offset.normalized + Vector3.back * .55f).normalized * 4.3f;
                    var cam = gameplayCamera.transform;
                    float t = reducedMotion ? 1 : 1 - Mathf.Exp(-6 * seconds);
                    cam.position = Vector3.Lerp(cam.position, eye, t);
                    cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(target - cam.position), t);
                    if (input.interact) TryInteract();
                }
                else if (!turningHome)
                {
                    if (input.recenter && MissionAvailable && !progress.BuilderBugsUnlocked) movement.FaceObjective(MissionTarget);
                    else if (input.recenter) movement.Recenter();
                    movement.Tick(input.movement, input.look, seconds);
                    if (input.interact) TryInteract();
                }
            }
            if (MissionAvailable && progress.Phase == ContactPhase.Play && progress.Stage != BlocksStage.Map && unstick == 0)
            {
                missionAge += seconds;
                home.TickMission(progress, player.transform, podRoot.position, seconds, reducedMotion);
            }
            pod.Tick(seconds);
            sound?.Tick(player.transform.position, movement.Moving, NearPod(), seconds, progress.InClassroom);
            projection?.Tick(seconds, progress.PodOpened, reducedMotion);
            if (showMetrics && Time.unscaledTime >= nextMetricUpdate)
            {
                var stats = metrics.Snapshot(gameplayCamera);
                metricLabel = $"{stats.frames.sampleCount} frames · median {stats.frames.medianFrameMs:F1} ms · p95 {stats.frames.p95FrameMs:F1} ms\n" +
                    $"{stats.cameraPixelWidth} × {stats.cameraPixelHeight} · draws {(stats.drawCallsAvailable ? stats.previousCompletedFrameDrawCalls.ToString() : "unavailable")}";
                nextMetricUpdate = Time.unscaledTime + 0.5f;
            }
        }

        private void DressWalkers()
        {
            // The saved scene has a capsule and a regenerated scene can also
            // have a separate follower. Keep either intact if the pack is absent.
            var capsule = player.transform.Find("Capsule avatar (provisional)");
            if (capsule == null && playerPose == null) return;
            luke = ContactWalker.TryCreate(FamilyMember.Luke, player.transform);
            if (luke == null) return;
            if (capsule != null) capsule.gameObject.SetActive(false);
            if (playerPose != null && playerPose.transform != player.transform)
                playerPose.gameObject.SetActive(false);
            sawOpenPod = progress.PodOpened;
            if (home != null)
            {
                // Create the skins before FirstContactPlayer caches its camera
                // occlusion list, and before the first crossing into school.
                lyla = ContactWalker.TryCreate(FamilyMember.Lyla, player.transform);
                luna = ContactWalker.TryCreate(FamilyMember.Luna, player.transform);
            }
        }

        private void PresentWalkers(float seconds)
        {
            if (luke == null) return;
            var body = player.transform;
            var feet = body.position + Vector3.up * (player.center.y - .5f * player.height);
            var facing = body.rotation;
            bool school = progress.AtSchool && (lyla != null || luna != null);
            movement.FollowHeight = school ? .82f : .98f;
            if (school)
            {
                luke.Show(false);
                var step = progress.Stage;
                var focus = ContactHome.SchoolTarget(step == BlocksStage.Scan ? BlocksStage.Slip : step);
                // The siblings move together, with only Lyla riding the launch.
                // Keep the common collision body and the mission triggers unchanged.
                var side = lyla != null && luna != null ? body.right * .36f : Vector3.zero;
                var floor = progress.InClassroom && (feet - ContactHome.SchoolTarget(BlocksStage.Arrive)
                    + Vector3.forward * .9f).sqrMagnitude < 4.8f ? .035f : 0;
                feet.y = Mathf.Max(floor, feet.y - .02f);
                if (feet.y < .08f) feet.y = floor;
                var grounded = new Vector3(feet.x, floor, feet.z);
                var tug = reducedMotion ? 0 : Mathf.Sin(unstick * Mathf.PI);
                luna?.Present(grounded - side, facing, seconds, focus, tug);
                lyla?.Present(feet + side, facing, seconds, focus);
                return;
            }
            luna?.Show(false);
            lyla?.Show(false);
            if (Physics.Raycast(feet + Vector3.up * .18f, Vector3.down, out var ground,
                .33f, ~0, QueryTriggerInteraction.Ignore) && ground.collider != player && ground.normal.y > .75f)
                feet.y = ground.point.y;
            if (!sawOpenPod && progress.PodOpened && !reducedMotion) greeting = 1;
            sawOpenPod = progress.PodOpened;
            greeting = Mathf.Max(0, greeting - seconds);
            Vector3? target = null;
            if (NearDesk) target = Desk;
            else if ((feet - podRoot.position).sqrMagnitude < 17)
                target = podRoot.position + Vector3.up * (progress.PodOpened ? 1.98f : 1.25f);
            luke.Present(feet, facing, seconds, target, Mathf.Sin(greeting * Mathf.PI) * .87f);
        }

        private void LateUpdate()
        {
            if (!initialized || benchmarkMode || tour.Active || movement == null) return;
            if (walk != null)
            {
                if (movement.SmoothFollow && !walkUnfocused && !walkSuspended)
                    home.FramePlan(walk, walkYaw, walkPitch, walkHeading, walkWide, Mathf.Min(.05f, Time.unscaledDeltaTime));
            }
            else if (!progress.Paused)
            {
                PresentWalkers(Mathf.Min(.05f, Time.unscaledDeltaTime));
                movement.LateUpdate();
            }
        }

        private void PrepareReveal()
        {
            movement.Stop();
            bool atHome = NearDesk && !progress.PodOpened;
            signalHeard = impactHeard = progress.PodOpened;
            launchActive = atHome && home != null && !reducedMotion;
            home?.ShowLaunch(launchActive);
            introPosition = atHome ? new Vector3(-5.55f, 1.78f, -.78f) : podRoot.position + new Vector3(-2.8f, 2.35f, -3.75f);
            introRotation = Quaternion.LookRotation((atHome ? Desk : podRoot.position + Vector3.up * 1.6f) - introPosition);
            movement.UpdateCamera(0, true);
            introEndPosition = gameplayCamera.transform.position;
            introEndRotation = gameplayCamera.transform.rotation;
            FrameReveal();
            metrics.Reset();
        }

        private void FrameReveal()
        {
            var lens = gameplayCamera.transform;
            if (launchActive && reducedMotion) EndLaunch();
            if (!launchActive)
            {
                float amount = reducedMotion ? 1 : Mathf.SmoothStep(0, 1, progress.RevealFraction);
                lens.SetPositionAndRotation(Vector3.Lerp(introPosition, introEndPosition, amount),
                    Quaternion.Slerp(introRotation, introEndRotation, amount));
                return;
            }

            // Match the browser monitor push, signal loss, cut and touchdown.
            // Replays away from the desk use the existing local arrival view.
            float time = progress.RevealSeconds;
            float age = time - FirstContactProgress.ImpactAt;
            float cut = FirstContactProgress.CutToYardAt;
            bool outside = time >= cut;
            float push = Mathf.SmoothStep(0, 1, time / cut);
            float ease = Mathf.SmoothStep(0, 1, (time - cut) / (FirstContactProgress.RevealDurationSeconds - cut));
            Vector3 target = outside ? new Vector3(3.52f, 2.22f - 1.04f * Mathf.SmoothStep(0, 1, (time - 1.34f) / .53f), 0) : Desk;
            float alpha = outside ? -2.02f + .13f * ease : -2.09f + .034f * push;
            float beta = outside ? 1.89f - .49f * Mathf.SmoothStep(0, 1, (time - 1.36f) / .59f) : 1.49f;
            float distance = outside ? 4.27f - .43f * ease : 2.42f - .44f * push;
            Vector3 offset = distance * new Vector3(Mathf.Cos(alpha) * Mathf.Sin(beta), Mathf.Cos(beta),
                Mathf.Sin(alpha) * Mathf.Sin(beta));
            lens.SetPositionAndRotation(target + offset, Quaternion.LookRotation(-offset));
            float fov = outside ? .98f : .70f;
            gameplayCamera.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(fov * .5f)
                * Mathf.Clamp(1.25f / gameplayCamera.aspect, 1, 2.45f));
            if (!outside) return;
            float left = Mathf.Max(0, -age);
            float settle = age > 0 ? .075f * Mathf.Exp(-10 * age) * Mathf.Abs(Mathf.Sin(19 * age)) : 0;
            pod.SetDescentOffset(new Vector3(3.15f * left, 9.45f * left + 3.7f * left * left + settle, -1.84f * left));
            home.ImpactGlow(Mathf.Exp(-Mathf.Abs(age) * (age < 0 ? 11 : 5.7f)));
        }

        private void EndLaunch()
        {
            if (!launchActive) return;
            launchActive = false;
            home?.ShowLaunch(false);
            home?.ImpactGlow(0);
            pod.SetDescentOffset(Vector3.zero);
            if (gameplayCamera != null) gameplayCamera.fieldOfView = gameplayFov;
        }

        private void FinishHandoff()
        {
            EndLaunch();
            movement.UpdateCamera(0, true);
            suppressInputUntilNeutral = true;
            metrics.Reset();
        }

        public void SkipReveal()
        {
            if (!initialized || progress.Paused || benchmarkMode || progress.Phase != ContactPhase.Reveal) return;
            if (!impactHeard) sound?.Impact();
            progress.SkipReveal();
            FinishHandoff();
        }

        public void ReplayReveal()
        {
            if (!initialized || benchmarkMode || progress.Paused) return;
            EndLaunch();
            progress.ReplayReveal();
            suppressInputUntilNeutral = true;
            PrepareReveal();
        }

        private bool NearPod()
        {
            Vector3 difference = player.transform.position - podRoot.position;
            difference.y = 0;
            return difference.sqrMagnitude <= interactionDistance * interactionDistance;
        }

        private bool turningHome;
        private void Hint(string text) { message = text; hintTime = 2.4f; }

        public void TryInteract()
        {
            if (!initialized || benchmarkMode || nativeBenchmarkRun || progress.Paused || progress.Phase != ContactPhase.Play) return;
            if (MissionAvailable) { TryMission(); return; }
            if (progress.ScanStored)
            {
                if (progress.TryLinkMap(NearDesk))
                {
                    SaveCheckpoint();
                    sound?.Scan();
                    home?.SetMapActive(true);
                    movement.FaceObjective(Desk);
                }
                else if (progress.MapOnline) sound?.Signal();
                else Hint("Take the signal back to the computer.");
                return;
            }
            if (InScanner)
            {
                if (!progress.TryStoreScan(true, panel))
                {
                    Hint("Look for the diamond. Try the middle signal.");
                    if (++missedPulses >= 2) panel = 1;
                    return;
                }
                SaveCheckpoint();
                projection?.Pulse();
                sound?.Scan();
                answerTime = reducedMotion ? 0 : 1.1f;
                turningHome = true;
                suppressInputUntilNeutral = true;
                hintTime = 0;
                return;
            }
            if (progress.TryOpenPod(NearPod()) == PodInteractionResult.Opened)
            {
                SaveCheckpoint();
                pod.SetOpen(true);
                suppressInputUntilNeutral = true;
                hintTime = 0;
                sound?.Open();
                movement.Stop();
            }
            else Hint("Follow the blue light into the backyard.");
        }

        // A paused review borrows only the desktop lens. Do not move the body,
        // write a checkpoint, reset the scanner or advance the arrival sequence.
        private void OpenTour()
        {
            if (home == null || benchmarkMode || !progress.Paused || tour.Active) return;
            pausedEye = gameplayCamera.transform.position;
            pausedAim = gameplayCamera.transform.rotation;
            pausedFov = gameplayCamera.fieldOfView;
            HideForReview();
            stickArmed = false;
            tour.Open();
            ShowView(0);
        }

        private void HideForReview()
        {
            void Hide(Renderer part)
            {
                if (part == null || part.forceRenderingOff) return;
                part.forceRenderingOff = true;
                hiddenForTour.Add(part);
            }
            foreach (var part in player.GetComponentsInChildren<Renderer>(true)) Hide(part);
            if (playerPose != null)
                foreach (var part in playerPose.GetComponentsInChildren<Renderer>(true)) Hide(part);
            foreach (var part in podRoot.GetComponentsInChildren<Renderer>(true)) Hide(part);
            Hide(projection?.DrawingRenderer);
        }

        private void ShowView(int direction)
        {
            tour.Step(direction);
            var view = tour.Current;
            var eye = new Vector3(view.Eye.x, view.Eye.y, view.Eye.z);
            var target = new Vector3(view.Target.x, view.Target.y, view.Target.z);
            gameplayCamera.fieldOfView = view.Fov * Mathf.Rad2Deg;
            gameplayCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        private void CloseTour()
        {
            if (!tour.Active) return;
            tour.Close();
            RestoreReviewRenderers();
            if (gameplayCamera == null) return;
            gameplayCamera.fieldOfView = pausedFov;
            gameplayCamera.transform.SetPositionAndRotation(pausedEye, pausedAim);
        }

        private void RestoreReviewRenderers()
        {
            foreach (var part in hiddenForTour) if (part != null) part.forceRenderingOff = false;
            hiddenForTour.Clear();
        }

        public void SetPaused(bool value)
        {
            if (!initialized || progress.Paused == value) return;
            if (!value) { EndWalk(false); CloseTour(); }
            progress.SetPaused(value);
            metrics.SetPaused(value);
            sound?.SetPaused(value || benchmarkMode || nativeBenchmarkRun);
            if (playerPose != null) playerPose.enabled = !value && !benchmarkMode;
            movement.Stop();
            suppressInputUntilNeutral = true;
            if (value) SaveCheckpoint();
        }

        public void ResetMeasurement() { if (initialized) metrics.Reset(); }

        private void EnableBenchmarkMode(bool enabled)
        {
            if (!initialized) return;
            EndWalk(false);
            CloseTour();
            if (benchmarkShot.StartsWith("home.", StringComparison.Ordinal))
            {
                RestoreReviewRenderers();
                RestoreSelectedFurniture();
                gameplayCamera.fieldOfView = gameplayFov;
            }
            EndLaunch();
            benchmarkMode = enabled;
            projection?.SetBenchmarkMode(enabled);
            if (MissionAvailable) home.ShowMission(progress, !enabled, true);
            sound?.SetPaused(enabled || progress.Paused || nativeBenchmarkRun);
            if (playerPose != null) playerPose.enabled = !enabled && !progress.Paused;
            benchmarkShot = "";
            movement.Stop();
            suppressInputUntilNeutral = true;
            if (!enabled)
            {
                if (!progress.Paused) progress.SkipReveal();
                movement.UpdateCamera(0, true);
            }
            metrics.Reset();
        }

        public void SetBenchmarkMode(string mode)
        {
            if (mode == "play") EnableBenchmarkMode(false);
            else if (mode != null && mode.StartsWith("home.", StringComparison.Ordinal)) ReviewFurniture(mode);
            else SetBenchmarkShot(mode);
        }

        private void RestoreSelectedFurniture()
        {
            if (NightShiftReview.Selected == null && TryGetComponent<NightShiftModels>(out var models))
                home?.ApplyTrialFurniture(models);
            else home?.TryReviewFurniture(NightShiftReview.Selected, NightShiftReview.ManifestJson, NightShiftReview.Resolve);
        }

        // Use the same camera for both looks. Report the installed version,
        // so a rejected candidate never masquerades as a successful comparison.
        private void ReviewFurniture(string mode)
        {
            if (!initialized || home == null || mode.Length < 4) return;
            string slot = mode.Substring(0, mode.Length - 3);
            if ((mode != slot + ".v0" && mode != slot + ".v1") ||
                !ContactHome.TryFurnitureView(slot, out var eye, out var target)) return;
            EnableBenchmarkMode(true);
            HideForReview();
            gameplayCamera.fieldOfView = 45.8366f;
            gameplayCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            bool candidate = mode == slot + ".v1";
            string manifest = candidate ? NightShiftReview.ForReview(slot) : null;
            bool installed = home.TryReviewFurniture(slot, manifest, NightShiftReview.Resolve);
            benchmarkShot = slot + (installed ? ".v1" : ".v0");
            metrics.Reset();
        }

        public void SetPausedFromString(string value)
        {
            if (value == "true") SetPaused(true);
            if (value == "false") SetPaused(false);
        }

        public void SetBenchmarkShot(string shot)
        {
            if (!initialized || (shot != "home" && shot != "arrival" && shot != "reveal")) return;
            EnableBenchmarkMode(true);
            benchmarkShot = shot;
            if (FirstContactNativeBenchmark.HomeReview && shot == "home")
            {
                // Measure the opening desk view inside the installed house.
                gameplayCamera.transform.SetPositionAndRotation(introPosition, introRotation);
                metrics.Reset();
                return;
            }
            // Match the Babylon scene's numerical orbit and vertical field of view.
            // Renderer screenshots must still be checked before claiming visual equivalence.
            float alpha = shot == "reveal" ? -Mathf.PI / 2.2f : -Mathf.PI / 2.6f;
            float beta = shot == "reveal" ? 1.2f : 1.05f;
            float radius = shot == "home" ? 11 : shot == "arrival" ? 7 : 5;
            Vector3 target = shot == "home" ? new Vector3(-3.3f, 1.1f, 0) : new Vector3(3.5f, shot == "reveal" ? 1.25f : 1.1f, 0);
            Vector3 offset = new Vector3(radius * Mathf.Cos(alpha) * Mathf.Sin(beta), radius * Mathf.Cos(beta), radius * Mathf.Sin(alpha) * Mathf.Sin(beta));
            gameplayCamera.transform.SetPositionAndRotation(target + offset, Quaternion.LookRotation(-offset));
            metrics.Reset();
        }

        private bool SaveCheckpoint()
        {
            if (!initialized || nativeBenchmarkRun || benchmarkMode || (progress.Phase == ContactPhase.Reveal && !progress.PodOpened)) return true;
            var checkpoint = progress.CreateCheckpoint();
            Vector3 location = player.transform.position;
            // School sets live outside the original house's safe position envelope.
            // Reconstruct their spawn from the stage instead of storing world coordinates.
            if (!progress.AtSchool)
            {
                checkpoint.hasPosition = true;
                checkpoint.playerX = location.x; checkpoint.playerY = location.y; checkpoint.playerZ = location.z;
            }
            return WriteCheckpoint(checkpoint);
        }

        public string CaptureSnapshotJson()
        {
            if (!initialized) return "{\"ready\":false}";
            return JsonUtility.ToJson(new FirstContactRuntimeSnapshot
            {
                frame = Time.frameCount, ready = reflectionReady, reflectionReady = reflectionReady, reflectionStatus = reflectionStatus,
                reflectionCaptureRequests = reflectionCaptureRequests, reflectionCaptureMs = reflectionCaptureMs,
                phase = progress.Phase.ToString(), paused = progress.Paused, benchmarkMode = benchmarkMode, benchmarkShot = benchmarkShot,
                scanStored = progress.ScanStored, mapOnline = progress.MapOnline, nearDesk = NearDesk, scanPanel = panel,
                missionStage = progress.MapOnline ? progress.Stage.ToString() : "", missionCheckpoint = progress.MissionCheckpoint,
                componentId = progress.ComponentId, unlockedMoves = progress.UnlockedMoves,
                fittedShapes = progress.FittedShapes, robotSparks = progress.Sparks, blocksOpen = board != null,
                carryingAssembly = progress.CarryingAssembly, builderBugsUnlocked = progress.BuilderBugsUnlocked,
                teamMovesUnlocked = progress.TeamMovesUnlocked, gnomeBadge = progress.GnomeBadge,
                installCount = progress.InstallCount, sosNotesRestored = progress.SosNotesRestored,
                podOpened = progress.PodOpened, podRewardCount = progress.PodRewardCount, nearPod = NearPod(), moving = movement.Moving,
                controlsReady = progress.Phase == ContactPhase.Play && !progress.Paused && !benchmarkMode && !suppressInputUntilNeutral && !turningHome,
                houseView = tour.Active ? tour.Current.Id : "",
                houseWalk = walk != null, houseLevel = walk?.Level ?? -1, houseRoom = walk?.Room ?? "",
                cinematicFraction = progress.RevealFraction,
                playerPosition = player.transform.position, cameraPosition = gameplayCamera.transform.position, cameraEuler = gameplayCamera.transform.eulerAngles,
                lidPresentation = pod.Mode, checkpointStatus = nativeBenchmarkRun ? "Persistence disabled for explicit native benchmark." : storage.Notice,
                positionRestoreStatus = positionRestoreStatus,
                controller = Gamepad.current != null ? Gamepad.current.displayName : "No Gamepad detected",
                performance = metrics.Snapshot(gameplayCamera)
            }, true);
        }

        public void RequestSnapshot()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SDPublishSnapshot(CaptureSnapshotJson());
#else
            Debug.Log(CaptureSnapshotJson(), this);
#endif
        }

        private void OnApplicationFocus(bool focused) => WindowActivity(!focused, ref walkUnfocused);
        private void OnApplicationPause(bool paused) => WindowActivity(paused, ref walkSuspended);

        private void WindowActivity(bool inactive, ref bool blocked)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (journey != null || OfflineFilm.Requested("first-contact")) return;
#endif
            // The disposable Windows launches run in the background. A focus
            // change must not leave either Day 2 map waiting for human input.
            if (nativeBenchmarkRun || StoryRehearsing) return;
            // Walk already pauses the story. Focus and suspension can return in either order.
            bool entering = inactive && !blocked;
            blocked = inactive;
            if (walk != null) suppressInputUntilNeutral = true;
            if (inactive && humOpening) CompleteNightWrite();
            if (!inactive || !initialized) return;
            if (!progress.Paused) SetPaused(true);
            // Focus loss and suspension are separate chances to finish a failed save.
            // Repeated reports of the same inactive state do not issue writes.
            else if (entering && !benchmarkMode)
            {
                if (storyStore == null) storage.RetryPending();
                else if (StoryWritePending) FlushStory();
            }
        }
        private void OnApplicationQuit()
        {
            CompleteNightWrite();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (OfflineFilm.Requested("first-contact")) return;
            if (journey != null && storyStore == null) { JourneyStore.Cleanup(); return; }
#endif
            SaveCheckpoint();
        }
        private void OnDestroy()
        {
            luke?.Dispose();
            lyla?.Dispose();
            luna?.Dispose();
            CompleteNightWrite();
            EndWalk(false);
            CloseTour();
            EndLaunch();
            blockPanel?.Dispose();
            sound?.Dispose();
            projection?.Dispose();
            metrics?.Dispose();
        }

        private void ToggleSound()
        {
            sound.SetEnabled(!sound.Enabled);
            if (sound.Enabled && !progress.Paused && !progress.PodOpened && (signalHeard || progress.Phase == ContactPhase.Play)) sound.Signal();
        }

        private string Objective()
        {
            if (progress.Paused) return "Paused";
            if (progress.Phase == ContactPhase.Reveal) return "A signal from somewhere else";
            if (hintTime > 0) return message;
            var feet = player.transform.position;
            if (home != null && feet.x <= -7.5f) return ContactHousePlan.ReturnHint(feet.x, feet.z);
            if (progress.MapOnline) return "Signal located   /   Space Blocks";
            if (progress.ScanStored) return NearDesk ? "Connect the signal" : "Take the signal home";
            if (InScanner) return "Lyla’s scan   /   match the diamond";
            return NearPod() ? "Wake the pod" : "Follow the blue light";
        }

        private GUIStyle titleStyle;
        private GUIStyle captionStyle, compactHeading;
        private Vector2 contactScroll, missionScroll;
        private void OnGUI()
        {
            if (!initialized || benchmarkMode || nativeBenchmarkRun) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                captionStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
                captionStyle.normal.textColor = new Color(.61f, .92f, 1f);
                compactHeading = new GUIStyle(titleStyle) { fontSize = 16, padding = new RectOffset(), wordWrap = true };
            }
            if (walk != null) { DrawWalk(); return; }
            float width = Mathf.Min(470, Screen.width - 32);
            if (tour.Active)
            {
                float top = Mathf.Max(8, Screen.height - 108);
                GUI.Box(new Rect(16, top, width, 94), "");
                GUI.Label(new Rect(29, top + 3, width - 24, 30), tour.Current.Title, titleStyle);
                GUI.Label(new Rect(29, top + 31, width - 24, 21),
                    $"{tour.Index + 1} / {tour.Count}     Arrows or left stick", captionStyle);
                float size = (width - 36) / 3;
                if (GUI.Button(new Rect(29, top + 54, size, 29), "Previous")) ShowView(-1);
                if (GUI.Button(new Rect(34 + size, top + 54, size, 29), "Next")) ShowView(1);
                if (GUI.Button(new Rect(39 + size * 2, top + 54, size, 29), "Exit   /   Esc")) CloseTour();
                return;
            }
            bool mission = MissionAvailable && !progress.Paused && progress.Phase == ContactPhase.Play;
            float contentHeight = progress.Paused ? (MissionAvailable ? 348 : 292) : mission ? 137 : 110;
            contentHeight += showMetrics ? 52 : 0;
            var layout = new ContactPanelLayout(Screen.width, Screen.height, contentHeight, mission ? 16 : 18);
            if (planData != null && !progress.Paused && board == null &&
                (progress.Phase == ContactPhase.Reveal || progress.Stage == BlocksStage.Install || progress.BuilderBugsUnlocked))
            {
                string walkLabel = progress.Phase == ContactPhase.Reveal ? "Walk through home   /   R" : "Walk through home";
                if (layout.WalkWidth < 191) walkLabel = progress.Phase == ContactPhase.Reveal ? "Walk  /  R" : "Walk";
                if (GUI.Button(new Rect(16, layout.WalkTop, layout.WalkWidth, 31), walkLabel))
                { BeginWalk(); return; }
            }
            if (mission)
            {
                DrawMission(width, layout, contentHeight);
                DrawSessionControls();
                return;
            }
            if (progress.Phase == ContactPhase.Play && !progress.Paused && InScanner)
            {
                DrawScanner();
                DrawSessionControls();
                return;
            }
            float height = layout.Height, y = layout.Top;
            Color prior = GUI.color;
            GUI.color = new Color(.015f,.045f,.09f,.87f);
            GUI.DrawTexture(new Rect(16, y, width, height), Texture2D.whiteTexture);
            GUI.color = new Color(.36f,.94f,.98f);
            GUI.DrawTexture(new Rect(16, y, 3, height), Texture2D.whiteTexture);
            GUI.color = prior;
            GUILayout.BeginArea(new Rect(32, y + 6, width - 32, height - 8));
            bool narrow = Screen.width < 440;
            bool scroll = layout.Scroll || narrow;
            if (scroll) contactScroll = GUILayout.BeginScrollView(contactScroll);
            else contactScroll = Vector2.zero;
            GUILayout.Label(narrow ? "SPACE DRAGON · FIRST CONTACT" : "S P A C E   D R A G O N     /     FIRST CONTACT", captionStyle);
            GUILayout.Label(Objective(), narrow ? compactHeading : titleStyle);
            if (progress.Paused)
            {
                if (GUILayout.Button("Resume   /   Esc")) SetPaused(false);
                if (planData != null && GUILayout.Button(narrow ? "Walk through home" : "Walk through home   /   Two levels")) BeginWalk();
                if (home != null && GUILayout.Button(narrow ? "House tour   /   R" : "House tour   /   R or right stick press")) OpenTour();
                if (MissionAvailable) DrawMissionPause();
                if (!progress.AtSchool && board == null && GUILayout.Button("Replay arrival")) { SetPaused(false); ReplayReveal(); }
                reducedMotion = GUILayout.Toggle(reducedMotion, "Less motion");
                movement.ReducedMotion = reducedMotion;
                showMetrics = GUILayout.Toggle(showMetrics, "Frame measurements");
                GUILayout.Label(storage.Notice);
            }
            else if (progress.Phase == ContactPhase.Reveal) GUILayout.Label("Space or Cross to skip", captionStyle);
            else if (progress.ScanStored && !progress.MapOnline && !turningHome && suppressInputUntilNeutral)
                GUILayout.Label("Release held controls to walk.", captionStyle);
            else GUILayout.Label(progress.MapOnline
                ? (narrow ? "Space to replay the signal" : "First Contact complete. Space to replay the signal.")
                : (progress.ScanStored ? NearDesk : NearPod()) ? "Space or Cross to interact"
                : (narrow ? "WASD or stick · R to face forward" : "WASD or left stick to walk     R to face forward"), captionStyle);
            if (showMetrics) GUILayout.Label(metricLabel);
            if (scroll) GUILayout.EndScrollView();
            GUILayout.EndArea();
            DrawSessionControls();
        }

        private GUIStyle scanTitle, scanGuide, scanButton;
        private readonly GUIContent fittedText = new GUIContent();

        private void FitLabel(Rect area, string text, GUIStyle style, int size)
        {
            fittedText.text = text;
            style.fontSize = size;
            while (style.fontSize > 11 && style.CalcHeight(fittedText, area.width) > area.height)
                style.fontSize--;
            GUI.Label(area, fittedText, style);
        }

        private void DrawScanner()
        {
            if (scanTitle == null)
            {
                scanTitle = new GUIStyle(titleStyle) { wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
                scanGuide = new GUIStyle(captionStyle) { wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
                scanButton = new GUIStyle(GUI.skin.button) { padding = new RectOffset(3, 3, 0, 2) };
            }
            var layout = new ContactScanLayout(Screen.width, Screen.height, showMetrics);
            int left = layout.ContentLeft, width = layout.ContentWidth;
            Color prior = GUI.color;
            GUI.color = new Color(.015f, .045f, .09f, .96f);
            GUI.DrawTexture(new Rect(ContactScanLayout.Left, layout.Top, layout.Width, layout.Height), Texture2D.whiteTexture);
            GUI.color = prior;
            FitLabel(new Rect(left, layout.Top + 3, width, layout.TitleHeight), Objective(), scanTitle, 20);

            scanButton.fontSize = layout.ChoiceWidth < 100 ? 12 : 14;
            for (int i = 0; i < 3; i++)
            {
                string name = i == 0 ? "Bar" : i == 1 ? "Diamond" : "Wave";
                var choice = new Rect(layout.ChoiceLeft(i), layout.ChoiceTop, layout.ChoiceWidth, layout.ChoiceHeight);
                bool selected = panel == i;
                if (GUI.Button(choice, selected ? "[ " + name + " ]" : name, scanButton))
                {
                    panel = i;
                    TryInteract();
                }
                if (!selected) continue;
                GUI.color = new Color(.36f, .94f, .98f);
                GUI.DrawTexture(new Rect(choice.x + 3, choice.yMax - 4, choice.width - 6, 3), Texture2D.whiteTexture);
                GUI.color = prior;
            }
            string guide = suppressInputUntilNeutral ? "Release held controls to aim." :
                "Left / right to aim     Space or Cross to scan";
            FitLabel(new Rect(left, layout.GuideTop, width, layout.GuideHeight), guide, scanGuide, 13);
            if (showMetrics)
                FitLabel(new Rect(left, layout.MetricsTop, width, layout.MetricsHeight), metricLabel, scanGuide, 13);
        }

        private void DrawSessionControls()
        {
            var controls = new Rect(Screen.width - 215, 16, 199, 30);
            if (storyLayout != null) controls = storyLayout(controls);
            if (GUI.Button(new Rect(controls.x, controls.y, 105, 30), sound.Enabled ? "M   Sound on" : "M   Sound off"))
                ToggleSound();
            if (GUI.Button(new Rect(controls.x + 113, controls.y, 86, 30), progress.Paused ? "Resume" : "Pause")) SetPaused(!progress.Paused);
        }
    }
}
