# QUICKSILVER enemy craft review

**SD-185 · December 28, 2026 · REVIEWED in the Unity Editor.** The racer has the clearest silhouette. The fighter and gunship also read well. The grappler needs cleaner claws. Inspect the large craft’s detached part before using it near a boarding camera. All five stayed outside game assets.

Each link opens four views with the current drone directly below. The camera fits each hull independently. Dimensions are length × span × height in metres. Each Tripo hull uses three square maps for base color, normals and metallic/roughness.

| Comparison | Dimensions (m) | Triangles | Maps | Nose in GLB | Visual check |
| --- | --- | ---: | --- | --- | --- |
| [e01 Fighter](e01.jpg) | 12 × 8.78 × 2.52 | 39,448 | 3 × 2048² | +X | Swept tips and compact engine read clearly. Highlights reveal ripples in the gold wing panels. |
| [e02 Racer](e02.jpg) | 7 × 6.25 × 1.11 | 29,058 | 3 × 2048² | +X | Clean needle nose, thin wings and distinct purple nozzle. The side view shows very little flat deck for boarding. |
| [e03 Grappler](e03.jpg) | 10 × 7.83 × 5.39 | 39,422 | 3 × 2048² | +X | The crab shape communicates grabbing. Fingers and hoses look melted together at the joints. The legs share the hull mesh. |
| [e04 Gunship](e04.jpg) | 18 × 15.29 × 5.12 | 47,320 | 3 × 2048² | +X | Four engine pods and two guns distinguish the broad wedge. Wing ends look soft and rounded. |
| [e05 Large craft](e05.jpg) | 90 × 94.80 × 43.34 | 88,584 | 3 × 4096² | +X | Tall fins and twin turrets read clearly. Fine panel edges look lumpy. A thin piece sits detached beside one outer engine. |
| Current drone | 8.16 × 9.95 × 2.63 | 23,744 | None | −Z | Smooth rounded shell and simple amber lights give it the most cartoon-like look. |

**Geometry check.** After matching coincident positions across seams, the five decoded meshes had no open edges or zero-area triangles. The first four each form one connected surface. The large craft has a second, disconnected 114-triangle piece about 12.1 m long. Its 94.8 m span exceeds its length, so scaling by the largest dimension would undersize its hull.

**Sources and method.** [Prompt 26, part E](../../../plans/astra/26-rapid-laser-and-enemy-craft.md) and the [Tripo inventory](../../../../tools/tripo/made.json) identify e01–e05. The files came from `claude/tripo-inbox` at `cafd7274` under `tools/tripo/relay/inbox/sd185enemies-af392653/`. Each scratch copy passed through [glTF Transform](../../../../tools/tripo/README.md#from-download-to-game) 4.5.1 `copy` and `dequantize`. The reference was `Assets/SpaceDragon/Dogfight/Imported/drone.glb` at the [Dogfight spawn scale](../../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/DogfightCombat.cs) of 3×.

Unity 6000.6.7f1 on the Lenovo rendered 24 orthographic views at 1200 × 800 using D3D11, glTFast and the same three lights in an unsaved scene. glTFast maps +X to −X. A +90° yaw on the candidates and 180° on the drone aligned all six noses with Unity +Z. Geometry measurements came from transformed vertices. In-flight readability, collision fit and player performance remain untested for these candidates.
