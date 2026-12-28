using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    /// <summary>
    /// SD-182 end to end, outside Unity: Lyla scans, a family member leaves the dragon, lands on the large craft's armoured
    /// weak spot, sabotages it in their own way, comes home, and the locked dragon finishes it. The feel meter checks Paul's
    /// "tight animation" (December 28): the landing speed, the cling, each beat's timing and that nothing snaps at any frame rate.
    /// </summary>
    public sealed class LargeCraftSabotageTests
    {
        static readonly float[] Rates = { 30, 60, 144, 240 };
        static float Uneven(int i) => i % 2 == 0 ? 1 / 40f : 1 / 160f;

        sealed class Fight
        {
            public readonly FlightState Dragon = new FlightState();
            public readonly LargeCraftState Craft;
            public readonly BoardingState Boarding = new BoardingState();
            public readonly SabotageBeats Beats = new SabotageBeats();
            public readonly SabotageStyle Style;
            public float Time;
            // The meter.
            public float LandedAt = -1, SabotagedAt = -1, HomeAt = -1, LandingSpeed = -1, WorstCling, MemberPeak, PosePeak;
            public readonly List<SabotageBeat> BeatOrder = new List<SabotageBeat>();
            Vector3 lastMember; float lastFly, lastFlyRate, lastDt; bool havePose;

            public Fight(string member, float turnDegrees = 4)
            {
                Style = SabotageStyle.For(member);
                Dragon.Tick(1 / 60f, new FlightInput(Vector2.zero));
                // The craft cruises a little slower than the dragon, 110 m ahead and 12 m below, turning gently.
                Craft = LargeCraftState.Lab(Dragon.Position + Dragon.Forward * 110 + Vector3.down * 12, Dragon.Rotation,
                    new LargeCraftTuning { Speed = 48, TurnDegrees = turnDegrees });
                Craft.Scan(true);
                while (!Craft.Scanned) Step(1 / 60f, false);
                Assert.That(Boarding.Deploy(member, LargeCraftState.BoardingId("heart"), BoardingDragon.From(Dragon), Style.WorkScale), Is.True);
                Time = 0; lastMember = Boarding.Velocity; BeatOrder.Add(SabotageBeat.Aboard);
            }

            public void Step(float dt, bool work)
            {
                Dragon.Tick(dt, new FlightInput(Vector2.zero));
                Craft.Tick(dt);
                if (!Boarding.Outside) return;
                var target = Craft.BoardingTarget(Boarding.TargetId);
                int before = Boarding.Dismantles;
                var phase = Boarding.Phase;
                Boarding.Tick(dt, BoardingDragon.From(Dragon), target, new BoardingInput(Vector2.zero, work));
                Time += dt;
                if (Boarding.Dismantles > before) { Assert.That(Craft.Sabotage("heart"), Is.True); SabotagedAt = Time; }
                if (phase == BoardingPhase.Docking && Boarding.Phase == BoardingPhase.Dismantling)
                { LandedAt = Time; LandingSpeed = (Boarding.Velocity - target.Velocity).magnitude; }
                Beats.Tick(dt, Boarding, Style, work);
                if (Beats.Beat == SabotageBeat.Sabotage)
                    WorstCling = Math.Max(WorstCling, (Boarding.Position - (target.Position + target.Rotation * target.LatchOffset)).magnitude);
                if (!Boarding.Outside && HomeAt < 0) HomeAt = Time;
                if (Boarding.Outside) MemberPeak = Math.Max(MemberPeak, (Boarding.Velocity - lastMember).magnitude / dt);
                lastMember = Boarding.Velocity;
                if (BeatOrder[BeatOrder.Count - 1] != Beats.Beat) BeatOrder.Add(Beats.Beat);
                float rate = (Beats.Fly - lastFly) / dt;
                if (havePose) PosePeak = Math.Max(PosePeak, Math.Abs(rate - lastFlyRate) / ((dt + lastDt) * .5f));
                lastFly = Beats.Fly; lastFlyRate = rate; lastDt = dt; havePose = true;
            }

            public Fight Run(Func<int, float> frame, bool work = true, float limit = 30)
            {
                for (int i = 0; Boarding.Outside && Time < limit; i++) Step(frame(i), work);
                return this;
            }
        }

        [Test]
        public void EveryMemberLandsTightSabotagesInTheirOwnWayAndComesHome()
        {
            var times = new Dictionary<string, float>();
            foreach (var style in SabotageStyle.All)
            {
                var fight = new Fight(style.Member).Run(_ => 1 / 60f);
                Assert.That(fight.HomeAt, Is.GreaterThan(0), style.Member + " came home");
                Assert.That(fight.Craft.WeakSpot.Exposed, Is.True, style.Member + " opened the weak spot");
                Assert.That(fight.LandedAt, Is.LessThan(6f), style.Member + " reached the craft from 110 m in under 6 s");
                Assert.That(fight.LandingSpeed, Is.LessThan(2.5f), style.Member + " touched down gently, not at speed");
                Assert.That(fight.WorstCling, Is.LessThan(.12f), style.Member + " held on tight while the craft turned");
                float work = fight.SabotagedAt - fight.LandedAt;
                Assert.That(work, Is.EqualTo(2.4f * style.WorkScale).Within(.04f), style.Member + "'s own pace");
                Assert.That(fight.BeatOrder, Is.EqualTo(new[] { SabotageBeat.Aboard, SabotageBeat.Launch, SabotageBeat.Approach, SabotageBeat.Land,
                    SabotageBeat.Sabotage, SabotageBeat.Exit, SabotageBeat.Aboard }), style.Member + "'s beats in order");
                times[style.Member] = work;
                TestContext.WriteLine($"{style.Member}: landed {fight.LandedAt:F2} s at {fight.LandingSpeed:F2} m/s, cling {fight.WorstCling:F3} m, work {work:F2} s, home {fight.HomeAt:F2} s");
            }
            foreach (var other in times) if (other.Key != "luna") Assert.That(times["luna"], Is.LessThan(other.Value), "Luna is the quickest at this");
        }

        [Test]
        public void TheLoopEndsWithTheLockedDragonFinishingTheExposedWeakSpot()
        {
            var fight = new Fight("luna").Run(_ => 1 / 60f);
            var craft = fight.Craft;
            float open = craft.WeakSpot.ExposedLeft;
            Assert.That(open, Is.GreaterThan(8), "most of the window is left once the member is clear");
            // The dragon comes alongside below the belly and holds its aim on the heart.
            float t = 0; int shots = 0;
            for (; !craft.Defeated && t < open; t += 1 / 60f)
            {
                craft.Tick(1 / 60f);
                Vector3 heart = craft.World(craft.WeakSpot), muzzle = heart + craft.Rotation * Vector3.down * 60;
                craft.Aim(muzzle, heart - muzzle);
                // The wing lasers land at once, so they need no lead (a plasma bolt would pass 330 m/s).
                if (craft.Locked && craft.TryAimPoint(muzzle, float.MaxValue, out Vector3 point) && (int)(t / .19f) > shots)
                { shots++; craft.Shoot(muzzle, muzzle + (point - muzzle).normalized * 80, 8); }
            }
            Assert.That(craft.SelectedId == "" || craft.SelectedId == "heart", Is.True);
            Assert.That(craft.Defeated, Is.True, "the weak spot falls inside its first window");
            Assert.That(t, Is.LessThan(2.5f));
            TestContext.WriteLine($"Window {open:F1} s left after the member was clear; heart down {t:F2} s after the lock began, {shots} shots");
        }

        [Test]
        public void IdleOnThePartTheSuitHelpsAndTheHelpIsRecorded()
        {
            var fight = new Fight("maria").Run(_ => 1 / 60f, work: false, limit: 40);
            Assert.That(fight.HomeAt, Is.GreaterThan(0));
            Assert.That(fight.Craft.WeakSpot.Exposed, Is.True, "help gets the plate open even with nobody pressing");
            Assert.That(fight.Boarding.Helped, Is.True);
        }

        [Test]
        public void IfTheWeakSpotOpensWhileTheyFlyTheMemberTurnsForHome()
        {
            var fight = new Fight("luke");
            for (int i = 0; i < 60; i++) fight.Step(1 / 60f, true);
            Assert.That(fight.Boarding.Phase, Is.EqualTo(BoardingPhase.Flying));
            fight.Craft.Sabotage("heart");
            fight.Step(1 / 60f, true);
            Assert.That(fight.Boarding.Phase, Is.EqualTo(BoardingPhase.Returning));
            fight.Run(_ => 1 / 60f);
            Assert.That(fight.HomeAt, Is.GreaterThan(0));
        }

        [Test]
        public void TheRunAndThePosesFeelTheSameAtAnyFrameRate()
        {
            var at60 = new Fight("luna").Run(_ => 1 / 60f);
            foreach (float hz in Rates)
            {
                var fight = new Fight("luna").Run(_ => 1 / hz);
                Assert.That(fight.LandedAt, Is.EqualTo(at60.LandedAt).Within(.08f), hz + " Hz landing time");
                Assert.That(fight.SabotagedAt, Is.EqualTo(at60.SabotagedAt).Within(.08f), hz + " Hz sabotage time");
                Assert.That(fight.HomeAt, Is.EqualTo(at60.HomeAt).Within(.12f), hz + " Hz home time");
                TestContext.WriteLine($"Luna {hz} Hz: landed {fight.LandedAt:F2}, member peak {fight.MemberPeak:F1}, pose peak {fight.PosePeak:F1}");
                if (hz > 60)
                {
                    Assert.That(fight.MemberPeak, Is.LessThan(at60.MemberPeak * 1.25f), hz + " Hz: no snap in the member's flight");
                    Assert.That(fight.PosePeak, Is.LessThan(at60.PosePeak * 1.25f), hz + " Hz: no snap between poses");
                }
            }
            TestContext.WriteLine($"Luna at 60 Hz: member peak {at60.MemberPeak:F1} m/s2, pose peak {at60.PosePeak:F1}/s2");
            var uneven = new Fight("luna").Run(Uneven);
            TestContext.WriteLine($"Uneven: member peak {uneven.MemberPeak:F1}, pose peak {uneven.PosePeak:F1}");
            Assert.That(uneven.MemberPeak, Is.LessThan(at60.MemberPeak * 1.5f));
            Assert.That(uneven.PosePeak, Is.LessThan(at60.PosePeak * 1.5f));
            Assert.That(uneven.LandingSpeed, Is.LessThan(2.5f));
        }

        [Test]
        public void TheReticleSlidesBetweenPartsTheSameWayAtAnyFrameRate()
        {
            float Slide(Func<int, float> frame, out float peak)
            {
                var craft = LargeCraftState.Lab(Vector3.zero, Quaternion.identity);
                craft.Scan(true); while (!craft.Scanned) craft.Tick(1 / 60f);
                craft.Cycle(1); // shield-port
                for (int i = 0; i < 60; i++) craft.Tick(1 / 60f);
                craft.Cycle(1); craft.Cycle(1); // on to the heart, 17 m away
                Vector3 last = craft.ReticleLocal, lastRate = Vector3.zero; float t = 0, lastDt = 0, arrived = -1; peak = 0; bool have = false;
                for (int i = 0; t < 2; i++)
                {
                    float dt = frame(i); craft.Tick(dt); t += dt;
                    Vector3 rate = (craft.ReticleLocal - last) / dt;
                    if (have) peak = Math.Max(peak, (rate - lastRate).magnitude / ((dt + lastDt) * .5f));
                    last = craft.ReticleLocal; lastRate = rate; lastDt = dt; have = true;
                    if (arrived < 0 && (craft.ReticleLocal - craft.WeakSpot.Local).magnitude < .1f) arrived = t;
                }
                return arrived;
            }
            float at60 = Slide(_ => 1 / 60f, out float peak60);
            TestContext.WriteLine($"Reticle: arrives in {at60:F2} s, peak {peak60:F1} m/s2 at 60 Hz");
            Assert.That(at60, Is.InRange(.4f, .9f), "quick enough to follow, slow enough to see where it went");
            foreach (float hz in Rates)
            {
                Assert.That(Slide(_ => 1 / hz, out float peak), Is.EqualTo(at60).Within(.08f));
                if (hz > 60) { TestContext.WriteLine($"Reticle {hz} Hz peak {peak:F1}"); Assert.That(peak, Is.LessThan(peak60 * 1.25f)); }
            }
            Assert.That(Slide(Uneven, out float unevenPeak), Is.EqualTo(at60).Within(.08f));
            Assert.That(unevenPeak, Is.LessThan(peak60 * 1.5f));
        }

        [Test]
        public void AnyoneTheGameDoesNotKnowSabotagesLikeLukeAndFightersKeepTheirOldLatch()
        {
            Assert.That(SabotageStyle.For("someone-new"), Is.SameAs(SabotageStyle.Luke));
            Assert.That(SabotageStyle.For("LUNA"), Is.SameAs(SabotageStyle.Luna));
            var fighter = new BoardingTarget("fighter-1", Vector3.zero, Vector3.forward, Quaternion.identity);
            Assert.That(fighter.HasLatch, Is.False);
            var boarding = new BoardingState();
            Assert.That(boarding.Deploy("luke", "fighter-1", new BoardingDragon(Vector3.zero, Vector3.forward, Quaternion.identity), 0), Is.False);
        }
    }
}
