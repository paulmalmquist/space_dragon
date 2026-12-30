using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpaceDragon.Dogfight
{
    public enum OscarAction
    {
        None, Talk, Cancel, Manual, TakeOff, Land, Hover, Accelerate, SlowDown, Stop,
        TurnLeft, TurnRight, Climb, Dive, Bank, BarrelRoll, Loop, Boost, Invert, Level,
        Follow, Landmark, Evade, Autopilot, ListDestinations, Location, Describe, Course,
        Travel, EnterOrbit, ExitOrbit, Jump, CancelJump, Home, Previous, Objective, Heading,
        Distance, NextSos, Damage, Repairs, Repair, Threats, Scan, Identify, Mission, Abilities
    }

    /// <summary>
    /// A request for validation, never an instruction to execute code. The parser has
    /// no access to scene objects or saves. Questions can describe the same request
    /// without dispatching a flight command.
    /// </summary>
    public readonly struct OscarIntent
    {
        public readonly OscarAction Action;
        public readonly string Destination, Error;
        public readonly float Amount;
        public readonly bool Explain;

        public OscarIntent(OscarAction action, string destination = null, float amount = 0,
            bool explain = false, string error = null)
        {
            Action = action;
            Destination = destination;
            Amount = amount;
            Explain = explain;
            Error = error;
        }

        // Whole phrases, never keyword matches inside conversation. Prefix rules below
        // may remove greetings and polite fillers, but never negations or conditions.
        static readonly Dictionary<string, OscarAction> Commands = BuildCommands();

        static Dictionary<string, OscarAction> BuildCommands()
        {
            var commands = new Dictionary<string, OscarAction>(StringComparer.Ordinal);
            void Add(OscarAction action, params string[] phrases)
            {
                foreach (var phrase in phrases) commands.Add(phrase, action);
            }
            Add(OscarAction.Talk, "tell me about yourself", "tell me about you", "tell me about oscar");
            Add(OscarAction.Cancel, "cancel", "cancel it", "cancel that", "cancel everything", "cancel maneuver",
                "cancel the maneuver", "never mind", "nevermind", "forget it", "forget that", "wait", "hold on",
                "abort", "abort that", "stop that", "stop talking", "quiet", "belay that");
            Add(OscarAction.Manual, "manual", "manual flight", "manual control", "return manual control",
                "return control", "give me control", "give me back control", "give me the controls", "hand it back",
                "let me fly", "let me steer", "ive got it", "i have it", "i have control", "i have the controls",
                "disengage autopilot", "disable autopilot", "turn off autopilot", "autopilot off", "stop autopilot",
                "resume manual flight", "switch to manual", "disengage auto pilot", "auto pilot off");
            Add(OscarAction.Stop, "stop", "stop moving", "stop flying", "full stop", "all stop", "come to a stop",
                "brake", "brakes", "hit the brakes", "cut speed", "zero speed");
            Add(OscarAction.TakeOff, "take off", "takeoff", "lift off", "liftoff", "launch", "get us airborne",
                "take us up from here", "get us off the ground");
            Add(OscarAction.Land, "land", "land here", "land us", "land us here", "touch down", "set us down",
                "find a landing spot", "land at the pad", "land at the landing pad", "land at a valid landing location",
                "land at the nearest landing site", "land at the nearest pad");
            Add(OscarAction.Hover, "hover", "hover here", "hold position", "hold our position", "stay put", "stay here");
            Add(OscarAction.Accelerate, "accelerate", "speed up", "faster", "go faster", "increase speed",
                "pick up speed", "throttle up", "full throttle");
            Add(OscarAction.SlowDown, "slow", "slow down", "slow us down", "slower", "go slower",
                "reduce speed", "decelerate", "ease off", "throttle down");
            Add(OscarAction.Climb, "climb", "climb up", "higher", "go up", "fly up", "pull up", "gain altitude",
                "take us up", "take us higher", "ascend");
            Add(OscarAction.Dive, "dive", "dive down", "go down", "fly down", "descend", "lose altitude",
                "take us down", "take us lower");
            Add(OscarAction.Loop, "loop", "a loop", "do a loop", "do a loop the loop", "do a loop de loop",
                "loop the loop", "loop de loop", "perform a loop", "fly a loop", "loop around", "loop us around",
                "do a full loop", "do a loopty loop");
            Add(OscarAction.Boost, "boost", "boost us", "boost now", "engage boost", "use boost", "hit the boost",
                "fire the boosters", "engage the boosters", "afterburners");
            Add(OscarAction.Invert, "invert", "invert us", "flip over", "flip us over", "fly inverted",
                "fly upside down", "turn upside down", "roll upside down", "inverted flight");
            Add(OscarAction.Level, "level", "level off", "level out", "level us out", "straighten up", "straighten out",
                "right us", "fly upright", "return to level flight", "wings level");
            Add(OscarAction.Follow, "follow", "follow it", "follow that", "follow them", "follow target",
                "follow that target", "follow the target", "follow a selected target", "follow the selected target", "follow my target",
                "follow selected target", "follow that ship", "pursue the target", "track my target");
            Add(OscarAction.Landmark, "fly to the landmark", "fly towards the landmark", "fly toward a landmark",
                "fly toward the landmark", "fly to landmark", "take us to the landmark", "head for the landmark",
                "fly to the beacon", "fly toward the beacon", "fly to the marker", "head for the beacon");
            Add(OscarAction.Evade, "evade", "evade them", "evade incoming threats", "evade incoming fire",
                "evasive maneuvers", "take evasive action", "dodge", "dodge that", "get us out of here",
                "get us clear", "avoid that", "shake them off");
            Add(OscarAction.Autopilot, "autopilot", "engage autopilot", "turn on autopilot", "autopilot on",
                "enable autopilot", "engage auto pilot", "auto pilot on", "take the controls", "take control",
                "take over", "you fly", "fly for me", "engage the autopilot");
            Add(OscarAction.ListDestinations, "destinations", "available destinations", "what destinations are available",
                "list available destinations", "list destinations", "list planets", "show destinations", "where can we go",
                "where can we travel", "where can we fly", "what worlds can we visit", "what planets can we visit");
            Add(OscarAction.Location, "location", "our location", "where are we", "where are we now", "where am i",
                "what planet is this", "which planet is this", "what planet are we on", "what planet are we near",
                "what planet are we orbiting", "identify the current planet", "current planet");
            Add(OscarAction.Heading, "heading", "where are we going", "where are we headed", "where are we heading",
                "where are we flying", "whats our course", "what is our course", "whats our destination", "current course");
            Add(OscarAction.NextSos, "which planet needs our help", "what planet needs our help", "where is the next sos",
                "wheres the next sos", "who needs our help", "which world needs us", "next sos", "what is the next sos");
            Add(OscarAction.EnterOrbit, "enter orbit", "orbit", "orbit here", "take us into orbit", "go into orbit",
                "enter planetary orbit", "orbit this planet", "enter orbit here");
            Add(OscarAction.ExitOrbit, "exit orbit", "leave orbit", "break orbit", "take us out of orbit", "get us out of orbit");
            Add(OscarAction.CancelJump, "cancel jump", "cancel the jump", "cancel a pending jump", "cancel pending jump",
                "abort jump", "abort the jump", "abort hyperspace", "cancel hyperspace", "cancel the course",
                "cancel the pending jump", "cancel course", "cancel travel", "abort travel");
            Add(OscarAction.Objective, "fly to the objective", "take us to the objective", "take us to the mission",
                "go to the mission", "go to the objective", "take us to the current objective", "go to the mission objective",
                "take us to the mission objective", "head for the objective", "navigate to the current mission objective",
                "navigate to the mission objective", "navigate to the objective", "fly to the mission target");
            Add(OscarAction.Damage, "damage", "damage report", "report damage", "how bad is it", "are you hurt",
                "are we hit", "hull status", "hows the hull", "how much damage have we taken", "how damaged are we");
            Add(OscarAction.Repairs, "repairs", "available repairs", "report available repairs", "what needs fixing",
                "what needs repair", "what needs repairs", "what can we repair", "what can we fix", "list repairs");
            Add(OscarAction.Repair, "repair", "repair us", "repair it", "repair the ship", "make repairs", "start repairs",
                "initiate a repair", "initiate repairs", "start a repair", "repair damage", "fix it", "patch us up");
            Add(OscarAction.Threats, "threats", "nearby threats", "report nearby threats", "report threats", "any threats",
                "are there any threats", "what is out there", "whats out there", "whats nearby", "any hostiles", "anyone nearby");
            Add(OscarAction.Scan, "scan", "scan it", "scan that", "scan an object", "scan the object", "scan target",
                "scan the target", "scan my target", "scan that ship", "scan the selected target", "scan the area");
            Add(OscarAction.Identify, "identify", "identify it", "identify that", "what is that", "whats that",
                "identify target", "identify the target", "identify my target", "identify a selected target",
                "identify that target", "identify the selected target", "what is my target", "whats my target");
            Add(OscarAction.Mission, "mission", "mission status", "report mission status", "report current mission status",
                "what is our mission", "whats our mission", "what is our objective", "whats our objective", "whats next",
                "what should we do", "what should we do next", "what do we do next", "current mission");
            Add(OscarAction.Abilities, "abilities", "what can you do", "what can we do", "explain available abilities",
                "list abilities", "what abilities do we have", "what are your abilities", "list commands", "help", "help me");
            return commands;
        }
        static readonly string[] Preambles =
        {
            "hey oscar", "okay oscar", "ok oscar", "oscar", "please", "actually", "lets", "let us",
            "could you please", "can you please", "would you please", "could you", "can you", "will you",
            "would you", "i want you to", "i need you to", "id like you to", "go ahead and"
        };
        static readonly string[] ExplainStarts =
        {
            "how do you", "how would you", "how can you", "how do we", "how do i", "how can i", "how can we",
            "explain how to", "explain how you", "explain how", "explain", "how to", "what is a", "whats a",
            "what happens if you", "what happens when you", "tell me how to", "tell me how you", "show me how to"
        };
        static readonly string[] TravelStarts =
        {
            "take us", "take me", "fly us", "fly me", "fly", "bring us", "bring me", "head", "go",
            "travel", "navigate", "return", "get us", "get me", "lets visit", "visit"
        };
        static readonly string[] CourseStarts =
        {
            "set a course", "set course", "plot a course", "plot course", "lay in a course", "set destination",
            "set our course", "set the course", "chart a course", "set our destination", "set a navigation target"
        };
        static readonly string[] Jumps =
        {
            "enter hyperspace", "jump", "jump us", "hyperspace", "engage hyperspace", "go to hyperspace",
            "make the jump", "start the jump", "warp", "hyperjump", "fold"
        };
        static readonly string[] Descriptions =
        {
            "tell me about", "what do you know about", "describe", "explain a destination", "explain the destination",
            "whats at", "what is at", "where is", "wheres", "describe the destination"
        };
        static readonly string[] Distances =
        {
            "how far away is", "how far away are we from", "how far is", "how far are we from", "how far to",
            "how far", "distance to", "distance", "how much farther", "how much further"
        };

        /// <summary>Resolve a single utterance using only previously authorized context IDs.</summary>
        public static OscarIntent Parse(string text, string current = null, string previous = null,
            string focus = null, string nextSos = null)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > 256) return Invalid("I missed that. Say it again?");
            if (OscarDialogue.Match(text, out _, out _)) return new OscarIntent(OscarAction.Talk);
            string phrase = Normalize(text);
            for (int n = 0; n < 6 && Strip(ref phrase, Preambles); n++) { }
            for (int n = 0; n < 3 && StripEnd(ref phrase, "oscar", "please", "right now", "now", "for me", "instead"); n++) { }
            if (phrase.Length == 0) return new OscarIntent(OscarAction.Talk);

            // A safety phrase must be the entire request, so e.g. "don't stop"
            // and "what happens if I say stop?" never turn into a command.
            if (Commands.TryGetValue(phrase, out var direct)) return new OscarIntent(direct);
            if (HasNegative(phrase)) return Invalid("I'll hold off.");
            bool explain = Strip(ref phrase, ExplainStarts);
            var intent = Resolve(phrase, current, previous, focus, nextSos);
            return explain ? new OscarIntent(intent.Action, intent.Destination, intent.Amount, true, intent.Error) : intent;
        }

        static OscarIntent Resolve(string phrase, string current, string previous, string focus, string nextSos)
        {
            if (Commands.TryGetValue(phrase, out var direct)) return new OscarIntent(direct);
            if (phrase == "repair the hull" || phrase == "repair hull" || phrase == "patch the hull")
                return new OscarIntent(OscarAction.Repair, amount: 1);
            if (phrase == "repair the engines" || phrase == "repair engines" || phrase == "fix the engine")
                return new OscarIntent(OscarAction.Repair, amount: 2);
            if (phrase == "repair weapons" || phrase == "repair the weapons")
                return new OscarIntent(OscarAction.Repair, amount: 3);
            if (phrase == "repair shields" || phrase == "repair the shields")
                return new OscarIntent(OscarAction.Repair, amount: 4);

            string move = phrase;
            Strip(ref move, "do a", "perform a", "execute a", "a");
            if (Strip(ref move, "barrel roll", "barrel role", "roll", "barrelroll"))
            {
                if (move == "left" || move == "to the left") return new OscarIntent(OscarAction.BarrelRoll, amount: -1);
                if (move == "" || move == "right" || move == "to the right") return new OscarIntent(OscarAction.BarrelRoll, amount: 1);
                return Invalid("One roll at a time. Left or right?");
            }
            if (move == "left barrel roll" || move == "right barrel roll")
                return new OscarIntent(OscarAction.BarrelRoll, amount: move[0] == 'l' ? -1 : 1);
            if (Strip(ref move, "turn", "steer", "veer", "yaw", "hang")) return Turn(move, false);
            if (Strip(ref move, "bank", "tilt")) return Turn(move, true);

            OscarAction route;
            if (Strip(ref phrase, Distances)) route = OscarAction.Distance;
            else if (Strip(ref phrase, Descriptions)) route = OscarAction.Describe;
            else if (Strip(ref phrase, CourseStarts)) route = OscarAction.Course;
            else if (Strip(ref phrase, Jumps)) route = OscarAction.Jump;
            else if (Strip(ref phrase, "enter orbit around", "orbit around", "orbit")) route = OscarAction.EnterOrbit;
            else if (Strip(ref phrase, TravelStarts))
            {
                route = OscarAction.Travel;
                if (phrase == "back") phrase = "the previous destination";
                Strip(ref phrase, "back");
            }
            else
            {
                // Naming a place can establish a conversational topic, never
                // authorize departure. Unknown conversation stays out of flight.
                var id = OscarWorlds.SpokenId(phrase);
                return id == null ? new OscarIntent(OscarAction.Talk) : new OscarIntent(OscarAction.Describe, id);
            }
            if (Strip(ref phrase, "to", "towards", "toward", "for", "at") && phrase.Length == 0)
                return Invalid("Which destination?");
            if (route == OscarAction.Distance) StripEnd(ref phrase, "from here", "away", "from us");
            if (route == OscarAction.Travel)
            {
                if (phrase == "the objective" || phrase == "the mission objective" || phrase == "our objective" ||
                    phrase == "the current mission objective" || phrase == "our mission objective")
                    return new OscarIntent(OscarAction.Objective);
                if (phrase == "the beacon" || phrase == "a landmark" || phrase == "that landmark" ||
                    phrase == "the landmark" || phrase == "the marker") return new OscarIntent(OscarAction.Landmark);
                if (phrase == "the selected target" || phrase == "my target" || phrase == "the target")
                    return new OscarIntent(OscarAction.Follow);
            }
            string destination;
            switch (phrase)
            {
                case "home":
                    destination = OscarWorlds.Earth;
                    if (route == OscarAction.Travel) route = OscarAction.Home;
                    break;
                case "last planet": case "the last planet": case "previous planet": case "the previous planet":
                case "the last destination": case "the previous destination": case "previous destination":
                case "the last world": case "the previous world": case "where we came from":
                    destination = previous;
                    if (route == OscarAction.Travel) route = OscarAction.Previous;
                    break;
                case "the next sos": case "next sos": case "the sos": case "the distress call": case "the next distress call":
                    destination = nextSos;
                    break;
                case "this planet": case "this world": case "here":
                    destination = current;
                    break;
                case "there": case "it": case "that one": case "that planet": case "that world": case "our destination":
                case "the destination": case "the course": case "the selected destination": case "our target":
                    destination = focus;
                    break;
                case "":
                    // A clipped "take us to..." is not a request for the last topic.
                    if (route == OscarAction.Travel || route == OscarAction.Course)
                        return Invalid("Which destination?");
                    destination = focus;
                    break;
                default:
                    destination = OscarWorlds.SpokenId(phrase);
                    if (destination == null) return Invalid("I can't place that on our chart.");
                    break;
            }
            if (destination != null && OscarWorlds.Find(destination) == null)
                return Invalid("I can't place that on our chart.");
            if (destination == null && (route == OscarAction.Travel || route == OscarAction.Course ||
                (route == OscarAction.Jump && phrase.Length > 0)))
                return Invalid("I need a destination first.");
            return new OscarIntent(route, destination);
        }
        static OscarIntent Turn(string direction, bool bank)
        {
            Strip(ref direction, "to the", "to", "a");
            StripEnd(ref direction, "degrees", "degree");
            bool left;
            if (bank && direction.Length == 0) left = false;
            else if (Strip(ref direction, "left") || StripEnd(ref direction, "to the left", "left")) left = true;
            else if (Strip(ref direction, "right") || StripEnd(ref direction, "to the right", "right")) left = false;
            else return Invalid("Left or right?");
            Strip(ref direction, "by");
            StripEnd(ref direction, "degrees", "degree");
            int angle;
            switch (direction)
            {
                case "": angle = bank ? 30 : 0; break;
                case "fifteen": angle = 15; break;
                case "thirty": angle = 30; break;
                case "forty five": angle = 45; break;
                case "sixty": angle = 60; break;
                case "ninety": angle = 90; break;
                case "one eighty": case "one hundred eighty": case "one hundred and eighty": angle = 180; break;
                default:
                    if (!int.TryParse(direction, NumberStyles.None, CultureInfo.InvariantCulture, out angle) || angle <= 0)
                        return Invalid("I couldn't read that angle.");
                    break;
            }
            if (angle > (bank ? 60 : 180)) return Invalid("That's more than I can turn in one move.");
            if (bank) return new OscarIntent(OscarAction.Bank, amount: left ? -angle : angle);
            return new OscarIntent(left ? OscarAction.TurnLeft : OscarAction.TurnRight, amount: angle);
        }

        static OscarIntent Invalid(string reason) => new OscarIntent(OscarAction.None, error: reason);

        static bool Strip(ref string text, params string[] prefixes)
        {
            foreach (var prefix in prefixes)
            {
                if (text == prefix) { text = ""; return true; }
                if (text.Length > prefix.Length && text[prefix.Length] == ' ' && text.StartsWith(prefix, StringComparison.Ordinal))
                {
                    text = text.Substring(prefix.Length + 1);
                    return true;
                }
            }
            return false;
        }

        static bool StripEnd(ref string text, params string[] endings)
        {
            foreach (var ending in endings)
            {
                int space = text.Length - ending.Length - 1;
                if (space >= 0 && text[space] == ' ' && text.EndsWith(ending, StringComparison.Ordinal))
                {
                    text = text.Substring(0, space);
                    return true;
                }
            }
            return false;
        }

        static bool HasNegative(string text)
        {
            foreach (var token in text.Split(' '))
                switch (token)
                {
                    case "dont": case "not": case "never": case "no": case "cannot":
                    case "cant": case "shouldnt": case "wont": case "wouldnt": case "unless": case "except":
                        return true;
                }
            return false;
        }

        internal static string Normalize(string text)
        {
            var result = new StringBuilder(text.Length);
            bool gap = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToLowerInvariant(text[i]);
                if (c == '\'' || c == '’') continue;
                if (char.IsLetterOrDigit(c) || (c == '-' && i + 1 < text.Length && char.IsDigit(text[i + 1])))
                {
                    if (gap && result.Length > 0) result.Append(' ');
                    gap = false;
                    result.Append(c);
                }
                else gap = true;
            }
            return result.ToString().Replace("s o s", "sos").Replace("auto pilot", "autopilot");
        }
    }
}
