# PERIGEE · Both turns home after boarding

**The camera looks calmer on both returns.** It eases behind the dragon in about 1.5 seconds with no visible flick at the hatch. The upper-left fighter briefly leaves the picture. Its amber direction marker and radar contact remain visible.

[Watch METEOR and PERIGEE side by side](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-perigee-boarding-ea3c2e5/side-by-side.mp4) · [Full PERIGEE film](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-perigee-boarding-ea3c2e5/boarding.mp4) · [Original METEOR film](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-boarding-90d79ef/boarding.mp4) · [Measurements and hashes](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-28-perigee-boarding-ea3c2e5/boarding.json)

![Both returns, METEOR on the left and PERIGEE on the right](https://raw.githubusercontent.com/paulmalmquist/space_dragon/lenovo/results/docs/reports/clips/2026-12-28-perigee-boarding-ea3c2e5/returns.webp)

The preview loops the two handoffs at 15 fps. Both linked movies play at 60 fps with game sound. The comparison lines up all phase changes and uses the new soundtrack. It ends at METEOR’s last frame, eight frames before the new take ends.

## What to watch

| Return | Hatch time | Sightline and recovery |
| --- | ---: | --- |
| After dismantling one fighter | 22.65 s | The hull briefly covers the suit. The upper-left fighter is above the picture until about 22.9 s. Its full bracket returns at 23.22 s. The rear view has settled by about 24.15 s, before the second launch. |
| After recall halfway out | 34.10 s | The upper-left fighter is clipped at the top until about 34.2 s. Its full bracket returns at 34.63 s. The rear view settles by about 35.60 s. |

METEOR already shows both fighter brackets at the hatch. PERIGEE keeps the right fighter, the left edge cue, radar and damage warnings visible while it turns. The red front-right missile warning remains readable. The brief loss of the left fighter itself is a tradeoff for Paul to judge. No camera retune.

These are observations from aligned Windows frames, including consecutive frames around both landings. The first Aboard samples are trace indices 1,359 and 2,046 at 60 Hz. The full brackets reappear in pictures 1,393 and 2,078. The seat drops below 1% member weight 0.617 s after each landing. That measures seat position. The aim continues turning after that point.

## Windows measurements

**VERIFIED** on the Lenovo, Windows 11 Home, Ryzen 7 5825U, AMD Radeon Graphics, Direct3D 11 Ultra, 1280 × 720, Unity 6000.6.7f1. Both live runs used a separate minute of uncaptured player intervals. Film uses a fixed simulation step and supplies no performance sample.

| Player and mode | fps | Frames | p95 ms | Worst ms | >33 ms | Camera peak m/s² | Suit centre off screen |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| METEOR capped | 59.98 | 3,599 | 17.063 | 22.862 | 0 | 223.02 | 0 / 1,855 |
| PERIGEE capped | 59.99 | 3,600 | 16.963 | 19.616 | 0 | 161.98 | 0 / 1,852 |
| METEOR uncapped | 206.94 | 12,417 | 6.283 | 14.333 | 0 | 228.25 | 0 / 6,736 |
| PERIGEE uncapped | 236.74 | 14,205 | 5.259 | 12.353 | 0 | 176.74 | 0 / 7,598 |
| METEOR film | 60 fixed | 2,171 | — | — | — | 223.67 | 0 / 1,857 |
| PERIGEE film | 60 fixed | 2,179 | — | — | — | 162.08 | 0 / 1,857 |

All three new runs completed the lock, launch, work, dismantle, return, second launch and recall without help. One kill, no inactive samples or broken camera steps. The measured camera and rendered transform peaks matched. Uncapped peak divided by capped peak was 1.091× against the proposed 1.25× bound, previously 1.023×. The suit check counts its projected centre while outside. It cannot detect hull occlusion.

| Live minute | Seconds | Median / p99 ms | Slowest 1% mean ms | Load ms |
| --- | ---: | ---: | ---: | ---: |
| METEOR capped | 60.007 | 16.670 / 17.276 | 17.925 | 4,825 |
| PERIGEE capped | 60.006 | 16.667 / 17.113 | 17.310 | 4,310 |
| METEOR uncapped | 60.002 | 4.680 / 7.191 | 7.976 | 5,229 |
| PERIGEE uncapped | 60.002 | 4.126 / 6.016 | 6.675 | 4,316 |

Intervals start at the boarding segment after the pilot’s 0.75 s warm-up. Load and end transitions are separate. The new player also ran one untimed clip route for stamp inspection first. METEOR data came from the [original receipt](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-boarding/README.md) and retained `board5` traces. These single runs do not isolate the cause of the fps difference.

## What the meters checked

**IMPLEMENTED** in [PERIGEE 567b94ae](https://github.com/paulmalmquist/space_dragon/commit/567b94aec2c203abc8bff92ac24cbaabeae94464). The shared player’s actual corner, log and build stamp read **SUNBEAM ea3c2e5**. [Tested commit](https://github.com/paulmalmquist/space_dragon/commit/ea3c2e5536ea037dc77b6c9d76c1d9b25185b97b) contains the same Dogfight runtime as PERIGEE. The newer shared stamp includes Town Drive work. Windows development build GUID `6d098ddcce654e7db351f5adbca84e35`, 371,367,610 bytes. METEOR `90d79efe` GUID `87fdf04966e94ae0b615f7e75275c65f`.

**Unity EditMode** measured angular motion relative to chase with the visible suit as focus. The figures below compare the old and new settings in the same test. They are separate from the position peaks in the player table.

| Return aim | METEOR setting | PERIGEE setting |
| --- | ---: | ---: |
| Peak turn at 60 Hz | 134.7°/s | 119.4°/s |
| Jolt at 60 Hz | 1,004°/s² | 609°/s² |
| Jolt at 240 Hz | 18,596°/s² | 516°/s² |

- The first Unity pass at `9f42c5d0` passed 463/465. Two 240 Hz assertions failed at 3,041°/s². Tiny quaternion rotations can have a scalar part rounded to 1. [The meter correction](https://github.com/paulmalmquist/space_dragon/commit/937ef8b9) uses both vector length and scalar with `atan2`, matching the standalone calculation. A 0.01° test covers either quaternion sign and zero rotation. The five original tests and every original threshold remain. No gameplay or camera code changed.
- The original Windows analyzer returned `route=false` on all three new traces. It checked the second landing only, on its first Aboard sample. The new film still had 7.96% seat weight there. [The analyzer](https://github.com/paulmalmquist/space_dragon/commit/f39b0c0e) now requires the same below-1% threshold on **both** returns within the pilot’s 1.5 s hold and before another launch. It also fails a live run for a missed suit. The acceleration window is unchanged. Replaying all three METEOR traces reproduced every previous metric.

## Reproduction and evidence

December 28 UTC · December 27 local. One shared Editor. The build owner ran setup and the Windows checks, then released the player for these probes. The shared queue put Dogfight after Town Drive and before the separate NOVA film comparison. The NOVA code is already an ancestor of the tested build.

| Command or check | Result |
| --- | --- |
| `dotnet test tools/unity/dogfight-statetest -p:NuGetAudit=false` | PASS 406/406 standalone |
| `tools/unity/run-dogfight.ps1 -Action setup`, then `-Action test` | Initial failure retained in `dogfight-editmode-20261228-025909-985-11856.xml`. Rerun PASS 466/466, including six aim cases, in `dogfight-editmode-20261228-030532-026-4160.xml` |
| `tools/unity/run-dogfight.ps1 -Action windows` | PASS at `ea3c2e55`, settings restored, `dogfight-windows-20261228-030551-341-3212.log` |
| `node --test tests/phase0-boarding.test.mjs tests/build-clip.test.mjs` | PASS 25/25, including both recovery windows, a missed suit, help and preservation of earlier gallery entries |
| FFmpeg / ffprobe 9.0.1 | PASS H.264, 60 fps, stereo AAC 48 kHz. Full film 36.317 s. Comparison 1920 × 612, 36.183 s. Both tracks peak at −9.1 dBFS. |

Run the built `SpaceDragonDogfight.exe` with `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -phase0Probe -phase0Route boarding` each time. Set `SD_PHASE0_OUTPUT` to a different empty absolute directory per run and `-logFile` to its `player.log`. Use no extra flag for `60`, add only `-boardingUncapped` for `fast`, then only `-phase0Film` for `film`. From the verification checkout run `node tools/phase0/boarding.mjs artifacts/perigee/60 artifacts/perigee/fast artifacts/perigee/film`. The automated pilot sends keyboard and mouse events. Playback uses the game mix.

The [results commit 32dafda6](https://github.com/paulmalmquist/space_dragon/commit/32dafda6f83925bd99c93dde09930f40890273a5) on `lenovo/results` contains the two LFS movies, preview, measurement JSON, gallery and receipt. Both movies, the preview and receipt returned HTTP 200 after upload. The `build/together` changes cover the aim test, analyzer, gallery links, regressions, DF-16 and this receipt. CI was skipped. The local foundation checker passed, with 21 unit tests passing and one symlink test skipped on this host.

## Tracking updates

DF-16 passes the measured Windows checks. DF-17 stays open for threat visibility and who flies while the suit is out. Compare both marked moments before changing the handoff. `BoardingCameraState.CalmAim = false` restores the earlier aim for a rebuild.

**NOT TESTED** by a human pilot, on a controller, through speakers, in a browser or on other hardware. No render-scale override, draw counts or GPU timings measured for this run. Human **REVIEWED** status remains pending. **APPROVED FOR RELEASE** has not been granted. No cloud build or deployment.

[Modified dragon by Oscar Creativo](https://github.com/paulmalmquist/space_dragon/blob/ea3c2e5536ea037dc77b6c9d76c1d9b25185b97b/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/dragon-oscar-v001-NOTICE.txt) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) · [Earth imagery](https://github.com/paulmalmquist/space_dragon/blob/ea3c2e5536ea037dc77b6c9d76c1d9b25185b97b/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/PlanetSatellite-v001/planet-satellite-v001-NOTICE.txt) · [Flight audio](https://github.com/paulmalmquist/space_dragon/blob/ea3c2e5536ea037dc77b6c9d76c1d9b25185b97b/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md)
