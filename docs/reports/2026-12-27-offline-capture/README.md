# First Contact from the bedroom to the town map

**ORBIT · Unity Windows x64 · [a471c2500f11](https://github.com/paulmalmquist/space_dragon/commit/a471c2500f112b9f3982142a2d835b08a3f2a40f)**

[Watch the 2m 40s movie](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T03-02-35-822Z-ORBIT-Unity-Windows-a471c2500f11-first-contact-60fps/ORBIT-Unity-Windows-a471c2500f11-first-contact-60fps.mp4) · [View 24 frames](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-27T03-02-35-822Z-ORBIT-Unity-Windows-a471c2500f11-first-contact-60fps/ORBIT-Unity-Windows-a471c2500f11-first-contact-60fps-contact-sheet.jpg) · [Open the frame and audio record](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-27T03-02-35-822Z-ORBIT-Unity-Windows-a471c2500f11-first-contact-60fps/offline.json)

**VERIFIED** in the stamped Windows player from Unity Build Automation. GitHub's Windows runner took about 46 minutes to render 160.117 seconds of gameplay. Offline playback at 60 fps says nothing about live frame time on the Lenovo.

| Measurement | Result |
| --- | --- |
| Unity | 6000.6.7f1, Windows player #2, software Direct3D 11 |
| Picture | 9,607 frames at 960 × 540, H.264, 60 fps with no presentation gaps |
| Sound | Game dialogue, music and effects, 48 kHz stereo AAC, 7,685,600 sample pairs |
| Timing | One 1/60 s step per picture, 800 sample pairs per step, tracks start at zero and end together |
| Level | −16.3 LUFS integrated, −0.3 dBFS true peak |
| File | 77,455,464 bytes, SHA-256 `25138870d58db2a76a8da962fb18ca02de6db353069a77f0ed0099a57c2c9df0` |
| Build budget | 7 rounded Windows minutes, 77 of 150 project minutes used this month, 73 left |

## What happens in the take

The playable chapter opens in the living room. The seven-second lead-in uses First Contact's existing **Walk through home** cutaway to start in the upstairs left bedroom, walk past the loft and use the stairs. Recording pauses while the chapter loads. The countdown through the map is continuous, including the game's own slow motion. No save slot is advanced.

| Time | First frame | Action |
| --- | ---: | --- |
| 0:00 | 0 | Bedroom |
| 0:05 | 305 | Downstairs |
| 0:07 | 448 | Countdown in the living room |
| 0:23 | 1,433 | Seven taps finish the block tower |
| 0:38 | 2,321 | The pod lands |
| 0:53 | 3,210 | Walk out to the yard |
| 1:06 | 4,007 | Paul lifts the fence |
| 1:16 | 4,615 | Maria shields the kids |
| 1:37 | 5,848 | Luke's catch and suit |
| 1:56 | 6,982 | Luna's puddle hops and suit |
| 2:04 | 7,451 | The pod opens |
| 2:12 | 7,971 | Lyla suits up |
| 2:30–2:33 | 9,035 / 9,132 / 9,214 | Scan the tail, wing and legs |
| 2:36–2:40 | 9,384 / 9,489 | The map unfolds, all seven lights come on and Luke recognizes the town |

The recorded inputs use the normal prompts, movement, scanner steering and dwell rules. The player rejects a missed interaction or assisted scan. The map is the requested endpoint. Flight and bedtime follow in the game.

## How this was made

**IMPLEMENTED** in the [recorder](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/OfflineFilm/OfflineFilm.cs), [chapter sound](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/StoryVoice.cs), [Windows runner](../../../tools/unity/cloud/film.py) and [publisher](../../../tools/clip/README.md). The Windows player sets `Time.captureDeltaTime` and `Time.fixedDeltaTime` to 1/60 second. It checks Unity's step, frame sequence and dimensions, then reads the completed frame. The game mixes the same decoded takes and live cues with pitch, stereo pan, fades and music ducking on the picture clock. No microphone, external music or frame interpolation is involved. WebGL retains the stamped screenshots and functional checks. Existing 12 fps videos are historical.

1. [Unity Windows #2](https://github.com/paulmalmquist/space_dragon/actions/runs/52041289905) succeeded at the pinned game commit. The surrounding GitHub job was stopped after the verified download because a separate encoding test showed that full-range JPEGs could produce the wrong H.264 color range.
2. [Successful recording and encoding](https://github.com/paulmalmquist/space_dragon/actions/runs/52042872206) used `refilm` at [3924b86](https://github.com/paulmalmquist/space_dragon/commit/3924b86ee5d505e746604a744627607cfd88df86) with the same completed player. This explicitly converts the JPEGs to limited range and limits transient peaks before AAC encoding. It used no further Unity build minutes. [The runbook](../../../tools/unity/cloud/README.md) covers both paths.
3. All four artifact hashes matched. The reassembled MP4 passed the packet, frame, movement, sound, route and digest checks again. The 24 frames were taken from this MP4. A fresh LFS fetch of [the results commit](https://github.com/paulmalmquist/space_dragon/commit/0fc6ef9f473b2fbd8e4f03c310c0b9aee36a74e8) returned the same movie hash.
4. The player assembly check covered 13 WebGL assemblies and the three Windows pilots. The clean run and broken-source regressions passed. The 33 cloud tests and 22 clip tests passed. The [game checks for the player](https://github.com/paulmalmquist/space_dragon/actions/runs/52041288631) passed. [The runner revision](https://github.com/paulmalmquist/space_dragon/actions/runs/52041951370) passed after rerunning an unrelated browser Dogfight checkpoint check that saw a hint change during navigation.

**REVIEWED** remains pending human review. The agent sampled pictures across the whole take and listened at the countdown, landing, first suit, scanner and closing line. This scripted run is not a family playtest.

## Tracking updates

**NOT TESTED** on the physical Lenovo GPU or as a continuous title-to-Day-2 save. Town Drive and Dogfight have separate Windows pilots, with no configured Unity cloud targets for those scenes. The managed Town Drive test keeps both walks, the parking lanes, stops, pickup and return while omitting three long stretches of driving from the recording. It estimates 177.4 seconds. The Dogfight pilot requires actual combat, victory and restart. Neither scene has a verified movie yet. When a player is available, use the [scene recording command](../../../tools/unity/cloud/README.md#record-the-windows-chapter-at-60-fps) and publish only a verified take under the actual build's stamp.

## DAYBREAK through Day 2

[Watch the chapter](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27T06-17-13-230Z-DAYBREAK-Unity-Windows-963629259ce4-the-hum-60fps/DAYBREAK-Unity-Windows-963629259ce4-the-hum-60fps.mp4) · [24 moments and public manifest](https://github.com/paulmalmquist/space_dragon/tree/50b8b6d5ca0bd26551c103c13b5c64f59aa979a8/docs/reports/clips/2026-12-27T06-17-13-230Z-DAYBREAK-Unity-Windows-963629259ce4-the-hum-60fps)

[Windows #3](https://github.com/paulmalmquist/space_dragon/actions/runs/52057192393) · Unity 6000.6.7f1 · DAYBREAK `963629259ce4`. The export used 12 Unity minutes, leaving 61 at that point. [The recording](https://github.com/paulmalmquist/space_dragon/actions/runs/52059113923) reused that exact player without another export. The runner's checkout was `75c5b13`. Later Windows #4 used 10 minutes, bringing the project to 114 of 150 after WebGL #7.

| Verified in the scripted Windows capture | Result |
| --- | --- |
| Simulation | 18,129 pictures at 60 fixed steps per game second, drawn in 5,007 seconds on a software renderer |
| Edited film | 9,959 frames at 960 × 540, 60 fps, 165.983 seconds. Cuts use game events. The selected sequences retain their original frame times. |
| Chapter | 29 markers from the title through the living room, all five suits, pod, three scan targets, map, all seven rings, landing, bedtime and Day 2 |
| Game sound | StoryVoice at 48 kHz stereo, 7,967,200 sample pairs. Decoded RMS −18.5 dBFS and peak −0.4 dBFS. The first two seconds on the title are quiet. |
| Public file | 77,051,380 bytes. The downloaded MP4 matched SHA-256 `9f0c9269cefdfec1ffa515923ba3232dade11d8d7ea0029f3a931254b2daed40`. |

The frame and sound timestamps passed the offline verifier. I checked a sample every six seconds plus the contact sheet and listened to the countdown, scan, flight and bedtime. The [earlier ORBIT film](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips) covers the bedroom through the map. Both routes have their own links at the top of the gallery. The chapter's launch and recovery tests are [separate](../2026-12-27-daybreak/README.md). No measured Lenovo playback or human review.
