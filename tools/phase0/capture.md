# Record one Windows player

Open the intended build from this checkout and enter the route with a disposable profile. Use a windowed player at the target resolution. Disable notifications and overlays, close private windows and keep the player unobstructed. From the repository root run the following command.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/phase0/capture-window.ps1 -Scene LukeArena -Seconds 90
```

Return focus to the player within five seconds and play through the full take. Leave it focused until encoding finishes. The recorder targets 1080p60 by default. Use `-Preset 720p30` for a slower PC. Smaller sources retain their size. Use `-FFmpegPath` for a trusted Windows FFmpeg executable outside PATH. It must support [gdigrab with hwnd input](https://ffmpeg.org/ffmpeg-devices.html#gdigrab) and libx264.

Choose `FirstContact`, `TownDrive`, `LukePlayground`, `LukeArena`, `RelayRun`, `Dogfight`, `LaunchLab` or `OrbitLab`. The last two share an executable. Confirm the active scene in playback. Dogfight here is the native Windows build. Its Unity WebGPU and WebGL2 checks remain separate.

The recorder writes silent, unreviewed MP4s under `artifacts/phase-0-review/Videos` and refuses to replace an existing take. For a game mix use an isolated player audio source with window capture in OBS, or use the existing Town Drive movie recorder. Keep microphone and webcam disabled. Never use display capture. Reject black or frozen frames, overlays, unrelated content or private data before marking any video ready. Review the full take with the [media checks](media.md). Measure performance in a separate unrecorded run.
