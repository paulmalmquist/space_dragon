# Prompt 27: hear the new recorded sound (Dogfight, Playground and Arena, Town Drive), on the Lenovo

**Tracking:** SD-187 · DF-32 · written December 29, 2026, Playground, Arena and Town Drive added the same day · the Lenovo, **Local** · start from `build/together` · after 26, in the same build if 26 hasn't run yet

> **December 29, after the run:** the Lenovo ran this prompt, the Playground, Arena and Town Drive checks included (see the [receipt](../../reports/2026-12-29-combat-sound/README.md#lenovo)). Don't run it again. The next sounds, the Dogfight's cockpit warnings and enemy arrivals and the Town Drive's car sounds, are in [prompt 28](28-new-sounds-on-the-lenovo.md).

**Paste:** `Read docs/plans/astra/27-combat-sound-on-the-lenovo.md on build/together and do it.`

Paul asked on December 28: "make a list of the sound effects and sounds we are using in here and keep working on the sound design upgrading". The list is [SOUND_LIST.md](../SOUND_LIST.md). The first upgrade is the Dogfight's combat sound for the new fight in [DOGFIGHT_PLAN.md](../DOGFIGHT_PLAN.md): the rapid laser, Maria's shield, flares, repairs, warnings, the flyer, the cabin and hyperspace. The cloud designed 22 cues from CC0 recordings and measured them, but nobody has heard them. Two more upgrades ride in the same build: Luke's Playground and Arena swap their code-made beeps for 18 recorded sounds, and the Town Drive's directions are spoken by the story's narrator voice in place of Windows' built-in voice. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. **No extra build:** if prompt 26 (QUICKSILVER) hasn't been built yet, pull first and build once for both; if it has, this is one rebuild of the Dogfight, the Playground, the Arena and the Town Drive together.

The code word for this change is **SALVO**. Check the corner of the screen before you film.

## What changed

- **22 cue files** in `Assets/SpaceDragon/Dogfight/Resources/DogfightCombat/` (`.bytes`, ordinary Git files, 4.8 MB): 48 kHz 16-bit PCM after a 12-byte header. Unity imports them as text assets; nothing to set.
- **`DogfightCombatSound`** (new, added by `DogfightAudio` itself, no scene change): loads them at start, plays them through its own six voices and three loops, follows the Dogfight's sound switch and pause, ducks under cockpit warnings, and keeps its whole bus under 0.45 of full scale. Films record it through `FilmVoice` like the rest.
- **Playing now:** each twin laser shot plays `laser-left` and `laser-right` together (in place of the old machine-blast cue), and every completed repair or SPANNER sabotage plays `repair-done` (in place of the chime). Both only with `EnableRealisticAudio` on, as before.
- **Hooks only, silent until the fight code calls them:** `LaserImpact`, `ShieldUp`, `ShieldHum`, `ShieldHit`, `ShieldDown`, `Countermeasure`, `RepairClick`, `RepairWrong`, `MissileLock`, `MissileWarning`, `SwarmClock`, `FlyerThrust`, `FlyerDash`, `RepulsorShot`, `LaserOverheat`, `CabinTone`, `HyperspaceSpool`, `HyperspaceJump`. The table in [SOUND_LIST.md](../SOUND_LIST.md#dogfight--combat-set-for-the-new-fight-sd-187) says which plan action each one is for.
- **Switch:** `-dogfightOldCombatSound` on the player's command line turns the whole set off and restores the earlier sounds exactly.
- **Luke's Playground and Arena:** 22 files in `Assets/SpaceDragon/Playground/Runtime/Resources/PlaygroundSound/` (18 sounds, plus second and third takes of `jump` and `land`), the same 12-byte header and 48 kHz mono PCM. `PlaygroundSounds` loads them when each game builds its sounds and rotates the takes; any missing file keeps its old beep. `-playgroundOldSound` restores every old beep to compare. Credits: [open-play](../../../assets/source/audio/open-play/README.md).
- **Town Drive directions:** `Assets/SpaceDragon/TownDrive/Runtime/Resources/TownDriveGuideVoice.bytes` holds the 13 lines in the narrator voice (Kokoro `bf_emma` and `af_heart`, the voice of The Hum), the same layout as the Windows voice file, which stays as the fallback. `TownDriveAfternoonAudio` loads the narrator file first. `-townDriveWindowsVoice` picks the Windows voice to compare. A recognizer heard 13 of 13 lines as written ([town-guide-heard.md](../../../tools/story/voice-workshop/town-guide-heard.md), "centre" for "center" aside). The arrival line now reads "We made it home. Here we are." in both voice files' scripts.
- **Measured outside Unity:** 501 of 501 Dogfight state tests (10 new, including the laser volley reaching both the live and the film output, the old cue when the set is missing, and silence on pause), the Dogfight compile check, `tests/test_open_combat_audio.py` (files, headers, peaks under 0.5, loops with no level jump at the wrap, every original CC0 with its saved page), the Playground and Town Drive compile checks, and `tests/test_open_play_audio.py` (every Playground and Arena sound present, readable, quiet enough, starting within 60 ms, CC0 and credited; the guide file holding all 13 lines). NOT TESTED in Unity, NOT HEARD.

## Do

1. Pull `build/together`. Run the Dogfight EditMode tests; `CombatSoundRulesTests` is new. All must pass.
2. Rebuild the Dogfight for Windows (with prompt 26's build if that hasn't run). In `player.log`, look for any `Dogfight combat sound` warning: there should be none, which means all 22 loaded.
3. Fly two minutes by hand, headphones and then speakers, firing the laser in taps and at the fastest rate (about seven a second), taking hits and running one repair. Listen for:
   - each twin shot heard as two cannons, left and right, with no click at the start or end;
   - rapid fire that doesn't sound like one sample machine-gunned;
   - the laser sitting under the cockpit warnings (warnings must stay clear) and over the engine and air;
   - `repair-done` sounding like a latch and a rising confirmation, not a beep.
4. Do the same once with `-dogfightOldCombatSound`, so the receipt can compare.
5. **Hear the hooks without the new fight code:** play the Dogfight in the Editor with sound on, select the object holding `DogfightAudio`, and on its `DogfightCombatSound` component's menu (the three dots) choose **Audition the combat set**. It plays all 22 in turn, about a minute, naming each in the Console; the three loops run for three or four seconds each, and the laser fires eight volleys at seven a second. Write one line per cue: right for its job, wrong, or too quiet or loud.
6. **Luke's Playground and Arena:** play each for two minutes on the same build, once as built and once with `-playgroundOldSound`. In `player.log` there should be no `Playground sound` warning. Listen for: jumps and landings that sound like a body in a suit and don't repeat one sample; the web snap; robot pounce, wind-up and alert reading as machines; bumps and catches staying soft (nothing is lost, so nothing should sound like failing); bells (spark, star, wave, finish, Dad's stun) clear over the music but not piercing. Note any sound that's too loud or too quiet next to the others.
7. **Town Drive directions:** drive from the door to the grocery store and on to the first school pickup, once as built and once with `-townDriveWindowsVoice`. Say which voice suits the drive and whether any line is cut off, too quiet under the engine, or mispronounced.
8. Film one 60 fps take under a minute of step 3 (laser and a repair) and push it to `lenovo/results` under `docs/reports/clips` with SALVO in the name. If the prompt 26 film is made in the same build, one film covers both: say so.
9. If a cue is wrong, change its recipe in `tools/sound-workshop/prepare_combat.py` (Dogfight) or `tools/sound-workshop/prepare_play.py` (Playground and Arena) (cut, pitch, filters, levels), rerun that script, and say what you changed. Don't edit the `.bytes` files by hand. Levels between cues belong in `DogfightCombatSound` (the gains in each hook).

## Report

Receipt under "Lenovo" in [docs/reports/2026-12-29-combat-sound/README.md](../../reports/2026-12-29-combat-sound/README.md): the commit, test counts, the step 3 notes with times, the step 5 table, the step 6 and 7 notes, frame times beside 26's, and the clip link. Update DF-32 in the [master list](../MASTER_LIST.md#g5--dogfight) and the grades in [SOUND_LIST.md](../SOUND_LIST.md) for whatever was heard. Tell Paul in one line whether the laser sounds like a laser now, and which Town Drive voice won.

## Don't

- Don't wire the hooks into the fight yourself; the views, shield and flyer come with their own prompt.
- Don't pick a voice for Maria or replace the narrator here; the voice choice is Paul's (PROPOSED).
- Don't change the five Sonniss cues or the recorded flight sound in this pass.
