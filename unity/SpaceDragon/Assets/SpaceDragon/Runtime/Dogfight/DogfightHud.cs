using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>Compact cockpit instruments. All actions route through the encounter.</summary>
    public sealed partial class DogfightHud : MonoBehaviour
    {
        static readonly Color Cyan = new Color(.58f,.91f,.94f,.95f);
        static readonly Color Amber = new Color(1,.67f,.31f,.98f);
        static readonly Color Red = new Color(1,.25f,.16f,.98f);
        static readonly Color Muted = new Color(.59f,.68f,.71f,.85f);
        static readonly Color Ink = new Color(.015f,.04f,.055f,.81f);
        DogfightEncounter encounter;
        GUIStyle label, small, title, number, center, button, letter, overlayTitle;
        float clock;
        TacticalWarning lastWarning;
        float warningAge;
        float width, height, scale;
        // SD-095 clarity pass. Reused every frame so that drawing allocates nothing new.
        readonly List<TargetLabelRequest> labelRequests = new List<TargetLabelRequest>();
        readonly List<TargetLabelPlan> labelPlans = new List<TargetLabelPlan>();
        readonly List<LabelBox> labelBoxes = new List<LabelBox>();
        readonly List<int> labelOrder = new List<int>();
        readonly List<EnemyView> labelEnemies = new List<EnemyView>();
        bool clarity; HudMode mode;
        // Optional flight layout. Pause, recovery, repairs and member control
        // retain their own prompts. No changes to flight, timing or targeting.
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
        static readonly bool CleanHud = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cleanHud") >= 0;
#else
        static readonly bool CleanHud = false; // the web player has no command line
#endif
        bool Compact => CleanHud && mode == HudMode.Flight && !encounter.Paused;
        bool Shows(HudElement element) => HudClarity.Shows(element, mode, clarity, Compact);
        string PrimaryLabel => encounter.UseSpacecraftDragon ? "TWIN LASERS" : "PLASMA";
        bool UsingController => encounter.UsingController;
        public void Configure(DogfightEncounter owner) => encounter = owner;
        public void ResetClock(){clock=warningAge=0;lastWarning=TacticalWarning.None;}
        void Update()
        {
            if (encounter == null || encounter.Paused) return;
            float dt=Time.deltaTime*encounter.CurrentCombatTimeScale;
            clock += dt; warningAge += dt;
            if (encounter.Tactics != null && lastWarning != encounter.Tactics.HighestWarning)
            { lastWarning = encounter.Tactics.HighestWarning; warningAge = 0; }
        }

        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = false, richText = false };
            small = new GUIStyle(label) { fontSize = 13 };
            title = new GUIStyle(label) { fontSize = 18, fontStyle = FontStyle.Bold };
            number = new GUIStyle(label) { fontSize = 30, alignment = TextAnchor.MiddleRight };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            letter = new GUIStyle(center) { fontSize = 45, fontStyle = FontStyle.Bold };
            overlayTitle = new GUIStyle(center) { fontSize = 26, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontSize = 14, padding = new RectOffset(10,10,8,8) };
        }
        void OnGUI()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (SlotPhoto.Active) return;
