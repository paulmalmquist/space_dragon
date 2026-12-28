# Space Dragon gameplay captures

[Unity video index](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips) · [Identify the player](../../REVIEW_ENVIRONMENTS.md#which-version-should-i-open)

The index lists the newest available movie for each route, independently of newer screenshots. It can contain both cloud and local captures. Compare the scene, player, revision and playback rate. Three.js and Babylon.js are reference labs and stay outside the Unity gallery. Rebuild just the index with `node tools/clip/clip.mjs index ../sd-results` against a local `lenovo/results` worktree.

## Two to three minutes of Unity Windows gameplay at 60 fps

The offline recorder saves one picture for every game step and the game’s own sound. A slow machine can take longer than the movie to record it. The resulting 60 fps describe playback. Measure real-time performance separately.

Give the verifier the folder containing `movie.mp4` and `report.json` from the same capture. Supply the full revision from the Unity build to check the player stamp. Use Node 24, ffprobe and ffmpeg with H.264 and AAC support.

```sh
node tools/clip/clip.mjs verify-offline artifacts/film "$BUILD_COMMIT"
node tools/clip/clip.mjs publish-offline ../sd-results artifacts/film "$BUILD_COMMIT"
```

`verify-offline` reads the files locally. It checks the build, movie hash, dimensions, frame count and ordered events for each route.

- The Hum begins at the shared title with a disposable campaign. The chapter runs through the map, seven rings, landing, town choice, three bedtime taps and the Day 2 sunrise. The final edit keeps matching picture and audio intervals around all 29 markers. The older standalone bedroom recording still ends at the map.
- Town Drive keeps both walks, both guided parking lanes, the stop sign, the two road checkpoints, the store pickup and the return to the Jog Road checkpoint. The recorder pauses from 42 to 380 metres, 450 to 885 metres and 970 to 1,300 metres along the main road. The player continues to simulate and render through all three cuts. The [verified ECHO trip](../../docs/reports/2026-12-27-cloud-films/README.md#echo--town-drive) runs 177.433 seconds at 60 fps.
- The afternoon uses the same player and its own slot. Run `tools/unity/prepare-town-guide.ps1` locally on Windows before building to prepare the spoken navigation cues. Launch with `-townPrologue -offlineFilm town-drive -filmGameMix -filmOutput <new-folder>` and leave `SD_TOWN_MAP` unset. The player drives the full first leg, omits a stretch from the recording and takes the in-game shortcut on later legs. The verifier checks both errands, both fictional pickups, all three buckle clicks and the return home. The index lists this film separately from the ECHO route.
- Dogfight records continuously through several enemy waves, victory and restart. Each take must include the playing engine and wind loops, a recorded roll and a recorded brake. Town Drive must show the spring steering moving in the cabin.

The [verifier](offline-capture.mjs) checks each picture timestamp, allows H.264 frames to arrive out of display order and checks the AAC sample clock through the final frame. It decodes the movie to catch a blank or frozen third and silent audio. The source of the sound comes from the recorder’s report, Unity AudioRenderer, the chapter’s Unity StoryVoice mix or the offline Unity GameVoices mix of Town Drive and Dogfight events. Listen and watch to check how the sound matches the action.

- The report records a passing Windows player, scene, Unity version, UTC capture time, build code word, full revision, dimensions, frame rate, frame count, event names and frames, audio details and the SHA-256 of `movie.mp4`.
- The movie has exactly 7,200–10,800 H.264 frames at 60 fps, 16:9 at 640 × 360 or larger, and one 48 kHz stereo AAC track with 800 samples per channel per frame. Use `-pix_fmt yuv420p -movie_timescale 48000` to preserve exact durations.

`publish-offline` repeats the checks, verifies the copied bytes and refreshes the phone index in the local `lenovo/results` worktree. The labeled MP4 and `offline.json` receipt go in the new folder under `docs/reports/clips`. For a contact sheet, supply a final argument after the commit with 24 increasing, comma-separated frame numbers starting from zero. The tool decodes those frames from the verified MP4 and records the selection and JPEG hash. The scene list links each latest movie even if a newer run only has screenshots. The receipt retains the actual markers. Previous movies, comparisons and WebGL entries stay in the index. The command makes no commit or push.

## The Hum in Unity WebGL

The [cloud runner](../unity/cloud/README.md) verifies all eleven beats, one note, the Day 2 reload and the saved map. Check its eight stills with `node tools/unity/check-hum-frames.mjs <folder>`. Use `SPACE_DRAGON_WEB_COMMIT=<full-player-revision> node tools/clip/clip.mjs publish-web ../sd-results <folder>` for a passing chapter run. It publishes only the title, living room, pod, map, flight, Goodnight, sunrise and restored map in that order. Labels come from the player stamp. A chapter run cannot supply a comparison image or a silent movie. Keep the Windows film and its game audio in their own stamped folder.

## Archived First Contact in Unity WebGL

Extract one [cloud build](../../docs/reports/2026-12-26-cloud-targets/README.md) into an empty `unity/SpaceDragon/Builds/Web`. Keep `build-code-word.json` beside `index.html`. Serve the player with `node tools/unity/serve.mjs`. In a second shell, use the build's full Git revision from Unity for `SPACE_DRAGON_WEB_COMMIT` to check the served stamp against that build.

```sh
export SPACE_DRAGON_WEB_COMMIT="<full SHA from Unity>"
SPACE_DRAGON_WEB_SOFTWARE=1 node tools/unity/verify-browser.mjs artifacts/unity/first-contact-web
```

Software mode uses Playwright's Chromium and checks that SwiftShader rendered the player. It always reads the build stamp. For Chrome on a GPU replace `SPACE_DRAGON_WEB_SOFTWARE=1` with `SPACE_DRAGON_FORCE_WEBGL=1` and keep `SPACE_DRAGON_WEB_COMMIT` set to capture stamped stills. Add `SPACE_DRAGON_WEB_CHROMIUM=1` to select Playwright's Chromium on a GPU. These browser checks cannot establish Windows performance.

Look at the five canvas stills and, when available, all four original and candidate furniture pairs. Check that the game is visible, the labels match and nothing private appears. After a passing run, prepare the [phone page](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips) in a separate, up-to-date worktree on `lenovo/results`.

```sh
node tools/clip/clip.mjs publish-web ../sd-results artifacts/unity/first-contact-web
```

The command checks the saved game state after reload, verifies each PNG against the capture hash and uses ffmpeg to reject blank pictures. Each filename includes the player's code word, Unity WebGL and the short revision. The five or thirteen PNGs and `first-contact.json` go into a new folder under `docs/reports/clips`. Commit and push only the new folder and the updated clips README on `lenovo/results`. The local report, failure images and playable download stay out of the public index.

New WebGL runs capture stills only. The index preserves earlier WebM and preview links. If an older report declares a silent pod-to-map recording, the publisher still checks the file, hash, motion and tracks before copying the original WebM. It never generates a new speed-adjusted preview.

## Dogfight in Unity Windows

Each new Dogfight build films the same 30-second flight, and the clip goes side by side with the previous build's. Each half is labeled with its engine, build code word and commit.

**Tracking:** SD-155, the [quality loop](../../docs/plans/quality-loop.md#the-before-and-after-clip) · Lenovo step in [Astra prompt 13](../../docs/plans/astra/13-build-clip-on-the-lenovo.md)

### How the flight stays the same

- The flight is `FlightPath.Choreography()` in `Runtime/Dogfight/FlightPath.cs`: one input frame per game frame, 900 frames at 30 a second. It banks each way, rolls both ways, climbs on boost, brakes, turns hard, flies an S-curve and uses the breath, a missile and the wingman, firing in between. `FlightPathTests` pins it.
- The development player flies it with `-phase0Route clip`. With `-phase0Film`, the existing [probe](../../unity/SpaceDragon/Assets/SpaceDragon/PhaseZeroProbe.cs) fixes the step at exactly 1/30 s and saves every frame and the game's own sound mix. The clip pilot waits a fixed number of frames, never real time, before it starts. So the old and the new build get the same keys at the same game times. Enemy waves use a seeded random number generator.
- Input goes through the ordinary keyboard and mouse path, like the Phase 0 autopilot. Nothing in the game is changed for the clip.
- If the dragon is shot down, the pilot restarts the encounter and keeps flying. `clip.json` counts the restarts.

What can still differ between the halves, and should: anything a change in the game itself caused, such as a new turn rate that takes the dragon somewhere else.

### Commands

Run on the Windows machine that built the Dogfight player, from the repository root, with Node 24 and ffmpeg (or `FFMPEG_PATH` and `FFPROBE_PATH`).

```powershell
node tools/clip/clip.mjs both      # film this build, then side by side with the previous clip
node tools/clip/clip.mjs film      # film only
node tools/clip/clip.mjs compare   # side by side of the newest clip and the one before it on the same path
node tools/clip/clip.mjs compare artifacts/clips/OLD artifacts/clips/NEW
node tools/clip/clip.mjs list
node tools/clip/clip.mjs publish ..\sd-results   # into the lenovo/results worktree
```

| Setting | What it does |
| --- | --- |
| `SPACE_DRAGON_CLIP_SHARE` | A folder that also gets a copy of each side by side, such as a Google Drive or OneDrive folder |
| `SPACE_DRAGON_CODE_WORD` | Optional check against the stamped code word. A mismatch stops filming. |
| `SPACE_DRAGON_CLIP_COMMIT` | Optional exact revision check. For a pre-stamp archive, supply its documented full 40-character commit. The film will say MANUAL REVISION. |
| `SPACE_DRAGON_CLIP_ROUTE=dogfight` | Films the older reactive autopilot instead, for a "before" from a player built without the clip path. It aims at enemies, so the halves only roughly line up |
| `SPACE_DRAGON_CLIP_PATH` | Flies a recorded path file instead of the built-in one |
| `SPACE_DRAGON_CLIP_FONT` | The label font, if the Windows fonts aren't found |

To record a new path from the reactive autopilot, run the player with `-phase0Probe -phase0Route dogfight -phase0Film -phase0RecordPath C:\path\flight.csv`. Record it at the fixed film step, or the replay's timing differs. Spelling letters during a breath charge are saved only where they are flight keys, so check the replay.

### Labels

The label's code word and commit come from `build-code-word.json`, which the [build stamp](../../docs/plans/quality-loop.md#code-words) writes beside each player after a build. That also names the right commit for an older player kept in `Space Dragon players`. A valid stamp must agree with the player log. A broken or local-only stamp stops recording. A pre-stamp player needs a documented manual revision. The recorder never substitutes the checkout revision.

### Where clips go

Each clip is made in `artifacts/clips/<date>-<commit>/`, which git ignores: `dogfight.mp4`, `clip.json` (commit, code word, path, restarts, player identity, any player errors), and after a comparison `side-by-side-<old>-to-<new>.mp4` with `side-by-side.json`. The side by side is 1920 × 540, 30 seconds, with the new build's sound, plus a silent animated WebP preview under 5 MB, which needs ffmpeg with libwebp. A clip is never overwritten.

Then `node tools/clip/clip.mjs publish <lenovo/results worktree>` copies it to `docs/reports/clips/<date>-<old>-to-<new>/side-by-side.mp4` on the public `lenovo/results` branch (as LFS, like every `.mp4`) and rewrites the list in `docs/reports/clips/README.md`. Paul said on December 26 that privacy doesn't matter for these clips. He opens them on his phone at https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips, where each preview plays right in the list. The full video's link may download first on a phone, because GitHub serves LFS videos as plain files. The preview is a normal git file, not LFS, as `.gitattributes` says for `.webp`.

## Matched local comparisons

Film and publish the current Windows take first. To compare it with the old setting, use the same player, stamp and resolution. Always give the control take a new folder.

```sh
python tools/clip/lenovo.py the-hum --revision "$BUILD_COMMIT" --out artifacts/old-hands --compare-old hands
node tools/clip/clip.mjs pair-local ../sd-results artifacts/old-hands artifacts/current-hum
```

For the matching stretch of Town Drive, use `town-drive` and `--compare-old street`. The comparison starts at the opening room or the street marker in each film. The phone index keeps the current movie in its original row and adds the control and a labeled 30 fps comparison with the current soundtrack. Both inputs must pass the full offline checks. Publish the added files and index together on `lenovo/results`.

## Luke’s Playground in Unity Windows

Keep the game window visible for timing and recording. A hidden window can skip rendering while the route still completes. The publisher checks that the images change during the crossings and swings.

Use the built LukePlayground player with `-phase0Probe -phase0Luke -playgroundMotion on` and an empty absolute folder in `SD_PHASE0_OUTPUT`. Set `-logFile` to `player.log` in the same folder. Repeat in a new folder with `off` to compare real frame times. Use another folder with `on` and `-phase0Film` for the 30 fps recording. This route crosses the raised edge in both directions and checks the rope at the hand on the swing from the oak to the palm. The virtual pad uses a disposable save.

```sh
node tools/clip/clip.mjs publish-playground ../sd-results unity/SpaceDragon/Builds/Playground/Windows artifacts/pg-film
```

The command checks the stamp, player events and decoded frame count, then copies one minute and updates the local index. A missing game mix is labeled silent. Inspect the recording and push the movie, receipt and index together.

## Windows review clips

For a separate flight preview, set `SPACE_DRAGON_CLIP_LOOK` to `earth`, `travel` or `breakup` for one `film` invocation. The tool stores these in `trials/<look>` outside the default comparison history. Use the same stamp, route and path for both halves.

For the updated chapter, use `--compare-old contact` with `lenovo.py the-hum`. It restores the older hand contact, heels and head framing together. Align each excerpt by its own marker since the tower timing changed. The earlier `pair-local` countdown is for the hands-only control.

Use `lenovo.py the-hum --preview-looks` with the same stamp and width to compare all three optional night effects against the regular take. This is separate from a motion control.

For the optional Town house and car build, `lenovo.py town-drive --compare-old houses-cars` switches both sets back to the original models for a control take. Keep the player, size and route the same. Match the regular street and parking views by marker.

The index reads `review.json` alongside a verified `review.mp4` for additional Windows scenes and matched previews. Include the full commit, code word, engine, UTC time, scene `review`, subject, video filename, frame count, fps, audio flag and movie SHA-256. Previews have their own links below the latest regular videos. Run `node tools/clip/clip.mjs index ../sd-results` before committing the folder and index together.

## Checks

`node --test tests/offline-clip.test.mjs` tests all three event sequences, gaps and drift, and the index. With ffmpeg and ffprobe it also tests frozen pictures, silent audio and a full two-minute synthetic movie in a disposable folder.

`node --test tests/build-clip.test.mjs` checks the trim, the labels, the ffmpeg arguments and the archive, and makes a real side by side from two test videos where ffmpeg is installed. The flight rules run in `tools/unity/dogfight-statetest`. NOT TESTED outside Unity: the clip pilot inside the player, and whether two builds' halves line up frame for frame.
