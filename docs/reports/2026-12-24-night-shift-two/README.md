# A gold fighter and two cars, still switched off

**SD-151 · December 24, 2026 · second batch · [the first](../2026-12-24-night-shift/README.md) · [the workflow](../../plans/ASSET_NIGHT_SHIFT.md)**

Two fresh judges passed the exam 10 out of 10 and chose all three new models, whichever side they were shown on. They also turned down a trap: a better-looking car that was the wrong car. Everything stays at version 0 in the [slot list](../../../assets/game/night-shift/slots.json). Nothing was bought.

## Pictures

Blender renders, with the same camera and light in each pair. They aren't pictures of the game.

| Today | New |
| --- | --- |
| ![Today's enemy drone](views/fighter/before.jpg) | ![The gold fighter](views/fighter/after.jpg) |
| **Enemy drone** | **Morrow's little gold fighter:** a clockwork swift, with a ruff of real silver feathers |
| ![Today's sedan](views/sedan/before.jpg) | ![The new sedan](views/sedan/after.jpg) |
| **Sedan** | One closed body, wheels inside their arches, bonded glass, working-looking lamps |
| ![Today's van](views/van/before.jpg) | ![The new van](views/van/after.jpg) |
| **Van** | The same method, with a people carrier's proportions |

## Why these three

- **The drone.** Paul asked for more photorealistic drones ([SD-042](../../../ideas/INBOX.md)). He also decided that the bad guys are "mechanical versions of people / animals etc" ([SD-147](../../decisions/2026-12-20-morrow-binds-the-living.md)). Today's drone is a plain little spaceship. The story already has small gold fighters with a silver star-swift inside, so that's the brief. **This exact design is PROPOSED.**
- **The sedan and van.** The [asset workshop](https://github.com/paulmalmquist/space_dragon/tree/asset-workshop) flagged them for flat colors. Up close, their noses don't join up.
- **Left alone:** the white minivan. Paul picked it himself, so it's protected.

## Measured

| | Up close | Middle | Far | Today, up close / far |
| --- | ---: | ---: | ---: | ---: |
| [dogfight.fighter](../../../assets/game/night-shift/v1/fighter/license.json) | 23,092 | 11,002 | 5,372 | 23,744 / same |
| [traffic.sedan](../../../assets/game/night-shift/v1/sedan/license.json) | 22,906 | 12,088 | 6,450 | 18,060 / 2,416 |
| [traffic.van](../../../assets/game/night-shift/v1/van/license.json) | 22,782 | 12,062 | 6,452 | 18,180 / 2,496 |

Each has three 2048-pixel sheets: color, surface and normal. The shapes and surfaces are original, made by script, with no scans. **The two cars are heavier than today's, most of all far away.** Unity draws every moving car within 350 meters, so measure that on the Lenovo before switching them on.

## Evidence

| Check | Result |
| --- | --- |
| Sizes, holes, loose parts, textures, licenses | PASS for all eight models, first batch included. |
| The judges' exam | 10 out of 10, twice. |
| The vote | Both judges chose each new model for realism and for fit, in both orders. [Ballots](votes.json). |
| The trap | The sedan's brief beside a picture of the van. Both judges said the van looked more real, and both turned it down. |
| The "before" pictures are honest | The old models were rebuilt from their own numbers, then measured against the game's files. The typical difference is 0.0 mm. For 99% of points it's under 1 mm on the drone and under 21 mm on the cars. The rest is at lamp corners and mirrors. |
| Repeatable | The finished fighter was built twice from nothing, and all nine files matched. |
| `python tools/night_shift/test_shift.py` | 23 tests pass. |

## What went wrong on the way

The judges had already passed the first tries. These turned up anyway, and all three models were fixed and voted on again.

| Problem | Fix |
| --- | --- |
| **Racks would float.** Unity clamps ladders and boxes onto the van's rails. The first try's rails were in the wrong place, and the racks would have hung 17 cm above the metal. The sedan's little spoiler would have sunk into the trunk. | New roof and trunk lines. The briefs now list these spots, and a check refuses a model that misses them. |
| **Brake lights couldn't switch.** Unity hides the part that wears only the brake material, and the cars came out as one part. | One part for each material, and a check. |
| **The backs were messy.** A pillar poked through a lamp, and seams broke off. The judges only see the front. | Lamps, seams and bumpers now follow the curve. The guide says to look from behind too. |
| **Far-away windows reflected like crumpled foil.** Simplifying had blurred their hard edges. | They're marked again afterward, and there's a test. |
| **"A ragged white strip at the neck,"** one judge said of the fighter. | New feathers. The second try beat the first in both orders. |
| **White specks along the van's window tops,** said the same judge. | The glass had a rounded edge thinner than a pixel. It's flat now. |

## What it doesn't prove

- **NOT TESTED in Unity or on the Lenovo:** how the materials look there, speed, memory, the brake lights and racks in motion, and how the fighter reads in a chase.
- The Unity loader has three new names in its size table. GitHub compiles that file against Unity's reference files on every push, but it hasn't been opened in Unity.
- No person has reviewed the models. The judges were two AI sessions.

**Status:** IMPLEMENTED on `art/night-shift`, and VERIFIED in Blender. Not REVIEWED.

## Undo

`python tools/night_shift/shift.py undo dogfight.fighter` puts back today's drone, and `off` turns everything off.

## Tracking updates

SD-151 stays in progress: eight candidates, none in the game. Connect the fighter at the anchor in its [brief](../../../tools/night_shift/briefs.json), before `SpawnWave` makes the enemy three times bigger. The slot loader refuses any other scale. The enemy roles' extra fins, hooks and shield are sized from the model's outline, which hasn't changed.
