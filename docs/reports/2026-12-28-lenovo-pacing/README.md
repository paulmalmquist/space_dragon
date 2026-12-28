# Lenovo pacing and graphics review

December 28, 2026 · Windows development players · Ryzen 7 5825U, integrated Radeon graphics, D3D11 · Unity 6000.6.7f1. All work ran locally. Movies use a fixed clock. Live timing uses uncapped player runs at 1366 × 768.

## Which optional changes help?

I reviewed matched frames from the existing DAYSTAR comparisons. The right side is the preview. These are visual observations. No optional asset pack or lighting flag was promoted.

| Preview | What I saw | Recommendation |
| --- | --- | --- |
| [Playground night](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-night-3bbf18f/review.mp4) | The brighter grass separates Luke’s legs from the bank. The shoreline and end of the dock remain visible as he runs. | Strongest improvement for navigation. Time the dock on hardware before changing the default. |
| [The Hum at night](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-story-looks-3bbf18f/review.mp4) | The new pink puddle has a more continuous edge. The moonlight and boot flames change little at normal viewing size. | Test the puddle separately. Leave the two lighting effects optional. |
| [Florida houses and cars](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-houses-cars-a7df2e7/review.mp4) | The approach to the court shows a clearer change in rooflines than the main road. At the garden crossing the same white SUV dominates both sides. | Keep the kit optional. Check a close pass of each substituted vehicle before deciding by model. |
| [Signals and lettering](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-street-signs-7f781ed/review.mp4) | The changes are hard to read in the wider windshield views. The signal poles still look close to the drive lane. | Keep the preview separate. Check the approach at full resolution. |
| [Reflected Earth light](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-earth-3bbf18f/review.mp4) | The brighter horizon outlines Oscar more clearly. The dark sky views show less difference. | Best flight candidate for a readability test against targets near the horizon. |
| [Moving ground](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-travel-3bbf18f/review.mp4) and [thin sparks](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-breakup-3bbf18f/review.mp4) | The differences are hard to pick out in the wide flight. | Keep both optional. Judge the breakup effect on close hits. |

These observations do not replace per-model blind comparisons, performance checks or a human playtest.

## RIPPLE · Town Drive

Player [7ada7ec9](https://github.com/paulmalmquist/space_dragon/commit/7ada7ec950d4506736913bf737396baee8c8e0df) · GUID `1f4f7d97c131425c9b142fecae63db62` · local ReviewBuild, stock houses and vehicles. All 193 Town EditMode tests and 17 scene checks passed. No scene or player contained the SD-176 review row.

The original garden route was constructing the nursery meshes and synthesizing the garden sounds on arrival. The optional smooth-motion path had already moved this work to startup. RIPPLE does that on the normal garden route too. The afternoon still skips it. The existing on-demand retry remains.

| Full original drive | Intervals | Seconds | Median ms | p95 ms | p99 ms | Slowest 1% mean ms | Worst ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| [DAYSTAR](town/daystar.json) | 38,376 | 294.057 | 7.79 | 11.49 | 12.58 | 13.68 | 85.52 | 1 |
| [RIPPLE](town/ripple.json) | 39,441 | 294.050 | 7.54 | 11.19 | 12.20 | 13.03 | 19.07 | 0 |

The worst transition fell from **85.52 to 13.28 ms**, including the transition samples in the full route. The first uninterrupted driving minute had p95 **10.80 → 10.26 ms** with zero frames over 33 ms on both players. The prior DAYSTAR run resumed focus after that minute. These measurements start after scene load. Preloading shifts work to startup and does not measure the cost of that load. Run `TownDrive.exe -phase0Probe -phase0Journey -screen-fullscreen 0 -screen-width 1366 -screen-height 768` with SD_TOWN_MAP=v001 and a new SD_PHASE0_OUTPUT directory. [Frame intervals](town/intervals.csv)

The change to the wet drainage strip reduces its sky reflection without changing lane paint. In original 09 the blue-minus-red gap fell from 51.20 to 42.03 RGB levels in the same rectangle (x 310–589, y 578–583). Some blue remains. The roadway in mapped 06 looked the same and its central image rows were pixel-identical. I captured ten original and eighteen mapped views with `-townStreetReview` and `-townFacadeReview`, adding `-townPrologue` for the mapped route.

| View | DAYSTAR | RIPPLE |
| --- | --- | --- |
| Green Island | ![Old gutter](town/before.png) | ![New gutter](town/after.png) |
| Mapped foliage | ![Old foliage view](town/old-mapped.png) | ![New foliage view](town/new-mapped.png) |

[Watch RIPPLE from home through the garden and back](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T18-59-57-696Z-RIPPLE-Unity-Windows-7ada7ec950d4-town-drive-60fps/RIPPLE-Unity-Windows-7ada7ec950d4-town-drive-60fps.mp4). The local recorder verified 10,646 frames at 60 fps with game sound, pickup and return. This is the stock v001 route.

## RIPPLE · Afternoon regression check

The mapped player completed the 329.208-second route through the errands and pickups to home. Its 69,557 intervals had a 4.47 ms median, p95 6.74 ms, p99 7.72 ms, slowest 1% mean 8.28 ms, worst 21.54 ms and zero above 33 ms. The first driving minute measured p95 **7.32 ms**, compared with DAYSTAR’s 7.35 ms. The small difference is within normal variation. Same player and settings, with `-townPrologue` and SD_TOWN_MAP unset. [Frame times](town/afternoon.json) · [All intervals](town/afternoon.csv).

[Watch the RIPPLE afternoon](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T19-10-58-637Z-RIPPLE-Unity-Windows-7ada7ec950d4-town-afternoon-60fps/RIPPLE-Unity-Windows-7ada7ec950d4-town-afternoon-60fps.mp4). The local recorder verified 9,919 frames at 60 fps with game sound, both errands, both pickups, three buckles and the return home.
