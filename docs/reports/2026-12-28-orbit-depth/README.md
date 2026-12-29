# Dogfight orbital visuals · Lenovo · December 28, 2026

**REVIEWED** in SALVO. The blue horizon, broken clouds and stars of varying brightness give the chase view more depth. Gold brackets stay clear. At long range the ship inside them can still look like a star.

![Opening chase view with the earlier sky above and the new sky below](chase.jpg)

**IMPLEMENTED** in [27d67e98](https://github.com/paulmalmquist/space_dragon/commit/27d67e98), on by default. Launch with `-orbitLegacy` to restore the previous sky, Earth, rocks and hulls. Paul's later request supersedes the Tripo review-only instruction in [prompt 26](../../plans/astra/26-rapid-laser-and-enemy-craft.md).

> go ahead and fix the depth and brightness of the stars and the LOD in the dogfight. use that video for visual reference and coordinate with the other sessions
>
> use tripo where you can. enhance planet surface too

## What changed from the same camera

**Legacy appears above or left** in each native-scale pair. The [reference notes](../2026-12-28-quicksilver/README.md) highlight amber cloud edges at [2:05](https://www.youtube.com/watch?v=yGSkCalsisU&t=125s), dark gaps behind bolts at [7:09](https://www.youtube.com/watch?v=yGSkCalsisU&t=429s) and cool, layered rocks at [9:27](https://www.youtube.com/watch?v=yGSkCalsisU&t=567s). No footage or assets came from the video.

- [Sky](sky.jpg) — 12,288 stars with soft cores and an inclined belt replace 5,200 white points. Amber and blue clouds frame a dark lane. Star positions are procedural, with no real sky map.
- [Earth](earth.jpg) and [water](water.jpg) — The existing NASA color, land mask, slopes and weather maps now show glint, shallows and finer cloud shadows in the same three passes. The dark coastline stands out more against the turquoise edge. Foreground islands still look soft.
- [Asteroid 7](rocks.jpg) — At 2,193, 628 and 64 m, its mesh uses 168, 720 and 2,976 triangles. The old mesh used 768 throughout. The new sunlit top reads as pitted rock. Its dark side looks blocky. Eight shared shapes cover 48 rocks. At launch 2 used near detail, 10 middle and 36 far.
- [Fighter](fighter.jpg) — At 566, 194 and 200 m the hull used levels 2, 1 and 1. Zooming from 61° to 24° at 200 m selected level 0. [All four at 200 m](range.jpg) used level 1 at 61°. The racer is especially hard to identify.

## Tripo hulls

The [packing recipe](../../../tools/tripo/enemy-hulls.cjs) simplifies [e01–e04](../2026-12-28-quicksilver/craft/README.md) from `claude/tripo-inbox` at `cafd7274`, batch `sd185enemies-af392653`, using meshoptimizer with UV weights. Each hull shares one 1,024² base-color JPEG across three levels. Level 0 adds a 2,432-triangle stock docking surface. The five packed files total 1,932,511 bytes. The large craft stays out pending geometry repair.

| [Close views in row order](hulls.jpg) | Length / camera range | Original triangles | Hull triangles near / middle / far | Observation |
| --- | --- | ---: | ---: | --- |
| Fighter | 12 / 15 m | 39,448 | 11,998 / 2,986 / 538 | Swept tips, rippled gold panels |
| Racer | 7 / 14 m | 29,058 | 12,000 / 3,000 / 540 | Dark docking panel dominates the thin body |
| Grappler | 10 / 14 m | 39,422 | 11,930 / 2,946 / 522 | Visible claws, crowded joints |
| Gunship | 18 / 23 m | 47,320 | 11,988 / 3,000 / 534 | Broad wedge with distinct pods |

## Verification and cost

**VERIFIED** on the Lenovo. Unity 6000.6.7f1 passed 573/573 Dogfight EditMode cases and built the Windows x64 SALVO development player stamped `b5f805f2` (389,313,699 bytes). AMD Radeon Graphics, D3D11, Ultra, 1,280 × 720, configured render scale 1, LOD bias 2.

A separate observer froze play after frame one and allowed five frames per pose. Camera, FOV, target, rock position and enemy pose matched in 18/18 pairs. Charge letters differed. Only the opening retained the HUD. The observer set zoom and called `SpawnWave` for one role at a time in views 13–18.

| Scene counters | Legacy draws / triangles | SALVO draws / triangles |
| --- | ---: | ---: |
| Chase | 268 / 622,432 | 208 / 547,742 |
| Far rock | 217 / 401,049 | 157 / 316,807 |
| Near rock | 62 / 88,232 | 62 / 90,936 |
| Fighter at 200 m | 102 / 141,800 | 41 / 81,990 |
| Same fighter at 24° | 48 / 85,096 | 30 / 89,958 |

Opening texture allocation rose from 156.72 to 178.05 MiB. The comparison changes all four visual systems together.

### Real-time pilot in both orders

The `-phase0Probe -phase0Route dogfight` pilot targeted 60 fps with VSync off. Each row covers the first minute of Unity combat and transition intervals after load, without a fixed step, extra warmup or recording.

| Run order | Frames / s | Median / p95 / p99 ms | Slowest 1% mean / worst ms | Over 33 ms | Load / worst transition ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 · Legacy | 3,584 / 60.006 | 16.670 / 17.178 / 17.605 | 24.313 / 121.160 | 2 | 6,453 / 30.52 |
| 2 · New | 3,600 / 60.015 | 16.669 / 17.031 / 17.227 | 17.363 / 17.696 | 0 | 4,560 / 16.68 |
| 3 · New | 3,600 / 60.014 | 16.667 / 17.031 / 17.292 | 17.471 / 18.461 | 0 | 4,801 / 16.76 |
| 4 · Legacy | 3,600 / 60.012 | 16.667 / 17.032 / 17.205 | 17.369 / 18.271 | 0 | 4,607 / 17.04 |

Both new runs met the [zero-hitch target](../../engineering/GRAPHICS_AND_PERFORMANCE.md). The two legacy stalls near 41.4 s disappeared on repeat. All four runs cleared four waves and restarted at 42.98, 58.81, 42.04 and 41.25 s respectively. Different workloads and nearly identical repeat p95s leave a speed gain unproven.

**NOT TESTED** in these stills and timing runs — visible popping in motion, boarding contact on each new hull, GPU frame time, display presents, browser and blind human review. Release approval remains open.
