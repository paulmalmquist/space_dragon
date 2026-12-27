# DAYBREAK · protecting the family save

## IMPLEMENTED

A missing or unreadable scene checkpoint could consume the sunrise before opening the map. An invalid slot could start an empty chapter that would never be allowed to save. The title now verifies the required scene before acknowledging the day, leaves incompatible files untouched and lets the player retry. A transient write failure still keeps the live scene. A new family can start in an empty slot.

The story releases physics control after the tower falls and on an early exit. It restores quality settings and keeps the title's music out of room setup. A resumed flight, homecoming or bedtime cannot grant another pod or scan. The browser uses its filesystem's rename operation to replace the verified scene checkpoint.

If the final Space Blocks installation fails to save, the title retries from live state before it advances the campaign. The disposable Windows rehearsal keeps both Day 2 launches running when the window loses focus. The first launch has 21 minutes to finish on a software renderer. The two map checks have three minutes each.

## VERIFIED outside Unity

| Check | Before | After |
| --- | --- | --- |
| First Contact state | 117 cases | 120 passed, including a transient failure at the last installation |
| Town and file-backed scene saves | 129 cases | 138 passed |
| Chapter simulation | 3 cases | 8 passed, including an exit during the fall and re-entry from beats 8, 9 and 10 |
| WebGL publisher | No accepted chapter shots | Eight exact views accepted in order in a test fixture, with the player's code word, engine and commit |

The browser rehearsal now also closes the player during flight, reopens before Goodnight and checks that a second Day 2 restart bypasses the sunrise. Removing the Windows guard from the mirror reproduces CS0103 in the player preflight.

The isolated Chromium fixture for [save persistence](../../../tools/unity/test-player-save.mjs) passed with real IndexedDB and simulated Unity files. It rejected a pending write, a stale scene, a stale campaign copy and a missing copy. It also read the Town Drive preference file. The browser check now waits for the scene checkpoint and all three campaign copies to match stored bytes before each of three reloads. It never requests a sync. Only counts, completion state and elapsed wait are recorded.

All 48 cloud runner tests passed. The WebGL preflight checked 14 player assemblies and 215 source files, plus the Windows and Dogfight test profiles. The three new Unity EditMode cases for the component callbacks still need the Editor.

The [live timing procedure](../2026-12-27-hum-timing/README.md) and the [offline movie checks](../../../tools/clip/README.md) serve different purposes. The last verified bedroom-to-map film remains in the [results library](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips).

## VERIFIED in the Unity Windows player

[Build 3](https://github.com/paulmalmquist/space_dragon/actions/runs/52057192393) exported DAYBREAK at [963629259ce4](https://github.com/paulmalmquist/space_dragon/commit/963629259ce4497c2c355c055f705f91214e2fea). The export used 12 minutes and left 61 of the project's 150-minute cap before the next WebGL run. The [Windows rehearsal](https://github.com/paulmalmquist/space_dragon/actions/runs/52059117056) fetched this exact archive. The workflow's runner code came from 75c5b13. It reused one disposable save across three Windows processes with the same Unity build ID.

| Launch | Observed result |
| ---: | --- |
| 1 | From a fresh title through all eleven beats, including flight and bedtime. The title returned with Day 2, one installed piece and one restored note. |
| 2 | The sunrise appeared. Play opened a usable Space Blocks map with the pod and scan saved. The process exited there. |
| 3 | A second cold start skipped the sunrise, opened the same map, paused and returned home with the same reward counts. |

The original summary archive matched SHA-256 `1a55d0db16d792797c6f28f2a730cd6fa4cb479b57197ec4a630080d74902e98`. [Timing by beat](../2026-12-27-hum-timing/README.md) is from a live software run. It has no connection to the movie clock.

## REVIEWED and NOT TESTED

Automated play only. No human review or measured laptop frame rates. The installation retry and landing changes are newer than this export. The browser reload is covered below. No new assets, licenses, accounts or services.

## ECHO follow-up · offline sound

Both non-chapter films stopped in `ReadListener` on DAYBREAK before a first picture was written. [Town Drive](https://github.com/paulmalmquist/space_dragon/actions/runs/52059106748) reached the hall. [Dogfight](https://github.com/paulmalmquist/space_dragon/actions/runs/52059110265) started the recorded loops. The chapter used its separate StoryVoice path.

ECHO renders the two scenes' own sound events into 800 stereo pairs per step. All ten original WAVs passed the production decoder and emitted the expected number of blocks with audible output overall in a local check. The software Town Drive harness advanced the route and all three sound layers over 17,692 ticks with Unity components and rendering replaced by stand-ins. All 7,046 omitted road ticks advanced the mix. The other 10,646 ticks retained 8,516,800 stereo pairs, enough for 177.43 seconds. The encoder now rejects a missing sample pair, a substituted channel layout or a changed clock before FFmpeg starts. These are simulations and checks on source recordings. The later ECHO recordings verified [Town Drive](../2026-12-27-cloud-films/README.md#echo--town-drive) and [Dogfight](../2026-12-27-cloud-films/README.md#echo--dogfight) in the Windows player.

## WebGL #7 · verified in Chromium

[Unity 6000.6.7f1](https://github.com/paulmalmquist/space_dragon/actions/runs/52057315100) exported the same 9636292 source as Windows #3. The player ran in software Chromium with OpenGLES3. All 11 chapter beats ran. The report had zero browser errors and zero external requests. The [eight images](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T05-14-15-067Z-DAYBREAK-Unity-WebGL-963629259ce4-first-contact) are direct canvas captures. The first includes the automatic release notes over the title.

| Checkpoint | Observed result |
| --- | --- |
| First launch | Day 1 title, zero pieces and notes. Play opened The Hum. Pause held the chapter clock still. |
| Mid-flight reload | Returned to beat 8 on Day 1 with the pod and map saved, still zero chapter rewards. |
| After bedtime | Day 2 title, one piece, one note. Reload preserved the pending sunrise. |
| Morning and next restart | Opened Space Blocks with controls ready, the home active and the map saved. Restart opened the same map without another sunrise or reward. |

The Actions archive matched SHA-256 `4e7236c4275a6593d2ac3adf5d10dfe75000722c545fa26655f02e72db354016`. The local frame check returned eight pictures and eleven beats. The publisher checked each PNG against the player's hash. The public folder contains the pictures and the allowlisted receipt. Game builds, raw logs and saves stay out of the gallery.
