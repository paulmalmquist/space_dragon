#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SpaceDragon.Dogfight
{
    // Adult workstation transport. The API key and character session stay in
    // the separate broker. A turn cannot call back into Unity or select a method.
    public sealed class ConvaiConversationProvider : IOscarLineProvider
    {
        [Serializable] class Turn { public string id,action,state,result,subject; }
        [Serializable] class Reply { public string id,text,pcm,action; public int rate; public float seconds; }
        readonly HttpClient client;
        readonly string session = Guid.NewGuid().ToString("N");
        Task<string> task;
        CancellationTokenSource interrupt;
        string pending;
        public float AudioSeconds { get; private set; }
        public static ConvaiConversationProvider Connect()
        {
            string value = Environment.GetEnvironmentVariable("OSCAR_LOCAL_TOKEN");
            if (value == null || value.Length < 32 || value.Length > 128) return null;
            try { return new ConvaiConversationProvider(value); }
            catch (Exception) { return null; }
        }

        ConvaiConversationProvider(string token)
        {
            client = new HttpClient(new HttpClientHandler { AllowAutoRedirect=false, UseProxy=false, UseCookies=false })
                { Timeout=TimeSpan.FromSeconds(9), MaxResponseContentBufferSize=3200000 };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",token);
        }

        public bool CanVoice(OscarResult result)
        {
            var command = result.Request;
            if (command.Explain) return command.Action == OscarAction.BarrelRoll || OscarDirector.IsTravel(command.Action);
            if (result.Outcome == OscarOutcome.Started)
                return OscarDirector.IsTravel(command.Action) || command.Action == OscarAction.Follow ||
                    command.Action == OscarAction.Autopilot;
            if (!result.Complete) return false;
            switch (command.Action)
            {
                case OscarAction.None: case OscarAction.Talk: case OscarAction.ListDestinations:
                case OscarAction.Describe: case OscarAction.Scan: case OscarAction.Identify:
                case OscarAction.NextSos: return false;
                default: return true;
            }
        }

        public void Begin(OscarResult result,string topic)
        {
            Cancel();
            bool talk = result.Request.Action == OscarAction.Talk;
            if (talk ? !result.Complete || topic == null : !CanVoice(result))
                throw new InvalidOperationException();
            interrupt = new CancellationTokenSource();
            // Departure and arrival share the same order but are distinct utterances.
            pending = session + "-" + result.Id + "-" + result.Outcome;
            string json = JsonUtility.ToJson(new Turn { id=pending,action=talk ? "Talk" : "Speak",
                state=result.State,result=talk ? "" : result.Line,subject=talk ? topic : "" });
            task = Request(json,interrupt.Token);
        }
        async Task<string> Request(string json,CancellationToken cancel)
        {
            try
            {
                using (var body = new StringContent(json,Encoding.UTF8,"application/json"))
                using (var r = await client.PostAsync("http://127.0.0.1:47657/turn",body,cancel).ConfigureAwait(false))
                {
                    if (!r.IsSuccessStatusCode || cancel.IsCancellationRequested) return null;
                    return await r.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
            catch (Exception) { return null; }
        }
        public bool Poll(out string line,out float[] samples,out int rate)
        {
            samples=null; line=null; rate=0;
            if (task == null || !task.IsCompleted) return false;
            string body=task.Result; task=null;
            if (string.IsNullOrEmpty(body)) return true;
            var r = JsonUtility.FromJson<Reply>(body);
            if (r == null || r.id != pending || !string.IsNullOrEmpty(r.action) ||
                string.IsNullOrWhiteSpace(r.text) || r.text.Length>460) return true;
            if (!string.IsNullOrEmpty(r.pcm))
            {
                byte[] bytes=Convert.FromBase64String(r.pcm);
                if (r.rate<8000 || r.rate>48000 || bytes.Length>r.rate*2*22 || bytes.Length%2!=0) return true;
                samples=new float[bytes.Length/2]; rate=r.rate;
                for (int i=0;i<samples.Length;i++) samples[i]=(short)(bytes[2*i] | bytes[2*i+1]<<8)/32768f;
                AudioSeconds += samples.Length/(float)rate;
            }
            line=r.text; return true;
        }
        public void Cancel()
        {
            interrupt?.Cancel(); interrupt?.Dispose(); interrupt=null; task=null; pending=null;
        }
        public void Dispose() { Cancel(); client.Dispose(); }
    }
}
#endif
