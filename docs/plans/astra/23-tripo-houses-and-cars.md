# Prompt 23: the Tripo houses and cars, on the Lenovo

**Tracking:** SD-172, master list TD-27 and TD-28 · written December 28, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/23-tripo-houses-and-cars.md on build/together and do it.`

Paul, December 28: "Houses and cars in tripio". The cloud made 10 Florida houses and 5 street cars in Paul's Tripo Studio account, turned and sized them to the town's lots and lanes, gave each a far level, and judged them offline against today's houses and cars ([receipt](../../reports/2026-12-28-tripo-town/README.md)). The screenshot judge kept 5 houses and 1 car and switched the rest off. Everything is on `build/together`, switched off. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. **No cloud build.**

The family's minivan, the cockpit, the family's house, the court, the route, obstacles, saves and anything a child reads stay as they are. The Tripo minivan is a street car only: the player's minivan has its cabin, wheels and driver's eye, which a Tripo model doesn't.

## First, check where you are

If this isn't Windows with Unity 6000.6.7f1, say so in one line and stop. If [prompt 19](19-visual-uplift-on-the-lenovo.md) part G hasn't run yet, run it first: the Tripo houses join the Florida house kit it switches on.

Branch: `quality/tripo-town` from `origin/build/together`.

## What's there

- `assets/game/houses/tripo-v1/`: `houses.gltf` (+ `.bin`, `textures/`), `houses.json`. Ten houses, `tripo-h01` to `tripo-h10`, 11,700 to 16,900 triangles near and 1,100 to 3,400 far, garage at +X and street at -Z like the v1 kit. `off: true` marks the five the judge switched off.
- `assets/game/houses/v1/houses-unity.json` now has `sources` (`["v1"]`). `TownDriveHouses` mixes every source listed. `SD_TOWN_HOUSE_SOURCES=v1,tripo-v1` tries a mix for one Editor run; `SD_TOWN_HOUSES_TRY=all` also brings in the houses marked off.
- `assets/game/cars/tripo-v1/`: `cars.gltf` (+ `.bin`, `textures/`), `cars.json`, `cars-unity.json` (the switch, `enabled: false`). `Editor/TownDriveTripoCars.cs` swaps the body of the three traffic templates and the 157 parked cars after they are placed, keeping the old body under each car, switched off. A kind with no car left keeps today's body. `SD_TOWN_CARS=1` tries it for one run, `SD_TOWN_CARS_TRY=all` brings in the cars marked off, and `SpaceDragon.exe -oldCars` shows today's bodies in the same build. Receipt: `Builds/town-drive-cars-receipt.json`.

## Part A · Houses

1. Set `SD_TOWN_HOUSES=1` and `SD_TOWN_HOUSE_SOURCES=v1,tripo-v1` and regenerate the Town Drive scene. `Builds/town-drive-houses-receipt.json` must say `Succeeded`, `sources` both, 83 placed. If it says `Kept today's houses`, fix the import in `TownDriveHouses.cs`, not the model, and say what you changed.
2. Look from the 17 fixed drive views and the house views. For each Tripo house that shows: it faces the street, its garage meets its driveway, it doesn't float or sink, no leftover slab of concrete pokes out in front, no part is pink or black, and leaves cut out cleanly. A Tripo house has its own colours, so the palettes don't change it.
3. Repeat with `SD_TOWN_HOUSES_TRY=all` too, so the real game pictures can settle the five the offline judge switched off.
4. The checks below, with `-oldHouses` as the old side.

## Part B · Cars

1. Set `SD_TOWN_CARS=1` and regenerate. The cars receipt must say `Succeeded`. Drive the route and stop beside parked cars and behind traffic at a light. Check: noses point the way the car drives, wheels on the road, no car sinks or floats, nothing of the old body shows (a brake lamp hanging in the air means the old body wasn't switched off), and the SUV's roof rack or bike rack, where the fleet adds one, sits on the Tripo roof. If a rack floats, say so and leave that kind off.
2. Repeat with `SD_TOWN_CARS_TRY=all`, so the four cars the offline judge switched off get pictures from the real game. The judge marked the sedan, hatchback, SUV and minivan down mostly on shadow contact: they sit at a real car's ground clearance, higher than today's bodies. The red hatchback and the blue SUV also have dark blotches in their paint; say whether they show at driving distance.
3. Don't turn the night shift's traffic slots on in the same build; the two swaps would fight over the same cars.
4. The checks below, with `-oldCars` as the old side.

## The checks that switch things on

The same gate as [prompt 19](19-visual-uplift-on-the-lenovo.md#the-checks-that-switch-things-on): every Unity test passes and the autopilot finishes the route; on the street 95% of frames under 33 ms at 1366 × 768 and no new frame over 33 ms; the night shift's two blind judges, shown the 17 drive views old beside new in both orders, say the new one looks more like a real place; and the [screenshot judge](../../../tools/screenshot_judge/README.md) on the same pairs doesn't say LOSES. Judge each house and each car on its own views. A house or car that wins and was marked off: set its `off` to false in `houses.json`, or take it out of `off` in `cars-unity.json`, and say so. One that loses stays off, or goes off.

If the houses pass, set `"sources": ["v1", "tripo-v1"]` in `houses-unity.json` (and `enabled` if part G left it false and passed). If the cars pass, set `"enabled": true` in `cars-unity.json`. Rebuild, and put code word **PALMETTO** in `SpaceDragonBuildNotes.txt` (move the current word to `earlier`) with whichever lines are true: "Town Drive: Tripo-made Florida houses join the street." and "Town Drive: Tripo-made street cars; -oldCars shows the old ones."

## Save as you go

Push to `lenovo/results` under `docs/reports/2026-12-28-tripo-town/`: the receipts, frame times before and after, the judges' one-line reasons, and one before-and-after of the court and of a parked row. Film the Town Drive once with the winners on, using the [clip tool](../../../tools/clip/README.md) (`town-drive`, `--compare-old street`), and push it under `docs/reports/clips`.

## Then stop

Tell the channel in under 100 words: which houses and cars switched on, which stayed off and why, the frame times, and the view that improved most. Don't ask Paul to approve anything.
