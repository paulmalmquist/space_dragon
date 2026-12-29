using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Bind the existing sound events and controls to the selected film or player output.
using AudioSource = SpaceDragon.FilmVoice;
using AudioClip = SpaceDragon.FilmSample;
#endif

namespace SpaceDragon.Dogfight
{
    public enum DogfightAlarm { None = 0, Caution = 1, Critical = 2, Incoming = 3, HullEmergency = 4 }

    /// <summary>
    /// Opt-in local mix: five licensed layered Sonniss cues, recorded weapon
    /// transients and synthetic interface tones. No network or gameplay timing.
    /// One alarm AudioSource, bounded transient voices, no PlayOneShot stacking.
    /// </summary>
    public sealed class DogfightAudio : MonoBehaviour
    {
        [SerializeField, Range(0,1)] float masterVolume = .8f;
        [SerializeField, Range(0,1)] float effectsVolume = .85f;
        [SerializeField, Range(0,1)] float warningVolume = .62f;
        const int TransientVoices = 6;
        readonly AudioSource[] transients = new AudioSource[TransientVoices];
        readonly float[] transientGains = new float[TransientVoices];
        readonly List<AudioClip> synthesized = new List<AudioClip>();
        readonly Dictionary<string,AudioClip> tones = new Dictionary<string,AudioClip>();
        AudioSource alarmVoice, engineVoice, breathVoice, roarVoice, bedVoice, whooshVoice, fastAirVoice, turbineVoice;
        AudioClip roar, breath, blast, metal, boost, bed, whoosh;
        readonly AudioClip[] gooPumps = new AudioClip[3];
        AudioClip gooPop;
        // SD-157: openly licensed recordings in place of the code-made bed and whoosh.
        AudioClip slowAirClip, fastAirClip, turbineClip, rollAirClip, brakeAirClip;
        readonly FlightSoundMix flightMix = new FlightSoundMix();
        // SD-187: recorded lasers, repair and the new fight's cues. Absent or switched off, every call below sounds as before.
        DogfightCombatSound combat;
        public DogfightCombatSound Combat => combat;
        bool initialized, optedIn, paused, cautionPlayed, realistic, recordedFlight, wasBraking;
        int nextVoice, rollCount;
        float alarmClock, fireClock, lockClock, hitClock, engineGain, roarGain, bedGain, whooshGain;
        /// <summary>SD-155: a flight bed under everything, a whoosh on every roll, and soft chimes
        /// in place of chip-style beeps. Off restores the earlier mix exactly.</summary>
        public bool Realistic => realistic;
        /// <summary>SD-157: recorded slow air, fast air and engine loops, crossfaded by speed, plus a recorded
        /// roll and air-brake rush. Off, or any recording missing, falls back to DogfightSynth's layer.</summary>
        public bool RecordedFlight => realistic && recordedFlight && HasRecordedFlightCues;
        public bool HasRecordedFlightCues => slowAirClip != null && fastAirClip != null && turbineClip != null;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Observe the live voices, not just the presence of assets or pilot input.
        static bool Playing(AudioSource source, AudioClip clip) =>
            clip != null && source.clip == clip && source.isPlaying && source.volume > 0 && (!OfflineFilm.GameMix || source.Audible);
        internal bool RecordedLoopsPlaying => RecordedFlight && Playing(bedVoice, slowAirClip)
            && Playing(fastAirVoice, fastAirClip) && Playing(turbineVoice, turbineClip);
        internal bool RecordedRollPlaying => RecordedFlight && Playing(whooshVoice, rollAirClip);
        internal bool RecordedBrakePlaying
        {
            get
            {
                if (RecordedFlight)
                    foreach (var voice in transients)
                        if (Playing(voice, brakeAirClip)) return true;
                return false;
            }
        }
#endif
        public FlightSoundMix FlightMix => flightMix;
        DogfightAlarm alarm;
        public bool SoundEnabled => optedIn;
        public bool IsPaused => paused;
        public DogfightAlarm CurrentAlarm => alarm;
        public int AlarmPlayCount { get; private set; }
        public int AlarmVoices => alarmVoice != null && alarmVoice.isPlaying ? 1 : 0;
        public int LiveVoices
        {
            get
            {
                int count = AlarmVoices;
                if (engineVoice != null && engineVoice.isPlaying) count++;
                if (breathVoice != null && breathVoice.isPlaying) count++;
                if (roarVoice != null && roarVoice.isPlaying) count++;
                if (bedVoice != null && bedVoice.isPlaying) count++;
                if (whooshVoice != null && whooshVoice.isPlaying) count++;
                if (fastAirVoice != null && fastAirVoice.isPlaying) count++;
                if (turbineVoice != null && turbineVoice.isPlaying) count++;
                foreach (var source in transients) if (source != null && source.isPlaying) count++;
                return count;
            }
        }
        public bool HasAllRecordedCues => roar != null && breath != null && blast != null && metal != null && boost != null;
        public bool HasUpgradedRecordedCues => HasAllRecordedCues && roar.name.Contains("v002") && breath.name.Contains("v002")
            && blast.name.Contains("v002") && metal.name.Contains("v002") && boost.name.Contains("v002");
        public string CueStatus => (RecordedFlight ? "Recorded flight loops (open licenses, see AUDIO_CREDITS); " : "Code-made flight bed; ")
            + (HasUpgradedRecordedCues ? "Five layered licensed Sonniss v002 cues; protected roar/beam, ducking and peak headroom; human mix review pending"
            : HasAllRecordedCues ? "Legacy recorded cues with improved weapon layers and protected mix; v002 asset bindings still required"
            : "Missing recorded cue(s); synthesized prototype fallback; human mix review pending");

