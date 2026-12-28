# The Lenovo recordings

December 27 local evening · December 28 UTC · Windows x64 · Unity 6000.6.7f1 · [All recordings and credits](../clips/README.md)

## Start here

| Plan | Latest film | What to watch |
| --- | --- | --- |
| 15 · The drive | [SKYLIGHT afternoon](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T03-56-31-060Z-SKYLIGHT-Unity-Windows-39d530063f35-town-afternoon-60fps/SKYLIGHT-Unity-Windows-39d530063f35-town-afternoon-60fps.mp4) | The errands, both pickups, three belt clicks and home. The surfaces are optional. The [original trip in 30 seconds](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-stardust-2942936-town-preview/town-drive.mp4) still includes the garden pickup. |
| 17 · The pod | [SKYLIGHT chapter](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T04-21-57-220Z-SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps/SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps.mp4) | The yard starts at 0:29. All 14 lines from “Everybody stay together” through the fence played with voices in the [pod checks](../2026-12-27-pod-up-close/README.md). [Compare the reaches](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T04-21-57-220Z-SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps/hands-comparison.mp4) to see the separate hand-contact issue. |
| 16A · Boarding | [TETHER boarding](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-boarding-ad37523/boarding.mp4) | The first approach dismantles the fighter. The second ends with a recall. [Capsule and chapter-one suit](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-boarding-ad37523/side-by-side.mp4) · [Enlarged views and timings](../2026-12-28-tether/README.md#boarding) |
| New Playground route | [TETHER minute](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/playground.mp4) | [Compare the arms](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/side-by-side.mp4) at 0:04. The step is at 0:07 and the swings are at 0:14. |

The shared Unity queue was already running. The initial holds went up in plan order. The active build session recorded some movies out of order. The graphics and camera sessions reused the local players for their reviews. No cloud builds were used for this pass.

## Earlier recordings

| Route | What to watch |
| --- | --- |
| [The original drive](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/STARDUST-Unity-Windows-29429360f692-town-drive-60fps.mp4) | STARDUST · Follow the van to the garden centre and recover the piece. |
| [The afternoon](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-26-56-373Z-STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps/STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps.mp4) | STARDUST · Both fictional pickups, then three belt clicks at 1:47, 1:50 and 2:19. The van gets home at 2:41. Later legs use approach shortcuts. |
| [The Hum](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-15-52-693Z-STARDUST-Unity-Windows-29429360f692-the-hum-60fps/STARDUST-Unity-Windows-29429360f692-the-hum-60fps.mp4) | STARDUST · The yard starts at 0:18. The edit retains all 2,900 frames from the yard to Dad’s suit. The recognizer still misses one word in p15. |
| [Boarding](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-boarding-90d79ef/boarding.mp4) | METEOR · Dismantle once, then recall halfway on the second trip. [Camera measurements](../2026-12-27-boarding/README.md) |
| [Ordinary flight](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-to-stardust/side-by-side.mp4) | The same 30 s flight in METEOR and STARDUST. |

The first three films passed the offline verifier. The movie hashes match the uploaded Git LFS pointers. Playback speed is separate from [live street timing](../2026-12-27-echo-street-review/README.md) and [live chapter timing](../2026-12-27-pod-up-close/README.md). Another session already held the shared Unity project, so its captures arrived out of the requested order. The earlier reports record the holds. These are automated checks. No human playtest or release approval.

## SUNBEAM Town Drive

**VERIFIED** on the new standalone player, GUID `30adc2faf8cf474f8dd021e6d6bd978f`. The Windows development build included the review hooks, 13 local guide cues, mailbox, bin, street light and garden fence. All 174 EditMode tests and 15 scene checks passed. The graphics review uses this same executable. The surface treatment is a preview.

Run `tools/unity/prepare-town-guide.ps1`, then `tools/unity/run-town-drive-scene.ps1 -Action BuildWindows -ReviewBuild`, `tools/unity/run-town-drive-tests.ps1` and `tools/unity/run-town-drive-scene.ps1 -Action TestScene` with the pinned Editor. Local evidence includes `BuildWindows-20261228-022929-244.log`, `editmode-results-20261228-023655-176.xml` and `scene-tests-20261228-023805-276.xml`.

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). See the [index](../clips/README.md) for credits and licenses.

