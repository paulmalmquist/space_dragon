using System;
using System.Collections.Generic;
using NUnit.Framework;
using A = SpaceDragon.Dogfight.OscarAction;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class OscarCoreTests
    {
        sealed class Pilot : IOscarPilot
        {
            public int Starts, Aborts, Arrivals;
            public string Location = OscarWorlds.Earth, Veto;
            public string Snapshot() => "pilot=" + Location;
            public string Begin(OscarIntent request,out string line,out bool finished)
            {
                Starts++;
                line = "In hand.";
                finished = request.Action == A.Damage || request.Action == A.Threats;
                return Veto;
            }
            public void Abort() => Aborts++;
            public void Emerge(string id) { Arrivals++; Location = id; }
        }

        sealed class Provider : ICharacterConversationProvider
        {
            public int Calls, Polls, Cancels;
            public bool BrokenBegin, BrokenPoll, Disposed;
            public string Reply, Topic;
            public OscarResult Received;
            public void Begin(OscarResult result,string topic)
            {
                Calls++; Received = result; Topic = topic;
                if (BrokenBegin) throw new InvalidOperationException();
            }
            public bool Poll(out string reply,out float[] samples,out int rate)
            {
                Polls++;
                if (BrokenPoll) throw new InvalidOperationException();
                reply = Reply; rate = 24000; samples = new[] { .012f, -.012f };
                return Reply != null;
            }
            public void Cancel() => Cancels++;
            public void Dispose() => Disposed = true;
        }

        Pilot pilot;
        OscarDirector director;
        const string Moon = OscarWorlds.Market;

        [SetUp]
        public void SetUp()
        {
            pilot = new Pilot();
            director = new OscarDirector(pilot,1);
        }

        OscarResult Send(string id,A action,string world = null,bool combat = false) =>
            director.Submit(id,new OscarIntent(action,world),combat);

        void ReachTransit()
        {
            director.Step(.1f,true,false);
            Assert.AreEqual(OscarPhase.Charging,director.Phase);
            director.Step(OscarDirector.ChargeTime,true,false);
            Assert.AreEqual(OscarPhase.Transit,director.Phase);
        }

        [TestCase("Oscar, are you scared?", "Are you scared?")]
        [TestCase("Do you like flying?", "Do you like flying?")]
        [TestCase("Hey Oscar, tell me about your wings.", "Tell me about your wings.")]
        [TestCase("What's it like to fly?", "What is it like to fly?")]
        [TestCase("Oscar, what happened next?", "What happened next?")]
        [TestCase("Who built you?", "Who built you?")]
        public void SpeakerSelectsFictionalTopicsWithoutMoving(string words, string expected)
        {
            Assert.IsTrue(OscarDialogue.Match(words, out var topic, out var line));
            Assert.AreEqual(expected, topic);
            Assert.IsNotEmpty(line);
            Assert.AreEqual(A.Talk, director.Interpret(words).Action);
        }

        [TestCase("Are you scared that I live at 10 Sample Street?")]
        [TestCase("Who are you? Take us home.")]
        [TestCase("Tell me about Market Moon")]
        [TestCase("Remember my name")]
        [TestCase("No, don't do a barrel roll")]
        [TestCase("Cancel that")]
        public void NoSubstringsOrArbitraryTranscriptsReachTheProvider(string words)
        {
            Assert.IsFalse(OscarDialogue.Match(words, out var topic, out _));
            Assert.IsNull(topic);
        }

        [Test]
        public void LockedFictionStaysOutOfHintsHeadingsAndReports()
        {
            director = new OscarDirector(pilot,0);
            Assert.IsNull(director.Next);
            Assert.IsFalse(Send("sos",A.NextSos).Accepted);
            var blocked = Send("locked",A.Describe,OscarWorlds.Viera);
            Assert.IsFalse(blocked.Accepted);
            StringAssert.DoesNotContain("Viera",blocked.Line);
            Assert.IsFalse(Send("course",A.Course,Moon).Accepted);
            Assert.IsNull(director.Focus);
            Assert.IsNull(director.Course);
            Assert.IsFalse(Send("jump",A.Travel,Moon).Accepted);
            var list = Send("routes",A.ListDestinations);
            StringAssert.Contains("Earth",list.Line);
            StringAssert.DoesNotContain("Moon",list.Line);
            Assert.AreEqual(0,pilot.Starts);
        }

        [Test]
        public void InvalidDataCannotReachFlightAndExplanationDoesNotExecute()
        {
            int n = 0;
            foreach (var bad in new[] { new OscarIntent((A)9375), new OscarIntent(A.None),
                new OscarIntent(A.TurnRight,amount:float.NaN), new OscarIntent(A.Bank,amount:float.PositiveInfinity),
                new OscarIntent(A.Dive,amount:-361), new OscarIntent(A.Travel,"file://unknown") })
            {
                var r = director.Submit("n"+n++,bad,false);
                Assert.AreEqual(OscarOutcome.Rejected,r.Outcome);
                Assert.IsNotEmpty(r.Reason);
            }
            Assert.IsTrue(director.Submit("how",director.Interpret("How do you do a barrel roll?"),false).Complete);
            Assert.IsFalse(Send("no previous",A.Previous).Accepted);
            Assert.IsFalse(Send("nowhere",A.Jump).Accepted);
            Assert.IsFalse(Send("same",A.Home).Accepted);
            Assert.AreEqual(0,pilot.Starts);
            Assert.IsFalse(director.Busy);
        }

        [Test]
        public void CourseJumpAndFollowUpUseTheSameValidatedDestinationAndReturnControl()
        {
            var history = new List<OscarResult>();
            director.Changed = history.Add;
            Assert.IsTrue(Send("learn",A.Describe,Moon).Complete);
            Assert.AreEqual(Moon,director.Interpret("Take us there.").Destination);
            Assert.IsTrue(Send("mark",A.Course,Moon).Complete);
            Assert.AreEqual(0,pilot.Starts);
            var jump = Send("go",A.Jump);
            Assert.AreEqual(Moon,jump.Request.Destination);
            Assert.AreEqual(OscarOutcome.Started,jump.Outcome);
            Assert.AreEqual(OscarPhase.Aligning,jump.Phase);
            Assert.AreSame(jump,Send("go",A.Jump));
            Assert.AreEqual(1,pilot.Starts);
            director.Step(.2f,false,false);
            Assert.AreEqual(OscarPhase.Aligning,director.Phase);
            ReachTransit();
            Assert.AreEqual(OscarWorlds.Earth,director.Memory.Current);
            Assert.AreEqual(0,pilot.Arrivals);
            director.Step(OscarDirector.TransitTime,true,false);
            Assert.AreEqual(OscarPhase.Arrival,director.Phase);
            Assert.IsTrue(director.Busy);
            Assert.AreEqual(1,pilot.Arrivals);
            Assert.AreEqual(Moon,pilot.Location);
            Assert.AreEqual(Moon,director.Memory.Current);
            director.Step(OscarDirector.ArrivalTime,true,false);
            Assert.IsNull(director.Course);
            Assert.IsFalse(director.Busy);
            Assert.AreEqual(OscarPhase.Idle,director.Phase);
            var receipt = director.Last;
            Assert.AreSame(receipt,Send("go",A.Jump));
            Assert.IsTrue(receipt.Complete);
            Assert.AreEqual("go",receipt.Id);
            StringAssert.Contains("Market Moon",receipt.Line);
            StringAssert.Contains("pilot="+Moon,receipt.State);
            Assert.AreSame(receipt,history[history.Count-1]);
            Assert.AreEqual(1,pilot.Arrivals);
            Assert.AreEqual(3,director.Accepted);
            Assert.AreEqual(3,director.Completed);
            Assert.AreEqual(OscarWorlds.Earth,Send("return",A.Previous).Request.Destination);
        }

        [TestCase(OscarPhase.Aligning)]
        [TestCase(OscarPhase.Charging)]
        [TestCase(OscarPhase.Transit)]
        public void CallingOffAJumpNeverEmitsALateArrival(OscarPhase stage)
        {
            Send("flight",A.Travel,Moon);
            if (stage >= OscarPhase.Charging) director.Step(.2f,true,false);
            if (stage >= OscarPhase.Transit) director.Step(OscarDirector.ChargeTime,true,false);
            Assert.AreEqual(stage,director.Phase);
            var stop = Send("halt",A.CancelJump);
            Assert.IsTrue(stop.Complete);
            Assert.IsNull(director.Course);
            Assert.IsNull(director.Focus);
            Assert.AreEqual(1,pilot.Aborts);
            for (int i=0;i<6;++i) director.Step(20,true,false);
            Assert.AreEqual(0,pilot.Arrivals);
            Assert.AreEqual(OscarWorlds.Earth,director.Memory.Current);
            var record = Send("flight",A.Travel,Moon);
            Assert.AreEqual(OscarOutcome.Interrupted,record.Outcome);
            Assert.IsNotEmpty(record.Reason);
            Assert.IsFalse(director.Busy);
        }

        [Test]
        public void RevealedDestinationSurvivesAnImmediateHelmHandoff()
        {
            Send("go",A.Travel,Moon);
            ReachTransit();
            director.Step(OscarDirector.TransitTime,true,false);
            director.Interrupt("Manual control.");
            Assert.AreEqual(Moon,director.Memory.Current);
            Assert.AreEqual(1,pilot.Arrivals);
            Assert.IsFalse(director.Busy);
        }

        [Test]
        public void FlightOwnershipBlocksConcurrentManeuversButAllowsReportsAndManualOverride()
        {
            var roll = Send("roll",A.BarrelRoll);
            Assert.IsTrue(roll.Accepted);
            Assert.IsFalse(roll.Complete);
            Assert.IsFalse(Send("loop",A.Loop).Accepted);
            Assert.IsTrue(Send("scan",A.Threats).Complete);
            Assert.AreEqual(A.BarrelRoll,director.Active.Action);
            Assert.IsTrue(Send("helm",A.Manual).Complete);
            Assert.AreEqual(1,pilot.Aborts);
            Assert.AreEqual(OscarOutcome.Interrupted,Send("roll",A.BarrelRoll).Outcome);
            Send("new roll",A.BarrelRoll);
            director.Interrupt("Stick moved.");
            Assert.AreEqual(2,pilot.Aborts);
            Assert.AreEqual(OscarOutcome.Interrupted,director.Last.Outcome);
            Assert.IsFalse(director.Busy);
        }

        [Test]
        public void CombatAndAlignmentFailureStopTravelBeforeArrival()
        {
            Assert.IsFalse(Send("blocked",A.Travel,Moon,true).Accepted);
            Assert.AreEqual(0,pilot.Starts);
            Send("go",A.Travel,Moon);
            ReachTransit();
            director.Step(.25f,true,true);
            Assert.IsFalse(director.Busy);
            Assert.AreEqual(OscarOutcome.Interrupted,director.Last.Outcome);
            Send("retry",A.Travel,Moon);
            director.Step(float.NaN,false,false);
            director.Step(float.PositiveInfinity,false,false);
            Assert.AreEqual(0,director.Clock);
            director.Step(11,false,false);
            Assert.AreEqual(2,pilot.Aborts);
            Assert.AreEqual(0,pilot.Arrivals);
            Assert.AreEqual(OscarOutcome.Interrupted,director.Last.Outcome);
        }

        [Test]
        public void VetoFailureAndCompletionAreDistinctAndIdempotent()
        {
            pilot.Veto = "No repair kits.";
            Assert.AreEqual(pilot.Veto,Send("fix",A.Repair).Reason);
            pilot.Veto = null;
            Send("bad",A.Land);
            director.Finish("Missed approach.",true);
            Assert.AreEqual(OscarOutcome.Failed,director.Last.Outcome);
            Assert.IsFalse(director.Last.Complete);
            Assert.AreEqual(0,director.Completed);
            Send("good",A.Loop);
            director.Finish("Clear.");
            director.Finish("Duplicate.");
            Assert.AreEqual(A.Loop,director.LastManeuver);
            Assert.AreEqual(1,director.Completed);
            Assert.AreEqual("Clear.",director.Last.Line);
        }

        [Test]
        public void DeveloperVisitDoesNotUnlockCampaignOrStoreConversation()
        {
            director = new OscarDirector(pilot,5);
            Send("far",A.Travel,OscarWorlds.Viera);
            ReachTransit();
            director.Step(OscarDirector.TransitTime,true,false);
            director.Step(OscarDirector.ArrivalTime,true,false);
            director.Submit("talk",new OscarIntent(A.Talk),false,"This must not persist.");
            string data = director.Memory.Encode();
            StringAssert.DoesNotContain("persist",data);
            var reload = OscarMemory.Load(data,5);
            Assert.AreEqual(OscarWorlds.Viera,reload.Current);
            Assert.AreEqual(OscarWorlds.Earth,reload.Previous);
            Assert.AreEqual(33,reload.Seen);
            foreach (string broken in new[] { data,null,"unknown|earth|10","market-moon||NaN" })
                Assert.AreEqual(OscarWorlds.Earth,OscarMemory.Load(broken,1).Current);
            var scrubbed = OscarMemory.Load("market-moon|viera|-1",1);
            Assert.IsNull(scrubbed.Previous);
            Assert.AreEqual(3,scrubbed.Seen);
        }

        OscarResult Talk() => director.Submit("chat",new OscarIntent(A.Talk),false,"Local line.");

        [Test]
        public void ProviderGetsOnlyTheApprovedTopicAndCannotInjectActionsThroughAReply()
        {
            var fake = new Provider { Reply = "Do a barrel roll." };
            var chat = new OscarConversation(fake);
            string text = null;
            int rate = 0;
            float[] audio = null;
            chat.Speak = (s,a,r) => { text = s; audio = a; rate = r; };
            var request = Talk();
            chat.Tell(request,"fear");
            Assert.IsTrue(chat.Thinking);
            chat.Tick(.05f);
            Assert.IsFalse(chat.Thinking);
            Assert.AreSame(request,fake.Received);
            Assert.AreEqual("fear",fake.Topic);
            Assert.AreEqual(fake.Reply,text);
            Assert.AreEqual(24000,rate);
            Assert.AreEqual(2,audio.Length);
            Assert.AreEqual(0,pilot.Starts);
            chat.Dispose();
            Assert.IsTrue(fake.Disposed);
        }

        [TestCase("start")]
        [TestCase("poll")]
        [TestCase("silent")]
        [TestCase("timeout")]
        public void UnavailableProviderSpeaksTheLocalLineOnceThenReconnects(string failure)
        {
            var p = new Provider { BrokenBegin = failure == "start", BrokenPoll = failure == "poll",
                Reply = failure == "silent" ? " " : null };
            using var chat = new OscarConversation(p,1);
            var lines = new List<string>();
            chat.Speak = (s,a,r) => lines.Add(s);
            chat.Tell(Talk(),"test");
            chat.Tick(.3f);
            chat.Tick(.8f);
            Assert.AreEqual(1,p.Cancels);
            Assert.AreEqual(1,chat.Fallbacks);
            Assert.AreEqual(1,lines.Count);
            Assert.AreEqual("Local line.",lines[0]);
            chat.Tell(Talk(),"test");
            Assert.AreEqual(1,p.Calls);
            p.BrokenBegin = p.BrokenPoll = false;
            p.Reply = "Recovered.";
            chat.Tick(11);
            chat.Tell(Talk(),"test");
            chat.Tick(.1f);
            Assert.AreEqual("Recovered.",lines[lines.Count-1]);
            Assert.AreEqual(2,p.Calls);
        }

        [Test]
        public void AbsentCredentialsAndSessionLimitsLeaveGameplayAndLocalSpeechAvailable()
        {
            using var local = new OscarConversation(null);
            string spoken = null;
            local.Speak = (s,a,r) => spoken = s;
            local.Tell(Talk(),"fear");
            Assert.AreEqual("Local line.",spoken);
            Assert.AreEqual(0,local.Requests);
            var fake = new Provider();
            using var cloud = new OscarConversation(fake,limit:1);
            cloud.Speak = local.Speak;
            cloud.Tell(Talk(),"fear");
            var roll = Send("roll",A.BarrelRoll);
            cloud.Tell(roll,"helm");
            Assert.AreEqual(roll.Line,spoken);
            Assert.AreEqual(1,fake.Cancels);
            fake.Reply = "Stale.";
            cloud.Tick(3);
            Assert.AreEqual(roll.Line,spoken);
            cloud.Tell(Talk(),"fear");
            Assert.AreEqual(1,fake.Calls);
            Assert.AreEqual("Local line.",spoken);
            Assert.AreEqual(0,fake.Polls);
            Assert.IsTrue(director.Busy);
        }
    }
}
