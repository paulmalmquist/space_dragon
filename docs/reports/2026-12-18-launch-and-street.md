# Launch night and the front walk

December 18, 2026 · [SD-105](../../ideas/INBOX.md#four-parallel-tracks-for-the-first-minute) · `codex/first-contact-journey` · In review

**First Contact** starts at the computer. Choose **Start with sound** or **Play quietly**. Press **Space** to watch the launch. When the view returns to Luke, hold **W** to walk out with Dad. The pod stays visible through the sliders. Open it, advance through the five suit introductions, scan the diamond and walk back to the computer. Reload to check the map. The game can also take the family to the next landmark with **Go together**.

**House tour** opens on the title screen. Use the view picker, arrows or a swipe. **Walk around** is separate practice. Go through the doorway by the TV and cross the kitchen. From the entry hall go into the garage, pass the parked car, turn at the street and come back through the front door. Try the reverse trip. The tour leaves both saves alone.

## Eight checks for this build

These are the eight items in the current request. The [production order](../../ORDER_OF_OPERATIONS.md) still targets the first recovered component, installation and a changed save.

| Item | Change | Next check |
| --- | --- | --- |
| 1 · Reliable startup | The old wall test timed out reading state while the scene was still loading. Practice checks wait for the mode, a rendered frame and three consecutive scene-ready frames. A local launcher checks built contents against the working source. | Compare hosted and device startup. Preserve the jump, wall, door, motion and camera assertions. |
| 2 · Interior | The kitchen return, dishwasher, runner, entry hall, bags, shoe bench, overhead door, work shelves and bikes connect to the walkable plan. | Check the hall turn, door widths and garage depth against the [walkthrough](../REFERENCE_HOME_VIDEO.md). |
| 3 · Exterior | Entry arch, open front door, roof edge, shutters, lamps, driveway, footpath and parked car share the same openings as the interior. | Check the facade from the street, then the porch at walking height. The front door stays open and the garage door stays raised. |
| 4 · Lighting and surfaces | Warm hall light, cooler strip lights, local occlusion, soft driveway light, tile, concrete and reflective glass separate the spaces. | Inspect the floor contact, window reflections and porch light in motion on the family PC. Photorealism and owner approval remain open. |
| 5 · Neighborhood | The local street picks up the curb, white post, stop sign, red hydrant, low wall, planting and nearby roofs. | Compare the turn from the driveway. The road beyond the junction, full driving route and van handoff are separate work. |
| 6 · Movement | Luke lifts a foot on pivots and plants each stride more consistently. Dad brakes on approach and has limits on speed and turning. | Try abrupt stops and reversals at the patio doors with a physical controller. |
| 7 · Family | Luke reaches, looks to Dad at the pod and turns to the map on return. Dad reacts to the landing, follows and waits near the desk on a detour. | Check both characters in the same frame. Two existing reference rigs are in play. Other family members still use their introduction cards. |
| 8 · Launch and impact | A live monitor feed gives way to the distress signal. The camera sees the pod descend, strike the lawn and settle with a short plume, surface dust and a sound cue. | Compare watching, walking early, using Go together, pausing and resuming. No new story reward is tied to the film. |

## What is inferred

The [house register](../../ASSET_CHECKLIST.md#house-register) separates layout, look and release decisions. The interior recording at 00:50–01:04 informs H08. The kitchen and dining references at 01:10–01:21 inform H07. The workstation is downstairs for play. Room sizes, the connection to the front wing, the facade and the exact position of the car are estimates. The side room and upstairs remain outside this walk.

The driving recording shows the white post, hydrant and pale boundary around 00:17, then palms and roof shapes around 00:29–00:38. These are visual cues for N01. The street is a compact study with a different time of day and estimated spacing. No home video, driving frame, house number or private family photo is packaged in this change.

## Timing and saves

| Seconds after Watch the launch | Full motion |
| --- | --- |
| 0–0.83 | The rocket lifts and the picture breaks up. |
| 0.83–1.18 | The signal takes over the monitor. |
| 1.18–1.65 | The camera cuts outside and follows the pod down. |
| 1.65–2.35 | The pod settles, then the camera returns to Luke. |

The signal checkpoint is written at the action. In the browser, early movement settles the pod and starts the walk. Reduced motion skips the shots. Loading the signal resumes the leg without replaying the impact. The chapter and practice save formats are unchanged. The launch here is a broadcast at home. Boarding the completed dragon and entering orbit is a later sequence.

## Unity review

The Unity source has a kitchen, dining area, porch, garage, front walk and street backdrop. Its walk stops at the driveway hedge. The street is a camera view in this version. From pause, use **House tour**, **R** or right-stick press. Use arrows or the left stick for the next view. Esc, Start, Space or Cross returns to pause. Run `node tools/unity/sync-contact-views.mjs --verify` to compare the 15 camera marks and four timing constants. The new fixed views are for a flat screen. [VR notes](../engineering/VR_READINESS.md#comfort-register) keep the future head pose separate.

## Verification

The portable review is a local desktop build for a WebGL 2 browser. Its SHA-256 is `0c829e0c0ecca0951f0a888319e7ab17105cfacc683ed7a08a20f75add5d593b`. Build both formats before running the [local inventory](../../REVIEW_ENVIRONMENTS.md#local-review-status). The review files and machine-specific receipts stay outside source control.

| Check | Evidence |
| --- | --- |
| Browser sources and assets | `npm run test:unit` passed 367 tests, including the browser and Unity camera synchronization check. `npm run build` passed TypeScript and the four-entry production build. Vite still reports large chunks. |
| Startup and doorway | The [previous build](https://github.com/paulmalmquist/space_dragon/actions/runs/50388202455) reproduced a five-second startup timeout. The first state read could take 22.8 seconds on software WebGL. Waiting for visual readiness let the same assertions pass. A development-server reload from concurrent art edits interrupted one integration pass. The isolated replay passed in 1.4 minutes. |
| House loop | The traversal test steers from the desk around the car and back through the house in both directions, checks floor height and penetration, restores poses at three landmarks and preserves the module and spark. The geometry check cleared 180 doorway samples. This is simulation and geometry evidence. |
| Motion | The two existing rigs ran in Babylon’s CPU engine. The planted-walk test reduced average toe drift in the measured segment from 4.0 to 0.8 mm per frame at 60 Hz. The companion tests cover obstacles and turning from 20 to 120 Hz. |
| Native code | Standalone and WebGL C# reference builds compiled. 33 First Contact rule tests, 31 traversal rule tests and 35,996 cross-engine comparisons passed. Traversal export verification covers 16 scenarios, 10,329 steps and 701 samples. Playground and camera exports, Unity metadata and 19 imported assets verified. |
| Project checks | 51 Python tests passed. Foundation structure and the inventory of 18 reference images verified. |
| Portable game | `node tools/first-contact/check.mjs --full` passed offline in Chromium 158 with software WebGL. The sequence recorded launch, distress, descent, impact and walking in order, then backyard, suits, scan, archive, map and restored map. It checked all 15 views, wrap, a direct room selection, unchanged saves, and the walk into the kitchen and back. No page errors or unexpected requests. |
| Controls | A separate fixed-step run exercised pause and resume during the launch, early walking, Go together, restart and reduced motion. The practice camera cuts away the roof and high walls indoors to show the route. House tour and First Contact use full room views. |
| Review environments | `npm run review:status -- --check-browser` passed for production and portable. The inventory has 12 Windows/web Unity player slots. No local Unity player receipts were available here. No stale installs on other machines were removed. |
| Front loop in the portable build | A separate 20 Hz capture run started at the default practice spawn. W/A/S/D input crossed 17 position and room checks, including garage, driveway, street and front door, ending 7.6 cm from the desk mark. The story slot stayed unchanged. |
| Touch | Chromium at 390 × 844 passed both swipe directions, wrap to the last view, view picker updates, close, unchanged saves, the launch and a tap to reach the backyard. An initial immediate tap after a swipe missed. The retry allowed the swipe to settle and verified the pointer and click events. Physical touch latency is unmeasured. |

The 38.45-second review clip uses actual WebGL frames with a fixed 20 Hz clock. The computer, impact and walk lead into a 15-view tour at 9.2 seconds. The sound mix uses samples from the game’s synthesis code and omits browser narration. Frame pacing in this clip cannot measure device performance.

**Open.** The Unity Editor, two scene-based physics checks, GPU timing, controller feel, speaker output and a first-time player review still need hardware. The branch is for review. Source verification alone does not establish a release or deployment. Paul’s story and approvals remain open.
