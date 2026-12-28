using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using SpaceDragon.TownDrive.UnityRuntime;

namespace SpaceDragon.TownDrive.Runtime
{
    [Serializable] public sealed class TownDriveSnapshot
    {
        public string scene="TownDrive", checkpointId, street, cameraMode, saveStatus, error;
        public string graphicsDeviceType,graphicsDeviceName,graphicsDeviceVersion,processorType;
        public bool ready, paused, completed, assist, cabinVisible;
        public double elapsed, x,z,yaw,speed,routeS,lookYaw,bonkSeconds,frontGlazingAlpha;
        public string[] visited;
        public string departurePhase;
        public string afternoonPhase, afternoonProgress;
        public bool gardenRoute, atStore, inGarden, inReach, recovered, savedFind;
        public double gardenX, gardenZ, searchDistance;
        public double entryDoor, driverDoor, walkDistance;
        public string turnId, turnDirection, turnDestination, nextSignal;
        public double turnMetres, signalMetres;
        public int dampRoads, wetGutters, freshLeaves;
        public int trafficCount,pedestrianCount,visibleTraffic,visiblePedestrians,ticks,frames,dashboardMph,frameSampleCount;
        public float meanFrameMs,p95FrameMs;
        public bool rearViewActive,rearViewSupported;
        public int rearViewCaptures;
        public float rearViewCaptureCpuMs;
        public double frameSeconds,droppedSeconds,displayedYaw,displayedSpeed;
        public Vector3 displayedCarPosition,cameraPosition,cabinEyeLocal;
        public RouteSample targetAhead;
        public double recommendedSpeed;
        public DriveTrafficSnapshot[] traffic;
        public DriveWalkerSnapshot[] pedestrians;
        public DriveSignalSnapshot[] signals;
    }
    [Serializable] public struct DriveTrafficSnapshot { public string id,kind; public double x,z,yaw,speed,s; public int direction,lane; public bool braking; }
    [Serializable] public struct DriveWalkerSnapshot { public string id; public double x,y,z,walkPhase,footHeight;public int animationFrame; }
    [Serializable] public struct DriveSignalSnapshot { public string id,phase; public double s; }

    /// <summary>Detailed scene host. Transform animation observes the same interpolated pose as the camera.</summary>
    [DisallowMultipleComponent]
    public sealed partial class TownDriveExperience : MonoBehaviour
    {
        [SerializeField] private TextAsset routeData;
        [SerializeField] private Transform playerRoot;
        [SerializeField] private Camera driveCamera;
        [SerializeField] private GameObject[] trafficTemplates=Array.Empty<GameObject>();
        [SerializeField] private GameObject[] pedestrianTemplates=Array.Empty<GameObject>();
        [SerializeField] private AnimationClip[] pedestrianWalks=Array.Empty<AnimationClip>();
        [SerializeField] private DriveObstacle[] sceneObstacles=Array.Empty<DriveObstacle>();
        [SerializeField] private RenderPipelineAsset townDrivePipeline;
        private RenderPipelineAsset previousDefaultPipeline,previousQualityPipeline;
        private bool ownsPipeline;
        private TownDriveSession session;
        private TownDriveSave save;
        private TownDriveRearView rearView;
        private readonly TownDriveInputLatch inputLatch=new TownDriveInputLatch();
        private DriveInput controls;
        private readonly List<Transform> spinWheels=new List<Transform>();
        private readonly List<(Transform pivot, Vector3 center, Quaternion neutral)> axles
            = new List<(Transform, Vector3, Quaternion)>(4);
        private readonly DriveRide ride = new DriveRide();
        private TownDriveRoadSound roadSound;
        private TownDriveLightPass lightPass;
        private TownDriveWildlife wildlife;
        private TownDriveStreetscape streetscape;
        private TownDrivePlanting planting;
        private TownDriveSurfaces surfaces;
        private bool steadyCamera;
        private bool smoothMotion, renderPending;
        private TownDriveCameraSpring cameraSpring;
        private DrivePose displayedLot;
        private DriveParking displayedParking;
        private double displayedParkingTime;
        private Vector3 lastWheelGround;
        private DriveChase chase;
        private readonly List<(DrivePedestrian person, DrivePedestrianPose pose, double distance)> nearby
            = new List<(DrivePedestrian, DrivePedestrianPose, double)>();
        private readonly Dictionary<Transform,Quaternion> wheelBases=new Dictionary<Transform,Quaternion>();
        private TownDriveCockpit cockpit;
        private Transform steeringWheel,headrest;
        private TownDriveDashboard dashboard;
        private readonly TownDriveAfterRain afterRain = new TownDriveAfterRain();
        private readonly TownDriveNavigator navigator = new TownDriveNavigator();
        private Quaternion steeringBase;
        private readonly Dictionary<string,GameObject> trafficModels=new Dictionary<string,GameObject>(),walkerModels=new Dictionary<string,GameObject>();
        private readonly Dictionary<string,TrafficAppearance> trafficAppearance=new Dictionary<string,TrafficAppearance>();
        private TownDrivePedestrianGrounding[] walkerGrounding=Array.Empty<TownDrivePedestrianGrounding>();
        private readonly Dictionary<string,int> sampledWalkFrames = new Dictionary<string,int>();
        private readonly List<DriveTrafficSnapshot> trafficSnapshot=new List<DriveTrafficSnapshot>();
        private readonly List<DriveWalkerSnapshot> walkerSnapshot=new List<DriveWalkerSnapshot>();
        private readonly HashSet<string> activeTraffic=new HashSet<string>(),activeWalkers=new HashSet<string>();
        private readonly List<SignalMaterial> signalMaterials=new List<SignalMaterial>();
        private readonly List<Material> frontGlazingMaterials=new List<Material>();
        private sealed class SignalMaterial
        {
            public int signalIndex;
            public string phase;
            public Material material;
            public Color color;
            public bool? lit;
        }
        private static readonly string[] BaseColors={"_BaseColor","_Color","baseColorFactor"};
        private static readonly string[] EmissiveColors={"_EmissionColor","emissiveFactor"};
        private bool cabin,ready,confirmFreshStart;
        private double lookYaw,lookVelocity,visualSteer,visualSteerVelocity,wheelSpin,framedSpeed;
        private float lookInput,lastFrameSeconds;
        private readonly float[] frameSamples=new float[240];
        private int frameSampleCount,frameSampleIndex;
        private int frames;
        private string error="";
        private DrivePose renderedPose;
        private GUIStyle titleStyle,bodyStyle;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool reviewInputActive;
        private DriveInput reviewInput;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void TownDriveReceiveSnapshot(string json);
#endif
        public TownDriveSession Session=>session;
        private ITownDrivePreferences storyStore;
        private Func<bool> storyReturn;
        private Func<Rect, Rect> storyLayout;
        private bool returnPending;
        public bool StoryReady => ready && storyStore != null;

