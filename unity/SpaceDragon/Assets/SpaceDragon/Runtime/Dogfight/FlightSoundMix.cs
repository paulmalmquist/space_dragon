using System;

namespace SpaceDragon.Dogfight
{
    /// <summary>
    /// How loud and how high the recorded flight loops play at a given speed (SD-157). Three loops run
    /// at once: slow air, fast air and the engine. The two air loops trade places across the middle of
    /// the speed range on an equal-power curve, so the air never dips or jumps where one hands over to
    /// the other. The engine reads the same 0-to-1 speed as the exhaust flames, so what you hear and
    /// what you see rise together. Plain C# with no engine types, so it is tested outside Unity.
    /// </summary>
    public sealed class FlightSoundMix
    {
        /// <summary>Where the slow air starts handing over to the fast air, and where it is done.</summary>
        public const float HandoverFrom = .22f, HandoverTo = .82f;

        public float SlowAirGain { get; private set; }
        public float FastAirGain { get; private set; }
        public float EngineGain { get; private set; }
        public float SlowAirPitch { get; private set; } = 1;
        public float FastAirPitch { get; private set; } = 1;
        public float EnginePitch { get; private set; } = 1;
        bool started;

        /// <summary>Total air loudness at a speed, before it is split between the two air loops.</summary>
        public static float AirLevel(float speed01, bool boosting) => .17f + .21f * Clamp01(speed01) + (boosting ? .06f : 0);

        /// <summary>0 while only the slow air plays, 1 once only the fast air plays, smooth between.</summary>
        public static float Handover(float speed01)
        {
            float x = Clamp01((Clamp01(speed01) - HandoverFrom) / (HandoverTo - HandoverFrom));
            return x * x * (3 - 2 * x);
        }

        public static void Targets(float speed01, bool boosting, bool braking,
            out float slowGain, out float fastGain, out float engineGain, out float slowPitch, out float fastPitch, out float enginePitch)
        {
            float speed = Clamp01(float.IsNaN(speed01) ? 0 : speed01), air = AirLevel(speed, boosting), handover = Handover(speed);
            // Equal power: slow² + fast² stays air², so the loudness you hear doesn't sag mid-handover.
            slowGain = air * (float)Math.Cos(handover * Math.PI * .5);
            fastGain = air * (float)Math.Sin(handover * Math.PI * .5);
            slowPitch = .9f + .2f * speed;
            fastPitch = .9f + .16f * speed + (boosting ? .03f : 0);
            // Same value as the engine flames (DragonPresentation.SetPropulsion), so sound and sight agree.
            engineGain = (.08f + .16f * speed + (boosting ? .11f : 0)) * (braking ? .55f : 1);
            enginePitch = .8f + .3f * speed + (boosting ? .07f : 0) - (braking ? .06f : 0);
        }

        /// <summary>Ease toward this frame's targets. Rates are per second, so any frame rate gives the same sweep.</summary>
        public void Tick(float dt, float speed01, bool boosting, bool braking)
        {
            Targets(speed01, boosting, braking, out float slow, out float fast, out float engine, out float slowPitch, out float fastPitch, out float enginePitch);
            if (!started || dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                if (started) return;
                // The first frame starts at the targets: no fade-in from silence on the first frame of flight.
                SlowAirGain = slow; FastAirGain = fast; EngineGain = engine;
                SlowAirPitch = slowPitch; FastAirPitch = fastPitch; EnginePitch = enginePitch; started = true; return;
            }
            dt = Math.Min(dt, .25f);
            // A first-order ease with exact decay: the same distance covered whether it's one long frame or many short ones.
            float gainEase = 1 - (float)Math.Exp(-dt * 3.2), pitchEase = 1 - (float)Math.Exp(-dt * 2.4);
            SlowAirGain += (slow - SlowAirGain) * gainEase; FastAirGain += (fast - FastAirGain) * gainEase;
            EngineGain += (engine - EngineGain) * gainEase;
            SlowAirPitch += (slowPitch - SlowAirPitch) * pitchEase; FastAirPitch += (fastPitch - FastAirPitch) * pitchEase;
            EnginePitch += (enginePitch - EnginePitch) * pitchEase;
        }

        public void Reset() { started = false; SlowAirGain = FastAirGain = EngineGain = 0; SlowAirPitch = FastAirPitch = EnginePitch = 1; }

        /// <summary>Where each loop starts reading, as a share of its length, so equal-length loops never line up.</summary>
        public static float StartOffset(int layer) => new[] { 0f, .37f, .61f }[Math.Abs(layer) % 3];

        static float Clamp01(float value) => value < 0 ? 0 : value > 1 ? 1 : value;
    }
}
