using System;
using SpaceDragon.Traversal;
using SpaceDragon.Family;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace SpaceDragon.Playground
{
    /// <summary>A read-only view of the running playground for checks and receipts.</summary>
    [Serializable]
    public sealed class PlaygroundSnapshot
    {
        public string world, mode, groundId, tetherId, candidateId, saveNotice;
        public float x, y, z, speed, cameraYaw, cameraDistance;
        public int sparks, totalSparks;
        public bool paused, avatarBound;
    }

    /// <summary>Where the small text save lives. PlayerPrefs in a build; a fake in tests.</summary>
    public interface IPlaygroundStore
    {
        string Read(string key);
        void Write(string key, string value);
        void Flush();
    }

    public sealed class PlaygroundPlayerPrefsStore : IPlaygroundStore
    {
        public string Read(string key) => PlayerPrefs.GetString(key, "");
        public void Write(string key, string value) => PlayerPrefs.SetString(key, value);
        public void Flush() => PlayerPrefs.Save();
    }

    /// <summary>
    /// Luke's Playground in Unity: reads keyboard, mouse and controller, advances the engine-free
    /// PlaygroundSession, then draws the result (stand-in, chase camera, tether, sparks, HUD).
    /// Game state lives only in the session; nothing drawn here is ever read back into it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlaygroundGame : MonoBehaviour
    {
        public const string SaveKey = "space-dragon.playground.v1";
        public const string BackupKey = "space-dragon.playground.v1.backup";
        private const float BaseFov = 59f, BaseDistance = 3.8f, BasePitch = 0.39f, FocusHeight = 1.18f;
        /// <summary>
        /// Above an ordinary run and an ordinary jump: only sprints, hops, bounces and swings turn the
        /// camera. Otherwise a jump while strafing would rotate the view and curve the hero.
        /// </summary>
        private const float FollowSpeed = 5.6f;

        [SerializeField] private PersonAvatar avatar;
        [SerializeField] private Camera gameCamera;
        [SerializeField] private LineRenderer tether;
        [SerializeField] private Transform reticle;
        [Tooltip("One visual per practice spark, in level order.")]
        [SerializeField] private Transform[] sparks = Array.Empty<Transform>();
        [SerializeField] private RenderPipelineAsset pipeline;
        [SerializeField] private AudioSource voice;

        [SerializeField] private RelayRunDistrict district;
        // The district can be destroyed before this component saves during scene unload.
        private bool IsRelay { get; set; }
        private int savedRelayBest = -1;
        private bool routeAssist = true;
        private string ActiveSaveKey => IsRelay ? "space-dragon.relay-run.v1" : SaveKey;
        private string ActiveBackupKey => IsRelay ? "space-dragon.relay-run.v1.backup" : BackupKey;
        private float StartPitch => IsRelay ? 0.18f : BasePitch;

        private TraversalWorld world;
        private PlaygroundSession session;
        private IPlaygroundStore store;
        private PracticeSavePair savePair;
        private PlaygroundSave lastGood;
        private string saveNotice = "";
        private bool paused, confirmReset, initialized;
        private float saveTimer;

        // Chase camera; it observes the hero and owns no gameplay state.
        private float cameraYaw, cameraPitch = BasePitch, cameraDistance = BaseDistance, boom = BaseDistance, manualLook, dip;
        private Vector3 focus;
        private bool cameraReady;

        private Vector3[] sparkHome = Array.Empty<Vector3>();
        private float clock, celebration;
        private RenderPipelineAsset previousDefault, previousQuality;
        private bool ownsPipeline;
        private AudioClip jumpSound, landSound, sparkSound, tetherSound, finishSound;
        private GUIStyle titleStyle, bodyStyle, promptStyle, buttonStyle;

        public PlaygroundSession Session => session;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Only the opt-in PG-03 recording sets a fixed step. The paired live
        // runs and normal interaction use the player's unscaled clock.
        internal float MotionFilmStep { get; set; }
        internal float GripError => tether != null && tether.enabled && avatar != null
            ? Vector3.Distance(tether.GetPosition(0), avatar.GripPosition) : float.PositiveInfinity;
        internal float ReviewYaw => cameraYaw;
#endif

        /// <summary>Called by the scene generator; play mode only reads these references.</summary>
        public void Configure(PersonAvatar hero, Camera view, LineRenderer line, Transform target, Transform[] sparkVisuals, RenderPipelineAsset renderPipeline, AudioSource audio)
        {
            avatar = hero; gameCamera = view; tether = line; reticle = target; sparks = sparkVisuals ?? Array.Empty<Transform>();
            pipeline = renderPipeline; voice = audio;
        }

        public void UseRelayDistrict(RelayRunDistrict value) { district = value; }

        /// <summary>Tests replace PlayerPrefs before Start.</summary>
        public void UseStore(IPlaygroundStore replacement) { store = replacement; }

        private void Awake()
        {
            if (pipeline != null)
            {
                previousDefault = GraphicsSettings.defaultRenderPipeline;
                previousQuality = QualitySettings.renderPipeline;
                GraphicsSettings.defaultRenderPipeline = pipeline;
                QualitySettings.renderPipeline = pipeline;
                ownsPipeline = true;
            }
            IsRelay = district != null;
            // Relay has a separate helmet and fitted plates on its original rig.
            if (!IsRelay && avatar != null) avatar.UseLuke();
            world = IsRelay ? RelayRunData.Create() : LukePlaygroundData.Create();
            session = IsRelay ? new PlaygroundSession(world, collect: RelayRunProgress.Collect) : new PlaygroundSession(world);
            cameraPitch = StartPitch;
        }

        private Mesh fenceMesh;
        private Material fenceWhite;

        private void BuildYard()
        {
            // A previously generated scene can outlive the level data. Retire old
            // scenery before the first frame, including the lamp and tether marker.
            GameObject.Find("Playground.world/Playset")?.SetActive(false);
            GameObject.Find("Playground.gameplay/Anchor.playset-mast")?.SetActive(false);
            var solids = GameObject.Find("Playground.world/Solids");
            if (solids != null)
                foreach (Transform item in solids.transform)
                    if (item.name.StartsWith("yard-", StringComparison.Ordinal)) item.gameObject.SetActive(false);

            fenceMesh = LakeFence.Border(false);
            fenceWhite = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "White vinyl" };
            fenceWhite.SetColor("_BaseColor", LakeFence.White);
            fenceWhite.SetFloat("_Smoothness", .32f);
            LakeFence.Place(transform, fenceMesh, fenceWhite);
        }

        private void Start()
        {
            if (!IsRelay) BuildYard();
            if (store == null) store = new PlaygroundPlayerPrefsStore();
            if (!IsRelay) PlaygroundNight.Begin(); // off unless asked for: -playgroundNewLooks night
            if (!IsRelay) PlaygroundNight.LightCast(false);
            LoadSave();
            sparkHome = new Vector3[sparks.Length];
            for (int index = 0; index < sparks.Length; index++)
            {
                if (sparks[index] == null) continue;
                // Relay's receiver has an extra visual offset. Yard sparks follow the current level.
                if (IsRelay || index >= world.sparks.Length) sparkHome[index] = sparks[index].position;
                else
                {
                    var spot = world.sparks[index];
                    sparkHome[index] = sparks[index].position = new Vector3((float)spot.x, (float)spot.y, (float)spot.z);
                }
            }
            RefreshSparks();
            BuildSounds();
            cameraYaw = (float)session.Hero.yaw;
            Present(0, true);
            initialized = true;
        }

        private void OnDestroy()
        {
            if (initialized) SaveNow();
            if (fenceMesh != null) Destroy(fenceMesh);
            if (fenceWhite != null) Destroy(fenceWhite);
            // Restore only values still owned here; never overwrite a later change.
            if (ownsPipeline)
            {
                if (GraphicsSettings.defaultRenderPipeline == pipeline) GraphicsSettings.defaultRenderPipeline = previousDefault;
                if (QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previousQuality;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool focused) { if (!focused && initialized) { if (IsRelay) SetPaused(true); else { SaveNow(); session.Settle(); } } }
        private void OnApplicationPause(bool pausing) { if (pausing && initialized) SaveNow(); }

        // ---------- Saving ----------
        private void LoadSave()
        {
            savePair = new PracticeSavePair(ActiveSaveKey, ActiveBackupKey, store.Read, store.Write, store.Flush, session.CheckSave);
            string primary = savePair.Load();
            var status = session.Restore(primary);
            if (savePair.Notice.Length > 0) saveNotice = savePair.Notice;
            else if (savePair.UsedBackup) saveNotice = "An earlier practice save was restored.";
            else if (status == PlaygroundSaveStatus.Unreadable) saveNotice = "Your practice save could not be read. Starting fresh.";
            else if (status == PlaygroundSaveStatus.RecoveredPosition) saveNotice = IsRelay ? "Signals restored. Back at the plaza." : "Sparks restored. You start back in the living room.";
            else saveNotice = "";
            if (IsRelay && session.IsCollected(RelayRunData.Receiver))
            {
                // An interrupted flight returns to the rooftop launch checkpoint.
                var receiver = Array.Find(world.sparks, spot => spot.id == RelayRunData.Receiver);
                session.Place(receiver.x, receiver.z, Math.PI, receiver.y);
                int best = -1;
                foreach (string line in primary.Split('\n'))
                    if (line.StartsWith("gates=") && int.TryParse(line.Substring(6), out int value) && value >= 0 && value <= RelayRunData.Gates.Length)
                        best = value;
                savedRelayBest = best;
                district.Restore(best);
            }
            lastGood = session.Snapshot();
        }

        private void SaveNow()
        {
            if (session == null || savePair == null || !session.MayWriteSave) return;
            var save = session.Snapshot(lastGood);
            string text = PlaygroundSession.Encode(save);
            if (IsRelay && district != null) savedRelayBest = district.Best;
            if (IsRelay && session.IsCollected(RelayRunData.Receiver) && savedRelayBest >= 0)
                text += "gates=" + savedRelayBest + "\n";
            if (savePair.Save(_ => text)) lastGood = save;
            else saveNotice = savePair.Notice;
        }

        private void ResetPractice()
        {
            var fresh = new PlaygroundSave { world = world.id, x = world.spawn.x, z = world.spawn.z, yaw = world.spawn.yaw };
            if (!savePair.Save(_ => PlaygroundSession.Encode(fresh))) { saveNotice = savePair.Notice; return; }
            session.Reset();
            if (IsRelay)
            {
                savedRelayBest = -1;
                district.Restore(-1);
                avatar.gameObject.SetActive(true);
            }
            lastGood = fresh;
            saveNotice = IsRelay ? "Relay reset." : "Practice reset.";
            celebration = 0;
            RefreshSparks();
            cameraYaw = (float)session.Hero.yaw;
            cameraReady = false;
            Present(0, true);
        }

        // ---------- Input ----------
        private struct Controls
        {
            public Vector2 move, look;
            public bool jumpPressed, jumpHeld, power, pausePressed, recenter;
        }

        private Controls ReadControls(float seconds)
        {
            var input = new Controls();
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                input.move.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.move.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                input.look.x = ((keyboard.eKey.isPressed ? 1 : 0) - (keyboard.qKey.isPressed ? 1 : 0)) * 110 * seconds;
                input.jumpPressed = keyboard.spaceKey.wasPressedThisFrame;
                input.jumpHeld = keyboard.spaceKey.isPressed;
                input.power = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                input.pausePressed = keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame;
                input.recenter = keyboard.rKey.wasPressedThisFrame;
            }
            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                input.move += gamepad.leftStick.ReadValue();
                input.look += gamepad.rightStick.ReadValue() * (130 * seconds);
                input.jumpPressed |= gamepad.buttonSouth.wasPressedThisFrame;
                input.jumpHeld |= gamepad.buttonSouth.isPressed;
                input.power |= gamepad.rightTrigger.ReadValue() > 0.35f || gamepad.leftTrigger.ReadValue() > 0.35f;
                input.pausePressed |= gamepad.startButton.wasPressedThisFrame;
                input.recenter |= gamepad.rightStickButton.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                bool looking = mouse.rightButton.isPressed || Cursor.lockState == CursorLockMode.Locked;
                if (looking) input.look += Vector2.ClampMagnitude(mouse.delta.ReadValue(), 150) * 0.16f;
                // A click on the play view captures the mouse; Escape gives it back.
                if (!paused && !input.pausePressed && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                {
                    Vector2 point = mouse.position.ReadValue();
                    if (Hud.CanCapture(point.x, point.y, promptHeight))
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                }
            }
            input.move = Vector2.ClampMagnitude(input.move, 1);
            return input;
        }

        private void SetPaused(bool value)
        {
            paused = value;
            confirmReset = false;
            if (paused)
            {
                session.Settle();
                SaveNow();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Update()
        {
            if (!initialized) return;
            float seconds = Mathf.Min(Time.unscaledDeltaTime, (float)TraversalTuning.MaxFrameSeconds);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (MotionFilmStep > 0) seconds = MotionFilmStep;
#endif
            var input = ReadControls(seconds);
            if (input.pausePressed) SetPaused(!paused);
            if (paused) return;
            clock += seconds;
            if (IsRelay && session.IsCollected(RelayRunData.Receiver))
            {
                district.Present(clock, true);
                if (input.jumpPressed && (!district.Aboard || district.Flight.Finished)) BoardDragon();
                if (district.Aboard)
                {
                    int previousScore = district.Best;
                    int previousHits = district.Flight.Hits;
                    bool hadFinished = district.Flight.Finished;
                    district.Fly(seconds, input.move, input.power, gameCamera);
                    if (!hadFinished && district.Flight.Finished) Play(finishSound, 0.55f);
                    else if (district.Flight.Hits > previousHits) Play(sparkSound, 0.32f);
                    if (district.Best != previousScore) SaveNow();
                }
                else district.ShowRendezvous(seconds, clock, gameCamera, world.sparks[world.sparks.Length - 1]);
                return;
            }

            if (input.look.sqrMagnitude > 0)
            {
                cameraYaw = Mathf.Repeat(cameraYaw + input.look.x * Mathf.Deg2Rad + Mathf.PI, Mathf.PI * 2) - Mathf.PI;
                cameraPitch = Mathf.Clamp(cameraPitch - input.look.y * Mathf.Deg2Rad, 0.12f, 1.05f);
                manualLook = 1.6f;
            }
            if (input.recenter) { cameraYaw = (float)session.Hero.yaw; cameraPitch = StartPitch; manualLook = 0; }

            // Movement is relative to the camera, as in the browser slice.
            double moveX = Math.Sin(cameraYaw) * input.move.y + Math.Cos(cameraYaw) * input.move.x;
            double moveZ = Math.Cos(cameraYaw) * input.move.y - Math.Sin(cameraYaw) * input.move.x;
            if (IsRelay && routeAssist) RelayRunProgress.Guide(session, input.move.y, input.move.x, ref moveX, ref moveZ);
            if (input.jumpPressed) session.PressJump();
            int before = session.SparkCount;
            session.Advance(seconds, moveX, moveZ, input.jumpHeld, input.power);

            if (session.FoundSpark)
            {
                // A reward is made durable at once so a crash or reload can never hand it out twice.
                SaveNow();
                RefreshSparks();
                if (avatar != null) avatar.Celebrate();
                bool complete = session.SparkCount == session.TotalSparks && before < session.TotalSparks;
                if (complete) celebration = 6;
                Play(complete ? finishSound : sparkSound, 0.5f);
            }
            var events = session.FrameEvents;
            if ((events & (HeroEvent.Jump | HeroEvent.Hop | HeroEvent.Bounce)) != 0) Play(jumpSound, (events & HeroEvent.Hop) != 0 ? 0.42f : 0.3f);
            if ((events & HeroEvent.Land) != 0) Play(landSound, Mathf.Clamp01(0.15f + (float)session.Hero.impact / 28));
            if ((events & HeroEvent.Attach) != 0) Play(tetherSound, 0.38f);

            saveTimer += seconds;
            if (saveTimer > 4) { saveTimer = 0; SaveNow(); }
            celebration = Mathf.Max(0, celebration - seconds);
            Present(seconds, false);
        }

        private void BoardDragon()
        {
            district.Board();
            avatar.gameObject.SetActive(false);
            if (tether != null) tether.enabled = false;
            if (reticle != null) reticle.gameObject.SetActive(false);
            Play(tetherSound, 0.48f);
        }

        // ---------- Drawing ----------
        private void Present(float seconds, bool snap)
        {
            var hero = session.Hero;
            if (IsRelay)
            {
                district.Present(clock, session.IsCollected(RelayRunData.Receiver));
                if (district.Aboard) { avatar.gameObject.SetActive(false); district.Fly(0, Vector2.zero, false, gameCamera); return; }
            }
            // PG-03: the smooth drawn path (PlaygroundSession.SmoothShown), or the plain blend when it is off.
            session.Shown(out float shownX, out float shownY, out float shownZ);
            var position = new Vector3(shownX, shownY, shownZ);
            Anchor anchor = hero.tetherId.Length > 0 ? world.FindAnchor(hero.tetherId) : null;
            Vector3 anchorPoint = anchor == null ? Vector3.zero : new Vector3((float)anchor.x, (float)anchor.y, (float)anchor.z);
            Anchor candidate = anchor == null && session.CandidateAnchorId.Length > 0 ? world.FindAnchor(session.CandidateAnchorId) : null;
            var next = candidate == null ? Vector3.zero : new Vector3((float)candidate.x, (float)candidate.y, (float)candidate.z);

            if (avatar != null)
            {
                avatar.Present(new PersonFrame
                {
                    position = position, yaw = (float)hero.yaw, mode = hero.mode,
                    velocity = new Vector3((float)hero.vx, (float)hero.vy, (float)hero.vz),
                    events = session.FrameEvents, impact = (float)hero.impact, hasAnchor = anchor != null, anchor = anchorPoint,
                    traversalMotion = !IsRelay, hasFocus = !IsRelay && candidate != null, focus = next,
                }, seconds, snap);
            }
            UpdateCamera(position, seconds, snap);

            if (tether != null)
            {
                bool held = anchor != null && avatar != null;
                if (tether.enabled != held) tether.enabled = held;
                if (held) { tether.SetPosition(0, avatar.GripPosition); tether.SetPosition(1, anchorPoint); }
            }
            if (reticle != null)
            {
                if (reticle.gameObject.activeSelf != (candidate != null)) reticle.gameObject.SetActive(candidate != null);
                if (candidate != null)
                {
                    reticle.position = next;
                    reticle.localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(clock * 9));
                    if (gameCamera != null) reticle.rotation = Quaternion.LookRotation(reticle.position - gameCamera.transform.position);
                }
            }
            for (int index = 0; index < sparks.Length; index++)
            {
                var spark = sparks[index];
                if (spark == null || !spark.gameObject.activeSelf) continue;
                spark.position = sparkHome[index] + Vector3.up * (0.12f * Mathf.Sin(clock * 1.7f + index * 1.3f));
                spark.rotation = Quaternion.Euler(0, clock * 70 + index * 40, 0);
            }
        }

        private void RefreshSparks()
        {
            for (int index = 0; index < sparks.Length && index < world.sparks.Length; index++)
            {
                if (sparks[index] == null) continue;
                bool waiting = !session.IsCollected(world.sparks[index].id);
                if (sparks[index].gameObject.activeSelf != waiting) sparks[index].gameObject.SetActive(waiting);
            }
        }

        /// <summary>
        /// A damped chase camera. While the hero runs on suit power, flies or swings it eases behind
        /// the direction of travel, widens with speed and stops at walls and ceilings.
        /// </summary>
        private void UpdateCamera(Vector3 subject, float seconds, bool snap)
        {
            if (gameCamera == null) return;
            var hero = session.Hero;
            float dt = Mathf.Max(0, seconds);
            float flat = Mathf.Sqrt((float)(hero.vx * hero.vx + hero.vz * hero.vz));
            float speed = Mathf.Sqrt(flat * flat + (float)(hero.vy * hero.vy));
            float fast = Mathf.Clamp01((flat - 5) / 9);
            manualLook = Mathf.Max(0, manualLook - dt);
            bool driven = hero.mode != HeroMode.Ground || hero.powerHeld;
            if (driven && manualLook <= 0 && flat > FollowSpeed && !snap)
            {
                float follow = (1.1f + fast * 1.5f) * (hero.mode == HeroMode.Swing ? 1.25f : 1);
                float heading = Mathf.Atan2((float)hero.vx, (float)hero.vz);
                cameraYaw += Mathf.DeltaAngle(cameraYaw * Mathf.Rad2Deg, heading * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-follow * dt));
                cameraYaw = Mathf.Repeat(cameraYaw + Mathf.PI, Mathf.PI * 2) - Mathf.PI;
            }
            if ((session.FrameEvents & HeroEvent.Land) != 0) dip = Mathf.Min(0.4f, (float)hero.impact * 0.02f);
            dip = Mathf.Max(0, dip - dt * 1.9f);
            float lead = Mathf.Min(1.5f, flat * 0.1f);
            var target = new Vector3(
                subject.x + (flat > 0.01f ? (float)hero.vx / flat * lead : 0), subject.y + FocusHeight - dip,
                subject.z + (flat > 0.01f ? (float)hero.vz / flat * lead : 0));
            if (!cameraReady || snap) focus = target;
            else
            {
                float side = 1 - Mathf.Exp(-12 * dt);
                float rise = 1 - Mathf.Exp(-(hero.mode == HeroMode.Ground ? 14 : 8) * dt);
                focus.x += (target.x - focus.x) * side;
                focus.z += (target.z - focus.z) * side;
                focus.y += (target.y - focus.y) * rise;
            }
            float wantDistance = BaseDistance + fast * 1.6f + (hero.mode == HeroMode.Swing ? 0.9f : 0);
            cameraDistance = !cameraReady || snap ? wantDistance : cameraDistance + (wantDistance - cameraDistance) * (1 - Mathf.Exp(-3 * dt));
            float tilt = Mathf.Clamp(-(float)hero.vy * 0.008f, -0.14f, 0.2f);
            float angle = Mathf.Clamp(cameraPitch + tilt, 0.1f, 1.1f);
            float horizontal = Mathf.Cos(angle) * cameraDistance;
            var desired = new Vector3(focus.x - Mathf.Sin(cameraYaw) * horizontal, focus.y + Mathf.Sin(angle) * cameraDistance, focus.z - Mathf.Cos(cameraYaw) * horizontal);
            // The house keeps its roof here, so the boom is clipped by walls and ceilings alike.
            float clear = (float)TraversalGeometry.ClipBoom(world, focus.x, focus.y, focus.z, desired.x, desired.y, desired.z, false);
            float allowed = Mathf.Max(0.35f, cameraDistance * clear);
            boom = !cameraReady || snap || allowed < boom ? allowed : boom + (allowed - boom) * (1 - Mathf.Exp(-5 * dt));
            var cameraTransform = gameCamera.transform;
            cameraTransform.position = focus + (desired - focus) * (boom / cameraDistance);
            cameraTransform.rotation = Quaternion.LookRotation(focus - cameraTransform.position, Vector3.up);
            float wantFov = BaseFov + Mathf.Min(13.5f, Mathf.Max(0, speed - 5.5f) * 1.26f);
            gameCamera.fieldOfView = !cameraReady || snap ? wantFov : gameCamera.fieldOfView + (wantFov - gameCamera.fieldOfView) * (1 - Mathf.Exp(-4 * dt));
            cameraReady = true;
        }

        // ---------- Sound: short synthesised cues, no imported audio ----------
        // SD-187: recorded takes from Resources/PlaygroundSound where they exist, the tones below otherwise.
        private readonly PlaygroundSounds recorded = new PlaygroundSounds();
        private void BuildSounds()
        {
            if (voice == null) return;
            jumpSound = recorded.Pick("jump", Tone("playground.jump", 0.16f, 300, 620, 0.5f, 0.15f));
            landSound = recorded.Pick("land", Tone("playground.land", 0.14f, 150, 70, 0.9f, 0.5f));
            sparkSound = recorded.Pick("spark", Chime("playground.spark", new[] { 880f, 1320f }));
            finishSound = recorded.Pick("finish", Chime("playground.finish", new[] { 660f, 880f, 1100f, 1320f }));
            tetherSound = recorded.Pick("tether", Tone("playground.tether", 0.2f, 900, 1700, 0.35f, 0.25f));
        }

        internal static AudioClip Tone(string name, float seconds, float fromHz, float toHz, float gain, float noise)
        {
            const int rate = 44100;
            int count = Mathf.CeilToInt(seconds * rate);
            var samples = new float[count];
            float phase = 0;
            uint seed = 12345;
            for (int index = 0; index < count; index++)
            {
                float t = index / (float)count;
                phase += Mathf.Lerp(fromHz, toHz, t) * 2 * Mathf.PI / rate;
                seed = unchecked(seed * 1664525u + 1013904223u);
                float hiss = (seed >> 8) / 8388608f - 1;
                float envelope = Mathf.Sin(Mathf.Min(1, t * 12) * Mathf.PI * 0.5f) * (1 - t) * (1 - t);
                samples[index] = (Mathf.Sin(phase) * (1 - noise) + hiss * noise) * envelope * gain;
            }
            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        internal static AudioClip Chime(string name, float[] notes)
        {
            const int rate = 44100;
            const float step = 0.09f, ring = 0.55f;
            int count = Mathf.CeilToInt((step * (notes.Length - 1) + ring) * rate);
            var samples = new float[count];
            for (int note = 0; note < notes.Length; note++)
            {
                int start = Mathf.RoundToInt(note * step * rate);
                for (int index = start; index < count; index++)
                {
                    float t = (index - start) / (float)rate;
                    float envelope = Mathf.Min(1, t * 200) * Mathf.Exp(-t * 7);
                    samples[index] += (Mathf.Sin(t * notes[note] * 2 * Mathf.PI) + 0.3f * Mathf.Sin(t * notes[note] * 4 * Mathf.PI)) * envelope * 0.28f;
                }
            }
            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Play(AudioClip clip, float volume)
        {
            if (voice != null && clip != null) voice.PlayOneShot(recorded.Take(clip), volume);
        }

        // ---------- HUD ----------
        private readonly GUIContent promptContent = new GUIContent();
        private float promptHeight = 44;
        private PracticeHudLayout Hud => new PracticeHudLayout(Screen.width, Screen.height,
            arena: false, paused: paused, notice: saveNotice.Length > 0);

        private string Prompt()
        {
            var hero = session.Hero;
            if (IsRelay)
            {
                if (session.IsCollected(RelayRunData.Receiver))
                {
                    if (!district.Aboard) return "SOS transmitted · Space / Cross to board the dragon";
                    return district.Flight.Finished ? "Home safely · Space / Cross to fly again" : "Steer through the rings · hold SHIFT or trigger to boost";
                }
                if (hero.mode == HeroMode.Climb) return "Keep moving toward the wall to climb";
                if (session.SparkCount == session.TotalSparks - 1)
                    return hero.groundId == "tower" ? "Step onto the receiver" : "Climb the amber wall to the rooftop receiver";
            }
            if (celebration > 0) return "Every practice spark found. Nice flying!";
            if (hero.mode == HeroMode.Swing) return "Swinging · let go of SHIFT to fly · SPACE to leap off";
            if (hero.mode == HeroMode.Catch) return "Safety catch · back to solid ground";
            if (session.CandidateAnchorId.Length > 0)
            {
                var candidate = world.FindAnchor(session.CandidateAnchorId);
                if (candidate != null) return candidate.perch ? "Hold SHIFT · zip to the gold perch ring" : "Hold SHIFT · swing from the blue ring";
            }
            if (hero.mode == HeroMode.Air) return hero.hopAvailable ? "SPACE again · thruster hop" : "Steer with the move keys";
            return IsRelay ? "Follow the amber signals to the receiver" : "Run · jump · swing. Find the practice sparks.";
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, wordWrap = true };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            promptStyle.normal.textColor = Color.white;
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 15 };
        }

        private void OnGUI()
        {
            if (!initialized) return;
            EnsureStyles();
            var hud = Hud;
            GUI.matrix = Matrix4x4.Scale(new Vector3(hud.Scale, hud.Scale, 1));

            GUILayout.BeginArea(new Rect(PracticeHudLayout.Margin, PracticeHudLayout.Margin, hud.PanelWidth, hud.PanelHeight), GUI.skin.box);
            GUILayout.Label(IsRelay ? "RELAY RUN" : "LUKE'S PLAYGROUND", titleStyle);
            if (IsRelay)
            {
                int required = session.TotalSparks - 1;
                if (district.Aboard)
                    GUILayout.Label("Flight gates  " + district.Flight.Hits + " / " + RelayRunData.Gates.Length, bodyStyle);
                else GUILayout.Label("Signals  " + Math.Min(session.SparkCount, required) + " / " + required, bodyStyle);
                if (!paused && session.IsCollected(RelayRunData.Receiver) && (!district.Aboard || district.Flight.Finished))
                    if (GUILayout.Button(district.Aboard ? "Fly again" : "Board the dragon", buttonStyle)) BoardDragon();
            }
            else GUILayout.Label("Practice sparks: " + session.SparkCount + " / " + session.TotalSparks, bodyStyle);
            if (saveNotice.Length > 0) GUILayout.Label(saveNotice, bodyStyle);
            if (paused)
            {
                GUILayout.Label("Paused.", bodyStyle);
                if (IsRelay) routeAssist = GUILayout.Toggle(routeAssist, "Guide forward movement toward the next signal");
                if (!confirmReset)
                    GUILayout.Label("WASD / arrows / left stick   Move\nSPACE / A   Jump, then tap again to hop\nSHIFT / trigger   Sprint or tether in the air\nMouse / Q / E / right stick   Look     R   Recenter", bodyStyle);
                if (GUILayout.Button("Resume · Escape / Start", buttonStyle)) SetPaused(false);
                if (!confirmReset) { if (GUILayout.Button(IsRelay ? "Replay Relay Run…" : "Reset practice sparks…", buttonStyle)) confirmReset = true; }
                else
                {
                    GUILayout.Label(IsRelay ? "Reset the signals and return to the plaza?" : "Forget every spark and start again?", bodyStyle);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Yes, reset", buttonStyle)) { ResetPractice(); SetPaused(false); }
                    if (GUILayout.Button("Keep them", buttonStyle)) confirmReset = false;
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("Escape / Start: pause and controls", bodyStyle);
            }
            GUILayout.EndArea();

            if (!paused)
            {
                promptContent.text = Prompt();
                promptHeight = Mathf.Max(44, Mathf.Ceil(promptStyle.CalcHeight(promptContent, hud.PromptWidth)) + 4);
                GUI.Box(new Rect(hud.PromptX, hud.PromptY(promptHeight), hud.PromptWidth, promptHeight), promptContent, promptStyle);
            }
        }

        public PlaygroundSnapshot Snapshot()
        {
            var hero = session.Hero;
            return new PlaygroundSnapshot
            {
                world = world.id, mode = hero.mode.ToString(), groundId = hero.groundId, tetherId = hero.tetherId, candidateId = session.CandidateAnchorId,
                saveNotice = saveNotice, x = (float)hero.x, y = (float)hero.y, z = (float)hero.z,
                speed = Mathf.Sqrt((float)(hero.vx * hero.vx + hero.vy * hero.vy + hero.vz * hero.vz)),
                cameraYaw = cameraYaw, cameraDistance = boom, sparks = session.SparkCount, totalSparks = session.TotalSparks,
                paused = paused, avatarBound = avatar != null && avatar.Bound,
            };
        }
    }
}
