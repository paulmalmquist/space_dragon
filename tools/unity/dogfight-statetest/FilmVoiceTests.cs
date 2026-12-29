using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpaceDragon;
using SpaceDragon.Dogfight;
using UnityEngine;

[NonParallelizable]
public class FilmVoiceTests
{
    [SetUp, TearDown]
    public void Clear()
    {
        GameObject.Outputs.Clear();
        OfflineFilm.Reset();
    }

    static AudioClip Cue(string name, int channels = 1)
    {
        var clip = AudioClip.Create(name, 4800, channels, 48000, false);
        clip.SetData(Enumerable.Repeat(.25f, clip.samples * channels).ToArray(), 0);
        if (OfflineFilm.GameMix)
        {
            OfflineFilm.Recordings.Add(clip, (clip.Buffer, channels));
            // No native PCM and no device-dependent sample metadata.
            clip.Buffer = null;
            clip.samples = clip.frequency = clip.channels = 0;
        }
        return clip;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void RealFlightEventsReachTheSelectedOutputOnly(bool film)
    {
        OfflineFilm.GameMix = film;
        var game = new DogfightAudio();
        var loops = new[] { Cue("slow"), Cue("fast"), Cue("engine") };
        game.Configure(Cue("roar-v002", 2), Cue("breath-v002", 2), Cue("blast-v002", 2),
            Cue("metal-v002", 2), Cue("boost-v002", 2));
        Assert.True(game.HasUpgradedRecordedCues);
        var roll = Cue("roll");
        var brake = Cue("brake");
        game.ConfigureRecordedFlight(loops[0], loops[1], loops[2], roll, brake);
        game.UseRecordedFlight(true);
        game.UseRealisticSound(true);
        game.SetEnabled(true);
        game.PlayRoll();
        game.Tick(1f / 60, false, .5f, .1f, true);
        var data = new float[1600];
        if (film)
        {
            Assert.IsEmpty(GameObject.Outputs);
            Assert.False(game.RecordedLoopsPlaying);
            Assert.False(game.RecordedBrakePlaying);
            Assert.False(game.RecordedRollPlaying);
            OfflineFilm.Mix(data);
            Assert.True(data.Any(value => value > 0));
        }
        else
        {
            OfflineFilm.Mix(data);
            Assert.False(data.Any(value => value != 0));
            var playing = GameObject.Outputs.Where(source => source.isPlaying).ToList();
            CollectionAssert.AreEquivalent(loops.Concat(new[] { roll, brake }), playing.Select(source => source.clip));
            for (int layer = 0; layer < loops.Length; layer++)
            {
                var source = playing.Single(voice => voice.clip == loops[layer]);
                Assert.True(source.loop);
                Assert.AreEqual((int)(loops[layer].samples * FlightSoundMix.StartOffset(layer)), source.timeSamples);
                Assert.Positive(source.volume);
            }
        }
        Assert.True(game.RecordedLoopsPlaying);
        Assert.True(game.RecordedBrakePlaying);
        Assert.True(game.RecordedRollPlaying);
        game.SetPaused(true);
        Assert.Zero(game.LiveVoices);
    }

    [Test]
    public void UnregisteredSoundCannotSilentlyFallBackToDeviceReads()
    {
        var missing = Cue("unregistered");
        OfflineFilm.GameMix = true;
        Assert.Throws<InvalidOperationException>(() => { FilmSample sample = missing; });
    }

    [Test]
    public void RoadOneShotTracksTheListenerAndKeepsTheGamesLinearRolloff()
    {
        OfflineFilm.GameMix = true;
        var source = new FilmVoice(new GameObject("porch")) {
            spatialBlend = 1, minDistance = 1, maxDistance = 11,
            rolloffMode = AudioRolloffMode.Linear
        };
        source.transform.position = Vector3.right * 6;
        source.PlayOneShot(Cue("latch"), .5f);
        var data = new float[1600];
        OfflineFilm.Mix(data);
        Assert.Zero(data[0]);
        Assert.AreEqual(.0625f, data[1]);
        source.Pause();
        Assert.False(source.isPlaying);
        source.UnPause();
        OfflineFilm.Ear.position = Vector3.right * 12;
        OfflineFilm.Mix(data);
        Assert.AreEqual(.0625f, data[0]);
        Assert.AreEqual(.0625f, data[1]);
    }
}

// Call-recording stand-ins for the two outputs. No sound hardware or Unity required.
namespace SpaceDragon
{
    static class OfflineFilm
    {
        public static bool GameMix;
        public static Transform Ear;
        public static event Action<float[]> RenderVoices;
        public static readonly Dictionary<AudioClip, (float[] data, int channels)> Recordings =
            new Dictionary<AudioClip, (float[] data, int channels)>();
        public static void Mix(float[] output) => RenderVoices?.Invoke(output);
        public static void Reset()
        {
            GameMix = false;
            Ear = new Transform();
            RenderVoices = null;
            Recordings.Clear();
        }
    }
}

namespace UnityEngine
{
    public class Transform
    {
        public Vector3 position;
        public Vector3 right => Vector3.right;
        public void SetParent(Transform parent, bool keep) { }
    }
    public class MonoBehaviour : Object
    {
        public readonly Transform transform = new Transform();
        GameObject owner;
        // A component made with `new` gets its own object on first use; AddComponent shares the caller's.
        public GameObject gameObject
        {
            get { if (owner == null) { owner = new GameObject("shim"); owner.Components.Add(this); } return owner; }
            internal set => owner = value;
        }
        public T GetComponent<T>() where T : class
        {
            foreach (var component in gameObject.Components) if (component is T match) return match;
            return null;
        }
    }
    public class GameObject
    {
        public static readonly List<AudioSource> Outputs = new List<AudioSource>();
        public readonly List<object> Components = new List<object>();
        public GameObject(string name) { }
        public bool activeInHierarchy => true;
        public readonly Transform transform = new Transform();
        public T AddComponent<T>() where T : new()
        {
            var component = new T();
            if (component is AudioSource source) Outputs.Add(source);
            if (component is MonoBehaviour behaviour) { behaviour.gameObject = this; Components.Add(behaviour); }
            return component;
        }
    }
    public class TextAsset : Object { public byte[] bytes; }
    public static class Resources
    {
        public static readonly Dictionary<string, Object> Files = new Dictionary<string, Object>();
        public static T Load<T>(string path) where T : Object => Files.TryGetValue(path, out var found) ? found as T : null;
        public static void UnloadAsset(Object asset) { }
    }
    public static class Time { public static float deltaTime = 1 / 60f; }
    public class AudioClip : Object
    {
        public int samples, channels, frequency;
        public float[] Buffer;
        public static AudioClip Create(string name, int samples, int channels, int frequency, bool stream) =>
            new AudioClip { name = name, samples = samples, channels = channels, frequency = frequency };
        public bool SetData(float[] data, int offset) { Buffer = data; return true; }
        public bool GetData(float[] data, int offset) { Buffer.CopyTo(data, offset); return true; }
    }
    public enum AudioRolloffMode { Linear }
    public class AudioSource
    {
        public AudioClip clip;
        public int timeSamples, priority;
        public bool loop, playOnAwake, isPlaying;
        public float volume = 1, pitch = 1, dopplerLevel, spatialBlend, spread, minDistance, maxDistance;
        public AudioRolloffMode rolloffMode;
        public void Play() => isPlaying = true;
        public void PlayOneShot(AudioClip cue, float gain) => isPlaying = true;
        public void Stop() => isPlaying = false;
        public void Pause() => isPlaying = false;
        public void UnPause() => isPlaying = true;
    }
}
