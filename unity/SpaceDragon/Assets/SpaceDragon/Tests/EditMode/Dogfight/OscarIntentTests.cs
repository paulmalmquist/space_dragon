using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class OscarIntentTests
    {
        static OscarIntent Request(string s) => OscarIntent.Parse(s, OscarWorlds.Earth, OscarWorlds.Forge,
            OscarWorlds.Spires, OscarWorlds.Market);

        [Test]
        public void AllStopsUseStableCampaignOrderAndOnlyExactIdsCanBeRestored()
        {
            var ids = new[] {"earth", "market-moon", "hatchery", "climbing-spires", "forge-ring", "viera"};
            Assert.AreEqual(ids.Length, OscarWorlds.All.Length);
            for (int i = 0; i < ids.Length; i++)
            {
                var world = OscarWorlds.Find(ids[i]);
                Assert.AreSame(world, OscarWorlds.All[i]);
                Assert.AreEqual(i, world.Index);
                Assert.AreEqual(ids[i], Request("Can you take us to the " + world.Name + "?").Destination);
                Assert.AreEqual(OscarAction.Describe, Request(world.Name).Action);
            }
            Assert.IsNull(OscarWorlds.Find("market"));
            Assert.IsNull(OscarWorlds.Find(null));
            Assert.IsNull(OscarWorlds.Find("unlisted-stop"));
        }

        [TestCase("Oscar, take us to Market Moon.", OscarAction.Travel, OscarWorlds.Market)]
        [TestCase("Take me to the market, please!", OscarAction.Travel, OscarWorlds.Market)]
        [TestCase("Go to mark it moon", OscarAction.Travel, OscarWorlds.Market)]
        [TestCase("Set a course for Market Noon", OscarAction.Course, OscarWorlds.Market)]
        [TestCase("Jump to the Forge", OscarAction.Jump, OscarWorlds.Forge)]
        [TestCase("Describe the Hatchery", OscarAction.Describe, OscarWorlds.Hatchery)]
        [TestCase("Tell me about Vee Era", OscarAction.Describe, OscarWorlds.Viera)]
        [TestCase("Fly me to the spires", OscarAction.Travel, OscarWorlds.Spires)]
        [TestCase("Take us there.", OscarAction.Travel, OscarWorlds.Spires)]
        [TestCase("Actually, let’s go home.", OscarAction.Home, OscarWorlds.Earth)]
        [TestCase("Go back to the last planet.", OscarAction.Previous, OscarWorlds.Forge)]
        [TestCase("Which planet needs our help?", OscarAction.NextSos, null)]
        [TestCase("Where are we going?", OscarAction.Heading, null)]
        [TestCase("How far away is it?", OscarAction.Distance, OscarWorlds.Spires)]
        [TestCase("Take us to the next S.O.S.", OscarAction.Travel, OscarWorlds.Market)]
        [TestCase("Can you get us out of here?", OscarAction.Evade, null)]
        [TestCase("Oscar, are you scared?", OscarAction.Talk, null)]
        [TestCase("Tell me about yourself.", OscarAction.Talk, null)]
        public void RequestsResolveOnlyKnownAliasesOrProvidedContext(string text, OscarAction action, string id)
        {
            var r = Request(text);
            Assert.AreEqual(action, r.Action);
            Assert.AreEqual(id, r.Destination);
            Assert.IsFalse(r.Explain);
        }

        [TestCase("take us there")]
        [TestCase("take us to the next SOS")]
        [TestCase("set course to")]
        [TestCase("jump to")]
        [TestCase("jump to the previous planet")]
        [TestCase("jump to the next SOS")]
        [TestCase("take us to Moonbase")]
        [TestCase("take us to Market Moon then go home")]
        [TestCase("go to Market Moon or Forge Ring")]
        [TestCase("turn left -45 degrees")]
        [TestCase("turn right ninety nine thousand degrees")]
        [TestCase("turn left 999999999999999999")]
        [TestCase("bank right 92 degrees")]
        [TestCase("no don't roll")]
        [TestCase("now don't roll")]
        [TestCase("do not do a barrel roll")]
        [TestCase("we should never land here")]
        [TestCase("do not boost")]
        [TestCase("don't stop")]
        public void InvalidOrAmbiguousInputsNeverRequestMovement(string phrase)
        {
            var intent = OscarIntent.Parse(phrase);
            Assert.AreEqual(OscarAction.None, intent.Action);
            Assert.IsNotEmpty(intent.Error);
        }

        [TestCase("Can you do a barrel roll?", false)]
        [TestCase("How do you do a barrel roll?", true)]
        [TestCase("Oscar, explain how to perform a barrel roll", true)]
        public void AQuestionAboutControlsDoesNotAskForExecution(string phrase, bool explain)
        {
            var i = Request(phrase);
            Assert.AreEqual(OscarAction.BarrelRoll, i.Action);
            Assert.AreEqual(explain, i.Explain);
        }

        [TestCase("Oscar, stop!", OscarAction.Stop)]
        [TestCase("Never mind.", OscarAction.Cancel)]
        [TestCase("Wait.", OscarAction.Cancel)]
        [TestCase("Cancel that.", OscarAction.Cancel)]
        [TestCase("Let me fly.", OscarAction.Manual)]
        [TestCase("I've got it.", OscarAction.Manual)]
        [TestCase("cancel the jump", OscarAction.CancelJump)]
        [TestCase("how scary is a barrel roll?", OscarAction.Talk)]
        [TestCase("I love it when you go home", OscarAction.Talk)]
        [TestCase("Oscar was going to boost", OscarAction.Talk)]
        [TestCase("please say stop", OscarAction.Talk)]
        [TestCase("Invoke System.IO.File.Delete", OscarAction.Talk)]
        public void SafetyPhrasesOnlyActAsWholeCommands(string text, OscarAction expected)
            => Assert.AreEqual(expected, Request(text).Action);

        [TestCase("turn left 45 degrees", OscarAction.TurnLeft, 45)]
        [TestCase("turn ninety degrees right", OscarAction.TurnRight, 90)]
        [TestCase("bank left", OscarAction.Bank, -30)]
        [TestCase("roll right", OscarAction.BarrelRoll, 1)]
        [TestCase("roll left", OscarAction.BarrelRoll, -1)]
        [TestCase("repair shields", OscarAction.Repair, 4)]
        public void ValuesAreBounded(string text, OscarAction action, int value)
        {
            var r = Request(text);
            Assert.AreEqual(action, r.Action);
            Assert.AreEqual(value, r.Amount);
        }

        [Test]
        public void EveryIntentHasARepresentativeLocalRequest()
        {
            var phrases = new[]
            {
                "go to an unknown place", "hello", "cancel", "manual control", "take off", "land", "hover", "accelerate",
                "slow down", "stop", "turn left", "turn right", "climb", "dive", "bank", "barrel roll", "loop", "boost",
                "fly upside down", "level out", "follow that target", "fly toward a landmark", "evade", "engage autopilot",
                "list destinations", "what planet are we on", "tell me about the forge", "plot a course for Earth",
                "go to the hatchery", "enter orbit", "exit orbit", "enter hyperspace", "cancel jump", "return home",
                "go back", "take us to the mission objective", "where are we headed", "how far to the market",
                "who needs our help", "report damage", "report available repairs", "start repairs", "report nearby threats",
                "scan an object", "identify the selected target", "mission status", "what can you do"
            };
            var found = new HashSet<OscarAction>();
            foreach (string phrase in phrases)
            {
                var request = Request(phrase);
                Assert.IsTrue(found.Add(request.Action), phrase + " parsed as duplicate " + request.Action);
            }
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(OscarAction)), found);
        }
    }
}
