using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpaceDragon.Dogfight
{
    public enum OscarPhase { Idle, Flying, Aligning, Charging, Transit, Arrival }
    public enum OscarOutcome { Rejected, Started, Completed, Interrupted, Failed }

    public sealed class OscarResult
    {
        public readonly string Id, Reason, Line, State;
        public readonly OscarIntent Request;
        public readonly OscarOutcome Outcome;
        public readonly OscarPhase Phase;
        public bool Accepted => Outcome != OscarOutcome.Rejected;
        public bool Complete => Outcome == OscarOutcome.Completed;
        public OscarResult(string id, OscarIntent request, OscarOutcome outcome, OscarPhase phase,
            string line, string state)
        {
            Id = id; Request = request; Outcome = outcome; Phase = phase; Line = line; State = state;
            if (!Accepted || outcome == OscarOutcome.Failed || outcome == OscarOutcome.Interrupted) Reason = line;
        }
    }

    // This channel has no access to the pilot or to the original utterance.
    public interface ICharacterConversationProvider : IDisposable
    {
        void Begin(OscarResult result, string topic);
        bool Poll(out string reply, out float[] audio, out int rate);
        void Cancel();
    }

    // Optional capability for speaking an already validated gameplay result.
    // Providers that lack it receive only selected fictional questions.
    public interface IOscarLineProvider : ICharacterConversationProvider
    {
        bool CanVoice(OscarResult result);
    }

    // The optional SDK bridge lives outside the gameplay assembly. Installations
    // without the package leave this factory empty and retain offline flight.
    public static class OscarProviderRegistry
    {
        public static Func<ICharacterConversationProvider> PrivateSdk;
    }

    public sealed class LocalConversationFallback : ICharacterConversationProvider
    {
        string pending;
        public void Begin(OscarResult result, string topic) => pending = result.Line;
        public bool Poll(out string reply, out float[] audio, out int rate)
        {
            reply = pending; pending = null; audio = null; rate = 0; return reply != null;
        }
        public void Cancel() => pending = null;
        public void Dispose() => Cancel();
    }

    public sealed class OscarConversation : IDisposable
    {
        readonly ICharacterConversationProvider provider;
        readonly float timeout;
        readonly int limit;
        float elapsed, cooldown;
        public int Requests { get; private set; }
        public int Fallbacks { get; private set; }
        public int Voiced { get; private set; }
        public bool LastWasRemoteVoice { get; private set; }
        public bool HasLineVoice => provider is IOscarLineProvider && Requests < limit && cooldown <= 0;
        public bool Thinking => waiting != null;
        OscarResult waiting;
        public Action<string,float[],int> Speak;
        public OscarConversation(ICharacterConversationProvider provider, float timeout = 6, int limit = 24)
        {
            this.provider = provider; this.timeout = timeout; this.limit = limit;
        }

        public void Tell(OscarResult result, string topic)
        {
            Cancel();
            LastWasRemoteVoice = false;
            bool question = result.Complete && result.Request.Action == OscarAction.Talk && topic != null;
            bool line = result.Accepted && result.Request.Action != OscarAction.Talk &&
                (result.Complete || result.Outcome == OscarOutcome.Started) &&
                provider is IOscarLineProvider voice && voice.CanVoice(result);
            // Flight never waits for speech. The caller has already displayed the result.
            if (provider == null || !(question || line) || cooldown > 0 || Requests >= limit)
            {
                Speak?.Invoke(result.Line, null, 0);
                return;
            }
            waiting = result; elapsed = 0; cooldown = 2; Requests++;
            try { provider.Begin(result, question ? topic : null); }
            catch (Exception) { Offline(); }
        }
        public void Tick(float dt)
        {
            cooldown -= dt;
            if (!Thinking) return;
            elapsed += dt;
            if (elapsed >= timeout) { Offline(); return; }
            try
            {
                if (!provider.Poll(out string text, out var audio, out int rate)) return;
                if (string.IsNullOrWhiteSpace(text) || (waiting.Request.Action != OscarAction.Talk &&
                    (text != waiting.Line || audio == null || audio.Length == 0))) { Offline(); return; }
                LastWasRemoteVoice = audio != null && audio.Length > 0;
                if (LastWasRemoteVoice) Voiced++;
                waiting = null;
                Speak?.Invoke(text, audio, rate);
            }
            catch (Exception) { if (Thinking) Offline(); }
        }
        void Offline()
        {
            string line = waiting.Line;
            Cancel(); Fallbacks++; cooldown = 10;
            Speak?.Invoke(line, null, 0);
        }
        public void Cancel() { if (Thinking) { waiting = null; provider.Cancel(); } }
        public void Dispose() { Cancel(); provider?.Dispose(); }
    }

    // A fictional flight log, never the authority for progression. No text or account data.
    public sealed class OscarMemory
    {
        public string Current = OscarWorlds.Earth, Previous;
        public int Seen = 1;
        public void Arrive(string id)
        {
            var world = OscarWorlds.Find(id);
            if (world == null || Current == id) return;
            Previous = Current; Current = id; Seen |= 1 << world.Index;
        }
        public string Encode() => Current + "|" + Previous + "|" + Seen;
        public static OscarMemory Load(string data, int available)
        {
            var parts = (data ?? "").Split('|');
            var m = new OscarMemory();
            if (parts.Length != 3 || !int.TryParse(parts[2], out int seen)) return m;
            var world = OscarWorlds.Find(parts[0]); var last = OscarWorlds.Find(parts[1]);
            if (world == null || world.Index > available) return m;
            m.Current = world.Id;
            if (last != null && last.Index <= available && last != world) m.Previous = last.Id;
            m.Seen = 1 | (1 << world.Index) | (seen & ((1 << (available + 1)) - 1));
            return m;
        }
    }

    public interface IOscarPilot
    {
        string Snapshot();
        // null is successful validation. A synchronous report sets finished.
        string Begin(OscarIntent intent, out string line, out bool finished);
        void Abort();
        void Emerge(string id);
    }

    public sealed class OscarDirector
    {
        readonly IOscarPilot pilot;
        readonly int unlocked;
        readonly Dictionary<string,OscarResult> results = new Dictionary<string,OscarResult>();
        readonly Queue<string> order = new Queue<string>();
        public readonly OscarMemory Memory;
        public string Course { get; private set; }
        public string Focus { get; private set; }
        public string Next => unlocked > 0 && Memory.Current != OscarWorlds.Market ? OscarWorlds.Market : null;
        public OscarPhase Phase { get; private set; }
        public bool Busy => Phase != OscarPhase.Idle;
        public OscarIntent Active { get; private set; }
        public OscarResult Last { get; private set; }
        public OscarAction LastManeuver { get; private set; }
        public Action<OscarResult> Changed;
        public int Accepted { get; private set; }
        public int Completed { get; private set; }
        public float Clock { get; private set; }
        public const float ChargeTime = 2.2f, TransitTime = 4.2f, ArrivalTime = 2.4f;
        string running;
        public OscarDirector(IOscarPilot pilot, int unlocked, OscarMemory memory = null)
        {
            this.pilot = pilot; this.unlocked = Math.Max(0,Math.Min(unlocked,OscarWorlds.All.Length-1));
            Memory = memory ?? new OscarMemory();
        }
        public OscarIntent Interpret(string text) => OscarIntent.Parse(text, Memory.Current, Memory.Previous, Focus ?? Course, Next);
        public static bool IsTravel(OscarAction a) => a == OscarAction.Travel || a == OscarAction.Home ||
            a == OscarAction.Previous || a == OscarAction.Jump;

        OscarResult Record(string id, OscarIntent command, OscarOutcome outcome, string line)
        {
            if (!results.ContainsKey(id))
            {
                if (order.Count >= 128) results.Remove(order.Dequeue());
                order.Enqueue(id);
                if (outcome != OscarOutcome.Rejected) Accepted++;
            }
            if (outcome == OscarOutcome.Completed) Completed++;
            var result = new OscarResult(id, command, outcome, Phase, line,
                "place=" + Memory.Current + " course=" + (Course ?? "none") + " phase=" + Phase +
                " last=" + LastManeuver + " seen=" + Memory.Seen + " " + pilot.Snapshot());
            results[id] = Last = result; Changed?.Invoke(result); return result;
        }
        public OscarResult Submit(string id, OscarIntent cmd, bool combat, string chat = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException(nameof(id));
            if (results.TryGetValue(id, out var existing)) return existing;
            var a = cmd.Action;
            OscarResult No(string why) => Record(id, cmd, OscarOutcome.Rejected, why);
            OscarResult Done(string say) => Record(id, cmd, OscarOutcome.Completed, say);
            if (a == OscarAction.None || cmd.Error != null || !Enum.IsDefined(typeof(OscarAction),a) ||
                float.IsNaN(cmd.Amount) || float.IsInfinity(cmd.Amount) || Math.Abs(cmd.Amount)>360)
                return No(cmd.Error ?? "I didn't get that. Try a shorter call.");
            var dest = a == OscarAction.Home ? OscarWorlds.Earth : a == OscarAction.Previous ? Memory.Previous :
                a == OscarAction.Jump ? cmd.Destination ?? Course : cmd.Destination;
            var world = OscarWorlds.Find(dest);
            if (dest != null && (world == null || world.Index > unlocked)) return No("I don't have a clear signal for that route yet.");
            if (cmd.Explain) return Done(a == OscarAction.BarrelRoll ? "I tuck my wings and roll around our line of flight. Tap Q or E." :
                IsTravel(a) ? "Pick a clear route. I line up, charge the rings and fold through." :
                "Ask me to " + a.ToString().ToLowerInvariant() + " when the way is clear. You can take the controls at any time.");
            if (a == OscarAction.Cancel || a == OscarAction.CancelJump || a == OscarAction.Manual)
            {
                if (a == OscarAction.CancelJump && !IsTravel(Active.Action) && Course == null) return No("No jump pending.");
                Interrupt("Called off."); Course = Focus = null;
                return Done("You have the helm.");
            }
            if (a == OscarAction.Talk) return Done(chat ?? "I'm here. What is it?");
            if (a == OscarAction.Location) return Done("We're near " + OscarWorlds.Find(Memory.Current).Name + ".");
            if (a == OscarAction.NextSos)
            {
                if (Next == null) return No("No new distress signal yet.");
                Focus = Next; return Done("The signal's coming from " + OscarWorlds.Find(Next).Name + ".");
            }
            if (a == OscarAction.ListDestinations)
            {
                var names = new List<string>();
                foreach (var w in OscarWorlds.All) if (w.Index <= unlocked) names.Add(w.Name);
                return Done("I can plot " + string.Join(", ", names) + ".");
            }
            if (a == OscarAction.Heading) return Done(Course == null ? "We haven't set a course." : "We're pointed for " + OscarWorlds.Find(Course).Name + ".");
            if (a == OscarAction.Describe)
            {
                if (world == null) return No("Which world?");
                Focus = dest; return Done(world.Name + ". " + world.Summary);
            }
            if (a == OscarAction.Stop && Busy) Interrupt("Braking.");
            if (Busy && a != OscarAction.Damage && a != OscarAction.Threats && a != OscarAction.Mission &&
                a != OscarAction.Abilities && a != OscarAction.Repairs && a != OscarAction.Distance && a != OscarAction.Identify)
                return No("I'm mid-maneuver. Say cancel first.");
            if (IsTravel(a) || a == OscarAction.Course)
            {
                if (world == null) return No("I need a destination first.");
                if (dest == Memory.Current) return No("We're already there.");
                if (a == OscarAction.Course) { Focus = Course = dest; return Done(world.Name + ". Course plotted."); }
                if (combat) return No("We're under fire. Clear the sky before we fold.");
                cmd = new OscarIntent(a, dest);
            }
            string error = pilot.Begin(cmd, out string line, out bool finished);
            if (error != null) return No(error);
            if (finished) return Done(line);
            running = id; Active = cmd; Clock = 0;
            Phase = IsTravel(a) ? OscarPhase.Aligning : OscarPhase.Flying;
            if (IsTravel(a)) Course = Focus = dest;
            return Record(id, cmd, OscarOutcome.Started, line);
        }
        public void Step(float dt, bool aligned, bool combat)
        {
            if (!Busy || dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            Clock += dt;
            if (Phase == OscarPhase.Flying) return;
            if (combat && Phase != OscarPhase.Arrival) { Interrupt("The sky's no longer clear."); return; }
            if (Phase == OscarPhase.Aligning && Clock > 10) { Interrupt("I couldn't align the rings."); return; }
            if (Phase == OscarPhase.Aligning && aligned) Phase = OscarPhase.Charging;
            else if (Phase == OscarPhase.Charging && Clock >= ChargeTime) Phase = OscarPhase.Transit;
            else if (Phase == OscarPhase.Transit && Clock >= TransitTime)
            {
                Phase = OscarPhase.Arrival;
                Memory.Arrive(Course); pilot.Emerge(Course);
            }
            else if (Phase == OscarPhase.Arrival && Clock >= ArrivalTime)
            {
                string name = OscarWorlds.Find(Memory.Current).Name;
                Course = null; Finish(name + ". We're clear. The helm is yours."); return;
            }
            else return;
            Clock = 0;
        }
        public void Finish(string line, bool failed = false)
        {
            if (!Busy) return;
            var done = Active; Active = default; Phase = OscarPhase.Idle;
            if (!failed) LastManeuver = done.Action;
            Record(running, done, failed ? OscarOutcome.Failed : OscarOutcome.Completed, line);
        }
        public void Interrupt(string why)
        {
            if (!Busy) return;
            var old = Active; pilot.Abort(); Active = default; Phase = OscarPhase.Idle;
            if (IsTravel(old.Action)) Course = Focus = null;
            Record(running,old,OscarOutcome.Interrupted,why);
        }
    }
}
