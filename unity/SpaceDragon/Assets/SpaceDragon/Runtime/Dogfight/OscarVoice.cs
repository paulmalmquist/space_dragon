using System;
using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;
#endif

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// Push-to-talk is explicit. Samples stay in RAM. Only a recognized sentence is
    /// returned to the conversation layer. The separate helper uses Windows desktop
    /// speech, never a network recognizer. Non-Windows players retain the text UI.
    /// </summary>
    public sealed class OscarVoice : IDisposable
    {
        public Action<string> Recognized;
        public Action<float[], int> Playback, TestPlayback;
        public string Status { get; private set; } = "Text only";
        public bool Ready { get; private set; }
        public bool Listening { get; private set; }
        public bool Speaking { get; private set; }
        public bool Recognizing { get; private set; }
        public bool Busy => Speaking || Listening || Recognizing;
        public float Level { get; private set; }
        public string[] Devices { get; private set; } = new[] { "Windows default" };
        float volume = .92f;
        bool muted, handsFree;
        int device;
        public float Volume
        {
            get => volume;
            set { volume = Mathf.Clamp01(value); ApplyVolume(); }
        }
        public bool Muted
        {
            get => muted;
            set { if (value) { handsFree = false; CancelInput(); } muted = value; }
        }
        public bool HandsFree
        {
            get => handsFree;
            set { if (!value && handsFree) CancelInput(); handsFree = value && !muted; }
        }
        public int Device
        {
            get => device;
            set
            {
                int next = Mathf.Clamp(value, 0, Devices.Length - 1);
                if (next == device) return;
                CancelInput();
                device = next;
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        const int Rate = 16000, Block = 320, MaxSamples = Rate * 10;
        readonly AudioSource speaker;
        readonly GameObject emitter;
        readonly short[] buffer = new short[MaxSamples];
        readonly ConcurrentQueue<string> replies = new ConcurrentQueue<string>();
        readonly BlockingCollection<string> jobs = new BlockingCollection<string>(4);
        Process helper;
        AudioClip input, utterance, localPool;
        readonly float[] tail = new float[Rate/5];
        float[] slice;
        short[] test;
        string selected;
        int serial, cursor, written, voiced, quiet;
        bool disposed, hasVoice, hasRecognizer, automatic, pendingTest;
        float deadline, started, playTime, nextMic;

        public OscarVoice(GameObject host)
        {
            emitter = new GameObject("Oscar • voice");
            emitter.transform.SetParent(host.transform, false);
            speaker = emitter.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.volume = volume;
            speaker.priority = 10;
            speaker.spatialBlend = .28f;
            speaker.spread = 145;
            speaker.dopplerLevel = 0;
            speaker.minDistance = 3;
            speaker.maxDistance = 15;
            var devices = Microphone.devices;
            Devices = new string[devices.Length + 1];
            Devices[0] = "Windows default";
            Array.Copy(devices, 0, Devices, 1, devices.Length);
            Connect();
        }

        void ApplyVolume() { if (speaker) speaker.volume = volume; }

        void Connect()
        {
            string directory = Path.GetDirectoryName(Application.dataPath);
#if UNITY_EDITOR_WIN
            directory = Path.GetFullPath(Path.Combine(directory, "../../artifacts/oscar/voice"));
#endif
            string path = Path.Combine(directory, "OscarSpeech.exe");
            if (!File.Exists(path)) { Status = "Voice helper missing · type to Oscar"; return; }
            Status = "Warming local voice";
            deadline = Time.realtimeSinceStartup + 12;
            var info = new ProcessStartInfo(path) {
                UseShellExecute = false, CreateNoWindow = true,
                WorkingDirectory = directory, RedirectStandardInput = true, RedirectStandardOutput = true
            };
            // No keys, proxy details or cloud configuration belong in this process.
            info.EnvironmentVariables.Clear();
            foreach (var name in new[] { "SystemRoot", "WINDIR", "TEMP", "TMP", "USERPROFILE", "LOCALAPPDATA", "APPDATA", "ProgramData", "ProgramFiles", "CommonProgramFiles" })
            {
                string value = Environment.GetEnvironmentVariable(name);
                if (!string.IsNullOrEmpty(value)) info.EnvironmentVariables[name] = value;
            }
            try
            {
                helper = Process.Start(info);
                new Thread(ReadReplies) { IsBackground = true, Name = "Oscar local speech in" }.Start();
                new Thread(WriteJobs) { IsBackground = true, Name = "Oscar local speech out" }.Start();
            }
            catch (Exception) { Unavailable(); }
        }

        void ReadReplies()
        {
            try
            {
                string line;
                while ((line = helper.StandardOutput.ReadLine()) != null)
                    if (line.Length <= 2200000) replies.Enqueue(line);
            }
            catch (Exception) { }
            finally { replies.Enqueue("OFF"); }
        }

        void WriteJobs()
        {
            try
            {
                foreach (var line in jobs.GetConsumingEnumerable())
                {
                    helper.StandardInput.WriteLine(line);
                    helper.StandardInput.Flush();
                }
                helper.StandardInput.Close();
            }
            catch (Exception) { replies.Enqueue("OFF"); }
        }

        void Unavailable()
        {
            Interrupt();
            Ready = hasRecognizer = hasVoice = false;
            handsFree = false;
            Status = "Voice unavailable · type to Oscar";
            deadline = 0;
            jobs.CompleteAdding();
        }

        bool Request(string kind, byte[] data)
        {
            if (disposed || jobs.IsAddingCompleted || !jobs.TryAdd(kind + " " + (++serial) + " " + Convert.ToBase64String(data)))
                return false;
            deadline = Time.realtimeSinceStartup + 12;
            return true;
        }

        public void Say(string line)
        {
            if (disposed || !hasVoice || string.IsNullOrWhiteSpace(line)) return;
            Interrupt();
            if (line.Length > 500) line = line.Substring(0, 500);
            Speaking = Request("SAY", Encoding.UTF8.GetBytes(line));
            if (Speaking) Status = "Preparing voice";
        }

        public void Interrupt()
        {
            ++serial;
            CancelInput();
            EndSound();
            if (hasVoice || hasRecognizer) { deadline = 0; Status = "Local voice"; }
        }

        void EndSound()
        {
            if (speaker) { speaker.Stop(); speaker.clip = null; }
            if (utterance && utterance != localPool) UnityEngine.Object.Destroy(utterance);
            test = null;
            playTime = 0;
            Level = 0;
            Speaking = pendingTest = false;
        }

        void CancelInput()
        {
            if (Recognizing || pendingTest)
            {
                ++serial;
                Recognizing = false;
                deadline = 0;
                if (pendingTest) EndSound();
            }
            if (input)
            {
                Microphone.End(selected);
                UnityEngine.Object.Destroy(input);
                input = null;
            }
            Listening = automatic = false;
            Array.Clear(buffer, 0, written);
            cursor = written = quiet = voiced = 0;
            if (!Speaking) Level = 0;
        }

        /// <summary>Press to interrupt and speak. Release to commit only that utterance.</summary>
        public void Listen(bool held)
        {
            if (disposed) return;
            if (!held)
            {
                if (input && Listening && !automatic) { ReadMicrophone(); if (Listening) Commit(); }
                return;
            }
            if (muted || !hasRecognizer || !Application.isFocused || (Listening && !automatic)) return;
            Interrupt();
            Begin(false);
        }

        void Begin(bool continuous)
        {
            if (Devices.Length == 1) { MicFailed(); return; }
            selected = device == 0 ? null : Devices[device];
            try
            {
                input = Microphone.Start(selected, true, 2, Rate);
                if (!input || input.frequency != Rate) { MicFailed(); return; }
                slice = new float[Block * input.channels];
                automatic = continuous;
                started = Time.realtimeSinceStartup;
                Status = continuous ? "Say Oscar, then speak" : "Listening";
                Listening = true;
            }
            catch (Exception) { MicFailed(); }
        }

        void MicFailed()
        {
            handsFree = false;
            CancelInput();
            Status = "Check Windows microphone access or type";
        }

        void ReadMicrophone()
        {
            try
            {
                int end = Microphone.GetPosition(selected);
                if (end < 0 || (Time.realtimeSinceStartup - started > 1.5f && !Microphone.IsRecording(selected)))
                { MicFailed(); return; }
                int available = (end - cursor + input.samples) % input.samples;
                for (; available >= Block; available -= Block)
                {
                    if (!input.GetData(slice, cursor)) { MicFailed(); return; }
                    cursor = (cursor + Block) % input.samples;
                    float energy = 0;
                    for (int n = 0; n < slice.Length; n += input.channels)
                    {
                        float sample = slice[n];
                        energy += sample * sample;
                        buffer[written++] = (short)(Mathf.Clamp(sample, -1, 1) * 32767f);
                    }
                    Level = Mathf.Sqrt(energy / Block);
                    if (Level > .009f) { ++voiced; quiet = 0; } else ++quiet;
                    if (automatic && voiced < 3 && written > 9 * Block && quiet > 3)
                    {
                        Array.Copy(buffer, written - 8 * Block, buffer, 0, 8 * Block);
                        written = 8 * Block;
                        voiced = 0;
                    }
                    if (written >= MaxSamples || (automatic && voiced >= 3 && quiet > 23))
                    { Commit(); return; }
                }
            }
            catch (Exception) { MicFailed(); }
        }

        bool wakeRequired;
        void Commit()
        {
            bool wake = automatic;
            int count = written;
            byte[] bytes = count >= 1600 && (!wake || voiced >= 3) ? new byte[count * 2] : null;
            if (bytes != null) Buffer.BlockCopy(buffer, 0, bytes, 0, bytes.Length);
            CancelInput();
            if (bytes == null) { Status = "Hold to speak"; return; }
            SendSamples(bytes, wake);
            Array.Clear(bytes, 0, bytes.Length);
        }

        void SendSamples(byte[] bytes, bool wake)
        {
            wakeRequired = wake;
            Recognizing = Request("MIC", bytes);
            if (Recognizing) Status = "Hearing you";
        }
        // Synthetic tests follow the same input path, including the speech engine.
        public void SubmitPcm(short[] mono16000)
        {
            if (disposed || !hasRecognizer || muted || mono16000 == null || mono16000.Length > MaxSamples) return;
            Interrupt();
            var bytes = new byte[mono16000.Length * 2];
            Buffer.BlockCopy(mono16000, 0, bytes, 0, bytes.Length);
            SendSamples(bytes, false);
            Array.Clear(bytes, 0, bytes.Length);
        }

        public void TestSpeech(string phrase)
        {
            if (disposed || muted || !hasVoice || !hasRecognizer || string.IsNullOrWhiteSpace(phrase) || phrase.Length > 160) return;
            Interrupt();
            pendingTest = Listening = Request("TEST", Encoding.UTF8.GetBytes(phrase));
            Status = "Synthetic test";
        }

        public void Update()
        {
            if (disposed) return;
            if (input)
            {
                if (!Application.isFocused) { handsFree = false; CancelInput(); Status = "Mic paused"; }
                else ReadMicrophone();
            }
            var camera = Camera.main;
            if (speaker && camera && playTime > 0)
                emitter.transform.position = camera.transform.TransformPoint(new Vector3(.12f, .32f, 1.1f));
            while (replies.TryDequeue(out var line))
            {
                try { Receive(line); }
                catch (FormatException) { Interrupt(); Status = "Voice interrupted"; }
            }
            if (deadline > 0 && Time.realtimeSinceStartup > deadline) { Unavailable(); return; }
            if (playTime > 0)
            {
                float step = Time.unscaledDeltaTime;
#if UNITY_STANDALONE_WIN && DEVELOPMENT_BUILD && !UNITY_EDITOR
                if (Time.captureFramerate > 0) step = 1f / Time.captureFramerate;
#endif
                playTime -= step;
                if (playTime <= 0)
                {
                    short[] recorded = test;
                    EndSound();
                    Status = "Local voice";
                    if (recorded != null) SubmitPcm(recorded);
                    nextMic = Time.realtimeSinceStartup + .24f;
                }
            }
            if (handsFree && !muted && !Busy && hasRecognizer && Application.isFocused && Time.realtimeSinceStartup >= nextMic)
                Begin(true);
        }

        void Receive(string line)
        {
            if (line == "OFF") { Unavailable(); return; }
            string[] p = line.Split(' ');
            if (p.Length != 3) return;
            if (p[0] == "READY")
            {
                hasRecognizer = p[2].Contains("R");
                hasVoice = p[2].Contains("V");
                Ready = hasRecognizer && hasVoice;
                Status = Ready ? "Local voice" : hasVoice ? "Type to Oscar" : "Subtitles only";
                deadline = 0;
                return;
            }
            if (!int.TryParse(p[1], out var id) || id != serial) return;
            deadline = 0;
            if (p[0] == "HEARD" && Recognizing)
            {
                Recognizing = false;
                var text = Encoding.UTF8.GetString(Convert.FromBase64String(p[2])).Trim();
                Status = "Local voice";
                if (muted || (wakeRequired && !text.StartsWith("Oscar ", StringComparison.OrdinalIgnoreCase))) return;
                Recognized?.Invoke(text);
                return;
            }
            if (p[0] == "PCM" || p[0] == "TEST")
            {
                var bytes = Convert.FromBase64String(p[2]);
                var samples = new short[bytes.Length / 2];
                Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
                var sound = new float[samples.Length];
                for (int i = 0; i < sound.Length; i++) sound[i] = samples[i] / 32768f;
                // SAPI often appends nearly a second of silence. Leave room for
                // the last consonant and the reflections, then release the floor.
                int end = sound.Length;
                while (end > 0 && Mathf.Abs(sound[end-1]) < .0015f) end--;
                end = Mathf.Min(end + Rate/9,sound.Length);
                if (end > 0 && end < sound.Length) Array.Resize(ref sound,end);
                if (p[0] == "TEST" && pendingTest)
                {
                    test = samples;
                    Play(sound, Rate, true);
                }
                else if (p[0] == "PCM") PlayReply(sound, Rate, true);
                return;
            }
            Interrupt();
            Status = "Please repeat or type";
        }

        public void PlayReply(float[] samples, int rate) => PlayReply(samples, rate, false);

        void PlayReply(float[] samples, int rate, bool local)
        {
            if (disposed || samples == null || samples.Length == 0 || rate < 8000 || rate > 96000 ||
                samples.Length > 35 * rate) return;
            Interrupt();
            // Preserve the selected character's pitch and cadence. The deeper
            // register is for Windows synthesis only. Both share the cabin reflections.
            float step = local ? .914f : 1;
            float[] shell = new float[(int)(samples.Length / step) + rate / 16];
            float low = 0;
            int wall = rate * 27 / 1000, rib = rate * 41 / 1000;
            for (int i = 0; i < shell.Length; ++i)
            {
                float f = i * step;
                int j = (int)f;
                float x = j + 1 < samples.Length ? Mathf.Lerp(samples[j], samples[j + 1], f - j) :
                    j < samples.Length ? samples[j] : 0;
                low += (x - low) * (.14f * Rate / rate);
                float wet = (i >= wall ? shell[i - wall] * .084f : 0) - (i >= rib ? shell[i - rib] * .052f : 0);
                float tone = local ? .90f * x + .23f * low + wet : .92f * x + .42f * wet;
                shell[i] = Mathf.Clamp(tone, -.985f, .985f);
            }
            Play(shell, rate, false);
        }

        void Play(float[] samples, int rate, bool fixture)
        {
            var camera = Camera.main;
            if (camera) emitter.transform.position = camera.transform.TransformPoint(new Vector3(.12f, .32f, 1.1f));
            if (rate == Rate && samples.Length < Rate * 14)
            {
                if (!localPool) localPool = AudioClip.Create("Oscar local speech",Rate*15,1,Rate,false);
                utterance = localPool;
                utterance.SetData(tail,samples.Length);
            }
            else utterance = AudioClip.Create("Oscar", samples.Length, 1, rate, false);
            utterance.SetData(samples, 0);
            speaker.clip = utterance;
            speaker.spatialBlend = fixture ? 0 : .28f;
            speaker.Play();
            playTime = samples.Length/(float)rate;
            Speaking = !fixture;
            Status = fixture ? "Listening · synthetic" : "Speaking";
            (fixture ? TestPlayback : Playback)?.Invoke(samples, rate);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Interrupt();
            Ready = false;
            jobs.CompleteAdding();
            if (helper != null)
            {
                // The helper exits on stdin EOF. Do not stall a Unity frame on SAPI cleanup.
                new Thread(() =>
                {
                    try { if (!helper.WaitForExit(2000)) helper.Kill(); }
                    catch (Exception) { }
                    finally { helper.Dispose(); }
                }) { IsBackground = true, Name = "Oscar voice shutdown" }.Start();
            }
            if (localPool) UnityEngine.Object.Destroy(localPool);
            if (emitter) UnityEngine.Object.Destroy(emitter);
        }
#else
        public OscarVoice(GameObject host) { }
        void ApplyVolume() { }
        void CancelInput() { }
        public void Say(string line) { }
        public void PlayReply(float[] samples, int rate) { }
        public void Listen(bool held) { }
        public void Interrupt() { }
        public void SubmitPcm(short[] mono16000) { }
        public void TestSpeech(string phrase) { }
        public void Update() { }
        public void Dispose() { }
#endif
    }
}
