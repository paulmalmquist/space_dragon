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
| 2b | **ActorCore actorSCAN** (Reallusion) | Photogrammetry-scanned people, 7k to 10k quads; six free with an account | Yes: 60 face shapes including ARKit | Not confirmed | Six free; others per character | Not in the repo (Reallusion EULA 2.1(B)) |
| 3 | Microsoft Rocketbox (in use) | 115 stock people, MIT, children included, 14 mouth shapes plus blinks | Yes | Yes | Free | Allowed |
| 4 | MetaHuman (Epic) | The best faces anywhere, free in any engine under $1M revenue | In Unreal; converting the face rig, strand hair and clothes to Unity is a project of its own | Adults only; children need workarounds ([Epic forum](https://forums.unrealengine.com/t/kid-metahuman-body/2446660)) | Free | Not in the repo |
| 5 | Daz Genesis 9 (see below) | Free starter figure; children through add-on shapes | Shapes export, prompt 32 checks | Yes | Interactive License per asset, roughly $750 to $1,250 for five (estimate) | Not in the repo |
| 6 | Character Creator 5 + Headshot 3 | Built from photos; Paul set this aside on December 31 | Yes | Yes | $329 | Not in the repo |

### Daz Genesis 9, through Blender or straight to Unity

Paul, December 31, sent [a tutorial](https://youtu.be/Z0ea1XBzIx0) ("That's how it works in blender"): Daz Genesis 9 people brought into Blender with the free Diffeomorphic add-on, then the skin fixed up. Read from the video's page and chapter list, not watched; its skin work targets Blender's Cycles renderer.

| Question | What we found | Effect for us |
| --- | --- | --- |
| Do faces move? | Genesis 9 carries expression and mouth shapes. They reach Unity as blend shapes when exported with the figure; Daz forum users report losing them on some export paths and getting them back through a Blender file with all shape keys | Likely better than Renderpeople, whose faces don't move in Unity. Prompt 32 checks which shapes survive |
| Children? | Yes, through child shape products for the same figure, for example HD Toddler Luna ($23.99) and The Kiddo Trio ($27.99) | One figure family for all five, so the motion clips and rig are shared |
| How heavy? | A Daz forum post puts the base figure around 50k (versus 32k for Genesis 8), plus about 10k for the mouth. Another reports over 40,000 polygons for hair alone in Unity; cutting it to 4,000 looked poor, and replies suggested hair cards | About 3 to 5 times a Renderpeople person before hair. Needs a lower detail version for anyone not in close-up |
| Does the Blender look survive? | No. The video's skin is Cycles shading; Unity URP gets the colour, normal and opacity maps, and the Daz FBX export leaves out roughness unless baked (forum) | The Unity look depends on our own skin, hair and eye setup, as for every route |
| Licence | Daz's licence article: a game using an asset's 3D data needs an **Interactive License** for each asset, solo projects included, and the files must stay embedded in the build | Never in the public repo. Every figure, skin, hair and outfit used in the game needs its own Interactive License |
| Cost | Genesis 9 starter bundle $0, its Interactive License $50 (store page). Each child shape product lists a $50 Interactive License on top of its price | **Rough estimate, not a quote:** about $150 to $250 per person once shape, skin, hair and clothes each carry a licence, so roughly $750 to $1,250 for five. Paul's call |
| Tools on the Lenovo | Daz Studio (free, needs a Daz account) with its free Daz to Unity Bridge; or Daz Studio, Blender and the Diffeomorphic add-on | Installs and the account are Paul's |

**Distance switching and people.** Paul, December 31: "We have an LOD dynamic render so only up close would we need the heavy detail." In the repo today, distance switching (Unity LOD groups) covers scenery, Town Drive props, the dragon, enemy hulls, the boarding suit shell and Relay Run plants. **It does not cover the family or the player's character**: nothing in `Runtime/Story`, `Runtime/Family` or `Playground/Runtime/PersonAvatar.cs` sets up LOD groups, so every person draws at full detail at any distance. Unity's LOD groups work with skinned meshes and hair, so adding it is ordinary work once a person has lighter versions. The deciding case stays the same either way: all five family members and the player close to the camera at once, which prompt 32 measures with full hair first.

**A fair free test** is possible with the starter figure in a local project, without shipping it: [prompt 32](../plans/astra/32-daz-person-on-the-lenovo.md). Whether a local test is allowed without the $50 Interactive License isn't stated in what we read; that is Paul's call before he runs it.

**Also checked December 31:** Humano3D sells retopologised people with 52 ARKit face shapes (from €40), but its licence says its people "cannot be used in games" without a custom licence ([licence](https://evermotion.org/files/licence/Humano_License.pdf)). TurboSquid's licence allows games, but not for models marked editorial, which covers most real-brand cars.

**ActorCore download, from a step-by-step guide** ([Envato Tuts+](https://photography.tutsplus.com/tutorials/how-to-make-talking-animation-actorcore-unity-free--cms-39653)): pick a free person on ActorCore's site, set the download target to Unity and tick Facial Blend Shapes. The guide lists only Unity, an ActorCore account and Reallusion's free Auto Setup for Unity as needs, not iClone or Character Creator. Auto Setup is GPL-2.0 and its README lists Unity 2019 to 2021, so prompt 33 sets URP materials by hand first. ActorCore's own FAQ page didn't load for us.

**Suggested path, for Paul to decide:** test the free Renderpeople person in the slice first (prompt 30, part D), next to the same light as the scanned props. If it reads as real on the Lenovo, Renderpeople covers background townspeople as they are. For the family, who talk, either add face shapes to Renderpeople heads or keep Rocketbox faces for dialogue close-ups. Purchases are Paul's call.

## 5. Picks by kind, December 31

Paul: "I just need you working on assets at this point." One short pick per kind, with where to see it, what it costs and how the Lenovo tests it.

![The 19 Poly Haven scans and 6 surfaces in the test yard](images/2026-12-31-real-slice-scans.jpg)

*Poly Haven's own previews of what the test yard uses (CC0). Looking at them changed the list: two "shrubs" were thin sprigs and the street lamp was a Victorian wall lantern, so they were swapped out. Poly Haven has no Florida street light, hedge or green lawn.*

| Kind | Pick | See it | Cost | Tested by |
| --- | --- | --- | --- | --- |
| **People, background** | Renderpeople rigged scans (casual adults; kids ages 4 to 12 and 13 to 18) | [Free sample page](https://renderpeople.com/free-3d-people) | Free sample; $199 per four | Prompt 30 D (free sample), then prompt 32's close-up six |
| **People, family who talk** | **ActorCore actorSCAN** (Reallusion): photogrammetry-scanned people, 7k to 10k quads, 60 face shapes including Apple's ARKit set, so faces can blink and talk. Six scanned people are free with an ActorCore account. Children not confirmed. Fallback: Daz Genesis 9 | [ActorCore's free six](https://actorcore.reallusion.com/campaigns/askNK/default.html), [character specs](https://reallusion.com/content/characterspec) | ActorCore: six free, others priced per character (not shown on the pages read). Reallusion's licence allows games when the files are compiled into the game, never shared ([EULA](https://www.reallusion.com/Content/EULA/EULA.htm) 2.1(B)). Daz: starter $0, Interactive License $50 per asset, roughly $750 to $1,250 for five (estimate) | ActorCore: [prompt 33](../plans/astra/33-actorcore-people-on-the-lenovo.md) (Paul: "Yes, test them"; needs his ActorCore account). Daz: prompt 32 (needs Daz Studio) |
| **Houses** | The town Paul bought | His My Assets list | Already bought | Prompt 30 B |
| **Lawn, beds, hedges, trees** | Megascans plants and surfaces (game-ready LODs and billboards) | fab.com (blocked from this cloud) | Free since November 2026; needs Paul's Epic account and Fab terms | A later prompt once Paul has an Epic account |
| **Palms** | Raptor3's Washingtonia robusta scan (photogrammetry, 2.56 m, real scale), the palm on most Florida streets | [Listing](https://www.fab.com/listings/f6dae535-7ad8-412b-a39d-5bfec3ae6e8b) | Price not shown on the page we read; Blender file only | Same later prompt; needs a game version made |
| **Street props, yard clutter** | Poly Haven scans (in the test yard) | Picture above | Free, CC0 | Prompt 30 C |
| **Cars, traffic and parked** | 3D Disco's *Generic Passenger Cars With Interiors* on CGTrader: 9 unbranded cars, about 8,500 polygons each, 2K textures, five colours, royalty-free and marked game-ready, not editorial | [Minivan in the pack](https://cgtrader.com/3d-models/car/standard/generic-minivan-car-with-interior-lowpoly-3d-model) | $89 for nine, or $20 for the minivan alone | A later prompt: import beside the Tripo pickup, look at it, measure |
| **The family's white minivan, close up** | **No pick yet.** Detailed models of real minivans (for example a $35 Honda Odyssey on TurboSquid, 306,000 polygons with a full interior) are sold **editorial only**, which TurboSquid's licence says can't go in games. A generic minivan needs a more detailed unbranded model; LagzDesign's *Minivan V2* on Fab is unbranded with a simple interior, price not shown | [LagzDesign listing](https://www.fab.com/listings/a85a6250-0e03-4cf3-8f86-4c72770743c7) | Unknown | Open |

## 6. The test slice

[`RealSlice`](../../unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Editor/RealSliceProject.cs) is one Florida front yard and street edge: lawn, mulch beds, driveway, sidewalk, kerb, road, a stucco house with a barrel-tile roof, and 19 Poly Haven photoscans (fern, shrub and young money tree for the beds, weeds, rocks, AC unit, propane tank, bins, hose reel, security light, hydrant, utility box, manhole, a covered car, porch table and planters). It uses Town Drive's own pipeline with the full photoreal look, so the only difference from Town Drive is the art.

- **Off by default.** Its two assemblies compile only with the `SD_REAL_SLICE` symbol, its scene and fetched files are git-ignored, it isn't in build settings, and nothing in the game references it.
- **Fetch:** `python tools/real-slice/fetch.py` (141 files, 133 MB, MD5-checked against Poly Haven's API; [manifest](../../tools/real-slice/manifest.json)). Checked from the cloud on December 31.
- **Measure:** [`RealSliceBench`](../../unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Runtime/RealSliceBench.cs) walks the camera along the sidewalk and up the driveway, uncapped, at 1080p, 1080p with STP at 0.67 scale, and 720p. It writes frame times, triangle and texture totals, and three stills per pass. The same single file measures the bought town in its scratch project.
- **People:** any rigged person placed in `RealSlice/Imported/People/` stands on the front walk.

**Not tested in the cloud:** the C# has not been compiled (only the Lenovo has Unity), nothing has been rendered, and every frame time above is from earlier receipts.
