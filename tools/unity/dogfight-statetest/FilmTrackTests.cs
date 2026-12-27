using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using SpaceDragon;
using SpaceDragon.Dogfight;

public class FilmTrackTests
{
    static float[] Block() => new float[1600];

    static byte[] Recording(short channels, params short[] values)
    {
        using var memory = new MemoryStream();
        using var writer = new BinaryWriter(memory);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + values.Length * 2);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(channels);
        writer.Write(48000);
        writer.Write(96000 * channels);
        writer.Write((short)(2 * channels));
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(values.Length * 2);
        foreach (short value in values) writer.Write(value);
        return memory.ToArray();
    }

    [Test]
    public void ReadsFlightAndCombatPcmFromWavRatherThanDeviceMetadata()
    {
        var mono = Recording(1, -32768, 0, 16384);
        var stereo = Recording(2, 8192, -32768, 0, 16384);
        Assert.That(FilmTrack.DecodeRecording(mono, 1), Is.EqualTo(new[] { -1f, 0, .5f }));
        Assert.That(FilmTrack.DecodeRecording(stereo, 2), Is.EqualTo(new[] { .25f, -1f, 0, .5f }));
        Assert.Throws<ArgumentException>(() => FilmTrack.DecodeRecording(stereo, 1));
        Assert.Throws<ArgumentException>(() => FilmTrack.DecodeRecording(stereo[..^4], 2));
        Assert.Throws<ArgumentException>(() => FilmTrack.DecodeRecording(Recording(2, 1, 2, 3), 2));
        Assert.Throws<ArgumentException>(() => FilmTrack.DecodeRecording(Recording(1, 0, 0), 1));
        mono[24] = 0;
        Assert.Throws<ArgumentException>(() => FilmTrack.DecodeRecording(mono, 1));
        Assert.Throws<ArgumentException>(() => FilmTrack.DecodeRecording(new byte[131], 1));
    }

    [Test]
    public void StereoClipRetainsBothChannelsPitchAndLevelAndStopsWithoutRepeating()
    {
        var track = new FilmTrack(new[] { 1f, -.5f, 0, .5f }, 2, 48000, false);
        var data = Block();
        track.Mix(data, .5f, .5f);
        Assert.That(data[..10], Is.EqualTo(new[] { .5f, -.25f, .25f, 0, 0, .25f, 0, .25f, 0, 0 }));
        Assert.True(track.Audible);
        Assert.False(track.Playing);
        track.Mix(Block(), 1, 1);
        Assert.False(track.Audible);
    }

    [Test]
    public void LoopWrapInterpolatesFromTheRequestedSampleOffset()
    {
        var track = new FilmTrack(new[] { 1f, -1f }, 1, 24000, true, 1);
        var data = Block();
        track.Mix(data, 1, .25f, 1);
        Assert.That(data[..8], Is.EqualTo(new[] { 0f, -.25f, 0, 0, 0, .25f, 0, 0 }));
        Assert.True(track.Playing);
        Assert.Throws<ArgumentException>(() => track.Mix(new float[1598], 1, 1));
        Assert.Throws<ArgumentException>(() => track.Mix(Block(), float.NaN, 1));
    }

    [Test]
    public void RoadLoopRetainsFractionalPositionAcrossCutsAndFreezesWhilePaused()
    {
        var samples = new float[22050];
        samples[1102] = 1;
        var voice = new FilmChannel();
        voice.Start(new FilmTrack(samples, 1, 22050, true));
        voice.Mix(Block(), 1, 1, 0, 0);
        voice.Paused = true;
        Assert.False(voice.Playing);
        voice.Mix(Block(), 1, 1, 0, 0);
        voice.Paused = false;
        // 62 discarded pictures + the first retained one = 1.05 simulated seconds.
        for (int frame = 0; frame < 62; frame++) voice.Mix(Block(), 1, 1, 0, 0);
        var retained = Block();
        voice.Mix(retained, 1, 1, 0, 0);
        Assert.That(retained[0], Is.EqualTo(.5f).Within(1e-5f));
    }

    [Test]
    public void OverlappingFootfallsSumWhileOrdinaryPlayReplacesAndStopClears()
    {
        var voice = new FilmChannel();
        FilmTrack Cue(float volume) => new FilmTrack(new[] { 1f }, 1, 48000, true, 0, volume);
        voice.Start(Cue(.25f));
        voice.Start(Cue(.5f), true);
        var data = Block();
        voice.Mix(data, 1, .5f, 0, 0);
        Assert.AreEqual(.375f, data[0]);
        voice.Start(Cue(.125f));
        Assert.False(voice.Audible);
        voice.Mix(data, 1, 1, 0, 0);
        Assert.AreEqual(.5f, data[0]);
        voice.Stop();
        Assert.False(voice.Audible);
        Assert.False(voice.Playing);
    }

    [Test]
    public void PassingVehicleLowPassAndDirectionAreAppliedToTheGameSignal()
    {
        var track = new FilmTrack(new[] { 1f, -1f }, 1, 48000, true);
        var data = Block();
        track.Mix(data, 1, 1, -1, 1100);
        Assert.That(data[0], Is.InRange(.1f, .15f));
        Assert.That(data[1], Is.Zero);
        Assert.That(Math.Abs(data[^2]), Is.LessThan(.1f));
    }

    [Test]
    public void DogfightHandoverProducesThreeAudibleLoopsAndSilentVoicesCannotPass()
    {
        FlightSoundMix.Targets(.55f, false, false, out float slow, out float fast, out float engine,
            out float slowPitch, out float fastPitch, out float enginePitch);
        var data = Block();
        foreach (var (gain, pitch) in new[] { (slow, slowPitch), (fast, fastPitch), (engine, enginePitch) })
        {
            var track = new FilmTrack(new[] { 1f, .25f }, 1, 48000, true);
            track.Mix(data, pitch, gain);
            Assert.True(track.Audible);
            track.Mix(data, pitch, 0);
            Assert.False(track.Audible);
        }
        Assert.That(data[0], Is.EqualTo(slow + fast + engine).Within(1e-6f));
        var muted = new FilmTrack(new float[800], 1, 48000, true);
        muted.Mix(data, 1, 1);
        Assert.False(muted.Audible);
    }
}
