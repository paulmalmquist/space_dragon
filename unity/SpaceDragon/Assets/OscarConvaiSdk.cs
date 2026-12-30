#if UNITY_STANDALONE_WIN && SD_CONVAI_SDK
using System;
using Convai.Domain.Models;
using Convai.Runtime.Components;
using Convai.Runtime.Facades;
using Convai.Runtime.Room;
using SpaceDragon.Dogfight;
using UnityEngine;

// Compiled in Assembly-CSharp after a successful, opt-in SDK installation.
// This provider never registers SDK actions, scene bindings or a microphone.
// A single conversation owns its room and cannot dispatch a flight command.
public sealed class OscarConvaiSdk : MonoBehaviour, ICharacterConversationProvider
{
    [SerializeField] ConvaiManager manager;
    [SerializeField] ConvaiCharacter oscar;
    IDisposable listener;
    bool busy, failed, connected, closed;
    string reply;
    int generation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        OscarProviderRegistry.PrivateSdk = () =>
        {
            var template = Resources.Load<OscarConvaiSdk>("OscarConvaiLink");
            if (!template || !template.manager || !template.oscar) return null;
            return Instantiate(template);
        };
    }

    public async void Begin(OscarResult result, string topic)
    {
        if (closed || busy || !result.Complete || result.Request.Action != OscarAction.Talk || topic == null)
            throw new InvalidOperationException();
        int token = ++generation;
        busy = true; failed = false; reply = null;
        try
        {
            if (!connected)
            {
                var room = manager.GetComponent<ConvaiRoomManager>();
                var options = new RoomSessionConnectOptions { TurnTaking = room.EffectiveTurnTakingOptions };
                options.TurnTaking.LocalAudioPolicy.AllowMicrophone = false;
                await manager.ConnectAsync(options).AsTask();
                if (closed || token != generation) return;
                manager.Audio.SetMicrophoneAllowed(false);
                manager.SetTtsEnabled(false);
                if (!manager.TryGetTranscripts(out ConvaiTranscripts feed)) throw new InvalidOperationException();
                listener = feed.SubscribeFinalized(FinalText,new TranscriptSubscriptionOptions
                    { SpeakerType=TranscriptSpeakerType.Character });
                oscar.OnTurnCompleted += End;
                connected = true;
            }
            string line = "[Fictional flight. " + result.State + "] " + topic;
            if (manager.Audio.IsMicrophoneAllowed || !manager.Player.TrySendTextMessage(line,out _)) failed = true;
        }
        catch (Exception) { if (token == generation) failed = true; }
    }
    void FinalText(TranscriptChange change)
    {
        if (busy && !closed) reply = change.Entry.Text;
    }
    void End(bool interrupted)
    {
        if (!busy) return;
        failed |= interrupted || string.IsNullOrWhiteSpace(reply);
        busy = false;
    }
    public bool Poll(out string line, out float[] samples, out int rate)
    {
        line=null; samples=null; rate=0;
        if (busy && !failed) return false;
        busy = false;
        if (!failed && reply != null && reply.Length <= 460)
        {
            // High-safety chat topics need no off-world story information.
            foreach (var world in OscarWorlds.All)
                if (world.Index > 0 && reply.IndexOf(world.Name,StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            line=reply;
        }
        return true;
    }
    public void Cancel()
    {
        if (!busy) return;
        generation++; busy=false; reply=null;
        // Retire the room so a late transcript never becomes the next reply.
        if (connected && manager) _ = manager.InterruptBot();
        Dispose();
    }
    public void Dispose()
    {
        if (closed) return;
        closed=true; generation++;
        listener?.Dispose();
        if (oscar) oscar.OnTurnCompleted -= End;
        if (this) Destroy(gameObject);
    }
}
#endif
