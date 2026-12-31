# Real-looking 3D assets that run on the Lenovo

**Tracking:** SD-198 · Lenovo [prompt 30](../plans/astra/30-real-assets-on-the-lenovo.md) (LOOKBOOK) · December 31, 2026

**Why this exists.** Paul, December 31: "I've paused all priorities until we can find legitimately real looking 3d assets that can work on my computer while we develop the game." He bought a town on the Unity Asset Store to use as reference ("Suburban town something"), and said of people: "I'm honestly struggling to find something that just looks like a photorealistic person" and then "No i think we can find a real one" (ready-made scanned people, not built from a photo).

## 1. Where the game stands

**The Lenovo has room to spare. The art is what looks fake.**

| Scene | Uncapped at 1280×720 (Dec 25, [Lenovo receipt](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-25-lenovo/README.md)) | Capped at 60 fps (later runs) |
| --- | --- | --- |
| Town Drive | 130 fps, p95 11.7 ms | p95 8.3 ms over 57,928 frames ([ECHO street review](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-echo-street-review/README.md)) |
| First Contact | 449 fps, p95 3.6 ms | |
| Luke's Playground / Arena | 266 / 310 fps | |
| The Hum (house) | | p95 8.3 ms, 9 frames over 33 ms in 60 s (LAGOON) |

Machine: Lenovo 82XM, Windows 11, Radeon integrated graphics (driver 31.0.21914.9003), Unity 6000.6.7f1. 1080p is 2.25 times the pixels of 720p, so Town Drive at 1080p is probably near 60 fps today. That is an estimate; prompt 30 measures it.

**Rendering is already in reasonable shape.** URP 17.6 with Forward+, SSAO, adaptive probe volumes, ACES grading, 2048 shadow maps with four cascades and 4× MSAA ([PhotorealLook](../../unity/SpaceDragon/Assets/SpaceDragon/Rendering/Editor/PhotorealLook.cs), `TownDriveURP.asset`). Lighting alone won't close the gap.

**Why the current scenes don't read as real** (from the METEOR road views and HOMECOMING stills on `lenovo/results`):

1. **Houses are code-made boxes.** Flat walls with painted-on windows, no recesses, eaves, gutters, trim, screens or wear. Real houses read through small depth and shadow at edges.
2. **Ground is one texture stretched wide.** Lawns look like felt: no colour variation, edging, bare patches, mulch beds or stains on driveways, and hard seams where surfaces meet.
3. **Too empty.** Wide gaps between houses with little in them. Real suburbs are full of clutter: hose reels, AC units, bins, planters, utility boxes, kerb weeds.
4. **Vegetation is thin and cardboard-like.** A few palms and trees at low detail, almost no shrubs at house foundations.
5. **Cars and street furniture are placeholders.** Low-poly shapes with plain colours.
6. **Inside the house**, the textures are decent but the furniture is simple and evenly lit.
7. **People** are 2015-era Rocketbox bodies and Tripo meshes with painted hair shells, and URP has no skin subsurface scattering, so skin looks like plastic ([characters plan](../plans/CHARACTERS_PLAN.md)).

The common cause is authored detail per square metre, not frame rate. Every item on the shortlist below adds detail that was made from real objects (photoscans), with level-of-detail versions so the integrated GPU only draws what it can resolve.

## 2. The Asset Store town

Paul's description fits several packs. These came up in a store search on December 31; none is confirmed until the Lenovo reads his My Assets list:

