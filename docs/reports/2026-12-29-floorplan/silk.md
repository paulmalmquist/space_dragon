# The Hum · Silk

December 30, 2026 · SD-194 · lenovo/seated over [Veil](veil.md), dca7c0d6

## Scope and build

The owner requested less sculpted hair and more realistic eyes and expressions in the full SKYLINE chapter. SEATED coordinated with SKYLINE, OSCAR and SWEEP, used the player ledger and Local\SpaceDragonPhase0 mutex and worked in an independent copy. The private copy matched 558 files under Downloads/Space Dragon SKYLINE/Play by SHA256 before instrumentation. The Veil manifest matched all 42 Story additions. The existing SKYLINE Family, map pages, town and flight assets stayed in place. No new external assets or private uploads.

Used the Unity and sd-playtest workflows with the existing Unity 6000.6.7f1 Windows player. The private recorder replaces FrontDoor, OfflineFilm and Story assemblies for automatic camera and audio capture with saves off. The recorded Story assembly SHA256 was 7b24579046efc86cd66ed3600671945e846ee973bf50ae5c128200a7bc792c72. Separately compiled the same uninstrumented Story sources against original SKYLINE references with Roslyn. Clean DLL SHA256 36ce2987bb2e84c877bc1a29b8a7e5e45323948fcffd64f4f8f11cd5b99f7819. Existing obsolete object lookup warnings remain. No Editor rebuild or installation in the shared player.

## Appearance review

* Hair uses the redrawn comb direction and a blended normal field sampled at 13 mm intervals on the portrait chart. Only high-confidence hair vertices contribute. Thin curved strips follow the skull above the temples, hairline and crown. They inherit the fitted head material. The original trailing tips keep their motion. Hair strips have no shadow pass and hide at small projected eye sizes, with separate entry and exit thresholds. There is up to one extra renderer per nearby actor. The diagnostic counted 10,260 additional vertices on Maria and 10,400 each on Paul, Luke, Luna and Lyla.
* The first comparison exposed long single hairs at the temples and persistent bands on the children's fringes. Shortened the largest wisps, varied the highlight directions and softened the ridges. The second comparison at the same camera angle still shows broad underlying locks, especially in the tied hairstyles. Thin edges can break up against a bright background.
* The lower iris receives a warm arc, with a darker outer ring and less white at the edges. A cool reflected sky approximation shifts separately in each eye. The top lid attenuates the lamp reflections. The first trial muted the eyes too much, so the final version restores the practical lights and reduces the amber tint. The reflection has no room occlusion or refraction and the darkest eyes can lose detail in shadow.
* At short range the existing look target receives small offsets for eye and mouth fixation. Each actor uses a separate phase. Cheeks retain some lift after speech and release more slowly than they rise. Squint and eyebrow reactions follow the focus change with separate delays. This is procedural and still uses a limited set of facial shapes.

## Local reproduction

From sd-seated/artifacts/shoot, silkbuild.py compiles the observer for an already copied SKYLINE player. silkclose.py and silklyla.py take compile then run for matched shots. The two final review takes are SilkFaces2 and SilkToys2. The first 750 frames show Luke, Paul, Maria and Luna. The last 150 start on Lyla's frame 39, matched to Veil. The labelled half-speed crops are silent. Reviewed the labels in the encoded result despite a font configuration warning.

Run python silkrecord.py full Silk for the chapter and python silkfilm.py to add the chapter markers. The observer passes -storyAuto 1 -offlineFilm floor-hum -storyNewLooks moon,puddle,flames at 1280 × 720. Use fresh output names when repeating. The launch script checks for conflicting players and reserves the mutex. Recorder, private maps, logs and review media are local. Integration requires only the four StoryRig source changes over SKYLINE's Veil baseline. Restore dca7c0d6 for rollback.

## Verification

Downloads/The Hum - Silk/The-Hum.mp4, SHA256 47c9d5482bcf2d9fc7330071770477f762a0119816ddee47d810493ccd89528d. The automatic run reached end-full after 21,002 frames (350.033 s, 720p60, stereo). Player time including startup was 445.48 s. All 40 marker names and frames matched Veil, including the automatic missed-yard and missed-town-selected branches. Audio packets matched, as did 56 glove vertex files from 28 poses. No runtime exception found in final capture logs. All 558 original SKYLINE files matched after testing.

The full chapter, Portraits, Close-ups and Detail decoded successfully. Inspected frames at 21.1, 54, 114, 213.9, 271.5 and 338 seconds and compared matching portrait crops. The development overlay remains visible in the main film. Headless Edge played the local pages, including all 11 links on Chapter-1 and Compare and five on Faces. Checked widths of 390 and 1300 pixels. This only tests the review pages.

## Live Windows checks

Radeon Graphics, 1366 × 768. Ran python silkmeasure.py and python silkstart.py separately from recording. Each automatic run warmed for 14 seconds. Before uses Veil and After uses Silk. View 11 is a diagnostic sequence across the five faces, 1 starts in the room and 8 starts first flight. Values are Unity update intervals in ms with nearest-rank percentiles, excluding startup. Display presents and GPU timings were unmeasured.

| View | Code | Pixels | Frames | Seconds | FPS | Median | p95 | p99 | Max | Slowest 1% mean | Over 33 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 11 | Before | 1366x768 | 2107 | 15.001 | 140.5 | 6.68 | 9.44 | 10.55 | 26.24 | 12.68 | 0 |
| 11 | After | 1366x768 | 2049 | 15.005 | 136.6 | 6.92 | 9.52 | 10.35 | 26.98 | 11.75 | 0 |
| 1 | Before | 1366x768 | 7416 | 59.994 | 123.6 | 7.96 | 10.82 | 11.75 | 57.30 | 14.28 | 1 |
| 1 | After | 1366x768 | 7441 | 59.999 | 124.0 | 7.85 | 11.42 | 12.23 | 58.10 | 14.19 | 1 |
| 8 | Before | 1366x768 | 6086 | 59.995 | 101.4 | 9.68 | 11.78 | 12.88 | 19.37 | 13.46 | 0 |
| 8 | After | 1366x768 | 6130 | 59.995 | 102.2 | 9.59 | 11.91 | 12.84 | 17.96 | 13.39 | 0 |

The room run missed the zero-hitch goal in both builds, at elapsed sample times 26.369 s and 26.358 s respectively. The cause is unconfirmed. Profile the same moment before changing the lighting or rig further. All p95s were under 16.7 ms. The room and flight samples fell 1–6 ms short of a complete 60 seconds because the warmup crossed its boundary. No strict minute pass claimed. One run per view per version cannot establish a speedup.

Private candidate only. Manual play, clean DLL launch, Editor tests, WebGL, other hardware, likeness approval and release remain open.
