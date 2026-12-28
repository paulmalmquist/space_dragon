# Prompt 25: subsystem targeting and sabotage, on the Lenovo

**Tracking:** SD-182 · DF-18 to DF-23 · written December 28, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/25-subsystem-targeting.md on build/together and do it.`

Paul asked on December 28 for air boss fights where a weak spot needs a family member's sabotage because the dragon's weapons can't break it ("You sabotage it and then target it"), for targeting that picks out parts of a larger craft, for "tight animation on the family member flying onto the craft and sabotaging … Luna is good for these but all family members have their own ways", and for agile small craft you "lock on and sort of pull towards them as a flyer, then board and destroy in one sabotage". The cloud built the rules, the scene wiring and a review pilot outside Unity, all switched off. This is the Unity half: build it, play it, film it. The design is in [SUBSYSTEM_TARGETING.md](../../gameplay/SUBSYSTEM_TARGETING.md). All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. No cloud build.

The code word for this change is **SPANNER**. Check the corner of the screen before you film.

## What changed

- `LargeCraftState`: a 64 m placeholder craft with two shield emitters, two turrets, an engine and an armoured gold weak spot under its belly. Lyla's scan marks every part; the aim picks the nearest visible part, `[` and `]` or the mouse wheel cycle; holding the aim on a part locks it and the dragon's shots go to it. The weak spot glances off the dragon's weapons until it is sabotaged, then stays open 12 s. Turrets hold fire while a member is outside.
- `SabotageStyle` and `SabotageBeats`: each member's own way (Luna's goo is quickest, 1.44 s of work; Maria and Lyla 2.4 s), and five beats (launch, approach, land, sabotage, exit) with pose weights that never change in one frame.
- `BoardingState`: a part of a craft has its own latch just outside its surface; each member works at their own pace; on a craft part the member closes the last half metre firmly (`ClingGain`); an agile racer pulls the flyer in on a tether within 70 m. With the pull off, fighters behave exactly as in PERIGEE and TETHER.
- **Switches:** `EnableLargeCraft` and `EnableAgilePull`, both off. `-largeCraft` turns both on.
- **Measured outside Unity:** 459 of 459 Dogfight state tests (23 new), Dogfight compile check clean, the review pilot compiles for a Windows development build. Every member lands 3.48 s after leaving at 1.64 m/s and holds within 0.08 m while working; peaks don't grow from 30 to 240 Hz. Pulled flyers reach a jinking racer on 28 of 28 trips (16 without). NOT TESTED in Unity.

## Do

1. Pull `build/together`. Run the Dogfight EditMode tests, including `LargeCraftStateTests`, `LargeCraftSabotageTests` and `AgileCraftPullTests`. All must pass, and the boarding tests must pass unchanged.
2. Rebuild the Dogfight for Windows (development build, as for PERIGEE). Run the PERIGEE boarding rehearsal once without `-largeCraft` (`-phase0Probe -phase0Route boarding`) and confirm it matches PERIGEE: suit outside frame 0, same dismantle and recall.
3. Run the new review pilot: `-largeCraft -phase0Probe -phase0Route sabotage`, then add `-boardingUncapped`, then `-phase0Film`, each with its own empty `SD_PHASE0_OUTPUT`. Each writes `sabotage.csv` and a `[P0] SABOTAGE` line in `player.log`. Report from the 60 fps and uncapped runs: `complete`, `lyla`, `sabotages`, `closedWindows`, `landedAt`, `sabotagedAt`, the worst `cling` once the beat is `Sabotage` (target under 0.12 m), frame pacing beside PERIGEE's, and any frame over 33 ms. If the pilot never locks the weak spot or the craft never falls inside 90 s, say what the HUD showed and at what time; don't retune.
4. Play it by hand for five minutes with `-largeCraft` at 60 fps. Check, and note times:
   - **Targeting:** the pick follows the aim without flickering between two parts; `[` and `]` step bow to stern; the reticle slides, never jumps; the lock ring fills in about a third of a second.
   - **Weak spot:** shots at it only spark until it is sabotaged; the plate swings open; the gold takes hits while open; damage stays when it closes.
   - **The member (Luna in the lab):** out of the hatch leaning forward, a fast straight flight, a soft landing with no bounce or slide on the belly, hands on the plate the whole time the craft turns, then home. Watch for the suit passing through the hull on the way in; say when.
   - **Racers:** send a member to a racer (lock it, press B). Once close, the flyer should be yanked in along a straight line, land without a jolt and take it apart in one go.
   - Turrets stop firing while the member is outside.
5. Film two takes for Paul, 60 fps, each under a minute: the review pilot's `-phase0Film` take, and a hand-played racer pull. Make a side by side of the pilot take with PERIGEE's boarding take. Push both to `lenovo/results` under `docs/reports/clips`.
6. If you have time, play the sabotage once each with `LargeCraftSaboteur` set to `luke`, `paul`, `maria` and `lyla` in the scene's tuning (Editor only, don't commit the change). Say which feels slow or floaty.

## Report

Receipt in `docs/reports/2026-12-28-spanner/README.md` with the commit, test counts, the table from step 3, the notes from step 4 and clip links. Update DF-18 to DF-23 in the [master list](../MASTER_LIST.md#g5--dogfight). Don't switch anything on. Tell Paul in two lines whether the sabotage feels tight and whether the racer pull feels like a pull.
