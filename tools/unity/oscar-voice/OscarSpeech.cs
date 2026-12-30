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
            "are you scared", "what are you afraid of", "are you okay", "can you get us out of here", "who are you", "hello");
        command.Add(route);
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
        // Include a little trailing silence when a key is released on the last consonant.
        using (var memory = new MemoryStream(samples.Length + Rate * 2))
        {
            memory.Position = Rate / 4;
            memory.Write(samples, 0, samples.Length);
            memory.SetLength(memory.Position + Rate * 3 / 2);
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