[Watch the SUNBEAM afternoon](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T03-04-21-308Z-SUNBEAM-Unity-Windows-9f42c5d08ed2-town-afternoon-60fps/SUNBEAM-Unity-Windows-9f42c5d08ed2-town-afternoon-60fps.mp4) with game sound. The local clip tool verified 9,919 frames at 60 fps. All three clicks and the return still match STARDUST. The player used `SD_TOWN_MAP=v002`, `SD_TOWN_FACADES=1` and `SD_TOWN_GROUND=1`. The new windows and ground are visible. House walls still use solid colors and some ground patterns repeat. These preview switches stay opt-in. The graphics runs measured driving p95 of 7.33 ms before and 7.85 ms with the preview, with no frames above 33 ms in either run.

## Dogfight and the camera return

[STARDUST and SUNBEAM in flight](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-stardust-to-sunbeam/side-by-side.mp4) · 30 s, 900 frames, game sound. This is the ordinary flight comparison from `node tools/clip/clip.mjs both`. The dedicated boarding run measures the return separately.

The first SUNBEAM test at 9f42c5d0 passed 463/465. Two 240 Hz turn measurements lost precision at small angles. [ea3c2e55](https://github.com/paulmalmquist/space_dragon/commit/ea3c2e5536ea037dc77b6c9d76c1d9b25185b97b) includes the fixed meter and a regression test, with the same camera and thresholds. All 466 EditMode checks passed in `dogfight-editmode-20261228-030532-026-4160.xml` and the Windows build passed. The boarding session reported zero missed suit centers in 1,852, 7,598 and 1,857 samples, and zero frames above 33 ms in both live minutes.

[Earlier boarding camera comparison](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-perigee-boarding-ea3c2e5/side-by-side.mp4) · [Measurements](../2026-12-28-perigee/README.md). A fighter briefly slips out of view.

## SKYLIGHT Playground

[Luke’s route](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-39d530063f35/playground.mp4) shows the step beside the trampoline and the oak-to-palm swing. [Measurements and review](../2026-12-27-meteor/README.md) · 92/92 tests, no missed grips or frames above 33 ms in either live minute.

## SKYLIGHT afternoon

[Watch the corrected windows and walls](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T03-56-31-060Z-SKYLIGHT-Unity-Windows-39d530063f35-town-afternoon-60fps/SKYLIGHT-Unity-Windows-39d530063f35-town-afternoon-60fps.mp4) · 39d53006 · 9,919 frames at 60 fps with game sound, the same route and preview flags as SUNBEAM. The film still has three belt clicks and gets home at 2:41. The log now names the ivory, sage and sand stucco materials. [Matched views and live timings](https://github.com/paulmalmquist/space_dragon/blob/92ee2230/docs/reports/2026-12-27-town-drive-surfaces.md) show driving p95 of 7.34 ms before and 7.76 ms with the preview. Neither minute had a frame over 33 ms. The shadow contact check is still open. The surfaces stay opt-in.

The first build ran out of disk space copying scene data. After lossless cache compression the retry passed (`BuildWindows-20261228-033219-208.log`, GUID `cb0540ce343d4971a7f213e2015b0c32`). All 174 EditMode and 16 scene checks passed.

## SKYLIGHT · The Hum

[Watch the full countdown, yard and pod](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T04-21-57-220Z-SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps/SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps.mp4) · 92ee2230, 60 fps with recorded game sound. The clip retains the complete 2,900-frame sequence from the yard to Dad’s suit. All 76 Unity tests, 28 movement tests and three Story launches passed. [Review the missed contacts](../2026-12-28-nova/README.md) at 0:09 and 0:17. The arm moves more slowly but the block floats ahead.

## Matched street props

[Compare the same 30 seconds](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/street-comparison.mp4) · [Full original props](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/street-original.mp4) · [Full updated props](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/STARDUST-Unity-Windows-29429360f692-town-drive-60fps.mp4). The two trips use the same archived STARDUST 29429360 executable. The left uses `-oldStreetProps`, the right uses the shipped selection. Look for the bin on the right verge about five seconds in. Both runs reached the garden pickup and returned home in 10,646 frames, with the street marker on frame 1,390. The side-by-side is 900 frames at 30 fps with game sound. The full movies are 60 fps. This is a visual comparison. It does not isolate live frame cost or certify every prop distance.

## TETHER · Luke’s arms

[Watch the new arm swing](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/playground.mp4) or [compare the same minute](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/side-by-side.mp4). The difference is clearest from 0:04 to 0:06. [All 101 Unity checks passed](../2026-12-28-tether/README.md).
