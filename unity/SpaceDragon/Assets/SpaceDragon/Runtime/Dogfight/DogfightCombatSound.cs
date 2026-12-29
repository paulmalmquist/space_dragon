using System;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Same binding as DogfightAudio: films record the game mix through FilmVoice.
using AudioSource = SpaceDragon.FilmVoice;
using AudioClip = SpaceDragon.FilmSample;
#endif

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// The Dogfight combat set (SD-187): recorded and designed cues for the rapid-fire lasers,
    /// Maria's shield, countermeasures, repair puzzles, warnings, the flyer and the dragon's cabin.
    /// Every cue is a small PCM file in Resources/DogfightCombat, decoded into a clip at start, so
    /// films and the player hear the same samples. The fight code calls the hooks below; this class
    /// keeps no gameplay state and never decides timing, damage or rewards.
    ///
    /// It follows its sibling DogfightAudio: silent when sound is off or paused, and ducked while a
    /// cockpit warning plays. Off with -dogfightOldCombatSound, which restores the earlier sounds.
    /// </summary>
    public sealed class DogfightCombatSound : MonoBehaviour
    {
        const int TransientVoices = 6;
        public const string ResourceFolder = "DogfightCombat/";
        readonly AudioClip[] clips = new AudioClip[(int)CombatCue.Count];
        readonly AudioSource[] transients = new AudioSource[TransientVoices];
        readonly float[] transientGains = new float[TransientVoices];
        AudioSource shieldVoice, thrustVoice, cabinVoice;
        float shieldGain, shieldTarget, thrustGain, thrustTarget, cabinGain, cabinTarget;
        float warningClock, swarmClock, warningCloseness, swarmUrgency;
        bool warningOn, swarmOn, built;
        int shots, clicks, nextVoice;
        DogfightAudio host;

        /// <summary>Compare against the earlier sound: -dogfightOldCombatSound on the player's command line.</summary>
        public static bool TurnedOff
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                try { return Array.IndexOf(Environment.GetCommandLineArgs(), "-dogfightOldCombatSound") >= 0; }
                catch (Exception) { return false; }
#else
                return false; // The web player has no command line.
#endif
            }
        }

        /// <summary>How many of the set's cues loaded. The fight falls back to its earlier sound for any missing one.</summary>
        public int Loaded { get; private set; }
        public bool Has(CombatCue cue) => built && clips[(int)cue] != null;
        bool CanPlay => built && host != null && host.SoundEnabled && !host.IsPaused;

        void Awake()
        {
            host = GetComponent<DogfightAudio>();
            if (TurnedOff) return;
            for (int i = 0; i < (int)CombatCue.Count; i++)
            {
                var cue = (CombatCue)i;
                var asset = Resources.Load<TextAsset>(ResourceFolder + CombatSoundRules.FileName(cue));
                if (asset == null) continue;
                try
                {
                    float[] data = CombatSoundRules.Decode(asset.bytes, out int channels, out int rate);
                    var clip = AudioClip.Create("Combat." + CombatSoundRules.FileName(cue), data.Length / channels, channels, rate, false);
                    if (clip == null) continue;
                    clip.SetData(data, 0); clips[i] = clip; Loaded++;
                }
                catch (ArgumentException error) { Debug.LogWarning("Dogfight combat sound " + cue + ": " + error.Message); }
                Resources.UnloadAsset(asset);
            }
            for (int i = 0; i < TransientVoices; i++) transients[i] = Voice("Combat voice " + (i + 1), false);
            shieldVoice = Voice("Shield hum", true); thrustVoice = Voice("Flyer thrust", true); cabinVoice = Voice("Cabin room tone", true);
            built = true;
        }

        AudioSource Voice(string name, bool loop)
        {
            var node = new GameObject(name); node.transform.SetParent(transform, false);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var source = new FilmVoice(node);
#else
            var source = node.AddComponent<AudioSource>();
#endif
            source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0; source.dopplerLevel = 0;
            source.priority = loop ? 150 : 100; source.volume = 0;
            return source;
        }

        // ---------- Hooks for the fight code ----------

        /// <summary>One laser volley. The twin wing cannons fire together, the left take on the left and the
        /// right take on the right; a single bolt (twin false) alternates sides. Returns false when the set has
        /// no laser, so the caller can play its earlier cue.</summary>
        public bool LaserBolt(bool twin = true)
        {
            if (!Has(CombatCue.LaserLeft) || !Has(CombatCue.LaserRight)) return false;
            float pitch = CombatSoundRules.LaserPitch(shots);
            if (CanPlay)
            {
                if (twin) { Play(CombatCue.LaserLeft, .44f, pitch); Play(CombatCue.LaserRight, .44f, pitch * 1.012f); }
                else Play(CombatSoundRules.LaserTake(shots), .6f, pitch);
            }
            shots += twin ? 2 : 1;
            return true;
        }
        /// <summary>The wings lock from heat: a hiss and a power sag.</summary>
        public bool LaserOverheat() => Try(CombatCue.LaserOverheat, .6f);
        /// <summary>The flyer's palm blast.</summary>
        public bool RepulsorShot() => Try(CombatCue.RepulsorBlast, .6f);
        /// <summary>An enemy lock building on the dragon, one rising step per stage (0, 1, 2).</summary>
        public bool MissileLock(int step) => Try(CombatCue.MissileLock, .45f, CombatSoundRules.MissileLockPitch(step));
        /// <summary>A bolt lands. Shielded enemies ring instead of ticking.</summary>
        public bool LaserImpact(bool shielded) => Try(shielded ? CombatCue.ShieldImpact : CombatCue.LaserImpact, .5f);

        public bool ShieldUp() => Try(CombatCue.ShieldUp, .6f);
        /// <summary>Maria's shield level from 0 (down) to 1 (full). Call every frame while the shield exists.</summary>
        public void ShieldHum(float strength) => shieldTarget = CombatSoundRules.ShieldHumLevel(strength);
        public bool ShieldHit(float strength) => Try(CombatCue.ShieldHit, .4f + .3f * Mathf.Clamp01(strength), .96f + .08f * Mathf.Clamp01(strength));
        public bool ShieldDown() { shieldTarget = 0; return Try(CombatCue.ShieldDown, .65f); }

        public bool Countermeasure() => Try(CombatCue.Countermeasure, .7f);

        /// <summary>One correct step of a repair puzzle.</summary>
        public bool RepairClick() => Try(CombatCue.RepairClick, .5f, .97f + .02f * (clicks++ % 3));
        public bool TuneStep(int tick) => Try(CombatCue.RepairClick, .6f, .76f + Mathf.Clamp(tick, 0, 7) * .1f);
        public bool RepairWrong() => Try(CombatCue.RepairWrong, .5f);
        public bool RepairDone() => Try(CombatCue.RepairDone, .6f);

        /// <summary>A missile is tracking the dragon; closeness 0 far to 1 about to hit. Off when it's gone.</summary>
        public void MissileWarning(bool on, float closeness = 0)
        {
            if (on && !warningOn) warningClock = 0;
            warningOn = on && Has(CombatCue.MissileWarning); warningCloseness = closeness;
        }

        /// <summary>The flyer's suit jets while a family member is outside. Throttle 0 to 1; negative stops them.</summary>
        public void FlyerThrust(float throttle) => thrustTarget = throttle < 0 ? 0 : CombatSoundRules.FlyerThrustLevel(throttle);
        public bool FlyerDash() => Try(CombatCue.FlyerDash, .6f);
        /// <summary>The swarm clock while someone is outside: urgency 0 to 1 speeds the ticks. Off when they're back.</summary>
        public void SwarmClock(bool on, float urgency = 0) { swarmOn = on && Has(CombatCue.SwarmTick); swarmUrgency = urgency; }

        /// <summary>True in the views from inside the dragon (cockpit, cabin), false in the chase and flyer views.</summary>
        public void CabinTone(bool inside) => cabinTarget = inside ? CombatSoundRules.CabinToneLevel : 0;

        public bool HyperspaceSpool() => Try(CombatCue.HyperspaceSpool, .7f);
        public bool HyperspaceJump() => Try(CombatCue.HyperspaceJump, .8f);

        /// <summary>The recorded cockpit warning for an alarm, or null to keep DogfightAudio's chime. DogfightAudio
        /// plays it on its own alarm voice, so the warning's priority, repeat rate and the ducking stay as they were.
        /// The clip stays owned by this component.</summary>
        public AudioClip AlarmClip(DogfightAlarm alarm)
        {
            var cue = CombatSoundRules.AlarmCue(alarm);
            return cue != CombatCue.Count && Has(cue) ? clips[(int)cue] : null;
        }
        /// <summary>The cockpit tone when tracking starts and when the lock is made.</summary>
        public bool LockTone() => Try(CombatCue.LockTone, .45f);
        public bool LockConfirmed() => Try(CombatCue.LockConfirmed, .55f);
        /// <summary>An enemy enters: each role has its own arrival.</summary>
        public bool EnemyArrival(EnemyRole role) => Try(CombatSoundRules.ArrivalCue(role), role == EnemyRole.Racer ? .7f : .55f);

        /// <summary>Silence everything at once, as on a loss or a scene change.</summary>
        public void StopAll()
        {
            foreach (var v in transients) if (v != null) v.Stop();
            if (shieldVoice != null) { shieldVoice.Stop(); shieldVoice.volume = 0; }
            if (thrustVoice != null) { thrustVoice.Stop(); thrustVoice.volume = 0; }
            if (cabinVoice != null) { cabinVoice.Stop(); cabinVoice.volume = 0; }
            shieldGain = thrustGain = cabinGain = shieldTarget = thrustTarget = cabinTarget = 0;
            warningOn = swarmOn = false;
        }

        // ---------- Mixing ----------

        bool Try(CombatCue cue, float gain, float pitch = 1)
        {
            if (!Has(cue)) return false;
            if (CanPlay) Play(cue, gain, pitch);
            return true;
        }

        void Play(CombatCue cue, float gain, float pitch)
        {
            int chosen = nextVoice;
            for (int i = 0; i < TransientVoices; i++)
            { int candidate = (nextVoice + i) % TransientVoices; if (!transients[candidate].isPlaying) { chosen = candidate; break; } }
            nextVoice = (chosen + 1) % TransientVoices;
            var voice = transients[chosen]; voice.Stop(); voice.clip = clips[(int)cue]; voice.pitch = pitch;
            transientGains[chosen] = Mathf.Clamp01(gain); voice.volume = 0; voice.Play(); UpdateMix();
        }

        void Update()
        {
            if (!built) return;
            // The host stops all nine voices synchronously on pause, mute and reset.
            if (!CanPlay) return;
            float dt = Mathf.Min(Time.deltaTime, .25f);
            shieldGain = Mathf.MoveTowards(shieldGain, shieldTarget, dt * 1.5f);
            thrustGain = Mathf.MoveTowards(thrustGain, thrustTarget, dt * 2.5f);
            cabinGain = Mathf.MoveTowards(cabinGain, cabinTarget, dt * .8f);
            Hold(shieldVoice, CombatCue.ShieldHum, shieldGain);
            Hold(thrustVoice, CombatCue.FlyerThrust, thrustGain);
            Hold(cabinVoice, CombatCue.CabinTone, cabinGain);
            if (shieldVoice.isPlaying) shieldVoice.pitch = CombatSoundRules.ShieldHumPitch((shieldGain - .18f) / .32f);
            if (thrustVoice.isPlaying) thrustVoice.pitch = CombatSoundRules.FlyerThrustPitch((thrustGain - .12f) / .4f);
            if (warningOn && (warningClock -= dt) <= 0)
            { Play(CombatCue.MissileWarning, .45f, 1); warningClock = CombatSoundRules.MissileWarningInterval(warningCloseness); }
            if (swarmOn && (swarmClock -= dt) <= 0)
            { Play(CombatCue.SwarmTick, .35f, 1 + .1f * Mathf.Clamp01(swarmUrgency)); swarmClock = CombatSoundRules.SwarmTickInterval(swarmUrgency); }
            UpdateMix();
        }

        void Hold(AudioSource voice, CombatCue cue, float gain)
        {
            if (gain <= .001f) { if (voice.isPlaying) voice.Stop(); return; }
            if (!voice.isPlaying && clips[(int)cue] != null) { voice.clip = clips[(int)cue]; voice.volume = 0; voice.Play(); }
        }

        void UpdateMix()
        {
            float sum = shieldGain + thrustGain + cabinGain;
            for (int i = 0; i < TransientVoices; i++) if (transients[i].isPlaying) sum += transientGains[i];
            float bus = CombatSoundRules.BusScale(sum, host != null && host.AlarmVoices > 0);
            for (int i = 0; i < TransientVoices; i++) transients[i].volume = transientGains[i] * bus;
            shieldVoice.volume = shieldGain * bus; thrustVoice.volume = thrustGain * bus; cabinVoice.volume = cabinGain * bus;
        }

