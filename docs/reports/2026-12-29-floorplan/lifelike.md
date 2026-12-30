# LIFELIKE · The family, yard and Evenfall

December 29, 2026 · SD-176, SD-190 and SD-192 · `lenovo/shared-cast` · Windows development review

**CONFIRMED direction** in the [inbox](../../../ideas/INBOX.md). Fit the suits closer, make the cast recognizable in motion, check Dad and First Contact, and bring the yard and crew into one build. **IMPLEMENTED** on top of [SHORELINE](shoreline.md) with [CADENCE](../2026-12-29-cadence/README.md) and [OUTFIT](../2026-12-29-outfit.md). The chosen performances and fabric treatment are **PROPOSED**. Final likeness, naturalism and release approval remain open.

## What changed

- First Contact uses the shared family rigs and clips for Luke at home and the girls at school. Its cutaway draws the same Luke. The traversal controller keeps its physical movement and adds gaze, lean and recovery. The Playground yard is a solo route. Arena has the partner. Paul and Maria use their fitted bodies and sealed helmets, with weight shifts, a two-hand reach toward Luke’s boots and a follow-through. The older browser reference retains its simplified partner.
- The five original suits keep the collar, gloves and emitters. [Suit fitting](../../../tools/tripo/suit_fit.py) moves the rigid-looking outer panels closer to the fabric, interpolates skinning at joints and softens the silhouette. Shared material settings reduce metallic shine. The [update procedure](../../../tools/story/README.md) starts from the original mesh so it cannot shrink with each export.
- The measured median left-shoulder gaps in millimetres changed from 17.2 to 5.61 for Paul, 11.63 to 3.89 for Maria, 8.81 to 3.24 for Luke and 6.63 to 2.21 for each girl. In the 80-pose sample, mean fractions of vertices behind the local fabric plane dropped from 4.9–8.6% across actors to 0.13–0.36%. This geometric proxy leaves some risk at deep bends.
- The shared face and motion layer brings hair fit, eye detail and blink timing into the chapter. Inside Evenfall each operator works to a different rhythm. Repair spares and the jump wheel follow the existing puzzle state. The family lawn keeps its white fence and lake opening. The later seated playroom correction is tracked separately in [HOUSE_LAYOUT](../../plans/HOUSE_LAYOUT.md).

## Build and checks

The Windows export used Unity 6000.6.7f1 in the existing prepared checkout at `a644fb24`. The build stamp records that host revision. The staged runtime was `23a414ff` plus the test-only edit committed as `2308aa38`. The generated scenes and existing Town Drive base came from the prepared project with selected Town Drive updates. This was a selective export. The local `Build.json` lists the hashes of staged inputs, all 151 StoryData files and all 524 files copied to Play. The title, First Contact, Town Drive, Playground, Arena, Relay Run, Dogfight, Launch Lab and Orbit Lab share this one export.

The exclusive slot ran 20:35:32–20:51:12 ET. The Editor closed, six newly generated meta files were moved to private evidence, and all 7,260 original file hashes and Git status matched before handoff to CROSSING. Previous builds stayed in place.

| Check | Result |
| --- | --- |
| Unity EditMode | 65/65 selected across First Contact, appearance, traversal, crew and equipment. The first run passed 64. The fixture now looks up literal part names containing slashes. The same damage, spare, reset and jump assertions passed. |
| .NET | Chapter 19/19, First Contact 137/137, Dogfight 628/628, traversal 105/105, Playground night 10/10 and stamp 29/29. The original cloth assertion was updated to check the new tint and matte finish. |
| Export checks | Suit fit and full cast pack reproduced. Yard check found no playset, former fence or blocking shrub. Node traversal and Playground 29/29, scale setter 1/1. |

## What the recordings show

The local viewer is `Downloads/Space Dragon LIFELIKE/Watch.html`. The player in `Play` is an independent copy. The review ran Windows copies with separate recorders and camera inserts. Nothing in the player requires the recorder. The review mixes the actual chapter voices, room and yard ambience, surface steps and gameplay clips at their event times. The camera recordings and live frame times were collected separately.

