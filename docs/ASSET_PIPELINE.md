# Blender to browser

**SD-195 · December 30, 2026** — [VERANDA](reports/2026-12-30-veranda.md) uses selected URP exterior models, hydrant and matching surface maps from the owned American Suburb Top-Down Pack (Unity Asset Store 395606). Preserve the licensed downloads outside Git. The local converter in `tools/town` produces an ignored `StreamingAssets/TownDriveLocal/suburb.bin` for private Windows use. Paul permits public game use. Follow the [updated decision](decisions/2026-12-29-town-drive-scenery.md) for embedding licensed models. Keep standalone vendor files out of public source. The [DEW](reports/2026-12-30-dew.md) turf maps are generated from scratch by `tools/unity/town-lawn`. [GRADE](reports/2026-12-30-grade.md) updates the SDT1 asset in place. Use this same file to bake both Story ground pages on the SD-194 branch. Keep the baked pages local.

**Improving assets automatically — SD-151, PROPOSED:** [the asset night shift](plans/ASSET_NIGHT_SHIFT.md) finds, makes, checks, swaps in and undoes models without a review by Paul. The [asset workshop](../tools/asset-workshop/README.md) rebuilds and photographs them on GitHub's computers (SD-152). This page still governs where files live, how they're exported and what records they need.

**Current SD-086 spacecraft adapter — IMPLEMENTED / VERIFIED for named local checks:** `oscar-spacecraft-v002` keeps **v009 Blender and the original body/addon GLBs unchanged**, holding the authored Glide pose and adding reversible metallic wing materials, named wing engines/laser sockets and charged-effect presentation at runtime. No new baked spacecraft GLB is claimed. NASA/GSFC/GEBCO [planet derivatives and attribution](../assets/source/environments/near-orbit-nasa-v001/README.md) remain separate from dragon source; source imagery is not a canonical planet or navigable terrain. Final **103 Unity tests**, build, **11/11 Chrome cases per backend** and AI neutral/gameplay review are in the [receipt/gallery](reports/2026-11-01-dragon-spacecraft-pass.md), with short ~59.70/59.41 fps samples. Preserve original credits/clips/full weights and prior player rollback. WebGPU texture telemetry underreports; WebGL2's 163.22 MiB is Unity allocation, not VRAM. Human quality/release and nonvolumetric scenery/fire remain open.

**SD-086 mechanical/near-orbit polish — IMPLEMENTED / VERIFIED for named Lenovo/Chrome checks:** the recoverable v009 Oscar source and mechanical-v004 armor now run with refined planet surface/cloud shading and cleaner HUD in `oscar-orbit-v004`. Final 86 Unity tests, setup/Web build and 11/11 cases on each Chrome WebGPU/WebGL2 path pass; short 1366×768 samples are **58.7 / 48.6 fps**. AI agents compared matched source/player views and six HUD captures; human art/sound/comfort and release approval remain **NOT REVIEWED / NOT APPROVED**. Material/color differences, partly occluded armor and stylized planetary scenery remain. [Final receipt/gallery](reports/2026-11-01-oscar-presentation-polish.md) preserves the original source, full weights, gameplay/saves and earlier failures; no deployment.

