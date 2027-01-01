using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SpaceDragon;
using SpaceDragon.Dogfight;
using UnityEngine;

// The combat set (SD-187) through both outputs: the live player's AudioSources and the film mix.
[NonParallelizable]
public class CombatSoundFilmTests
{
    [SetUp, TearDown]
    public void Clear()
    {
        GameObject.Outputs.Clear();
        OfflineFilm.Reset();
        Resources.Files.Clear();
    }

    static byte[] CueFile(short channels, int frames, short level)
    {
        var data = new byte[CombatSoundRules.HeaderBytes + 2 * channels * frames];
        BitConverter.GetBytes(CombatSoundRules.Magic).CopyTo(data, 0);
        BitConverter.GetBytes(CombatSoundRules.Rate).CopyTo(data, 4);
        BitConverter.GetBytes(channels).CopyTo(data, 8);
        for (int i = 0; i < channels * frames; i++) BitConverter.GetBytes(level).CopyTo(data, CombatSoundRules.HeaderBytes + 2 * i);
        return data;
    }

    static AudioClip Plain(string name, int channels = 1)
    {
        var clip = AudioClip.Create(name, 4800, channels, 48000, false);
        clip.SetData(Enumerable.Repeat(.25f, clip.samples * channels).ToArray(), 0);
        if (OfflineFilm.GameMix) { OfflineFilm.Recordings.Add(clip, (clip.Buffer, channels)); clip.Buffer = null; }
        return clip;
    }

    static DogfightAudio Game(bool withSet)
    {
        if (withSet)
            for (int i = 0; i < (int)CombatCue.Count; i++)
                Resources.Files[DogfightCombatSound.ResourceFolder + CombatSoundRules.FileName((CombatCue)i)] =
                    new TextAsset { bytes = CueFile(2, 2400, 8000) };
        var game = new DogfightAudio();
        game.Configure(Plain("roar-v002", 2), Plain("breath-v002", 2), Plain("blast-v002", 2), Plain("metal-v002", 2), Plain("boost-v002", 2));
        // Unity calls Awake when the component is added; the stand-in engine doesn't, so call it here.
        typeof(DogfightCombatSound).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(game.Combat, null);
        game.UseRealisticSound(true);
        game.SetEnabled(true);
        return game;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ALaserVolleyPlaysBothRecordedCannonsInBothOutputs(bool film)
    {
        OfflineFilm.GameMix = film;
        var game = Game(true);
        Assert.AreEqual((int)CombatCue.Count, game.Combat.Loaded);
        game.PlayFire();
        var data = new float[1600];
        OfflineFilm.Mix(data);
        if (film) Assert.True(data.Any(value => value > 0), "the film hears the bolt");
        else
        {
            Assert.False(data.Any(value => value != 0));
            var playing = GameObject.Outputs.Where(source => source.isPlaying).ToList();
            // One volley is the twin wing cannons together, in place of the old fire cue, not on top of it.
            CollectionAssert.AreEquivalent(new[] { "Combat.laser-left", "Combat.laser-right" }, playing.Select(source => source.clip.name));
            Assert.True(playing.All(source => source.volume > 0));
        }
    }

    [Test]
    public void WithoutTheSetTheOldFireCuePlays()
    {
        var game = Game(false);
        Assert.Zero(game.Combat.Loaded);
        game.PlayFire();
        var playing = GameObject.Outputs.Where(source => source.isPlaying).ToList();
        Assert.AreEqual(1, playing.Count);
        StringAssert.Contains("plasma", playing[0].clip.name);
    }

    [Test]
    public void SoundOffOrPausedSilencesTheSetAndStopsItsLoops()
    {
        var game = Game(true);
        game.Combat.CabinTone(true);
        game.Combat.ShieldHum(1);
        var update = typeof(DogfightCombatSound).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int frame = 0; frame < 30; frame++) update.Invoke(game.Combat, null);
        Assert.AreEqual(2, GameObject.Outputs.Count(source => source.isPlaying && source.loop), "cabin and shield loops");
        game.SetPaused(true);
        update.Invoke(game.Combat, null);
        Assert.Zero(GameObject.Outputs.Count(source => source.isPlaying));
        Assert.True(game.Combat.LaserBolt(), "the set still answers for the cue");
        Assert.Zero(GameObject.Outputs.Count(source => source.isPlaying), "but nothing plays while paused");
    }

    [TestCase(DogfightAlarm.Caution, "cockpit-caution")]
    [TestCase(DogfightAlarm.Critical, "cockpit-critical")]
    [TestCase(DogfightAlarm.Incoming, "cockpit-incoming")]
    [TestCase(DogfightAlarm.HullEmergency, "cockpit-hull")]
    public void CockpitWarningsUseTheRecordedChimeOnTheAlarmVoice(DogfightAlarm alarm, string cue)
    {
        var game = Game(true);
        game.SetAlarm(alarm);
        game.Tick(.02f, false);
        Assert.AreEqual(1, game.AlarmVoices, "still one prioritized warning");
        Assert.AreEqual(1, GameObject.Outputs.Count(source => source.isPlaying && source.clip.name == "Combat." + cue));
    }

    [Test]
    public void WithoutTheSetTheWarningsKeepTheirChimes()
    {
        var game = Game(false);
        game.SetAlarm(DogfightAlarm.Incoming);
        game.Tick(.02f, false);
        Assert.AreEqual(1, game.AlarmVoices);
        Assert.AreEqual(1, GameObject.Outputs.Count(source => source.isPlaying && source.clip.name.Contains("incoming missile chime")));
        Assert.Zero(GameObject.Outputs.Count(source => source.isPlaying && source.clip.name.StartsWith("Combat.")));
    }

    [TestCase(EnemyRole.Fighter, "arrive-fighter")]
    [TestCase(EnemyRole.Racer, "arrive-racer")]
    [TestCase(EnemyRole.Grappler, "arrive-grappler")]
    [TestCase(EnemyRole.Gunship, "arrive-gunship")]
    public void EachEnemyRoleArrivesWithItsOwnSound(EnemyRole role, string cue)
    {
        var game = Game(true);
        game.PlayEnemyRole(role);
        var playing = GameObject.Outputs.Where(source => source.isPlaying).Select(source => source.clip.name).ToList();
        CollectionAssert.AreEqual(new[] { "Combat." + cue }, playing);
    }

    [Test]
    public void LockTonesComeFromTheSet()
    {
        var game = Game(true);
        game.PlayLockStart();
        game.PlayLockConfirmed();
        var playing = GameObject.Outputs.Where(source => source.isPlaying).Select(source => source.clip.name).ToList();
        CollectionAssert.AreEquivalent(new[] { "Combat.lock-tone", "Combat.lock-confirmed" }, playing);
    }
}
