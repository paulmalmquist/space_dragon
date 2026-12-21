# From the hall to the garden center

December 18, 2026 · [SD-108 and SD-109](../decisions/2026-12-18-drive-from-home.md) · [Review environments](../../REVIEW_ENVIRONMENTS.md) · [Asset checklist](../../ASSET_CHECKLIST.md)

## Play this build

Open Town Drive at `/space-dragon/drive/` on the development server, or open **Drive-From-Home.html** directly in desktop Chrome or Edge. This is an offline copy of the Town Drive lab. Keep the file in the same place for repeat visits. The browser can assign separate storage to different files. The older First Contact build remains the place for the story opening, upstairs exploration and Assembly.

| Where | Player action | Watch or listen for |
| --- | --- | --- |
| Hall | Choose **Walk from home**. W moves forward, S backs up. A and D sidestep. Drag or use Q and E to look around. Click the prompt to walk without holding a key. | The window shows the same yard that is outside. A runner, wall hooks and bags lead toward the door. |
| Front door | Space, F or click to open. Keep walking. Back up to reopen from outside. | Clear the swing of the door. Listen for indoor steps giving way to the porch, latch and yard. |
| Driveway | Follow the path around the rear of the white van. Interact at the driver's door. | The door, mirror and glass swing together. The view ducks under the opening, settles on the seat, then the belt and engine sound. |
| At the wheel | Release W and press it again. S brakes. At the first stop sign, look both ways and press W again. A and D can override the steering. | A held walk key cannot launch the vehicle. The initial left and immediate right have steering guidance. Take over on Green Island. The separate gentle steering option governs the rest of the drive. |
| Road | Use V for the cabin or chase view, C to cycle, M for the map and Esc for pause. Pause offers a fresh walk. | Check passing cars and people, curb detail, the dog, sprinkler, wading birds, and the change in sound in the cabin. Reduced motion suppresses some effects. |
| Home Depot | Follow the loop via Hypoluxo and Jog. Stop near the Lantana turn and press F or click the store prompt. For a short review, choose **Home Depot** on the title screen. | Look for the garden entry before the road prompt. The visit uses a scene change. The road and its traffic pause. |
| Garden center | Follow the signal with W or click to walk. Look right at the low yellow bags. Space, F or click picks up the piece. Esc returns. | Compare the banks of annuals, overhead shade, tank, cart and heavy bagged stock with [NR-10](../world/REFERENCE_LOG.md#nr-10--garden-center-walkthrough). Wind gives way to fan noise and a quickening tone. |

**Quick drive** retains the existing route and checkpoint path. A fresh practice walk protects a previously earned loop unless the player explicitly chooses a fresh start. The garden find uses one independent `space-dragon.drive.garden.v1` marker. Repeat visits replay the search. Blocked storage falls back to the active session. Neither activity grants an Assembly part or modifies the learner record.

## What changed and what remains

| Area | Implementation | Next check |
| --- | --- | --- |
| Continuity | A 28.4 m path with limited sidesteps and backtracking connects hall to driver door in the driving scene. Camera, van and traffic remain in one world. | The downstairs footprint and garage alignment remain estimates. This is a furnished entry, without unrestricted movement between all rooms. |
| Physical presence | Camera height follows porch and driveway levels. The seat uses the cabin mount, tire contact shadows and a two-axle transition onto the road. | Compare the entry speed, turn radius, steering weight and mirror visibility on the family PC. There is no hand animation. |
| Neighborhood | Original garages, varied windows and roofs, lawns, planting beds, shoreline details and a landscaped driveway support the existing mapped road. | The outer road is compressed and the return connector is invented. Facades and vegetation still repeat. Check silhouettes and ground contact in the distance. |
| Street life and sound | Pedestrian paths follow connected sidewalks. Traffic, sprinkler, dog, ibises, footsteps, door mechanisms and engine cues respond to the player's position. | Review timing in both travel directions through actual speakers. These are staged routines. |
| Performance | Adaptive resolution, bounded graphics submissions on software renderers, lower-detail secondary views and distance-based foliage and traffic. The garden visit allocates its scene on entry and disposes it on return. | Measure frame times and controller latency on real hardware. CPU-rendered captures and triangle counts cannot establish a frame-rate target. |

**Largest remaining break.** The store is accessible from a stop on the route. The physical parking turn, reversing into a stall, getting out and walking through the entrance to the search still need to connect. Resolve those transitions before wiring this trip into the campaign. The piece's function and story placement are open.

## Verification

The browser and native changes share a base of `96a2d29` on `codex/first-contact-journey`. Test the artifact and source together. The generated HTML and private references stay outside Git.

- Build the browser and run `npm run test:unit`. Check `python3 tools/check_foundation.py`, `python3 -m unittest discover -s tests -p 'test_*.py'` and `python3 tools/verify_family_references.py`.
- Build with `node tools/town-drive-offline/build.mjs`. Check all 30 embedded asset records and credits with `node tools/town-drive-offline/check.mjs --inspect`. Run `node tools/town-drive-offline/check-departure.mjs` against the packaged file. Set FC_CHROME to a local Chromium executable when required. This command uses keyboard events, an offline context and a controlled animation clock. It checks the SHA-256 of the artifact before and after the run and writes the local departure receipt.
- The browser tests use simulation ticks to check elapsed game time and count rendered frames separately. The controller release check waits for the graphics readiness barrier. These address timeouts in the preceding revision. The prior run is not a pass for this revision.

### Native coverage

Unity TownDrive contains a separately implemented hall, guided boarding, controls and positional sounds. Use **Walk from home** at the stopped home spawn. R restarts the walk before the handoff. The browser-only garden center and additional first-right assistance have no native parity claim.

A managed harness passed 22 .NET checks, including eight departure cases. A route comparison passed 14 groups with 161,426 assertions and a 17,500-tick lap with zero contacts. A managed reference compile used stand-ins for Input System and rear-view rendering. The matching Unity Editor and complete imported meshes were unavailable. The 30-case EditMode suite, shader compilation, actual native presentation, gamepad, audio, headset comfort and performance remain untested on the target machine.

### Review status

Implemented for practice. Visual samples use a software renderer and a stepped clock. Human art, hardware and release review remain open. No deployment or default-branch merge. Quick drive and the separate First Contact build remain available for comparison.

## December 18 test results

The delivered copy is 30,218,437 bytes. Its SHA-256 is `aa085965df93fcf0d29cf9492d4d0b1e8f6ebbb4ae0d679a21299960c42d0705`. The local build used Node 24.24, Python 3.12 and Chromium 158 with software WebGL.

| Check | Result |
| --- | --- |
| TypeScript, production bundle and unit suite | Passed. 430 of 430 Node tests and 51 Python tests passed. Foundation checks and all 18 existing photo inventory records passed. |
| Offline file, with no debug API or injected save | Passed. All 30 embedded assets, credits and file hash checked. No external requests or browser errors. A keyboard run recovered the garden piece, returned to the menu, walked to the van, paused and resumed, boarded with W held at zero mph, reached zero mph at the sign, entered Green Island, restarted the walk, reloaded the saved find and launched Quick drive. |
| Contact and motion | A separate Babylon probe sampled 777 foot positions across the center and both path margins and 192 tire or center positions. The camera cleared the moving van door. Simulated departure reached the first stop after 375 ticks, about 2.28 m before the line. |
| Retail district | A developer run used acceleration, brake and steering inputs from the hall through both road checkpoints to route distance 1,329.83 m. No recorded contacts. The Home Depot facade and garden pylon were visible through the windshield. In a first pass the van still had 0.14 m/s of forward motion when entering, so the visit correctly zeroed its velocity. A second pass stopped fully. After recovery, the full parked state, including position, heading, elapsed time and checkpoints, matched exactly. |
| Local review alignment | Current browser and First Contact offline inputs and outputs match. No current Unity player on this machine. GitHub runs are tracked separately on the branch. |

The recordings use stepped game frames and render the game's Web Audio cues against the recorded movement. There is an edit between Green Island and the Jog Road approach. The recording is for art, sound and continuity review. Measure live frame rate on the target computer.
