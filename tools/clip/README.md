# Before-and-after build clip

Each new Dogfight build films the same 30-second flight, and the clip goes side by side with the previous build's. Each half is labeled with its build code word and commit, so you watch what changed instead of hunting for it.

**Tracking:** SD-155, the [quality loop](../../docs/plans/quality-loop.md#the-before-and-after-clip) · Lenovo step in [Astra prompt 13](../../docs/plans/astra/13-build-clip-on-the-lenovo.md)

## How the flight stays the same

- The flight is `FlightPath.Choreography()` in `Runtime/Dogfight/FlightPath.cs`: one input frame per game frame, 900 frames at 30 a second. It banks each way, rolls both ways, climbs on boost, brakes, turns hard, flies an S-curve and uses the breath, a missile and the wingman, firing in between. `FlightPathTests` pins it.
- The development player flies it with `-phase0Route clip`. With `-phase0Film`, the existing [probe](../../unity/SpaceDragon/Assets/SpaceDragon/PhaseZeroProbe.cs) fixes the step at exactly 1/30 s and saves every frame and the game's own sound mix. The clip pilot waits a fixed number of frames, never real time, before it starts. So the old and the new build get the same keys at the same game times. Enemy waves use a seeded random number generator.
- Input goes through the ordinary keyboard and mouse path, like the Phase 0 autopilot. Nothing in the game is changed for the clip.
- If the dragon is shot down, the pilot restarts the encounter and keeps flying. `clip.json` counts the restarts.

What can still differ between the halves, and should: anything a change in the game itself caused, such as a new turn rate that takes the dragon somewhere else.

## Commands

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
| `SPACE_DRAGON_CODE_WORD` | Overrides the build's code word on the label |
| `SPACE_DRAGON_CLIP_COMMIT` | Names the commit for a player built before the code word stamp |
| `SPACE_DRAGON_CLIP_ROUTE=dogfight` | Films the older reactive autopilot instead, for a "before" from a player built without the clip path. It aims at enemies, so the halves only roughly line up |
| `SPACE_DRAGON_CLIP_PATH` | Flies a recorded path file instead of the built-in one |
| `SPACE_DRAGON_CLIP_FONT` | The label font, if the Windows fonts aren't found |

To record a new path from the reactive autopilot, run the player with `-phase0Probe -phase0Route dogfight -phase0Film -phase0RecordPath C:\path\flight.csv`. Record it at the fixed film step, or the replay's timing differs. Spelling letters during a breath charge are saved only where they are flight keys, so check the replay.

## Labels

The label's code word and commit come from `build-code-word.json`, which the [build stamp](../../docs/plans/quality-loop.md#code-words) writes beside each player after a build. That also names the right commit for an older player kept in `Space Dragon players`. Without it, the clip uses the checkout's HEAD and `NO CODE WORD`.

## Where clips go

Each clip is made in `artifacts/clips/<date>-<commit>/`, which git ignores: `dogfight.mp4`, `clip.json` (commit, code word, path, restarts, player identity, any player errors), and after a comparison `side-by-side-<old>-to-<new>.mp4` with `side-by-side.json`. The side by side is 1920 × 540, 30 seconds, with the new build's sound, plus a silent animated WebP preview under 5 MB, which needs ffmpeg with libwebp. A clip is never overwritten.

Then `node tools/clip/clip.mjs publish <lenovo/results worktree>` copies it to `docs/reports/clips/<date>-<old>-to-<new>/side-by-side.mp4` on the public `lenovo/results` branch (as LFS, like every `.mp4`) and rewrites the list in `docs/reports/clips/README.md`. Paul said on December 26 that privacy doesn't matter for these clips. He opens them on his phone at https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips, where each preview plays right in the list. The full video's link may download first on a phone, because GitHub serves LFS videos as plain files. The preview is a normal git file, not LFS, as `.gitattributes` says for `.webp`.

## Checks

`node --test tests/build-clip.test.mjs` checks the trim, the labels, the ffmpeg arguments and the archive, and makes a real side by side from two test videos where ffmpeg is installed. The flight rules run in `tools/unity/dogfight-statetest`. NOT TESTED outside Unity: the clip pilot inside the player, and whether two builds' halves line up frame for frame.
