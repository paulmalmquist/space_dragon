# ENSEMBLE · The family across scenes

December 29, 2026 · SD-176 · `lenovo/shared-cast` · runtime `9303d3da` after [UNISON](unison.md)

**CONFIRMED direction**. Keep the same person and recognizable movement across roles. **IMPLEMENTED and REVIEWED** in local Windows development players. A clean integrated build, release approval and final likenesses remain open.

## Changes

* The [family definitions](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family) own appearance, palette, blink, gaze rhythm and breathing. The chapter, travel and cabin use the same fitted people. Motion time and target, gesture, mutable bones and clothing belong to each instance. The standalone travel pack now includes the chapter’s adult idle, walk and run clips. Playback uses the recorded duration and measures stride from clip travel and the actor’s legs.
* **Evenfall** already had the fitted crew and shared portrait material. Checked all five, the console poses and the passage from the cockpit. Moved dark suit tint compensation into the family renderer for use in the Arena too. Cabin controls and assignments are unchanged. No replacement likenesses or new facial acting pass here.
* **Town Drive**. Maria curls her fingers round handles attached to the bags. The sliding door now takes its armrest with it. Children turn through the doorway into the footwell and settle on the cushion. Seat position, belt, gaze and the camera follow the passenger. The route prepares the four cast members before departure, draws only the required actors and releases them with the view. This exchanges a longer route load and more resident data for smoother pickups.
* **Playground and Arena**. Luke’s eyes use the same blink and resting gaze as the other civilian roles. Retained his traversal-specific driver for contacts, jumps, swings and climbs. Adjusted room lights and night fill so his face remains readable. Relay lighting is unchanged.
* **Arena partners**. Replaced the assembled stand-ins with Paul and Maria in fitted suits and their sealed workshop helmets. Paul keeps his sword. Hands follow the gesture with socketed emitters. The launch can start up to 2.6 m away, so a short pulse connects both palms to the moving boots. The launch effect is a PROPOSED visual treatment. No changes to simulation, collision, range, cooldown, saves or unlocks. Lyla’s suit color remains OPEN.

## Local viewing

On the Lenovo open `Downloads/Space Dragon ENSEMBLE/Watch.html` or play a numbered MP4 directly. All are 1280 × 720 at 60 fps with AAC stereo at 48 kHz. The side-by-side edit keeps the original chapter soundtrack. The other scenes use game cues. No films or new personal references uploaded.

| MP4 | Seconds | What was reviewed | SHA-256 prefix |
| --- | ---: | --- | --- |
| 01-Side-by-side | 42.13 | The Hum on the left, the same person at work or play on the right | `127ae997bfc0` |
| 02-Evenfall | 16.00 | Paul, Maria, Luke, Luna and Lyla at controls | `493af12f282b` |
| 03-Town-Drive | 29.87 | Groceries, hatch, both pickups and three latched belts | `554bde8bfc16` |
| 04-Playground | 17.92 | Desk, ramp, deck, slide, tether, dock hop and return | `09e12726e413` |
| 05-Arena-Paul | 19.17 | Paul’s visor, boost, pursuit, climb and swing | `470615c98ddb` |
| 06-Arena-Maria | 19.17 | Maria’s helmet, party shield, boost and traversal | `19e368b93a8e` |
| 07-The-Hum | 45.40 | Original UNISON camera study for reference | `db60e579d10b` |

The private recorders use scripted input and camera inserts at a fixed 60 Hz. Town uses the actual session, mapped pavement, van and afternoon presentation with the normal host dormant, an extra window fill and an in-memory route. It fast-forwards the drives between shots. Three interactions latched Luna, Lyla and Luke in order without the assist action. Playground and Arena use a virtual gamepad and in-memory saves. The two launch traces each recorded 18 frames of boost. The Maria run showed the party dome. The flight deck film has 960 consecutive rendered frames. The previous and final deck takes matched frame by frame, including every JPEG hash.

**Playback VERIFIED**. FFmpeg decoded all seven files end to end. Verified non-silent audio, stream durations and dimensions. Edge started each film, sought through all 38 chapter buttons and reached each ending. Checked the viewer at 390 px for overflow. Full file hashes are in `Checks.json` beside the viewer.

## Measurements