#if UNITY_EDITOR
        /// <summary>Editor play mode only: every cue in turn, loops for three seconds each, for listening (prompt 27).</summary>
        [ContextMenu("Audition the combat set")]
        void Audition() { if (built) StartCoroutine(AuditionAll()); }
        System.Collections.IEnumerator AuditionAll()
        {
            for (int i = 0; i < (int)CombatCue.Count; i++)
            {
                var cue = (CombatCue)i;
                if (!Has(cue)) continue;
                Debug.Log("Audition: " + CombatSoundRules.FileName(cue));
                if (cue == CombatCue.ShieldHum) { ShieldHum(1); yield return new WaitForSeconds(3); ShieldHum(0); }
                else if (cue == CombatCue.FlyerThrust) { FlyerThrust(1); yield return new WaitForSeconds(3); FlyerThrust(-1); }
                else if (cue == CombatCue.CabinTone) { CabinTone(true); yield return new WaitForSeconds(4); CabinTone(false); }
                else if (cue == CombatCue.LaserLeft) { for (int shot = 0; shot < 8; shot++) { LaserBolt(); yield return new WaitForSeconds(1f / 7); } }
                else if (cue == CombatCue.LaserRight) continue;
                else if (CanPlay) Play(cue, .6f, 1);
                yield return new WaitForSeconds(1.5f);
            }
        }
#endif

        void OnDestroy()
        {
            StopAll();
            foreach (var clip in clips) if (clip != null) Destroy(clip);
        }
    }
}