        public void UseStorySlot(ITownDrivePreferences store, bool lessMotion, Func<bool> returned, Func<Rect, Rect> layout)
        {
            if (session != null) throw new InvalidOperationException("Set the story slot before Start.");
            storyStore = store ?? throw new ArgumentNullException(nameof(store));
            storyReturn = returned ?? throw new ArgumentNullException(nameof(returned));
            storyLayout = layout;
            steadyCamera = lessMotion;
        }

        public void SetStoryMotion(bool lessMotion) => steadyCamera = lessMotion;
        public bool FlushStory()
        {
            if (!StoryReady) return true;
            RetryPendingSaves();
            if (returnPending && session.Find.Saved && storyReturn()) returnPending = false;
            return !returnPending && !save.WritePending && (!session.Find.Found || session.Find.Saved);
        }

        public void ConfigurePipeline(RenderPipelineAsset pipeline)=>townDrivePipeline=pipeline;
        public void Configure(TextAsset data,Transform car,Camera camera,GameObject[] traffic,GameObject[] pedestrians,AnimationClip[] walks,DriveObstacle[] obstacles=null)
        {
            routeData=data;playerRoot=car;driveCamera=camera;trafficTemplates=traffic??Array.Empty<GameObject>();pedestrianTemplates=pedestrians??Array.Empty<GameObject>();
            pedestrianWalks=walks??Array.Empty<AnimationClip>();sceneObstacles=obstacles??Array.Empty<DriveObstacle>();
        }
        private void Start()
        {
            try
            {
                if(townDrivePipeline!=null)
                {
                    previousDefaultPipeline=GraphicsSettings.defaultRenderPipeline;previousQualityPipeline=QualitySettings.renderPipeline;
                    GraphicsSettings.defaultRenderPipeline=townDrivePipeline;QualitySettings.renderPipeline=townDrivePipeline;ownsPipeline=true;
                }
                if(playerRoot==null||driveCamera==null)throw new InvalidOperationException("Town Drive scene has no car or camera binding.");
                smoothMotion = Environment.GetEnvironmentVariable("SD_TOWN_MOTION") == "1";
                var data=SelectDriveData(routeData);var simulation=new DriveSimulation(new DriveRoute(data.route));
                ITownDrivePreferences preferences = JourneyPreferences();
                save = new TownDriveSave(preferences, simulation);
                var find = PrologueRequested ? null : new DriveGardenSave(preferences.Read, preferences.Write, preferences.Flush);
                session = new TownDriveSession(data, PrologueRequested ? null : save.Load(), sceneObstacles, find);
                if (PrologueRequested) OpenAfternoon(data.route.prologueStops, preferences);
                if (save.ResumeGardenRoute) session.SetJourneyGuide(true);
                session.CheckpointChanged+=OnCheckpointChanged;
                walkerGrounding=new TownDrivePedestrianGrounding[pedestrianTemplates.Length];
                for(int i=0;i<pedestrianTemplates.Length;i++)
                {
                    if(i>=pedestrianWalks.Length)throw new InvalidOperationException("Pedestrian template has no corresponding walk clip.");
                    walkerGrounding[i]=TownDrivePedestrianGrounding.Bake(pedestrianTemplates[i],pedestrianWalks[i],smoothMotion);
                }
                foreach(var node in playerRoot.GetComponentsInChildren<Transform>(true))
                {
                    if(node.name.StartsWith("drive.car.wheel-spin.",StringComparison.Ordinal)){spinWheels.Add(node);wheelBases[node]=node.localRotation;}
                    if (node.name.StartsWith("drive.car.wheel-steer.", StringComparison.Ordinal))
                        axles.Add((node, playerRoot.InverseTransformPoint(node.position),
                            Quaternion.Inverse(playerRoot.rotation) * node.rotation));
                    if(node.name=="drive.car.steering-wheel"){steeringWheel=node;steeringBase=node.localRotation;}
                    if(node.name=="drive.car.driver-headrest")headrest=node;
                }
                roadLook = TownDriveRoadLook.Read();
                afterRain.RoadContrast = roadLook.Contrast;
                dashboard=TownDriveDashboard.Create(playerRoot);
                cockpit=new TownDriveCockpit(playerRoot,steeringWheel,dashboard?.Root);
                rearView=playerRoot.GetComponent<TownDriveRearView>();
                BindParkedModels();
                BindFrontGlazing();BindSignalMaterials();driveCamera.nearClipPlane=.06f;driveCamera.farClipPlane=620;
                BuildStorefront();
                InstallMap(data);
                surfaces = new TownDriveSurfaces(transform, roadLook.Contrast);
                if (data.schemaVersion == 2)
                {
                    InstallPavementWear(simulation.Route, surfaces.StreetAggregate);
                }
                streetscape = new TownDriveStreetscape(transform, session.Simulation.Route, GardenOrigin);
                planting = new TownDrivePlanting(transform, session.Simulation.Route);
                roadSound = new TownDriveRoadSound(transform, driveCamera.transform);
                lightPass = new TownDriveLightPass(transform, playerRoot, driveCamera.transform,
                    roadLook.Contrast && session.Afternoon != null);
                if (data.schemaVersion == 2) InstallPalmettoAtmosphere();
                wildlife = new TownDriveWildlife(transform, session.Simulation.Route);
                if (session.Afternoon == null)
                {
                    // Avoid a synchronous mesh build and sound synthesis at
                    // the turn-in. If unavailable, retain the on-demand retry.
                    try { PrepareGarden(); }
                    catch (Exception e) { Debug.LogWarning("Garden warmup deferred: " + e.Message, this); }
                }
                ApplyCabinVisibility();
                ready = true;
                // A fresh native game opens inside the house. Older WebGL
                // comparison and existing road checkpoints keep their spawn.
#if !UNITY_WEBGL || UNITY_EDITOR
                if (session.AtHome && !session.State.completed && !save.Restored) WalkFromHome();
                else
#endif
                {
                    if (session.Guide != null || session.Afternoon != null)
                    {
                        leftHome = true;
                        cabin = true;
                        departureSound = new TownDriveDepartureSound(playerRoot, driveCamera.transform);
                        departureSound.StartDriving();
                        ApplyCabinVisibility();
                    }
                    Render(0,true);
                    RequestSnapshot();
                }
                StartJourneyCheck();
            }
            catch(Exception exception)
            {
                ready=false;
                error=exception.Message;
                Debug.LogException(exception,this);
                RequestSnapshot();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (OfflineFilm.Requested("town-drive")) OfflineFilm.Fail("Town Drive startup failed.");
#endif
                if (CheckingJourney) Application.Quit(1);
            }
        }
        private void OnCheckpointChanged(DriveState state)
        {
            if (session.Afternoon != null) return;
            session.Find.RetryPending();
            save.Save(state, session.Guide?.Enabled == true);
        }

