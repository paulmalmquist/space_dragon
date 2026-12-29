# Dogfight cockpit warnings, lock tones and enemy arrivals (SD-187)

Ten cues added to the [Dogfight combat set](../open-combat/README.md) on December 29, 2026: the four cockpit warnings (caution, system critical, incoming missile, hull emergency), the two lock tones, and one arrival for each enemy role (fighter, racer, grappler, gunship). They replace the code-made chimes and the reused flight recordings that played before. The cues themselves are in the combat set's [cues.json](../open-combat/cues.json) and `unity/.../Dogfight/Resources/DogfightCombat/`, made by [prepare_combat.py](../../../../tools/sound-workshop/prepare_combat.py); this folder only holds their originals.

| Folder or file | What |
| --- | --- |
| [sources.json](sources.json) | The originals the cues use, as the [sound workshop](../../../../tools/sound-workshop/README.md) downloaded them on December 29 |
| [raw/](raw/) | The 19 originals the cues use, untouched, with each page as the site served it (`raw/pages/`) and a plain Ogg copy of every LFS original in `raw/listen/`. The other downloads were removed; [raw/fetch-receipt.json](raw/fetch-receipt.json) still lists every one with its SHA-256 |

The warnings share a small panel-speaker treatment (band-limited, with two close reflections) so they sound like they come from inside the cockpit, not from a menu. Each ends before the game repeats it.

## Licenses and credits

Every original is CC0, read on its saved page on December 29, 2026. No payment, account or sign-up was needed, and the game needs no credit line for them. The authors are credited here anyway. The fighter arrival also uses one swish from [Luke's Playground set](../open-play/README.md).

| Original | By | License | Files used | In cues |
| --- | --- | --- | ---: | --- |
| [50 cc0 sci fi sfx](https://opengameart.org/content/50-cc0-sci-fi-sfx) | rubberduck | CC0 | 1 | `cockpit-incoming` |
| [60 cc0 sci fi sfx](https://opengameart.org/content/60-cc0-sci-fi-sfx) | rubberduck | CC0 | 2 | `arrive-grappler`, `arrive-racer` |
| [alarm 1](https://opengameart.org/content/alarm-1) | EZduzziteh | CC0 | 1 | `cockpit-critical` |
| [alarm 2](https://opengameart.org/content/alarm-2) | Frenchyboy | CC0 | 1 | `cockpit-hull` |
| [interface sounds](https://opengameart.org/content/interface-sounds) | Kenney | CC0 | 7 | `cockpit-caution`, `cockpit-critical`, `cockpit-hull`, `cockpit-incoming`, `lock-confirmed`, `lock-tone` |
| [sci fi sounds](https://opengameart.org/content/sci-fi-sounds) | Kenney | CC0 | 6 | `arrive-fighter`, `arrive-grappler`, `arrive-gunship`, `arrive-racer` |
| [warp engine engage sound](https://opengameart.org/content/warp-engine-engage-sound) | bart | CC0 | 1 | `arrive-gunship` |
