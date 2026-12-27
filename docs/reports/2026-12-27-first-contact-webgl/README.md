# First Contact · Unity WebGL · AURORA

December 27, 2026 · SD-152 · [Phase 9](../../plans/astra/9-unity-in-the-cloud.md) · [Cloud targets](../2026-12-26-cloud-targets/README.md)

**[Watch AURORA and compare the room](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips)** · [Unity export and browser run](https://github.com/paulmalmquist/space_dragon/actions/runs/52032542947) · [Compiler and game checks](https://github.com/paulmalmquist/space_dragon/actions/runs/52032542526)

Unity WebGL #6 built successfully on `ef583274d845`. The browser opened the pod, stored the scan, connected the desk and reloaded with one reward and the map online. The 13.5-second phone preview shows the 162 recorded frames at 12 fps. The full silent recording preserves the actual timing on a software renderer.

## Later verification

[WebGL #8](../2026-12-27-beacon/README.md#aperture-webgl-8) completed The Hum with three reloads. [All eight model pairs](../2026-12-27-beacon/README.md) now have real Unity views. Town Drive and Dogfight share the existing Windows export with First Contact. The [offline recordings](../2026-12-27-cloud-films/README.md) use a 60 Hz game clock and synchronized sound. The timings and open items below describe the earlier AURORA run.

## What failed

[Compiler diagnostics from all three Unity logs](https://github.com/paulmalmquist/space_dragon/actions/runs/52028251640/job/160868241351) were read with the existing project service account. Only C# identifiers and source locations were retained. Unity's error totals include repeated lines and messages outside the compiler.

| WebGL build | Source | Reported errors | C# lines | Distinct C# locations | Minutes rounded up |
| --- | --- | ---: | ---: | ---: | ---: |
| 1 | `1dd2c6acbdbf` | 57 | 39 | 13 | 5 |
| 2 | `a52e6c8704fb` | 47 | 30 | 10 | 4 |
| 3 | `a84ada3aa182` | 23 | 6 | 2 | 4 |

- **1** · CS0117 at SmoothnessMeterTests.cs 96 and 97 (three calls). The Dogfight assembly now grants its EditMode tests access to the internal camera follow calculation.
- **1 and 2** · CS0234 and CS0246 at StoryLook.cs 4, 17 and 21–28. The assembly containing StoryLook needs both SRP Core and URP. A stand-in for these packages hid the missing references in the original checks.
- **3** · CS0103 at StoryShots.cs 82 and StoryStage.View.cs 224. The project now includes the Screen Capture module for Windows and Editor capture.

## IMPLEMENTED

Integrated the prior fixes from `build/unity-cloud` through `880decf` on `fix/first-contact-webgl-player`. The [merge](https://github.com/paulmalmquist/space_dragon/commit/9d966aaec74dab51bde4bd241c64a4794efe0cd3) put them on `build/together`. The chapter and its rendering dependencies live in an Editor and Windows assembly. First Contact guards its entry points. The browser route bypasses desktop arguments, local chapter files and native screenshots. The cloud export hook lives under Editor. PULSAR replaces COMET because the corner label now includes the engine.

## VERIFIED outside Unity

Run `dotnet run --project tools/unity/web-player-check` at the repository root for the release WebGL compile. It uses Roslyn from the .NET SDK, UnityEngine 2021.3.33 public references and the repository's input, render and Unity 6 API shapes. The WebGL pass builds the C# sources by their owning assembly definitions without Editor or test libraries. It separately compiles the Windows chapter and the Dogfight smoothness test across the runtime boundary. It cannot check a Unity import, shader, scene or IL2CPP output.

`python3 tools/unity/web-player-check/regressions.py` runs the clean check, breaks each of the three original dependencies in an isolated copy and verifies the failures. It also checks an accidental Editor import and command-line call, then confirms the guarded versions pass. These tests run in [Foundation and game checks](../../../.github/workflows/foundation.yml).

- At the initial merge, 12 WebGL assemblies and 180 input files compiled. All four negative cases failed as expected. The guarded case passed.
- 101 First Contact, 346 Dogfight and 22 stamp tests passed. All 19 prepared inputs matched the receipt.
- 29 offline tests for Unity automation and archive handling, 16 clip tests and 70 foundation tests passed. All 18 reference files matched their inventory. No test fixture was published as gameplay.

## Phase 9 · IMPLEMENTED

The cloud plan has a five-item setup list for Paul and a separate delivery list. Setup already existed. I used the delivery list in [Unity without the laptop](../../plans/astra/9-unity-in-the-cloud.md). No account, key, payment card, target setting or website change was needed.

- The [manual workflow](../../../.github/workflows/first-contact-cloud.yml) checks inputs and assembly boundaries before a build, waits for the exact queued commit, downloads the primary archive, checks its stamp and opens the local player in Chromium. Fetch repeats only the download and browser test. The [runbook](../../../tools/unity/cloud/README.md) includes the commands. Public artifacts contain gameplay and test measurements only.
- [AURORA](https://github.com/paulmalmquist/space_dragon/commit/ef583274d8452b03cb42ace0ad0423f4df3f096f) adds original and candidate views for the sofa, TV, desk and paired shelves under **Local comparison tools**. Both shelves must change together. The camera, screen controls and colliders stay in place. Play restores the original room. Each candidate has its own renderers, three detail levels and a floor pivot. The original models stay active by default.
- The eight models come from the existing [night shift files and license cards](../../../assets/game/night-shift/v1). The import verifies the pinned export before copying it. The runtime rejects damaged, mis-sized or incomplete prefabs. A missing asset keeps version 0. The Windows and Editor switch `-nightShiftSlot <name>` selects just one candidate in a prepared player. Only moving NPC vehicles use the three traffic adapters. The player's vehicle and parked scenery are unchanged. The fighter attaches before the enemy is scaled.
- The [home benchmark](../../../tools/unity/benchmark-windows.ps1) uses `-HomeReview` and retains the full minute of intervals locally on the physical machine. A browser report never substitutes for this.

### VERIFIED with AURORA sources

The offline checker now builds 13 WebGL assemblies from 182 sources, plus the Windows chapter and the Dogfight test boundary. All original regression probes still fail for the intended reason. All four .NET reference builds succeeded. Six staging tests exercise missing or changed inputs, channel loss, external dependencies, staging and disabled defaults. All eight assets and 24 detail levels passed their file checks. The Town Journey and Dogfight rules passed 128 and 346 tests. The original 51 furniture geometry expressions and their order are unchanged. The eight comparison stills use four matching camera pairs.


## Browser proof · VERIFIED

| Unity build | Revision | Unity minutes, rounded up | Browser action | Opening on software Chromium |
| --- | --- | ---: | --- | ---: |
| 4 · COMET | `880decf90008` | 19 | [First successful capture](https://github.com/paulmalmquist/space_dragon/actions/runs/52030880555) | 49.0 s |
| 5 · PULSAR | `9d966aaec74d` | 15 | [Integration capture](https://github.com/paulmalmquist/space_dragon/actions/runs/52032253417) | 49.0 s |
| 6 · AURORA | `ef583274d845` | 13 | [End-to-end export and capture](https://github.com/paulmalmquist/space_dragon/actions/runs/52032542947) | 53.5 s |

COMET was already building on `build/unity-cloud` when the work began. The next two exports used exact integration commits. Opening time runs through controls readiness in a fresh browser with cache disabled. Unity minutes are rounded up from its usage field. Provisioning, runner setup and Chromium playback take additional time. The #5 workflow originally failed after Unity succeeded because it could not resolve Unity's archive link. The corrected fetch checked the same successful export and did not build again.

[All media](https://github.com/paulmalmquist/space_dragon/tree/e14bafe7666529c388471ab5705695968da140eb/docs/reports/clips) is on `lenovo/results`. COMET and PULSAR have five stills each. AURORA has 13. Each run has an original and a silent 12 fps MP4 preview. The manifest in each folder binds filenames, engine, commit and SHA-256. All 29 published media files matched their recorded hashes, including a fresh download of the three Git LFS previews. The publisher requires a successful local player report, one video track, matching hashes, visible frames and motion. No archive, executable, raw Unity log or credentials were published.

## What the pictures showed

On COMET and PULSAR the pod cast a shadow but its shell disappeared. The scanner and interaction worked, which is why the route alone passed. The AURORA WebGL export binds these imported opaque models to the room's URP/Lit shader, preserving the base texture, normal map, metallic and roughness values, and emission. The shell and cyan strip are visible before opening and the lid rises in the recording. This isolates the rendering fix. The exact state of the earlier importer cache is unknown.

The [frame checker](../../../tools/unity/check-first-contact-frames.mjs) failed both earlier captures with zero bright cyan pixels in the fixed view. AURORA has 12,797. This check was added after #6 and replayed on its original PNGs. A separate fixture holds one shelf unchanged and confirms the checker rejects it. Two other fixtures represent a stray cyan label and unrelated movement. Use `node tools/unity/check-first-contact-frames.mjs <capture-folder>` on a downloaded browser report.

For the comparisons, the checker projects each brief's dimensions through the measured camera. Each object needs a changed area relative to its projected size. The difference threshold follows the workshop's eight channel levels. My initial whole-frame threshold of 461 pixels above 16 levels missed the dark left shelf. I changed the test to consider the size of each object and checked the images. The darker shelf still warrants a closer look on the physical display.

| Same build · same camera | Changed pixels inside projected area | Outside area, including a 1% margin | Blind review |
| --- | ---: | ---: | --- |
| Sofa | 189,348 | 0 | Candidate |
| TV | 23,108 | 0 | Candidate |
| Desk | 72,527 | 0 | Keep original |
| Shelves | 1,018 left and 26,494 right | 0 | Candidate |

**REVIEWED** by two independent AI readers. Each scored 10/10 on the existing Blender calibration, with every item scored in both orders. Each then saw randomized neutral and in-game images twice, with left and right reversed. Both preferred the sofa seams, TV detail and shelf doors. One preferred the older desk's wood grain with the surrounding shelves. The [ballots and fingerprints](furniture-review.json) are bound to the AURORA images. This was an AI comparison. Paul has not reviewed the changes. All slots remain off.

The [pinned Blender rebuild](https://github.com/paulmalmquist/space_dragon/actions/runs/52031580186/job/160879184646) took 133 seconds for the sofa. The position hash matched across all three levels, but both JPEGs and the three mesh buffers differed. The reviewed files remain in the build. The rebuild cannot inherit approval.

The [Unity log summary](https://github.com/paulmalmquist/space_dragon/actions/runs/52035156976) confirms all eight assets staged on #6 with zero C# errors. The [workshop preview](https://github.com/paulmalmquist/space_dragon/actions/runs/52036823813) reads the latest complete set of eight hash-checked comparison PNGs directly from the clips branch. I downloaded the generated page and verified all eight AURORA links. It skips incomplete sets. The Node suite had 516 passes and three PowerShell-dependent skips. First Contact, Chapter, Town Journey and Dogfight reference builds succeeded. The chapter reference build has four unused-field warnings.

## Tracking updates

- SD-152 and SD-155 · The First Contact cloud export, capture and comparison route works on the existing project. Keep the captures separate from publishing a playable build.
- H02 and H03 · Keep the originals active pending native lighting and frame-time measurements. Keep the desk's existing wood treatment for the next comparison.
- The traffic cars and fighter are prepared for opt-in review. The safe fallback remains version 0. There is no configured Town Drive or Dogfight cloud target in this project.

## Native and budget

[Match Windows to WebGL #6](https://github.com/paulmalmquist/space_dragon/actions/runs/52034218195) uses the preconfigured Windows x64 target. Windows x64 #1 succeeded on the same `ef583274d845`. The workflow downloaded the archive from Unity and verified its AURORA stamp, executable, player library, data folder and chapter motion. The playable archive stays on the project's Unity Build Automation target. All later merges covered checks, automation and documentation. The Unity project files match the exported revision.

| Project usage | Windows host minutes |
| --- | ---: |
| WebGL failures 1–3 | 13 |
| WebGL successes 4–6 | 47 |
| Windows x64 #1 | 10 |
| **Total used** | **70** |
| **Left under the 150-minute stop** | **80** |

The project started with a recorded allowance of 200 free Windows minutes. The service account reads project history, including deleted builds. Organization-wide billing is outside its scope.

**NOT TESTED** on the physical Lenovo GPU. The cloud workspace has no connection to that display or GPU. The one-minute frame measurement and Windows lighting review need the interactive machine. The [native procedure](../2026-12-26-cloud-targets/README.md#review-the-native-player) keeps raw frame intervals on that machine. Also outstanding are execution of Unity EditMode tests and in-game Town Drive and Dogfight review. No public playable version was deployed.