**Selected dragon source — SD-086:** the owner selected [Oscar Creativo's supplied model](decisions/2026-11-01-oscar-dragon-baseline.md). Its recoverable source, full-weight preparation, corrected GLB and additive intake pass their named checks. Full-weight Unity readback and complete sampled pose/setup checks now pass; the first uncompressed Web candidate built but failed Chrome startup OOM. The BC7 revision now passes Editor setup, 86 tests and Web build at the same candidate dimensions/mips; actual Chrome passes all 11 gameplay cases on WebGPU and WebGL2. The root AI agent compared all six matched neutral screenshots (not human review): shapes/rest pose align, while Unity is lighter/shinier and chest colors differ. This verifies the bounded baseline integration; complete material parity, total driver memory and owner quality/release approval remain open. Keep the original package and v007/v005 rollback. [Source attribution/provenance](../assets/source/dragons/oscar-creativo/README.md) must accompany derivative assets, including actual modification notes. The additive `tools/verify-oscar-dragon.mjs` and `tools/unity/prepare-oscar-dragon.mjs` derive the candidate contract and Editor-only full-weight skin/pose sidecar from actual GLB bytes and export receipts; the first four-influence reduction failed its deformation gate, so the replacement retains all original influences; they do not select a scene, rewrite earlier receipts or establish appearance/performance.

**Oscar generated dependency policy:** keep the tracked Dogfight scene together with its referenced `Generated/OscarFullWeights/` and `Generated/OscarBC7/` assets, `.meta` files and BC7 texture `.asset.json` receipts. Those generated `.asset` payloads use exact-byte Git LFS rules. Setup can regenerate and rewrite the scene, but missing metas yield new GUIDs; file names alone do not preserve scene references. The [v012 evidence](reports/2026-11-01-oscar-dragon-baseline.md) separates 79,344,624 bytes of BC7 payload from serialized size and unmeasured player allocation.

The first asset milestone is one reviewed model that loads correctly in the actual browser scene. A polished pod or dragon component is a useful candidate; a Lyla pilot character remains the existing character-handoff proposal. This setup does not claim that any final model or rig exists.

For external Seele deliveries, start at [seeles-assets](../seeles-assets/README.md). Its intake procedure preserves raw downloads, evaluates importing versus refactoring around a better environment, and then uses the source/export destinations below. Babylon is the current runtime; an evidence-backed runtime change must update this pipeline and the architecture together.

## Work locations

Use the [asset checklist](../ASSET_CHECKLIST.md) to connect source clips, ideas and existing studies to review decisions and playable revisions. The first groups cover the house and neighborhood. For campaign work, show the candidate in the target Unity player and retain the previous working revision.

**Cinematic video — SD-076:** use [Google Vids with manual exports](decisions/2026-10-31-google-vids-manual-exports.md). Preserve each delivered original under a versioned `assets/source/local/cinematics/` folder; inspect/hash it locally and create separate reviewed runtime derivatives under `assets/game/local/cinematics/`. Promote only selected derivatives to the target Unity build after playback/handoff checks. Runway is parked; neither provider automation nor a new exported clip is claimed. Existing Blender source/video receipts retain their original provenance.

Seele also supplies prototype games, starting with dragon dogfighting. [The prototype integration plan](engineering/PROTOTYPE_INTEGRATION.md) and [Seele intake](../seeles-assets/README.md) extend this asset process to source code, controls and mechanics. Keep raw deliveries separate, choose a bounded migration after inspection, and promote reviewed assets through the same source/export/runtime boundaries below.

The existing local `assets/reference/seele/` delivery path is ignored as raw intake, alongside the canonical `seeles-assets/incoming/` drop folder. Preserve files in place while delivery/inspection is ongoing; source references do not become runtime assets or committed dependencies merely by being in the workspace.

Use [assets/source/](../assets/source/README.md) for editable sources, [assets/game/](../assets/game/README.md) for exports, and [assets/reference/](../assets/README.md) for references. New unpublished media starts in the ignored `local/` subfolders described there. These paths replace the uncreated `art/` layout proposed in the earlier Blender handoff. The existing family-photo directory and verification manifest stay where they are.

Store a short receipt beside each candidate: stable asset ID, source `.blend` version, reference IDs, author/license or publication decision, Blender/exporter versions, design-review status, export settings, validation result, and browser-review evidence. A receipt can begin as a few lines; agents maintain the technical details.

## Repeatable production loop

1. Review shape and scale in neutral light, using multiple views. Distinguish proposed design from approved design.
2. Save a versioned editable source before changing the scene. Work in meters with an explicit scale comparison. Keep export collections separate from reference boards, review lights, cameras, and unused experiments.
3. Name meshes, pivots, joints, and clips deliberately. Export only the intended collection to a fresh GLB. glTF uses its own coordinate conventions; review the exported orientation in the browser rather than adding an unexplained second axis conversion.
4. Inventory and validate the original export with the commands below. Resolve missing textures and unexpected extensions before optimizing.
5. Create a separate optimized candidate. Choose transformations for this asset's needs. Compare node names, hierarchy, clips, material appearance, file size, and load behavior before and after.
6. Review in the target runtime: Unity for forward production under [SD-072](decisions/2026-10-31-unity-channel-alignment.md), with the retained Babylon/Three scenes as references. Check scale, camera distances, materials, transparency, normals, shadows, animation transitions, interaction pivots, and assembly states. Save browser screenshots and measured results with the asset receipt.

Blender's exporter supports recognized glTF materials and animations rather than every Blender shader or simulation. Bake or re-create unsupported effects deliberately and compare the result. The [Blender glTF development manual](https://docs.blender.org/manual/en/dev/addons/scene_gltf2.html) describes current export behavior; inspect the installed Blender version's options during the first real export because development documentation can include newer features.

## Unity candidate imports

Editable masters and references keep the locations above. `unity/SpaceDragon/Assets/SpaceDragon/Imported/` holds selected game inputs and reproducible texture derivatives, not a second Blender master or a reference-media archive. Do not place private references, source photographs or editable `.blend` files under Unity `Assets/`.

The First Contact candidate copies the original pod v002 GLB and existing CC0 surface/HDR inputs through `node tools/unity/prepare-assets.mjs`. Its `Imported/asset-receipt.json` records provenance, hashes and transformations. A checkout with those prepared inputs uses `--verify` without needing ignored local source folders; pull Git LFS objects before verification. The Editor generator preserves required pod nodes, triangle count and the exported clip, and explicitly corrects the unsupported emissive-strength extension from the source GLB. Generated scene/materials live in `Assets/SpaceDragon/Generated/`; local player builds live in ignored `Builds/`.

Use the [Unity project commands](../unity/SpaceDragon/README.md) and [actual comparison receipt](reports/2026-10-31-unity-production-candidate.md). Import success, browser validation, human art review and release approval remain separate. New dragon imports must follow the [Unity dragon handoff](engineering/UNITY_DOGFIGHT_HANDOFF.md) rather than inheriting the pod's verification.

## Commands

From the repository root, with project dependencies installed:

```powershell
node tools/asset-inspect.mjs assets/game/local/props/pod/pod-v001.glb
npx --no-install gltf-transform inspect assets/game/local/props/pod/pod-v001.glb
npx --no-install gltf-transform validate assets/game/local/props/pod/pod-v001.glb
```

`asset-inspect.mjs` prints file size, SHA-256, declared nodes/components, mesh definitions, materials, textures, clips, and required extensions. It rejects malformed GLB headers and chunks and never rewrites the input. It is a structural inventory, not a full glTF validator or renderer. Reported triangle counts describe mesh definitions, so instancing can produce a different rendering workload.

glTF Transform's [CLI reference](https://gltf-transform.dev/cli) describes `inspect` and `validate`. A successful validation result establishes format conformance, not visual quality or a performance budget.

Texture compression can be evaluated later with glTF Transform and Khronos KTX tools:

```powershell
npx --no-install gltf-transform uastc --help
npx --no-install gltf-transform etc1s --help
```

Use fresh output filenames, preserve the original, and compare normal maps, roughness, alpha edges, faces, decals, and emissive details in the actual browser. [Khronos' artist guide](https://github.com/KhronosGroup/3D-Formats-Guidelines/blob/main/subpages/KTXArtistGuide_glTF-Transform.md) explains the quality and size tradeoffs. Test the required browser decoder path before accepting compressed assets.

## Dragon component contract

The family recovers separate parts of an existing dragon design. The asset hierarchy must support that story and its eventual assembly sequence. Suggested technical names reserve clear meaning without approving the final dragon design:

| Example node | Intended role |
| --- | --- |
| `dragon_root` | Entire assembled dragon transform. |
| `component_spine`, `component_wing_left`, `component_wing_right` | Independently recoverable or revealable sections, if adopted in the design. |
| `hinge_wing_left`, `hinge_wing_right` | Articulation pivots at reviewed attachment points. |
| `socket_component_<id>` | Attach/dock location with known orientation. |
| `cockpit_entry`, `seat_paul` | Runtime placement markers if the interior is in scope. |

Keep gameplay-relevant parts independently addressable and preserve transforms, names, sockets, and animation channels across optimization. Avoid indiscriminate mesh joining, flattening, pruning, or instance conversion. Explicitly compare required node IDs after every optimization. Module-to-location assignments, the final component count, dragon layout, and cockpit design remain open creative decisions.

## Quality and measurements

Use the [graphics and performance standards](engineering/GRAPHICS_AND_PERFORMANCE.md) for silhouette and LOD comparisons, trim reuse, texture channel bindings and lighting checks. Declare the actual shader and map layout in the receipt. The [window study](reports/2026-12-27-graphics-performance.md) shows how to check geometry and duplicated texture bytes separately.

Record file/download size, loaded geometry/material counts, texture dimensions, load duration, frame timing, and device/browser for a representative view. Define budgets after testing the first asset on named target devices. The current desktop's integrated GPU is useful for an early compatibility check, not proof of mobile performance or final AAA fidelity.

Keep original exported geometry and optimized candidates until the browser comparison passes. A passing format validator, screenshot, or successful file load alone is not a finished animation or performance milestone. No asset is deployed by this pipeline.


## Mechanical spacecraft game candidate — SD-049

**Current runtime pipeline — SD-060:** [the dragon contract](engineering/DRAGON_ASSET_CONTRACT.md) specifies metre scale, +Y up/-Z forward, preserved origin, measured talon contact, independent gameplay sphere, eight named attachments and blended Blender clips. `tools/export_dragon_flight.py` writes a new `Space Dragon Spacecraft-v004-flight.blend` and `flight-v003/dragon-flight-v003.glb` without rebaking or changing the approved geometry/skin/maps. `tools/verify-dragon-flight.mjs` checks byte preservation, nodes, sockets and clips; `tools/promote-dragon-flight.mjs` refuses differing version overwrites and updates the explicit runtime manifest. The active `FLIGHT_DRAGON` retains cinematic/red/organic rollback. [The receipt](reports/2026-10-30-dragon-asset-pipeline.md) records final export, actual renderer/animation checks, matching Blender/browser screenshots and measured optimization. Sources and reference images remain outside the game build.

**Later bounded redesign — SD-059:** [the cinematic benchmark](decisions/2026-10-30-cinematic-dragon-benchmark.md) authorizes new gunmetal/crimson head, neck and one-shoulder geometry/materials. It supersedes the all-red/no-redesign limit for that new candidate only. Preserve the blue source, red derivative and old runtime files; use separate original, upgrade and optimized-game collections in a new versioned source. Measure source/export and gameplay camera first; show primary-form views before detail; author UVs and glTF material channels with separate normal/AO, then inspect the actual game before extending the body. [New evidence](reports/2026-10-30-cinematic-dragon-benchmark.md) must identify its own artifacts and checks; the historical baseline below is not new-asset verification.

The local verified SD-059 candidate is now `dragon-cinematic-benchmark-v002.glb` (9,642,948 bytes, 81,991 triangles, two 1024-square baked data maps). Its receipt records the source/game versions, explicit tangent correction, separate AO, all 706 preserved component pivots, unchanged nine-bone rest/bind contract and actual game checks. `tools/review-dragon.mjs` creates reproducible original/candidate browser views and a local gallery. The short native sample and passing scoped checks do not close the broader Town route failure or grant human art/release approval.

The owner has explicitly authorized [local integration of Space Dragon Spacecraft v002](decisions/2026-10-30-mechanical-dragon-integration.md) without redesign. The [source-art receipt](reports/2026-10-30-mechanical-dragon.md) remains source-only evidence; the [integration receipt](reports/2026-10-30-mechanical-dragon-integration.md) owns export/browser results. Keep the v002 source and previous `dragon.glb` unchanged. Export a new versioned GLB through a separate optimized candidate, excluding hidden organic recovery meshes and the review studio. Compare all nine rig bones/rest transforms and required component names/pivots explicitly before promotion. The later [SD-050 red palette override](decisions/2026-10-30-red-mechanical-dragon.md) changes the game candidate to red/crimson finishes with retained orange emission; keep the supplied blue v002 source unchanged. The earlier organic treatment must not recolor the candidate. Actual muzzle placement, articulation, camera, material and runtime-cost checks are required. Local runtime integration does not grant deployment or final art approval.


For Town Drive, [SD-052](decisions/2026-10-30-town-drive-detail-override.md) removes the earlier privacy/publication restriction. The supplied video-derived layout, geometry and textures may be promoted into tracked runtime assets without another approval gate.


## Sound-bank pipeline — SD-056

Full sound banks live in ignored `assets/source/local/audio/<collection>/`; tracked catalogs, cue provenance and processing recipes live in [assets/source/audio/](../assets/source/audio/README.md). The five [Sonniss GDC 2026 banks](../assets/source/audio/sonniss-gdc-2026/README.md) are filed intact. Promote only selected edited cues to `public/assets/audio/<collection>/` with hashes in the runtime manifest. Preserve licenses and original names/bytes; never package the raw bank as a game asset. Audio load failure must fall back safely without replaying old events or changing game state. Human listening review is separate from decoding/hash checks.
