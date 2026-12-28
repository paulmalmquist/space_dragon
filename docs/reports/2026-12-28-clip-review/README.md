# Clip review: The Hum, the Dogfight, boarding and Town Drive

December 28, 2026 · SD-167 · code word ECLIPSE

Paul asked for every new clip on `lenovo/results` to be judged on signs, lighting, materials and motion against real references, with the worst five faults for each scene in the [quality loop](../../plans/quality-loop.md#scene-reviews) and the ones that need no Unity fixed. This is the first round.

One agent read the frames and measured the motion. **Nothing here has run in Unity, and nobody has played it.**

## What changed

| Scene | Change | State |
| --- | --- | --- |
| The Hum | The camera keeps the eyes of everyone a shot shows in the picture | **On** |
| The Hum | Soft palm shade, a rounded puddle and tapering boot flames | Off |
| Dogfight | The Earth lights the dragon and has bright air and a blue horizon | Off |
| Dogfight | The ground passes below at the dragon's own speed | Off |
| Dogfight | A break-up beside the camera keeps thin sparks, and the salvage cube waits until the hull is gone | Off |

To see what's off, start the Windows player with `-storyNewLooks all` or `-dogfightNewLooks all`. Single looks work too: `moon,puddle,flames` and `earth,travel,breakup`. `-storyOldShots heads` brings back the old camera.

![Six sketches of the dragon from behind. With the Earth light, the ground is a hazy blue with a bright horizon, and the shaded wings can be seen.](dogfight-earth.jpg)

*Left: today. Right: with the Earth light. These are sketches drawn outside Unity with the game's own dragon, planet pictures and light code, without the HUD or glow.*

![Four sketches. The puddle's zigzag trail becomes a rounded one, and the flames' square ends taper away.](hum-looks.jpg)

*Left: before. Right: after. Also sketches, brighter than the real night.*

The dragon is [Oscar Creativo's model](../../../assets/source/dragons/oscar-creativo/README.md), under CC Attribution.

## Which clips

| Scene | Clip | Build |
| --- | --- | --- |
| The Hum | [2:46 at 60 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T07-42-09-368Z-ECHO-Unity-Windows-e8cb95c454fa-the-hum-60fps) | ECHO `e8cb95c` |
| Town Drive | [2:57 at 60 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T08-28-31-433Z-ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps), with METEOR's [seven cabin views](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-echo-street-review/README.md) | ECHO `e8cb95c` |
| Dogfight | [Newest side by side](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-meteor-62ba3ea-to-meteor-90d79ef), 30 s, and the ones before it | METEOR `62ba3ea` and `90d79ef` |
| Boarding | [36 s at 60 fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-meteor-boarding-90d79ef) | METEOR `90d79ef` |

The older First Contact stills have no list, because The Hum replaced that scene as chapter one.

## Measured

**The Hum's camera,** 60 frames a second, all of chapter one:

| Camera | Shots | Eyes cut off for half a second or more | Longest | Fastest turn |
| --- | ---: | ---: | ---: | ---: |
| Old, recorded take | 56 | 8 | 6.45 s | 166° a second |
| **New, recorded take** | 56 | **0** | 0.32 s | 92° |
| **New, playing itself** | 84 | **0** | 0.42 s | 96° |

**The Hum's looks**

- **Palm shade.** At 325 places on the patio, lawn and wall, the new shade is 0.043 off the real moon's on average, against 0.143 for today's live shadows. The real moon is worked out leaf by leaf, as a disc half a degree wide.
- **Puddle.** The sharpest corner of the pool falls from 24° to 12°, and of the trail from 95° to 15°, measured in 2 cm steps.

**The Dogfight's dragon,** drawn at 96 headings, climbs, dives and banks. "Too dark" is a lightness under 4 of 100:

| Light | Too dark, all | Too dark, climbing | Middle lightness, all and climbing |
| --- | ---: | ---: | ---: |
| Today | 37% | 54% | 8.8 and 4.5 |
| With the Earth light | 23% | 35% | 11.2 and 7.1 |

A surface facing the Earth gets about a fifth of the sun's light. The haze is 11 to 33 times brighter than today, more for red than for blue, because today's is far too dark.

**The clips' motion.** No flight clip repeats a frame. The camera's pan, in picture widths:

| Build | Fastest pan, a second | Largest change in speed, a second each second |
| --- | ---: | ---: |
| HALO | 1.28 | 38 at 7.4 s |
| METEOR `9c73c3a` | 0.76 | 22 at 25.2 s |
| METEOR `d73b051` | 0.76 | 25 at 20.3 s |
| METEOR `868d563` | 0.64 | 18 at 23.0 s |
| METEOR `62ba3ea` | 0.83 | 25 at 15.1 s |
| METEOR `90d79ef` | 0.71 | 20 at 26.0 s |
| **Boarding, `90d79ef`** | **3.39** | **203 at 21.4 s** |

The boarding film shows the same picture for 179 frames, 74 of them in a row from 18.9 s, because the Earth follows the camera and nothing else is in view.

## Blind votes

Two fresh agent sessions that saw only pictures judged every pair twice, with sides swapped and the order shuffled.

| Pair | Result |
| --- | --- |
| The Hum's camera, palm shade, puddle and flames | New looks more real and fits better, 4 of 4 each |
| The Earth in level flight and dives | New wins all three questions, 4 of 4 |
| The dragon in climbs and rolls | New wins all three questions, 4 of 4 |
| Luna's new suit, closer | New is clearer and more real, 4 of 4. Old fits better, 4 of 4: the new one left only a sliver of her sister |
| Two traps, a green puddle and a pink sea | Lost, 4 of 4 each |

Luna's shot has since been turned a little so her sister is whole. That last version hasn't been voted on.

In the readers' words, the old palm shade "prints razor-sharp frond stripes across faces, clothes, wall and patio like paint", the old puddle's trail "zigzags like torn paper", and today's Earth has a "near-black sea, heavy orange-brown land and hardly any glow at the horizon". They also found the new haze "a touch milky" in dives.

These votes are on sketches, so they pick a direction. The looks switch on only after they win again in a Windows player.

## References

- The Earth reflects [about 30% of the sunlight it gets](https://science.nasa.gov/earth/earth-observatory/measuring-earths-albedo-84499/) (NASA). It reflects [more blue than red](https://egusphere.copernicus.org/preprints/2026/egusphere-2026-1631/egusphere-2026-1631.pdf) (a 2026 preprint) because [air scatters short wavelengths](https://iopscience.iop.org/article/10.1088/0004-637X/700/2/915/pdf) (Cowan and others, 2009). These come from search results. The sites wouldn't open here.
- Round traffic signals are [8 or 12 inches](https://www.energystar.gov/ia/partners/product_specs/eligibility/traffic_elig.pdf?98bf-1786) across (ENERGY STAR).
- Xbox publishes [minimum text sizes](https://devdocs.xbox.com/gaming/accessibility/xbox-accessibility-guidelines/101). The page wouldn't open here, so the HUD's sizes haven't been compared with its numbers.
- **From general knowledge, no source checked:** the moon's width, how clean air scatters light, and how spark trails and film framing look. The Earth's split by color (27% of red, 29% of green, 36% of blue) is my estimate around the NASA average.

## Checks

| Check | Result |
| --- | --- |
| [Walking meter and shots](../../../tools/unity/walk-meter/README.md), `tools/unity/walk-meter/run.sh` | PASS |
| Dogfight rules, `dotnet test tools/unity/dogfight-statetest` | PASS, 413 of 413, 17 of them new |
| Dogfight against Unity's reference files, `dotnet build tools/unity/dogfight-compile` | PASS, 0 errors, 0 warnings |
| Player compile check, `dotnet run --project tools/unity/web-player-check` | PASS, 0 errors |
| All other steps of the `foundation` and `unity-csharp` jobs | See the pull request's own run |

## NOT TESTED in Unity

- Any of these changes in the Editor or a player, on any computer. That includes how they look, frame time and memory.
- The new EditMode tests (`EarthSkyTests` and one in `KillSequenceVisualTests`) compile, and `EarthSkyTests` passes outside Unity. The Editor hasn't run them.
- The one line that hands Unity 6 its reflection picture (`RenderSettings.customReflectionTexture`). No check here compiles it, though two other files already use the same call.
- The palm shade as a light cookie, the puddle's new mesh and the planet's changed colors in Unity's own renderer.
- WebGL.

## Tracking updates

For the status and roadmap pages' writers: The Hum has a camera rule that is on and three looks that are off, and the Dogfight has three looks that are off. All wait for a Windows player.