Lenovo 82XM, AMD Radeon Graphics, D3D11, Unity 6000.6.7f1, Ultra, 1366 × 768, 60 fps cap. Real elapsed end-of-rendered-frame intervals in milliseconds, separate from recording. Matched scripted routes against the earlier presentation in reverse scene order. The earlier Town, Arena and Playground runs substitute the previous scene code from `eb06f2d4` in the same resource shell. These are focused comparisons. The cabin’s earlier live run is VELVET `live2`.

| Route | Seconds | Frames | Earlier p95 | Median | p95 | p99 | Worst | >33 ms | Slowest 1% mean |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Evenfall live | 60.004 | 3599 | 17.445 | 16.671 | 17.431 | 17.948 | 32.065 | 0 | 18.764 |
| Playground | 17.900 | 1074 | 17.075 | 16.674 | 17.090 | 17.624 | 20.898 | 0 | 18.733 |
| Arena with Paul | 19.156 | 1149 | 17.111 | 16.679 | 17.230 | 18.031 | 25.222 | 0 | 19.723 |
| Arena with Maria | 19.148 | 1149 | 17.160 | 16.683 | 17.222 | 17.841 | 21.848 | 0 | 19.095 |
| Town pickups including both scripted skips | 31.911 | 1791 | 18.039 | 16.693 | 17.965 | 18.447 | 1478.394 | 2 | 134.807 |
| Town between cuts | 29.787 | 1789 | 18.038 | 16.578 | 17.964 | 18.431 | 21.209 | 0 | 18.842 |

No focus loss. The cabin had five crew on all 3,414 inside frames. First entry was the slowest frame. The route opened the hyperspace panel and advanced the selector. It did not execute a jump or test combat. The separate fixed-clock comparison matched all 3,600 session, camera and input samples on the earlier deck.

Town advances its session in 1/60 s steps. Its two 1,478 and 646 ms cuts include the recorder simulating the omitted drives in a single update. Instrumenting the presentation separately showed 1.997 and 0.460 ms in the timed run. Matched filming runs before and after preparation measured 298.566 to 1.930 ms and 143.874 to 0.474 ms in the view update. The separate initial setup interval for the timed harness went from 5.49 s to 5.89 s, including the first drive skip. The other short runs also separate the setup frame. These short routes do not establish continuous driving performance. GPU time, display presents, render scale and memory delta were not independently measured.

## Checks and handoff

* Managed suites passed. Chapter 18/18, Dogfight 626/626, build stamp 29/29, Town state 35/35 and Town journey 145/145. For the sparse checkout the Town suites ran from the committed source with their tests and imported route JSON extracted into a private directory. Python home and boarding checks passed 6/6. Chapter, walk meter, Journey, Playground, Story and Dogfight compiled. The Story compile retained four unused-field warnings.
* `python -B tools/tripo/cabin-crew.py --all --check --verify-kinship` reproduced the five rigs, lighting, wardrobes, motion subset and both helmets. See [update instructions](../../../tools/story/README.md).
* **Clean Windows export incomplete**. An initial memory failure and then a full disk interrupted the Unity export during linking. The isolated review player used 22 verified serialized data files from the build cache with matching engine and managed dependencies from UNISON. The Town shell used the matching `a644fb24` host with the candidate afternoon view and hinge. The cabin used a private copy of the VELVET `4f0e3004` observer with Family and Dogfight recompiled together. The old embedded build words remain in those players. ENSEMBLE identifies the source notes for a future build.
* Player ownership ran from 19:04:16 to 19:45:33 ET. Restored the shared checkout, original status and 1,118 tracked hashes in the staging manifest. Released the ledger and mutex. Gave the next crew session the runtime revision. No edits to the shared players, merges, deployment or change to main.
* Local raw checks live under `C:/Projects/sd-slingshot/artifacts/floorplan/ensemble`. See `record.json`, `frame-data.json`, `verify2.log`, `CabinLive`, `ReadyTown`, `Passengers`, `PlaygroundFinal`, `LaunchPaul` and `LaunchMaria`.

**Next Unity check**. Run EditMode and a clean integrated export with enough free disk for linking. Check normal entry, restored seat order, ordinary driving through both pickups and player-controlled launch timing. Compare faces and reaches in the normal cameras. No device-controller, WebGL, Blender or release approval claimed.
