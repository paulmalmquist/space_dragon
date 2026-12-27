#if DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace SpaceDragon.TownDrive.Runtime
{
    public sealed partial class TownDriveExperience
    {
        // Only the opt-in Windows development rehearsal may enter this path.
        // The application framebuffer includes URP, native HUD and mirrors.
        // No desktop, live microphone, player preferences or online sink.
        private sealed class JourneyFilm : IDisposable
        {
            public const int Fps = 30;
            public readonly MovieReport Report = new MovieReport();
            private readonly string folder;
            private readonly float previousDelta;
            private Texture2D frame;
            private FileStream audio;
            private byte[] buffer;
            private float[] pcm;
            private bool ownsAudio, disposed;
            private int lastFrame = -1;

            public JourneyFilm(string path)
            {
                folder = Path.Combine(path, "frames");
                if (Directory.Exists(folder)) throw new IOException("Capture needs a fresh frame directory.");
                Directory.CreateDirectory(folder);
                previousDelta = Time.captureDeltaTime;
                try
                {
                    Report.buildGuid = Application.buildGUID;
                    Report.unityVersion = Application.unityVersion;
                    Report.width = Screen.width;
                    Report.height = Screen.height;
                    Verify(Report.width == 1280 && Report.height == 720, "Expected a 1280 by 720 player window.");
                    frame = new Texture2D(Report.width, Report.height, TextureFormat.RGB24, false);
                    Time.captureFramerate = Fps;
                    Report.sampleRate = AudioSettings.outputSampleRate;
                    switch (AudioSettings.speakerMode)
                    {
                        case AudioSpeakerMode.Mono: Report.channels = 1; break;
                        case AudioSpeakerMode.Stereo: Report.channels = 2; break;
                        case AudioSpeakerMode.Quad: Report.channels = 4; break;
                        case AudioSpeakerMode.Surround: Report.channels = 5; break;
                        case AudioSpeakerMode.Mode5point1: Report.channels = 6; break;
                        case AudioSpeakerMode.Mode7point1: Report.channels = 8; break;
                    }
                    if (Report.channels > 0 && Report.sampleRate > 0 && AudioRenderer.Start())
                    {
                        ownsAudio = true;
                        audio = File.Open(Path.Combine(path, "game.f32le"), FileMode.CreateNew, FileAccess.Write);
                    }
                    else Debug.LogWarning("No supported game mix available. Capturing silent video.");
                }
                catch { Dispose(); throw; }
            }

            public void Capture()
            {
                Verify(lastFrame != Time.frameCount, "Duplicate player frame.");
                lastFrame = Time.frameCount;
                Verify(Screen.width == Report.width && Screen.height == Report.height, "Window changed during recording.");
                frame.ReadPixels(new Rect(0, 0, Report.width, Report.height), 0, 0, false);
                byte[] jpeg = frame.EncodeToJPG(94);
                Verify(jpeg != null && jpeg.Length > 4096, "Incomplete framebuffer capture.");
                string name = Report.frames.ToString("D6", System.Globalization.CultureInfo.InvariantCulture) + ".jpg";
                using (var output = File.Open(Path.Combine(folder, name), FileMode.CreateNew, FileAccess.Write))
                    output.Write(jpeg, 0, jpeg.Length);
                Report.frames++;
                if (!ownsAudio) return;
                int samples = AudioRenderer.GetSampleCountForCaptureFrame();
                if (samples == 0) return;
                int length = checked(samples * Report.channels);
                if (pcm == null || pcm.Length != length)
                {
                    pcm = new float[length];
                    buffer = new byte[checked(length * sizeof(float))];
                }
                using (var data = new NativeArray<float>(length, Allocator.Temp, NativeArrayOptions.UninitializedMemory))
                {
                    if (!AudioRenderer.Render(data))
                    {
                        StopAudio();
                        Report.samples = 0;
                        Debug.LogWarning("Game mixer recording stopped. Keeping silent video.");
                        return;
                    }
                    data.CopyTo(pcm);
                }
                Buffer.BlockCopy(pcm, 0, buffer, 0, buffer.Length);
                audio.Write(buffer, 0, buffer.Length);
                Report.samples += samples;
            }

            private void StopAudio()
            {
                if (ownsAudio) AudioRenderer.Stop();
                ownsAudio = false;
                audio?.Dispose();
                audio = null;
            }

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                StopAudio();
                Time.captureDeltaTime = previousDelta;
                if (frame != null) UnityEngine.Object.Destroy(frame);
            }
        }

        [Serializable] private sealed class MovieReport
        {
            public string buildGuid, unityVersion;
            public int fps = JourneyFilm.Fps, width, height, frames, channels, sampleRate, samples;
            public int street, turnIn, pickup, walkBack, lotExit, returned;
        }

        private JourneyFilm film;
        private void FinishFilm()
        {
            if (film == null) return;
            var record = film.Report;
            film.Dispose();
            film = null;
            Verify(0 < record.street && record.street < record.turnIn && record.turnIn < record.pickup &&
                record.pickup < record.walkBack && record.walkBack < record.lotExit &&
                record.lotExit < record.returned && record.returned < record.frames, "Missing native movie markers.");
            WriteEvidence("movie.json", System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(record, true)));
        }
    }
}
#endif