#endif
            if (encounter == null || encounter.Tactics == null || encounter.Flight == null || encounter.Breath == null) return;
            Styles(); scale = Mathf.Clamp(Screen.height/900f,.5f,2); width = Screen.width/scale; height = Screen.height/scale;
            Matrix4x4 prior = GUI.matrix; Color priorColor = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1)); GUI.color = Color.white;
            try
            {
                if (encounter.CabinActive)
                {
                    DrawCabin();
                    if (encounter.Paused) DrawOverlay();
                    return;
                }
                if (encounter.FollowingMember && !encounter.Dead && !encounter.Comeback.Active)
                {
                    DrawMemberFlight();
                    if (encounter.FlyerProtected) DrawShieldGauge();
                    if (encounter.Paused) DrawOverlay();
                    return;
                }
                // With the clarity switch off every block shows, in the original order.
                clarity = encounter.Tuning.EnableHudClarity; mode = HudClarity.ModeFor(encounter.Comeback.Active, encounter.Dead);
                if (encounter.InstrumentsVisible && mode == HudMode.Flight) DrawCockpit();
                else
                {
                    if (Compact) DrawCompactInstruments();
                    if (Shows(HudElement.Canopy)) DrawCanopy();
                    if (Shows(HudElement.TargetShapes)) { if (clarity || Compact) DrawTargetsClear(Shows(HudElement.TargetWords)); else DrawTargets(); }
                    if (Shows(HudElement.TargetShapes)) DrawLargeCraft();
                    if (Shows(HudElement.Reticle)) DrawAim(); if (Shows(HudElement.Header)) DrawHeader(); if (Shows(HudElement.Warning)) DrawWarning();
                    if (Shows(HudElement.Radar)) DrawRadar(); if (Shows(HudElement.Systems)) DrawSystems(); if (Shows(HudElement.Wingman)) DrawWingman();
                    if (Shows(HudElement.Missiles)) DrawMissiles(); if (Shows(HudElement.Word)) DrawWord(); if (Shows(HudElement.FlightPanel)) DrawFlight();
                }
                if (Shows(HudElement.Toast) && !string.IsNullOrEmpty(encounter.Toast) && (!encounter.InstrumentsVisible || encounter.Toast.Length>36))
                { Panel(new Rect(width/2-270,130,540,36),Cyan,.45f); Text(new Rect(width/2-260,134,520,28),encounter.Toast,Cyan,center); }
                if (encounter.Tactics.IsRepairing) DrawRepairProgress();
                if (encounter.RepairSelectorOpen && !encounter.Paused && !encounter.Dead && !encounter.Comeback.Active) DrawRepairSelector();
                if (encounter.Won && !encounter.Paused && !encounter.Dead && !encounter.Comeback.Active)
                {
                    Panel(new Rect(width/2-225,175,450,52),Cyan,.68f);
                    Text(new Rect(width/2-215,179,430,24),"SQUADRON DISABLED",Cyan,center);
                    Text(new Rect(width/2-215,204,430,20),"Keep flying to collect salvage. ESC opens replay controls.",Muted,small);
                }
                if (encounter.Crashing && !encounter.Paused)
                {
                    Panel(new Rect(width/2-225,height-185,450,64),Red,.84f);
                    Text(new Rect(width/2-210,height-180,420,27),"ARMOR RUPTURE",Amber,center);
                    Text(new Rect(width/2-210,height-151,420,23),"CREW SECURE  /  RECOVERY SYSTEM ACTIVE",Cyan,center);
                }
                if (mode == HudMode.Flight && !encounter.Paused && !encounter.RepairSelectorOpen)
                    DrawShieldGauge();
                if (encounter.FoldWake > 0) DrawFoldWake();
                if (encounter.Paused || (encounter.Dead && !encounter.Crashing)) DrawOverlay();
            }
            finally { GUI.matrix = prior; GUI.color = priorColor; }
        }

        void DrawCanopy()
        {
            // Thin framing leaves the rendered world and wing silhouette visible.
            Line(new Vector2(10,80),new Vector2(10,height-100),new Color(.2f,.44f,.5f,.24f),2);
            Line(new Vector2(width-10,80),new Vector2(width-10,height-100),new Color(.2f,.44f,.5f,.24f),2);
            Line(new Vector2(10,height-100),new Vector2(90,height-10),Muted,.8f);
            Line(new Vector2(width-10,height-100),new Vector2(width-90,height-10),Muted,.8f);
        }
        // Keep the flyer, the one latch they chose and the controls they actually have in view.
        void DrawMemberFlight()
        {
            var member = encounter.Boarding;
            bool home = member.Phase == BoardingPhase.Returning || member.Phase == BoardingPhase.Boarding;
            bool working = member.Phase == BoardingPhase.Dismantling;
            bool landing = member.Phase == BoardingPhase.Docking;
            string mode = home ? "RETURNING" : working ? "SABOTAGE" : landing ? "LANDING" :
                member.Tethered ? "TETHERED" : "SUIT FLIGHT";
            string heading = member.Member.ToUpperInvariant() + "   /   " + mode;
            var panel = new Rect(28, height - 112, 372, 84);
            Panel(panel, Cyan, .92f);
            Text(new Rect(panel.x + 14, panel.y + 9, 240, 24), heading, Cyan, title);
            Text(new Rect(panel.x + 264, panel.y + 9, 96, 24), Mathf.RoundToInt(member.Velocity.magnitude) + " m/s", Cyan, center);
            if (home)
            {
                var hatch = encounter.MemberHatch;
                string status = !hatch.HasValue ? "RETURNING TO DRAGON" :
                    member.Captured ? "CRADLE LOCKED" : "APPROACHING HATCH";
                Text(new Rect(panel.x + 14, panel.y + 43, 340, 24), status, Muted, label);
                if (hatch.HasValue && !member.Captured && Vector3.Distance(member.Position, hatch.Value) > 5f)
                    DrawMemberDestination(hatch.Value, member.Position, Cyan, "HATCH ", height - panel.y + 42);
                return;
            }

            string recall = UsingController ? "DPAD DOWN  /  RECALL" : "B  /  RECALL";
            if (working || landing)
            {
                string work = UsingController ? "HOLD R2" : "HOLD SPACE";
                Text(new Rect(panel.x + 14, panel.y + 34, 352, 24), work + "  /  WORK     " + recall, Amber, small);
                Bar(new Rect(panel.x + 14, panel.y + 64, 344, 5), member.Progress, Amber);
                return;
            }

            if (member.Tethered)
                Text(new Rect(panel.x + 14, panel.y + 43, 350, 24), "PULLING TO DECK     " + recall, Amber, small);
            else
            {
                string steer = UsingController ? "LEFT STICK  /  FLY     DPAD LEFT, RIGHT  /  SPEED" :
                    "WASD OR ARROWS  /  FLY     R, F  /  SPEED";
                Text(new Rect(panel.x + 14, panel.y + 33, 350, 23), steer, Cyan, small);
                Text(new Rect(panel.x + 14, panel.y + 54, 350, 23), "RELEASE TO TRACK     " + recall, Amber, small);
            }

            var goal = encounter.MemberDestination;
            if (goal.HasValue) DrawMemberDestination(goal.Value, member.Position, Amber);
        }

        void DrawMemberDestination(Vector3 goal, Vector3 memberPosition, Color color,
            string labelPrefix = "", float bottomInset = 54)
        {
            var view = encounter.GameCamera.WorldToViewportPoint(goal);
            Vector2 half = new Vector2(width, height) * .5f;
            Vector2 delta = new Vector2((view.x - .5f) * width, (.5f - view.y) * height);
            if (view.z <= 0) delta = delta.sqrMagnitude > 1 ? -delta.normalized * width : Vector2.right * width;
            float verticalLimit = half.y - (delta.y > 0 ? bottomInset : 54);
            float extent = Mathf.Max(Mathf.Abs(delta.x) / Mathf.Max(1, half.x - 48),
                Mathf.Abs(delta.y) / Mathf.Max(1, verticalLimit));
            Vector2 p = half + delta / Mathf.Max(1, extent);
            if (extent > 1)
            {
                Vector2 d = delta.normalized, wing = new Vector2(-d.y, d.x);
                Line(p, p - 15 * d + 8 * wing, color, 3);
                Line(p, p - 15 * d - 8 * wing, color, 3);
            }
            else Brackets(new Rect(p.x - 16, p.y - 16, 32, 32), color);
            Text(new Rect(p.x - 48, p.y + 18, 96, 23),
                labelPrefix + Mathf.RoundToInt(Vector3.Distance(memberPosition, goal)) + " m", color, center);
        }

        void DrawWingman()
        {
            float y=height>=750&&width>=1320?(UsingController?316:266):106;
            var member = encounter.Boarding;
            if (member != null && (member.Outside || encounter.Tactics.HasConfirmedLock))
            {
                string key = UsingController ? "DPAD DOWN" : "B";
                string action = key + " / BOARD TARGET";
                if (member.Phase == BoardingPhase.Returning || member.Phase == BoardingPhase.Boarding)
                    action = "RETURNING TO DRAGON";
                else if (member.Outside)
                    action = (UsingController ? "HOLD R2" : "HOLD SPACE") + " / WORK    " + key + " / RECALL";
                Text(new Rect(24,y-11,354,24),action,Cyan,small);
                if (member.Phase == BoardingPhase.Dismantling)
                    Bar(new Rect(24,y+16,246,5),member.Progress,Amber);
                return;
            }
            if(!encounter.Tuning.EnableWingman)return;
            var ally=encounter.Wingman;var p=new Vector2(36,y);Diamond(p,11,Cyan,1.5f);
            Text(new Rect(25,y-11,24,24),UsingController?"↓":"T",Cyan,center);
            Text(new Rect(53,y-11,270,24),ally.Running?"ALLY STRAFING":ally.Ready?(UsingController?"DPAD DOWN / WINGMAN READY":"WINGMAN READY"): "WINGMAN "+Mathf.CeilToInt(ally.CooldownRemaining)+" s",Muted,small);
        }
        void DrawHeader()
        {
            Diamond(new Vector2(38,40),9,Amber,1.8f);
            Text(new Rect(63,25,270,30),"S P A C E   D R A G O N",Amber,title);
            Text(new Rect(64,55,330,24),"DOGFIGHT LAB  /  LOCAL ENCOUNTER",Muted,small);
            Text(new Rect(width-310,27,285,25),"DISABLE THE DRONE SQUADRON",Cyan,label);
            Text(new Rect(width-300,55,270,36),encounter.AliveEnemies+"  HOSTILES",Amber,number);
            Text(new Rect(width/2-95,17,190,23),"HDG "+Mathf.RoundToInt(Mathf.Repeat(encounter.Flight.Rotation.eulerAngles.y,360)).ToString("000"),Muted,center);
        }
        void DrawWarning()
        {
            var warning = encounter.Tactics.HighestWarning;
            float acquired = 0; bool enemyLocked = false;
            EnemyView tracker = null;
            if (encounter.Enemies != null) foreach (var enemy in encounter.Enemies)
            {
                if (enemy.Dead) continue;
                if (tracker == null || (enemy.Locked && !tracker.Locked) ||
                    (enemy.Locked == tracker.Locked && enemy.TargetProgress > tracker.TargetProgress))
                    tracker = enemy;
                acquired = Mathf.Max(acquired,enemy.TargetProgress);
                enemyLocked |= enemy.Locked;
            }
            string message; Color color; bool showLockProgress = false;
            if (warning == TacticalWarning.HullImminent) { message = "HULL FAILURE IMMINENT  —  BREAK AWAY / REPAIR"; color = Red; }
            else if (warning == TacticalWarning.IncomingMissile) { message = UsingController?"INCOMING MISSILE — L1 / R1 ROLL · CIRCLE TURN":"INCOMING MISSILE  —  Q / E ROLL  ·  HOLD B TURN"; color = Red; }
            else if (warning == TacticalWarning.Critical) { message = UsingController?"CRITICAL SYSTEM DAMAGE — HOLD SHARE / CREATE":"CRITICAL SYSTEM DAMAGE  —  HOLD TAB TO REPAIR"; color = Red; }
            else if (encounter.AsteroidClearance >= 0 && !encounter.Dead) { message = "ASTEROID  /  "+Mathf.CeilToInt(encounter.AsteroidClearance)+" m  —  PULL CLEAR"; color = Amber; }
            else if (enemyLocked || acquired > .15f) { message = enemyLocked ? (UsingController?"ENEMY LOCK — L1 / R1 EVADE":"ENEMY LOCK  —  Q / E EVADE") : "ENEMY TRACKING  —  KEEP MOVING"; color = Amber; showLockProgress = true; }
            else if (warning == TacticalWarning.Caution && warningAge < 3) { message = UsingController?"SYSTEM CAUTION — HOLD SHARE / CREATE":"SYSTEM CAUTION  —  HOLD TAB TO INSPECT"; color = Amber; }
            else return;
            if (encounter.InstrumentsVisible && showLockProgress)
            {
                var cue = ThreatBearing.Locate(encounter.Flight.Position,encounter.Flight.Rotation,null,tracker?.Position);
                var strip = new Rect(width/2-155,32,310,39);
                Fill(strip,Ink);
                if (cue.Label!=null) DrawBearing(strip,cue,Amber);
                Text(new Rect(strip.x+138,strip.y+7,163,26),enemyLocked?"ENEMY LOCK":"TRACKING",Amber,center);
                Bar(new Rect(strip.x,strip.yMax-2,strip.width,2),enemyLocked?1:acquired,Amber);
                return;
            }
            var rect = new Rect(width/2-235,55,470,53); Panel(rect,color,.88f);
            // Keep the direction beside its instruction, clear of the aiming reticle.
            var bearing = clarity ? ThreatBearing.Locate(encounter.Flight.Position, encounter.Flight.Rotation,
                encounter.IncomingThreatWorld, showLockProgress ? tracker?.Position : null) : default;
            if (bearing.Label != null && (showLockProgress || warning == TacticalWarning.IncomingMissile))
            {
                DrawBearing(rect, bearing, color);
                if (bearing.Missile) message = UsingController ? "MISSILE  /  L1 OR R1 TO ROLL" : "MISSILE  /  Q OR E TO ROLL";
                Text(new Rect(rect.x+145,rect.y+7,rect.width-153,26),message,color,center);
            }
            else Text(new Rect(rect.x+12,rect.y+7,rect.width-24,26),message,color,center);
            if (showLockProgress) Bar(new Rect(rect.x+25,rect.y+40,rect.width-50,4),enemyLocked?1:acquired,color);
            if (bearing.Label != null && warning == TacticalWarning.IncomingMissile) return;
            if (encounter.IncomingThreatWorld.HasValue && encounter.GameCamera != null)
            {
                var p = encounter.GameCamera.WorldToViewportPoint(encounter.IncomingThreatWorld.Value);
                Vector2 direction = new Vector2(p.x-.5f,.5f-p.y); if (p.z < 0) direction = -direction;
                if (direction.sqrMagnitude < .001f) direction = Vector2.up;
                direction.Normalize(); Vector2 point = new Vector2(width/2,height/2)+direction*110;
                Diamond(point,10,Red,3); Text(new Rect(point.x-42,point.y+14,84,24),"MISSILE",Red,center);
            }
        }
        void DrawBearing(Rect rect, ThreatBearing bearing, Color color)
        {
            Vector2 direction = bearing.Direction;
            Vector2 side = new Vector2(-direction.y, direction.x) * 7;
            Vector2 tip = new Vector2(rect.x + 28, rect.y + 21) + direction * (bearing.Missile ? 9 : 5);
            // Double chevron at launch. Shape carries the escalation without flashing.
            for (int i=0; i < (bearing.Missile ? 2 : 1); i++)
            {
                Vector2 back = tip - direction * 9;
                Line(back + side, tip, color, 3);
                Line(tip, back - side, color, 3);
                tip = back;
            }
            Text(new Rect(rect.x+42,rect.y+7,102,26),bearing.Label,color,center);
        }

        void DrawAim()
        {
            Vector2 p = new Vector2((encounter.AimScreen.x*.5f+.5f)*width,(.5f-encounter.AimScreen.y*.5f)*height);
            Color color = encounter.Tactics.HasConfirmedLock ? Amber : Cyan;
            float size = 16;
            Line(p+Vector2.left*(size+8),p+Vector2.left*7,color,1.4f);
            Line(p+Vector2.right*7,p+Vector2.right*(size+8),color,1.4f);
            Line(p+Vector2.up*(size+8),p+Vector2.up*7,color,1.4f);
            Line(p+Vector2.down*7,p+Vector2.down*(size+8),color,1.4f);
            Fill(new Rect(p.x-1,p.y-1,2,2),color);
            if (encounter.Tactics.LockProgress > 0) Arc(p,30,-90,360*encounter.Tactics.LockProgress,Amber,2,16);
            if (!encounter.InstrumentsVisible && encounter.Tactics.HasConfirmedLock) Text(new Rect(p.x-85,p.y+38,170,24),UsingController?"SQUARE / MISSILE":"ENTER  /  MISSILE",Amber,center);
            else if (!encounter.InstrumentsVisible && encounter.Tactics.LockProgress > 0) Text(new Rect(p.x-85,p.y+38,170,24),"ACQUIRING",Amber,center);
            var confirm = encounter.HitConfirm;
            if (confirm != null && confirm.Visible) DrawHitConfirm(p, confirm);
        }
        /// <summary>The pilot's own shot landed, was stopped by a shield, or finished a target.
        /// Each has its own shape, so it does not depend on colour or on reading.</summary>
        void DrawHitConfirm(Vector2 p, HitConfirmState confirm)
        {
            float grow = encounter.ReducedMotion ? 0 : confirm.Progress;
            if (confirm.Kind == HitConfirmKind.Blocked)
            {
                // Two upright bars: a wall.
                float gap = 13 + 3*grow;
                Line(p+new Vector2(-gap,-11),p+new Vector2(-gap,11),Cyan,2.5f);
                Line(p+new Vector2(gap,-11),p+new Vector2(gap,11),Cyan,2.5f);
                return;
            }
            // Four diagonal ticks between the reticle arms. A kill is larger and adds a diamond.
            bool kill = confirm.Kind == HitConfirmKind.Kill;
            float inner = (kill?12:10) + (kill?7:4)*grow, length = kill?12:7;
            Color color = kill ? Amber : Color.white;
            for (int i=0;i<4;i++)
            {
                Vector2 d = new Vector2(i%2==0?1:-1,i<2?1:-1)*.7071f;
                Line(p+d*inner,p+d*(inner+length),color,kill?2.6f:1.8f);
            }
            if (kill) Diamond(p,(inner+length)*.7071f+9,Amber,2);
        }
        void DrawTargets()
        {
            if (encounter.GameCamera == null) return;
            if (encounter.Enemies != null) foreach (var enemy in encounter.Enemies)
            {
                if (enemy.Dead) continue;
                var v = encounter.GameCamera.WorldToViewportPoint(enemy.Position);
                bool onScreen = ContactCue.OnScreen(v, cockpit: false);
                Color color = enemy.Id == encounter.Tactics.LockedTargetId ? Cyan : Amber;
                if (onScreen)
                {
                    var p = new Vector2(v.x * width, (1 - v.y) * height);
                    Brackets(new Rect(p.x-22,p.y-20,44,40),color);
                    Text(new Rect(p.x-85,p.y-43,170,22),encounter.Tuning.EnableEnemyRoles?enemy.Combat.Role.ToString().ToUpperInvariant():enemy.Id.ToUpperInvariant(),color,center);
                    var locked=encounter.Breath.LockedIds;for(int mark=0;mark<locked.Length;mark++)if(locked[mark]==enemy.CombatId)
                    {Diamond(p+Vector2.up*-57,5,Cyan,2);Text(new Rect(p.x-40,p.y-85,80,20),"BREATH "+(mark+1),Cyan,small);}
                    if(enemy.Combat.ShieldIntact){Arc(p,36,-175,170,Cyan,3,12);Text(new Rect(p.x-65,p.y-65,130,20),"SHIELDED",Cyan,small);}
                    if(encounter.Tuning.EnableClawFinisher&&!enemy.Combat.ShieldIntact&&enemy.Health/enemy.Combat.MaximumHealth<encounter.Tuning.FinisherHealthFraction)
                    {float radius=encounter.ReducedMotion?29:29+3*Mathf.Sin(clock*6);Diamond(p,radius,Amber,3);Text(new Rect(p.x-100,p.y+48,200,22),UsingController?"WOUNDED — CROSS BOOST":"WOUNDED — BOOST THROUGH",Amber,center);}
                    if(enemy.Combat.Latched)Text(new Rect(p.x-85,p.y+48,170,22),UsingController?"LATCHED — L1 / R1":"LATCHED — ROLL",Red,center);
                    float distance = Vector3.Distance(encounter.Flight.Position,enemy.Position);
                    Text(new Rect(p.x-55,p.y+25,110,22),Mathf.RoundToInt(distance)+" m",color,center);
                    if (enemy.Id == encounter.Tactics.TrackingTargetId) Bar(new Rect(p.x-22,p.y+20,44,3),encounter.Tactics.LockProgress,color);
                }
                else DrawContactCue(enemy.Position, color, cockpit: false);
            }
            DrawGasAndSalvage(true);
        }
        /// <summary>SD-182: the large craft's parts. Small brackets on every marked part, a sliding reticle with a lock ring on the
        /// picked one, a health bar, and pictures (not words): a padlock for an armoured weak spot, an open ring once it's sabotaged,
        /// and a pulsing diamond when B would send a member to it.</summary>
        void DrawLargeCraft()
        {
            var craft = encounter.LargeCraft;
            if (craft == null || craft.Defeated || encounter.GameCamera == null) return;
            bool OnScreen(Vector3 world, out Vector2 p)
            {
                var v = encounter.GameCamera.WorldToViewportPoint(world);
                p = new Vector2(v.x * width, (1 - v.y) * height);
                return v.z > 0 && v.x > .02f && v.x < .98f && v.y > (encounter.InstrumentsVisible ? .30f : .06f) && v.y < .94f;
            }
            Color gold = new Color(1, .82f, .3f, .98f);
            foreach (var part in craft.Parts)
            {
                if (!part.Targetable || part == craft.Selected || !OnScreen(encounter.CraftPartWorld(part), out Vector2 p)) continue;
                Color c = part.Kind == SubsystemKind.WeakSpot ? gold : Muted;
                Brackets(new Rect(p.x - 10, p.y - 10, 20, 20), c);
                if (part.NeedsSabotage) DrawPadlock(p + new Vector2(0, -20), c);
            }
            var picked = craft.Selected;
            if (picked == null || !OnScreen(encounter.CraftReticleWorld, out Vector2 r)) return;
            Color tone = picked.Kind == SubsystemKind.WeakSpot ? gold : craft.Locked ? Cyan : Amber;
            float pulse = encounter.ReducedMotion ? 0 : 2 * Mathf.Sin(clock * 6);
            Brackets(new Rect(r.x - 20, r.y - 20, 40, 40), tone);
            Arc(r, 26, -90, 360 * craft.LockProgress, tone, 2.5f, 24);
            Bar(new Rect(r.x - 20, r.y + 26, 40, 3), picked.HealthFraction, tone);
            if (picked.NeedsSabotage) DrawPadlock(r + new Vector2(0, -36), tone);
            else if (picked.Exposed) { Arc(r, 34 + pulse, 0, 360, gold, 2, 28); Bar(new Rect(r.x - 20, r.y + 32, 40, 2), picked.ExposedLeft / craft.Tuning.ExposedSeconds, gold); }
            if (encounter.CraftSabotageReady) Diamond(r, 32 + pulse, gold, 2);
        }
        static void DrawPadlock(Vector2 p, Color c)
        {
            Fill(new Rect(p.x - 6, p.y - 2, 12, 9), c);
            Arc(p + new Vector2(0, -2), 5, 180, 180, c, 2, 8);
        }
        void DrawGasAndSalvage(bool words)
        {
            if(encounter.Tuning.EnableRockWeapons)foreach(var gas in encounter.GasPockets)
            {
                if(gas.Detonated)continue;var view=encounter.GameCamera.WorldToViewportPoint(gas.Position);
                if(view.z<=0)continue;Vector2 point=ViewportPoint(view);Diamond(point,13,Amber,2);
                if(words)Text(new Rect(point.x-40,point.y+16,80,22),"GAS",Amber,center);
            }
            if (encounter.SalvageItems != null) foreach (var item in encounter.SalvageItems)
            {
                var v = encounter.GameCamera.WorldToViewportPoint(item.Position);
                if (v.z <= 0) continue;
                Vector2 p = ViewportPoint(v); Diamond(p,7,Cyan,1.5f);
                if(words)Text(new Rect(p.x-85,p.y+10,170,22),"SALVAGE "+Mathf.RoundToInt(Vector3.Distance(encounter.Flight.Position,item.Position))+" m",Cyan,center);
            }
        }
        /// <summary>
        /// The clarity pass. Shapes are drawn for every enemy as before. Words come from
        /// TargetLabelLayout: a name and one status each, never on top of one another.
        /// </summary>
        void DrawTargetsClear(bool words)
        {
            if (encounter.GameCamera == null) return;
            labelRequests.Clear(); labelEnemies.Clear();
            var tactics = encounter.Tactics; var locked = encounter.Breath.LockedIds;
            Vector2 aim = new Vector2((encounter.AimScreen.x*.5f+.5f)*width,(.5f-encounter.AimScreen.y*.5f)*height);
            if (encounter.Enemies != null) foreach (var enemy in encounter.Enemies)
            {
                if (enemy.Dead) continue;
                var v = encounter.GameCamera.WorldToViewportPoint(enemy.Position);
                bool onScreen = ContactCue.OnScreen(v, cockpit: false);
                if (!onScreen)
                {
                    DrawContactCue(enemy.Position, enemy.Id == tactics.LockedTargetId ? Cyan : Amber, cockpit: false);
                    continue;
                }
                int mark = 0; for (int i=0;i<locked.Length;i++) if (locked[i]==enemy.CombatId) mark = i+1;
                bool wounded = encounter.Tuning.EnableClawFinisher&&!enemy.Combat.ShieldIntact&&enemy.Health/enemy.Combat.MaximumHealth<encounter.Tuning.FinisherHealthFraction;
                bool focus = enemy.Id == tactics.TrackingTargetId || enemy.Id == tactics.LockedTargetId;
                labelRequests.Add(new TargetLabelRequest(v.x*width,(1-v.y)*height,Vector3.Distance(encounter.Flight.Position,enemy.Position),
                    focus,enemy.Combat.ShieldIntact,wounded,enemy.Combat.Latched,mark));
                labelEnemies.Add(enemy);
            }
            // With nothing tracked, the enemy nearest the reticle is the one being worked on.
            int nearest = TargetLabelLayout.FocusIndex(labelRequests,aim.x,aim.y,encounter.Tuning.HudAimRadius);
            if (nearest >= 0 && !labelRequests[nearest].Focus)
            {
                var r = labelRequests[nearest];
                labelRequests[nearest] = new TargetLabelRequest(r.X,r.Y,r.Distance,true,r.Shielded,r.Wounded,r.Latched,r.BreathMark);
            }
            LabelBox? reserved = null;
            if (Shows(HudElement.Reticle) && (tactics.HasConfirmedLock || tactics.LockProgress > 0)) reserved = new LabelBox(aim.x-85,aim.y+38,170,24);
            TargetLabelLayout.Plan(labelRequests,labelPlans,reserved,words,labelBoxes,labelOrder);
            for (int i=0;i<labelRequests.Count;i++)
            {
                var enemy = labelEnemies[i]; var request = labelRequests[i]; var plan = labelPlans[i];
                Vector2 p = new Vector2(request.X,request.Y);
                Color color = enemy.Id == tactics.LockedTargetId ? Cyan : Amber;
                Brackets(new Rect(p.x-22,p.y-20,44,40),color);
                if (request.Shielded) Arc(p,36,-175,170,Cyan,3,12);
                if (request.Wounded) { float radius = encounter.ReducedMotion?29:29+3*Mathf.Sin(clock*6); Diamond(p,radius,Amber,3); }
                // The breath tick sits beside the brackets, clear of the name and the shield arc.
                if (request.BreathMark > 0) Diamond(p+new Vector2(48,-30),5,Cyan,2);
                if (enemy.Id == tactics.TrackingTargetId) Bar(new Rect(p.x-22,p.y+20,44,3),tactics.LockProgress,color);
                if (plan.ShowName)
                    Text(new Rect(p.x-85,plan.NameY,170,22),encounter.Tuning.EnableEnemyRoles?enemy.Combat.Role.ToString().ToUpperInvariant():enemy.Id.ToUpperInvariant(),color,center);
                if (!plan.ShowStatus) continue;
                float w = TargetLabelLayout.WidthOf(plan.Status); var box = new Rect(p.x-w*.5f,plan.StatusY,w,22);
                if (plan.Status == TargetStatus.Latched) Text(box,UsingController?"LATCHED — L1 / R1":"LATCHED — ROLL",Red,center);
                else if (plan.Status == TargetStatus.Wounded) Text(box,UsingController?"WOUNDED — CROSS BOOST":"WOUNDED — BOOST THROUGH",Amber,center);
                else if (plan.Status == TargetStatus.Shielded) Text(box,"SHIELDED",Cyan,center);
                else if (plan.Status == TargetStatus.BreathLock) Text(box,"BREATH "+request.BreathMark,Cyan,center);
                else Text(box,Mathf.RoundToInt(request.Distance)+" m",color,center);
            }
            DrawGasAndSalvage(words);
        }
        Vector2 ViewportPoint(Vector3 v)
        {
            float x = v.z >= 0 ? v.x : 1-v.x, y = v.z >= 0 ? 1-v.y : v.y;
            return new Vector2(Mathf.Clamp(x*width,22,width-22),Mathf.Clamp(y*height,115,height-290));
        }
        void DrawRadar()
        {
            var c = new Vector2(123,height-141); const float radius = 91, range = 800;
            Fill(new Rect(c.x-radius,c.y-radius,radius*2,radius*2),new Color(.01f,.035f,.045f,.84f));
            // At the 1366x768 review canvas, these segment counts stay below
            // one physical pixel of arc error and remove 88 rotated GUI draws.
            Arc(c,radius,0,360,new Color(.48f,.76f,.79f,.55f),1,24);
            Arc(c,radius*.66f,0,360,new Color(.32f,.6f,.65f,.23f),1,20);
            Arc(c,radius*.33f,0,360,new Color(.32f,.6f,.65f,.23f),1,12);
            Line(c+Vector2.left*radius,c+Vector2.right*radius,new Color(.3f,.6f,.65f,.2f),1);
            Line(c+Vector2.up*radius,c+Vector2.down*radius,new Color(.3f,.6f,.65f,.2f),1);
            if (encounter.Enemies != null) foreach (var enemy in encounter.Enemies)
            {
                if (enemy.Dead) continue;
                Vector3 relative = Quaternion.Inverse(encounter.Flight.Rotation)*(enemy.Position-encounter.Flight.Position);
                Vector2 offset = Vector2.ClampMagnitude(new Vector2(relative.x,-relative.z)/range,1)*(radius-6);
                Diamond(c+offset,enemy.Locked?5:3.5f,enemy.Locked?Red:Amber,1.5f);
            }
            if (encounter.SalvageItems != null) foreach (var item in encounter.SalvageItems)
            {
                Vector3 relative = Quaternion.Inverse(encounter.Flight.Rotation)*(item.Position-encounter.Flight.Position);
                Vector2 offset = Vector2.ClampMagnitude(new Vector2(relative.x,-relative.z)/range,1)*(radius-6);
                Fill(new Rect(c.x+offset.x-2,c.y+offset.y-2,4,4),Cyan);
            }
            Line(c+new Vector2(-6,7),c+new Vector2(0,-9),Cyan,2);
            Line(c+new Vector2(0,-9),c+new Vector2(6,7),Cyan,2);
            Text(new Rect(35,height-40,180,23),"RELATIVE RADAR  /  800 m",Muted,small);
        }
        void DrawCompactInstruments()
        {
            var t = encounter.Tactics;
            var f = encounter.Flight;
            var b = encounter.Breath;
            float y = height - 96;
            Panel(new Rect(28,y,235,72),Cyan,.76f);
            Text(new Rect(43,y+6,212,24),Mathf.RoundToInt(f.Speed)+" m/s      "+encounter.AliveEnemies+" HOSTILES",Cyan,label);
            Text(new Rect(43,y+33,80,24),"HULL",t.Hull <= encounter.Tuning.CriticalHealth ? Red : Cyan,small);
            Bar(new Rect(94,y+40,151,5),t.Hull/encounter.Tuning.MaxSystemHealth,t.Hull <= encounter.Tuning.CautionHealth ? Red : Cyan);
            Bar(new Rect(94,y+51,151,3),f.BoostEnergy/f.Tuning.BoostCapacity,Amber);

            float x = width - 263;
            Panel(new Rect(x,y,235,72),Cyan,.76f);
            Text(new Rect(x+15,y+6,210,23),"MISSILES  "+t.MissileCharges+"     "+(t.HasConfirmedLock ? (UsingController?"SQUARE":"ENTER") : ""),Cyan,label);
            string beam = b.Phase == BreathPhase.Charging ? "CHARGE     "+b.ExpectedLetter :
                b.Phase == BreathPhase.Ready ? (b.LockedIds.Length > 0 ? (UsingController?"TRIANGLE   FIRE":"SPACE   FIRE") : "TRACK TARGET") : "FIRE BEAM";
            Text(new Rect(x+15,y+33,205,26),beam,Amber,title);
            if (b.Phase == BreathPhase.Charging)
                Bar(new Rect(x+15,y+61,205,3),b.LetterIndex/4f,Amber);
        }

        void DrawSystems()
        {
            float x = 240,y = height-239; var t = encounter.Tactics;
            // The near-orbit cloud deck can be bright behind the instruments.
            // Keep a compact cockpit backing without changing controls or layout.
            Panel(new Rect(x-10,y-10,248,224),Cyan,.89f);
            SystemBar(x,y,"HULL",t.Hull); SystemBar(x,y+42,"PROPULSION",t.Propulsion); SystemBar(x,y+84,"WEAPONS",t.Weapons);
            Text(new Rect(x,y+134,230,22),"SALVAGE  "+t.Salvage+" / "+encounter.Tuning.SalvageCapacity,Cyan,label);
            Text(new Rect(x,y+160,230,22),"FIELD REPAIRS  "+t.RepairsRemaining+" / "+encounter.Tuning.MaximumRepairs,t.RepairsRemaining>0?Cyan:Amber,label);
            Text(new Rect(x,y+189,240,22),UsingController?"HOLD SHARE / CREATE TO REPAIR":"HOLD TAB  /  SYSTEM REPAIR",Muted,small);
        }
        void SystemBar(float x,float y,string name,float value)
        {
            Color c = value <= encounter.Tuning.CriticalHealth ? Red : value <= encounter.Tuning.CautionHealth ? Amber : Cyan;
            Text(new Rect(x,y,185,23),name,c,small); Text(new Rect(x+160,y-4,64,27),Mathf.CeilToInt(value).ToString(),c,center);
            Bar(new Rect(x,y+24,220,4),value/encounter.Tuning.MaxSystemHealth,c);
        }
        void DrawMissiles()
        {
            float x = width-291; var t = encounter.Tactics;
            Text(new Rect(x,131,250,22),"LOCK-ON MISSILES",Cyan,label);
            for (int i=0;i<encounter.Tuning.MaximumMissileCharges;i++)
            {
                Rect r = new Rect(x+i*53,163,43,12); Fill(r,i<t.MissileCharges?Amber:new Color(.2f,.3f,.32f,.6f));
                if (i==t.MissileCharges && t.MissileCharges<encounter.Tuning.MaximumMissileCharges) Fill(new Rect(r.x,r.y,r.width*t.RechargeProgress,r.height),Cyan);
            }
            string status = t.IsRepairing ? "REPAIRING / LAUNCH INHIBITED" : t.MissileCharges==0 ? "RECHARGING" : t.HasConfirmedLock ? (UsingController?"LOCKED / SQUARE TO LAUNCH":"LOCKED / ENTER TO LAUNCH") : t.LockProgress>0 ? "ACQUIRING / HOLD ON TARGET" : "TRACK A BOGEY TO LOCK";
            Text(new Rect(x,182,275,22),status,t.HasConfirmedLock?Amber:Muted,small);
            if (t.MissileCharges<encounter.Tuning.MaximumMissileCharges)
            {
                Text(new Rect(x,206,275,23),"NEXT CHARGE  "+t.RechargeSecondsRemaining.ToString("0.0")+" s",Muted,small);
                if(t.Weapons<encounter.Tuning.MaxSystemHealth)
                    Text(new Rect(x,230,275,23),"WEAPON DAMAGE / SLOW RECHARGE",Amber,small);
            }
        }
        void DrawWord()
        {
            if(encounter.Comeback.Active){DrawComebackWord();return;}
            var b = encounter.Breath; var rect = new Rect(width-300,height-308,272,176); Panel(rect,Cyan,.91f);
            Text(new Rect(rect.x+16,rect.y+10,240,25),"WORD CHARGE / FIRE BEAM",Cyan,label);
            for (int i=0;i<4;i++)
            {
                string content = i<b.LetterIndex?b.Word[i].ToString():"";
                Color color = i<=b.LetterIndex?Amber:Muted;
                Text(new Rect(rect.x+14+i*56,rect.y+37,48,30),content,color,center);
                // Actual geometry keeps all four charge slots visible even when
                // the player font omits the em-dash glyph.
                Fill(new Rect(rect.x+23+i*56,rect.y+65,30,2),color);
            }
            if (b.Phase==BreathPhase.Charging)
            {
                float pulse = encounter.ReducedMotion ? 1 : .52f+.48f*(.5f+.5f*Mathf.Sin(clock*9));
                Color c = Amber; c.a = pulse; Brackets(new Rect(rect.x+18,rect.y+78,64,68),c);
                Text(new Rect(rect.x+18,rect.y+74,64,72),b.ExpectedLetter?.ToString()??"",c,letter);
                Text(new Rect(rect.x+96,rect.y+82,160,28),"PRESS "+b.ExpectedLetter,Cyan,title);
                Text(new Rect(rect.x+96,rect.y+116,160,23),"Keep flying. Keep dodging.",Muted,small);
            }
            else if (b.Phase==BreathPhase.Ready)
            {
                int locked = b.LockedIds.Length;
                Text(new Rect(rect.x+13,rect.y+83,246,30),encounter.FollowingMember ? "BEAM CHARGED" : locked>0?(UsingController?"TRIANGLE / FIRE BEAM":"SPACE  /  FIRE BEAM"):"CHARGED / TRACK TARGET",Amber,center);
                Text(new Rect(rect.x+13,rect.y+120,246,25),locked>0?locked+" TARGET LOCKED":"Hold the reticle on a bogey",Muted,center);
            }
            else
            {
                var burst = b.Burst;
                Text(new Rect(rect.x+13,rect.y+82,246,34),burst!=null&&burst.Stage=="windup"?"DRAGON WINDUP":"FIRE BEAM",Amber,center);
                if(burst!=null) Bar(new Rect(rect.x+20,rect.y+129,232,5),burst.Progress,Amber);
            }
            Text(new Rect(rect.x+17,rect.y+151,238,21),UsingController?"DPAD UP / CHARGE TOGETHER":"F1  /  CHARGE TOGETHER",Muted,small);
        }
        void DrawComebackWord()
        {
            var recovery=encounter.Comeback;var rect=new Rect(width/2-215,height/2-100,430,200);Panel(rect,Amber,.94f);
            if (encounter.Tuning.EnableHudClarity)
            {
                // The instruction lives in the panel, and the time left is a bar rather than a number to read.
                Text(new Rect(rect.x+12,rect.y+6,406,30),"WAKE THE SHIP  /  SPELL "+ComebackState.Word,Amber,center);
                Bar(new Rect(rect.x+30,rect.y+37,rect.width-60,4),recovery.Remaining/Mathf.Max(.01f,encounter.Tuning.ComebackSeconds),Amber);
            }
            else Text(new Rect(rect.x+12,rect.y+8,406,30),"REAWAKEN  /  "+recovery.Remaining.ToString("0.0")+" s",Amber,center);
            for(int i=0;i<ComebackState.Word.Length;i++)
            {
                Text(new Rect(rect.x+104+i*56,rect.y+43,48,30),i<recovery.LetterIndex?ComebackState.Word[i].ToString():"_",Cyan,center);
            }
            Brackets(new Rect(rect.x+100,rect.y+82,64,64),Amber);
            Text(new Rect(rect.x+100,rect.y+78,64,72),recovery.ExpectedLetter?.ToString()??"",Amber,letter);
            Text(new Rect(rect.x+181,rect.y+97,208,35),"PRESS "+recovery.ExpectedLetter,Cyan,title);
            Text(new Rect(rect.x+12,rect.y+162,406,25),UsingController?"DPAD UP / WAKE TOGETHER · ONE RECOVERY":"F1 / WAKE TOGETHER   ·   ONE RECOVERY",Muted,center);
        }
        void DrawFlight()
        {
            var f = encounter.Flight;
            Panel(new Rect(width-290,height-137,268,126),Cyan,.89f);
            Text(new Rect(width-279,height-130,245,40),Mathf.RoundToInt(f.Speed)+" m/s",Cyan,number);
            Bar(new Rect(width-278,height-81,242,5),f.BoostEnergy/f.Tuning.BoostCapacity,Cyan);
            Text(new Rect(width-278,height-70,242,18),"BOOST",Muted,small);
            Bar(new Rect(width-278,height-46,242,4),f.EvasionEnergy/f.Tuning.EvasionCapacity,Amber);
            Text(new Rect(width-278,height-36,242,18),"EVASION",Muted,small);
            DrawFlightControls();
        }
        void DrawFlightControls()
        {
            // Short canvases need the left column for radar and system health.
            // The complete control legend remains available in the pause menu.
            if (height < 750) return;
            // Keep the lower center clear for the dragon's torso and tail. The
            // control placard stays in the left instrument column; a narrow
            // aspect moves it below the central warning/repair banner region.
            bool compact = width < 1320;
            if(UsingController)
            {
                var padRect=new Rect(32,compact?322:98,compact?270:340,196);Panel(padRect,Cyan,.9f);
                Text(new Rect(padRect.x+12,padRect.y+7,padRect.width-24,23),"LS FLY / RS AIM / TAP R3 VIEW",Cyan,label);
                string[] controls={"R2 "+PrimaryLabel+" / L2 ZOOM","L1/R1 ROLL / L2+L1/R1 BANK","CROSS BOOST / CIRCLE TURN",
                    "SQUARE MISSILE / TRIANGLE BEAM","DPAD UP HELP / DOWN WINGMAN","OPTIONS PAUSE / FULL CONTROLS","DPAD LEFT / RIGHT THROTTLE"};
                for(int i=0;i<controls.Length;i++)Text(new Rect(padRect.x+12,padRect.y+33+i*22,padRect.width-24,21),controls[i],Muted,small);
                return;
            }
            var r = new Rect(32,compact?322:98,compact?252:340,146);
            Panel(r,Cyan,.9f);
            Text(new Rect(r.x+12,r.y+7,r.width-24,23),"MOUSE: "+(encounter.MouseAimMode?"AIM":"FLY")+"  /  M SWITCH",Cyan,label);
            Text(new Rect(r.x+12,r.y+33,r.width-24,21),"ARROWS FLY  /  WADZ AIM  /  V VIEW",Muted,small);
            Text(new Rect(r.x+12,r.y+55,r.width-24,21),"LMB "+PrimaryLabel+"  /  RMB ZOOM",Muted,small);
            if (compact)
            {
                Text(new Rect(r.x+12,r.y+77,r.width-24,21),"SHIFT BOOST  /  Q/E TIMED ROLL",Muted,small);
                Text(new Rect(r.x+12,r.y+99,r.width-24,21),"RMB+Q/E BANK / HOLD B TURN",Muted,small);
                Text(new Rect(r.x+12,r.y+121,r.width-24,21),"ESC PAUSE / CONTROLS",Cyan,small);
            }
            else
            {
                Text(new Rect(r.x+12,r.y+77,r.width-24,21),"SHIFT BOOST / Q/E TIMED ROLL",Muted,small);
                Text(new Rect(r.x+12,r.y+99,r.width-24,21),"RMB+Q/E BANK / HOLD B TURN",Muted,small);
                Text(new Rect(r.x+12,r.y+121,r.width-24,21),"ESC PAUSE / CONTROLS",Cyan,small);
            }
        }
        void DrawRepairProgress()
        {
            // Keep the work area and both maintenance drones visible in the
            // closer chase view. Leave room for the optional victory banner.
            var t = encounter.Tactics; var r = new Rect(width/2-218,encounter.Won?238:175,436,encounter.RepairCode.Active?120:73); Panel(r,Cyan,.82f);
            Text(new Rect(r.x+12,r.y+8,r.width-24,24),"MAINTENANCE DRONES / "+t.RepairSystem.ToString().ToUpperInvariant(),Cyan,center);
            Bar(new Rect(r.x+19,r.y+39,r.width-38,5),t.RepairProgress,Cyan);
            Text(new Rect(r.x+12,r.y+48,r.width-24,22),"MANEUVERING AVAILABLE  ·  BOOST / MISSILES INHIBITED",Muted,small);
            if(encounter.RepairCode.Active)
            {
                string prompt="OPTIONAL "+encounter.RepairCode.Prompt+"  ["+(encounter.RepairCode.Index+1)+"/"+encounter.RepairCode.Length+"]";
                Text(new Rect(r.x+12,r.y+76,r.width-24,28),prompt,encounter.ReducedMotion||Mathf.Sin(clock*6)>0?Amber:Cyan,center);
            }
        }
        void DrawRepairSelector()
        {
            var t = encounter.Tactics; var r = new Rect(width/2-310,height/2-125,620,270); Panel(r,Cyan,.98f);
            Text(new Rect(r.x+20,r.y+13,r.width-40,28),UsingController?"HOLD SHARE / CREATE — CHOOSE A SYSTEM":"FIELD REPAIR  /  CHOOSE A SYSTEM",Cyan,title);
            Text(new Rect(r.x+20,r.y+45,r.width-40,24),"1 SALVAGE  ·  "+encounter.Tuning.RepairSeconds.ToString("0")+" SECONDS  ·  "+t.RepairsRemaining+" ACTIVATIONS REMAIN",Amber,small);
            for (int i=0;i<3;i++)
            {
                float health = t.GetHealth((DragonSystem)i);
                float gain = Mathf.Min(encounter.Tuning.RepairAmount,encounter.Tuning.MaxSystemHealth-health);
                float y = r.y+82+i*52;
                string key=UsingController?(i==0?"LEFT":i==1?"UP":"RIGHT"):(i+1).ToString();
                Text(new Rect(r.x+20,y+8,180,24),key+"  "+((DragonSystem)i).ToString().ToUpperInvariant(),Cyan,label);
                Text(new Rect(r.x+198,y+8,210,24),Mathf.CeilToInt(health)+" → "+Mathf.CeilToInt(health+gain)+"  (+"+Mathf.CeilToInt(gain)+")",Muted,label);
                bool wasEnabled = GUI.enabled;
                GUI.enabled = gain>0&&t.Salvage>0&&t.RepairsRemaining>0&&!t.IsRepairing&&!t.IsDestroyed;
                if (GUI.Button(new Rect(r.x+438,y,158,39),"REPAIR / 1 PART",button)) encounter.ChooseRepair(i);
                GUI.enabled = wasEnabled;
            }
            Text(new Rect(r.x+20,r.y+239,r.width-40,24),"A substantial hit interrupts work. Resources are used only on completion.",Muted,small);
        }
        void DrawOverlay()
        {
            Fill(new Rect(0,0,width,height),new Color(.005f,.015f,.025f,.72f));
            bool hasCredit = encounter.DragonAttribution != null;
            float helpExtra=UsingController?88:0;
            // SD-157: the recorded flight sounds' CC BY credit, shown whenever they play.
            float soundCredit = encounter.HasRecordedFlightSound ? 24 : 0;
            float panelHeight = (hasCredit ? 676 : 548)+helpExtra+soundCredit;
            var r = new Rect(width/2-250,height/2-panelHeight/2,500,panelHeight); Panel(r,encounter.Dead?Red:Cyan,.98f);
            string heading = encounter.Dead?"DRAGON DISABLED":"FLIGHT PAUSED";
            Text(new Rect(r.x+20,r.y+24,r.width-40,40),heading,encounter.Dead?Amber:Cyan,overlayTitle);
            Text(new Rect(r.x+20,r.y+72,r.width-40,26),UsingController?"DPAD SELECT / CROSS ACTIVATE / CIRCLE BACK":encounter.Dead?"Recovery simulation / restart to fly again":"Simulation, repair and recharge timers are stopped",Muted,center);
            if (!encounter.Dead&&MenuButton(new Rect(r.x+65,r.y+115,370,43),"RESUME FLIGHT",0)) encounter.TogglePause();
            float y = r.y+169;
            // Five rows of 34 px every 39 px end above the legend line at 366, as four rows of 40 every 48 did.
            if (MenuButton(new Rect(r.x+65,y,370,34),"SOUND: "+(encounter.SoundEnabled?"ON":"OFF — ENABLE"),1)) encounter.SetSoundEnabled(encounter.SoundEnabled?"false":"true");
            if (MenuButton(new Rect(r.x+65,y+39,370,34),"REDUCED MOTION: "+(encounter.ReducedMotion?"ON":"OFF"),2)) encounter.SetReducedMotion(encounter.ReducedMotion?"false":"true");
            if (MenuButton(new Rect(r.x+65,y+78,370,34),"REPAIR BONUS: "+encounter.RepairMode,3)) encounter.CycleRepairCodeMode();
            if (MenuButton(new Rect(r.x+65,y+117,370,34),"RESTART ENCOUNTER",4)) encounter.RestartEncounter();
            if (MenuButton(new Rect(r.x+65,y+156,370,34),"CONTROLLER RUMBLE: "+encounter.RumbleLabel,5)) encounter.CycleRumble();
            // Always keep the complete legend available, including on canvases
            // where the compact flight instruments cannot show every reminder.
            Fill(new Rect(r.x+25,r.y+366,r.width-50,1),new Color(.58f,.91f,.94f,.3f));
            if (encounter.CabinActive)
            {
                string[] tips = UsingController
                    ? new [] { "L3   RETURN TO FLIGHT", "L1 / R1   STATIONS", "DPAD   SELECT", "CROSS   USE   /   SQUARE   REVERSE", "CIRCLE   CABIN" }
                    : new [] { "G OR F4   RETURN TO FLIGHT", "0   WALK     1–6   CHOOSE A STATION", "WASD   MOVE     ARROWS   LOOK     E   USE", "CLICK   USE     RIGHT CLICK   REVERSE", "Evenfall keeps flying. Repairs resume when you return." };
                for (int i = 0; i < tips.Length; i++)
                    Text(new Rect(r.x+25,r.y+376+i*22,r.width-50,21),tips[i],Cyan,small);
            }
            else if (encounter.FollowingMember && !encounter.Dead && !encounter.Comeback.Active)
            {
                string[] controls = { "SUIT FLIGHT", UsingController ? "LEFT STICK TO STEER" : "WASD OR ARROWS TO STEER",
                    UsingController ? "DPAD RIGHT TO SPEED UP, LEFT TO BRAKE" : "R TO SPEED UP, F TO BRAKE",
                    "RELEASE TO TRACK THE SELECTED TARGET", UsingController ? "HOLD R2 TO WORK" : "HOLD SPACE TO WORK",
                    UsingController ? "DPAD DOWN TO RETURN" : "B TO RETURN" };
                for (int i = 0; i < controls.Length; i++)
                    Text(new Rect(r.x+25,r.y+376+i*22,r.width-50,21),controls[i],i==0?Cyan:Muted,small);
            }
            else if(UsingController)
            {
                string[] controls={"LS FLY / RS AIM / L3 CABIN / TAP R3 VIEW","R2 "+PrimaryLabel+" / L2 ZOOM",
                    "L1/R1 ROLL / CHASE   L2 + L1/R1 BANK","CROSS BOOST / CIRCLE SHARP TURN","SQUARE MISSILE / TRIANGLE FIRE BEAM",
                    "DPAD UP HELP / DPAD DOWN WINGMAN","DPAD LEFT / RIGHT THROTTLE","HOLD SHARE/CREATE + DPAD LEFT / UP / RIGHT",
                    "REPAIR: HULL / PROPULSION / WEAPONS",
                    "SEAT   L2 + L1/R1 PICK   /   L2 + TRIANGLE TAG"};
                for(int i=0;i<controls.Length;i++)Text(new Rect(r.x+25,r.y+376+i*22,r.width-50,21),controls[i],i==0?Cyan:Muted,small);
            }
            else
            {
                Text(new Rect(r.x+25,r.y+376,r.width-50,21),"ARROWS / MOUSE FLY  /  WADZ AIM",Cyan,small);
                Text(new Rect(r.x+25,r.y+398,r.width-50,21),"M SWITCH MOUSE MODE  /  LMB "+PrimaryLabel+"  /  RMB ZOOM",Muted,small);
                Text(new Rect(r.x+25,r.y+420,r.width-50,21),"SHIFT BOOST / Q/E ROLL / RMB+Q/E BANK / B TURN",Muted,small);
                Text(new Rect(r.x+25,r.y+442,r.width-50,21),"ENTER MISSILE  /  SPACE BEAM  /  HOLD TAB REPAIR",Muted,small);
                Text(new Rect(r.x+25,r.y+464,r.width-50,21),"T WINGMAN  /  F1 HELP  /  ESC PAUSE OR RESUME",Muted,small);
                Text(new Rect(r.x+25,r.y+486,r.width-50,21),"V COCKPIT   G / F4 CABIN   Y TAG   , / . SHIELD FOCUS",Cyan,small);
            }
            Text(new Rect(r.x+30,r.y+508+helpExtra,r.width-60,26),"Local lab. Campaign progress and family saves stay separate.",Muted,small);
            if (soundCredit > 0)
                Text(new Rect(r.x+25,r.y+526+helpExtra,r.width-50,22),"Flight sounds: Work With Sounds / T. Nilsson, Flixberry · CC BY 4.0 · edited",Muted,small);
            if (hasCredit)
            {
                float y0 = r.y+helpExtra+soundCredit;
                Text(new Rect(r.x+25,y0+539,r.width-50,22),"Free Dragon Character 3D by Oscar Creativo",Cyan,small);
                Text(new Rect(r.x+25,y0+562,r.width-50,22),"OSCAR CREATIVO · CC BY 4.0 · Modified for Space Dragon",Muted,small);
                if (GUI.Button(new Rect(r.x+25,y0+603,218,36),"ORIGINAL MODEL / CREDIT",button))
                    Application.OpenURL("https://sketchfab.com/3d-models/free-dragon-character-3d-by-oscar-creativo-443971c0f42a49e5bedc0bfe2b544407");
                if (GUI.Button(new Rect(r.x+257,y0+603,218,36),"CC BY 4.0 LICENSE",button))
                    Application.OpenURL("https://creativecommons.org/licenses/by/4.0/");
            }
        }
        bool MenuButton(Rect r,string text,int index)
        {
            bool selected=UsingController&&encounter.ControllerMenuIndex==index;
            if(selected)Brackets(new Rect(r.x-5,r.y-4,r.width+10,r.height+8),Amber);
            return GUI.Button(r,selected?"> "+text:text,button);
        }
        static void Fill(Rect r,Color c) { Color old=GUI.color; GUI.color=c; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=old; }
        void Text(Rect r,string value,Color c,GUIStyle style) { Color old=GUI.color; GUI.color=c; GUI.Label(r,value,style); GUI.color=old; }
        static void Bar(Rect r,float value,Color c) { Fill(r,new Color(.2f,.35f,.38f,.55f)); Fill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value),r.height),c); }
        static void Panel(Rect r,Color c,float opacity)
        {
            Color bg=Ink; bg.a*=opacity; Fill(r,bg);
            Color edge=c; edge.a*=.45f; Fill(new Rect(r.x,r.y,r.width,1),edge); Fill(new Rect(r.x,r.yMax-1,r.width,1),edge);
            Fill(new Rect(r.x,r.y+1,2,22),c); Fill(new Rect(r.xMax-2,r.yMax-23,2,22),edge);
        }
        static void Brackets(Rect r,Color c)
        {
            const float s=10;
            Line(new Vector2(r.x,r.y+s),new Vector2(r.x,r.y),c,1.5f); Line(new Vector2(r.x,r.y),new Vector2(r.x+s,r.y),c,1.5f);
            Line(new Vector2(r.xMax-s,r.y),new Vector2(r.xMax,r.y),c,1.5f); Line(new Vector2(r.xMax,r.y),new Vector2(r.xMax,r.y+s),c,1.5f);
            Line(new Vector2(r.x,r.yMax-s),new Vector2(r.x,r.yMax),c,1.5f); Line(new Vector2(r.x,r.yMax),new Vector2(r.x+s,r.yMax),c,1.5f);
            Line(new Vector2(r.xMax-s,r.yMax),new Vector2(r.xMax,r.yMax),c,1.5f); Line(new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMax-s),c,1.5f);
        }
        static void Diamond(Vector2 p,float size,Color c,float thickness)
        { Line(p+Vector2.up*size,p+Vector2.right*size,c,thickness); Line(p+Vector2.right*size,p+Vector2.down*size,c,thickness); Line(p+Vector2.down*size,p+Vector2.left*size,c,thickness); Line(p+Vector2.left*size,p+Vector2.up*size,c,thickness); }
        static void Arc(Vector2 center,float radius,float start,float sweep,Color c,float thickness,int segments)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Vector2 last=center+new Vector2(Mathf.Cos(start*Mathf.Deg2Rad),Mathf.Sin(start*Mathf.Deg2Rad))*radius;
            for(int i=1;i<=segments;i++) { float a=(start+sweep*i/segments)*Mathf.Deg2Rad; Vector2 next=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius; Line(last,next,c,thickness); last=next; }
        }
        static void Line(Vector2 a,Vector2 b,Color c,float thickness)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Matrix4x4 old=GUI.matrix; Color oldColor=GUI.color; Vector2 d=b-a;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(a.x,a.y,0),Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
            GUI.color=c; GUI.DrawTexture(new Rect(0,-thickness*.5f,d.magnitude,thickness),Texture2D.whiteTexture); GUI.matrix=old; GUI.color=oldColor;
        }
    }
}
