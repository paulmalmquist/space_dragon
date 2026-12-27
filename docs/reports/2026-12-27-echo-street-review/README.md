# ECHO street review

The [original ECHO review](https://github.com/paulmalmquist/space_dragon/blob/defc97d5bc6f5ba9a5dc8b15c5b43ff558cb3adc/docs/reports/2026-12-27-echo-street-review/README.md) ranks the faults in the old movie.

## Lenovo

**IMPLEMENTED** The route, sign plan, dashboard and pickup sequence are integrated locally at `29930e7f`. Standalone v002 uses the mapped afternoon. `SD_TOWN_MAP=v001` selects the original. Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) under ODbL. Raw data and the working layout stayed outside Git. No Google imagery or personal reference material was used.

**VERIFIED** All 11 layout checks passed. Exporting twice produced identical bytes. The layout has 2,932 roads over 543.32 km, 87 traffic signals, 279 stops and 19,086 buildings, of which 44 have a mapped height. Speed data covers 19.8% of roads and lane data covers 21.2%. Other values use estimates. All 18 education sites were filtered out. The nearest separation from either generic placeholder is 1,205.9 m. Neither addresses nor school features survived the filter. No private deny list was provided.

All five legs connected. The initial mapped path was 22,306.8 m with a 1,314.62 s estimate at mapped or default speeds. The rounded v002 drive measures 22,296.86 m over 26 spans. All 26 met the 3 m target. Invented distance fell from 37.16% to **0 m**.

| Street | v001 p95, m | Worst v002 span p95, m |
| --- | ---: | ---: |
| Jog | 620.35 | 1.06 |
| Lantana | 1,388.79 | Not traversed on the new route |
| Hagen Ranch | 1,134.33 | 0.63 |
| Hypoluxo | about 8 | 1.54 |
| Worst v002 span, an access lane | — | 2.75 |

The OSM suite passed 20 cases, Town state 26 and Town Journey 144. A continuous engine-free drive exposed a tie at a lane merge. Both drivers stopped forever after errand two. Giving one driver priority at an exact tie let the trip finish all five arrivals in 1,563.7 simulated seconds with no shortcuts and three automatic buckles. A separate replay used three manual buckles and four optional skips. The tests use disposable progress.

**NOT TESTED** Family play and release readiness.
