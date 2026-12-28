# Why the Town Drive reads fake, and the Florida houses (SD-169)

**Tracking:** SD-169, master list TD-25 and TD-26 · December 28, 2026 · cloud thread · Lenovo half: [prompt 19](../../plans/astra/19-visual-uplift-on-the-lenovo.md) parts G and H

Paul, December 28: "Drive time houses don't look real and the environment still doesn't look real." Source film: SKYLIGHT `39d53006`, the mapped afternoon at 60 fps on the Lenovo ([lenovo/results](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28T03-56-31-060Z-SKYLIGHT-Unity-Windows-39d530063f35-town-afternoon-60fps)). Sixteen frames were pulled between the front door and home; six are in [views](views).

| Frame | What it shows |
| --- | --- |
| ![](views/skylight-1600.jpg) | The court: the same box, three colours, a shallow lid of a roof |
| ![](views/skylight-1900.jpg) | Down the street: every house the same height and plan, lawns bare to the wall |
| ![](views/skylight-4700.jpg) | Jog Road: flat land to a row of boxes on the horizon |
| ![](views/skylight-5300.jpg) | The garden centre: shoebox strip, primary-colour awnings, green pillows for shrubs |

## Ranked: what makes it read fake

Ranked by how much of the screen it covers in the drive and how far it is from a real South Florida street. Ranks 1 to 6 are the houses; tonight's work is on them.

| # | Fault | Where | Cause in the code | Fix |
| --- | --- | --- | --- | --- |
| 1 | **Every house is the same box.** One storey, one plan, 3.6 to 4.4 m walls, three paint colours, 83 times | Court, the first and last minutes | `drive.development` boxes from the browser export; `TownDriveResidentialArt` only adds relief to them | 18 new houses, 4 plans, 8 palettes, 8 roof tints (TD-25) |
| 2 | **Roofs are lids.** Low pitch, no tile relief, no ridge or hip caps, thin flat fascia, no eave shadow | Every residential shot | Planar roof with a scan texture | Barrel tile as real geometry, 22.6 to 26.6° pitch, caps, 0.6 m eaves with fascia and soffit |
| 3 | **Windows and doors are painted on.** No reveal, no depth, nothing behind the glass | Every house face | Quads on the wall, a pane atlas | Recessed openings, frames, muntins, sills, blinds or a dark room behind tinted glass, recessed garage and entry doors |
| 4 | **Bare yards.** Lawn runs to the wall, one oak, almost no palms, nothing at the foundation | Court and street | Garden beds only at the old bed spots | Foundation shrubs and one or two queen or royal palms per house |
| 5 | **No house furniture.** No porches worth the name, coach lights, gutters, AC units, shutters | Close views | Not modelled | All modelled, varied per house |
| 6 | **The rest of the drive is extruded boxes** with a point on top, three wall and three roof colours, window quads | Most of the mapped route | `TownDriveMappedRoad` builds each OpenStreetMap footprint as a box | 684 of the 1,194 footprints get a fitted house (TD-26) |
| 7 | **Flat light.** Fixed trilight ambient, a saturated sky, no ambient occlusion in the yards, no haze | Everywhere | `TownDriveLighting` | Prompt 19 part A (sky light, probes) and C (haze, STP), not run yet |
| 8 | **Clean flat ground.** Uniform lawn, uniform asphalt, razor-edged kerbs, empty fields | Everywhere | Single scan materials | Prompt 19 part B (decals, standing grass), not run yet |
| 9 | **Empty horizon.** Flat land to a row of boxes; South Florida horizons are trees and palms | Jog and Hypoluxo | No tree line in the mapped scene | Next: a tree-line ring of cards and the distant buildings as houses (rank 6 helps) |
| 10 | **Toy shops.** Saturated orange, teal and blue awnings; shrubs drawn as green pillows | Garden centre, groceries | `TownDriveStorefront` palette and planter shapes | Next: the houses' shrub model in the planters, a muted palette |
| 11 | **The van's tailgate** shows a flat textured slab at frame 2,700 | Groceries stop | Tailgate hinge mesh | Next: check the hinge in Unity (TD-09 list) |

## What's built

[18 Florida houses](../../../assets/source/houses/v1/README.md), from code, in Blender: 12 on the 83 lots' compact footprint and 6 standard ones for the bigger mapped buildings. Each has a near level (3,870 to 14,726 triangles with its planting) and a far one (584 to 1,736). Textures are the three CC0 Poly Haven scans already in the repo and four drawn by the build script. Everything is in the game folder and switched off.

**Old beside new, the real mapped street.** Same camera, same light, Cycles in Blender: the Town Drive export as it is, then with the old houses taken out the way the importer does it and the new ones on the lots. Faces Unity would hide are hidden here too. The black patches on the road are a Blender import fault in both pictures; Unity draws that asphalt. The old side lacks the relief and window panes Unity adds at setup, so the fair comparison is the Lenovo's, in prompt 19 part G.

| Old | New |
| --- | --- |
| ![](views/old-court.jpg) | ![](views/new-court.jpg) |
| ![](views/old-row.jpg) | ![](views/new-row.jpg) |
| ![](views/old-turn.jpg) | ![](views/new-turn.jpg) |
| ![](views/old-far.jpg) | ![](views/new-far.jpg) |

**Each house from the driver's seat:** [the contact sheet](views/houses.jpg).

**Screenshot judge** ([judge.md](judge.md)), on the part of each street picture that changed:

| Street view | Verdict | Lighting old → new | Shadow contact | Texture |
| --- | --- | --- | --- | --- |
| Court | TIE | 92.5 → 92.6 | 18.1 → 20.2 | 22.6 → 20.9 |
| Row | TIE | 84.8 → 87.1 | 0 → 0 | 14.6 → 19.2 |
| Turn | TIE | 90.9 → 86.0 | 18.1 → 19.9 | 15.4 → 17.2 |
| Far | LOSES | 95.0 → 87.8 | 20.4 → 18.9 | 23.1 → 24.6 |

The first night's paint was brighter than real paint and the judge marked two views down on light range. With the paint toned to a real range (at most about 0.8 of the light back), three views tie and the far one still loses on light range: its pale stucco house replaces a grey-blue box against the same sky. The judge measures pixels, not taste, and can only switch a change off; the houses are off, and on the Lenovo the same judge on Windows captures, beside two blind readers, decides. Shadow contact is reported but not gated for these wide outdoor views: its lowest strong edge there is the kerb, so old and new both score about 20.

## Checks that ran here

- `dotnet test tools/unity/houses/tests`: 6 of 6. The 83 lot picks match the Blender preview's (variant, colour, roof tint, size); no two houses within 35 m share a plan or a colour; lot scales within 8%; the footprint fit faces the road and refuses shops and odd shapes; 684 of 1,194 mapped buildings become houses (kept as boxes: 231 not a house's area, 166 too far from a house's size, 93 not rectangular enough, 19 more than 40 m from a road, 1 on a lot).
- `dotnet build tools/unity/houses/editor-compile` (warnings as errors) and `tools/unity/journey-compile`: the importer, the kit and the mapped-road hook compile against UnityEngine 2021.3's reference modules and stubs.
- `tools/houses/gate.py`: every house view over the lighting floor; street views as above.

NOT TESTED: a Unity import, a Windows build, frame times, the blind vote and the look in the game. That's prompt 19 parts G and H.

## Rollback

The switch in `assets/game/houses/v1/houses-unity.json` is off. With it on, `SD_TOWN_HOUSES=0` refuses it for one Editor run and `SpaceDragon.exe -oldHouses` shows today's boxes in the same build. Without the files the importer logs why and keeps today's houses.
