# American Suburb Top Down Pack in Town Drive

**PROPOSED pilot** for [asset 395606](https://assetstore.unity.com/packages/3d/environments/urban/american-suburb-top-down-pack-395606). Keep our map, home, roads, lakes, driveways, traffic, collision and saves. Try one neighboring exterior and one curbside detail. Package contents, street-level quality and player cost still need inspection.

## Choose a visible lot

Paths below start at `unity/SpaceDragon/Assets/SpaceDragon/TownDrive/`. In `Data/town-drive-v001.json`, select the unique `context.lots` seed **11206577** (currently index 4 of 83 estimated sites). The front faces the early outbound drive around route distance **76 m**, about 19 m from the route centerline. `Core/DriveHouses.cs` gives a compact **15.50 × 11.77 m** building envelope via `LotSize`. Keep the 7.6 m driveway. Use the stored x, z and yaw in radians. Match a ground-centered pivot, +Y up, local -Z toward the street and the garage on +X. Reject a poor fit before stretching windows or moving the road.

## Build a private comparison

Use **Window → Package Manager → My Assets** in the existing project under the shared Editor reservation. Select the pack, download it and review the import list. Uncheck unrelated folders before importing. [Unity’s selective import instructions](https://docs.unity3d.com/6000.0/Documentation/Manual/upm-ui-import.html). A store link alone does not install the art. Budget for the local download, extracted source and Unity’s processed copies.

1. Reserve the shared Editor slot and check free space. Inspect the licensed download locally. In an isolated copy of the existing project, stage only the selected meshes, textures, materials and required dependencies. Exclude demo scenes, scripts, lighting, cameras, roads and project settings. Keep the package, derived art, generated scenes and their metadata outside Git. Record the version, hashes and selected paths locally. Check for missing sides, baked shadows and low-resolution street fronts from the driver's seat. Use individual details if whole buildings fail that view.
2. Make two matching builds with the existing optional house kit (`SD_TOWN_HOUSES=1` for those builds only). In `Editor/TownDriveHouses.cs`, add an opt-in local adapter **after** `DriveHouses.PickLots`. For the selected seed only, pass the adapted variant and measured scale to `TownDriveHouseKit.Place` in `Runtime/TownDriveHouseKit.cs`. Keep the other 82 picks identical. Supply near and far meshes, shared URP materials and the `house.garage` orientation check. On any missing input keep the original pick. Keep the full lot list. `PlanSwaps` strips entire house submeshes and the builder hides residential trim globally, so a one-lot list risks empty streets. Leave the shipped switches off in `assets/game/houses/v1/houses-unity.json`.
3. If a compatible mailbox or bin exists, test it separately through `Editor/TownDriveStreetPropsImport.cs` and `Runtime/TownDriveStreetProps.cs`. Preserve the existing placement, facing and collider behavior. Check `-oldStreetProps` and `-oldHouses` for rollback. Compare against normal play as well as the matched kit baseline.

## Decide whether to expand

Capture identical approach, side and return views. Check garage alignment, floating trim, duplicate walls and distant silhouettes. Verify unchanged route and lot data, then [time a separate minute of driving](../engineering/GRAPHICS_AND_PERFORMANCE.md) at 1366 × 768 with zero frames over 33 ms and slowest 1% mean below 25 ms. Only then consider mapped afternoons. `Data/town-drive-v002.json` uses building outlines. Reuse `Runtime/TownDriveMappedRoad.cs` (`MappedHouses`), `TownDriveHouseKit.PlaceMapped` and `DriveHouses.Fit`, retaining each unsuitable outline's original building.