        private void RetryPendingSaves()
        {
            if (!ready || CheckingJourney) return;
            if (session.Afternoon != null) { SaveAfternoon(); return; }
            session.Find.RetryPending();
            save.RetryPending();
        }
        private static bool Down(UnityEngine.InputSystem.Controls.ButtonControl a,UnityEngine.InputSystem.Controls.ButtonControl b)=>a.isPressed||b.isPressed;
        private void Update()
        {
            if(!ready || CheckingJourney)return;
            frames++;lastFrameSeconds=Time.unscaledDeltaTime;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (offlineJourney) lastFrameSeconds = 1f / 60;
#endif
            frameSamples[frameSampleIndex]=lastFrameSeconds*1000;frameSampleIndex=(frameSampleIndex+1)%frameSamples.Length;
            frameSampleCount=Math.Min(frameSamples.Length,frameSampleCount+1);
            var keyboard=Keyboard.current;
            bool hasInput = keyboard != null, physicalDrivingKeyHeld = false;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (realtimeJourney != null)
            {
                keyboard = null;
                hasInput = true;
                ReadJourneyPedals();
            }
            else
#endif
            if(keyboard!=null)
            {
                if (keyboard.mKey.wasPressedThisFrame) steadyCamera = !steadyCamera;
                bool escape = storyStore == null && keyboard.escapeKey.wasPressedThisFrame;
                bool use = keyboard.fKey.wasPressedThisFrame;
                if (session.Garden != null && escape && !session.Paused) { LeaveStore(); return; }
                if (escape || (storyStore == null && keyboard.pKey.wasPressedThisFrame)) TogglePause();
                else if (session.Garden != null) {
                    if (!session.Paused && (use || keyboard.spaceKey.wasPressedThisFrame)) UseGarden();
                    GardenLook(keyboard);
                }
                else if (!session.Paused) {
                    if(keyboard.cKey.wasPressedThisFrame)CycleCamera();
                    if(keyboard.rKey.wasPressedThisFrame)ResetCheckpoint();
                    if (session.Afternoon != null && session.Departure == null)
                    {
                        if (use || keyboard.spaceKey.wasPressedThisFrame) session.Interact();
                        if (keyboard.enterKey.wasPressedThisFrame) NextApproach();
                    }
                    else if (use && session.Departure == null)
                    {
                        if (session.CanVisit) { ParkAtStore(); return; }
                        if (!session.ByStore) ToggleAssist();
                    }
                }
                controls=new DriveInput {throttle=Down(keyboard.wKey,keyboard.upArrowKey)?1:0,brake=Down(keyboard.sKey,keyboard.downArrowKey)?1:0,
                    steer=(Down(keyboard.dKey,keyboard.rightArrowKey)?1:0)-(Down(keyboard.aKey,keyboard.leftArrowKey)?1:0),handbrake=keyboard.spaceKey.isPressed};
                physicalDrivingKeyHeld=Down(keyboard.wKey,keyboard.upArrowKey)||Down(keyboard.sKey,keyboard.downArrowKey)||
                    Down(keyboard.aKey,keyboard.leftArrowKey)||Down(keyboard.dKey,keyboard.rightArrowKey)||keyboard.spaceKey.isPressed;
                lookInput = session.Paused ? 0 : TownDriveInputLatch.LookAxis(keyboard.qKey.isPressed, keyboard.eKey.isPressed);
            }
            else{controls=new DriveInput();lookInput=0;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (reviewInputActive)
            {
                controls = reviewInput;
                physicalDrivingKeyHeld = false;
                hasInput = true;
            }
#endif
            if (hasInput) controls = inputLatch.FilterFor(session, controls, physicalDrivingKeyHeld);
            if(keyboard!=null && session.Garden == null)WalkInput(keyboard);
            if(session.Paused){controls=new DriveInput();lookInput=0;}
            session.Advance(lastFrameSeconds,controls);
            if (session.Afternoon != null && !session.Paused) SaveAfternoon();
            if (session.ReadyForRoad) { LeaveStore(); return; }
            if (smoothMotion) renderPending = true;
            else Render(lastFrameSeconds);
        }
        private void LateUpdate()
        {
            // Ordinary play and the real-time route advance authority in
            // Update. A cut or explicit rehearsal step renders synchronously.
            if (renderPending && ready) Render(lastFrameSeconds);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (SlotPhoto.Active) UpdatePhotoSubject();
#endif
        }
        private void ReleaseInput()
        {
            controls=new DriveInput();lookInput=0;lookYaw=lookVelocity=0;inputLatch.Clear();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            reviewInputActive=false;reviewInput=new DriveInput();
#endif
        }
        public void TogglePause()
        {
            if (!ready) return;
            confirmFreshStart = false;
            ReleaseInput();
            session.SetPaused(!session.Paused);
            if (session.Paused) RetryPendingSaves();
            Render(0);
        }
        public void Resume(){if(ready&&session.Paused)TogglePause();}
        public void ResetCheckpoint()
        {
            if (!ready || session.Garden != null) return;
            if (session.Afternoon != null && session.Departure == null) return;
            ReleaseInput();
            session.Reset();
            if (session.Departure != null) { ResetWalkView(); return; }
            // Teleporting from the pause menu must discard the previous turn.
            // Ordinary focus loss also requests a snap but keeps the same pose.
            chase = default;
            framedSpeed = visualSteer = visualSteerVelocity = 0;
            ride.Update(session.State.Pose(), 0, false, true, false);
            Render(0, true);
            RequestSnapshot();
        }
        public void CycleCamera(){if(!ready||session.Departure!=null||session.Garden!=null)return;cabin=!cabin;lookYaw=lookVelocity=0;lookInput=0;ApplyCabinVisibility();Render(0);}
        public void ToggleAssist()
        {
            if (!ready || session.Garden != null || session.Departure != null) return;
            if (session.Guide != null)
            {
                session.Guide.Enabled = !session.Guide.Enabled;
                OnCheckpointChanged(session.State);
            }
            else session.SetAssist(!session.State.assist);
        }
        private void OnApplicationFocus(bool focused) { if (!focused) SuspendDrive(); }
        private void OnApplicationPause(bool paused) { if (paused) SuspendDrive(); }
        private void OnApplicationQuit()
        {
            if (StoryReady) FlushStory();
            else RetryPendingSaves();
        }

        private void SuspendDrive()
        {
            if (!ready || CheckingJourney) return;
            ReleaseInput();
            session.SetPaused(true);
            RetryPendingSaves();
            // Focus loss freezes the spring. A checkpoint reset still cuts.
            Render(0, !smoothMotion);
        }
        private void ApplyCabinVisibility()
        {
            if(headrest!=null)headrest.gameObject.SetActive(!cabin);
            Color color;ColorUtility.TryParseHtmlString(cabin?"#c3d2d3":"#273840",out color);color=color.linear;color.a=cabin?.10f:.55f;
            foreach(var material in frontGlazingMaterials)foreach(string property in BaseColors)
                if(material.HasProperty(property))material.SetColor(property,BaseColorForProperty(property,color));
        }
        private static Color BaseColorForProperty(string property,Color linear)
        {
            // glTFast ShaderGraphMaterialGenerator writes baseColorLinear.gamma
            // to its baseColorFactor; its shader performs the conversion back.
            // Standard/URP aliases retain the existing linear-color convention.
            return property=="baseColorFactor"?linear.gamma:linear;
        }
        private void BindFrontGlazing()
        {
            var replacements=new Dictionary<Material,Material>();
            foreach(var renderer in playerRoot.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;bool changed=false;
                for(int i=0;i<materials.Length;i++)
                {
                    var source=materials[i];if(source==null||!source.name.StartsWith("drive.car.clear-front-glazing",StringComparison.Ordinal))continue;
                    if(!replacements.TryGetValue(source,out var copy)){copy=new Material(source);replacements[source]=copy;frontGlazingMaterials.Add(copy);}
                    materials[i]=copy;changed=true;
                }
                if(changed)renderer.sharedMaterials=materials;
            }
        }
        private void PoseVan(Vector3 ground, Quaternion yaw, double dt, bool snap)
        {
            bool parked = session.Garden != null;
            ride.Update(renderedPose, dt, session.Paused, snap, parked || session.Departure?.OnFoot == true);
            if (session.LotDrive)
            {
                var transit = displayedLot;
                ground = new Vector3((float)transit.x, (float)DrivePlazaLane.Height(transit.x, transit.z), (float)transit.z);
                yaw = Quaternion.Euler(0, (float)transit.yaw * Mathf.Rad2Deg, 0);
            }
            else if (parked)
            {
                ground = GardenOrigin + new Vector3((float)DriveParking.VanX, 0, (float)displayedParking.VanZ);
                yaw = Quaternion.identity;
            }
            else ground.y = TownDriveLightPass.ApronLift(ground);

            if (smoothMotion)
            {
                // Match wheel travel to the displayed axle plane, including
                // braking, reversing and frames between simulation ticks.
                var delta = ground - lastWheelGround;
                if (!snap && !session.Paused && dt > 0 && delta.sqrMagnitude < 25)
                    wheelSpin = (wheelSpin + Vector3.Dot(delta, yaw * Vector3.forward) / .37) % (Math.PI * 2);
                lastWheelGround = ground;
            }

            // At a table crest the two axles can be on different grades.
            // Fit the body to the four contact patches. Keep each tire on
            // the actual surface even when one wheel crosses a corner first.
            var plane = yaw;
            if (session.LotDrive && axles.Count == 4)
            {
                float sum = 0, frontMinusRear = 0, rightMinusLeft = 0;
                float wheelbase = 0, track = 0;
                foreach (var wheel in axles)
                {
                    var center = ground + yaw * wheel.center;
                    float level = (float)DrivePlazaLane.Height(center.x, center.z);
                    sum += level;
                    frontMinusRear += Mathf.Sign(wheel.center.z) * level;
                    rightMinusLeft += Mathf.Sign(wheel.center.x) * level;
                    wheelbase += Mathf.Abs(wheel.center.z);
                    track += Mathf.Abs(wheel.center.x);
                }
                ground.y = sum * .25f;
                plane *= Quaternion.Euler(-Mathf.Atan2(frontMinusRear,wheelbase) * Mathf.Rad2Deg, 0,
                    Mathf.Atan2(rightMinusLeft,track) * Mathf.Rad2Deg);
            }

            // Pivot around the axle plane. Tire spin lives on a child of each
            // steering pivot. Neither mesh inherits the sprung body's lean.
            var body = plane * Quaternion.Euler((float)ride.PitchDegrees, 0, (float)ride.RollDegrees);
            var pivot = Vector3.up * .37f;
            playerRoot.SetPositionAndRotation(ground + pivot - body * pivot + Vector3.up * (float)ride.LiftMetres, body);
            var steer = Quaternion.AngleAxis((float)(visualSteer * .42 * Mathf.Rad2Deg), Vector3.up);
            foreach (var wheel in axles)
            {
                var spinAxis = plane * wheel.neutral;
                if (wheel.center.z > 0) spinAxis *= steer;
                var center = ground + yaw * wheel.center;
                if (session.LotDrive)
                    center.y = wheel.center.y + (float)DrivePlazaLane.Height(center.x, center.z);
                wheel.pivot.SetPositionAndRotation(center, spinAxis);
            }
        }

        private void Render(double dt,bool snap=false)
        {
            renderPending = false;
            renderedPose=snap?session.State.Pose():session.Presentation();
            var position=new Vector3((float)renderedPose.x,0,(float)renderedPose.z);var rotation=Quaternion.Euler(0,(float)(renderedPose.yaw*Mathf.Rad2Deg),0);
            UpdateStorefront();

            double lotSteer = session.LotSteer;
            if (session.Garden != null)
            {
                bool interpolate = smoothMotion && !snap;
                displayedLot = interpolate ? session.PresentLot(out lotSteer) : session.LotPose;
                displayedParkingTime = session.ParkingSeconds;
                if (interpolate && !session.LotDrive && !session.OnStoreWalk)
                    displayedParkingTime = Math.Max(0, Math.Min(DriveParking.Duration, displayedParkingTime +
                        (session.Reboarding ? .9 : -1) * session.PresentationLag));
                displayedParking = new DriveParking(displayedParkingTime, session.Reboarding);
            }
            double displayedSpeed = session.LotDrive ? displayedLot.speed :
                session.Garden == null ? renderedPose.speed : displayedParking.Speed;
            if (!session.Paused) returnFade = Mathf.Max(0, returnFade - (float)dt * 2.3f);
            bool roadChase = !steadyCamera && !cabin && session.Garden == null && session.Departure == null;
            double desiredLook = lookInput * DriveChase.LookLimit;
            if (roadChase && !snap)
                lookYaw = DriveChase.Look(lookYaw, ref lookVelocity, desiredLook, dt);
            else
            {
                lookVelocity = 0;
                double weight = snap ? 1 : 1 - Math.Exp(-Math.Min(.1, dt) * 14);
                lookYaw += (desiredLook - lookYaw) * weight;
            }
            if (!session.Paused) framedSpeed+=(Math.Min(1,Math.Abs(renderedPose.speed)/25)-framedSpeed)*(snap?1:1-Math.Exp(-Math.Min(.1,dt)*7));
            double targetSteer = session.LotDrive ? session.LotSteer : session.Garden != null ? 0 :
                session.Departure?.WheelTurn ?? session.Afternoon?.Steering ?? session.Guide?.Steering ?? controls.steer;
            if(snap){visualSteer=targetSteer;visualSteerVelocity=0;}else visualSteer=DrivePresentation.SmoothSteering(visualSteer,ref visualSteerVelocity,targetSteer,dt,session.Paused);
            if(!session.Paused)wheelSpin=(wheelSpin+displayedSpeed*Math.Min(.1,dt)/.37)%(Math.PI*2);
            PoseVan(position, rotation, dt, snap);
            foreach(var wheel in spinWheels)wheel.localRotation=wheelBases[wheel]*Quaternion.AngleAxis((float)(wheelSpin*Mathf.Rad2Deg),Vector3.right);
            if(steeringWheel!=null)steeringWheel.localRotation=steeringBase*Quaternion.AngleAxis((float)(-visualSteer*2.25*Mathf.Rad2Deg),Vector3.forward);
            chase.Update(renderedPose.speed, ride.RollDegrees, lookYaw, dt, roadChase, session.Paused, snap, driveCamera.aspect);
            var frame=TownDriveCameraFrame.At(renderedPose,cabin,lookYaw,steadyCamera ? 0 : framedSpeed,chase);
            if (cabin && session.Garden == null)
            {
                frame.position = playerRoot.TransformPoint(TownDriveCameraFrame.DriverEye);
                if (!steadyCamera) frame.rotation = playerRoot.rotation * Quaternion.Euler(0, (float)lookYaw * Mathf.Rad2Deg, 0);
            }
            if (session.Garden != null) frame = GardenFrame((float)dt);
            else DepartureFrame(ref frame,(float)dt);
            afternoonView?.Present(session, playerRoot, ref frame);
            driveCamera.transform.SetPositionAndRotation(frame.position,frame.rotation);driveCamera.fieldOfView=frame.fieldOfView;
            streetscape?.Tick(frame.position, leftHome && entry != null);
            planting?.Tick(frame.position, leftHome && entry != null, session.Paused ? 0 : (float)dt);
            bool close = cabin || (frame.position-playerRoot.position).sqrMagnitude < 25;
            cockpit.Show(close, session.CabinPowered);
            bool inPark = (session.Departure?.OnFoot == true || session.Garden != null && !session.LotDrive ||
                afternoonView != null && Math.Abs(session.State.speed) < .01) && Math.Abs(displayedSpeed) < .01;
            dashboard?.Update(displayedSpeed, inPark);
            TickMappedRoad();
            if (session.Garden == null) RenderPopulation();
            roadSound?.Tick(trafficSnapshot, session.Departure, displayedSpeed, cabin,
                session.Paused, session.Garden != null && !session.LotDrive, (float)dt, snap);
            wildlife?.Tick(renderedPose, session.State.elapsedSeconds, session.Garden == null);
            lightPass?.Tick((float)dt, session.Paused, snap,
                session.Garden != null ? displayedParking.Door : session.Departure?.DriverDoor ?? 0, session.LotDrive);
            rearView?.Tick(cabin && session.CabinPowered, session.Paused);
            foreach(var light in signalMaterials)
            {
                if(light.signalIndex<0)continue;
                var signal=session.Traffic.Signals[light.signalIndex];
                bool on=DriveTraffic.Phase(signal,session.Traffic.ElapsedSeconds)==light.phase;
                if(light.lit==on)continue;
                light.lit=on;
                var color=light.color*(on?.8f:.035f);color.a=1;
                foreach(string property in BaseColors)if(light.material.HasProperty(property))light.material.SetColor(property,BaseColorForProperty(property,color));
                foreach(string property in EmissiveColors)if(light.material.HasProperty(property))light.material.SetColor(property,light.color*(on?1.1f:0));
            }
        }
        private void BindSignalMaterials()
        {
            var replacements=new Dictionary<Material,Material>();
            var scene = gameObject.scene;
            afterRain.ApplyLighting(scene);
            var renderers = new List<Renderer>();
            var materials = new List<Material>(8);
            foreach (var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, renderers);
                foreach (var renderer in renderers)
                {
                    renderer.GetSharedMaterials(materials);
                    Bind(renderer);
                }
            }
            void Bind(Renderer renderer)
            {
                bool changed = false;
                for(int i=0;i<materials.Count;i++)
                {
                    var source=materials[i];if(source==null)continue;int marker=source.name.IndexOf(".signal.traffic-signal.",StringComparison.Ordinal);if(marker<0)continue;
                    if(!replacements.TryGetValue(source,out var copy))
                    {
                        string suffix=source.name.Substring(marker+8);string phase=suffix.EndsWith(".red",StringComparison.Ordinal)?"red":suffix.EndsWith(".amber",StringComparison.Ordinal)?"amber":suffix.EndsWith(".green",StringComparison.Ordinal)?"green":null;
                        if(phase==null)continue;string id=suffix.Substring(0,suffix.Length-phase.Length-1);copy=new Material(source);copy.EnableKeyword("_EMISSION");copy.EnableKeyword("_EMISSIVE");replacements[source]=copy;
                        Color color;ColorUtility.TryParseHtmlString(phase=="red"?"#ff3924":phase=="amber"?"#ffc444":"#52e786",out color);
                        int index=Array.FindIndex(session.Traffic.Signals,item=>item.id==id);
                        signalMaterials.Add(new SignalMaterial{signalIndex=index,phase=phase,material=copy,color=color.linear});
                    }
                    materials[i]=copy;changed=true;
                }
                afterRain.Bind(renderer, materials, changed);
            }
        }
        private GameObject TrafficTemplate(string kind)
        {
            foreach(var template in trafficTemplates)if(template!=null&&template.name.IndexOf(kind,StringComparison.OrdinalIgnoreCase)>=0)return template;
            return trafficTemplates.Length>0?trafficTemplates[0]:null;
        }
        private static void DisableAutonomousAnimation(GameObject model)
        {
            foreach(var animator in model.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            foreach(var animation in model.GetComponentsInChildren<Animation>(true))animation.enabled=false;
        }
        private void RenderPopulation()
        {
            trafficSnapshot.Clear();walkerSnapshot.Clear();activeTraffic.Clear();activeWalkers.Clear();
            for(int vehicleIndex=0;vehicleIndex<session.Traffic.Vehicles.Length;vehicleIndex++)
            {
                var vehicle=session.Traffic.Vehicles[vehicleIndex];var pose=session.Traffic.PresentationPose(vehicleIndex,session.Accumulator);
                double dx = pose.x-renderedPose.x, dz = pose.z-renderedPose.z;
                if(dx*dx+dz*dz > 350*350)continue;
                if(!trafficModels.TryGetValue(vehicle.id,out var model))
                {
                    var template=TrafficTemplate(vehicle.kind);if(template==null)continue;
                    model=CreateTrafficModel(template,vehicle.kind);
                    model.name=vehicle.id;
                    DisableAutonomousAnimation(model);
                    trafficModels.Add(vehicle.id,model);
                    var appearance = BindTrafficAppearance(model,vehicle);
                    if (roadLook.Contrast)
                        appearance.contact = trafficContacts.Attach(model.transform, vehicle.kind, session.Afternoon != null);
                    trafficAppearance.Add(vehicle.id, appearance);
                }
                activeTraffic.Add(vehicle.id);if(!model.activeSelf)model.SetActive(true);model.transform.SetPositionAndRotation(new Vector3((float)pose.x,0,(float)pose.z),Quaternion.Euler(0,(float)(pose.yaw*Mathf.Rad2Deg),0));
                trafficAppearance[vehicle.id].Present(vehicle.braking, dx*dx+dz*dz);
                trafficSnapshot.Add(new DriveTrafficSnapshot{id=vehicle.id,kind=vehicle.kind,s=vehicle.s,lane=vehicle.lane,x=pose.x,z=pose.z,yaw=pose.yaw,speed=vehicle.speed,direction=vehicle.direction,braking=vehicle.braking});
            }
            foreach(var pair in trafficModels)if(!activeTraffic.Contains(pair.Key)&&pair.Value.activeSelf)pair.Value.SetActive(false);
            nearby.Clear();
            double walkerTime = session.State.elapsedSeconds;
            if (smoothMotion) walkerTime = Math.Max(session.Previous.elapsedSeconds, walkerTime - session.PresentationLag);
            foreach(var person in session.Pedestrians.Population)
            {
                var pose=session.Pedestrians.PoseAt(person,walkerTime);
                double dx = pose.x-renderedPose.x, dz = pose.z-renderedPose.z;
                double distance=Math.Sqrt(dx*dx+dz*dz);
                if(distance<120)nearby.Add((person,pose,distance));
            }
            nearby.Sort((a,b)=>a.distance.CompareTo(b.distance));
            for(int i=0;i<Math.Min(12,nearby.Count);i++)
            {
                var pose=nearby[i].pose;if(pedestrianTemplates.Length==0)break;int index=pose.appearance%pedestrianTemplates.Length;var template=pedestrianTemplates[index];if(template==null)continue;
                if(!walkerModels.TryGetValue(pose.id,out var model)){model=Instantiate(template,transform);model.name=pose.id;DisableAutonomousAnimation(model);walkerModels.Add(pose.id,model);}
                bool entering = !model.activeSelf;
                activeWalkers.Add(pose.id);if(entering)model.SetActive(true);
                var profile = walkerGrounding[index];
                if (smoothMotion) pose.walkPhase = profile.Phase(nearby[i].person, walkerTime);
                int frame=TownDrivePedestrianGrounding.Frame(pose.walkPhase,nearby[i].distance);var clip=pedestrianWalks[index];
                bool close = smoothMotion && nearby[i].distance < 60;
                // Sample a continuous pose and matching shoe floor nearby.
                // Avoid repeatedly posing a distant rig on the same keyframe.
                if (!smoothMotion || close || entering || !sampledWalkFrames.TryGetValue(pose.id, out int prior) || prior != frame)
                {
                    float time = close ? clip.length * (float)pose.walkPhase : clip.length * frame / TownDrivePedestrianGrounding.FrameCount;
                    clip.SampleAnimation(model, time);
                    if (smoothMotion) sampledWalkFrames[pose.id] = close ? -1 : frame;
                }
                float floor = close ? profile.FloorBetween(frame, pose.walkPhase) : profile.Floor(frame);
                float rootY = TownDrivePedestrianGrounding.SidewalkHeight - floor * (float)pose.heightScale;
                model.transform.SetPositionAndRotation(new Vector3((float)pose.x,rootY,(float)pose.z),Quaternion.Euler(0,(float)(pose.yaw*Mathf.Rad2Deg),0));model.transform.localScale=Vector3.one*(float)pose.heightScale;
                walkerSnapshot.Add(new DriveWalkerSnapshot{id=pose.id,x=pose.x,y=rootY,z=pose.z,walkPhase=pose.walkPhase,animationFrame=frame,
                    footHeight=rootY+floor*pose.heightScale});
            }
            foreach(var pair in walkerModels)if(!activeWalkers.Contains(pair.Key)&&pair.Value.activeSelf)pair.Value.SetActive(false);
        }
        public string SnapshotJson()
        {
            var result=new TownDriveSnapshot{ready=ready,error=error,graphicsDeviceType=SystemInfo.graphicsDeviceType.ToString(),
                graphicsDeviceName=SystemInfo.graphicsDeviceName,graphicsDeviceVersion=SystemInfo.graphicsDeviceVersion,processorType=SystemInfo.processorType};
            result.frameSampleCount=frameSampleCount;
            if(frameSampleCount>0)
            {
                var sorted=new float[frameSampleCount];Array.Copy(frameSamples,sorted,frameSampleCount);float sum=0;foreach(float frame in sorted)sum+=frame;
                Array.Sort(sorted);result.meanFrameMs=sum/frameSampleCount;result.p95FrameMs=sorted[Math.Max(0,(int)Math.Ceiling(frameSampleCount*.95)-1)];
            }
            if(ready)
            {
                var state=session.State;result.paused=session.Paused;result.elapsed=state.elapsedSeconds;result.x=state.x;result.z=state.z;result.yaw=state.yaw;result.speed=state.speed;result.routeS=state.routeS;
                result.checkpointId=state.checkpointId;result.visited=state.visited;result.completed=state.completed;result.assist=state.assist;result.bonkSeconds=state.bonkSeconds;
                result.departurePhase=session.Departure?.Phase.ToString()??"Street";
                result.entryDoor=session.Departure?.Door??0;result.driverDoor=session.Departure?.DriverDoor??0;
                result.walkDistance=session.Departure?.Distance??0;
                result.cameraMode=session.Departure?.OnFoot==true?"walk":cabin?"cabin":"chase";result.lookYaw=lookYaw;result.cabinVisible=cabin;result.saveStatus=save.Status;result.street=session.Simulation.Route.LabelAt(state.routeS);
                result.gardenRoute = session.Guide?.Enabled == true;
                result.afternoonPhase = session.Afternoon?.Phase.ToString();
                result.afternoonProgress = session.Afternoon?.Progress.Save();
                result.atStore = session.CanVisit;
                result.inGarden = session.Garden != null;
                result.savedFind = session.Find.Saved;
                if (result.inGarden)
                {
                    result.driverDoor = displayedParking.Door;
                    result.cameraMode = session.LotDrive ? "forecourt" : session.Reboarding ? "reboarding" : session.Garden.Returning ? "return" : session.OnStoreWalk ? "garden" : "parking";
                    result.gardenX = session.Garden.X; result.gardenZ = session.Garden.Z;
                    result.searchDistance = session.Garden.Distance;
                    result.recovered = session.Garden.Collected; result.inReach = session.Garden.Close;
                }
                var cue = new DriveGuidance(session.Simulation.Route, state, session.Traffic, session.Guide);
                result.turnId = cue.TurnId; result.turnDirection = cue.Direction; result.turnDestination = cue.Destination;
                result.turnMetres = cue.Metres; result.nextSignal = cue.SignalPhase; result.signalMetres = cue.SignalMetres;
                result.dampRoads = afterRain.RoadCount; result.wetGutters = afterRain.GutterCount; result.freshLeaves = afterRain.LeafCount;
                result.dashboardMph=dashboard==null?-1:dashboard.Mph;
                if(rearView!=null){result.rearViewActive=rearView.Active;result.rearViewSupported=rearView.Supported;result.rearViewCaptures=rearView.Captures;result.rearViewCaptureCpuMs=(float)rearView.LastCaptureMilliseconds;}
                result.frontGlazingAlpha=-1;
                if(frontGlazingMaterials.Count>0)foreach(string property in BaseColors)
                    if(frontGlazingMaterials[0].HasProperty(property)){result.frontGlazingAlpha=frontGlazingMaterials[0].GetColor(property).a;break;}
                result.trafficCount=session.Traffic.Vehicles.Length;result.pedestrianCount=session.Pedestrians.Population.Length;result.visibleTraffic=trafficSnapshot.Count;result.visiblePedestrians=walkerSnapshot.Count;
                result.displayedCarPosition=playerRoot.position;
                result.displayedYaw = session.LotDrive ? displayedLot.yaw : result.inGarden ? 0 : renderedPose.yaw;
                result.displayedSpeed = session.LotDrive ? displayedLot.speed : result.inGarden ? displayedParking.Speed : renderedPose.speed;
                result.cameraPosition=driveCamera.transform.position;result.cabinEyeLocal=playerRoot.InverseTransformPoint(driveCamera.transform.position);
                result.ticks=session.TickCount;result.frames=frames;result.frameSeconds=lastFrameSeconds;result.droppedSeconds=session.DroppedSeconds;result.traffic=trafficSnapshot.ToArray();result.pedestrians=walkerSnapshot.ToArray();
                result.signals=Array.ConvertAll(session.Traffic.Signals,signal=>new DriveSignalSnapshot{id=signal.id,s=signal.s,phase=DriveTraffic.Phase(signal,session.Traffic.ElapsedSeconds)});
                result.recommendedSpeed=session.Simulation.Route.RecommendedSpeedAt(state.routeS);result.targetAhead=session.Simulation.Route.LanePoseAt(state.routeS+(result.recommendedSpeed<12?3+Math.Abs(state.speed)*.35:8+Math.Abs(state.speed)*.55));
            }
            return JsonUtility.ToJson(result);
        }
        public void RequestSnapshot()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            TownDriveReceiveSnapshot(SnapshotJson());
#endif
        }
        public void SetReviewInput(string json)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!ready||session.Paused)return;var input=JsonUtility.FromJson<DriveInput>(json);
            if(double.IsNaN(input.throttle)||double.IsInfinity(input.throttle)||double.IsNaN(input.brake)||double.IsInfinity(input.brake)||double.IsNaN(input.steer)||double.IsInfinity(input.steer))return;
            input.throttle=Math.Max(0,Math.Min(1,input.throttle));input.brake=Math.Max(0,Math.Min(1,input.brake));input.steer=Math.Max(-1,Math.Min(1,input.steer));input.paused=false;reviewInput=input;reviewInputActive=true;
#endif
        }
        public void StopReviewInput(){ReleaseInput();}
        private void OnGUI()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (SlotPhoto.Active) return;
