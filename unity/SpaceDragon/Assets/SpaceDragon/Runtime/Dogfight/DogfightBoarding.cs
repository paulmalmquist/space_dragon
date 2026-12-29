using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        BoardingState boarding;
        BoardingCameraState boardingCamera;
        BoardingSuitPlace boardingPlace;
        BoardingInput boardingInput;
        Transform boardingSuit, boardingPlaceholder, boardingHelmet, boardingPivot;
        readonly System.Collections.Generic.Dictionary<string, BoardingSuitFigure> boardingFigures =
            new System.Collections.Generic.Dictionary<string, BoardingSuitFigure>(System.StringComparer.OrdinalIgnoreCase);
        BoardingSuitFigure boardingFigure;
        float boardingLean, overheadReach, deckWeight;
        Vector3 deckOffset;
        Quaternion deckTurn;

        /// <summary>
        /// On by default: the member who leaves the dragon wears chapter one's suit (BoardingSuitFigure)
        /// with a closed workshop helmet in the large craft lab. <c>-boardingCapsule</c> brings back the plain capsule stand-in,
        /// which also stays whenever the suit files are missing.
        /// </summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool SuitedBoarding = true;
#else
        public static bool SuitedBoarding = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-boardingCapsule") < 0;
#endif

        /// <summary>
        /// Off by default. <c>-boardingOldMotion</c> flies the suit the way the TETHER film shows, to film beside today's:
        /// past the hatch and back, with the view whipping round at the fighter (BrakeEarly and CalmSwing off).
        /// </summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool OldBoardingMotion = false;
        static readonly bool FrameRacerDeck = true;
        static readonly bool FrameBoardingHatch = true;
#else
        public static bool OldBoardingMotion = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-boardingOldMotion") >= 0;
        static readonly bool FrameRacerDeck = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-boardingSingleFocus") < 0;
        static readonly bool FrameBoardingHatch = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-boardingLegacyHatchView") < 0;
