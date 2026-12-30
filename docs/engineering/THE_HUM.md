# Chapter one, "The Hum": how it's built and checked

Windows standalone review with `-storyAuto 1 -storySeat 1` runs the [seated room check](../plans/HUM_FIRST_FLIGHT.md) without actors or save writes and exits.

SD-156 · [Decision](../decisions/2026-12-25-just-make-the-game.md) · [The chapter as written](../story/storybook/CH01_THE_HUM.md) · Code in `unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story`

One continuous scene, about six minutes, from the title to bed. It runs inside the First Contact player.

## The shared title in SUNRISE

Play enters the living-room opening directly. Continue restarts the current beat in the selected campaign slot. Pod, three-part scan and map events are written through FirstContactStorage and verified before the title uses them. The flight, homecoming and bedtime still run after the map appears. Completing bedtime installs the Core and awards one note. Continue shows the Day 2 sunrise once and opens the existing Space Blocks map. This is the current playable handoff while The Passenger awaits implementation.

Windows carries the story alongside the shared player. Cloud WebGL imports the same data into Resources and saves in the browser. Standalone film, preview and benchmark flags keep separate saves. The following controls describe standalone use. In Story, Escape or Start opens the shared pause menu.

## Playing it

| | Keyboard | Controller |
| --- | --- | --- |
| Do it, or hold | Space, Enter or the mouse button | A, or the right trigger |
| Go, steer, point | Arrow keys or WASD | Left stick |
| Pause | Esc. Space goes on, Esc again closes the game | Start |
| Sound off and on | M | |
| Words on screen | C | |

Nothing has to be read and nothing can be lost. Every wait finishes by itself. If nobody presses anything after the title, the chapter still reaches the end, in about seven minutes. The game remembers the last scene, including Goodnight, and starts there next time. A completed chapter resets to the start.

A right trigger press works at the title and on prompts. Holding it keeps a lift going. Repeated taps still get help. The scanner assists after ten idle seconds or fourteen seconds of unsuccessful steering. After an assisted find, the next target gives the player four seconds to aim independently. Staying idle keeps help on.

## What happens, in order

| # | Scene | What the player does |
| --- | --- | --- |
| 0 | Title over the back yard, then in through the door | Press |
| 1 | The countdown. The picture breaks up, a low note, something lands | Each press puts a block on Lyla's tower |
| 2 | Everybody walks out holding hands. Then three close looks at the pod before anyone touches it: the shape from the screen, warm and hurt, its hum, and who might have sent it (`UpClose`, SD-165) | Go forward, then press three times. Each look goes on by itself |
| 3 | Dad lifts the fence. The armor climbs up his arms | Hold |
| 4 | The pod hisses, Luna runs to Mom, and the shield goes up | Hold |
| 5 | Luke runs, climbs, leans too far and slips. Four silver limbs catch him | Go forward, then press |
| 6 | Luna finds a puddle | Press three times |
| 7 | The pod opens. Half a dragon stands up in the light. Lyla asks why, then scans it, and the town map unfolds | Point at the sparkly part, three times |
| 8 | First flight, hand in hand: the lake, the school, the big road and home | Hold to lift off, then steer through seven rings |
| 9 | The Core on its blanket, seven new places on the map | Press |
| 10 | Night night | Pat it, three times |

## How it starts

`FirstContactExperience.Start` hands over to `StoryNight` when the chapter's files are there. They live in `unity/SpaceDragon/StoryData`, beside `Assets`, so the other scenes' builds don't carry them. The Editor reads them from there, and `FirstContactProject.BuildWindows` copies them into the player. The older First Contact flow still runs with `-storyOff`, `-phase0Journey`, `-frontDoorRehearsal` or `-firstContactBenchmark`, inside the front door, and in the browser build, which can't read those files.

**Open:** the front door (`StoryBridge`) still opens the older flow. Connecting it needs `StoryNight` to report "pod opened" and "map saved" through `FirstContactProgress`.

## The code

| File | What it holds |
| --- | --- |
| `StoryStage.*.cs` | What every chapter is made of: the clock, controls, talking, walking, camera, prompts and fades. A chapter is a class that adds its places and scenes |
| `StoryCompany` | What chapters share and hand on: the five people, their suits, light and sound |
| `StoryNight.*.cs` | Chapter one: its scenes, one file per part of the night |
| `StoryRig`, `StoryCast` | The five people: recorded motion, and looking, reaching, holding hands and talking on top |
| `StorySuit` | Suits that grow from where the light first touches |
| `StorySet`, `StoryProps`, `StoryLook` | Places with light worked out beforehand, loose things, and live light, lens and color |
| `StoryFx`, `StoryGhost` | Everything made of light, including the dragon and the town map |
| `StoryVoice` | Voices with mouth shapes, music and sound |
| `StoryPaint`, `StoryFiles` | Materials copied from ones the scene already ships, so the engine keeps the shader versions they need. The file readers |

`Advance` moves everything by one step of time, and `Move` does the fades and then that. It doesn't use Unity's own animation or coroutines, so the chapter can be run faster than real time, stopped anywhere and photographed.

**Don't add serialized fields to MonoBehaviours that already ship** when testing a new DLL in an old player: a release player can't read a changed layout.

## Checking it

These switches go on the player's command line. They leave the normal checkpoint alone. A live peek can read that checkpoint. Film and snapshot runs play automatically.

| Switch | What it does |
| --- | --- |
| `-storyAuto 1` | Plays itself |
| `-storyPeek folder` | Saves what is on screen every three seconds while the game runs normally. **Do this before giving a version to anyone.** The two switches below step the clock themselves, and once hid a black screen |
| `-storyChapter 1` | Starts at that chapter |
| `-storyBeat 5` | Starts at scene 5 from the table |
| `-storySnap "2.5,8,30" -storyOut folder` | Runs to those seconds as fast as it can and saves a picture at each |
| `-storyFilm 12 -storyFrom 0 -storyUntil 60 -storyOut folder` | Saves every frame at 12 a second |
| `-storyOldMotion all` | Everybody moves about as they did before December 27, to compare. Or only some of `feet`, `turns`, `steps`, `changes`, `shoulders`, `landings`, `heels`, `hands` and `touch`. The [walking meter](../../tools/unity/walk-meter/README.md) checks each one |
| `-storyOldShots heads` | The camera as it was before ECLIPSE, when some shots cut off people's heads |
| `-storyNewLooks all` | Shows the looks that are written but still off: `moon` (soft palm shade), `puddle` and `flames`. Name only some to see those |

`cues.txt` in the output folder lists every line, cut and scene with its time. It also lists `jump` whenever a head, hand, foot or hip changes speed faster than a body can. A clean run has jumps only at scene changes.

While someone plays, `story-notes.txt` beside the game records frame rate, the slowest frame and drawing scale every two seconds. It stays on that computer. If the rate drops under 46 a second for four seconds, the game draws a little less sharply and skips lens blur.

## Making the files again

[tools/story](../../tools/story/README.md) makes everything in `unity/SpaceDragon/StoryData`: people, motion, suits, places, town, voices, sound and flat pictures. Sources and licenses are in the [notice](../../unity/SpaceDragon/StoryData/NOTICE.md) beside the files.
