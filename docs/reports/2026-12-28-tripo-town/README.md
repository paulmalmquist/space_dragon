# Tripo houses and cars for the town · December 28, 2026

**Tracking:** SD-172 · master list TD-27, TD-28 · [Lenovo prompt 23](../../plans/astra/23-tripo-houses-and-cars.md)

Paul, December 28: "Houses and cars in tripio". He had upgraded his Tripo plan so models could be exported, and said on December 27 that Tripo models are fine in the public repo ("im not selling this so they are ok in the repo"). The family minivan is white.

## What was made

15 models in Paul's Tripo Studio account, through the Tripo MCP: 10 Florida houses and 4 street cars by text to model (HD v3.5, PBR textures at 2K, lighting removed, 12,000 to 18,000 faces asked for), and the white minivan test model from December 27 cut from about a million faces to 12,800 by smart low poly. Prompts and model IDs: [made.json](../../../tools/tripo/made.json). No brand names were asked for, and every car prompt asked for no logos, badges or plate text.

This sandbox can't reach Tripo's download host. Paul chose a GitHub job (December 28, "Use a GitHub job"): [tripo-relay.yml](../../../.github/workflows/tripo-relay.yml) makes a key pair on GitHub's machine, the session sends the signed download links sealed to its public key, and the job downloads the 15 files and pushes them to `claude/tripo-inbox`. No link was ever in the repository in the clear. All 15 arrived.

[process.py](../../../tools/tripo/process.py) (Blender 4.3) then turned each model so a house's street side faces -Z and its garage +X, and a car's nose +Z; cut away concrete slabs Tripo left outside the house's walls; sized each house to the v1 kit's compact (15.65 × 12.25 m) or standard (18.5 × 14 m) lot and a single or two-storey height; sized each car to a real car (4.1 to 5.25 m long); and made a far level of 1,100 to 3,400 triangles for houses and 700 for cars.

![The ten houses, turned and sized](houses-turned-and-sized.jpg)

## How they compared

Each Tripo house was photographed beside the v1 house of the same size, and each car beside today's traffic car of its kind, from the same two cameras under the house preview's own sky ([compare_houses.py](../../../tools/tripo/compare_houses.py), [compare_cars.py](../../../tools/tripo/compare_cars.py)). The [screenshot judge](../../../tools/screenshot_judge/README.md) scored each pair. A model with any LOSES view is off, because the judge can only switch things off. Scores: [judged.json](../../../tools/tripo/judged.json).

| Model | Against | Views | Result |
| --- | --- | --- | --- |
| tripo-h01 | c0 | close LOSES · street TIE | off |
| tripo-h02 | s1 | close WINS · street LOSES | off |
| tripo-h03 | c2 | close WINS · street TIE | passes |
| tripo-h04 | s0 | close WINS · street LOSES | off |
| tripo-h05 | c4 | close WINS · street TIE | passes |
| tripo-h06 | c8 | close TIE · street TIE | passes |
| tripo-h07 | s4 | close WINS · street LOSES | off |
| tripo-h08 | s3 | close TIE · street LOSES | off |
| tripo-h09 | s5 | close TIE · street TIE | passes |
| tripo-h10 | c5 | close WINS · street WINS | passes |
| tripo-c00 | van | behind TIE · street LOSES | off |
| tripo-c01 | sedan | behind TIE · street LOSES | off |
| tripo-c02 | suv | behind LOSES · street LOSES | off |
| tripo-c03 | suv | behind TIE · street TIE | passes |
| tripo-c04 | sedan | behind LOSES · street LOSES | off |

5 of 10 houses pass (h03 sage cottage, h05 grey two-storey, h06 coral two-storey, h09 blue 1960s block house, h10 ivory Spanish revival). Four of the five that lost did so on the street view, where the v1 houses' own palms add texture and shadow the Tripo houses don't have. 1 of 5 cars passes (the white pickup). The others lost mostly on shadow contact: they stand at a real car's ground clearance, higher than today's bodies. The red hatchback and the blue SUV also have dark blotches in their paint. These are pixel scores from Cycles pictures, not a playtest and not the game's renderer. The Lenovo's pictures from the real game can switch a model back on ([prompt 23](../../plans/astra/23-tripo-houses-and-cars.md)).

![Old beside new, houses](houses-old-beside-new.jpg)

![Old beside new, cars](cars-old-beside-new.jpg)

## What's in the game, switched off

- **Houses:** `assets/game/houses/tripo-v1`, with `off` on the five that lost. `TownDriveHouses` now mixes the sources listed in `houses-unity.json` (`["v1"]` today). A Tripo house keeps its own colours. The turn was checked here in pictures, so the importer skips its garage-door test for houses marked `turnChecked`.
- **Cars:** `assets/game/cars/tripo-v1` and `Editor/TownDriveTripoCars.cs`, called right after the houses. Off in `cars-unity.json`. It swaps the body of the three traffic templates and the parked cars, keeps the old body under each car switched off, and `-oldCars` brings the old bodies back. The player's minivan isn't touched.

## Checks

| Check or exact command | Result | Evidence and limitation |
| --- | --- | --- |
| `dotnet build tools/unity/houses/editor-compile` | PASS | The house importer, the car swap and both kits compile against UnityEngine 2021.3 reference modules and stubs. Proves no import or look |
| `dotnet test tools/unity/houses/tests` | PASS, 8 of 8 | Includes the v1 golden picks unchanged, a v1 + Tripo street of 83 lots with no repeated neighbour, a Tripo-only street, and the car switch naming only real cars |
| Screenshot judge on 20 house and 10 car pictures | Run | Table above |
| Unity import, EditMode tests, player build, frame times, blind vote | NOT TESTED | Prompt 23 on the Lenovo |
| Model files on disk | Checked | houses 25 MB, cars 11 MB, glTF with separate binary and JPEG textures, no Draco or meshopt |

Models made: 14 new (10 houses, 4 cars), plus 1 smart low poly of the existing minivan and 15 exports.
