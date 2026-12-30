using System;
using System.Text.Json;
using System.Threading;
using SpaceDragon.Dogfight;

// Only field serialization is a stand-in. The real provider must exchange the
// expected messages over HTTP with the actual Python broker on loopback.
namespace UnityEngine
{
    public static class JsonUtility
    {
        static readonly JsonSerializerOptions Fields = new() { IncludeFields = true };
        public static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Fields);
        public static T FromJson<T>(string value) => JsonSerializer.Deserialize<T>(value, Fields);
    }
}

sealed class OscarTransport : IOscarPilot
{
    public string Snapshot() => "scene=Dogfight velocity=17 mission=explore crew=family extra=discard-me";
    public string Begin(OscarIntent intent, out string line, out bool finished) =>
        throw new InvalidOperationException("Unexpected maneuver");
    public void Abort() => throw new InvalidOperationException("Unexpected cancellation");
    public void Emerge(string id) => throw new InvalidOperationException("Unexpected arrival");

    static void Main(string[] args)
    {
        var director = new OscarDirector(new OscarTransport(), 1);
        foreach (var subject in JsonSerializer.Deserialize<string[]>(System.IO.File.ReadAllText(args[0])))
        {
            var words = "Oscar, " + subject;
            if (!OscarDialogue.Match(words, out var matched, out var fallback) || matched != subject ||
                string.IsNullOrWhiteSpace(fallback) || director.Interpret(words).Action != OscarAction.Talk)
                throw new InvalidOperationException("Unexpected topic mapping for " + subject);
        }
        using var conversation = new OscarConversation(ConvaiConversationProvider.Connect(), 8);
        string last = null;
        float[] pcm = null;
        int hz = 0;
        conversation.Speak = (line, audio, rate) => { last = line; pcm = audio; hz = rate; };

        void Ask(string id, string question, string expected)
        {
            last = null;
            var result = director.Submit(id, director.Interpret(question), false, "local");
            conversation.Tell(result, question);
            while (conversation.Thinking)
            {
                Thread.Sleep(10);
                conversation.Tick(.01f);
            }
            if (last != expected || director.Busy)
                throw new InvalidOperationException("Unexpected response for turn " + id);
            conversation.Tick(12); // Advance the game clock through the cooldown.
        }

        Ask("1", "Are you scared?", "Test reply");
        if (hz != 16000 || pcm == null || pcm.Length != 3 ||
            pcm[0] != -.5f || pcm[1] != 0 || pcm[2] != .5f)
            throw new InvalidOperationException("Wrong PCM rate, length or signed samples");
        Ask("1", "Are you scared?", "Test reply");
        Ask("2", "Are you ready?", "local");
        if (pcm != null) throw new InvalidOperationException("Spoiler audio escaped");
        Ask("3", "Who are you?", "Test reply");
        Ask("4", "Where are we?", "We're near Earth.");
        if (pcm == null || conversation.Voiced != 4) throw new InvalidOperationException("Missing exact voice");
        if (conversation.Requests != 5 || conversation.Fallbacks != 1)
            throw new InvalidOperationException("Unexpected provider counts");
    }
}
