using System;
using System.Collections.Generic;
using System.Linq;
using SpaceDragon.Dogfight;
using UnityEngine;

// A bounded question for a single gunship, never a substitute for the scene.
// The engine supplies camera projection, obstacles and damage in DogfightEncounter.
// Here we expose clear sight and count contacts, with no health or scene effects.
static class GunshipTrial
{
    const float Dt = .05f;
    const int Steps = 400, Trials = 100;
    static readonly DogfightTuning Rules = ScriptableObject.CreateInstance<DogfightTuning>();
    record Habit(string Name, int ReconsiderTicks, float AimSpread, double LetterChance,
        double HelpChance, double DodgeChance, int ResponseTicks);
    // These numbers describe invented habits only. Reaction and aim are sampled
    // in short bursts. In the shared seat one player only taps fire, independently
    // of the pilot spelling the word, steering the reticle and reacting to shots.
    static readonly Habit[] Habits =
    {
        new("Three",   18, .25f, .15, .23, .23, 17),
        new("Five",    10, .14f, .60, .09, .47, 11),
        new("Masher",   6, .16f,    0,   0,   0,  0),
        new("Adult",    6, .05f, .97,   0, .94,  7),
        new("Sneaker",  9, .07f, .89,   0, .98,  5),
        new("Runner",  10, .23f,    0,   0,   0,  0),
        new("Idle",    10,    0,    0,   0,   0,  0),
        new("Shared",   7, .06f, .93,   0, .84,  7)
    };
    record Result(bool Open, int Hits, int Presses, int Rejected, int Gap);
    static Result Fly(Habit profile, int seed, bool allowRoll)
    {
        var flight = new FlightState();
        var roll = new PerfectRollState(Rules);
        var ship = new EnemyRoleState(EnemyRole.Gunship, Rules);
        var pilot = new RolePilotState(0, ship, Rules);
        var breath = new BreathState(Rules.BreathTargetCapacity, seed: seed);
        var candidates = new BreathCandidate[1];
        var bolts = new List<PerfectRollThreat>();
        // Draw the same pilot intentions for a seed in both conditions, even if
        // an earlier roll changed the gunship's firing rhythm.
        var rng = new Random(seed);
        int think = 0, evade = -1, hits = 0, presses = 0, rejected = 0, last = 0, gap = 0;
        var aim = Vector2.zero;
        bool wasFiring = false;
        float elapsed = 0;
        static Vector2 Project(Vector3 delta) =>
            new Vector2(delta.x / (delta.z * 1.05f), delta.y / (delta.z * .59f));
        for (int frame=1; frame<=Steps; frame++)
        {
            bool changed = false;
            void Press(bool accepted)
            {
                presses++;
                if (accepted) changed = true;
                else rejected++;
            }
            double rollDraw = rng.NextDouble();
            if (pilot.Pilot.Firing && !wasFiring && evade < 0 && rollDraw < profile.DodgeChance)
                evade = frame + profile.ResponseTicks;
            wasFiring = pilot.Pilot.Firing;
            bool rolling = frame == evade && allowRoll;
            if (frame == evade)
            {
                if (rolling) Press(roll.TryRoll(flight, (seed&1)==0 ? 1 : -1, bolts));
                evade = -1;
            }
            if (frame >= think)
            {
                think = frame + profile.ReconsiderTicks + rng.Next(profile.ReconsiderTicks);
                float dx = (float)rng.NextDouble()*2-1, dy = (float)rng.NextDouble()*2-1;
                double help = rng.NextDouble(), letter = rng.NextDouble();
                if (profile.Name != "Idle")
                    aim = Project(pilot.Position - flight.Position) + new Vector2(dx, dy)*profile.AimSpread;
                if (profile.Name == "Masher") Press(breath.RequestFire());
                else if (profile.LetterChance > 0 && !rolling)
                {
                    if (breath.Phase == BreathPhase.Charging)
                    {
                        if (help < profile.HelpChance) Press(breath.Assist());
                        else Press(breath.PressLetter(letter < profile.LetterChance ? breath.ExpectedLetter.Value : 'J'));
                    }
                    else if (breath.Phase == BreathPhase.Ready && profile.Name != "Shared" &&
                        (breath.LockedIds.Length != 0 || profile.Name == "Three")) Press(breath.RequestFire());
                }
            }
            if (profile.Name == "Shared" && rng.NextDouble() < Dt) Press(breath.RequestFire());

            roll.Tick(Dt);
            float dt = roll.SlowRemaining > 0 ? Dt * Rules.PerfectRollTimeScale : Dt;
            flight.Tick(dt, new FlightInput(Vector2.zero, profile.Name=="Runner" ? 1 : 0));
            elapsed += dt;
            var shot = pilot.Tick(dt, elapsed, flight);
            if (shot is EnemyShot s)
            {
                bolts.Add(new PerfectRollThreat(s.Serial, s.Origin,
                    s.Direction * pilot.Pilot.Tuning.ProjectileSpeed, pilot.Pilot.Tuning.ProjectileLife));
                changed = true;
            }
            for (int i=bolts.Count-1; i>=0; i--)
            {
                var b = bolts[i];
                var end = b.Position + b.Velocity * dt;
                // DogfightEncounter tests the default player radius plus one.
                if (!roll.IsHarmless(b.Id) && CombatGeometry.SegmentSphere(
                    b.Position, end, flight.Position, 4.3f, out _))
                {
                    hits++;
                    changed = true;
                    bolts.RemoveAt(i);
                }
                else if (b.RemainingLife <= dt) bolts.RemoveAt(i);
                else bolts[i] = new PerfectRollThreat(b.Id, end, b.Velocity, b.RemainingLife-dt);
            }
            var delta = pilot.Position - flight.Position;
            candidates[0] = new BreathCandidate(0, delta.magnitude, Vector2.Distance(Project(delta), aim), delta.z > 0);
            bool locked = breath.LockedIds.Length != 0;
            var impact = breath.Tick(dt, candidates);
            if (locked != (breath.LockedIds.Length != 0)) changed = true;
            gap = Math.Max(gap, frame-last);
            if (changed) last = frame;
            if (impact.HasValue)
            {
                if (impact.Value.TargetIds.Single() != 0 || !ship.ApplyDamage(WeaponKind.Breath, 999).ShieldBroken)
                    throw new InvalidOperationException("Unexpected breath result");
                return new Result(true, hits, presses, rejected, gap);
            }
        }
        return new Result(false, hits, presses, rejected, gap);
    }