#endif
        bool boardingKeyHeld, boardingRecall, boardingTriggerHeld;

        // A campaign host can supply its sidekick. The standalone lab has no party.
        public string PartySidekickId { get; set; }
        internal BoardingState Boarding => boarding;
        internal bool FollowingMember => boarding != null && boarding.FollowMember;

        void InitializeBoarding()
        {
#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
            var args = System.Environment.GetCommandLineArgs();
            int route = System.Array.IndexOf(args, "-phase0Route");
            if (System.Array.IndexOf(args, "-enableBoarding") >= 0 ||
                (route >= 0 && route + 1 < args.Length && args[route + 1] == "boarding"))
                tuning.EnableBoarding = true; // Only the encounter-local copy.
#endif
            if (!tuning.EnableBoarding) return;
            if (SuitedBoarding && !OldBoardingMotion)
            {
                // Only this encounter's cloned tuning changes. The port sits behind the nose.
                tuning.Boarding.HatchOffset = BoardingState.ChestPort;
                bay = new BoardingHatch(visualMotion, tuning.Boarding.HatchOffset, RockMaterial);
                line = new BoardingLine(transform);
            }

            // Neutral lab placeholder. Use the scene's existing lit material and
            // override just the colours on the renderers. No likeness asset.
            boardingSuit = new GameObject("Boarding member").transform;
            boardingSuit.SetParent(transform, false);
            boardingSuit.gameObject.SetActive(false);
            boardingPlaceholder = new GameObject("Boarding suit / placeholder").transform;
            boardingPlaceholder.SetParent(boardingSuit, false);
            // Retain the old helmet for the switch-off comparison and capsule diagnostic.
            boardingHelmet = new GameObject("Boarding helmet / placeholder").transform;
            boardingHelmet.SetParent(boardingSuit, false);
            boardingPivot = new GameObject("Boarding suit / lean").transform;
            boardingPivot.SetParent(boardingSuit, false);
            var tint = new MaterialPropertyBlock();
            void Part(string label, PrimitiveType shape, Vector3 scale, Vector3 offset, Color colour, Transform under)
            {
                var part = Primitive(label, shape, RockMaterial, scale);
                part.SetParent(under, false);
                part.localPosition = offset;
                tint.SetTexture("_BaseMap", Texture2D.whiteTexture);
                tint.SetColor("_BaseColor", colour);
                tint.SetColor("_Color", colour);
                tint.SetFloat("_Smoothness", .66f);
                part.GetComponent<Renderer>().SetPropertyBlock(tint);
            }
            Color shell = new Color(.79f, .87f, .97f), glass = new Color(.02f, .11f, .18f);
            Part("Suit", PrimitiveType.Capsule, new Vector3(.53f, .59f, .43f), Vector3.zero, shell, boardingPlaceholder);
            Part("Pack", PrimitiveType.Cube, new Vector3(.38f, .48f, .19f), new Vector3(0, .06f, -.22f), glass, boardingPlaceholder);
            Part("Pack stripe", PrimitiveType.Cube, new Vector3(.31f, .07f, .02f), new Vector3(0, .17f, -.32f), new Color(1, .46f, .07f), boardingPlaceholder);
            Part("Helmet", PrimitiveType.Sphere, Vector3.one, Vector3.zero, shell, boardingHelmet);
            Part("Visor", PrimitiveType.Sphere, new Vector3(1.02f, .63f, .78f), new Vector3(0, .02f, .2f), glass, boardingHelmet);
            ShowCapsule();
            // Cache the selected suit during setup so its first deployment does no asset loading.
            if (craftEnabled) WearSuit(CraftSaboteur);
            WearSuit("luke");
        }

        // The capsule's helmet sat 0.61 m above its middle and was 0.5 m across.
        void ShowCapsule()
        {
            boardingFigure = null;
            boardingHelmet.gameObject.SetActive(true);
            boardingPlaceholder.gameObject.SetActive(true);
            boardingPivot.gameObject.SetActive(false);
            boardingHelmet.localPosition = Vector3.up * .61f;
            boardingHelmet.localRotation = Quaternion.identity;
            boardingHelmet.localScale = new Vector3(.49f, .51f, .52f);
        }

        /// <summary>Dresses the boarding member in their chapter one suit, or keeps the capsule.</summary>
        void WearSuit(string member)
        {
            if (!SuitedBoarding || string.IsNullOrWhiteSpace(member)) { ShowCapsule(); return; }
            if (!boardingFigures.TryGetValue(member, out var figure))
            {
                figure = null;
                if (BoardingSuitFigure.Available(member))
                {
                    try { figure = new BoardingSuitFigure(member, boardingPivot, RockMaterial, craftEnabled || bay != null); }
                    catch (System.Exception problem) { Debug.LogWarning("Boarding keeps the capsule; the " + member + " suit didn't load: " + problem.Message, this); }
                }
                boardingFigures[member] = figure;
            }
            if (figure == null) { ShowCapsule(); return; }
            foreach (var other in boardingFigures.Values) if (other != null) other.root.gameObject.SetActive(other == figure);
            boardingFigure = figure;
            boardingHelmet.gameObject.SetActive(figure.Helmet == null);
            if (figure.Helmet != null && craftWorkCue != null) craftWorkCue.GetComponent<Renderer>().sharedMaterial = figure.SeamLight;
            boardingPlaceholder.gameObject.SetActive(false);
            boardingPivot.gameObject.SetActive(true);
            // Hips at the middle the capsule used, so the latch and hatch offsets still fit.
            figure.root.localPosition = Vector3.zero;
            figure.Pose(false, false, 0, true);
            figure.root.localPosition = -figure.Middle;
            boardingHelmet.localScale = new Vector3(.30f, .31f, .32f);
        }

        void ResetBoarding()
        {
            if (!tuning.EnableBoarding) return;
            if (OldBoardingMotion) tuning.Boarding.BrakeEarly = false; // Only the encounter-local copy.
            boarding = new BoardingState(tuning.Boarding) { UseHatch = bay != null };
            ResetSuitMotion();
            overheadReach = deckWeight = 0;
            deckTurn = Quaternion.identity;
            boardingCamera = new BoardingCameraState { CalmSwing = !OldBoardingMotion, CloseFollow = !OldBoardingMotion };
            boardingPlace = new BoardingSuitPlace();
            boardingInput = default;
            boardingKeyHeld = boardingRecall = boardingTriggerHeld = false;
            boardingSuit.gameObject.SetActive(false);
        }

        EnemyView BoardingEnemy(string id)
        {
            foreach (var enemy in enemies)
                if (enemy.Id == id) return enemy;
            return null;
        }

        // Read edges once per Update, before a break, a roll or a wingman run can
        // start. B and D-pad down keep their usual roles without a lock.
        void ReadBoardingCommand(Keyboard keyboard)
        {
            if (boarding == null) return;
            if (keyboard == null || !keyboard.bKey.isPressed) boardingKeyHeld = false;
            bool key = combatArmed && keyboard != null && keyboard.bKey.wasPressedThisFrame;
            bool pad = ControllerArmed && controllerActions.Wingman;
            if ((key || pad) && (boarding.Outside || Tactics.HasConfirmedLock || CraftSabotageReady))
            {
                boardingKeyHeld |= key;
                controllerActions.Wingman = false;
                if (boarding.Outside) boardingRecall = true;
                // SD-182: a picked weak spot on a large craft comes first; a locked fighter otherwise, as before.
                else if (TryDeployToCraft()) { }
                else
                {
                    var enemy = BoardingEnemy(Tactics.LockedTargetId);
                    if (enemy == null || enemy.Dead) return;
                    // A shield blocks a finisher. Don't promise a dismantle until
                    // the regular word-breath mechanic has broken that shield.
                    if (enemy.Combat.ShieldIntact) Message("Break the shield with word breath before boarding");
                    else
                    {
                        string member = string.IsNullOrWhiteSpace(PartySidekickId) ? "luke" : PartySidekickId;
                        // SD-182: an agile racer is taken apart in one sabotage, at the member's own pace.
                        boarding.Deploy(member, enemy.Id, BoardingDragon.From(Flight), AgilePull(enemy) ? SabotageStyle.For(member).WorkScale : 1);
                    }
                }
            }
            // R2 held for Work must be released before it can fire a volley.
            if (!controllerActions.Fire) boardingTriggerHeld = false;
            else if (FollowingMember) boardingTriggerHeld = true;
            else if (boardingTriggerHeld) controllerActions.Fire = false;
        }

        void ReadMemberInput(Keyboard k, Mouse mouse, bool launching)
        {
            independentBankInput = repairHold = 0;
            pendingMissile = pendingBreath = RepairSelectorOpen = controllerSelectorOwned = false;
            if (launching)
            {
                // The pointer and throttle were lining up the dragon on the launch frame.
                pointerActive = false;
                Flight.CancelHeldBreak();
                boardingInput = default;
                return;
            }

            bool space = k != null && k.spaceKey.isPressed;
            if (!combatArmed && !space && !boardingKeyHeld && (k == null || !k.bKey.isPressed) &&
                (mouse == null || (!mouse.leftButton.isPressed && !mouse.middleButton.isPressed)))
                combatArmed = true;
            Vector2 steer = Vector2.zero;
            float throttle = 0;
            if (k != null && combatArmed)
            {
                steer.x = (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1 : 0) -
                          (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1 : 0);
                steer.y = (k.upArrowKey.isPressed || k.wKey.isPressed ? 1 : 0) -
                          (k.downArrowKey.isPressed || k.sKey.isPressed ? 1 : 0);
                throttle = (k.rKey.isPressed ? 1 : 0) - (k.fKey.isPressed ? 1 : 0);
            }
            if (ControllerArmed)
            {
                if (controllerActions.Steer != Vector2.zero) steer = controllerActions.Steer;
                if (controllerActions.Throttle != 0) throttle = controllerActions.Throttle;
            }
            if (steer != Vector2.zero) pointerActive = false;
            else if (combatArmed && pointerActive && !MouseAimMode && pointer.magnitude > .1f)
                steer = pointer.normalized * Mathf.InverseLerp(.1f, .9f, pointer.magnitude);

            bool work = (combatArmed && space) || (ControllerArmed && controllerActions.Fire);
            boardingInput = BoardingInput.Piloted(steer, throttle, work, boardingRecall);
        }

        internal Vector3? MemberHatch => FrameBoardingHatch && bay != null ? bay.Root.position : (Vector3?)null;

        internal Vector3? MemberDestination
        {
            get
            {
                if (!FollowingMember) return null;
                if (CraftRun)
                {
                    var target = largeCraft.BoardingTarget(boarding.TargetId);
                    return target.Position + target.Rotation * target.LatchOffset;
                }
                var enemy = BoardingEnemy(boarding.TargetId);
                return enemy == null || enemy.Dead ? (Vector3?)null : enemy.Position + enemy.RolePilot.Rotation * boarding.Tuning.LatchOffset;
            }
        }

        /// <summary>SD-182: the flyer is pulled toward an agile racer once in range (Paul, December 28).</summary>
        bool AgilePull(EnemyView enemy) => (tuning.EnableAgilePull || LargeCraftRequested) && enemy.Combat.Role == EnemyRole.Racer;

        void TickBoarding(float dt)
        {
            if (boarding == null || !boarding.Outside) return;
            // The deployed member stays with the original target even when the
            // dragon's reticle moves, or the enemy disappears during approach.
            bool craft = LargeCraftState.IsBoardingId(boarding.TargetId);
            var enemy = craft ? null : BoardingEnemy(boarding.TargetId);
            BoardingTarget? target = craft ? CraftBoardingTarget(boarding.TargetId) : null;
            if (enemy != null)
                target = new BoardingTarget(enemy.Id, enemy.Position, enemy.RolePilot.Velocity,
                    enemy.RolePilot.Rotation, !enemy.Dead);
            if (enemy != null && AgilePull(enemy)) target = target.Value.Pulled();
            int before = boarding.Dismantles;
            string targetId = boarding.TargetId;
            bool following = FollowingMember;
            boarding.Tick(dt, BoardingDragon.From(Flight), target, boardingInput);
            if (following && !FollowingMember) pointerActive = false;
            boardingRecall = false;
            if (boarding.Dismantles > before && craft) CraftSabotaged(targetId);
            else if (boarding.Dismantles > before && enemy != null)
                DamageEnemy(enemy, enemy.Health, WeaponKind.Finisher, boarding.Position);
        }

        // Keep the hatch reachable during a comeback or the existing wreck drift,
        // even though normal flight simulation has stopped.
        void TickBoardingRecovery(float dt)
        {
            if (boarding == null || !boarding.Outside) return;
            boarding.Tick(dt, new BoardingDragon(playerRoot.position, wreckVelocity, Flight.Rotation),
                null, new BoardingInput(Vector2.zero, recall: true));
        }

        void PresentBoarding(float dt, bool snap)
        {
            if (boarding == null) return;
#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
            boardingCameraStep = dt;
#endif
            // The simulation follows a moving latch with a spring. Once attached,
            // keep the visible suit on the fighter even when the pilot banks, and
            // ease it on and off. The camera still follows the smooth flight
            // path, looking at the visible suit.
            bool working = boarding.Phase == BoardingPhase.Dismantling;
            var drone = (working || boarding.Phase == BoardingPhase.Docking) && !LargeCraftState.IsBoardingId(boarding.TargetId)
                ? BoardingEnemy(boarding.TargetId) : null;
            var attached = working ? drone : null;
            Quaternion fighter = attached != null ? attached.RolePilot.Rotation : Quaternion.identity;
            Vector3? latch = null;
            if (attached != null) latch = attached.Position + fighter * boarding.Tuning.LatchOffset;
            else if (CraftLatch(out Vector3 craftLatch, out Quaternion craftRotation)) { latch = craftLatch; fighter = craftRotation; }
            boardingPlace.Tick(dt, boarding, playerRoot.position + playerRoot.rotation * boarding.Tuning.HatchOffset, latch, fighter, snap);
            Vector3 shown = boardingPlace.Position;
            if (boarding.Outside && dressedRun != boarding.Runs)
            {
                WearSuit(boarding.Member);
                dressedRun = boarding.Runs;
                float stature = boardingFigure?.height ?? 1.2f;
                bay?.Fit(stature);
                boarding.FitSuit(stature);
                boardingLean = 0;
            }
            if (boardingSuit.gameObject.activeSelf != boarding.Visible) boardingSuit.gameObject.SetActive(boarding.Visible);
            Quaternion turn = boardingPlace.Rotation;
            // The latch spring can trail a banking racer by a metre. Finish the
            // visible landing in the drone's frame before work starts and carry
            // the final correction briefly into takeoff, even on early recall.
            if (drone != null && boardingFigure != null && string.Equals(boarding.Member, "luke", System.StringComparison.OrdinalIgnoreCase))
            {
                Quaternion hull = drone.RolePilot.Rotation;
                Vector3 dock = drone.Position + hull * boarding.Tuning.LatchOffset;
                float gap = Vector3.Distance(shown, dock);
                deckWeight = working ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(9, boarding.Tuning.LatchDistance + .2f, gap));
                Vector3 up = hull * Vector3.up;
                Vector3 hips = dock - up * .05f;
                deckOffset = hips - shown;
                // Clear the ridge while folding the legs on the last few metres.
                deckOffset += up * ((1 - deckWeight) * (1.2f + Mathf.Max(0, Vector3.Dot(deckOffset, up))));
                deckTurn = hull * Quaternion.Inverse(turn);
            }
            else deckWeight = !boarding.Outside || snap ? 0 : Mathf.MoveTowards(deckWeight, 0, dt * 4);
            if (deckWeight > 0)
            {
                shown += deckOffset * deckWeight;
                turn = Quaternion.Slerp(turn, deckTurn * turn, deckWeight);
            }
            // The state tracks the latch. The displayed hips hang below the
            // plate, leaving room for the helmet and two raised hands.
            Vector3? seat = null;
            bool dressed = boarding.Outside && boardingFigure?.Helmet != null;
            bool overhead = dressed && CraftRun && (boarding.Phase == BoardingPhase.Docking || latch.HasValue || boarding.ClearingPlate);
            bool closeWork = overhead && gel != null && SabotageStyle.For(boarding.Member) == SabotageStyle.Luna;
            float reach = overhead ? 1 : 0;
            overheadReach = snap || !dressed ? reach : Mathf.MoveTowards(overheadReach, reach, dt * (overhead ? 3 : 1.7f));
            if (dressed)
            {
                float height = boardingFigure.height;
                float lift = Mathf.SmoothStep(0, 1, overheadReach);
                // Hang back from the pressure lock as it bulges. Ease off with
                // the overhead pose so the helmet never snaps up on release.
                float give = gel != null && SabotageStyle.For(boarding.Member) == SabotageStyle.Luna
                    ? .035f + .053f * gel.Pressure.Swell : 0;
                shown += Vector3.down * ((height * .69f + .065f + give) * lift);
                // Ease in on the same rate-limited orbit as the normal follow camera.
                // Keep the seat below the belly, or above the moving racer's deck.
                if (overhead)
                    seat = largeCraft.Rotation * (closeWork ? new Vector3(1.18f, -.96f, 1.33f) :
                        new Vector3(1.31f, -.85f, 1.59f)) * height;
                else if (deckWeight > 0 && drone != null)
                    seat = turn * new Vector3(1.45f, .73f, 1.05f) * height;
                else if (boarding.Tethered && (boarding.Phase == BoardingPhase.Docking || attached != null))
                    seat = boardingPlace.Rotation * new Vector3(1.47f, .52f, 1.48f) * height;
            }
            // The smallest child disappeared at a fixed adult camera distance, especially on return.
            boardingCamera.CloseDistance = boardingFigure == null ? 3.5f : bay != null
                ? BoardingCameraState.FlightSeat(boardingFigure.height) : Mathf.Clamp(boardingFigure.height * 3.1f, 2.25f, 3.5f);
            if (bay != null) PresentBay(dt, ref shown, ref turn, ref seat);
            Vector3 focus = shown + turn * Vector3.forward * (.2f * deckWeight);
            if (closeWork)
            {
                float frame = overheadReach * (boarding.ClearingPlate ? 1 - BoardingState.Ramp(.12f, .42f, boarding.PhaseTime) : 1);
                focus += largeCraft.Rotation * new Vector3(.04f, .235f, .067f) * frame;
            }
            Vector3? tetherDestination = FrameRacerDeck && boarding.Tethered && boarding.Phase == BoardingPhase.Flying
                ? MemberDestination : null;
            boardingCamera.Tick(dt, chaseCamera, boarding, snap, ReducedMotion, focus, seat, tetherDestination, MemberHatch);
            if (boarding.Outside)
            {
                boardingSuit.SetPositionAndRotation(shown, turn);
                PresentBoardingFigure(dt, snap);
                if (Injecting && boardingFigure != null)
                    boardingFigure.PumpGel(gel, ReducedMotion);
            }
            gel?.Draw(Injecting && boardingFigure != null, boardingFigure?.TetherAnchor ?? Vector3.zero, overheadReach, ReducedMotion);
            PresentLine();
        }
    

        void ReleaseBoardingSuits()
        {
            line?.Release(); bay?.Release();
            gel?.Release(); gunship?.Release();
            foreach (var figure in boardingFigures.Values) figure?.Release();
            boardingFigures.Clear();
            boardingFigure = null;
        }

        // Lean into the flight, crouch on the hull to work, stand to climb back in. The helmet
        // follows the suit's head.
        void PresentBoardingFigure(float dt, bool snap)
        {
            if (boardingFigure == null) return;
            var phase = boarding.Phase;
            bool fly = phase == BoardingPhase.Deploying || phase == BoardingPhase.Flying || phase == BoardingPhase.Docking || phase == BoardingPhase.Returning;
            bool work = phase == BoardingPhase.Dismantling;
            float lean = fly ? 38 : 0;
            // SD-182: on a large craft each member leans, lands and works their own way (SabotageStyle, SabotageBeats).
            if (CraftRun)
            {
                var style = SabotageStyle.For(boarding.Member);
                lean = sabotageBeats.Lean(style);
                fly = sabotageBeats.Fly > .5f;
                work = sabotageBeats.Beat == SabotageBeat.Sabotage;
            }
            lean = Mathf.Lerp(lean, -12, overheadReach);
            boardingLean = snap ? lean : Mathf.Lerp(boardingLean, lean, 1 - Mathf.Exp(-5 * dt));
            float pitch = Mathf.Lerp(boardingLean, 80 + 5 * thrust - 28 * braking + 5 * boarding.Yank, prone);
            pitch = Mathf.Lerp(pitch, BoardingSuitFigure.DeckLean, deckWeight) * (1 - boarding.Cradle);
            // Roll about the direction of travel, then put the spine along it.
            boardingPivot.localRotation = Quaternion.AngleAxis(-bank * 28 * prone, Vector3.forward) * Quaternion.Euler(pitch, 0, 0);
            boardingFigure.Pose(fly, work, snap ? 1 : dt, ReducedMotion, overheadReach, sabotageBeats.Stroke, deckWeight,
                prone, thrust, braking, boarding.Yank, bank, boarding.Cradle, railReach, deckStrain);
            boardingFigure.Glow(dt, ReducedMotion);
            Transform helmet = boardingFigure.Helmet?.Root ?? boardingHelmet;
            helmet.SetPositionAndRotation(boardingFigure.HeadCentre, boardingFigure.HelmetRotation);
        }
    }
}
