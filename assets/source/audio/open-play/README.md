# Luke's Playground and Arena sounds (SD-187)

Eighteen sounds, with three takes each for jumping and landing, replace the code-made beeps in [Luke's Playground](../../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundGame.cs) and [Luke's Arena](../../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/ArenaGame.cs). [PlaygroundSounds](../../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundSounds.cs) loads them and falls back to the old tone for any that is missing, or for all of them when the player starts with `-playgroundOldSound`. The full list of every game sound is [SOUND_LIST](../../../../docs/plans/SOUND_LIST.md).

| Folder or file | What |
| --- | --- |
| [sources.json](sources.json) | The originals the cues use, as the [sound workshop](../../../../tools/sound-workshop/README.md) downloaded them on December 29, 2026; picked from the [search](discovered.json) |
| [raw/](raw/) | The 32 originals the cues use, untouched, with each page as the site served it (`raw/pages/`) and a plain Ogg copy of every LFS original in `raw/listen/`. The other downloads were removed; [raw/fetch-receipt.json](raw/fetch-receipt.json) still lists every one with its SHA-256 |
| [cues.json](cues.json) | Every layer of every cue: file, cut, pitch, filter, level, and the measured result |
| `unity/.../Playground/Runtime/Resources/PlaygroundSound/*.bytes` | The cues the game loads: 48 kHz 16-bit mono PCM after a 12-byte header |

Rebuild with `python3 tools/sound-workshop/prepare_play.py`; `--check` rebuilds them in memory and compares. Needs FFmpeg and NumPy. Two cues borrow from the Dogfight set's originals.

Nothing here is a fail sound: getting bumped or caught is a soft thump or a falling bell, never a buzzer, because nothing can be lost in either place.

## Licenses and credits

Every original is CC0, read on its saved page on December 29, 2026. No payment, account or sign-up was needed, and the game needs no credit line for them. The authors are credited here anyway.

| Original | By | License | Files used | In cues |
| --- | --- | --- | ---: | --- |
| [air whoosh](https://opengameart.org/content/air-whoosh) | pyranostudios | CC0 | 1 | `dive`, `toss` |
| [angry robot bird](https://opengameart.org/content/angry-robot-bird) | NenadSimic | CC0 | 1 | `alert` |
| [bell dingschimes](https://opengameart.org/content/bell-dingschimes) | PWL | CC0 | 4 | `boop`, `caught`, `finish`, `spark`, `star`, `stun`, `wave` |
| [footsteps 0](https://opengameart.org/content/footsteps-0) | GboxMikeFozzy | CC0 | 3 | `land` |
| [jump landing](https://opengameart.org/content/jump-landing) | Macro | CC0 | 3 | `hit`, `impact`, `land`, `pounce` |
| [mechanical sounds](https://opengameart.org/content/mechanical-sounds) | BMacZero | CC0 | 3 | `impact`, `pounce`, `windup` |
| [quick drill fix](https://opengameart.org/content/quick-drill-fix) | qubodup | CC0 | 1 | `windup` |
| [rpg sound pack](https://opengameart.org/content/rpg-sound-pack) | artisticdude | CC0 | 10 | `alert`, `boop`, `caught`, `hang`, `hit`, `jump`, `spark`, `star`, `stun`, `tether` |
| [sci fi sounds](https://opengameart.org/content/sci-fi-sounds) (kept with the [Dogfight set](../open-combat/README.md)) | Kenney | CC0 | 2 | `boop`, `toss` |
| [swishes sound pack](https://opengameart.org/content/swishes-sound-pack) | artisticdude | CC0 | 6 | `dive`, `jump`, `pounce`, `tether`, `toss` |