    public static void Main()
    {
        Console.WriteLine("### Dogfight · Can you open one shield under fire?\n");
        Console.WriteLine("100 paired runs each, 20 seconds. First with rolls, then without.\n");
        Console.WriteLine("| Pilot | Open / without | Hits per run / without | Rejected | Longest lull |");
        Console.WriteLine("|---|---:|---:|---:|---:|");
        foreach (var habit in Habits)
        {
            var seeds = Enumerable.Range(3000, Trials);
            var actual = seeds.Select(s=>Fly(habit,s,true)).ToArray();
            var missing = seeds.Select(s=>Fly(habit,s,false)).ToArray();
            if (habit.DodgeChance == 0 && !actual.SequenceEqual(missing))
                throw new InvalidOperationException("Removing unused rolls changed a run");
            int presses = actual.Sum(r=>r.Presses);
            string fraction = presses==0 ? "—" : $"{100d*actual.Sum(r=>r.Rejected)/presses:0}%";
            Console.WriteLine($"| {habit.Name} | {actual.Count(r=>r.Open)} / {missing.Count(r=>r.Open)} | " +
                $"{actual.Average(r=>r.Hits):0.00} / {missing.Average(r=>r.Hits):0.00} | " +
                $"{fraction} | {Dt*actual.Max(r=>r.Gap):0.0}s |");
        }
        Console.WriteLine("\nRejections and lulls use the normal run. Any accepted press, shot, contact or lock ends a lull. " +
            "Rejected presses had no gameplay effect. Clear sight, approximate aim and bolt contacts only. No Unity physics, hull loss or full waves.");
    }
}
