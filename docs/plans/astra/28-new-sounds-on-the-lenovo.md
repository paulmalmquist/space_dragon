# Prompt 28: hear the new sounds (Playground, Arena, Town Drive, cockpit warnings, enemy arrivals), on the Lenovo

**Tracking:** SD-187 · DF-32 · written December 29, 2026 · the Lenovo, **Local** · start from `build/together` · after 27, in the next build the Lenovo makes anyway

**Paste:** `Read docs/plans/astra/28-new-sounds-on-the-lenovo.md on build/together and do it.`

Paul asked on December 28: "make a list of the sound effects and sounds we are using in here and keep working on the sound design upgrading". The list is [SOUND_LIST.md](../SOUND_LIST.md). Prompt 27 (SALVO) heard the Dogfight's combat sounds. This one hears everything made since, which nobody has heard yet. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. **No extra build:** fold this into whatever Windows build comes next; it needs no build of its own.

The code word for this change is **KLAXON**. Check the corner of the screen before you film.

## What changed

Every new sound is a small `.bytes` file (48 kHz 16-bit PCM after a 12-byte header, ordinary Git files) that Unity imports as a text asset. Each set keeps its old sound as a fallback and has a switch to hear the old one.

- **Luke's Playground and Arena** (`Playground/Runtime/Resources/PlaygroundSound/`, 22 files): all 18 code-made beeps replaced by designs from CC0 recordings, with three takes each for jump and land that rotate. Played by `PlaygroundSounds`. Bumps and catches stay soft, because nothing can be lost there. **Switch:** `-playgroundOldSound`. Credits: [open-play](../../../assets/source/audio/open-play/README.md).
- **Town Drive directions** (`TownDrive/Runtime/Resources/TownDriveGuideVoice.bytes`): the 13 lines in the story's narrator voice (Kokoro `bf_emma` and `af_heart`, the voice of The Hum) in place of Windows' built-in voice. A recognizer heard 13 of 13 as written. **Switch:** `-townDriveWindowsVoice`.
- **Town Drive car sounds** (`TownDrive/Runtime/Resources/TownDriveSound/`, 9 files): the hall and path footsteps, the door latch and close, the seat belt, the engine start, and the engine, tyre and passing-car loops. `TownDriveRecordings` loads them; the game still sets every pitch, level, filter and position as before. The breeze and the driving air stay code-made. **Switch:** `-townDriveOldSound`. Credits: [open-drive](../../../assets/source/audio/open-drive/README.md).
- **Dogfight cockpit warnings and lock tones** (6 new files in `Dogfight/Resources/DogfightCombat/`): caution, system critical, incoming missile and hull emergency play on `DogfightAudio`'s one alarm voice in place of its chimes, so the priority and repeat rates are unchanged; the lock tone and lock confirmed replace their chimes too.
- **Dogfight enemy arrivals** (4 new files): a fighter, racer, grappler and gunship each announce themselves with their own sound, in place of the reused flight recordings. **Switch for both Dogfight parts:** `-dogfightOldCombatSound`, as in prompt 27. Credits: [open-cockpit](../../../assets/source/audio/open-cockpit/README.md).
- **Measured outside Unity:** the Dogfight state tests (513, including the four warnings on the alarm voice, each role's arrival and the lock tones, with and without the set), the Dogfight, Playground and Town Drive compile checks, the web player check, `tests/test_open_combat_audio.py` and `tests/test_open_play_audio.py` (files, headers, peaks, loop seams, every original CC0, kept and credited). NOT TESTED in Unity, NOT HEARD.

## Do

1. Pull `build/together`. Run the Dogfight EditMode tests (`CombatSoundRulesTests` has a new case). All must pass. Build as you normally would for the next prompt; don't make a build just for this.
2. In `player.log`, look for any `Dogfight combat sound`, `Playground sound` or `Town Drive sound` warning. There should be none.
3. **Luke's Playground and Arena:** play each for two minutes, once as built and once with `-playgroundOldSound`. Listen for jumps and landings that sound like a body in a suit and don't repeat one sample; the web snap; robot pounce, wind-up and alert reading as machines; bumps and catches staying soft; bells (spark, star, wave, finish, Dad's stun) clear over the music but not piercing. Note any sound too loud or too quiet beside the others.
4. **Town Drive:** walk from the hall to the van, board, and drive to the grocery store and on to the first school pickup. Do it once as built, once with `-townDriveOldSound` and once with `-townDriveWindowsVoice`. Listen for: steps on tile then on the path; a real door latch and a solid door shut; the belt's pull and click; the engine catching; the engine rising with speed without a pulse at the loop; tyres growing with speed; passing cars moving past and muffled with the doors shut. Say which guide voice suits the drive and whether any line is cut off, too quiet under the engine or mispronounced.
5. **Dogfight warnings and arrivals:** fly the Dogfight for two minutes with sound on, taking damage until the hull emergency sounds, and letting a missile lock on. Listen for each warning being clear over the fight and distinct from the others, the incoming warning repeating cleanly every half second, and each enemy role sounding different as it arrives. Do it once with `-dogfightOldCombatSound`. In the Editor, **Audition the combat set** (the `DogfightCombatSound` component's menu) now plays all 32; write one line for each of the 10 new ones.
6. Film one 60 fps take under a minute: the Town Drive boarding and pulling away, then about 20 seconds of the Dogfight with a warning and an arrival. Push it to `lenovo/results` under `docs/reports/clips` with KLAXON in the name.
7. If a sound is wrong, change its recipe (`tools/sound-workshop/prepare_play.py`, `prepare_drive.py` or `prepare_combat.py`), rerun that script, and say what you changed. Don't edit the `.bytes` files by hand. Levels between sounds belong in the game code (the gain in each call).

## Report

Receipt under "Lenovo, prompt 28" in [docs/reports/2026-12-29-combat-sound/README.md](../../reports/2026-12-29-combat-sound/README.md): the commit, test counts, the notes from steps 3 to 5 with times, frame times beside 27's, and the clip link. Update the grades in [SOUND_LIST.md](../SOUND_LIST.md) for whatever was heard. Tell Paul in one line which Town Drive voice won and whether the drive sounds like a real car now.

## Don't

- Don't pick a voice for Maria or replace the narrator here; the voice choice is Paul's (PROPOSED).
- Don't wire the Dogfight hooks for the new fight views (shield, flyer, repairs) here; they come with their own prompt.
- Don't change the five Sonniss cues, the recorded flight sound or the garden center stop's sounds in this pass.
