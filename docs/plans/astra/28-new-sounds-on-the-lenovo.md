# Prompt 28: hear the new recorded sounds in the Town Drive, the Dogfight, First Contact and The Hum, on the Lenovo

**Tracking:** SD-187 · DF-32 · written December 29, 2026 · the Lenovo, **Local** · start from `build/together` · after 27, in the next build the Lenovo makes anyway

**Paste:** `Read docs/plans/astra/28-new-sounds-on-the-lenovo.md on build/together and do it.`

Paul asked on December 28: "make a list of the sound effects and sounds we are using in here and keep working on the sound design upgrading". The list is [SOUND_LIST.md](../SOUND_LIST.md). Prompt 27 (SALVO) heard the Dogfight's combat sounds, Luke's Playground and Arena and the Town Drive's narrator voice. This one hears what was made after it, which nobody has heard yet. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. **No extra build:** fold this into whatever Windows build comes next; it needs no build of its own.

The code word for this change is **KLAXON**. Check the corner of the screen before you film.

## What changed

Every new sound is a small `.bytes` file (48 kHz 16-bit PCM after a 12-byte header, ordinary Git files) that Unity imports as a text asset. Each set keeps its old sound as a fallback and has a switch to hear the old one.

- **Town Drive car sounds** (`TownDrive/Runtime/Resources/TownDriveSound/`, 11 files): the hall and path footsteps, the door latch and close, the seat belt, the engine start, the palm breeze, and the engine, tyre, air and passing-car loops. `TownDriveRecordings` loads them; the game still sets every pitch, level, filter and position as before. **Switch:** `-townDriveOldSound`. Credits: [open-drive](../../../assets/source/audio/open-drive/README.md).
- **Dogfight cockpit warnings and lock tones** (6 new files in `Dogfight/Resources/DogfightCombat/`): caution, system critical, incoming missile and hull emergency play on `DogfightAudio`'s one alarm voice in place of its chimes, so the priority and repeat rates are unchanged; the lock tone and lock confirmed replace their chimes too.
- **Dogfight enemy arrivals** (4 new files): a fighter, racer, grappler and gunship each announce themselves with their own sound, in place of the reused flight recordings. **Switch for both Dogfight parts:** `-dogfightOldCombatSound`, as in prompt 27. Credits: [open-cockpit](../../../assets/source/audio/open-cockpit/README.md).
- **First Contact** (`Runtime/Resources/ContactSound/`, 7 files): the room and yard loops, the pod's landing and approach, the tile and grass steps and the toy block. `ContactSound` loads them; the signal, pod opening, scan and first note stay the score. **Switch:** `-contactOldSound`. Credits: [open-contact](../../../assets/source/audio/open-contact/README.md).
- **The Hum** (`StoryData/sounds.snd`): 22 effects swapped in place in the chapter's pack, each at its old length, channels and loudness: room tone, night yard, wind, the pod's streak, landing and vent, the fence and its creak, the boot flames and their loop, and four takes each of tile and grass steps and blocks. Music, voices and every other sound are byte for byte the same. There's no switch: to compare, play the previous build, or check out `StoryData/sounds.snd` from `45a02a60`.
- **Measured outside Unity:** the Dogfight state tests (513, including the four warnings on the alarm voice, each role's arrival and the lock tones, with and without the set), the Dogfight and Town Drive compile checks, the web player check, `tests/test_open_combat_audio.py` and `tests/test_open_play_audio.py` (files, headers, peaks, loop seams, every original CC0, kept and credited). NOT TESTED in Unity, NOT HEARD.

## Do

1. Pull `build/together`. Run the Dogfight EditMode tests (`CombatSoundRulesTests` has a new case). All must pass. Build as you normally would for the next prompt; don't make a build just for this.
2. In `player.log`, look for any `Dogfight combat sound` or `Town Drive sound` warning. There should be none.
3. **Town Drive:** walk from the hall to the van, board, and drive to the grocery store and on to the first school pickup. Do it once as built and once with `-townDriveOldSound`. Listen for: steps on tile then on the path; a real door latch and a solid door shut; the belt's pull and click; the engine catching; the engine rising with speed without a pulse at the loop; tyres and air growing with speed; the breeze outside fading as the doors close; passing cars moving past and muffled with the doors shut.
4. **Dogfight warnings and arrivals:** fly the Dogfight for two minutes with sound on, taking damage until the hull emergency sounds, and letting a missile lock on. Listen for each warning being clear over the fight and distinct from the others, the incoming warning repeating cleanly every half second, and each enemy role sounding different as it arrives. Do it once with `-dogfightOldCombatSound`. In the Editor, **Audition the combat set** (the `DogfightCombatSound` component's menu) now plays all 32; write one line for each of the 10 new ones.
5. **First Contact and The Hum:** play the opening once as built and once with `-contactOldSound`, from the living room out to the pod. Then play The Hum's living room, the yard at night, the fence panel, the pod's arrival and the boot flames, beside the previous build if it's at hand. Listen for: a quiet room that isn't silent; birds in the day yard and crickets at night; the pod's streak passing overhead and landing with weight; footsteps that change from tile to grass; blocks that sound like wood. Note anything too loud, too quiet or looping audibly.
6. Film one 60 fps take under a minute: the Town Drive boarding and pulling away, about 20 seconds of the Dogfight with a warning and an arrival, and the pod landing in The Hum. Push it to `lenovo/results` under `docs/reports/clips` with KLAXON in the name.
7. If a sound is wrong, change its recipe (`tools/sound-workshop/prepare_drive.py`, `prepare_combat.py`, `prepare_contact.py` or `prepare_story.py`), rerun that script, and say what you changed. Don't edit the `.bytes` files by hand. Levels between sounds belong in the game code (the gain in each call).

## Report

Receipt under "Lenovo, prompt 28" in [docs/reports/2026-12-29-combat-sound/README.md](../../reports/2026-12-29-combat-sound/README.md): the commit, test counts, the notes from steps 3 to 5 with times, frame times beside 27's, and the clip link. Update the grades in [SOUND_LIST.md](../SOUND_LIST.md) for whatever was heard. Tell Paul in one line whether the drive sounds like a real car now.

## Don't

- Don't wire the Dogfight hooks for the new fight views (shield, flyer, repairs) here; they come with their own prompt.
- Don't change the five Sonniss cues, the recorded flight sound, The Hum's music or voices, or the garden center stop's sounds in this pass.