#endif
            if(titleStyle==null){titleStyle=new GUIStyle(GUI.skin.label){fontSize=23,fontStyle=FontStyle.Bold};bodyStyle=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};}
            if(!ready){GUI.Box(new Rect(18,18,Math.Min(Screen.width-36,560),100),"");GUI.Label(new Rect(32,28,530,80),string.IsNullOrEmpty(error)?"Preparing Town Drive…":"Town Drive could not start: "+error,bodyStyle);return;}
            if (afternoonView != null) { DrawAfternoon(); return; }
            if (session.Paused) { DrawPauseMenu(); return; }
            if (session.Garden == null)
            {
                if (session.Departure == null) navigator.Draw(session, renderedPose.speed, save.Status);
                DrawDeparture(session.Departure);
            }
            DrawJourney();
            DrawTransition();
            if (returnPending && GUI.Button(new Rect(Screen.width * .5f - 144, Screen.height * .5f, 288, 46),
                "Trip not saved. Try again")) FlushStory();
            var hud = new TownDriveHudLayout(Screen.width, Screen.height, TownDriveHudLayout.HasNotice(save.Status));
            var pause = new Rect(hud.PauseX, 18, hud.PauseWidth, 30);
            if (storyLayout != null) pause = storyLayout(pause);
            if (GUI.Button(pause, "Pause")) TogglePause();
        }

        private GUIStyle pauseText;
        private readonly GUIContent menuContent = new GUIContent();

        private void FitHudLabel(Rect rect, string text, GUIStyle style, int size)
        {
            menuContent.text = text;
            style.fontSize = size;
            while (style.fontSize > 11 && style.CalcHeight(menuContent, rect.width) > rect.height)
                style.fontSize--;
            GUI.Label(rect, menuContent, style);
        }

        private void DrawPauseMenu()
        {
            var box = new TownDrivePauseLayout(Screen.width, Screen.height);
            if (pauseText == null)
            {
                pauseText = new GUIStyle(bodyStyle) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset() };
                titleStyle.alignment = TextAnchor.MiddleLeft;
                titleStyle.padding = new RectOffset();
                titleStyle.wordWrap = true;
            }
            Shade(new Rect(box.Left, box.Top, box.Width, box.Height), new Color(.026f, .084f, .105f, .97f));
            Shade(new Rect(box.Left, box.Top, 3, box.Height), new Color(.34f, .89f, .77f));
            Rect Full(int row) => new Rect(box.X, box.Row(row), box.Inner, box.ButtonHeight);
            Rect Left(int row) => new Rect(box.X, box.Row(row), box.Half, box.ButtonHeight);
            Rect Right(int row) => new Rect(box.RightX, box.Row(row), box.Half, box.ButtonHeight);
            void Help(int row, string text)
            {
                float y = box.Row(row);
                FitHudLabel(new Rect(box.X, y, box.Inner, box.Top + box.Height - y - 2), text, pauseText, 14);
            }
            string title = session.Garden != null ? "Garden center" : session.Departure != null ? "Departure paused" : "Drive paused";
            FitHudLabel(new Rect(box.X, box.Header, box.Inner - box.ResumeWidth - 8, box.ButtonHeight), title, titleStyle,
                box.ButtonHeight < 30 || box.Width < 360 ? 17 : 22);
            if (GUI.Button(new Rect(box.X + box.Inner - box.ResumeWidth, box.Header, box.ResumeWidth, box.ButtonHeight), "Resume · P"))
            {
                Resume();
                return;
            }

            Rect status = new Rect(box.X, box.StatusTop, box.Inner, box.StatusHeight);
            string steady = steadyCamera ? "Steady cam · On" : "Steady cam · Off";
            if (session.Garden != null)
            {
                FitHudLabel(status, "After resuming, Esc skips the return.", pauseText, 14);
                if (GUI.Button(Full(0), "Return to the van")) { LeaveStore(); return; }
                if (GUI.Button(Full(1), steady)) steadyCamera = !steadyCamera;
                Help(2, "W / S walk   ·   A / D step aside   ·   Q / E look\nSpace or F to follow, collect, walk back and get in.");
                return;
            }
            if (session.Departure != null)
            {
                FitHudLabel(status, "P or Esc to resume   ·   M steady camera", pauseText, 14);
                if (GUI.Button(Left(0), "Restart the walk")) { ResetCheckpoint(); Resume(); return; }
                if (GUI.Button(Right(0), "Quick drive")) { QuickDrive(); return; }
                if (GUI.Button(Full(1), steady)) steadyCamera = !steadyCamera;
                Help(2, "W / S walk   ·   A / D step aside   ·   Drag to look\nSpace or F to use a door   ·   R to start over");
                return;
            }

            FitHudLabel(status, save.Status, pauseText, 14);
            if (confirmFreshStart)
            {
                FitHudLabel(Full(0), "Start a new drive from home?", pauseText, 15);
                if (GUI.Button(Right(1), "Cancel")) confirmFreshStart = false;
                if (GUI.Button(Left(1), "Confirm restart"))
                {
                    ReleaseInput();
                    session.FreshStart();
                    entry?.Show(false);
                    departureSound?.Stop();
                    leftHome = false;
                    confirmFreshStart = false;
                    WalkFromHome();
                }
                return;
            }
            if (GUI.Button(Left(0), cabin ? "Chase camera" : "Cabin camera")) CycleCamera();
            string guide = session.Guide != null ? (session.Guide.Enabled ? "Route guide: on" : "Route guide: off")
                : (session.State.assist ? "Assist: on" : "Assist: off");
            if (GUI.Button(Right(0), guide)) ToggleAssist();
            bool atHome = session.AtHome;
            if (GUI.Button(atHome ? Left(1) : Full(1), atHome ? "Go to checkpoint" : "Return to saved checkpoint")) ResetCheckpoint();
            if (atHome && GUI.Button(Right(1), "Walk from home")) { WalkFromHome(); return; }
            if (GUI.Button(Left(2), steady)) steadyCamera = !steadyCamera;
            if (GUI.Button(Right(2), "New drive")) confirmFreshStart = true;
            string action = session.ByStore ? "F park at stop" : session.Guide != null ? "F route guide" : "F assist";
            Help(3, "WASD / arrows · Space brake · Q/E look\nC camera · R reset · " + action + " · M steady");
        }

        private void OnDestroy()
        {
#if DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            film?.Dispose();
#endif
            if(session!=null)session.CheckpointChanged-=OnCheckpointChanged;dashboard?.Dispose(); cockpit?.Dispose();
            surfaces?.Dispose();
            afternoonView?.Dispose();
            DisposeMappedRoad();
            streetscape?.Dispose();
            planting?.Dispose();
            fleet.Dispose();
            trafficContacts.Dispose();
            roadSound?.Dispose(); wildlife?.Dispose(); lightPass?.Dispose();
            entry?.Dispose();driverHinge?.Dispose();departureSound?.Dispose();
            gardenSound?.Dispose(); nursery?.Dispose(); storefront?.Dispose();
            if (gardenRoot != null) Destroy(gardenRoot.gameObject);
            afterRain.Dispose();
            foreach(var light in signalMaterials)if(light.material!=null)Destroy(light.material);
            foreach(var material in frontGlazingMaterials)if(material!=null)Destroy(material);
            if(ownsPipeline)
            {
                if(GraphicsSettings.defaultRenderPipeline==townDrivePipeline)GraphicsSettings.defaultRenderPipeline=previousDefaultPipeline;
                if(QualitySettings.renderPipeline==townDrivePipeline)QualitySettings.renderPipeline=previousQualityPipeline;
            }
        }
    }
}
