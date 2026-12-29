using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// SD-182 in the Dogfight scene: a large craft whose parts the dragon picks off, and whose armoured weak spot a family
    /// member boards and sabotages before the locked dragon finishes it. Off unless tuning.EnableLargeCraft or
    /// <c>-largeCraft</c>. Rules live in LargeCraftState, BoardingState and SabotageStyle; this file only reads input,
    /// routes shots and boarding, and presents the carrier and its mechanical fittings.
    /// Keys: the aim picks the part nearest it; [ and ] (or the mouse wheel) cycle; B sends a member to a marked weak spot.
    /// </summary>
    public sealed partial class DogfightEncounter
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool LargeCraftRequested = false;
#else
        public static bool LargeCraftRequested = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-largeCraft") >= 0;
#endif
        LargeCraftState largeCraft;
        readonly SabotageBeats sabotageBeats = new SabotageBeats();
        Transform craftRoot, craftWeakPlate, craftWorkCue;
        BoardingTripoShell gunship;
        BoardingGoo gel;
        bool Injecting => gel != null && CraftRun && boarding.Phase == BoardingPhase.Dismantling &&
            SabotageStyle.For(boarding.Member) == SabotageStyle.Luna;
        readonly Dictionary<string, Transform> craftPartViews = new Dictionary<string, Transform>();
        float craftRespawn, craftPlateOpen, craftPlateRate;
        int craftSabotagesSeen;
        bool craftEnabled;

        internal LargeCraftState LargeCraft => largeCraft;
        internal SabotageBeats SabotageBeats => sabotageBeats;
        internal bool CraftRun => boarding != null && boarding.Outside && LargeCraftState.IsBoardingId(boarding.TargetId);

        /// <summary>True when B would send a member to the picked part: it is the marked, still-closed weak spot.</summary>
        internal bool CraftSabotageReady => largeCraft != null && boarding != null && !boarding.Outside && largeCraft.Selected != null &&
            largeCraft.CanSabotage(largeCraft.SelectedId);

        void InitializeLargeCraft()
        {
            craftEnabled = tuning.EnableLargeCraft || LargeCraftRequested;
            if (!craftEnabled) return;
#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
            // Preview Luke's wrist-line technique without editing the scene.
            // The campaign still supplies its own sidekick through CraftSaboteur.
            if (LargeCraftRequested && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-lukePlate") >= 0)
                tuning.LargeCraftSaboteur = "luke";
#endif
            if (!tuning.EnableBoarding) tuning.EnableBoarding = true; // The weak spot needs a member. Only the encounter-local copy.
            craftRoot = new GameObject("Carrier / armoured reactor").transform;
            craftRoot.SetParent(transform, false);
            var tint = new MaterialPropertyBlock();
            Transform Part(string label, PrimitiveType shape, Vector3 scale, Vector3 at, Color colour, Transform under)
            {
                var part = Primitive(label, shape, RockMaterial, scale);
                part.SetParent(under, false); part.localPosition = at;
                tint.SetTexture("_BaseMap", Texture2D.whiteTexture);
                tint.SetColor("_BaseColor", colour); tint.SetColor("_Color", colour); tint.SetFloat("_Smoothness", .55f);
                part.GetComponent<Renderer>().SetPropertyBlock(tint);
                return part;
            }
            var t = tuning.LargeCraft;
            // A long hull along +z, as LargeCraftState measures it.
            var hull = Part("Hull", PrimitiveType.Capsule, new Vector3(t.HullRadius * 2, t.HullHalfLength + t.HullRadius, t.HullRadius * 2), Vector3.zero, new Color(.30f, .32f, .36f), craftRoot);
            hull.localRotation = Quaternion.Euler(90, 0, 0);
            var probe = LargeCraftState.Lab(Vector3.zero, Quaternion.identity, t);
            foreach (var p in probe.Parts)
            {
                Color colour = p.Kind == SubsystemKind.Shield ? new Color(.25f, .85f, 1f) : p.Kind == SubsystemKind.Turret ? new Color(1f, .62f, .18f) :
                    p.Kind == SubsystemKind.Engine ? new Color(1f, .38f, .08f) : new Color(1f, .80f, .22f); // V9: the weak spot is gold.
                var view = Part(p.Id, p.Kind == SubsystemKind.Turret ? PrimitiveType.Cylinder : PrimitiveType.Sphere, Vector3.one * p.Radius * 2, p.Local, colour, craftRoot);
                craftPartViews[p.Id] = view;
                if (p.Armored)
                    craftWeakPlate = Part(p.Id + " / armour plate", PrimitiveType.Cube, new Vector3(p.Radius * 2.6f, .5f, p.Radius * 2.6f),
                        p.Local + p.Normal * (p.Radius + .3f), new Color(.22f, .23f, .26f), craftRoot);
            }
            gunship = new BoardingTripoShell(craftRoot, RockMaterial, tripoHulls);
            hull.gameObject.SetActive(!gunship.Ready);
            if (craftWeakPlate != null) gel = new BoardingGoo(craftRoot, craftWeakPlate, RockMaterial, tripoHulls);
            craftWorkCue = Part("Sabotage cue", PrimitiveType.Sphere, Vector3.one * .9f, Vector3.zero, Color.white, transform);
            craftWorkCue.gameObject.SetActive(false);
            craftRoot.gameObject.SetActive(false);
        }

        void ResetLargeCraft()
        {
            if (!craftEnabled) return;
            SpawnLargeCraft();
            sabotageBeats.Reset();
            craftSabotagesSeen = 0; craftPlateOpen = craftPlateRate = 0;
        }

        void SpawnLargeCraft()
        {
            // Ahead and a little below, heading the same way, so the first pass is a chase.
            Vector3 at = Flight.Position + Flight.Forward * 320 + Vector3.down * 25;
            largeCraft = LargeCraftState.Lab(at, Quaternion.LookRotation(Flight.Forward, Vector3.up), tuning.LargeCraft);
            craftRespawn = 0;
            craftPlateOpen = craftPlateRate = 0;
            gel?.Reset();
            foreach (var view in craftPartViews.Values) view.gameObject.SetActive(true);
            craftRoot.gameObject.SetActive(true);
        }

        /// <summary>[ and ] or the wheel cycle the pick. Read once per Update, beside boarding's B.</summary>
        void ReadLargeCraftCommand(Keyboard keyboard)
        {
            if (largeCraft == null || FollowingMember || !combatArmed) return;
            int step = 0;
            if (keyboard != null) { if (keyboard.rightBracketKey.wasPressedThisFrame) step++; if (keyboard.leftBracketKey.wasPressedThisFrame) step--; }
            var mouse = Mouse.current;
            if (mouse != null) { float wheel = mouse.scroll.ReadValue().y; if (wheel > 0) step--; else if (wheel < 0) step++; }
            if (step != 0 && largeCraft.Cycle(step)) sound.PlayLockStart();
        }

        string CraftSaboteur => string.IsNullOrWhiteSpace(PartySidekickId) ? tuning.LargeCraftSaboteur : PartySidekickId;

        /// <summary>Send the lab's saboteur (or the party's sidekick) to the picked weak spot, at their own pace.</summary>
        bool TryDeployToCraft()
        {
            if (!CraftSabotageReady) return false;
            string member = CraftSaboteur;
            var style = SabotageStyle.For(member);
            if (!boarding.Deploy(member, LargeCraftState.BoardingId(largeCraft.SelectedId), BoardingDragon.From(Flight), style.WorkScale)) return false;
            sabotageBeats.Reset();
            return true;
        }

        void TickLargeCraft(float dt)
        {
            if (!craftEnabled || largeCraft == null) return;
            if (largeCraft.Defeated)
            {
                if ((craftRespawn += dt) > 8 && !CraftRun) SpawnLargeCraft();
                return;
            }
            largeCraft.Tick(dt);
            largeCraft.Aim(Muzzle, AimWorld - Muzzle);
            bool lyla = string.Equals(tuning.LargeCraftScanner, "lyla", System.StringComparison.OrdinalIgnoreCase);
            if (!largeCraft.Scanned && Vector3.Distance(largeCraft.Position, Flight.Position) < 450) largeCraft.Scan(lyla);
            if (Quiet || RegroupSeconds > 0) return;
            // Nobody is hurt: the turrets hold fire while a member is outside.
            foreach (var shot in largeCraft.Turrets(dt, Flight.Position, boarding != null && boarding.Outside))
                SpawnBolt(shot.Origin, shot.Direction * 210 + largeCraft.Velocity, true, 7);
        }

        /// <summary>The boarding target for a craft part, or null when the craft is gone.</summary>
        BoardingTarget? CraftBoardingTarget(string id) => largeCraft == null ? (BoardingTarget?)null : largeCraft.BoardingTarget(id);

        void CraftSabotaged(string boardingId)
        {
            var part = largeCraft?.FromBoardingId(boardingId);
            if (part == null || !largeCraft.Sabotage(part.Id)) return;
            if (gel != null && SabotageStyle.For(boarding.Member) == SabotageStyle.Luna)
            {
                gel.Burst();
                sound.PlayGooPop();
                Rumble(RumbleState.Cue.TetherCatch);
            }
            else sound.PlayRepair();
            craftSabotagesSeen = largeCraft.Sabotages;
        }

        /// <summary>Once a part is locked, the dragon's shots go to it.</summary>
        bool CraftAimPoint(Vector3 muzzle, float shotSpeed, out Vector3 point)
        {
            point = default;
            return largeCraft != null && !largeCraft.Defeated && largeCraft.TryAimPoint(muzzle, shotSpeed, out point);
        }

        /// <summary>A wing laser: if the craft is nearer along the ray than what it hit, the craft takes it instead.
        /// SD-185: the craft is only chosen here; the damage lands when the bolt arrives (LandLaserShots).</summary>
        WingLaserHit CraftLaser(Vector3 origin, WingLaserHit hit, out bool craft)
        {
            craft = false;
            if (largeCraft == null || largeCraft.Defeated) return hit;
            var probe = largeCraft.Probe(origin, hit.Endpoint);
            if (!probe.Hit) return hit;
            craft = true;
            return new WingLaserHit(-1, probe.Point, false);
        }

        /// <summary>A plasma bolt this step: true if the craft took it before any fighter or rock along the step.</summary>
        bool CraftBolt(Vector3 from, Vector3 to, float damage, float nearest)
        {
            if (largeCraft == null || largeCraft.Defeated) return false;
            var probe = largeCraft.Probe(from, to);
            if (!probe.Hit || probe.Fraction >= nearest) return false;
            CraftHitFeedback(largeCraft.Shoot(from, to, damage));
            return true;
        }

        void CraftHitFeedback(CraftShot shot)
        {
            switch (shot.Result)
            {
                case CraftShotResult.Damaged: ordinaryHits++; damageVfx.Burst(shot.Point, 4); sound.PlayHit(); break;
                case CraftShotResult.Shielded: damageVfx.Burst(shot.Point, 2); break;
                case CraftShotResult.Deflected: damageVfx.Burst(shot.Point, 1); break; // A spark and nothing more.
                case CraftShotResult.Hull: damageVfx.Burst(shot.Point, 1); break;
                case CraftShotResult.Destroyed:
                    damageVfx.Burst(shot.Point, 20); sound.PlayExplosion(); FeelExplosion(shot.Point);
                    if (craftPartViews.TryGetValue(shot.SubsystemId, out var view)) view.gameObject.SetActive(false);
                    if (largeCraft.Defeated) enemiesDestroyed++;
                    break;
            }
        }

        /// <summary>Move the carrier, eject or hinge the plate, and show the member's work cue. Before PresentBoarding.</summary>
        void PresentLargeCraft(float dt, bool snap)
        {
            if (!craftEnabled || largeCraft == null) return;
            craftRoot.gameObject.SetActive(!largeCraft.Defeated);
            craftRoot.SetPositionAndRotation(largeCraft.Position, largeCraft.Rotation);
            var weak = largeCraft.WeakSpot;
            if (craftWeakPlate != null && weak != null)
            {
                float goal = weak.Exposed ? 1 : 0;
                if (snap) { craftPlateOpen = goal; craftPlateRate = 0; }
                else for (int i = 0, n = Mathf.Max(1, Mathf.CeilToInt(dt * 240 - 1e-4f)); i < n; i++)
                {
                    float h = dt / n, w = ReducedMotion ? 20 : 10, decay = Mathf.Exp(-w * h), offset = craftPlateOpen - goal, carry = craftPlateRate + w * offset;
                    craftPlateOpen = goal + (offset + carry * h) * decay; craftPlateRate = (craftPlateRate - w * carry * h) * decay;
                }
                int pumps = gel.Pressure.Pumps;
                gel.Tick(dt, weak.Exposed, Injecting, boarding?.Progress ?? 0, ReducedMotion);
                if (Injecting && gel.Pressure.Pumps > pumps)
                {
                    sound.PlayGooPump(gel.Pressure.Pumps);
                    Rumble(RumbleState.Cue.TetherCatch, .22f);
                }
                Vector3 centre = weak.Local + weak.Normal * (weak.Radius + .3f);
                if (gel.Discharged)
                {
                    // The charge unseats the whole lid. The guide throws it
                    // across the keel away from Luna, exposing the gold core.
                    float t = gel.Elapsed;
                    // Travel along the rails until the rim clears the helmet.
                    // The trailing edge lifts, then the lid carries on spinning.
                    float free = Mathf.Max(0, t - .29f);
                    craftWeakPlate.localPosition = centre + new Vector3(-12.6f * t, -.16f * t - 3.2f * free, -2.6f * t);
                    float spin = ReducedMotion ? 0 : t;
                    craftWeakPlate.localRotation = Quaternion.Euler(8 * spin, 55 * spin, 35 * spin);
                }
                else
                {
                    craftWeakPlate.localPosition = centre + weak.Normal * (.6f * craftPlateOpen) + Vector3.back * 4f * craftPlateOpen;
                    craftWeakPlate.localRotation = Quaternion.Euler(-70 * craftPlateOpen, 0, 0);
                }
            }
            bool run = CraftRun;
            var style = run ? SabotageStyle.For(boarding.Member) : null;
            if (run) sabotageBeats.Tick(dt, boarding, style, boardingInput.Work || boarding.Helped);
            bool working = run && !Injecting && sabotageBeats.Beat == SabotageBeat.Sabotage;
            craftWorkCue.gameObject.SetActive(working);
            if (working)
            {
                if (PullingPlate)
                {
                    // A crossbar on the moving cover. Draw the pin down with
                    // the lines. Only the confirmed sabotage opens the plate.
                    float draw = BoardingState.LineStroke(boarding.Progress);
                    craftWorkCue.SetPositionAndRotation(craftWeakPlate.position +
                        craftWeakPlate.rotation * new Vector3(0, -.30f - .16f * draw, .23f),
                        craftWeakPlate.rotation * Quaternion.Euler(-35 * draw, 0, 0));
                    craftWorkCue.localScale = new Vector3(.36f, .083f, .10f);
                    return;
                }
                var target = largeCraft.BoardingTarget(boarding.TargetId);
                float pulse = ReducedMotion ? .5f : .5f + .5f * Mathf.Sin(sabotageBeats.Stroke * Mathf.PI * 2);
                // The old cue was buried inside the gold. Keep it on the outer seam.
                craftWorkCue.SetPositionAndRotation(target.Position + target.Rotation *
                    (target.LatchOffset + new Vector3(0, -.065f, .085f)), target.Rotation);
                craftWorkCue.localScale = new Vector3(.45f, .085f, .13f) * (Mathf.Lerp(.82f, 1.14f, pulse) * sabotageBeats.Work);
            }
        }

        /// <summary>The latch the visible suit holds on a craft part, for PresentBoarding.</summary>
        bool CraftLatch(out Vector3 latch, out Quaternion rotation)
        {
            latch = default; rotation = Quaternion.identity;
            if (!CraftRun || boarding.Phase != BoardingPhase.Dismantling) return false;
            var target = largeCraft.BoardingTarget(boarding.TargetId);
            latch = target.Position + target.Rotation * target.LatchOffset; rotation = target.Rotation;
            return true;
        }

        /// <summary>World places of the craft's parts, for the HUD.</summary>
        internal Vector3 CraftPartWorld(CraftSubsystem part) => largeCraft.World(part);
        internal Vector3 CraftReticleWorld => largeCraft.Reticle;
    }
}
