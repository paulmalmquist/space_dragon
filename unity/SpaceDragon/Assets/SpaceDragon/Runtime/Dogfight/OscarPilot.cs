using UnityEngine;
using A = SpaceDragon.Dogfight.OscarAction;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter : IOscarPilot
    {
        OscarDirector helm;
        bool trial, moored, holding, orbital, circling, alignComplete;
        Vector3 oscarPad, oscarPlanet, helmTarget, maneuverStart;
        Quaternion helmStart, helmEnd;
        EnemyView tracked;
        float duration, startSpeed, helmTime;
        int before;
        bool Threatened => !trial && (AliveEnemies > 0 || !Won);
        bool PortAvailable => trial || orbital;
        string SavedLog;
        string Place => helm.Memory.Current;
        string PlanetName => OscarWorlds.Find(Place).Name;

        void KeepOrbitalClearance()
        {
            // These are orbital destinations. Skim the limb rather than falling
            // through the shell while a surface level is unavailable.
            Vector3 offset = Flight.Position - oscarPlanet;
            if (offset.sqrMagnitude >= 700*700) return;
            Vector3 outward = offset.normalized;
            // Reject only inward motion. Preserve attitude through roll, leveling,
            // loops and charging. Steering away must give control back immediately.
            Vector3 tangent = Vector3.ProjectOnPlane(Flight.Velocity, outward);
            Flight.SetHelmPose(oscarPlanet + outward*700.01f,Flight.Rotation,tangent.magnitude);
        }

        void SetPort()
        {
            oscarPlanet = Flight.Position + Flight.Rotation * new Vector3(360,-190,1970);
            oscarPad = Flight.Position + Flight.Rotation * new Vector3(-65,-26,170);
        }

        string IOscarPilot.Snapshot()
        {
            var e = Flight.Rotation.eulerAngles;
            return $"scene=Dogfight velocity={Flight.Speed:F0} yaw={e.y:F0} pitch={e.x:F0} bank={e.z:F0} " +
                $"contacts={AliveEnemies} hull={Tactics.Hull:F0} engines={Tactics.Propulsion:F0} weapons={Tactics.Weapons:F0} " +
                $"salvage={Tactics.Salvage} charges={Tactics.RepairsRemaining} crew=family mission={(Threatened ? "defend" : "explore")} " +
                $"completed={(Won ? "defense" : "unknown")} mode={(moored ? "docked" : circling ? "orbit" : "free")} " +
                $"abilities=scan,roll,boost jumps={(Threatened ? "blocked" : "available")}";
        }

        string IOscarPilot.Begin(OscarIntent cmd, out string line, out bool finished)
        {
            var a = cmd.Action;
            finished = true;
            line = null;
            var pick = CockpitPick ?? enemies.Find(x=>!x.Dead && x.Id == Tactics.LockedTargetId);
            switch (a)
            {
                case A.Damage:
                    line = $"Hull {Tactics.Hull:F0}. Engines {Tactics.Propulsion:F0}. Weapons {Tactics.Weapons:F0}."; return null;
                case A.Repairs:
                    line = $"{Tactics.RepairsRemaining} field repairs left. {Tactics.Salvage} salvage aboard."; return null;
                case A.Threats:
                    line = AliveEnemies == 0 ? "Nothing moving against us." : $"{AliveEnemies} hostile contacts. Keep moving."; return null;
                case A.Scan:
                case A.Identify:
                    if (pick != null) line = $"{pick.Id}. Range {(Flight.Position-pick.Position).magnitude:F0} metres. Hull {pick.Health:F0}.";
                    else if (a == A.Scan && PortAvailable)
                        line = $"{PlanetName}. Dock beacon at {(Flight.Position-oscarPad).magnitude:F0} metres. No surface clearance.";
                    else return "Select a contact on the scope first.";
                    return null;
                case A.Mission:
                    line = Threatened ? $"Keep the family clear. {AliveEnemies} contacts left in this wave." :
                        trial ? "Test flight. The navigation chart is open. Our story stays where we left it." :
                        "The sky's clear. We can scout the first signal."; return null;
                case A.Abilities:
                    line = "I can roll, turn, scan, track a contact or plot a course. Take the stick whenever you like."; return null;
                case A.Distance:
                    if ((cmd.Destination ?? helm.Course) is string id && id != Place)
                        line = "One fold. About nine seconds once we're lined up.";
                    else if (PortAvailable) line = $"{(oscarPlanet-Flight.Position).magnitude:F0} metres to the orbital marker.";
                    else return "I need a course for that.";
                    return null;
            }
            if (Flight.RollActive || Flight.BreakActive || CabinActive || FollowingMember || Dead || !CockpitActive)
                return "I need the helm clear first.";
            if (moored && a != A.TakeOff && a != A.Repair) return "We're still moored. Ask me to lift off.";
            if (a == A.Repair)
            {
                if (cmd.Amount == 4) return "The shield regenerates on its own.";
                if (cmd.Amount < 0 || cmd.Amount > 3 || Tactics.IsRepairing) return "Check the repair panel first.";
                int index = cmd.Amount == 0 ? Tactics.Hull <= Mathf.Min(Tactics.Weapons,Tactics.Propulsion) ? 0 :
                    Tactics.Propulsion <= Tactics.Weapons ? 1 : 2 : (int)cmd.Amount-1;
                before = Tactics.RepairsCompleted;
                ChooseRepair(index);
                if (!Tactics.IsRepairing) return Tactics.LastNotice ?? "I can't start that patch.";
                line = "Maintenance drones away."; finished = false; return null;
            }
            helmStart = helmEnd = Flight.Rotation;
            maneuverStart = Flight.Position;
            helmTime = 0; alignComplete = false;
            startSpeed = Flight.Speed; duration = 1.5f;
            if (OscarDirector.IsTravel(a))
            {
                var world = OscarWorlds.Find(cmd.Destination);
                // Fixed inertial departure bearings make the same route repeatable.
                helmEnd = Quaternion.Euler(-5, 26 + 43 * world.Index,0);
                line = world.Name + ". I'll bring us around.";
            }
            else switch (a)
            {
                case A.BarrelRoll:
                    before = Flight.RollsCompleted;
                    if (!Flight.RequestRoll(cmd.Amount < 0 ? -1 : 1)) return "Give my wings a moment to recover.";
                    line = "Hold on."; break;
                case A.Evade:
                    before = Flight.BreaksCompleted;
                    if (!Flight.RequestBreak(pick != null && Vector3.Dot(pick.Position-Flight.Position,helmStart*Vector3.right)>0 ? -1:1))
                        return "I need a moment to recover.";
                    line = "Breaking away."; break;
                case A.Boost:
                    if (!Tactics.CanBoost || HasGrappler || Flight.BoostLocked || Flight.BoostEnergy < .2f) return "I can't get a clean burn.";
                    line = "A little fire, then."; break;
                case A.Accelerate:
                case A.SlowDown:
                    if (a == A.Accelerate ? Flight.CruiseSpeed >= Flight.Tuning.MaxSpeed : Flight.CruiseSpeed <= Flight.Tuning.MinSpeed)
                        return "We're at the limit.";
                    line = a == A.Accelerate ? "Opening up." : "Easing back."; break;
                case A.Stop: case A.Hover:
                    line = "Braking."; break;
                case A.Land: case A.Landmark: case A.Objective:
                    if (!PortAvailable || Threatened) return "No safe orbital berth within reach.";
                    if (a == A.Land && Vector3.Distance(oscarPad,Flight.Position)>600) return "Too far out. Fly to the beacon first.";
                    helmTarget = oscarPad + (a == A.Land ? Vector3.up*4 : new Vector3(0,20,-48));
                    duration = Mathf.Max(2,Vector3.Distance(helmTarget,Flight.Position)/54);
                    helmEnd = Quaternion.Euler(0,helmStart.eulerAngles.y,0);
                    line = a == A.Land ? "Settling onto the orbital dock." : "Taking us to the beacon."; break;
                case A.TakeOff:
                    if (!moored) return "We're already clear of the dock.";
                    moored = false; helmTarget = Flight.Position + Vector3.up*36; duration=2;
                    line = "Releasing the clamps."; break;
                case A.Follow:
                    if (pick == null) return "Select a contact first.";
                    tracked = pick; line = "I'll stay on its tail."; break;
                case A.Autopilot:
                    line = "I'll hold this heading."; break;
                case A.EnterOrbit:
                    if (!PortAvailable || Threatened || cmd.Destination != null && cmd.Destination != Place)
                        return "Fly to a clear orbital approach first.";
                    line = "Bringing us into orbit."; break;
                case A.ExitOrbit:
                    if (!circling) return "We're already free of orbit.";
                    helmEnd = Quaternion.LookRotation((Flight.Position-oscarPlanet).normalized);
                    duration = 3; line = "Leaving orbit."; break;
                case A.TurnLeft: case A.TurnRight:
                    float degrees = cmd.Amount == 0 ? 45 : cmd.Amount;
                    duration = Mathf.Max(1,degrees/52);
                    line = a == A.TurnLeft ? "Coming left." : "Coming right."; break;
                case A.Climb: case A.Dive:
                    helmEnd *= Quaternion.Euler(a == A.Climb ? -30 : 30,0,0);
                    line = a == A.Climb ? "Climbing." : "Nose down."; break;
                case A.Bank: case A.Invert:
                    helmEnd *= Quaternion.Euler(0,0,a == A.Invert ? 180 : -(cmd.Amount == 0 ? 30 : cmd.Amount));
                    line = a == A.Invert ? "Mind the loose change." : "Banking."; break;
                case A.Loop:
                    duration = 6; line = "Over the top we go."; break;
                case A.Level:
                    helmEnd = Quaternion.Euler(0,helmStart.eulerAngles.y,0);
                    line = "Leveling out."; break;
                default: return "I don't have a safe way to do that.";
            }
            circling = holding = false;
            pointerActive = false;
            finished = false; return null;
        }

        void IOscarPilot.Abort()
        {
            if (helm.Active.Action == A.Repair) { Tactics.CancelRepair(); repairCode.Cancel(); }
            else Flight.ReleaseHelm();
            tracked = null; circling = holding = false;
        }
        void IOscarPilot.Emerge(string id)
        {
            ruins?.Reset();
            if (earth) earth.gameObject.SetActive(true);
            Flight.FoldForward(); orbital = true; SetPort();
            foreach (var rock in rocks) rock.SetActive(false);
            if (!trial && SavedLog != null) { PlayerPrefs.SetString(SavedLog,helm.Memory.Encode()); PlayerPrefs.Save(); }
        }

        void PilotInput(ref FlightInput input)
        {
            if (helm == null) return;
            if (CabinActive || FollowingMember || !CockpitActive || Dead || comeback.Active)
            {
                Relinquish(); return;
            }
            if (!helm.Busy && !holding && !circling && !moored) return;
            bool manual = input.Steer.sqrMagnitude > .01f || input.Boost || input.Throttle != 0 || input.BreakHeld || input.IndependentBankRadians != 0;
            if (manual && TakeManualHelm()) return;
            var a = helm.Active.Action;
            if (a == A.Repair) return;
            input = new FlightInput(Vector2.zero,a == A.Accelerate ? 1 : a == A.SlowDown ? -1 : 0, a == A.Boost);
        }

        bool TakeManualHelm()
        {
            if (helm == null || helm.Active.Action == A.Repair ||
                (!helm.Busy && !holding && !circling && !moored)) return false;
            Relinquish();
            moored = false;
            if (OscarReady)
            {
                subtitle = "You have the helm.";
                subtitleTime = 2.1f;
            }
            else Message("You have the helm.");
            return true;
        }

        void Relinquish()
        {
            if (helm == null) return;
            circling = holding = false;
            if (helm.Busy) { Silence(); helm.Interrupt("You have the helm."); }
        }

        // Called once per physics substep. Native maneuvers still pay the native
        // energy/cooldown and only complete on the simulation's own counters.
        void HelmPhysics(float dt, Vector3 prior, float speed)
        {
            if (helm == null) return;
            helm.Step(dt,alignComplete,Threatened);
            var a = helm.Active.Action;
            if (a == A.None && !holding && !circling && !moored) return;
            helmTime += dt;
            float t = Mathf.Clamp01(helmTime/duration), u=t*t*(3-2*t);
            if (holding || moored) { Flight.SetHelmPose(prior,Flight.Rotation,0); return; }
            if (circling)
            {
                Vector3 offset = Quaternion.AngleAxis(dt*Flight.Speed*Mathf.Rad2Deg/(prior-oscarPlanet).magnitude,Vector3.up)*(prior-oscarPlanet);
                Flight.SetHelmPose(oscarPlanet+offset,Quaternion.LookRotation(Vector3.Cross(Vector3.up,offset)),Flight.Speed); return;
            }
            if (OscarDirector.IsTravel(a) || a == A.Follow || a == A.EnterOrbit || a == A.Autopilot)
            {
                if (a == A.Follow && (tracked == null || tracked.Dead)) { helm.Finish("Contact lost.",true); return; }
                Quaternion target = a == A.Follow ? Quaternion.LookRotation(tracked.Position-prior) :
                    a == A.EnterOrbit ? Quaternion.LookRotation(Vector3.Cross(Vector3.up,prior-oscarPlanet)) : helmEnd;
                var next = Quaternion.RotateTowards(Flight.Rotation,target,62*dt);
                alignComplete = Quaternion.Angle(next,target)<.2f;
                float v = a == A.Follow ? Mathf.Clamp(Vector3.Distance(tracked.Position,prior)-55,0,Flight.Tuning.MaxSpeed) : Flight.Speed;
                Flight.SetHelmPose(a == A.Follow ? prior + next*Vector3.forward*(v*dt) : Flight.Position,next,v);
                if (a == A.EnterOrbit && alignComplete) { circling=true; helm.Finish("Orbit established."); }
                return;
            }
            switch(a)
            {
                case A.Repair:
                    if (!Tactics.IsRepairing) { bool ok=Tactics.RepairsCompleted>before; helm.Finish(ok ? "Patch secured." : "Repair interrupted.",!ok); }
                    return;
                case A.BarrelRoll: case A.Evade:
                    if (a == A.BarrelRoll ? Flight.RollActive : Flight.BreakActive) return;
                    bool paid = (a == A.BarrelRoll ? Flight.RollsCompleted : Flight.BreaksCompleted)>before;
                    helm.Finish(paid ? "Clear." : "I had to break off.",!paid); return;
                case A.Accelerate: case A.SlowDown: case A.Boost:
                    if (helmTime >= 1 || a == A.Boost && !Flight.Boosting)
                    {
                        bool ok = a == A.SlowDown ? Flight.Speed < startSpeed : Flight.Speed > startSpeed;
                        helm.Finish(ok ? $"Speed {Flight.Speed:F0}." : "I couldn't change our speed.",!ok);
                    }
                    return;
                case A.Stop: case A.Hover:
                    float slowed = Mathf.MoveTowards(speed,0,dt*64);
                    Flight.SetHelmPose(prior+Flight.Forward*(slowed*dt),Flight.Rotation,slowed);
                    if (slowed <= 0) { holding=true; helm.Finish("Holding here."); }
                    return;
                case A.Land: case A.TakeOff: case A.Landmark: case A.Objective:
                    Vector3 pos = Vector3.Lerp(maneuverStart,helmTarget,u);
                    if (a == A.Land) pos += Vector3.up*(15*Mathf.Sin(u*Mathf.PI));
                    Flight.SetHelmPose(pos,Quaternion.Slerp(helmStart,helmEnd,u),t >= 1 ? 0 : Vector3.Distance(pos,prior)/dt);
                    if (t >= 1) { moored = a == A.Land; holding=true; helm.Finish(moored ? "Clamps locked." : "Holding here."); }
                    return;
            }
            var rotation = a == A.Loop ? helmStart*Quaternion.Euler(-360*u,0,0) :
                a == A.TurnLeft || a == A.TurnRight ? helmStart*Quaternion.Euler(0,(helm.Active.Amount == 0 ? 45 : helm.Active.Amount)*u*(a==A.TurnLeft ? -1 : 1),0) :
                Quaternion.Slerp(helmStart,helmEnd,u);
            Flight.SetHelmPose(Flight.Position,rotation,Flight.Speed);
            if (t>=1) helm.Finish("Steady.");
        }
    }
}
