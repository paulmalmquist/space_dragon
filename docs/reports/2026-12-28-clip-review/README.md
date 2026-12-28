# Clip review: every scene's newest film

December 28, 2026 · SD-170 · code word ECLIPSE

Paul asked for every new clip on `lenovo/results` to be judged on signs, lighting, materials and motion against real references. The worst five faults for each scene go in the [quality loop](../../plans/quality-loop.md#scene-reviews), and the ones that need no Unity get fixed. This is the first round, brought up to date with the films that arrived while it was being written.

One agent read the frames and measured the motion. **Nothing here has run in Unity, and nobody has played it.**

## What changed

| Scene | Change | State |
| --- | --- | --- |
| The Hum | The camera keeps the eyes of everyone a shot shows in the picture | **On** |
| The Hum | Lyla's blocks stay in her hand, and held hands stay together | **On** |
| Boarding | The suit slows down in time, stops at the hatch, and the view follows calmly | **On** |
| The Hum | Soft palm shade, a rounded puddle and tapering boot flames | Off |
| Dogfight | The Earth lights the dragon and has bright air and a blue horizon | Off |
| Dogfight | The ground passes below at the dragon's own speed | Off |
| Dogfight | A break-up beside the camera keeps thin sparks, and the salvage cube waits until the hull is gone | Off |
| Town Drive, garden center | Whole traffic light lenses, bent sign letters, and a painted back on the tall sign | Off |

| To see | Start the Windows player with |
| --- | --- |
| The Hum's looks that are off | `-storyNewLooks all`, or any of `moon,puddle,flames` |
| The Dogfight's looks that are off | `-dogfightNewLooks all`, or any of `earth,travel,breakup` |
| The garden center trip's fixes that are off | `SD_TOWN_FIXES` set to any of `lenses,signs,wires` |
| The old camera, hands and boarding | `-storyOldShots heads`, `-storyOldMotion touch` and `-boardingOldMotion` |

![Six sketches of the dragon from behind. With the Earth light, the ground is a hazy blue with a bright horizon, and the shaded wings can be seen.](dogfight-earth.jpg)

*Left: today. Right: with the Earth light. These are sketches drawn outside Unity with the game's own dragon, planet pictures and light code, without the HUD or glow.*

![Four sketches. The puddle's zigzag trail becomes a rounded one, and the flames' square ends taper away.](hum-looks.jpg)

*Left: before. Right: after. Also sketches, brighter than the real night.*

The dragon is [Oscar Creativo's model](../../../assets/source/dragons/oscar-creativo/README.md), under CC Attribution.

## Which clips

| Scene | Clip | Build |
| --- | --- | --- |
| The Hum | [2:59 at 60 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28T04-21-57-220Z-SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps) | SKYLIGHT `92ee223` |
| Dogfight | [Side by side](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-stardust-to-sunbeam), 30 s, and the ones before it | SUNBEAM `ea3c2e5` |
| Boarding | [36 s at 60 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-tether-boarding-ad37523) | TETHER `ad37523` |
| Town Drive, garden center | [2:57 at 60 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps), with a street comparison | STARDUST `2942936` |
| Town Drive, afternoon | [2:45 at 60 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28T03-56-31-060Z-SKYLIGHT-Unity-Windows-39d530063f35-town-afternoon-60fps) | SKYLIGHT `39d5300` |
| Luke's Playground | [60 s at 30 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523) | TETHER `ad37523` |

The older First Contact stills have no list, because The Hum replaced that scene as chapter one.

## Measured: The Hum

**The camera,** 60 frames a second, all of chapter one:

| Camera | Shots | Eyes cut off for half a second or more | Longest | Fastest turn |
| --- | ---: | ---: | ---: | ---: |
| Old, recorded take | 56 | 8 | 6.45 s | 166° a second |
| **New, recorded take** | 56 | **0** | 0.32 s | 92° |
| **New, playing itself** | 84 | **0** | 0.42 s | 96° |

**Lyla's blocks.** [NOVA](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-nova/README.md) slowed her hand to a child's speed, but each block still moved along its own path, so it ran ahead of her. The Lenovo measured gaps of 15 to 33 cm in the film.

| | Old | New |
| --- | ---: | ---: |
| Widest gap from block to skin | 15 to 33 cm | 0.3 mm |
| Hand inside the block | up to 33 mm | 3 mm |
| Parts of the hand on the block | 0 of 6 | 6 of 6 |
| Other parts of her in a block | about 30 mm | up to 10 mm, for a moment |
| Her hand's top speed | 0.7 m/s | 1.0 to 1.3 m/s |
| Tower finished, recorded take | 15.7 s | 17.1 s |

**Held hands on the walk out,** first 14 seconds:

| | Old | New |
| --- | ---: | ---: |
| Widest gap | 18 cm | none |
| Sunk into each other, typically | 17 mm | 5 mm |
| Sunk into each other, at most | 29 mm | 12 mm |

Over the whole walk the most is 16 mm, for a moment. In flight it's 5 mm. Some fingers don't touch: Dad's thumb is about 7 mm from Lyla's hand and his little finger about 13 mm. No guided hand passes 2.37 m/s, and the limit is 2.4.

**The looks**

- **Palm shade.** At 325 places on the patio, lawn and wall, the new shade is 0.043 off the real moon's on average, against 0.143 for today's live shadows. The real moon is worked out leaf by leaf, as a disc half a degree wide.
- **Puddle.** The sharpest corner of the pool falls from 24° to 12°, and of the trail from 95° to 15°, measured in 2 cm steps.

## Measured: boarding

648 trips at 60 frames a second, from 40, 90 and 140 m, from every side. Each cell is the middle trip, then the worst.

| | After the work | Recalled halfway | Enemy weaving |
| --- | --- | --- | --- |
| Trips that dock, of 216 | 216 → 216 | | 53 → **216** |
| Speed at the enemy, m/s | 43, 44 → **1.7, 2.6** | | 18, 47 → **2.1, 5.2** |
| Flown past the hatch, m | 8.9, 9.0 → **0** | 8.8, 9.0 → **0** | 8.5, 9.0 → **0** |
| View's turn leaving the enemy, ° a second | 358, 393 → **98, 98** | 348, 6,875 → **98, 119** | 290, 848 → **98, 98** |
| Dragon crossing the view, ° a second | 199, 477 → **95, 292** | 229, 4,013 → **98, 312** | 170, 312 → **94, 96** |
| View's turn at the hatch, ° a second | 25, 187 → 27, 175 | 28, 112 → 31, 151 | 25, 45 → 29, 68 |
| Suit hidden behind the dragon, s | 0.6, 1.3 → 0.7, 0.8 | 0.5, 1.3 → 0.7, 0.8 | 0.3, 1.3 → 0.7, 0.8 |

- **Why it overshot:** it slowed down only as it arrived, and its thrusters take a moment to answer. It now looks 0.28 s ahead. It also aimed one frame's flight too far ahead, which was 1 m at 60 frames a second and 2 m at 30.
- **The drawn suit** eases onto the hull at 3 m/s. It used to hop there in one frame and could spin on the spot.
- **What's left:** at the hatch itself the view turns about as fast as before. The suit is out of sight for 0.7 to 0.8 s as it climbs in, also no better than before. In 6 trips the enemy flies the dragon's own way, straight ahead, and the dragon passes about 8 m from the camera.

## Measured: the Dogfight's dragon

Drawn at 96 headings, climbs, dives and banks. "Too dark" is a lightness under 4 of 100:

| Light | Too dark, all | Too dark, climbing | Middle lightness, all and climbing |
| --- | ---: | ---: | ---: |
| Today | 37% | 54% | 8.8 and 4.5 |
| With the Earth light | 23% | 35% | 11.2 and 7.1 |

A surface facing the Earth gets about a fifth of the sun's light. The haze is 11 to 33 times brighter than today, more for red than for blue, because today's is far too dark.

## Measured: the films

The camera's pan, in picture widths:

| Build | Fastest pan, a second | Largest change in speed, a second each second |
| --- | ---: | ---: |
| HALO | 1.28 | 38 at 7.4 s |
| METEOR, five clips | 0.64 to 0.83 | 18 to 25 |
| SUNBEAM `ea3c2e5` | 1.33 | 48 at 20.1 s |
| **Boarding, METEOR `90d79ef`** | **3.39** | **203 at 21.4 s** |
| **Boarding, TETHER `ad37523`** | **3.18** | **258 at 32.9 s** |

No flight clip repeats a frame. TETHER's boarding film shows the same picture for 177 frames, 72 of them in a row from 18.9 s, because the Earth follows the camera and nothing else is in view.

**The Playground's dark.** Share of the picture under a lightness of 5 of 100, in TETHER's film: 29% at 0:05, 36% at 0:10, 50% at 0:24 and 55% at 0:30.

**The garden center's red lights.** The model has a 29 cm lens inside a housing 35 cm deep. Only 2 cm of it sticks out, so what shows is a dot 13 cm wide. The new one is a dome 30 cm wide on the front of the housing.

## Blind votes

Two fresh agent sessions that saw only pictures judged every pair twice, with sides swapped and the order shuffled.

| Pair | Result |
| --- | --- |
| The Hum's camera, palm shade, puddle and flames | New looks more real and fits better, 4 of 4 each |
| The Earth in level flight and dives | New wins all three questions, 4 of 4 |
| The dragon in climbs and rolls | New wins all three questions, 4 of 4 |
| Luna's new suit, closer | New is clearer and more real, 4 of 4. Old fits better, 4 of 4: the new one left only a sliver of her sister |
| Two traps, a green puddle and a pink sea | Lost, 4 of 4 each |

In the readers' words, the old palm shade "prints razor-sharp frond stripes across faces, clothes, wall and patio like paint", the old puddle's trail "zigzags like torn paper", and today's Earth has a "near-black sea, heavy orange-brown land and hardly any glow at the horizon". They also found the new haze "a touch milky" in dives.

These votes are on sketches, so they pick a direction. The looks switch on only after they win again in a Windows player.

**Never voted on:** the passing ground, the thinner break-up, Luna's shot after it was turned to show her sister, the close shot of Luke's boots, the new way Lyla builds, the held hands, the boarding trips, and the garden center's lenses and signs.

## References

- The Earth reflects [about 30% of the sunlight it gets](https://science.nasa.gov/earth/earth-observatory/measuring-earths-albedo-84499/) (NASA). It reflects [more blue than red](https://egusphere.copernicus.org/preprints/2026/egusphere-2026-1631/egusphere-2026-1631.pdf) (a 2026 preprint) because [air scatters short wavelengths](https://iopscience.iop.org/article/10.1088/0004-637X/700/2/915/pdf) (Cowan and others, 2009). These come from search results. The sites wouldn't open here.
- Round traffic signals are [8 or 12 inches](https://www.energystar.gov/ia/partners/product_specs/eligibility/traffic_elig.pdf?98bf-1786) across (ENERGY STAR).
- Xbox publishes [minimum text sizes](https://devdocs.xbox.com/gaming/accessibility/xbox-accessibility-guidelines/101). The page wouldn't open here, so the HUD's sizes haven't been compared with its numbers.
- **From general knowledge, no source checked:** the moon's width, how clean air scatters light, how films light a night, and how spark trails, held hands and film framing look. The Earth's split by color (27% of red, 29% of green, 36% of blue) is my estimate around the NASA average.

## Checks

| Check | Result |
| --- | --- |
| [Walking, camera and hand checks](../../../tools/unity/walk-meter/README.md), `tools/unity/walk-meter/run.sh` | PASS, 51 of 51 |
| Dogfight rules, `dotnet test tools/unity/dogfight-statetest` | PASS, 430 of 430 |
| Drive rules, `dotnet test tools/unity/town-drive-statetest` | PASS, 35 of 35 |
| Dogfight against Unity's reference files, `dotnet build tools/unity/dogfight-compile` | PASS, 0 errors, 0 warnings |
| Web player compile check, `python3 tools/unity/web-player-check/regressions.py` | PASS |
| [House workshop](../../../.github/workflows/house-workshop.yml): build, photographs and light check | PASS |
| All other steps of the `foundation` and `unity-csharp` jobs | See the pull request's own run |

## NOT TESTED in Unity

- Any of these changes in the Editor or a player, on any computer. That includes how they look, frame time and memory.
- The tower falling. Lyla now crouches 25 cm from it instead of 35, and only Unity's physics can show whether a block hits her.
- The new EditMode tests in the Editor. `EarthSkyTests` and `BoardingTripTests` pass outside Unity. One in `KillSequenceVisualTests` only compiles here.
- `-boardingOldMotion`. It compiles, but nothing here starts a player with it.
- The one line that hands Unity 6 its reflection picture (`RenderSettings.customReflectionTexture`). No check here compiles it, though two other files already use the same call.
- The palm shade as a light cookie, the puddle's new mesh and the planet's changed colors in Unity's own renderer.
- WebGL.

## Tracking updates

For the status and roadmap pages' writers: The Hum has a camera rule and a hands fix that are on and three looks that are off. The Dogfight has a boarding fix that is on and three looks that are off. The garden center trip has two sign and signal fixes that are off. All wait for a Windows player.
