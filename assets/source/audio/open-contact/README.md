# First Contact and The Hum: room, yard, night, footsteps, blocks and the pod (SD-187)

Recorded designs in place of the weakest code-made effects in the two openings.

- **First Contact** ([ContactSound](../../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactSound.cs)): the room and yard loops, the pod's landing and approach, the tile and grass footsteps and the toy block, seven files in `unity/.../Runtime/Resources/ContactSound/` (48 kHz 16-bit mono after a 12-byte header), made by [prepare_contact.py](../../../../tools/sound-workshop/prepare_contact.py) ([cues.json](cues.json)). Any missing file keeps the opening's score, and `-contactOldSound` keeps it all, to compare. The signal, the pod opening, the scan and the first note stay the score's own music.
- **The Hum** (chapter one): 22 effects swapped in place inside its sound pack `unity/SpaceDragon/StoryData/sounds.snd` by [prepare_story.py](../../../../tools/sound-workshop/prepare_story.py) ([story-cues.json](story-cues.json)): the room tone, the night yard, the wind, the pod's streak across the sky, its landing and its vent, the fence panel and its creak, the boot flames and their loop, and four takes each of tile and grass steps and blocks. Each keeps its original length, channels and loudness; every other sound in the pack, the music and the voices included, is byte for byte the same. The receipt keeps each original's SHA-256, and git has the earlier pack.

The full list of every game sound is [SOUND_LIST](../../../../docs/plans/SOUND_LIST.md).

| Folder or file | What |
| --- | --- |
| [sources.json](sources.json) | The originals used, as the [sound workshop](../../../../tools/sound-workshop/README.md) downloaded them on December 29, 2026; picked from the [search](discovered.json) |
| [raw/](raw/) | The originals used, untouched, with each page as the site served it (`raw/pages/`) and a plain Ogg copy of every LFS original in `raw/listen/`. Thimras's park wind is kept only as its Ogg copy, because the WAV is over 70 MB. The other downloads were removed; [raw/fetch-receipt.json](raw/fetch-receipt.json) still lists every one with its SHA-256 |

Both scripts also borrow originals from the [Dogfight](../open-combat/README.md), [cockpit](../open-cockpit/README.md), [Playground](../open-play/README.md) and [Town Drive](../open-drive/README.md) sets, credited there.

## Licenses and credits

Every original here is CC0 but Blender Foundation's grass steps from Yo Frankie!, which are CC BY 3.0 and credited here; Paul allowed credited licenses for this game on December 27 ("im not selling this so they are ok in the repo"). Each license was read on the saved page on December 29, 2026. No payment, account or sign-up was needed.

| Original | By | License | Files used | In |
| --- | --- | --- | ---: | --- |
| [7 space sounds](https://opengameart.org/content/7-space-sounds) | Joth | CC0 | 1 | First Contact `near` |
| [amb morning sounds perfect loop](https://opengameart.org/content/amb-morning-sounds-perfect-loop) | Kresiek The Furry | CC0 | 1 | First Contact `room-loop`, First Contact `yard-loop`, The Hum `amb_room` |
| [amb outside 1](https://opengameart.org/content/amb-outside-1) | Kresiek The Furry | CC0 | 1 | First Contact `yard-loop` |
| [boardgame piece wobbles](https://opengameart.org/content/boardgame-piece-wobbles) | Aidan_Walker | CC0 | 1 | The Hum `creak` |
| [cannon hit](https://opengameart.org/content/cannon-hit) | Thimras | CC0 | 1 | The Hum `whump` |
| [crash collision](https://opengameart.org/content/crash-collision) | qubodup | CC0 | 1 | First Contact `impact`, The Hum `whump` |
| [crickets ambient noise loopable](https://opengameart.org/content/crickets-ambient-noise-loopable) | Wolfgang_ | CC0 | 1 | The Hum `amb_night` |
| [electronic device loop](https://opengameart.org/content/electronic-device-loop) | qubodup | CC0 | 1 | First Contact `near`, First Contact `room-loop`, The Hum `amb_room` |
| [grass foot step sounds yo frankie](https://opengameart.org/content/grass-foot-step-sounds-yo-frankie) | Blender Foundation | CC BY 3.0 | 2 | First Contact `grass`, The Hum `grass0`, The Hum `grass1`, The Hum `grass2`, The Hum `grass3` |
| [muffled distant explosion](https://opengameart.org/content/muffled-distant-explosion) | NenadSimic | CC0 | 1 | First Contact `impact`, The Hum `whump` |
| [park ambiences](https://opengameart.org/content/park-ambiences) | Thimras | CC0 | 1 | The Hum `amb_night`, The Hum `wind` |
| [wooden dice on wodden table roll](https://opengameart.org/content/wooden-dice-on-wodden-table-roll) | Wuzzy | CC0 | 4 | First Contact `block`, The Hum `block0`, The Hum `block1`, The Hum `block2`, The Hum `block3`, The Hum `fence` |
