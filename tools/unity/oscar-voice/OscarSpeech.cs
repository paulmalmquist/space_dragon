// Windows .NET Framework only. No microphone API, TCP, files, logging, or secrets.
// The only input is an anonymous pipe from Unity. All samples are mono PCM16LE.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Speech.AudioFormat;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;

internal static class OscarSpeech
{
    const int Rate = 16000, Limit = Rate * 2 * 12;
    static readonly SpeechAudioFormatInfo Format = new SpeechAudioFormatInfo(
        Rate, AudioBitsPerSample.Sixteen, AudioChannel.Mono);
    static SpeechRecognitionEngine ears;
    static SpeechSynthesizer voice;
    static string oscar, tester;

    static void Voice()
    {
        voice = new SpeechSynthesizer();
        var english = voice.GetInstalledVoices().Where(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == "en")
            .Select(v => v.VoiceInfo).ToList();
        if (english.Count == 0) throw new InvalidOperationException();
        oscar = (english.FirstOrDefault(v => v.Gender == VoiceGender.Male) ?? english[0]).Name;
        tester = (english.FirstOrDefault(v => v.Name != oscar) ?? english[0]).Name;
    }

    static void Ears()
    {
        var installed = SpeechRecognitionEngine.InstalledRecognizers();
        var language = installed.FirstOrDefault(r => r.Culture.Name == "en-US")
            ?? installed.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "en");
        if (language == null) throw new InvalidOperationException();
        ears = new SpeechRecognitionEngine(language);
        // Shared cockpit and synthetic checks should not train the user's profile.
        // This setting lasts for this recognizer instance only.
        try { ears.UpdateRecognizerSetting("AdaptationOn", 0); }
        catch (ArgumentException) { }
        ears.InitialSilenceTimeout = TimeSpan.FromSeconds(3.5);
        ears.BabbleTimeout = TimeSpan.FromSeconds(6);
        ears.EndSilenceTimeout = TimeSpan.FromMilliseconds(480);
        ears.EndSilenceTimeoutAmbiguous = TimeSpan.FromMilliseconds(650);

        var destination = new Choices("Market Moon", "the Market Moon", "the market", "Market", "Hatchery",
            "the hatchery", "Climbing Spires", "the climbing spires", "the spires", "Forge Ring", "the forge ring",
            "the forge", "Viera", "Earth", "home", "there", "the next S O S", "the next SOS", "the last planet",
            "the mission objective", "the previous destination", "the selected target", "that landmark");
        var route = new GrammarBuilder { Culture = language.Culture };
        route.Append(new Choices("take us to", "take me to", "go to", "fly us to", "fly me to", "head to",
            "fly towards", "fly toward", "how far is", "tell me about", "describe", "set a course for",
            "set course for", "set course to", "plot a course to", "jump to", "travel to", "go back to"));
        route.Append(destination);
        var command = new Choices("take off", "land", "land here", "hover", "accelerate", "speed up", "slow down",
            "stop", "turn left", "turn right", "climb", "dive", "bank right", "bank left", "bank",
            "do a barrel roll", "do a roll", "roll left", "roll right", "barrel roll", "perform a barrel roll",
            "can you do a barrel roll", "how do you do a barrel roll", "do a loop", "perform a loop", "loop",
            "boost", "fly upside down", "level out", "follow that target", "follow the target", "follow my target",
            "follow the selected target", "evade", "evade incoming threats", "engage autopilot", "disengage autopilot",
            "manual control", "return manual control", "let me fly", "I've got it", "I have control", "list destinations",
            "list available destinations", "where can we go", "what planet are we on", "where are we", "where are we going",
            "how far away is it", "which planet needs our help", "take us there", "actually let's go home", "go home",
            "return home", "take us home", "take me home", "go back", "enter orbit", "exit orbit", "leave orbit",
            "enter hyperspace", "jump", "cancel jump", "cancel the jump", "cancel that", "cancel", "never mind", "wait",
            "report damage", "damage report", "report available repairs", "what can we repair", "repair", "repair the hull",
            "repair the engines", "repair shields", "repair weapons", "report nearby threats", "what's nearby", "scan",
            "scan that", "scan the target", "identify target", "identify the selected target", "identify that target",
            "mission status", "report mission status", "what is our mission", "explain available abilities", "what can you do",
            "can you get us out of here");
        command.Add(route);
        // Keep the literal question and its optional wake word. Free dictation can
        // spell the name "Oskar" and fail the hands-free wake check. Topic selection
        // and flight authority belong to the game, never to this grammar.
        var questions = new Choices(
            "who are you", "tell me about yourself", "what are you", "are you alive", "are you a dragon",
            "are you a machine", "what is your name", "what's your name", "how old are you",
            "how are you", "are you okay", "how do you feel", "how are you feeling", "are you ready",
            "do you get lonely",
            "what do you like", "what do you love", "what makes you happy", "what is your favorite thing",
            "what's your favorite thing", "what is your favorite color", "what's your favorite color",
            "what is your favorite planet", "what's your favorite planet", "what do you do for fun",
            "are you scared", "are you afraid", "what are you afraid of", "what scares you",
            "do you ever get scared", "what makes you nervous",
            "what do you remember", "what is your earliest memory", "what's your earliest memory",
            "what is your first memory", "what's your first memory", "do you remember us", "do you remember Earth",
            "do you remember your first flight",
            "where are you from", "where did you come from", "who made you", "who built you", "tell me your story",
            "tell me about your past",
            "tell me about your wings", "how do your wings work", "can you feel your wings",
            "do your wings get tired",
            "do you like the stars", "what do you see in the stars", "tell me about the stars",
            "what do the stars look like to you",
            "do you like flying", "do you love flying", "what does flying feel like", "what is it like to fly",
            "what's it like to fly", "how does it feel to fly", "what is your favorite part of flying",
            "what's your favorite part of flying",
            "what do you think of our family", "do you like our family", "do you love us", "are we your family",
            "what does family mean to you", "tell me about our family",
            "why", "why is that", "tell me more", "go on", "what do you mean", "what else", "and then",
            "what happened next", "can you explain", "really",
            "hello");
        var conversation = new GrammarBuilder { Culture = language.Culture };
        conversation.Append("Oscar", 0, 1);
        conversation.Append(questions);
        ears.LoadGrammar(new Grammar(conversation) { Name = "questions", Priority = 1 });