| Pack | Publisher | Price on Dec 31 | Notes from the store page |
| --- | --- | --- | --- |
| [Suburban City](https://assetstore.unity.com/packages/slug/56340) | Kumfu Studio | $9 | 252 MB; pipeline not stated |
| [Suburb Neighborhood House Pack (Modular)](https://assetstore.unity.com/packages/slug/72712) | Finward Studios | $48.95 (50% off $97.90) | 4.2 GB; Built-in, URP, HDRP |
| [American Suburban Neighborhood – Modular Houses, Interiors](https://assetstore.unity.com/packages/3d/environments/american-suburban-neighborhood-modular-houses-interiors-388854) | Enviable Game Studios | $29 | 676 MB; Built-in, URP, HDRP; Oct 2026 |
| [Suburban Houses Pack 1](https://assetstore.unity.com/packages/3d/environments/urban/suburban-houses-pack-1-343770) | Roman Stasyshyn | $20 | Built-in and URP; page has a "Created with AI" heading |

**Licence.** Asset Store packs are under the Standard Unity Asset Store EULA as "Extension Assets". It allows use in Paul's own projects but not handing out the source files. The `space_dragon` repo is public, so the town's files stay on the Lenovo, in a scratch project outside the repo (prompt 30, part B). Stills and measurements go in the repo.

## 3. Shortlist: places and props

| # | Source | Why it looks real | Lenovo cost | Money | Repo |
| --- | --- | --- | --- | --- | --- |
| 1 | **Quixel Megascans on Fab** | The largest library of photoscanned surfaces, props and plants, made for games: each 3D asset ships with LOD0 to LOD5, plants with billboard LODs. Epic made all of it free again in November 2026 ([CG Channel](https://cgchannel.com/2026/11/epic-has-made-megascans-free-again-for-good-this-time)). Fills the gaps Poly Haven can't: trees, hedges, kerbs, debris, decals | Low when the LODs are used: 2K textures, LOD3+ beyond 20 m | Free. Needs Paul's Epic account and his acceptance of Fab's terms | **Not in the repo.** The Epic content licence forbids passing the files on; keep them on the Lenovo like the town |
| 2 | **Poly Haven** (in use) | CC0 photoscanned textures, HDR skies and props with real wear | Props 3k to 90k triangles, fine with cull distances. Trees are not game-ready: `jacaranda_tree` is a 199 MB mesh | Free | Allowed (CC0). The slice fetches them instead, to keep the repo small |
| 3 | **The bought town** | Whatever it does well becomes the target (prompt 30 records texture sizes, triangles per house, LODs, lightmaps, shaders, decals) | Measured in part B | Already bought | Not in the repo (EULA) |
| 4 | Unity's free URP 3D Sample (Unity Hub template) | Unity's own example of URP lighting, decals and LODs done well | A reference to read, not art to ship | Free | Not needed |
| 5 | A paid house pack, for example Finward's modular suburb | Only if the bought town falls short | Unknown until measured | From $48.95 on sale | Not in the repo |

**Techniques that cost nothing**, in order of payoff for the Lenovo:

1. **Detail through LODs**: three to four levels per prop and house, cross-fade on (already on in `TownDriveURP`), small props culled at 1 to 2% of screen height.
2. **Decals and edge wear**: URP decal projector for driveway stains, kerb grime and wall streaks.
3. **Baked light**: adaptive probe volumes already work; bake ambient occlusion into large static surfaces too.
4. **Spatial-Temporal Post-processing (STP)**: render at 0.67 scale and upscale. It needs Shader Model 5 compute, which the Radeon has ([Unity docs](https://docs.unity3d.com/Manual/urp/stp/stp-upscaler.html)). It also cleans up hair and foliage edges.
5. **Texture budget**: 2K maximum on props, 1K beyond 30 m, mipmap streaming on.

## 4. Shortlist: people

Paul wants scanned, ready-made people. What a real-looking person needs in Unity: a scanned body and face, real hair (hair cards, not a painted shell), eyes with a wet highlight, and skin lit softly. URP has no subsurface scattering, so plain URP skin looks waxy close up; a scanned albedo with a good normal map and soft key light hides most of it.

| # | Source | What you get | Faces move in Unity? | Children? | Money | Repo |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | **[Renderpeople free rigged person](https://renderpeople.com/free-3d-people)** | One real scanned person, 10k to 15k triangles, 8K textures, rigged, Unity format, no registration | No face rig listed for Unity | No | Free | **Not in the repo.** Their terms allow games (section 4.1(b)) but forbid making the files available to others (4.3(b)) |
| 2 | **Renderpeople rigged bundles** (kids: Ethan, Emma, Liz, Tyler, ages 4 to 12 and 13 to 18; casual adults) | Four scanned people per bundle, same specs | Body only; face rig listed for 3ds Max, Maya and Cinema 4D, not Unity. Blinks and speech would need face shapes added | Yes | $199 per four (coordinator's reading of the store, Dec 31) | Not in the repo |
| 3 | Microsoft Rocketbox (in use) | 115 stock people, MIT, children included, 14 mouth shapes plus blinks | Yes | Yes | Free | Allowed |
| 4 | MetaHuman (Epic) | The best faces anywhere, free in any engine under $1M revenue | In Unreal; converting the face rig, strand hair and clothes to Unity is a project of its own | Adults only; children need workarounds ([Epic forum](https://forums.unrealengine.com/t/kid-metahuman-body/2446660)) | Free | Not in the repo |
| 5 | Character Creator 5 + Headshot 3 | Built from photos; Paul set this aside on December 31 | Yes | Yes | $329 | Not in the repo |

**Suggested path, for Paul to decide:** test the free Renderpeople person in the slice first (prompt 30, part D), next to the same light as the scanned props. If it reads as real on the Lenovo, Renderpeople covers background townspeople as they are. For the family, who talk, either add face shapes to Renderpeople heads or keep Rocketbox faces for dialogue close-ups. Purchases are Paul's call.

## 5. The test slice

[`RealSlice`](../../unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Editor/RealSliceProject.cs) is one Florida front yard and street edge: lawn, mulch beds, driveway, sidewalk, kerb, road, a stucco house with a barrel-tile roof, and 20 Poly Haven photoscans (three shrub types, weeds, rocks, AC unit, propane tank, bins, hose reel, security light, hydrant, utility box, street lamp, manhole, a covered car, porch table and planters). It uses Town Drive's own pipeline with the full photoreal look, so the only difference from Town Drive is the art.

- **Off by default.** Its two assemblies compile only with the `SD_REAL_SLICE` symbol, its scene and fetched files are git-ignored, it isn't in build settings, and nothing in the game references it.
- **Fetch:** `python tools/real-slice/fetch.py` (143 files, 132 MB, MD5-checked against Poly Haven's API; [manifest](../../tools/real-slice/manifest.json)). Checked from the cloud on December 31.
- **Measure:** [`RealSliceBench`](../../unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Runtime/RealSliceBench.cs) walks the camera along the sidewalk and up the driveway, uncapped, at 1080p, 1080p with STP at 0.67 scale, and 720p. It writes frame times, triangle and texture totals, and three stills per pass. The same single file measures the bought town in its scratch project.
- **People:** any rigged person placed in `RealSlice/Imported/People/` stands on the front walk.

**Not tested in the cloud:** the C# has not been compiled (only the Lenovo has Unity), nothing has been rendered, and every frame time above is from earlier receipts.
