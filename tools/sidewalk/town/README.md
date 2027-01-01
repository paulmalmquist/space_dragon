# SIDEWALK frontages

The six sites use the short drive's original lot frames 00–05. The overlay attaches renderers to a separate root. It changes the appearance of one parked sedan without changing its parking space or obstacle. The two fitted American Suburb exteriors keep VERANDA's pivots and aprons. The four Florida houses retain their native silhouettes, room geometry and driveway relationship. Each receives trim, garage depth, equipment and planting. The hip and gable roofs get tile courses. The standing seam roof keeps its ridges. The new bark sleeves follow the existing palm trunk centres. Tree renderers that crossed two roofs are hidden while this option is running.

## Build the private mesh cache

Use a local checkout with the LFS files under `assets/game/houses/v1` and `assets/game/cars/tripo-v1`. The conversion reads the private [VERANDA](../../../docs/reports/2026-12-30-veranda.md) ASD3 cache to measure the openings and eaves. Its SHA-256 begins with `0ca816f9a13b5427`. Keep it and the output outside the repository. The destination file must be new. Use Python, NumPy and FFmpeg. Run from the repository root.

```text
python -B tools/sidewalk/town/plants.py PRIVATE_CC0_FOLDER
python -B tools/sidewalk/town/frontages.py ASSETS_GAME_FOLDER PRIVATE_SUBURB_BIN PRIVATE_CC0_FOLDER NEW_OUTPUT_BIN
python -B tools/sidewalk/town/check_frontages.py NEW_OUTPUT_BIN
```

The first command obtains free models and their image maps, checks the supplier's size and digest, and packs color with opacity. The remaining two commands run offline. Copy only the checked file to the private player's `StreamingAssets/TownDriveLocal/frontages.bin` beside the matching `suburb.bin`. Compile `SidewalkTown.cs` with Town Drive and the `FRONTAGES` define. The SIDEWALK launcher invokes it after Quick Drive. The `-before` flag omits the entire overlay. Missing or malformed caches leave GRADE in place. The mesh checker covers geometry, index and palette integrity, file structure and tree detail levels. Verify appearance, placement and speed in the player separately.

## Sources and limits

Powered by Poly Haven. [Island Tree 01](https://polyhaven.com/a/island_tree_01) by Rob Tuytel and Rico Cilliers provides the trunk, bark, leaf map and crown distribution. [Shrub 02](https://polyhaven.com/a/shrub_02) by Rico Cilliers supplies four branch patterns. [Periwinkle Plant](https://polyhaven.com/a/periwinkle_plant) by Amal Kumar supplies three small flowering plants. The model data is [CC0](https://polyhaven.com/license). The converter clusters the bark and replaces dense branch and crown geometry with projected leaf groups. It reuses the [Florida kit](../../../assets/game/houses/v1/PROVENANCE.json) for foliage, palm bark and Amal Kumar's clay tile maps. Color maps are sRGB, the normal texture is linear. The [existing sedan](../../../assets/game/cars/tripo-v1/PROVENANCE.json) supplies windshield projection geometry. No new generation, paid download or texture upload.

Artificial glass backing, crossed foliage cards, repeated coastal tree shapes and hard planting edges can still show in close views. The house at 131 m has a second render layer with weathered plaster, an eave return and inset twin sashes. The window and sedan shaders combine a tinted backing with four local 128 px probes captured once at startup. They do not reflect the passing children. The landscaping is visual only and has no interaction or collision. Likeness, purchased material and player distribution remain outside the source handoff.
