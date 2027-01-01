# Dogfight combat set (SD-187)

Nineteen cues for the new fight: rapid-fire laser bolts, bolt impacts, Maria's shield, countermeasure flares, repair-puzzle clicks, the missile warning, the swarm clock, the flyer's suit jets, the dragon's cabin room tone and hyperspace. The game plays them through [DogfightCombatSound](../../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/DogfightCombatSound.cs); the full list of every game sound is [SOUND_LIST](../../../../docs/plans/SOUND_LIST.md). Ten more cues, the cockpit warnings, lock tones and enemy arrivals, joined the set on December 29; their originals and credits are in [open-cockpit](../open-cockpit/README.md).

| Folder or file | What |
| --- | --- |
| [sources.json](sources.json) | The 59 originals chosen from the [December 29 search](discovered.json) and downloaded by the [sound workshop](../../../../tools/sound-workshop/README.md) |
| [raw/](raw/) | The 45 originals the cues use, untouched, with each page as the site served it on December 29, 2026 (`raw/pages/`). Originals that Git keeps in LFS have a plain Ogg copy in `raw/listen/` so any machine can rebuild the cues. The other downloads were removed; [raw/fetch-receipt.json](raw/fetch-receipt.json) still lists every one with its SHA-256 |
| [cues.json](cues.json) | Every layer of every cue: file, cut, pitch, filter, level, pan, and the measured result |
| `unity/.../Dogfight/Resources/DogfightCombat/*.bytes` | The cues the game loads: 48 kHz 16-bit PCM after a 12-byte header, 4.8 MB in all |

Rebuild with `python3 tools/sound-workshop/prepare_combat.py`; `--check` rebuilds them in memory and compares (within two steps, where FFmpeg's decoders differ). Needs FFmpeg and NumPy.

## Licenses and credits

Every original is CC0, read on its saved page on December 29, 2026. No payment, account or sign-up was needed, and the game needs no credit line for them. The authors are credited here anyway.

| Original | By | License | Files used | In cues |
| --- | --- | --- | ---: | --- |
| [electricity game sound pack](https://opengameart.org/content/electricity-game-sound-pack) | faxcorp | CC0 | 1 | `hyperspace-spool` |
| [electricity game sound pack](https://opengameart.org/content/electricity-game-sound-pack) | faxcorp | CC0 | 1 | `shield-hit` |
| [electricity game sound pack](https://opengameart.org/content/electricity-game-sound-pack) | faxcorp | CC0 | 1 | `laser-impact` |
| [electricity game sound pack](https://opengameart.org/content/electricity-game-sound-pack) | faxcorp | CC0 | 1 | `shield-down`, `laser-overheat` |
| [electricity game sound pack](https://opengameart.org/content/electricity-game-sound-pack) | faxcorp | CC0 | 1 | `shield-up` |
| [electricity game sound pack](https://opengameart.org/content/electricity-game-sound-pack) | faxcorp | CC0 | 1 | `shield-hit` |
| [electricity game sound pack](https://opengameart.org/content/electricity-game-sound-pack) | faxcorp | CC0 | 1 | `shield-hum-loop` |
| [thruster](https://opengameart.org/content/thruster) | EZduzziteh | CC0 | 1 | `flyer-thrust-loop` |
| [boost or launch or thruster sound effect](https://opengameart.org/content/boost-or-launch-or-thruster-sound-effect) | EZduzziteh | CC0 | 1 | `flyer-dash` |
| [underwater or space engine rumble](https://opengameart.org/content/underwater-or-space-engine-rumble) | gmason | CC0 | 1 | `cabin-tone-loop` |
| [sci fi sounds](https://opengameart.org/content/sci-fi-sounds) | Kenney | CC0 | 15 | `countermeasure`, `flyer-dash`, `flyer-thrust-loop`, `hyperspace-jump`, `laser-impact`, `laser-left`, `laser-right`, `shield-down`, `shield-hit`, `shield-hum-loop`, `shield-impact`, `shield-up` |
| [interface sounds](https://opengameart.org/content/interface-sounds) | Kenney | CC0 | 5 | `repair-click`, `repair-done`, `repair-wrong`, `swarm-tick` |
| [50 cc0 sci fi sfx](https://opengameart.org/content/50-cc0-sci-fi-sfx) | rubberduck | CC0 | 3 | `cabin-tone-loop`, `missile-warning` |
| [seamless energy emission loop](https://opengameart.org/content/seamless-energy-emission-loop) | zeroisnotnull | CC0 | 1 | `shield-hum-loop` |
| [space sound effects](https://opengameart.org/content/space-sound-effects) | messersm | CC0 | 1 | `hyperspace-jump` |
| [space ship shield sounds](https://opengameart.org/content/space-ship-shield-sounds) | bart | CC0 | 1 | `shield-up` |
| [10 impactshield blocks](https://opengameart.org/content/10-impactshield-blocks) | StarNinjas | CC0 | 1 | `shield-impact` |
| [machine shutting down](https://opengameart.org/content/machine-shutting-down) | Cough-E | CC0 | 1 | `shield-down` |
| [flare ignition](https://opengameart.org/content/flare-ignition) | qubodup | CC0 | 1 | `countermeasure` |
| [mechanical sounds](https://opengameart.org/content/mechanical-sounds) | BMacZero | CC0 | 1 | `repair-wrong`, `repair-done` |
| [mechanical sounds](https://opengameart.org/content/mechanical-sounds) | BMacZero | CC0 | 1 | `repair-done` |
| [mechanical sounds](https://opengameart.org/content/mechanical-sounds) | BMacZero | CC0 | 1 | `repair-click`, `repair-done` |
| [warp engine engage sound](https://opengameart.org/content/warp-engine-engage-sound) | bart | CC0 | 1 | `hyperspace-jump`, `hyperspace-spool` |
| [steam release sounds](https://opengameart.org/content/steam-release-sounds) | bart | CC0 | 1 | `countermeasure`, `laser-overheat` |
| [sfx plug in plug out](https://opengameart.org/content/sfx-plug-in-plug-out) | CleytonKauffman | CC0 | 1 | `repair-done` |

All were changed for the game: cut, pitched, filtered, layered with each other, shaped, levelled and, for the three loops, crossfaded end into start.

## Windows mix review

The [SALVO receipt](../../../../docs/reports/2026-12-29-combat-sound/README.md#lenovo) covers the 22-cue Play Mode audition, recipe changes to the latch and wing vents, and the FFmpeg rebuild differences. Both changed recipes reproduced exactly on the Lenovo with FFmpeg 9.1 Full and libsoxr. Speaker and headphone checks by a person remain open.
