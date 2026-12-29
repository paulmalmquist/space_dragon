# Prompt 26: the rapid laser, mirrored wings, rumble and Tripo enemy craft, on the Lenovo

**Tracking:** SD-185 · DF-24 to DF-29 · written December 28, 2026 (evening) · the Lenovo, **Local** · start from `build/together` · after 25

**Paste:** `Read docs/plans/astra/26-rapid-laser-and-enemy-craft.md on build/together and do it.`

Paul played the Dogfight on December 28 and asked for four things this prompt builds and checks:

> "instead of one long beam, make it a rapid laser shot. not repeating."

> "the left burner on the dragon is asymmetrical with the one on the right."

> "Add rumble" (his PlayStation controller, plugged in by USB)

> "i really dont want to see the lazy visuals either in the dog fight. we now have tripo"

The larger plan (cockpit, inside the dragon, Maria's shield, the flyer's clock) is in [DOGFIGHT_PLAN.md](../DOGFIGHT_PLAN.md); none of it is in this build yet. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. **One Windows build for all of this** (Paul asked for fewer builds). No cloud build.

The code word for this change is **QUICKSILVER**. Check the corner of the screen before you film.

## What changed

- **Laser (`LaserShot.cs`, `ShipWeaponsVfx`, `DogfightEncounter`):** one press of the left mouse button or R2 is one twin shot; holding never repeats. Fastest seven shots a second; a tap during the 0.14 s recovery is kept and fires when ready. Each shot is two 30 m bolts at 1,600 m/s from the wing muzzles, with a 0.06 s flash on each live wing. The hit is decided when fired and lands when the bolt arrives, on the ship it hit as that ship moves. 12 damage a shot (was 8 a held pulse). Large craft shots land the same way. The two autopilots (`-phase0Probe` and the sabotage pilot) now tap instead of holding.
- **Wings (`WingMirror`, `WingMirrorMath`, `DragonPresentation`):** the Oscar clips pose the two wings differently, so the burners on the wingtips didn't match (about 2.2 m apart from mirror images in the game). The left wing chain now takes the right's pose, mirrored, every frame (22 bone pairs). `-wingMirror left` makes the left the master, `-wingMirror off` shows the clips as before.
- **Rumble (`RumbleState`, `DogfightRumble`):** `Gamepad.SetMotorSpeeds` on the pad in use: laser tick, hits, collisions, missiles, rolls, perfect rolls, explosions and kills by distance, the flyer leaving and returning, disabled; a hum while boosting or breathing; a double tap every 0.6 s while a missile is locked on. Pause menu row 6: **CONTROLLER RUMBLE: FULL / HALF / OFF**; `-rumble off|half|full`. Motors stop on pause, focus loss, keyboard use, pad change and scene unload.
- **Snapshot fields:** `laserBoltsActive`, `burnerMirrorGap` (m), `mirroredWingBones`, `rumbleLow`, `rumbleHigh`, `rumble`.
- **Tripo enemy craft:** five models made in Paul's Tripo account tonight (fighter e01, racer e02, grappler e03, gunship e04, large craft e05; [made.json](../../../tools/tripo/made.json)), fetched by the relay to `claude/tripo-inbox` under `tools/tripo/relay/inbox/sd185enemies-af392653/`. Not in the game; part D judges them.
- **Measured outside Unity:** 478 of 478 Dogfight state tests (19 new: laser 8, wing mirror 4, rumble 7), Dogfight compile check clean, the wing check at 0.00 mm in all three clips (`python3 tools/dragon_wing_symmetry/check.py`), build notes tests 29 of 29. NOT TESTED in Unity, and no controller has been felt.

## Do

### A. Tests and build

1. Pull `build/together`. Run every Dogfight EditMode test. New: `LaserShotTests`, `WingMirrorMathTests`, `RumbleStateTests`; changed: `WingLaserQueryTests` (12 a shot), `ControllerInputTests` (six pause rows). All must pass.
2. Rebuild the Dogfight for Windows (development build, as for SPANNER).

### B. The laser

3. Fly 2 minutes at 60 fps with the mouse, then 2 with the PlayStation pad. Hold the button for 3 s: exactly one shot (`shotsFired` +1). Tap as fast as you can for 3 s: about 20 shots, none lost when you tap quickly. Say whether the bolts read as quick separate shots, whether they land on the ship (not ahead or behind it), and whether 12 a shot feels too strong or too weak against the four roles.
4. Run `-phase0Probe` once and `-largeCraft -phase0Probe -phase0Route sabotage` once. Both pilots now tap; report waves cleared and whether the craft still falls inside 90 s. Don't retune.

### C. The burners

5. With the default build, read `burnerMirrorGap` from the snapshot in cruise, boost and brake: it must be under 0.02 (metres). Take a still from straight behind the dragon (chase view, wings level) with and without `-wingMirror off`. If the wing that moved looks wrong, try `-wingMirror left` and say which of the three Paul should see. Watch for skin tearing at the left shoulder.

### D. Rumble (Paul's controller)

6. Plug in the PlayStation controller by USB. In 3 minutes of play, feel: each laser tap (a light tick), a hit (a thump), scraping a rock (a hard jolt), boost (a low hum), a locked missile (a double tap every ~0.6 s), and the dragon disabled. Pause: the motors must stop at once. Switch to the keyboard: stop. Try HALF and OFF from the pause menu. Note any rumble that keeps going after its event, and anything that feels too strong.

### E. Tripo enemy craft (judging only, nothing switched on)

7. Pull `claude/tripo-inbox`, copy `tools/tripo/relay/inbox/sd185enemies-af392653/*.tripo` to `.glb` in a scratch folder outside `Assets`, decode them with `npx @gltf-transform/cli copy` and `dequantize` as [the Tripo README](../../../tools/tripo/README.md#from-download-to-game) says, and look at each in the Editor at its target length (fighter 12 m, racer 7 m, grappler 10 m, gunship 18 m, large craft 90 m). Report triangles, texture sizes, which way each faces, and whether any looks broken, cartoon-like or melted. Put four views of each beside today's `drone.glb` in `docs/reports/2026-12-28-quicksilver/craft/`. Don't import into the game.

### F. Film

8. Two 60 fps takes under a minute each for Paul: a hand-played fight with the new laser (mouse), and the same seconds side by side with SPANNER's flight take. Push to `lenovo/results` under `docs/reports/clips`.

## Report

Receipt in `docs/reports/2026-12-28-quicksilver/README.md` with the commit, test counts, step 3's shot counts and notes, step 5's gaps and stills, step 6's notes, the craft table and clip links. Update DF-24 to DF-29 in the [master list](../MASTER_LIST.md#g5--dogfight). Tell Paul in three lines: does the laser feel like rapid shots, do the burners match now, and how does the rumble feel.