        public void Configure(UnityEngine.AudioClip roarClip, UnityEngine.AudioClip breathClip, UnityEngine.AudioClip blastClip, UnityEngine.AudioClip metalClip, UnityEngine.AudioClip boostClip)
        {
            EnsureInitialized(); StopAll();
            roar = roarClip; breath = breathClip; blast = blastClip; metal = metalClip; boost = boostClip;
            ReplaceTone("fire", WeaponCue("Recorded plasma body", blast, false));
            ReplaceTone("launch", WeaponCue("Recorded missile ignition", boost, true));
            ResetEncounter();
        }
        void EnsureInitialized()
        {
            if (initialized) return;
            combat = GetComponent<DogfightCombatSound>();
            if (combat == null) combat = gameObject.AddComponent<DogfightCombatSound>();
            for (int i = 0; i < TransientVoices; i++) transients[i] = Voice("Bounded combat voice " + (i+1));
            alarmVoice = Voice("Single prioritized alarm"); alarmVoice.priority = 32;
            engineVoice = Voice("Boost recording loop"); engineVoice.loop = true; engineVoice.priority = 160;
            breathVoice = Voice("Charged breath beam"); breathVoice.priority = 80;
            roarVoice = Voice("Protected dragon roar"); roarVoice.priority = 72;
            bedVoice = Voice("Flight air and engine bed"); bedVoice.loop = true; bedVoice.priority = 150;
            whooshVoice = Voice("Barrel roll air"); whooshVoice.priority = 120;
            fastAirVoice = Voice("Fast air loop"); fastAirVoice.loop = true; fastAirVoice.priority = 150;
            turbineVoice = Voice("Engine loop"); turbineVoice.loop = true; turbineVoice.priority = 155;
            // These are authored synthetic UI effects, deliberately not family voices.
            tones.Add("caution", Tone("Synthetic caution", .22f, 650, 650, .5f, 1));
            tones.Add("critical", Tone("Synthetic system critical", .38f, 420, 420, .65f, 2));
            tones.Add("incoming", Tone("Synthetic incoming missile", .30f, 1050, 850, .6f, 3));
            tones.Add("hull", Tone("Synthetic hull emergency", .55f, 260, 620, .65f, 3));
            tones.Add("lockStart", Tone("Synthetic lock acquisition", .13f, 700, 920, .35f, 1));
            tones.Add("locked", Tone("Synthetic lock confirmed", .25f, 1000, 1480, .5f, 2));
            tones.Add("launch", WeaponCue("Fallback missile ignition", null, true));
            tones.Add("fire", WeaponCue("Fallback plasma body", null, false));
            tones.Add("repair", Tone("Synthetic completed repair", .35f, 530, 1060, .4f, 3));
            // Prepare the three valve strokes and plate release once. None of
            // the synthesis or clip allocation happens during boarding.
            for (int i = 0; i < gooPumps.Length; i++)
                gooPumps[i] = Clip("Goo pump " + (i + 1), GooSample(i + 1));
            gooPop = Clip("Goo pressure release", GooSample(0));
            initialized = true;
        }
        /// <summary>Hand over the recorded flight set (SD-157). Any clip may be null; that layer then stays code-made.</summary>
        public void ConfigureRecordedFlight(UnityEngine.AudioClip slowAir, UnityEngine.AudioClip fastAir, UnityEngine.AudioClip engine, UnityEngine.AudioClip rollAir, UnityEngine.AudioClip brakeAir)
        {
            EnsureInitialized(); StopAll();
            slowAirClip = slowAir; fastAirClip = fastAir; turbineClip = engine; rollAirClip = rollAir; brakeAirClip = brakeAir;
            ResetEncounter();
        }
        /// <summary>Recorded flight loops on or off (DogfightTuning.EnableRecordedFlightSound). Only heard with the realistic layer on.</summary>
        public void UseRecordedFlight(bool value) { EnsureInitialized(); StopAll(); recordedFlight = value; ResetEncounter(); }
        /// <summary>Switch the realistic layer on or off. Call after Configure.</summary>
        public void UseRealisticSound(bool value)
        {
            EnsureInitialized(); StopAll();
            realistic = value;
            if (value)
            {
                // Same names and timing as the beeps they replace; only the sound changes.
                ReplaceTone("caution", Clip("Cockpit caution chime", DogfightSynth.Chime(.30f, 660, 660, 1, .42f)));
                ReplaceTone("critical", Clip("Cockpit system critical chime", DogfightSynth.Chime(.46f, 440, 392, 2, .5f)));
                ReplaceTone("incoming", Clip("Cockpit incoming missile chime", DogfightSynth.Chime(.34f, 988, 880, 3, .46f)));
                ReplaceTone("hull", Clip("Cockpit hull emergency chime", DogfightSynth.Chime(.6f, 330, 523, 3, .5f)));
                ReplaceTone("lockStart", Clip("Cockpit lock tone", DogfightSynth.Chime(.16f, 784, 880, 1, .26f)));
                ReplaceTone("locked", Clip("Cockpit lock confirmed", DogfightSynth.Chime(.28f, 1047, 1319, 2, .36f)));
                ReplaceTone("repair", Clip("Cockpit repair complete", DogfightSynth.Chime(.42f, 523, 784, 3, .34f)));
                ReplaceTone("fire", WeaponCue("Recorded plasma body over air thump", blast, false));
                ReplaceTone("launch", WeaponCue("Recorded missile ignition over air thump", boost, true));
                if (bed == null) bed = Clip("Flight air and engine bed", DogfightSynth.FlightBed());
                if (whoosh == null) whoosh = Clip("Barrel roll air", DogfightSynth.RollWhoosh());
            }
            else
            {
                ReplaceTone("caution", Tone("Synthetic caution", .22f, 650, 650, .5f, 1));
                ReplaceTone("critical", Tone("Synthetic system critical", .38f, 420, 420, .65f, 2));
                ReplaceTone("incoming", Tone("Synthetic incoming missile", .30f, 1050, 850, .6f, 3));
                ReplaceTone("hull", Tone("Synthetic hull emergency", .55f, 260, 620, .65f, 3));
                ReplaceTone("lockStart", Tone("Synthetic lock acquisition", .13f, 700, 920, .35f, 1));
                ReplaceTone("locked", Tone("Synthetic lock confirmed", .25f, 1000, 1480, .5f, 2));
                ReplaceTone("repair", Tone("Synthetic completed repair", .35f, 530, 1060, .4f, 3));
                ReplaceTone("fire", WeaponCue("Recorded plasma body", blast, false));
                ReplaceTone("launch", WeaponCue("Recorded missile ignition", boost, true));
            }
            ResetEncounter();
        }
        AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, DogfightSynth.Rate, false); clip.SetData(data, 0); synthesized.Add(clip); return clip;
        }
        AudioSource Voice(string name)
        {
            var obj = new GameObject(name); obj.transform.SetParent(transform,false);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var source = new FilmVoice(obj);
#else
            var source = obj.AddComponent<AudioSource>();
#endif
            source.playOnAwake = false;
            source.spatialBlend = 0; source.volume = 0; source.priority = 128;
            source.dopplerLevel = 0; return source;
        }
        bool CanPlay => initialized && optedIn && !paused;
        public void SetEnabled(bool value)
        {
            EnsureInitialized(); optedIn = value;
            if (!value) StopAll();
            alarmClock = 0;
        }
        public void SetPaused(bool value)
        {
            paused = value;
            // Stop rather than queue/resume stale attack, lock, or warning cues.
            if (value) StopAll();
            alarmClock = 0; fireClock = lockClock = hitClock = 0;
        }
        public void ResetEncounter()
        {
            StopAll(); alarm = DogfightAlarm.None; cautionPlayed = false;
            alarmClock = fireClock = lockClock = hitClock = 0; nextVoice = 0; AlarmPlayCount = 0;
        }
        /// <summary>Caller supplies the highest current warning; None clears it.</summary>
        public void SetAlarm(DogfightAlarm highestCurrentAlarm)
        {
            EnsureInitialized();
            if (highestCurrentAlarm == alarm) return;
            alarm = highestCurrentAlarm; alarmVoice.Stop(); alarmClock = 0;
            if (alarm == DogfightAlarm.None) cautionPlayed = false;
        }
        public static float AlarmInterval(DogfightAlarm value) => value == DogfightAlarm.HullEmergency ? .78f
            : value == DogfightAlarm.Incoming ? .48f : value == DogfightAlarm.Critical ? 2.4f : float.PositiveInfinity;

        public void Tick(float dt, bool boosting) => Tick(dt, boosting, boosting ? 1 : .5f, -1);
        public void Tick(float dt, bool boosting, float speed01, float rollProgress) => Tick(dt, boosting, speed01, rollProgress, false);
        /// <param name="speed01">Flight speed from slowest to fastest boost, 0 to 1: the same value the engine flames read.</param>
        /// <param name="rollProgress">0 to 1 through an active roll, or negative when none is running.</param>
        /// <param name="braking">The hard brake is held. Starts the recorded air-brake rush once per press.</param>
        public void Tick(float dt, bool boosting, float speed01, float rollProgress, bool braking)
        {
            if (!CanPlay || dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            dt = Mathf.Min(dt,.25f); fireClock = Mathf.Max(0,fireClock-dt);
            lockClock = Mathf.Max(0,lockClock-dt); hitClock = Mathf.Max(0,hitClock-dt);
            alarmClock -= dt;
            if (alarm != DogfightAlarm.None && alarmClock <= 0 && !(alarm == DogfightAlarm.Caution && cautionPlayed))
            {
                string key = alarm == DogfightAlarm.HullEmergency ? "hull" : alarm == DogfightAlarm.Incoming ? "incoming"
                    : alarm == DogfightAlarm.Critical ? "critical" : "caution";
                // The recorded cockpit warning when the combat set has one (SD-187); the chime otherwise.
                var recorded = realistic && combat != null ? combat.AlarmClip(alarm) : null;
                alarmVoice.Stop(); alarmVoice.clip = recorded != null ? recorded : tones[key]; alarmVoice.pitch = 1;
                alarmVoice.volume = 0; alarmVoice.Play(); AlarmPlayCount++;
                if (alarm == DogfightAlarm.Caution) cautionPlayed = true;
                alarmClock = AlarmInterval(alarm);
            }
            if (boosting && boost != null)
            {
                if (!engineVoice.isPlaying) { engineVoice.clip = boost; engineVoice.Play(); }
                engineGain = Mathf.MoveTowards(engineGain,.43f,dt*1.6f);
                engineVoice.pitch = Mathf.MoveTowards(engineVoice.pitch,1.02f,dt*.35f);
            }
            else
            {
                engineGain = Mathf.MoveTowards(engineGain,0,dt*2.5f);
                if (engineGain <= .001f) engineVoice.Stop();
            }
            if (breathVoice.isPlaying) roarGain = Mathf.MoveTowards(roarGain,.23f,dt*2.8f);
            if (RecordedFlight)
            {
                flightMix.Tick(dt, speed01, boosting, braking);
                StartLoop(bedVoice, slowAirClip, 0); StartLoop(fastAirVoice, fastAirClip, 1); StartLoop(turbineVoice, turbineClip, 2);
                bedGain = flightMix.SlowAirGain; bedVoice.pitch = flightMix.SlowAirPitch;
                fastAirVoice.pitch = flightMix.FastAirPitch; turbineVoice.pitch = flightMix.EnginePitch;
                if (braking && !wasBraking && brakeAirClip != null) Play(brakeAirClip, .55f, 1);
            }
            else if (realistic && bed != null)
            {
                if (!bedVoice.isPlaying) { bedVoice.clip = bed; bedVoice.Play(); }
                float speed = float.IsNaN(speed01) ? 0 : Mathf.Clamp01(speed01);
                bedGain = Mathf.MoveTowards(bedGain, .16f + .16f * speed + (boosting ? .07f : 0), dt * .6f);
                bedVoice.pitch = Mathf.MoveTowards(bedVoice.pitch, .84f + .28f * speed + (boosting ? .05f : 0), dt * .5f);
            }
            wasBraking = braking;
            if (whooshVoice.isPlaying)
                whooshGain = rollProgress < 0 ? Mathf.MoveTowards(whooshGain, 0, dt * 6) : .62f;
            UpdateMix();
        }
        public void PlayFire()
        {
            if (!CanPlay || fireClock > 0) return;
            fireClock = .11f;
            if (realistic && combat != null && combat.LaserBolt()) return;
            Play(tones["fire"],.68f,1);
        }
        public void PlayLaunch() { if (CanPlay) Play(tones["launch"],.9f,1); }
        public void PlayExplosion() { if (CanPlay) Play(blast != null ? blast : tones["launch"],1,1); }
        public void PlayHit()
        {
            if (!CanPlay || hitClock > 0) return;
            hitClock = .12f; Play(metal != null ? metal : tones["fire"],.8f,1);
        }
        public void PlayLockStart()
        {
            if (!CanPlay || lockClock > 0) return;
            lockClock = .7f;
            if (realistic && combat != null && combat.LockTone()) return;
            Play(tones["lockStart"],.5f,1);
        }
        public void PlayLockConfirmed()
        {
            if (!CanPlay) return;
            if (realistic && combat != null && combat.LockConfirmed()) return;
            Play(tones["locked"],.65f,1);
        }
        /// <summary>Air rushing over the wings for one barrel roll. Realistic layer only.</summary>
        public void PlayRoll()
        {
            var clip = RecordedFlight && rollAirClip != null ? rollAirClip : whoosh;
            if (!CanPlay || !realistic || clip == null) return;
            // Alternate a touch of pitch so repeated rolls don't sound copied.
            rollCount++; whooshVoice.Stop(); whooshVoice.clip = clip; whooshVoice.pitch = rollCount % 2 == 0 ? .97f : 1.03f;
            whooshGain = .62f; whooshVoice.volume = 0; whooshVoice.Play(); UpdateMix();
        }
        public void PlayPerfectRoll()
        {
            if (!CanPlay) return;
            if (realistic) { Play(boost != null ? boost : tones["launch"],.5f,1.1f); return; }
            // Reuse the recorded surge as a short dodge whoosh and an existing
            // quiet confirmation tone; both stay within the bounded effects bus.
            Play(boost != null ? boost : tones["launch"],.65f,1.15f);
            Play(tones["locked"],.22f,1);
        }
        public void PlayEnemyRole(EnemyRole role)
        {
            if(!CanPlay)return;
            // Distinct existing pulse shapes/pitches, no extra voices or imported
            // sounds. Caller announces role entry, never calls this every frame.
            if(realistic)
            {
                // Each role's own arrival from the combat set (SD-187); otherwise the reused recordings.
                if (combat != null && combat.EnemyArrival(role)) return;
                switch(role)
                {
                    case EnemyRole.Fighter: Play(metal!=null?metal:tones["fire"],.24f,1.35f);break;
                    case EnemyRole.Racer: Play(boost!=null?boost:tones["launch"],.3f,1.3f);break;
                    case EnemyRole.Grappler: Play(metal!=null?metal:tones["repair"],.48f,.72f);break;
                    case EnemyRole.Gunship: Play(blast!=null?blast:tones["launch"],.32f,.6f);break;
                }
                return;
            }
            switch(role)
            {
                case EnemyRole.Fighter: Play(tones["fire"],.28f,1);break;
                case EnemyRole.Racer: Play(tones["lockStart"],.44f,1.4f);break;
                case EnemyRole.Grappler: Play(metal!=null?metal:tones["repair"],.48f,.72f);break;
                case EnemyRole.Gunship: Play(tones["critical"],.5f,.70f);break;
            }
        }
        public void PlayGasHiss(float gain)
        {
            if(!CanPlay||float.IsNaN(gain)||float.IsInfinity(gain))return;
            // Spatial/rate eligibility belongs to the encounter. Reuse the
            // existing breath recording within the bounded transient mixer.
            Play(breath!=null?breath:tones["launch"],Mathf.Clamp01(gain),.85f);
        }
        public void PlayBreathWindup()
        {
            if (!CanPlay) return;
            roarVoice.Stop(); roarVoice.clip = roar != null ? roar : tones["launch"];
            roarVoice.pitch = 1; roarGain = 1; roarVoice.volume = 0; roarVoice.Play(); UpdateMix();
        }
        public void PlayBreathBeam()
        {
            if (!CanPlay) return;
            breathVoice.Stop(); breathVoice.clip = breath != null ? breath : tones["launch"];
            breathVoice.pitch = 1; breathVoice.volume = 0; breathVoice.Play(); UpdateMix();
        }
        public void StopBreath() { if (breathVoice != null) breathVoice.Stop(); if (roarVoice != null) roarVoice.Stop(); roarGain = 0; }
        /// <summary>On loss, stop held loops/old cues before the one final explosion.</summary>
        public void StopCombat()
        {
            StopAll(); alarm = DogfightAlarm.None; alarmClock = 0;
            fireClock = lockClock = hitClock = 0;
        }
        // The latch confirms an installed patch or successful sabotage. Retain the
        // short legacy notice for pickups, repair progress and other acknowledgments.
        public void PlayRepair(bool completed = true)
        {
            if (!CanPlay) return;
            if (completed && realistic && combat != null && combat.RepairDone()) return;
            Play(tones["repair"], .55f, 1);
        }

        public void PlayGooPump(int stroke)
        {
            if (!CanPlay || stroke < 1 || stroke > gooPumps.Length) return;
            Play(gooPumps[stroke - 1], .34f + .025f * stroke, 1);
        }

        public void PlayGooPop()
        {
            if (CanPlay) Play(gooPop, .59f, 1);
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            // Prefer idle voice; bounded round-robin replacement under sustained fire.
            int chosen = nextVoice;
            for (int i = 0; i < TransientVoices; i++)
            { int candidate = (nextVoice+i)%TransientVoices; if (!transients[candidate].isPlaying) { chosen = candidate; break; } }
            nextVoice = (chosen+1)%TransientVoices;
            var source = transients[chosen]; source.Stop(); source.clip = clip;
            transientGains[chosen] = Mathf.Clamp01(volume); source.pitch = pitch; source.volume = 0; source.Play(); UpdateMix();
        }
        void UpdateMix()
        {
            // Priority is audible, not merely a voice-virtualization hint. The
            // current warning ducks the whole effects bus; breath also makes room
            // by gently lowering ordinary weapon/impact transients and boost.
            float warning = alarmVoice.isPlaying ? masterVolume*warningVolume : 0;
            bool focused = roarVoice.isPlaying || breathVoice.isPlaying;
            float duck = warning > 0 ? .45f : 1;
            float background = focused ? .70f : 1;
            float sum = 0;
            for (int i=0;i<TransientVoices;i++) if (transients[i].isPlaying) sum += transientGains[i]*background;
            if (engineVoice.isPlaying) sum += engineGain*background;
            if (roarVoice.isPlaying) sum += roarGain;
            if (breathVoice.isPlaying) sum += 1;
            if (bedVoice.isPlaying) sum += bedGain*background;
            bool recorded = RecordedFlight;
            if (recorded && fastAirVoice.isPlaying) sum += flightMix.FastAirGain*background;
            if (recorded && turbineVoice.isPlaying) sum += flightMix.EngineGain*background;
            if (whooshVoice.isPlaying) sum += whooshGain*background;
            float effectGain = masterVolume*effectsVolume*duck;
            // All prepared recordings peak below0.54 and local synth below0.65.
            // A conservative0.8 peak bound leaves margin for sample interpolation.
            // Even coherent worst-case voice summing is kept below0.90 FS.
            float budget = Mathf.Max(0,(.90f-warning*.8f)/.8f);
            float scale = Mathf.Min(1,budget/Mathf.Max(.0001f,sum*effectGain));
            effectGain *= scale;
            alarmVoice.volume = warning;
            for (int i=0;i<TransientVoices;i++) transients[i].volume = transientGains[i]*background*effectGain;
            engineVoice.volume = engineGain*background*effectGain;
            roarVoice.volume = roarGain*effectGain;
            breathVoice.volume = effectGain;
            bedVoice.volume = bedGain*background*effectGain;
            whooshVoice.volume = whooshGain*background*effectGain;
            fastAirVoice.volume = recorded ? flightMix.FastAirGain*background*effectGain : 0;
            turbineVoice.volume = recorded ? flightMix.EngineGain*background*effectGain : 0;
        }
        /// <summary>Start a loop once, each at its own point in the file so equal-length loops never line up.</summary>
        static void StartLoop(AudioSource voice, AudioClip clip, int layer)
        {
            if (voice.isPlaying && voice.clip == clip) return;
            voice.Stop(); voice.clip = clip; voice.volume = 0;
            voice.timeSamples = Mathf.Clamp((int)(clip.samples * FlightSoundMix.StartOffset(layer)), 0, Mathf.Max(0, clip.samples - 1));
            voice.Play();
        }
        void StopAll()
        {
            if (combat != null) combat.StopAll();
            foreach (var source in transients) if (source != null) source.Stop();
            if (alarmVoice != null) alarmVoice.Stop();
            if (engineVoice != null) { engineVoice.Stop(); engineVoice.volume = 0; }
            if (breathVoice != null) breathVoice.Stop();
            if (roarVoice != null) roarVoice.Stop();
            if (bedVoice != null) { bedVoice.Stop(); bedVoice.volume = 0; }
            if (whooshVoice != null) whooshVoice.Stop();
            if (fastAirVoice != null) { fastAirVoice.Stop(); fastAirVoice.volume = 0; }
            if (turbineVoice != null) { turbineVoice.Stop(); turbineVoice.volume = 0; }
            engineGain = roarGain = bedGain = whooshGain = 0; flightMix.Reset(); wasBraking = false;
        }
        void ReplaceTone(string key, AudioClip clip)
        {
            if (tones.TryGetValue(key,out AudioClip old)) { synthesized.Remove(old); Destroy(old); }
            tones[key] = clip;
        }
        // Stroke zero is the rupture. A short compressed-air thump drives a
        // damped spray of liquid bubbles. Their pitch rises as each collapses.
        static float[] GooSample(int stroke)
        {
            const int rate = DogfightSynth.Rate;
            bool burst = stroke == 0;
            uint seed = (uint)(8147 + stroke * 173);
            var data = DogfightSynth.Thump(burst ? .36f : .25f, burst ? 190 : 325 + 24 * stroke,
                burst ? 62 : 140, seed, rate, burst ? .52f : .31f);
            void Bubble(float start, float hz, float level, float decay)
            {
                int at = (int)(start * rate);
                for (int i = at; i < data.Length && i - at < 6 * decay * rate; i++)
                {
                    float t = (i - at) / (float)rate;
                    float weight = Mathf.Min(1, t * 850) * Mathf.Exp(-t / decay);
                    data[i] += level * weight * Mathf.Sin(2 * Mathf.PI * hz * t * (1 + .13f * t / decay));
                }
            }
            if (burst)
            {
                Bubble(.002f, 112, .47f, .032f);
                Bubble(.009f, 468, .28f, .014f);
                Bubble(.061f, 227, .19f, .023f);
                Bubble(.112f, 820, .12f, .012f);
                Bubble(.178f, 372, .09f, .016f);
            }
            else
            {
                Bubble(.014f, 186 + stroke * 19, .24f, .022f);
                Bubble(.062f - .004f * stroke, 535 - stroke * 40, .16f, .014f);
                Bubble(.108f, 294 + stroke * 34, .20f, .017f);
                Bubble(.157f + .003f * stroke, 685 + stroke * 29, .10f, .009f);
            }

            float fast = 0, slow = 0, peak = 0;
            for (int i = 0; i < data.Length; i++)
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                float noise = seed / 2147483648f - 1;
                fast += .46f * (noise - fast);
                slow += .14f * (noise - slow);
                float t = i / (float)rate;
                float vent = burst ? .42f * Mathf.Exp(-24 * t) : .22f * Mathf.Min(1, 35 * t) * Mathf.Exp(-10 * t);
                data[i] += (fast - slow) * vent;
                data[i] *= Mathf.Min(1, 900 * t) * Mathf.Min(1, (data.Length - i - 1) / (.02f * rate));
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            float gain = .58f / Mathf.Max(peak, .001f);
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
            return data;
        }

        AudioClip WeaponCue(string name, AudioClip recording, bool missile)
        {
            const int rate = 48000;
            float duration = missile ? .48f : .27f;
            var data = new float[Mathf.CeilToInt(duration*rate)];
            float[] recorded = null;
            if (recording != null)
            {
                var samples = new float[recording.samples*recording.channels];
                if (recording.GetData(samples,0)) recorded = samples;
            }
            double phase = 0; uint seed = 51911; float filtered = 0, peak = 0;
            float[] thump = realistic ? DogfightSynth.Thump(duration, missile ? 150 : 210, missile ? 55 : 70, missile ? 6113u : 7121u, rate, 1) : null;
            for (int i=0;i<data.Length;i++)
            {
                float t = i/(float)rate, p = t/duration;
                phase += 2*Math.PI*Mathf.Lerp(missile ? 78 : 112,missile ? 38 : 48,p)/rate;
                seed = unchecked(seed*1664525u+1013904223u);
                float noise = seed/4294967296f*2-1;
                filtered += (noise-filtered)*.12f;
                float sample = 0;
                if (recorded != null)
                {
                    int index = Mathf.Min(recording.samples-1,(int)(t*recording.frequency*(missile ? .9f : 1.2f)));
                    for (int c=0;c<recording.channels;c++) sample += recorded[index*recording.channels+c]/recording.channels;
                }
                float body = realistic ? (thump != null && i < thump.Length ? thump[i]*.42f : 0)
                    : (float)(Math.Sin(phase)*.32+Math.Sin(phase*1.98)*.10)*Mathf.Exp(-t*(missile ? 7 : 15));
                float ignition = (noise-filtered)*.12f*Mathf.Exp(-t*65)+filtered*.20f*Mathf.Exp(-t*9);
                float envelope = Mathf.Min(1,t/.0025f)*Mathf.Min(1,(duration-t)/.05f);
                data[i] = (body+ignition+sample*.9f)*envelope;
                peak = Mathf.Max(peak,Mathf.Abs(data[i]));
            }
            float gain = .62f/Mathf.Max(.001f,peak);
            for (int i=0;i<data.Length;i++) data[i] *= gain;
            var clip = AudioClip.Create(name,data.Length,1,rate,false); clip.SetData(data,0); synthesized.Add(clip); return clip;
        }
        AudioClip Tone(string name, float duration, float fromHz, float toHz, float gain, int pulses, float noiseMix = 0)
        {
            const int rate = 24000;
            var data = new float[Mathf.CeilToInt(duration*rate)];
            double phase = 0; uint seed = 73031;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i/(float)rate, progress = t/duration;
                phase += 2*Math.PI*Mathf.Lerp(fromHz,toHz,progress)/rate;
                float envelope = Mathf.Min(1,t/.008f)*Mathf.Min(1,(duration-t)/.035f);
                float pulse = Mathf.Repeat(progress*pulses,1);
                envelope *= pulse < .74f ? Mathf.Min(1,pulse/.07f)*Mathf.Min(1,(.74f-pulse)/.08f) : 0;
                seed = unchecked(seed*1664525u+1013904223u);
                float noise = seed/4294967296f*2-1;
                float harmonic = (float)(Math.Sin(phase)*.75+Math.Sin(phase*2)*.15);
                data[i] = Mathf.Clamp((harmonic*(1-noiseMix)+noise*noiseMix)*envelope*gain,-.85f,.85f);
            }
            var clip = AudioClip.Create(name,data.Length,1,rate,false); clip.SetData(data,0); synthesized.Add(clip); return clip;
        }
        void OnDestroy()
        {
            StopAll(); foreach (var clip in synthesized) if (clip != null) Destroy(clip);
            synthesized.Clear(); tones.Clear();
        }
    }
}