        // Retain the whole negation, even on a system without open dictation.
        // The local intent parser must see "don't roll", never just "roll".
        var negative = new GrammarBuilder { Culture = language.Culture };
        negative.Append("Oscar", 0, 1);
        negative.Append(new Choices("don't", "do not", "no don't", "never", "we should never", "please don't"));
        var blocked = new Choices("roll", "launch", "move");
        var operation = new GrammarBuilder { Culture = language.Culture };
        operation.Append(command);
        blocked.Add(operation);
        negative.Append(blocked);
        ears.LoadGrammar(new Grammar(negative) { Name = "negated", Priority = 1 });

        var grammar = new GrammarBuilder { Culture = language.Culture };
        grammar.Append("Oscar", 0, 1);
        grammar.Append(command);
        ears.LoadGrammar(new Grammar(grammar) { Name = "cockpit" });
        // Leave open questions available, rather than forcing everything to the nearest command.
        try { ears.LoadGrammar(new DictationGrammar { Name = "free" }); }
        catch (InvalidOperationException) { }
    }

    static byte[] Render(string text, bool fixture)
    {
        if (voice == null || text.Length > 500 || text.Length == 0) return new byte[0];
        using (var memory = new MemoryStream())
        {
            voice.SelectVoice(fixture ? tester : oscar);
            voice.Rate = fixture ? 0 : 1;
            voice.SetOutputToAudioStream(memory, Format);
            try { voice.Speak(text); }
            finally { voice.SetOutputToNull(); }
            return memory.ToArray();
        }
    }

    static void Transcribe(string id, byte[] samples)
    {
        if (ears == null || samples.Length < 3200 || samples.Length > Limit || samples.Length % 2 != 0)
        { Reply("NO", id, ""); return; }
        // A low, deterministic floor lets SAPI calibrate before the first syllable
        // even when the incoming buffer starts with speech. Only the local input
        // stream sees this pre-roll. User samples and playback are unmodified.
        const int leadBytes = Rate * 4 / 5, tailBytes = Rate * 3 / 2;
        using (var memory = new MemoryStream(samples.Length + leadBytes + tailBytes + Rate/4))
        {
            memory.Position = Rate/4;
            for (int i = 0; i < leadBytes; i += 2)
            {
                int n = (int)(130 * Math.Sin(i * .026));
                memory.WriteByte((byte)n);
                memory.WriteByte((byte)(n >> 8));
            }
            memory.Write(samples, 0, samples.Length);
            memory.SetLength(memory.Position + tailBytes);
            memory.Position = 0;
            ears.SetInputToAudioStream(memory, Format);
            RecognitionResult heard;
            try { heard = ears.Recognize(); }
            finally { ears.SetInputToNull(); }
            if (heard == null || heard.Confidence < .30f || heard.Text.Length > 400)
            { Reply("NO", id, ""); return; }
            Reply("HEARD", id, Convert.ToBase64String(Encoding.UTF8.GetBytes(heard.Text)));
        }
    }

    static void Reply(string op, string id, string body)
    {
        Console.WriteLine(op + " " + id + " " + body);
        Console.Out.Flush();
    }

    static int Main()
    {
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected) return 2;
        try
        {
            try { Voice(); } catch { if (voice != null) voice.Dispose(); voice = null; }
            try { Ears(); } catch { if (ears != null) ears.Dispose(); ears = null; }
            Reply("READY", "0", (ears != null ? "R" : "-") + (voice != null ? "V" : "-"));
            string line;
            while ((line = Console.ReadLine()) != null)
            {
                if (line == "QUIT") break;
                if (line.Length > 520000) continue;
                var p = line.Split(' ');
                int id;
                if (p.Length != 3 || !Int32.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out id)) continue;
                try
                {
                    var payload = Convert.FromBase64String(p[2]);
                    if (p[0] == "MIC") Transcribe(p[1], payload);
                    else if ((p[0] == "SAY" || p[0] == "TEST") && payload.Length <= 2000)
                    {
                        byte[] pcm = Render(Encoding.UTF8.GetString(payload), p[0] == "TEST");
                        Reply(pcm.Length == 0 ? "NO" : p[0] == "TEST" ? "TEST" : "PCM", p[1], Convert.ToBase64String(pcm));
                    }
                    else Reply("NO", p[1], "");
                }
                catch { Reply("NO", p[1], ""); }
            }
            return 0;
        }
        finally
        {
            if (voice != null) voice.Dispose();
            if (ears != null) ears.Dispose();
        }
    }
}
