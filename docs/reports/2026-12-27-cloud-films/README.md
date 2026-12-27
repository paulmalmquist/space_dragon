# Unity cloud gameplay recordings · December 27

[Watch by scene](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips) · [Capture and verification commands](../../../tools/clip/README.md) · [Title and save checks](../2026-12-27-daybreak/README.md)

## Watch the ECHO Windows player

| Scene | Duration | What to watch for |
| --- | ---: | --- |
| [The Hum](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T07-42-09-368Z-ECHO-Unity-Windows-e8cb95c454fa-the-hum-60fps/ECHO-Unity-Windows-e8cb95c454fa-the-hum-60fps.mp4) | 2:46 | All seven rings, bedtime and the Day 2 sunrise |
| [Town Drive](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T08-28-31-433Z-ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps/ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps.mp4) | 2:57 | NEBULA steering, the garden pickup and the return to Jog Road |
| [Dogfight](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T06-42-03-646Z-ECHO-Unity-Windows-e8cb95c454fa-dogfight-60fps/ECHO-Unity-Windows-e8cb95c454fa-dogfight-60fps.mp4) | 2:41 | Recorded flight sounds, victory and a restart |

## Build history

| Code word and source | Export | Minutes | Result |
| --- | --- | ---: | --- |
| DAYBREAK · `963629259ce4` | [Windows #3](https://github.com/paulmalmquist/space_dragon/actions/runs/52057192393) | 12 | All three recording routes in one player. The Hum passed three live launches. Town Drive and Dogfight hit a listener error at frame zero. |
| DAYBREAK · `963629259ce4` | [WebGL #7](https://github.com/paulmalmquist/space_dragon/actions/runs/52057315100) | 15 | All 11 beats and three reloads passed in Chromium. [Eight canvas captures](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T05-14-15-067Z-DAYBREAK-Unity-WebGL-963629259ce4-first-contact) include the Day 2 map. |
| ECHO · `e8cb95c454fa` | [Windows #4](https://github.com/paulmalmquist/space_dragon/actions/runs/52062998557) | 10 | All three routes verified in the archive. Town Drive and Dogfight can now mix their live game sounds on the offline clock. |
| BEACON · `4c2b66fe2edc` | [Windows #5](https://github.com/paulmalmquist/space_dragon/actions/runs/52071619172) | 10 | [Four vehicle pairs and the desktop check](../2026-12-27-beacon/README.md) passed on the Windows software renderer. |
| APERTURE · `8774d5340173` | [WebGL #8](https://github.com/paulmalmquist/space_dragon/actions/runs/52073839898) | 14 | [Eight screenshots](../2026-12-27-beacon/README.md#aperture-webgl-8) show Play, flight and the saved map after three reloads. |

The 61 build minutes above brought the project to **138 of 150** for the month. All three ECHO movies used Windows #4 and required no further Unity builds. The three Windows routes share one stamped executable per revision. Each recording job downloads an existing player. WebGL supplies a second check of the chapter. The 60 fps offline capture runs on Windows.

## How to read a film

Each player sets `Time.captureDeltaTime` to 1/60 second, saves one rendered picture per recorded step and mixes exactly 800 stereo sample pairs per picture. The MP4 title and filename identify the player and source. The adjacent `offline.json` lists each event’s frame and hashes of the MP4 and contact sheet. The [verifier](../../../tools/clip/offline-capture.mjs) checks every video and audio timestamp and rejects missing markers, silent audio and frozen sections. A 60 fps movie measures playback cadence. The [live timing run](../2026-12-27-hum-timing/README.md) is separate.

## DAYBREAK · The Hum

[Play the movie](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T06-17-13-230Z-DAYBREAK-Unity-Windows-963629259ce4-the-hum-60fps/DAYBREAK-Unity-Windows-963629259ce4-the-hum-60fps.mp4) · [Contact sheet and receipt](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T06-17-13-230Z-DAYBREAK-Unity-Windows-963629259ce4-the-hum-60fps) · [Recorder run](https://github.com/paulmalmquist/space_dragon/actions/runs/52059113923)

The Windows #3 take runs **165.983 seconds** at 960 × 540. It has 9,959 frames and 7,967,200 stereo sample pairs. Unity StoryVoice supplied speech, effects and music. The title and morning use picture-only controls in the movie. The numbered Day 2 card and the saved Space Blocks map are also visible in the browser captures.

| Film time | What to look for |
| --- | --- |
| 0:00–0:23 | The shared title, living-room countdown and tower |
| 0:23–1:22 | The pod arrives and all five suits appear |
| 1:22–1:37 | The scan follows the tail, wing and legs and reveals the map |
| 1:37–2:15 | Takeoff, all seven rings and landing |
| 2:15–2:46 | Town choice, bedtime, the next chapter and sunrise |

All 29 markers passed. The edit keeps synchronized windows around the original events. Motion stays at its original speed. The reassembled MP4 matched the recording hash and a fresh Git LFS download from `lenovo/results` at `50b8b6d`. SHA-256 `9f0c9269cefdfec1ffa515923ba3232dade11d8d7ea0029f3a931254b2daed40`.

The [chapter credits](../../../unity/SpaceDragon/StoryData/NOTICE.md) cover the modified dragon, maps, characters and voices. No raw audio, player binaries, save data or runner logs belong in the gallery.

## ECHO · Dogfight

[Play the movie](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T06-42-03-646Z-ECHO-Unity-Windows-e8cb95c454fa-dogfight-60fps/ECHO-Unity-Windows-e8cb95c454fa-dogfight-60fps.mp4) · [Contact sheet and receipt](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T06-42-03-646Z-ECHO-Unity-Windows-e8cb95c454fa-dogfight-60fps) · [Recorder run](https://github.com/paulmalmquist/space_dragon/actions/runs/52067609230)

Windows #4 captured **161.033 seconds** at 960 × 540. All 9,662 frames, 7,729,600 stereo pairs and 15 event markers passed. The first combat loop ends with victory at 51.27 s and a restart at 53.28 s. The pilot continues fighting after that restart.

| First event | Frame | What the player checked |
| --- | ---: | --- |
| Flight loops | 1 | Slow wind, fast wind and jet all contributed nonzero samples |
| Air brake | 139 | The recorded hiss played on a braking input |
| Roll | 229 | The jet fly-by played on the first barrel roll |
| Repair and boost | 538–539 | Both actions occurred during combat |
| Final wave | 2,129 | The encounter advanced through the preceding waves |
| Victory and restart | 3,076–3,197 | The pilot won and returned to a new encounter |

The clip uses the [five licensed recordings](../../../unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md). The offline mixer follows in-game cues, pitch, levels and playheads. The ordinary Windows player uses Unity’s audio device. The offline spatial filtering is approximate. In samples near the brake, roll, combat and first restart the air rush, weapons and warning chimes were audible. FFmpeg measured −23.3 dBFS mean and −7.5 dBFS peak across the whole encoded movie. This is 0.4 dB above the December 25 reference mean. The takes differ. A matched speaker and headphone comparison remains open.

The 74,824,590-byte MP4 retrieved from Git LFS at `57b4c9f` matched SHA-256 `e62259037c538bf575bb85e5e7049fa93085b890bfc7bf26d1f657de3e27f933`. Windows #3 had no usable audio for this scene, so this is the baseline for DF-10.

## ECHO · The Hum

[Play the movie](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T07-42-09-368Z-ECHO-Unity-Windows-e8cb95c454fa-the-hum-60fps/ECHO-Unity-Windows-e8cb95c454fa-the-hum-60fps.mp4) · [Contact sheet and receipt](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T07-42-09-368Z-ECHO-Unity-Windows-e8cb95c454fa-the-hum-60fps) · [Recorder run](https://github.com/paulmalmquist/space_dragon/actions/runs/52067642990)

The shared ECHO Windows #4 player reproduced all 29 DAYBREAK events at the same frame numbers. Takeoff is at frame 5,819, ring seven at 7,739, Goodnight at 8,879 and sunrise at 9,839. The same viewing guide and synchronized cuts apply to both films. For the controls on the saved map after sunrise, see the [separate Windows and WebGL checks](../2026-12-27-daybreak/README.md).

Unity 6000.6.7f1 recorded 9,959 pictures at 960 × 540 and 7,967,200 stereo sample pairs. Both streams run **165.983 seconds**. The countdown, scan and landing samples include voices, music and effects. The combined track measured −18.5 dBFS mean and −0.4 dBFS peak. Measuring the dialogue margin requires separate voice and backing tracks.

The archive parts, reconstructed movie, published receipt and a fresh Git LFS download at `103e96e` passed their hash checks. The 77,018,208-byte MP4 has SHA-256 `edb964d271bb3c350d20fc416a46465e2602a7bb828ab049dd7cc601f96e2104`.

The two chapter soundtracks also line up. After decoding each movie to mono at 48 kHz, the first second at every marker after the silent title had its strongest cross-correlation at zero samples of delay. The lowest normalized correlation across those 28 windows was 0.998. This checks repeatability between captures.

## ECHO · Town Drive

[Play the movie](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T08-28-31-433Z-ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps/ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps.mp4) · [Contact sheet and receipt](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T08-28-31-433Z-ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps) · [Recorder run](https://github.com/paulmalmquist/space_dragon/actions/runs/52067605444)

The trip starts in the hall and ends back at the Jog Road checkpoint with the piece saved once. The film retains all 14 events. Unity continued to simulate through [three cuts](../../../tools/clip/README.md) covering 1,103 metres of open road. Each retained step lasts 1/60 second.

| Time | Picture and sound |
| --- | --- |
| 0:00–0:23 | Walk to the van, board and steer out. At frame 1,282 the [pilot](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveExperience.Realtime.cs) confirmed the NEBULA spring was active and moving in the cabin view. |
| 0:23–0:49 | Stop at the sign and pass both road checkpoints. The exterior engine gives way to quieter cabin sound. |
| 0:49–1:22 | Turn into the store, park and get out. |
| 1:22–1:48 | Walk through the garden center. The piece leaves the shelf at frame 6,364 with the pickup chime. |
| 1:48–2:57 | Return to the van, reboard and drive out. The game verifies the saved position, heading, clock, checkpoint and zero speed on Jog Road at frame 10,555. |

Windows #4 rendered 10,646 pictures at 960 × 540 and 8,516,800 stereo sample pairs at 48 kHz. Both streams run **177.433 seconds**. The recorder took 7,828 seconds of wall time. All timestamps passed. The full decode showed no blank frames or silent 1/60-second intervals at the −75 dBFS threshold. The longest still lasted 1.25 seconds at the final stop.

The [game mix](../../../tools/unity/cloud/README.md#sound-on-the-recording-runner) measured −35.2 dBFS RMS and −7.7 dBFS peak. The one-second exterior sample at 0:35 measured −32.4 dBFS, dropping to −39.3 dBFS in the cabin at 0:37. Speed and location also change across the cut. Use a matched replay to isolate cabin attenuation. The offline mix approximates spatial filtering.

A second check matched the displayed speed range. FFmpeg measured the decoded stereo track over 24,000 sample pairs per window, starting at 35.5 seconds on Hypoluxo and 41.0 seconds on Jog. Both views went from 29 to 34 mph. The chase window measured −32.1 dBFS and the cabin −34.6 dBFS. The 2.5 dB difference still includes the change of road and traffic.

The four download archives, assembled movie and public Git LFS download at `be58d93c` passed verification. The 83,646,765-byte MP4 has SHA-256 `abeffe082b97702f6a3066ab2f21e83d7441e00d09f328c1a7a6d510512b17e5`. This is the first complete baseline for TD-12. A before-and-after comparison requires a second take.
