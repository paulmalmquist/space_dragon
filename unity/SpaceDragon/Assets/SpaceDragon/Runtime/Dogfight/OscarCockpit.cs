using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceDragon.Dogfight
{
    public sealed partial class DogfightEncounter
    {
        public OscarVoice OscarVoice { get; private set; }
        public bool OscarReady => helm != null && CockpitActive && !Paused && !Dead && !FollowingMember && !CabinActive;
        public string OscarLocation => helm?.Memory.Current ?? "";
        public bool OscarBusy => helm != null && (helm.Busy || speech.Thinking);
        public int OscarVoiced => speech?.Voiced ?? 0;
        public int OscarAccepted => helm?.Accepted ?? 0;
        public int OscarCompleted => helm?.Completed ?? 0;
        public string OscarActionName => helm?.Last?.Request.Action.ToString() ?? "";
        public string OscarState => OscarVoice == null ? "Offline" : OscarVoice.Listening ? "Listening" :
            OscarVoice.Recognizing || speech.Thinking ? "Thinking" : helm.Busy ? helm.Phase.ToString() :
            OscarVoice.Speaking ? "Speaking" : "Idle";
        OscarConversation speech;
        bool oscarEnabled, adult, editing, preferences, talkHeld, keyboardTalk, headset;
        int serialNumber, chartLimit;
        string subtitle, inputLine, topic;
        float subtitleTime;
        Keyboard typing;
        GUIStyle label, readout;
        static bool Option(string flag)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            return Array.IndexOf(Environment.GetCommandLineArgs(),flag)>=0;
#else
            return false;
#endif
        }

        void ConfigureOscar()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            oscarEnabled = !Option("-noAI");
            if (!oscarEnabled) return;
            var host = AppDomain.CurrentDomain;
            trial = Option("-oscarCockpit") || true.Equals(host.GetData("SpaceDragon.Oscar.Trial"));
            bool signal = true.Equals(host.GetData("SpaceDragon.Oscar.Signal"));
            if (!trial && host.GetData("SpaceDragon.Oscar.Slot") is string slot)
                SavedLog = "space-dragon.oscar.flight." + slot;
            foreach (string key in new[]{"Trial","Signal","Slot"}) host.SetData("SpaceDragon.Oscar."+key,null);
            chartLimit = trial ? OscarWorlds.All.Length-1 : SavedLog == null || signal ? 1 : 0;
            adult = Option("-oscarAdult");
#endif
        }
        void ResetOscar()
        {
            if (!oscarEnabled) return;
            PauseOscar();
            if (trial)
            {
                foreach (var rock in rocks) rock.SetActive(false);
                SetSoundEnabled("true");
                SetReducedMotion(Option("-oscarSteady") ? "true" : "false");
            }
            holding = circling = moored = orbital = false;
            var log = OscarMemory.Load(SavedLog == null ? "" : PlayerPrefs.GetString(SavedLog),chartLimit);
            helm = new OscarDirector(this,chartLimit,log);
            helm.Changed = OnOscarResult;
            if (trial) SetPort();
            if (CockpitActive) InitRadio();
        }
        void InitRadio()
        {
            if (OscarVoice != null || helm == null) return;
            OscarVoice = new OscarVoice(gameCamera.gameObject);
            OscarVoice.Recognized += Receive;
            ICharacterConversationProvider remote = null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (adult && Option("-oscarSdk"))
            {
                try { remote = OscarProviderRegistry.PrivateSdk?.Invoke(); }
                catch (Exception) { remote = null; }
            }
            else if (adult && Option("-oscarConvai")) remote = ConvaiConversationProvider.Connect();
#endif
            int limit = 24;
            if (int.TryParse(Environment.GetEnvironmentVariable("OSCAR_TURN_LIMIT"),out int turns)) limit = Mathf.Clamp(turns,0,100);
            speech = new OscarConversation(remote,9,limit);
            speech.Speak = SayOscar;
            headset = remote != null;
        }
        void Silence()
        {
            OscarVoice?.Interrupt(); speech?.Cancel(); subtitleTime = 0;
        }
        void PauseOscar()
        {
            StopTyping(); preferences = talkHeld = keyboardTalk = false;
            BlockOscarViewToggle();
            if (OscarVoice != null) OscarVoice.HandsFree = false;
            Silence();
        }
        void BlockOscarViewToggle()
        {
            controllerInput?.CancelOscarGesture();
            controllerActions.SwitchView = false;
        }
        void CloseOscar()
        {
            PauseOscar(); DisposeOscarEffects();
            speech?.Dispose(); OscarVoice?.Dispose();
        }
        void SayOscar(string line, float[] samples, int rate)
        {
            subtitle = line; subtitleTime = Mathf.Max(2.1f,line.Length*.052f);
            if (samples != null) OscarVoice.PlayReply(samples,rate);
            else OscarVoice.Say(line);
        }
        void OnOscarResult(OscarResult result)
        {
            if (!OscarReady || speech == null || result.Outcome == OscarOutcome.Interrupted) return;
            if (result.Request.Action != OscarAction.Talk)
            {
                subtitle = result.Line;
                subtitleTime = Mathf.Max(2.1f, subtitle.Length * .052f);
                // An arrival during a new question must not close the microphone.
                if (OscarVoice.Listening || OscarVoice.Recognizing || editing) return;
                // One spoken completion for short maneuvers. Never play a late
                // pre-roll warning after the pilot has already finished rolling.
                if (result.Outcome == OscarOutcome.Started && speech.HasLineVoice &&
                    !OscarDirector.IsTravel(result.Request.Action) &&
                    result.Request.Action != OscarAction.Autopilot && result.Request.Action != OscarAction.Follow)
                {
                    speech.Cancel();
                    return;
                }
            }
            speech.Tell(result, topic);
        }

        void Receive(string words)
        {
            if (!OscarReady || string.IsNullOrWhiteSpace(words)) return;
            var intent = helm.Interpret(words);
            // No transcript or microphone data crosses the provider boundary.
            string line = null;
            topic = null;
            if (intent.Action == OscarAction.Talk)
            {
                if (!OscarDialogue.Match(words, out topic, out line))
                    intent = new OscarIntent(OscarAction.None, error:"I missed that. Try asking about my wings, or give me a heading.");
                else if (topic == "What do you remember?" && helm.Memory.Previous != null)
                    line = "We came from " + OscarWorlds.Find(helm.Memory.Previous).Name + ".";
                else if (topic == "How do you feel?" && Threatened) line = "A bit busy. Stay close.";
            }
            if (!intent.Explain && (intent.Action == OscarAction.Cancel || intent.Action == OscarAction.Manual || intent.Action == OscarAction.Stop))
                holding = circling = false;
            helm.Submit((++serialNumber).ToString(),intent,Threatened,line);
        }
        void TypeOscar(char ch)
        {
            if (ch >= ' ' && inputLine.Length < 140 && !(ch == '/' && inputLine.Length == 0)) inputLine += ch;
        }
        void StopTyping()
        {
            if (typing != null) typing.onTextInput -= TypeOscar;
            editing = false; typing = null; inputLine = "";
        }
        bool OscarInput(float dt,ref Keyboard k,ref Mouse m)
        {
            if (helm == null) return false;
            if (!OscarReady)
            {
                if (OscarVoice != null && (editing || talkHeld || OscarVoice.Busy || OscarVoice.HandsFree || speech.Thinking || preferences)) PauseOscar();
                return false;
            }
            InitRadio();
            subtitleTime -= dt;
            bool escape = k?.escapeKey.wasPressedThisFrame == true;
            if (editing)
            {
                BlockOscarViewToggle();
                if (escape) StopTyping();
                else if (k?.enterKey.wasPressedThisFrame == true) { string words = inputLine; StopTyping(); Receive(words); }
                else if (k?.backspaceKey.wasPressedThisFrame == true && inputLine.Length > 0) inputLine = inputLine.Substring(0,inputLine.Length-1);
                k = null; m = null;
            }
            else if (k?.slashKey.wasPressedThisFrame == true)
            {
                PauseOscar(); editing = true; typing=k; k.onTextInput += TypeOscar; k=null; m=null;
            }
            else if (k?.f6Key.wasPressedThisFrame == true)
            {
                preferences = !preferences;
                BlockOscarViewToggle();
                if (talkHeld) Silence();
                talkHeld = keyboardTalk = false;
                k = null; m = null;
            }
            else if (preferences)
            {
                BlockOscarViewToggle();
                if (escape) preferences=false;
                if (k?.mKey.wasPressedThisFrame == true) OscarVoice.Muted = !OscarVoice.Muted;
                if (k?.hKey.wasPressedThisFrame == true && adult) OscarVoice.HandsFree = !OscarVoice.HandsFree;
                if (k?.dKey.wasPressedThisFrame == true) OscarVoice.Device = (OscarVoice.Device+1)%OscarVoice.Devices.Length;
                if (k?.minusKey.wasPressedThisFrame == true) OscarVoice.Volume -= .1f;
                if (k?.equalsKey.wasPressedThisFrame == true) OscarVoice.Volume += .1f;
                if (k?.rKey.wasPressedThisFrame == true) SetReducedMotion(ReducedMotion ? "false":"true");
                k=null; m=null;
            }
            else if (k?.backspaceKey.wasPressedThisFrame == true ||
                controllerActions.OscarCancel ||
                escape && (OscarBusy || OscarVoice.Busy))
            {
                controllerInput?.CancelOscarGesture();
                Silence(); Receive("cancel that"); talkHeld = keyboardTalk = false; return true;
            }
            else
            {
                var ctrl = k?.leftCtrlKey;
                keyboardTalk = ctrl?.isPressed == true && (keyboardTalk || ctrl.wasPressedThisFrame);
                bool down = keyboardTalk || controllerActions.OscarTalk;
                if (!Application.isFocused)
                {
                    controllerInput?.CancelOscarGesture();
                    if (talkHeld) Silence();
                    talkHeld = keyboardTalk = false;
                }
                else if (down != talkHeld)
                {
                    if (down) Silence();
                    OscarVoice.Listen(down); talkHeld = down;
                }
            }
            OscarVoice.Update(); speech.Tick(dt);
            return k == null && escape;
        }
        void DrawOscar(float dt)
        {
            if (helm == null) return;
            var phase = helm.Phase;
            float charge = phase == OscarPhase.Charging ? helm.Clock/OscarDirector.ChargeTime : phase >= OscarPhase.Transit ? 1 : 0;
            float transit = phase == OscarPhase.Transit ? helm.Clock/OscarDirector.TransitTime : phase == OscarPhase.Arrival ? 1 : 0;
            float reveal = phase == OscarPhase.Arrival ? helm.Clock/OscarDirector.ArrivalTime : 0;
            PresentOscarEffects(dt,Place,helm.Course,charge,transit,reveal,PortAvailable ? oscarPlanet : Vector3.zero,
                OscarVoice?.Level ?? 0,OscarReady || PortAvailable,ReducedMotion);
        }

        void OnGUI()
        {
            if (!OscarReady || OscarVoice == null || Event.current.type != EventType.Repaint) return;
            var old = GUI.matrix; int depth = GUI.depth; Color prior = GUI.color;
            float s = Mathf.Min(Screen.width/1600f,Screen.height/900f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width/2f,Screen.height-900*s,0),Quaternion.identity,new Vector3(s,s,1));
            GUI.depth = -500;
            try
            {
                label ??= new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,richText=false};
                readout ??= new GUIStyle(label){fontSize=24,wordWrap=true};
                Color gold = new Color(1,.8f,.42f), frost = new Color(.57f,.97f,1);
                void Band(float y,float h,string text,Color ink,GUIStyle style)
                {
                    Rect rect = new Rect(-446,y,892,h);
                    GUI.color=new Color(.014f,.044f,.078f,.94f); GUI.DrawTexture(rect,Texture2D.whiteTexture);
                    GUI.color=ink; GUI.Label(rect,text,style);
                }
                string dest = helm.Course != null && helm.Course != Place ? "   /   " + OscarWorlds.Find(helm.Course).Name : "";
                Band(767,31,"OSCAR     /     " + OscarState.ToUpperInvariant() + "        •        " + PlanetName + dest +
                    "        •        " + (OscarVoice.Muted ? "MIC MUTED" : !headset ? "LOCAL" : speech.Thinking ? "CONNECTING" :
                        speech.LastWasRemoteVoice ? "CONVAI" : speech.Requests == 0 ? "ADULT TEST" : "LOCAL VOICE"),helm.Busy ? gold : frost,label);
                string hint = UsingController
                    ? "Hold R3 to talk      Tap R3 for chase view      R3 + B/Circle to cancel"
                    : "Hold Ctrl to talk      /   Type      F6   Audio      Backspace   Cancel";
                bool message = !OscarVoice.Listening && (subtitleTime > 0 || OscarVoice.Speaking);
                string radio = OscarVoice.Listening ? "Listening…" : message ? subtitle :
                    OscarVoice.Recognizing || speech.Thinking ? "One moment…" :
                    OscarVoice.Status == "Please repeat or type" || OscarVoice.Status.StartsWith("Check Windows") ?
                    OscarVoice.Status : hint;
                Band(798,66, editing ? "›   "+inputLine+"_" : radio, Color.white,editing || message ? readout : label);
                if (OscarVoice.Listening)
                {
                    float meter = Mathf.Clamp01(OscarVoice.Level * 9);
                    GUI.color = frost;
                    GUI.DrawTexture(new Rect(-164,852,328*meter,3),Texture2D.whiteTexture);
                }
                if (!preferences) return;
                Band(215,53,"OSCAR    /    VOICE & FLIGHT",gold,readout);
                Band(268,52,"D    Input     "+OscarVoice.Devices[OscarVoice.Device],frost,label);
                Band(320,52,"M    Mic    "+(OscarVoice.Muted?"off":"on")+"        − / +    Voice    "+Mathf.RoundToInt(OscarVoice.Volume*100)+"%",Color.white,label);
                Band(372,52,adult ? "H    Hands-free   "+(OscarVoice.HandsFree ? "on":"off") : "Hands-free requires adult test mode",Color.white,label);
                Band(424,52,"R    Reduced motion   "+(ReducedMotion ? "on":"off")+"           F6    Close",frost,label);
                Band(476,52,OscarVoice.Status,gold,label);
                if (headset)
                    Band(528,44,"Adult test    /    Calls " + speech.Requests + "    •    Convai audio " +
                        speech.Voiced + "    •    Fallbacks " + speech.Fallbacks,frost,label);
            }
            finally { GUI.matrix=old; GUI.depth=depth; GUI.color=prior; }
        }
    }
}
