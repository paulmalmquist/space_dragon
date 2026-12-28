# Florida street houses (SD-169)

Paul, December 28: "Drive time houses don't look real and the environment still doesn't look real." These replace the 83 code-made boxes along the Town Drive's streets, and, where a footprint fits, the extruded boxes along the rest of the mapped drive. [Receipt with pictures](../../../../docs/reports/2026-12-28-town-realism/README.md).

## What's here

| File | What it does |
| --- | --- |
| [houses.py](houses.py) | Builds 18 houses from code: 12 on the compact footprint of the 83 lots (15.65 × 12.25 m) and 6 standard ones (18.5 × 14 m) for the bigger mapped buildings. Each has a near level (3,900 to 14,700 triangles with its yard planting) and a far one (550 to 1,550). Writes `houses.gltf`, its `.bin` and `textures/`, and `houses.json` |
| [preview.py](preview.py) | Photographs each house from the driver's seat and walking past, in Cycles with the game's `daylight.hdr` |
| [street.py](street.py) | Imports the real Town Drive export, photographs four street views as they are, then takes the old houses out the way the importer does, stands the new ones on the 83 lots and photographs the same views again |
| [placement.py](placement.py) | Which house and colours go on which lot. Same rules as `Core/DriveHouses.cs`; `tools/unity/houses/lots-golden.json` holds its answer and the C# tests compare against it |

The game's copy is in [assets/game/houses/v1](../../../game/houses/v1), with the switch `houses-unity.json`.

```sh
pip install --break-system-packages bpy          # or use Blender 4.3+: blender -b -P <script> -- <args>
python3 assets/source/houses/v1/houses.py OUT
python3 assets/source/houses/v1/preview.py OUT [c0 c5 ...] [--samples 32]
git lfs pull --include="unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Imported/Meshes/*.glb"
python3 assets/source/houses/v1/street.py OUT [--views court,row] [--samples 40]
python3 tools/houses/gate.py OUT                 # the screenshot judge on every view and old/new pair
dotnet test tools/unity/houses/tests             # the lot picks and the footprint fit, without Unity
dotnet build tools/unity/houses/editor-compile   # the importer and the kit compile
```

The [house workshop](../../../../.github/workflows/house-workshop.yml) runs the first, second and judge steps on GitHub for `art/houses` and `claude/**` branches, with Blender 4.3.2. Its output is a fresh build to look at, not byte for byte the committed one, which came from the bpy 5.3.1 module.

## How a house is made

- **Plan.** Four kinds: garage forward with the house set back behind a porch (L), a flat front with an entry alcove, a U with a bedroom wing, and two storeys. A front-gable garage on two of them. The garage door is always centred at x = 0.27 W and the walk at x = -0.29 W, where the mapped driveways and garden beds already are.
- **Walls.** One storey is 2.85 m above a 0.2 m slab. Stucco from the CC0 `white_stucco` scan, tinted per palette, with a slightly darker band at the base. Every opening is a real recess: windows 0.4 m deep with blinds or a dark room behind tinted glass, garage doors 0.22 m, entries 0.16 m.
- **Roofs.** Hip roofs at 22.6 to 26.6°, 0.6 m eaves with fascia, soffits and optional gutters and downspouts. Barrel tile is real geometry: a cap-and-pan wave across the slope, 0.28 m apart, matched to the CC0 `clay_roof_tiles_02` scan's 23 columns and its measured phase, with half-round ridge and hip caps. Flat concrete tile uses `grey_roof_tiles_02`; standing-seam metal has seams every 0.45 m.
- **Details.** Frames, meeting rails and colonial muntins; sills; raised stucco bands and keystones; louvered or Bahama shutters; raised-panel or carriage garage doors with windows and hardware; six-panel, sidelight or glass double front doors; coach lights; square or round columns and a stucco arch; AC unit and meter on the side.
- **Planting.** Foundation shrubs of leaf cards with rounded normals along the street faces, and one or two queen or royal palms in the front yard.
- **Colour.** Eight Florida palettes and two or three roof tints per roof, swapped by Unity per house, so 83 houses never repeat a plan or a colour within 35 m.

## Rules

- Original procedural geometry. No family likeness, no real house copied: the lots' sizes and places come from the map that is already in the repo.
- The family's own house, the court around it, the minivan, colliders, the route, saves and everything a child reads stay as they are.
- Textures: three Poly Haven CC0 scans already in the repo (Amal Kumar's clay roof tiles and white stucco, Rob Tuytel's grey roof tiles), and four drawn by `houses.py` itself (leaves, palm frond, trunk, blinds). No download, no generator, no paid source. [PROVENANCE.json](../../../game/houses/v1/PROVENANCE.json) has every file's hash.
- Off in the game until the Lenovo's checks pass (prompt 19 parts G and H).
