using System;
using System.Collections.Generic;

namespace SpaceDragon.Campaign.Core
{
    /// <summary>What happened to one incoming hit.</summary>
    public enum GuardOutcome { Hit, BlockedBySelf, BlockedByParty }

    /// <summary>Block timing. PROPOSED numbers (SD-161), changed only with a measured reason.</summary>
    public sealed class GuardTuning
    {
        /// <summary>How long anyone's block holds after the press. Every hit inside it is blocked.</summary>
        public double BlockSeconds = .6;
        /// <summary>Rest before a member can block again.</summary>
        public double CooldownSeconds = .35;
        /// <summary>Maria's party block covers everyone, so it rests a little longer.</summary>
        public double PartyCooldownSeconds = 1.2;

        internal void Check()
        {
            if (!Finite(BlockSeconds) || BlockSeconds <= 0 || !Finite(CooldownSeconds) || CooldownSeconds < 0 ||
                !Finite(PartyCooldownSeconds) || PartyCooldownSeconds < 0)
                throw new ArgumentException("Block timing must be finite, with a positive hold and no negative rest.");
        }

        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>
    /// SD-161, Paul on December 27: "Mommy's party mechanics block for the whole party, everyone else
    /// blocks for just themselves." Maria's block covers every member of the active party; anyone else's
    /// covers only the one who pressed it. Rules only: no animation, sound or saves live here.
    /// Nobody is hurt and nothing is lost, so a hit that gets through is the caller's soft bonk.
    /// </summary>
    public sealed class PartyGuard
    {
        public const string PartyBlocker = "maria";

        readonly GuardTuning tuning;
        readonly List<string> members = new List<string>();
        readonly Dictionary<string, double> blockEnds = new Dictionary<string, double>();
        readonly Dictionary<string, double> readyAt = new Dictionary<string, double>();
        double now;

        public PartyGuard(Party party, GuardTuning tuning = null)
        {
            if (party == null) throw new ArgumentNullException(nameof(party));
            this.tuning = tuning ?? new GuardTuning();
            this.tuning.Check();
            members.Add(party.Leader);
            members.Add(party.Sidekick);
            if (party.Support != null) members.Add(party.Support);
        }

        /// <summary>The active party: leader, sidekick and the optional third member.</summary>
        public IReadOnlyList<string> Members => members;
        public double Now => now;
        /// <summary>True when Maria is on this mission, so a party block exists at all.</summary>
        public bool HasPartyBlocker => members.Contains(PartyBlocker);
        /// <summary>Hits Maria's block stopped for someone other than herself.</summary>
        public int PartySaves { get; private set; }
        /// <summary>Hits stopped by the target's own block.</summary>
        public int SelfSaves { get; private set; }

        public void Tick(double dt)
        {
            if (!GuardTuning.Finite(dt) || dt <= 0) return;
            now += dt;
        }

        /// <summary>A member presses block. It covers from this instant. False when the member is resting,
        /// already blocking, or not on this mission.</summary>
        public bool Raise(string member)
        {
            if (!members.Contains(member) || IsBlocking(member) || CooldownRemaining(member) > 0) return false;
            double end = now + tuning.BlockSeconds;
            blockEnds[member] = end;
            readyAt[member] = end + (member == PartyBlocker ? tuning.PartyCooldownSeconds : tuning.CooldownSeconds);
            return true;
        }

        // Frame deltas arrive as floats in the player. A rounded-down sum at
        // exactly 0.6 s must not add a whole extra rendered frame of cover.
        public bool IsBlocking(string member) => blockEnds.TryGetValue(member, out var end) &&
            end - now > Math.Min(1e-7, tuning.BlockSeconds * 1e-6);

        public double CooldownRemaining(string member) =>
            readyAt.TryGetValue(member, out var ready) ? Math.Max(0, ready - Math.Max(now, blockEnds[member])) : 0;

        /// <summary>True when the member's own block, or Maria's party block, covers them now.</summary>
        public bool IsCovered(string member) => CoveredBy(member) != null;

        /// <summary>Who covers this member now: themselves first, then Maria, or null.</summary>
        public string CoveredBy(string member)
        {
            if (!members.Contains(member)) return null;
            if (IsBlocking(member)) return member;
            if (HasPartyBlocker && IsBlocking(PartyBlocker)) return PartyBlocker;
            return null;
        }

        /// <summary>One hit lands on a member. Blocks hold for their whole window, so a burst is all stopped.</summary>
        public GuardOutcome Resolve(string target)
        {
            string by = CoveredBy(target);
            if (by == null) return GuardOutcome.Hit;
            if (by == target) { SelfSaves++; return GuardOutcome.BlockedBySelf; }
            PartySaves++;
            return GuardOutcome.BlockedByParty;
        }

        /// <summary>Everyone the shield should be drawn around right now, for the presentation layer.</summary>
        public IReadOnlyList<string> Shielded()
        {
            var shielded = new List<string>();
            foreach (var member in members) if (IsCovered(member)) shielded.Add(member);
            return shielded;
        }
    }
}
