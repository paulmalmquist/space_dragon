# Screenshot judge

**Replaced on December 28.** This first version got two of eight voted models wrong. See [the second](../2026-12-28-screenshot-judge/README.md).

Pixel scores, 0 to 100: **lighting** (no burnt-out or crushed areas, full range, shape in mid-tones), **shadow contact** (the floor darkens right under the bottom edge of things) and **texture** (fine detail, few bald surfaces). Differences under 5 points are a tie. These measure what they name and nothing else; a win never turns a model on.

## Asset swaps (only the part of the picture that changed)

| Build | Slot | Verdict | Lighting | Shadow contact | Texture |
|---|---|---|---|---|---|
| AURORA | sofa | **WINS** | 70 → 77 | 0 → 91 | 30 → 31 |
| AURORA | tv | **WINS** | 4 → 11 | - → 100 | - → 27 |
| AURORA | desk | **TIE** | 49 → 47 | 0 → 0 | 96 → 94 |
| AURORA | shelves | **MIXED** | 60 → 54 | 8 → 0 | 87 → 95 |

## Builds, shot by shot

### COMET · 880decf90008 · 2026-12-27T00:23:17.857Z

| Shot | Lighting | Shadow contact | Texture |
|---|---|---|---|
| home | 94 | 26 | 79 |
| arrival | 84 | 37 | 69 |
| reveal | 82 | 25 | 82 |
| pod-open-play | 62 | 25 | 77 |
| home-map-linked | 53 | 27 | 81 |

### PULSAR · 9d966aaec74d · 2026-12-27T00:35:26.197Z

| Shot | Lighting | Shadow contact | Texture |
|---|---|---|---|
| home | 94 | 26 | 79 |
| arrival | 84 | 37 | 69 |
| reveal | 82 | 25 | 82 |
| pod-open-play | 73 | 22 | 76 |
| home-map-linked | 44 | 24 | 92 |

### AURORA · ef583274d845 · 2026-12-27T00:58:28.780Z

| Shot | Lighting | Shadow contact | Texture |
|---|---|---|---|
| home | 95 | 25 | 81 |
| arrival | 87 | 18 | 70 |
| reveal | 87 | 22 | 85 |
| pod-open-play | 76 | 0 | 76 |
| home-map-linked | 44 | 25 | 93 |

## Drops from one build to the next

- home-map-linked, COMET → PULSAR: lighting 53 → 44
- arrival, PULSAR → AURORA: shadowContact 37 → 18
- pod-open-play, PULSAR → AURORA: shadowContact 22 → 0
