# HALO on the Lenovo

**VERIFIED** The Windows Dogfight rebuilt from `dd1bbb4b34827bdc59d39827c1b3cf377fb70ddb` with Unity 6000.6.7f1 and `tools/phase0/run-windows.ps1 -Scenes Dogfight`. All 456 Dogfight EditMode cases passed, including 19 boarding cases. The first import needed two equivalent NUnit assertions for the Editor's test framework.

**NOT TESTED** Human play. Timing and movie checks follow separately.

The companion WebGL build and its 456 tests also passed. Browser play is NOT TESTED. The player stamp is HALO. No cloud build was requested.

## Switch timing

Unity Windows at 1280 × 720. Single real-time samples, one minute per row. The seven pilots all won, passed all eight route checks and held 60 fps. No frame over 33 ms. Values include the first roll. These are elapsed frame intervals, separate from fixed-step video.

| Configuration | p95 ms | Worst ms |
| --- | ---: | ---: |
| All five | 16.980 | 18.115 |
| Smooth slow motion off | 16.899 | 19.710 |
| Camera lean off | 16.914 | 17.855 |
| Realistic sound off | 16.935 | 25.554 |
| Propulsion states off | 16.922 | 18.016 |
| Mecha panels off | 16.951 | 20.729 |
| All five off | 16.932 | 22.066 |

The p95 spread was under 0.09 ms. With all five enabled p95 was 0.048 ms higher than with all five disabled and the worst frame was 3.95 ms shorter. This close to the display interval a single sample does not separate that difference from scheduling noise. The recorded flight bed remained its own setting in all seven samples.

## Film and sound

[Watch the 30-second comparison with game sound](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-27-d633f66-to-halo/side-by-side.mp4). The left side is MANUAL REVISION `d633f668f04dace114cc7e97887fbf66b5377557`, an unstamped player with one restart. The right side is HALO `dd1bbb4b34827bdc59d39827c1b3cf377fb70ddb`, with zero restarts. The older reactive pilot and the new clip path only roughly line up. The preview and MP4 were published in `460d2d78`. The same MP4 was hash-checked in the local OneDrive Space Dragon clips folder. Remote sync is NOT TESTED.

**REVIEWED** I inspected both halves and their labels through the last second and sampled the mix. I also watched the first roll and listened to the same four-second stretch in all seven independent switch movies. Seven pilots won again. The wing panels picked up the light without missing-shader pink. The camera kept the rolling body visible. Air and the jet pass came through under the laser bursts, and the chimes were distinct. All five settings stay on. No cockpit edits.

The build already uses the open recordings in [AudioOpen credits](https://github.com/paulmalmquist/space_dragon/blob/dd1bbb4b34827bdc59d39827c1b3cf377fb70ddb/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md). The [earlier local Sonniss auditions](../2026-12-25-photoreal/README.md) did not yield a better matched loop or pass. No Sonniss source was added.

**IMPLEMENTED** The first native FFmpeg comparison exposed an escaping error on drive letters. Both filter parsers now preserve the colon. The 21 build-clip tests and the real encode passed.

Tracking updates — DF-10 has its first public comparison. The code-word stamp and player logs remain the source for subsequent pairs.

**DF-10 · [HALO dd1bbb4 → METEOR 9c73c3a](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-halo-to-meteor/side-by-side.mp4).** Zero restarts on each side, 30 seconds on path `9f9d1e7e`. The labeled pair has the new mix. The camera paths separate during the roll. The local OneDrive copy matches the movie's SHA-256. Remote OneDrive sync and phone playback are NOT TESTED.

**DF-10 · [METEOR 9c73c3a → METEOR d73b051](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-9c73c3a-to-meteor-d73b051/side-by-side.mp4).** Zero restarts in either 30-second Windows flight. The matching path is `9f9d1e7e`. These builds keep boarding opt-in, so the ordinary comparison tests the existing flight controls. See the [boarding route](../2026-12-27-boarding/README.md) separately.

**DF-10 · [METEOR d73b051 → METEOR 868d563](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-d73b051-to-meteor-868d563/side-by-side.mp4).** Zero restarts in either 30-second Windows flight. The matching path is `9f9d1e7e`. These builds keep boarding opt-in, so the ordinary comparison tests the existing flight controls. See the [boarding route](../2026-12-27-boarding/README.md) separately.

**DF-10 · [METEOR 868d563 → METEOR 62ba3ea](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-868d563-to-meteor-62ba3ea/side-by-side.mp4).** Zero restarts in either 30-second Windows flight. The matching path is `9f9d1e7e`. These builds keep boarding opt-in, so the ordinary comparison tests the existing flight controls. See the [boarding route](../2026-12-27-boarding/README.md) separately.

**DF-10 · [METEOR 62ba3ea → METEOR 90d79ef](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-62ba3ea-to-meteor-90d79ef/side-by-side.mp4).** Zero restarts in either 30-second Windows flight. The matching path is `9f9d1e7e`. These builds keep boarding opt-in, so the ordinary comparison tests the existing flight controls. See the [boarding route](../2026-12-27-boarding/README.md) separately.

## STARDUST on Windows and WebGL

**VERIFIED** with `tools/phase0/run-windows.ps1 -Scenes FrontDoor,TownDrive,LukeArena,Dogfight`, Unity 6000.6.7f1, run `20261228-010918-637-24440`. The Windows and WebGL Dogfight builds passed, with 460/460 EditMode cases reported for each target. The two builds used STARDUST `29429360f6929e2dc3f7e1c02925f60a810c4589`. The Windows tuning export has `EnableBoarding=true`. The review page also references a historical C# run from another tree. It supplies none of these measurements.

**REVIEWED** the [30-second METEOR to STARDUST comparison](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-to-stardust/side-by-side.mp4). Both Windows pilots used path `9f9d1e7e`, 1280 × 720, Direct3D 11, Ultra, with sound and no player errors. METEOR `90d79efe35f61251583b34acb40bcb999975b001` had 0 restarts. STARDUST `29429360f6929e2dc3f7e1c02925f60a810c4589` had 0 restarts. In sampled frames both labels match, the planet moves past the dragon and the fighters move. The views diverge on turns despite identical pilot instructions. The STARDUST track carries engine and gun sounds. The local OneDrive copy matched the video SHA-256. This ordinary flight is separate from the [boarding rehearsal](../2026-12-27-boarding/README.md).

**NOT TESTED** in a browser, by human players or with the later PERIGEE camera changes. Recording mode cannot measure live frame pacing.
