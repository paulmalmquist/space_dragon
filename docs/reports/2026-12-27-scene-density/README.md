# Texture density in The Hum and Town Drive

Measured the Unity exports at `c9fe84d` on December 27. Run from the repository root with Node 24, existing project dependencies and the Git LFS road meshes present.

```sh
node --test tests/scene-density.test.mjs
node tools/unity/measure-scene-density.mjs
```

| Sample | Triangles | Surface m² | Median px/cm | Area at target |
| --- | ---: | ---: | ---: | ---: |
| FC-05 · The Hum room, 5 px/cm target | 135,470 | 906.326 | 0.587 | 0.000423% |
| Same room with WebGL's 1024 cap, estimated | 135,470 | 906.326 | 0.294 | 0.000006% |
| TD-15 · Street strips, 2.5 px/cm target | 30,336 | 257,130.247 | 4.923 | 100% |

The [tool](../../../tools/unity/measure-scene-density.mjs) divides a triangle's base-color texel area by its physical area in square metres, takes the square root and divides by 100. Repeated tiles count. Both median and coverage use surface area as weight. A collapsed UV counts as zero density. Neither sample had zero-area geometry.

**The Hum** uses the UVs in `StoryData/room.sds` and the three 2048-square color sheets read by [StorySet](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/StorySet.cs). Median density is 0.448 px/cm on the walls sheet including the hall, 0.685 on the floor sheet and 1.974 on the props sheet. Even the most detailed sheet falls short. This includes all exported faces, including hidden ones. The WebGL estimate applies [the import limit](../../../unity/SpaceDragon/Assets/Editor/SpaceDragonWebStory.cs) to each sheet.

**Town Drive** covers 439 visible, enabled horizontal strips in all 44 road chunks. The tool uses world coordinates and the tile widths in [TownDriveSurfaceArt](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Editor/TownDriveSurfaceArt.cs), which replaces the original UVs. The 1024-square maps yield 4.923 px/cm on road surfaces, 4.080 on verges and 5.120 on sidewalks, curb tops and gutters. Buildings, vehicles, vertical faces and the rest of the street are outside this sample.

These values describe available base-color detail before mip selection, compression and camera distance. A player view is still needed to judge close-ups, lighting and visible texture quality.
