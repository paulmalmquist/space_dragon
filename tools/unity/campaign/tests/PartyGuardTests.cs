using System;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Campaign.Core;

namespace SpaceDragon.Campaign.Tests
{
    /// <summary>SD-161: Maria's block covers the whole active party; everyone else's covers only themselves.</summary>
    [TestFixture]
    public sealed class PartyGuardTests
    {
        static readonly Party WithMaria = new Party("luke", "maria", "lyla");
        static readonly Party WithPaul = new Party("paul", "luna", "luke");

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(240)]
        public void RoundingAtTheBoundaryCannotExtendTheDome(int rate)
        {
            var guard = new PartyGuard(WithMaria);
            guard.Raise("maria");
            double roundedDown = (1.0 - 5e-8) / rate;
            for (int i = 0; i < rate * 3 / 5; ++i)
            {
                Assert.That(guard.IsCovered("luke"), Is.True);
                guard.Tick(roundedDown);
            }
            Assert.That(guard.IsCovered("luke"), Is.False);
        }

        [Test]
        public void MariasBlockCoversEveryActiveMember()
        {
            var guard = new PartyGuard(WithMaria);
            Assert.That(guard.Raise("maria"), Is.True);
            foreach (var member in guard.Members)
                Assert.That(guard.CoveredBy(member), Is.EqualTo("maria"), member);
            Assert.That(guard.Resolve("luke"), Is.EqualTo(GuardOutcome.BlockedByParty));
            Assert.That(guard.Resolve("lyla"), Is.EqualTo(GuardOutcome.BlockedByParty));
            Assert.That(guard.Resolve("maria"), Is.EqualTo(GuardOutcome.BlockedBySelf));
            Assert.That(guard.PartySaves, Is.EqualTo(2));
            Assert.That(guard.Shielded(), Is.EquivalentTo(guard.Members));
        }

        [TestCase("luke")]
        [TestCase("lyla")]
        public void AnyoneElsesBlockCoversOnlyThemselves(string blocker)
        {
            var guard = new PartyGuard(WithMaria);
            Assert.That(guard.Raise(blocker), Is.True);
            foreach (var member in guard.Members)
                Assert.That(guard.Resolve(member), Is.EqualTo(member == blocker ? GuardOutcome.BlockedBySelf : GuardOutcome.Hit), member);
            Assert.That(guard.Shielded(), Is.EqualTo(new[] { blocker }));
        }

        [Test]
        public void PaulsBlockIsOnlyHisOwnAndThereIsNoPartyBlockWithoutMaria()
        {
            var guard = new PartyGuard(WithPaul);
            Assert.That(guard.HasPartyBlocker, Is.False);
            Assert.That(guard.Raise("maria"), Is.False, "Maria at home can't block for the party");
            Assert.That(guard.Raise("paul"), Is.True);
            Assert.That(guard.Resolve("luna"), Is.EqualTo(GuardOutcome.Hit));
            Assert.That(guard.Resolve("paul"), Is.EqualTo(GuardOutcome.BlockedBySelf));
            // Every member can still block for themselves, so no mission depends on Maria (V4).
            foreach (var member in guard.Members.Where(m => m != "paul")) Assert.That(guard.Raise(member), Is.True, member);
        }

        [Test]
        public void OffDutyFamilyIsNeverCovered()
        {
            var guard = new PartyGuard(WithMaria);
            guard.Raise("maria");
            Assert.That(guard.IsCovered("paul"), Is.False);
            Assert.That(guard.Resolve("paul"), Is.EqualTo(GuardOutcome.Hit));
            Assert.That(guard.Raise("luna"), Is.False);
        }

        [Test]
        public void ABlockHoldsForItsWholeWindowAndStopsABurst()
        {
            var guard = new PartyGuard(WithMaria);
            guard.Raise("maria");
            int stopped = 0;
            for (int i = 0; i < 30; i++) { if (guard.Resolve("luke") != GuardOutcome.Hit) stopped++; guard.Tick(1 / 60.0); }
            Assert.That(stopped, Is.EqualTo(30), "0.5 s burst inside a 0.6 s block");
        }

        [Test]
        public void MariaRestsLongerBecauseHerBlockCoversEveryone()
        {
            var tuning = new GuardTuning();
            var guard = new PartyGuard(WithMaria, tuning);
            guard.Raise("maria"); guard.Raise("luke");
            Advance(guard, tuning.BlockSeconds + .01);
            Assert.That(guard.Raise("luke"), Is.False);
            Advance(guard, tuning.CooldownSeconds);
            Assert.That(guard.Raise("luke"), Is.True);
            Assert.That(guard.Raise("maria"), Is.False);
            Advance(guard, tuning.PartyCooldownSeconds - tuning.CooldownSeconds);
            Assert.That(guard.Raise("maria"), Is.True);
        }

        /// <summary>The block ends at the same moment at any frame rate, to within one frame.</summary>
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(240)]
        public void BlockWindowDoesNotDependOnFrameRate(int rate)
        {
            var guard = new PartyGuard(WithMaria);
            guard.Raise("maria");
            double lastCovered = 0;
            while (guard.Now < 2) { if (guard.IsCovered("lyla")) lastCovered = guard.Now; guard.Tick(1.0 / rate); }
            Assert.That(lastCovered, Is.EqualTo(new GuardTuning().BlockSeconds).Within(1.0 / rate + 1e-9));
        }

        [Test]
        public void UnevenFramesEndTheBlockOnTime()
        {
            var guard = new PartyGuard(WithMaria);
            guard.Raise("maria");
            double lastCovered = 0; int i = 0;
            while (guard.Now < 2) { if (guard.IsCovered("luke")) lastCovered = guard.Now; guard.Tick(i++ % 2 == 0 ? 1 / 40.0 : 1 / 160.0); }
            Assert.That(lastCovered, Is.EqualTo(.6).Within(1 / 40.0 + 1e-9));
        }

        [Test]
        public void CoveredOnTheSameFrameAsThePress()
        {
            var guard = new PartyGuard(WithMaria);
            Assert.That(guard.Resolve("luke"), Is.EqualTo(GuardOutcome.Hit));
            guard.Raise("maria");
            Assert.That(guard.Resolve("luke"), Is.EqualTo(GuardOutcome.BlockedByParty));
        }

        [Test]
        public void BadTimingIsRefusedAndBadFramesAreIgnored()
        {
            Assert.Throws<ArgumentException>(() => new PartyGuard(WithMaria, new GuardTuning { BlockSeconds = 0 }));
            Assert.Throws<ArgumentException>(() => new PartyGuard(WithMaria, new GuardTuning { CooldownSeconds = double.NaN }));
            var guard = new PartyGuard(WithMaria);
            guard.Tick(double.NaN); guard.Tick(-1); guard.Tick(double.PositiveInfinity);
            Assert.That(guard.Now, Is.EqualTo(0));
        }

        [Test]
        public void EveryDraftedPartyWithMariaGetsAPartyBlock()
        {
            foreach (var mission in MissionRegistry.All.Where(m => m.Party != null))
            {
                var guard = new PartyGuard(mission.Party);
                bool maria = guard.Members.Contains("maria");
                Assert.That(guard.HasPartyBlocker, Is.EqualTo(maria), mission.Id);
                if (!maria) continue;
                guard.Raise("maria");
                Assert.That(guard.Members.All(guard.IsCovered), Is.True, mission.Id);
            }
        }

        static void Advance(PartyGuard guard, double seconds)
        {
            double end = guard.Now + seconds;
            while (guard.Now < end - 1e-9) guard.Tick(Math.Min(1 / 120.0, end - guard.Now));
        }
    }
}