- **Arena.** The player reported the 52,134-vertex Paul suit, an 8,560-triangle sealed Paul helmet and Luke's shared head with 30 expression shapes. Maria's recording loaded her 8,456-triangle helmet. Each virtual-pad route logged 1,150 frames covering 80 m, a boost, climb, mantle, attachment and release. The body and helmet are shared. The boost still bridges the gap to the boots with light. Hand contact is not established.
- **Playground.** Luke runs from the desk, picks up both lawn sparks, crosses the gate, jumps and swings on the dock route. The yard film covers 83.6 m in 1,177 frames. [Luke follow-up](../../plans/CHARACTERS_PLAN.md) tracks Luke’s apparent age, wall contact and line motion against the current film. The legacy eye line still enlarges Luke. The climb alternates poses and the line still reads stiff.
- **First Contact.** The isolated observer starts at a linked-map checkpoint, drives semantic movement through the gate to x=12.27 m and back to the desk, activates the map, then checks both sisters are visible at the classroom bin. The camera in the first take clipped into the bin and its recorder returned no audio samples. The replacement uses a rear view at the bin and a frame mix of the actual ContactSound clips. It logged 1,472 frames, 460 without foreground focus. The observer ran in the background throughout. This route used scripted input.
- **The Hum.** The chapter's automatic inputs cover beats 2–5. All five actors reported the shared family definition and a supported portrait shader. The 92.43 s film follows the family from the room into the yard and shows the three suit markers at 55.95, 66.13 and 82.83 seconds.
- **Evenfall.** CROSSING recorded a cabin walk from a separate copy of the same player with its own observer. It shows all five station roles, the repair tools, three completed puzzles, three aligned drive rings and the jump back to exterior flight. The systems start at 100%. The final edit joins the second walk to the first take at 51 s before any drive inputs. The first take carries the full jump through the wake and regroup. The second take lost focus after its jump.

FFmpeg decoded all six H.264 films and their stereo AAC tracks. Edge opened every film, followed all 47 chapter links, reached the end of every film and passed a 390 px layout check. The files run at 60 fps, 1280 × 720 for the five ground films and 1600 × 900 for Evenfall. The player copy was rechecked against all 524 file hashes after rehearsal. Local `Review.json` records media hashes and timing summaries.

## Live checks

Three cold starts passed on the unmodified Downloads player, build `25e971e29f88498581108e868f47890c`, using `-frontDoorRehearsal 1`, then 2 and 3 in the same disposable directory. The first went from title to Goodnight and back in 368 s with reduced motion. The next checked the morning card, map and reward count. The last resumed mid-scene without a duplicate sunrise or reward, paused and returned home. No family slot was used.

At 1366 × 768 on AMD Radeon Graphics, D3D11, uncapped with VSync off, the built-in chapter meter reported valid data for 42,480 intervals. Median 8.260 ms, p95 12.064 ms and worst 64.880 ms. Five exceeded 33 ms. Two occurred in the title, one in countdown, one at the lift and one in Unfold. The chapter misses the zero-hitch target.

Separate Windows observers ran at a 60 fps target, 1366 × 768, without image capture. These use scripted input. The traversal timing includes review camera angles. First Contact keeps the gameplay camera. Focus loss is recorded below because the player can continue running in the background.

| Route | Logged frames | Median ms | p95 ms | Max ms | Over 33 ms | Unfocused |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Arena with Paul | 1,150 | 16.673 | 17.588 | 23.642 | 0 | 0 |
| Arena with Maria | 1,150 | 16.674 | 17.655 | 34.679 | 2 | 0 |
| First Contact | 1,422 | 16.674 | 17.470 | 36.012 | 1 | 0 |
| Playground | 1,175 | 16.668 | 17.549 | 37.005 | 1 | 1,175 |
| Playground repeat | 1,176 | 16.666 | 17.520 | 27.215 | 0 | 757 |

The [earlier Arena review](ensemble.md) recorded p95 17.230/17.222 ms with Paul/Maria and zero over 33 ms. Both current runs used the same virtual input course. The previous [Playground review](shoreline.md) measured p95 17.196 ms on the lawn route. Both new Playground timings lost focus, so neither establishes foreground performance. Diagnostic player startup and the first interval are outside the four route summaries. Retain the stalls for further profiling.

## Boundaries and handoff

Raw local evidence is in `C:/Projects/sd-slingshot/artifacts/floorplan/ensemble/union`. See `checks2.xml`, `export.log`, `recipe.json`, `StoryLive`, `*Live/metrics.json`, the five capture folders, `review-pack.log` and `review-edge.log`. CROSSING’s two takes and edit are under `C:/Projects/sd-flyer/artifacts/crossing`. All local player locks were handed back at 21:11:16 ET. The SEATED room and MANTLE combat follow-ups branched separately. Neither is in this build.

**NOT TESTED** with a physical controller, WebGL, a full npm or repository suite, or full routes through Town Drive, Relay, Launch Lab and Orbit Lab on this export. No final likeness or release approval.
