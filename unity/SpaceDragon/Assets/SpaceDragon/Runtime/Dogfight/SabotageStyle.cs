using System;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    /// <summary>The five beats of a sabotage run, read off BoardingState's phases.</summary>
    public enum SabotageBeat { Aboard, Launch, Approach, Land, Sabotage, Exit }

    /// <summary>
    /// How one family member sabotages a large craft's armoured part (SD-182). Paul, December 28: "Need tight animation on
    /// the family member flying onto the craft and sabotaging … Luna is good for these but all family members have their
    /// own ways". Luna's goo and her being quickest are his; every other way and every number is PROPOSED, built on each
    /// suit's starting ability. Data only: the encounter poses the figure from it and SabotageBeats.
    /// </summary>
    public sealed class SabotageStyle
    {
        public readonly string Member, Way;
        /// <summary>This member's work takes this share of BoardingTuning.DismantleSeconds.</summary>
        public readonly float WorkScale;
        /// <summary>How long the landing settles before work starts to show (s): the crouch, the grab, the plant. Long enough for
        /// BoardingState's cling to close the last half metre, so the work starts with hands on the plate.</summary>
        public readonly float LandSeconds;
        /// <summary>One work stroke (s): a goo pump, a line yank, a pry. The figure's work pose repeats on it.</summary>
        public readonly float StrokeSeconds;
        /// <summary>Lean into the approach (degrees). A diver leans more than a climber.</summary>
        public readonly float ApproachLean;
        /// <summary>Picture and sound cue ids for the work, for the scene to bind. No text.</summary>
        public readonly string Picture, Sound;

        SabotageStyle(string member, string way, float workScale, float landSeconds, float strokeSeconds, float lean, string picture, string sound)
        { Member = member; Way = way; WorkScale = workScale; LandSeconds = landSeconds; StrokeSeconds = strokeSeconds; ApproachLean = lean; Picture = picture; Sound = sound; }

        public static readonly SabotageStyle Luna = new SabotageStyle("luna", "Goo in the seams: she pumps sticky goo into the plate's edges, it swells and pops the plate up",
            .78f, .45f, .43f, 44, "goo-seam", "goo-stretch");
        public static readonly SabotageStyle Luke = new SabotageStyle("luke", "Lines round the plate: he lashes tether lines under its edge and yanks it free",
            .85f, .5f, .55f, 40, "tether-lash", "line-snap");
        public static readonly SabotageStyle Paul = new SabotageStyle("paul", "Armour and leverage: he plants his boots, digs the gauntlets in and pries",
            .9f, .55f, .7f, 32, "gauntlet-pry", "metal-groan");
        public static readonly SabotageStyle Maria = new SabotageStyle("maria", "A wedge of her block: she slides a sliver of shield under the plate and grows it",
            1f, .5f, .6f, 36, "shield-wedge", "shield-hum");
        public static readonly SabotageStyle Lyla = new SabotageStyle("lyla", "Finds the latch: she scans for the plate's lock and taps it open, one ring at a time",
            1f, .5f, .5f, 38, "scan-latch", "rising-ding");

        public static readonly SabotageStyle[] All = { Luna, Luke, Paul, Maria, Lyla };

        /// <summary>The member's own style, or Luke's for anyone the game doesn't know yet (the lab's default boarder).</summary>
        public static SabotageStyle For(string member)
        {
            foreach (var style in All) if (string.Equals(style.Member, member, StringComparison.OrdinalIgnoreCase)) return style;
            return Luke;
        }
    }

    /// <summary>
    /// Turns a boarding run into the beats the figure animates: launch, approach, land, sabotage, exit. Every pose weight
    /// eases on a critically damped spring solved exactly per frame, so a beat change never snaps and the motion is the
    /// same at any frame rate. Presentation only: it never moves the member or changes the rules.
    /// </summary>
    public sealed class SabotageBeats
    {
        /// <summary>How quickly pose weights follow a beat change (1/s).</summary>
        public float Response = 20f;
        public SabotageBeat Beat { get; private set; } = SabotageBeat.Aboard;
        /// <summary>Seconds into the current beat.</summary>
        public float BeatTime { get; private set; }
        /// <summary>Pose weights, 0 to 1: flying lean, landing crouch, working. They sum to at most about 1.</summary>
        public float Fly => fly.Value;
        public float Crouch => crouch.Value;
        public float Work => work.Value;
        /// <summary>0 to 1 through the current work stroke, for the scene's hands. Only moves while the member works.</summary>
        public float Stroke { get; private set; }
        /// <summary>Lean into the flight, in degrees: the style's lean, scaled by the flying weight.</summary>
        public float Lean(SabotageStyle style) => style.ApproachLean * Fly;
        public int Beats { get; private set; }

        Spring fly, crouch, work;

        public void Reset() { Beat = SabotageBeat.Aboard; BeatTime = 0; Stroke = 0; fly = crouch = work = default; Beats = 0; }

        public static SabotageBeat Read(BoardingState state, SabotageStyle style)
        {
            switch (state.Phase)
            {
                case BoardingPhase.Deploying: return SabotageBeat.Launch;
                case BoardingPhase.Flying: return SabotageBeat.Approach;
                case BoardingPhase.Docking: return SabotageBeat.Land;
                case BoardingPhase.Dismantling: return state.PhaseTime < style.LandSeconds ? SabotageBeat.Land : SabotageBeat.Sabotage;
                case BoardingPhase.Returning:
                case BoardingPhase.Boarding: return SabotageBeat.Exit;
                default: return SabotageBeat.Aboard;
            }
        }

        /// <summary>Advance one frame. <paramref name="working"/> is whether the player (or the suit's help) is working now.</summary>
        public void Tick(float dt, BoardingState state, SabotageStyle style, bool working)
        {
            if (state == null || style == null || !FlightState.Finite(dt) || dt <= 0) return;
            var beat = Read(state, style);
            if (beat != Beat) { Beat = beat; BeatTime = 0; Beats++; }
            else BeatTime += dt;
            bool flying = beat == SabotageBeat.Launch || beat == SabotageBeat.Approach || beat == SabotageBeat.Exit;
            fly.Tick(flying ? 1 : 0, Response, dt);
            crouch.Tick(beat == SabotageBeat.Land || beat == SabotageBeat.Sabotage ? (beat == SabotageBeat.Sabotage ? .35f : 1) : 0, Response, dt);
            work.Tick(beat == SabotageBeat.Sabotage ? .65f : 0, Response, dt);
            if (beat == SabotageBeat.Sabotage && working) Stroke = (Stroke + dt / style.StrokeSeconds) % 1f;
        }

        /// <summary>Two critically damped springs in a row, in steps of at most 1/240 s, so a pose eases in and out without a
        /// jolt at any frame rate.</summary>
        struct Spring
        {
            public float Value, Rate, Lead, LeadRate;
            public void Tick(float target, float w, float dt)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 240 - 1e-4f));
                float h = dt / steps;
                for (int i = 0; i < steps; i++) { Damp(ref Lead, ref LeadRate, target, w, h); Damp(ref Value, ref Rate, Lead, w, h); }
            }
            static void Damp(ref float value, ref float rate, float target, float w, float dt)
            {
                float decay = Mathf.Exp(-w * dt), offset = value - target, carry = rate + w * offset;
                value = target + (offset + carry * dt) * decay;
                rate = (rate - w * carry * dt) * decay;
            }
        }
    }
}
