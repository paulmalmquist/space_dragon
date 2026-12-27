# 11. Photoreal on the Lenovo

**Run this on the Lenovo, in the Codex app, with Local selected, right after [prompt 1](1-get-it-playable.md) has finished** (it can be the same thread). Checkout: `C:\Projects\sd-phase0`. Branch: `quality/photoreal`, from `origin/build/together`. The [shared rules](README.md#rules-every-prompt-shares) and [the quality loop](../quality-loop.md) apply.

## The goal

The journey from home looks and moves like a real Florida house and street, at the level of GTA V. That means believable light, materials, scale and motion, not film quality. Paul asked for this on December 25 and handed the judgment to the checks: "You don't need me to be able to achieve that." He added: "The other thing is making the motion smooth and lifelike."

## First, check where you are

If this isn't Windows with Unity 6000.6.7f1, or prompt 1 hasn't pushed `integrate/story-to-build` today, stop and say so in one line.

## What changes, and what doesn't

Paul's direction on December 25 changes one shared rule: quality work on existing scenes no longer waits for him to play them. Everything else stays, including:

- Look changes go in switched off, behind one setting per scene. **You** switch each one on, if it passes the checks below. Paul isn't asked.
- The dragon, the family, the house layout, the minivan and anything kids read stay as they are.
- No new gameplay, story, rewards or saves.

## Do it in this order

0. **Rebuild the Dogfight first,** with `tools/phase0/run-windows.ps1 -Scenes Dogfight`, so Paul can watch the new roll, camera and sound. Then:
   - Listen and watch with every new switch on, then with each one off: `EnableSmoothSlowMotion`, `EnableCameraLean`, `EnableRealisticAudio`, `EnablePropulsionStates` and `EnableMechaPanels` in `DogfightTuning`. If the dragon renders pink or the panels look wrong, the mecha shader is the first suspect: fix it, or switch `EnableMechaPanels` off and say why. Keep a switch on only if the autopilot's run still finishes and the frame times don't get worse.
   - Where the Sonniss library on this laptop has a better jet pass, wind or engine loop than the synthesized flight bed or roll whoosh in `DogfightSynth.cs`, use the recording instead: same loudness, same names, the source file and its license in the receipt. Leave the cockpit chimes as they are.
   - Push a short line to `lenovo/results` saying the Dogfight is rebuilt.
   - Then make this build's before-and-after clip with [prompt 13](13-build-clip-on-the-lenovo.md). Do the same after every later Dogfight rebuild.
1. **The look tier.** Add a "photoreal" tier to the scene generators for First Contact (`Editor/FirstContactProject.cs`) and Town Drive (`TownDrive/Editor/TownDriveLighting.cs` and its pipeline asset). Space Blocks lives inside First Contact. Leave the generated assets to the generators. Never edit them by hand. The tier sets:
   - Forward+ rendering.
   - Screen-space ambient occlusion as a renderer feature, at half resolution to start.
   - High dynamic range color grading, with ACES and a white balance for the time of day.
   - In the house: 2048 shadow maps with soft shadows on high, reflection probe blending and box projection, one probe per room.
   - Adaptive probe volumes, baked, for the house and the street.
   - A subtle vignette and the sun's lens flare. Motion blur, depth of field, grain and chromatic aberration stay off, as options ([VR rule R8](../../engineering/VR_READINESS.md)).
2. **Connect the eight finished models.** Use the slot list (`assets/game/night-shift/slots.json` and `NightShiftSlots.TryApply`), as the [night shift's Windows handoff](../../../tools/night_shift/README.md#windows-handoff) says: one static prefab per slot with three LODs, originals kept as `<slot>.v0` and shown if anything fails. For the cars, keep the material names Unity uses for paint, wheels and brake lights, and check the racks against `TownDriveFleetRacks.cs`. Swap the fighter in before `SpawnWave` scales the enemy.
3. **Fix what Monday's autopilot saw.** Only these four:
   - the P that stays lit on the dashboard while driving;
   - the abrupt road edge at the turn into the garden center;
   - the small, dark dragon that's hard to see in orbit;
   - the color jump where the launch video cuts in.
4. **Smooth the motion,** in the same scenes, against [the motion targets](../quality-loop.md#motion):
   - interpolation on every rigidbody the camera follows, with physics on a fixed step;
   - the follow cameras move in late update on a damped spring, and snap only on a cut;
   - animation changes blend over about 0.15 to 0.25 seconds, and feet don't slide on the floor;
   - frame pacing: find and fix any frame over 33 ms on the route, such as loading, garbage collection or a first-use shader.
   Count the long frames and the slowest 1% before and after.
5. **Build once, then measure.** Build First Contact and Town Drive with everything off, then with the tier and the models on. Take the same fixed views both times (the house views from prompt 1, the drive's 17 views), and a one-minute frame-time sample at 1366 × 768 for each.

## The checks that switch things on

A change switches on only if all of these hold. Otherwise it stays off, and the receipt says why.

- Every Unity test passes, and the autopilot still finishes each route.
- In the house, 95% of frames are under 16.7 ms. On the street, under 33 ms. If the full tier misses, try ambient occlusion at quarter resolution and shorter shadows before giving up on it.
- For each model: the night shift's two blind judges, shown the **real game's** pictures old beside new in both orders, prefer the new one for realism and fit, and agree it's the right object. A tie keeps the old one.
- For motion: fewer frames over 33 ms and a faster slowest 1% than before, and the autopilot's recordings show no new jumps. The judges watch old and new clips side by side and say which moves more like a real person or car.
- For the whole picture: the same judges, shown old beside new for each fixed view, say the new one looks more like a real place. They're told the targets in [the quality loop](../quality-loop.md#the-bar-as-things-a-machine-can-check), and nothing about which is which.

## Save as you go

After each step, push a few lines to `lenovo/results` under `docs/reports/2026-12-25-photoreal/`: what changed, the counts, the frame times, and the pictures' names. Pictures and recordings stay on the laptop. Paste the judges' one-line reasons instead.

## Done looks like

- `quality/photoreal` is merged into `build/together`, with each change on or off as the checks decided.
- `Play Space Dragon.cmd` opens the new version.
- The receipt lists every change, whether it's on, the frame times before and after, and the judges' reasons.

## Then stop

Tell the channel in under 150 words: what looks different, what stayed off and why, and the frame times. Name the one view that improved most, so Paul can open it if he wants to. Don't ask him to approve anything.
