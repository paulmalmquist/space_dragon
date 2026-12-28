# Prompt 22: Luke's arm swing and the boarding suit, on the Lenovo

**Tracking:** PG-06, DF-16 · written December 28, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/22-arm-swing-and-boarding-suit.md on build/together and do it.`

Paul watched the SKYLIGHT Playground film and the PERIGEE boarding film on December 28 and said: "Luke playground his arms don't swing realistically" and "the person jumping out of the dragon in dogfight doesn't look like the suit from the tutorial environment". The cloud found both causes and fixed them outside Unity; this is the Unity half. Run it after prompt 21, in the same thread if it's still open. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. No cloud build.

The code word for this change is **TETHER**. Check the corner of the screen before you film.

## Part A · Luke's arms (PG-06)

**What was wrong.** Luke's four walking and running loops are adult Rocketbox motion capture. At Playground speeds (4.6 m/s running, 8.2 sprinting) he plays the sprint loop, and measured against his chest the run and sprint loops hold both upper arms behind the body the whole time (never more than 1° in front), up to 38° out to the side, with the elbow going from 33° to 130°. The run loop's arms are barely tied to the legs (correlation -0.58). So the arms flap sideways instead of swinging.

**What changed.** `ArmSwing` (Traversal/Core) works the arms out from the legs the loops just posed: each arm swings opposite the leg on its side, by more at speed (about 28° walking, 53° running, 75° sprinting), comes in front of the chest, stays 8 to 11° out, and the elbow bends more on the forward swing (20° walking, 67 to 89° running). A light pendulum carries the arms on about 6° when he stops short or lands, then settles in half a second. `PersonAvatar` aims the upper arms and forearms; jumps, rope swings, climbs, bonks and reaches still own the arms while they play. The Arena's Luke and his sidekick use the same avatar, so they change too.

**Switch:** `PersonAvatar.NaturalArms`, on. `-oldArms` brings back the baked arms.

**Measured outside Unity:** the new [arm meter](../../tools/unity/arm-meter/README.md), 9 of 9, fails the old run and sprint arms and passes the new ones at 30, 60, 144 and 240 Hz and on uneven frames. 100 of 100 traversal EditMode tests, Playground compile check clean. NOT TESTED in Unity.

## Part B · the boarding suit (DF-16)

**What was wrong.** Prompt 16 drew the boarding member as a placeholder capsule with a helmet and a backpack.

**What changed.** `BoardingSuitFigure` (Runtime/Dogfight) builds the member's chapter one suit, fully on, from the same StoryData files, armour and weave pictures and colours `StoryCompany` uses: Luke's is the blue plates with orange light. It's moved by the same skeleton, posed to lean into the flight with the arms swept back, crouch on the hull with both hands working while dismantling, and stand to climb back in. Only the suit is drawn: it covers everything below the head. The head stays under the placeholder helmet, now sized to a head, until Paul picks one from the helmet workshop. No body, face or likeness is loaded. The Windows Dogfight build now copies just those StoryData files into `StreamingAssets/Story` (`PackBoardingSuits`); the shared front door player already carries them. If any file is missing the member keeps the capsule and the log says why.

**Switch:** `DogfightEncounter.SuitedBoarding`, on. `-boardingCapsule` brings back the capsule.

**Measured outside Unity:** a Python test keeps the colours equal to chapter one's and reads all five suit files to their last byte the way the figure does. Dogfight compile check clean. A rest, flight and work pose rendered from the suit file is in [the receipt picture](../../reports/2026-12-28-tether-suit-poses.png). NOT TESTED in Unity.

## Do

1. Pull `build/together`. Run the Traversal and Dogfight EditMode tests (the nine `ArmSwingTests` included). All must pass.
2. Rebuild Luke's Playground for Windows with `tools/unity/run-playground.ps1` (setup, test, windows) and film the same minute as SKYLIGHT: `-phase0Probe -phase0Luke -playgroundMotion on -phase0Film`, then again with `-oldArms`, each with its own empty output folder. Make a side by side, old on the left.
3. Watch Luke at a run and a sprint: arms forward and back opposite his legs, elbows bent, hands not flying out to the side. When he stops short the arms should swing on a little and settle. Jumps, swings and the landing crouch should look the same as SKYLIGHT. Note any frame where an arm goes through the body or twists at the wrist, with its time.
4. Rebuild the Dogfight for Windows. Check `SpaceDragonDogfight_Data/StreamingAssets/Story` holds the five suits, four skeletons and six pictures. Rerun the boarding rehearsal exactly as in the [PERIGEE receipt](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-perigee/README.md): `-phase0Probe -phase0Route boarding`, then `-boardingUncapped`, then `-phase0Film`, then `-phase0Film -boardingCapsule`, each with its own empty `SD_PHASE0_OUTPUT`, and `node tools/phase0/boarding.mjs <60> <fast> <film>`. Search `player.log` for `Boarding keeps the capsule`: it must not be there. The suit-outside-frame count must stay 0. Report frame pacing beside PERIGEE's.
5. Watch the boarding film: Luke's blue suit with orange light leaves the hatch leaning forward, crouches on the fighter while it comes apart, and climbs back in, with the placeholder helmet on his head. If the plates look flat with no panel detail, the Lit shader's normal map variant was stripped from this build: say so, don't fix it yourself.
6. Push both films and side by sides to `lenovo/results` under `docs/reports/clips`.

## Report

Receipt in `docs/reports/2026-12-28-tether/README.md` with the commit, test counts, frame pacing and clip links. Update PG-06 and DF-16 in the [master list](../MASTER_LIST.md). Tell Paul in two lines whether Luke's arms look natural now and whether the boarding member looks like chapter one's suit.
