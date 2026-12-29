# Town Drive car, door, belt, engine, road and footstep sounds (SD-187)

Eleven recorded sounds replace code-made layers in the [Town Drive](../../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveDepartureSound.cs): the two footsteps (hall tile and front path), the door latch and door close, the seat belt, the engine start, the palm breeze outside the van, and four road loops (the engine, the tyres, the air past the van and each passing car). [TownDriveRecordings](../../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveRecordings.cs) loads them; the game still sets every pitch, level, filter and position as before. Any missing file keeps its code-made sound, and `-townDriveOldSound` keeps them all, to compare. The full list of every game sound is [SOUND_LIST](../../../../docs/plans/SOUND_LIST.md).

| Folder or file | What |
| --- | --- |
| [sources.json](sources.json) | The originals the sounds use, as the [sound workshop](../../../../tools/sound-workshop/README.md) downloaded them on December 29, 2026; picked from the [search](discovered.json) |
| [raw/](raw/) | The 9 originals used, untouched, with each page as the site served it (`raw/pages/`) and a plain Ogg copy of every LFS original in `raw/listen/`. The other downloads were removed; [raw/fetch-receipt.json](raw/fetch-receipt.json) still lists every one with its SHA-256 |
| [cues.json](cues.json) | Every layer of every sound: file, cut, pitch, filter, level, and the measured result |
| `unity/.../TownDrive/Runtime/Resources/TownDriveSound/*.bytes` | The sounds the game loads: 48 kHz 16-bit mono PCM after a 12-byte header |

Rebuild with `python3 tools/sound-workshop/prepare_drive.py`; `--check` rebuilds them in memory and compares. The road loops keep the loudness the game's mix was tuned for. The front-path step and the seat belt also use four originals from [Luke's Playground set](../open-play/README.md) (oga-footsteps-0-3.ogg, oga-mechanical-sounds-1.wav, oga-rpg-sound-pack--cloth.wav, oga-rpg-sound-pack--metal-small2.wav).

## Licenses and credits

Every original but one is CC0, read on its saved page on December 29, 2026 (jwiese offers the engine loop as CC0 or CC-BY 3.0; CC0 is used). The breeze and the air past the van use "Strong Wind Blowing" by Flixberry Entertainment, licensed CC BY 4.0, the same recording the Dogfight's fast air loop uses ([flight set](../open-flight/README.md)); it is credited here and there. Paul allowed credited licenses for this game on December 27 ("im not selling this so they are ok in the repo"). No payment, account or sign-up was needed.

| Original | By | License | Files used | In sounds |
| --- | --- | --- | ---: | --- |
| [car engine start 01](https://opengameart.org/content/car-engine-start-01) | looneybits | CC0 | 1 | `engine-start` |
| [cardoorsfx](https://opengameart.org/content/cardoorsfx) | looneybits | CC0 | 2 | `door-close`, `door-latch` |
| [different steps on wood stone leaves gravel and mud](https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud) | TinyWorlds | CC0 | 3 | `step-path`, `step-tile` |
| [enginemechanic working sound](https://opengameart.org/content/enginemechanic-working-sound) | jwiese | CC0 | 1 | `motor-loop` |
| [high traffic road sounds](https://opengameart.org/content/high-traffic-road-sounds) | IgnasD | CC0 | 1 | `passing-loop`, `tires-loop` |
| [racing car engine sound loops](https://opengameart.org/content/racing-car-engine-sound-loops) | domasx2 | CC0 | 1 | `passing-loop` |
| [Strong Wind Blowing](https://opengameart.org/content/strong-wind-blowing) | Flixberry Entertainment | CC BY 4.0 | 1 | `air-loop`, `breeze-loop` |
