using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>What a part of a large craft does. The weak spot is armoured: the dragon's weapons glance off it
    /// until a family member sabotages it from outside.</summary>
    public enum SubsystemKind { Shield, Turret, Engine, WeakSpot }

    /// <summary>What one shot did to a large craft.</summary>
    public enum CraftShotResult { Miss, Hull, Deflected, Shielded, Damaged, Destroyed }

    /// <summary>Large craft numbers. PROPOSED (SD-182); the Lenovo tunes them in play.</summary>
    [Serializable]
    public sealed class LargeCraftTuning
    {
        /// <summary>Cruising speed (m/s) and how quickly it changes when the engine is lost (1/s).</summary>
        public float Speed = 40f, SpeedResponse = .8f;
        /// <summary>With the engine destroyed the craft slows to this share of its speed, which makes it easier to board.</summary>
        public float EngineLostSpeed = .45f;
        /// <summary>Yaw rate in degrees a second; the lab craft flies a wide circle.</summary>
        public float TurnDegrees = 4f;
        /// <summary>While any shield emitter works, the turrets and engine take this share of each hit.</summary>
        public float ShieldShare = .25f;
        /// <summary>How long a sabotaged weak spot stays open (s). Damage done while it is open is kept when it closes.</summary>
        public float ExposedSeconds = 12f;
        /// <summary>After this many open windows have closed, the weak spot takes more from each hit. Recorded as help.</summary>
        public int HelpAfterWindows = 2;
        public float HelpDamageMultiplier = 2f;
        /// <summary>Lyla's scan (s), and the dragon's own slower sensor sweep when she isn't aboard (recorded as help).</summary>
        public float LylaScanSeconds = .6f, SensorScanSeconds = 6f;
        /// <summary>Selection: the reticle picks the part nearest the aim inside this cone, and only moves to another
        /// part that is nearer by the margin, so it never flickers between two.</summary>
        public float SelectConeDegrees = 12f, SelectMarginDegrees = 1.5f;
        /// <summary>After a manual cycle, the aim leaves the pick alone this long.</summary>
        public float ManualHoldSeconds = 2.5f;
        /// <summary>Holding the aim within this cone of the picked part for LockSeconds locks it; the dragon's shots then go to it.</summary>
        public float LockConeDegrees = 4f, LockSeconds = .35f;
        /// <summary>The reticle slides between parts on two critically damped springs (1/s each), in the craft's own frame.</summary>
        public float ReticleResponse = 14f;
        /// <summary>How far outside a part's surface the family member clings (m).</summary>
        public float LatchClearance = .5f;
        /// <summary>The hull, as a capsule along the craft's length, for shots that miss every part.</summary>
        public float HullRadius = 6.5f, HullHalfLength = 26f;
        /// <summary>Seconds between a turret's shots at the dragon. Turrets hold fire while a member is outside.</summary>
        public float TurretInterval = 2.2f, TurretRange = 420f;

        internal void Validate()
        {
            float[] positive = { Speed, SpeedResponse, EngineLostSpeed, ShieldShare, ExposedSeconds, HelpDamageMultiplier, LylaScanSeconds,
                SensorScanSeconds, SelectConeDegrees, ManualHoldSeconds, LockConeDegrees, LockSeconds, ReticleResponse, LatchClearance,
                HullRadius, HullHalfLength, TurretInterval, TurretRange };
            foreach (float value in positive)
                if (!FlightState.Finite(value) || value <= 0) throw new ArgumentException("Large craft tuning needs finite, positive values.");
            if (!FlightState.Finite(TurnDegrees) || !FlightState.Finite(SelectMarginDegrees) || SelectMarginDegrees < 0 || HelpAfterWindows < 1 ||
                EngineLostSpeed > 1 || ShieldShare > 1 || LockConeDegrees > SelectConeDegrees)
                throw new ArgumentException("Large craft tuning is out of range.");
        }
    }

    /// <summary>One named part of a large craft, placed in the craft's own frame.</summary>
    public sealed class CraftSubsystem
    {
        public readonly string Id;
        public readonly SubsystemKind Kind;
        /// <summary>Centre and outward surface direction, in the craft's frame.</summary>
        public readonly Vector3 Local, Normal;
        public readonly float Radius, MaxHealth;
        /// <summary>Armoured parts shrug off the dragon's weapons until a member sabotages them.</summary>
        public readonly bool Armored;
        /// <summary>Bow to stern, then port to starboard: the order a manual cycle walks.</summary>
        internal int Order;
        public float Health { get; internal set; }
        /// <summary>Marked by a scan. An armoured part can't be picked until it is marked.</summary>
        public bool Marked { get; internal set; }
        public bool Exposed { get; internal set; }
        public float ExposedLeft { get; internal set; }
        public bool Destroyed => Health <= 0;
        public bool NeedsSabotage => Armored && !Exposed && !Destroyed;
        public bool Targetable => !Destroyed && (!Armored || Marked);
        public float HealthFraction => Mathf.Clamp01(Health / MaxHealth);

        public CraftSubsystem(string id, SubsystemKind kind, Vector3 local, Vector3 normal, float radius, float health, bool armored = false)
        {
            if (string.IsNullOrWhiteSpace(id) || !FlightState.Finite(radius) || radius <= 0 || !FlightState.Finite(health) || health <= 0 || normal.sqrMagnitude < 1e-6f)
                throw new ArgumentException("A subsystem needs an id, a positive size and health, and a surface direction.");
            Id = id; Kind = kind; Local = local; Normal = normal.normalized; Radius = radius; MaxHealth = Health = health; Armored = armored;
        }
    }

    /// <summary>One shot against a large craft: what it did, where, and how far along the shot's segment (0 to 1).</summary>
    public readonly struct CraftShot
    {
        public readonly CraftShotResult Result;
        public readonly string SubsystemId;
        public readonly Vector3 Point;
        public readonly float Fraction;
        public CraftShot(CraftShotResult result, string subsystemId, Vector3 point, float fraction)
        { Result = result; SubsystemId = subsystemId; Point = point; Fraction = fraction; }
        public bool Hit => Result != CraftShotResult.Miss;
    }

    /// <summary>
    /// SD-182, Paul on December 28: "certain boss fights in the air require a weak spot sabotage that the dragon's
    /// artillery can't handle. You sabotage it and then target it." Subsystem targeting on a large craft, in the
    /// spirit of picking off a ship's parts one by one, with our own loop:
    /// Lyla's scan marks every part, including the armoured weak spot; the reticle picks the part nearest the aim
    /// (or a manual cycle does) and locks it; the dragon's weapons wear down shields, turrets and engine but glance
    /// off the weak spot; a family member boards (BoardingState) and sabotages it; it stays open for a window and the
    /// locked dragon finishes it. Rules only; the encounter adapter draws it and routes shots and boarding here.
    /// Nobody can lose: damage done in a window is kept when it closes, a long fight makes each hit count more, and
    /// the dragon's own sensors finish a scan Lyla isn't there to make.
    /// </summary>
    public sealed class LargeCraftState
    {
        /// <summary>Boarding target ids for this craft's parts start with this, so the encounter can tell them from fighters.</summary>
        public const string BoardingPrefix = "craft:";

        public readonly LargeCraftTuning Tuning;
        readonly List<CraftSubsystem> parts;
        readonly List<float> turretClocks = new List<float>();
        readonly List<TurretShot> turretShots = new List<TurretShot>();
        float speed, scanLeft = -1, holdLeft, lockProgress, selectedAngle = 180;
        Vector3 reticleLocal, reticleVelocity, reticleLead, reticleLeadVelocity;
        bool reticlePlaced, scanByLyla;

        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public Vector3 Velocity => Rotation * Vector3.forward * speed;
        /// <summary>Turning rate, radians a second about the craft's up.</summary>
        public float YawRate => Tuning.TurnDegrees * Mathf.Deg2Rad;
        public float Speed => speed;
        public IReadOnlyList<CraftSubsystem> Parts => parts;
        public CraftSubsystem Selected { get; private set; }
        public string SelectedId => Selected?.Id ?? "";
        public float LockProgress => lockProgress;
        public bool Locked => Selected != null && Selected.Targetable && lockProgress >= 1;
        public bool Scanning => scanLeft >= 0;
        public bool Scanned { get; private set; }
        public bool ScannedByLyla { get; private set; }
        /// <summary>True once the sensors stood in for Lyla, or a long fight made the weak spot easier. Help is not mastery.</summary>
        public bool Helped { get; private set; }
        public bool Defeated { get; private set; }
        public int Sabotages { get; private set; }
        /// <summary>Open windows that closed before the weak spot fell.</summary>
        public int ClosedWindows { get; private set; }
        public int Selections { get; private set; }
        public bool ShieldUp { get { foreach (var p in parts) if (p.Kind == SubsystemKind.Shield && !p.Destroyed) return true; return false; } }
        /// <summary>The reticle's place, in the craft's frame and in the world. It slides; it never jumps.</summary>
        public Vector3 ReticleLocal => reticleLocal;
        public Vector3 Reticle => Position + Rotation * reticleLocal;

        public readonly struct TurretShot
        {
            public readonly string TurretId;
            public readonly Vector3 Origin, Direction;
            public TurretShot(string id, Vector3 origin, Vector3 direction) { TurretId = id; Origin = origin; Direction = direction; }
        }

        public LargeCraftState(IEnumerable<CraftSubsystem> subsystems, Vector3 position, Quaternion rotation, LargeCraftTuning tuning = null)
        {
            Tuning = tuning ?? new LargeCraftTuning(); Tuning.Validate();
            parts = new List<CraftSubsystem>(subsystems ?? throw new ArgumentNullException(nameof(subsystems)));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool weak = false;
            foreach (var p in parts) { if (p == null || !ids.Add(p.Id)) throw new ArgumentException("Subsystem ids must be unique."); weak |= p.Kind == SubsystemKind.WeakSpot; }
            if (!weak) throw new ArgumentException("A large craft needs a weak spot.");
            var order = new List<CraftSubsystem>(parts);
            order.Sort((a, b) => a.Local.z != b.Local.z ? b.Local.z.CompareTo(a.Local.z) : a.Local.x.CompareTo(b.Local.x));
            for (int i = 0; i < order.Count; i++) order[i].Order = i;
            // Turrets start staggered by a quarter interval each, so they never fire in one burst.
            for (int i = 0; i < parts.Count; i++) turretClocks.Add(Tuning.TurretInterval * (.5f + .25f * i));
            Position = position; Rotation = rotation; speed = Tuning.Speed;
        }

        /// <summary>The lab's stand-in craft, 64 m long: two shield emitters on its back, a turret either side, an engine at the
        /// stern and the armoured weak spot under its belly, where the dragon can't see it until Lyla scans.</summary>
        public static LargeCraftState Lab(Vector3 position, Quaternion rotation, LargeCraftTuning tuning = null) => new LargeCraftState(new[]
        {
            new CraftSubsystem("shield-port", SubsystemKind.Shield, new Vector3(-5, 6.5f, 12), new Vector3(-.4f, 1, 0), 2.2f, 24),
            new CraftSubsystem("shield-starboard", SubsystemKind.Shield, new Vector3(5, 6.5f, 12), new Vector3(.4f, 1, 0), 2.2f, 24),
            new CraftSubsystem("turret-port", SubsystemKind.Turret, new Vector3(-7.5f, 2, -2), Vector3.left, 2.4f, 20),
            new CraftSubsystem("turret-starboard", SubsystemKind.Turret, new Vector3(7.5f, 2, -2), Vector3.right, 2.4f, 20),
            new CraftSubsystem("engine", SubsystemKind.Engine, new Vector3(0, 0, -30), Vector3.back, 4f, 30),
            new CraftSubsystem("heart", SubsystemKind.WeakSpot, new Vector3(0, -6.8f, 3), Vector3.down, 2.8f, 60, armored: true),
        }, position, rotation, tuning);

        public CraftSubsystem Part(string id) { foreach (var p in parts) if (p.Id == id) return p; return null; }
        public CraftSubsystem WeakSpot { get { foreach (var p in parts) if (p.Kind == SubsystemKind.WeakSpot) return p; return null; } }
        public Vector3 World(CraftSubsystem part) => Position + Rotation * part.Local;
        /// <summary>A point on the craft moves with it and with its turn.</summary>
        public Vector3 VelocityAt(Vector3 world) => Velocity + Vector3.Cross(Rotation * Vector3.up * YawRate, world - Position);

        /// <summary>Start a scan. Lyla's is quick; without her the dragon's own sensors take longer, and that is recorded as help.</summary>
        public bool Scan(bool byLyla)
        {
            if (Scanned || Defeated) return false;
            float seconds = byLyla ? Tuning.LylaScanSeconds : Tuning.SensorScanSeconds;
            if (Scanning && (!byLyla || scanByLyla)) return false;
            scanLeft = Scanning ? Mathf.Min(scanLeft, seconds) : seconds; scanByLyla |= byLyla;
            return true;
        }

        /// <summary>Where the dragon is aiming this frame. Picks the part nearest the aim, unless a manual cycle is holding.</summary>
        public void Aim(Vector3 from, Vector3 direction)
        {
            if (Defeated || !Finite(from) || !Finite(direction) || direction.sqrMagnitude < 1e-6f) { selectedAngle = 180; return; }
            CraftSubsystem best = null; float bestAngle = Tuning.SelectConeDegrees;
            selectedAngle = 180;
            foreach (var p in parts)
            {
                if (!p.Targetable || !Visible(from, p)) continue;
                float angle = Vector3.Angle(direction, World(p) - from);
                if (p == Selected) selectedAngle = angle;
                if (angle <= bestAngle) { bestAngle = angle; best = p; }
            }
            if (Selected != null && !Selected.Targetable) Select(null);
            if (holdLeft > 0 && Selected != null) return;
            if (best != null && (Selected == null || selectedAngle > Tuning.SelectConeDegrees || bestAngle < selectedAngle - Tuning.SelectMarginDegrees))
            { if (best != Selected) { Select(best); selectedAngle = bestAngle; } }
        }

        /// <summary>A part the hull hides from where the dragon is can't be picked by aim (a manual cycle still reaches it).</summary>
        public bool Visible(Vector3 from, CraftSubsystem part)
        {
            Vector3 world = World(part);
            if (!CombatGeometry.SegmentSphere(from, world, world, part.Radius, out float enter)) enter = 0;
            return HullFraction(from, world) >= enter - 1e-3f;
        }

        /// <summary>Step the pick to the next (or previous) targetable part, bow to stern. Holds against the aim for a moment.</summary>
        public bool Cycle(int step)
        {
            if (Defeated || step == 0) return false;
            var order = new List<CraftSubsystem>();
            foreach (var p in parts) if (p.Targetable) order.Add(p);
            if (order.Count == 0) return false;
            order.Sort((a, b) => a.Order.CompareTo(b.Order));
            int at = Selected == null ? (step > 0 ? -1 : 0) : order.IndexOf(Selected);
            int next = ((at + Math.Sign(step)) % order.Count + order.Count) % order.Count;
            Select(order[next]); holdLeft = Tuning.ManualHoldSeconds;
            return true;
        }

        void Select(CraftSubsystem part)
        {
            if (part == Selected) return;
            Selected = part; lockProgress = 0;
            if (part != null) Selections++;
            if (part != null && !reticlePlaced) { reticleLocal = reticleLead = part.Local; reticleVelocity = reticleLeadVelocity = Vector3.zero; reticlePlaced = true; }
        }

        public void Tick(float dt)
        {
            if (!FlightState.Finite(dt) || dt <= 0) return;
            // Move: a smooth speed change when the engine goes, and a steady turn.
            var engine = PartOf(SubsystemKind.Engine);
            float cruise = Tuning.Speed * (engine != null && engine.Destroyed ? Tuning.EngineLostSpeed : 1);
            speed = cruise + (speed - cruise) * Mathf.Exp(-Tuning.SpeedResponse * dt);
            // Midpoint heading, so the path doesn't depend on the frame rate.
            Quaternion half = Rotation * Quaternion.AngleAxis(Tuning.TurnDegrees * dt * .5f, Vector3.up);
            Position += half * Vector3.forward * speed * dt;
            Rotation = (Rotation * Quaternion.AngleAxis(Tuning.TurnDegrees * dt, Vector3.up)).normalized;

            if (Scanning && (scanLeft -= dt) <= 0)
            {
                scanLeft = -1; Scanned = true; ScannedByLyla = scanByLyla;
                if (!scanByLyla) Helped = true;
                foreach (var p in parts) p.Marked = true;
            }
            holdLeft = Mathf.Max(0, holdLeft - dt);
            foreach (var p in parts)
            {
                if (!p.Exposed || p.Destroyed) continue;
                p.ExposedLeft -= dt;
                if (p.ExposedLeft > 0) continue;
                p.Exposed = false; p.ExposedLeft = 0; ClosedWindows++;
                if (ClosedWindows >= Tuning.HelpAfterWindows) Helped = true;
            }
            if (Selected != null && Selected.Targetable && selectedAngle <= Tuning.LockConeDegrees) lockProgress = Mathf.Min(1, lockProgress + dt / Tuning.LockSeconds);
            else lockProgress = Mathf.Max(0, lockProgress - 2 * dt / Tuning.LockSeconds);
            TickReticle(dt);
        }

        /// <summary>Two critically damped springs in a row, in steps of at most 1/240 s: the reticle starts and stops without
        /// a jolt, and slides the same way at any frame rate.</summary>
        void TickReticle(float dt)
        {
            if (!reticlePlaced || Selected == null) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 240 - 1e-4f));
            float h = dt / steps, w = Tuning.ReticleResponse;
            for (int i = 0; i < steps; i++)
            {
                Damp(ref reticleLead, ref reticleLeadVelocity, Selected.Local, w, h);
                Damp(ref reticleLocal, ref reticleVelocity, reticleLead, w, h);
            }
        }

        /// <summary>One critically damped spring step, exact for a target held through the step.</summary>
        internal static void Damp(ref Vector3 value, ref Vector3 rate, Vector3 target, float w, float dt)
        {
            float decay = Mathf.Exp(-w * dt);
            Vector3 offset = value - target, carry = rate + w * offset;
            value = target + (offset + carry * dt) * decay;
            rate = (rate - w * carry * dt) * decay;
        }

        /// <summary>One of the dragon's shots, as a segment this frame. Hits the nearest part or the hull along it.</summary>
        public CraftShot Shoot(Vector3 from, Vector3 to, float damage) => Resolve(from, to, damage, true);

        /// <summary>What a shot along this segment would strike, without doing anything to the craft: the encounter compares it
        /// with fighters and rocks on the same line before it lets the nearest take the hit.</summary>
        public CraftShot Probe(Vector3 from, Vector3 to) => Resolve(from, to, 0, false);

        CraftShot Resolve(Vector3 from, Vector3 to, float damage, bool apply)
        {
            if (Defeated || !Finite(from) || !Finite(to) || !FlightState.Finite(damage) || damage < 0) return default;
            CraftSubsystem hit = null; float nearest = 2;
            foreach (var p in parts)
                if (!p.Destroyed && CombatGeometry.SegmentSphere(from, to, World(p), p.Radius, out float t) && t < nearest) { nearest = t; hit = p; }
            float hull = HullFraction(from, to);
            if (hit == null || hull < nearest - 1e-4f)
            {
                if (hull > 1) return default;
                return new CraftShot(CraftShotResult.Hull, "", Vector3.Lerp(from, to, hull), hull);
            }
            Vector3 point = Vector3.Lerp(from, to, nearest);
            if (hit.Armored && !hit.Exposed) return new CraftShot(CraftShotResult.Deflected, hit.Id, point, nearest);
            bool shielded = ShieldUp && (hit.Kind == SubsystemKind.Turret || hit.Kind == SubsystemKind.Engine);
            if (!apply) return new CraftShot(shielded ? CraftShotResult.Shielded : CraftShotResult.Damaged, hit.Id, point, nearest);
            float amount = damage * (shielded ? Tuning.ShieldShare : 1) * (hit.Kind == SubsystemKind.WeakSpot && Helped ? Tuning.HelpDamageMultiplier : 1);
            hit.Health = Mathf.Max(0, hit.Health - amount);
            if (!hit.Destroyed) return new CraftShot(shielded ? CraftShotResult.Shielded : CraftShotResult.Damaged, hit.Id, point, nearest);
            hit.Exposed = false; hit.ExposedLeft = 0;
            if (hit.Kind == SubsystemKind.WeakSpot) { Defeated = true; Select(null); }
            return new CraftShot(CraftShotResult.Destroyed, hit.Id, point, nearest);
        }

        /// <summary>The fraction along the segment where it enters the hull capsule, or more than 1 if it misses.</summary>
        float HullFraction(Vector3 from, Vector3 to)
        {
            Quaternion inverse = Quaternion.Inverse(Rotation);
            Vector3 a = inverse * (from - Position), b = inverse * (to - Position);
            const int steps = 48;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps; Vector3 p = Vector3.Lerp(a, b, t);
                float z = Mathf.Clamp(p.z, -Tuning.HullHalfLength, Tuning.HullHalfLength);
                if ((p - new Vector3(0, 0, z)).sqrMagnitude <= Tuning.HullRadius * Tuning.HullRadius) return t;
            }
            return 2;
        }

        /// <summary>The boarding id for a part, and the part back from one.</summary>
        public static string BoardingId(string partId) => BoardingPrefix + partId;
        public static bool IsBoardingId(string id) => id != null && id.StartsWith(BoardingPrefix, StringComparison.Ordinal);
        public CraftSubsystem FromBoardingId(string id) => IsBoardingId(id) ? Part(id.Substring(BoardingPrefix.Length)) : null;

        /// <summary>A member may leave the dragon for a part only while it is marked, armoured and still closed.</summary>
        public bool CanSabotage(string partId)
        {
            var p = Part(partId);
            return !Defeated && p != null && p.Marked && p.NeedsSabotage;
        }

        /// <summary>The part as BoardingState sees it: it moves with the craft, and the member clings just outside its surface.
        /// It reads as lost once it no longer needs a member, so the member comes home.</summary>
        public BoardingTarget BoardingTarget(string boardingId)
        {
            var p = FromBoardingId(boardingId);
            if (p == null) return new BoardingTarget(boardingId ?? "", Position, Velocity, Rotation, false);
            Vector3 world = World(p);
            return new BoardingTarget(boardingId, world, VelocityAt(world), Rotation, CanSabotage(p.Id), p.Normal * (p.Radius + Tuning.LatchClearance));
        }

        /// <summary>A member finished their work on a part: it opens for the dragon's weapons for a window.</summary>
        public bool Sabotage(string partId)
        {
            if (!CanSabotage(partId)) return false;
            var p = Part(partId);
            p.Exposed = true; p.ExposedLeft = Tuning.ExposedSeconds; Sabotages++;
            return true;
        }

        /// <summary>Where the dragon's shots go once a part is locked: its centre, led by how far it moves while the shot flies.</summary>
        public bool TryAimPoint(Vector3 muzzle, float shotSpeed, out Vector3 point)
        {
            point = default;
            if (!Locked || !FlightState.Finite(shotSpeed) || shotSpeed <= 0) return false;
            Vector3 world = World(Selected);
            point = world + VelocityAt(world) * (Vector3.Distance(muzzle, world) / shotSpeed);
            return true;
        }

        /// <summary>Working turrets that are due, aimed at the dragon. Hold fire while a family member is outside: nobody is hurt.</summary>
        public IReadOnlyList<TurretShot> Turrets(float dt, Vector3 dragon, bool holdFire)
        {
            turretShots.Clear();
            if (Defeated || !FlightState.Finite(dt) || dt <= 0 || !Finite(dragon)) return turretShots;
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (p.Kind != SubsystemKind.Turret || p.Destroyed) continue;
                turretClocks[i] -= dt;
                if (turretClocks[i] > 0) continue;
                turretClocks[i] += Tuning.TurretInterval;
                Vector3 origin = World(p) + Rotation * p.Normal * p.Radius, toward = dragon - origin;
                if (holdFire || toward.magnitude > Tuning.TurretRange) continue;
                turretShots.Add(new TurretShot(p.Id, origin, toward.normalized));
            }
            return turretShots;
        }

        CraftSubsystem PartOf(SubsystemKind kind) { foreach (var p in parts) if (p.Kind == kind) return p; return null; }
        static bool Finite(Vector3 v) => FlightState.Finite(v.x) && FlightState.Finite(v.y) && FlightState.Finite(v.z);
    }
}
