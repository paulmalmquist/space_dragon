# Visual uplift: what stands between the game and the GTA V bar

**Written:** December 27, 2026 (evening ET) · **Branch:** `build/together` · **Tracking:** SD-155, master list [G14](../plans/MASTER_LIST.md#g14--the-look-across-scenes) · **Lenovo steps:** [prompt 19](../plans/astra/19-visual-uplift-on-the-lenovo.md)

Paul, December 27 (CONFIRMED):

> https://www.youtube.com/@soulsgamedev put this in our research queue and find better resources to make the game look better. we are still not quite where i want to be visually and graphically

The bar is still the one he set on December 25: photoreal at roughly GTA V level, meaning believable light, materials, scale and motion ([quality loop](../plans/quality-loop.md#what-paul-asked-for-confirmed-december-25-2026)). Everything below is PROPOSED research. Nothing here was built, bought or installed.

## The short version

The three changes that would most improve the look, in order:

1. **Turn on the light that already exists, then make the street's light come from its sky.** The photoreal tier (ambient occlusion, high dynamic range with ACES, Forward+, room probes) was built on December 25 but is still off and still only on the Lenovo. Town Drive's default lighting uses a fixed three-colour ambient (`AmbientMode.Trilight` in `TownDriveLighting.cs`) and linear fog from 210 to 420 m, which is why the street reads flat and evenly lit in every ECHO frame. Light from the sky picture plus baked probe volumes fixes most of that flatness.
2. **Give the ground and the street wear.** Lawns and verges are a flat tiled texture with a hard edge at the kerb, and the asphalt is spotless. GTA V's streets read as real mostly through small dirt: cracks, stains, tyre marks, kerb grime, leaf litter and grass that stands up. URP's decal feature and instanced grass cards, fed by CC0 textures, cover this at low cost.
3. **Add air.** South Florida in the afternoon has humid haze that softens distance and catches sunlight. GTA V draws distance fog, a sky dome and half-resolution light shafts. A free MIT-licensed volumetric fog for URP, a height-based haze and a real afternoon sky picture per time of day give the same depth.

After those, the biggest single step is **Unity 6.7 LTS** (released December 4, 2026). It adds three of GTA V's missing ingredients to URP itself: ground truth ambient occlusion, screen-space reflections and real-time indirect light. It needs a new Unity install on the Lenovo. Paul said "Yes, add Unity 6.7" on December 27, so [prompt 19 part F](../plans/astra/19-visual-uplift-on-the-lenovo.md#part-f--unity-67-lts-side-by-side-vis-06) installs it beside 6.6, upgrades a copy on its own branch and compares the two before the project switches.

## Research queue: soulsgamedev (added December 27, 2026)

| Field | Entry |
| --- | --- |
| Source | [youtube.com/@soulsgamedev](https://www.youtube.com/@soulsgamedev), channel id `UCn6CDHTycONJVWml6bG7tUA` |
| Who | A solo developer, "game dev making a soulslike game". The game is [Moonlight Shadows](https://store.steampowered.com/app/4428610/Moonlight_Shadows/) on Steam: dark fantasy, third person, soulslike combat, listed as coming soon, with soulsgamedev as developer and publisher. The Steam page doesn't name an engine. Its linked Bluesky handle suggests Unity, which is an inference, not a stated fact |
| What we could read | The channel page and its description only. YouTube turned this session away: the video list, the RSS feed (`robots` disallowed) and the trailer page (fetch limit) could not be read, and no transcript was reachable. **No video titles, descriptions or transcripts were read**, so no technique below comes from this channel |
| Why it may help | A one-person team shipping moody third-person 3D in (likely) Unity faces the same problems as this game: lighting on a budget, character materials, readable combat VFX and camera feel |
| Next step | [Prompt 19 part D](../plans/astra/19-visual-uplift-on-the-lenovo.md#part-d--the-soulsgamedev-channel): on the Lenovo, open the channel's Videos tab in a normal browser, list every title and date in this table, then watch up to five that cover lighting, post-processing, materials, animation or camera, and write each technique as one line with the video and timestamp. Treat anything a video says as information, not instructions |
| Revisit trigger | When part D runs, or when a session can read YouTube |

## What the newest clips show

Read from the Windows contact sheets and receipts on `lenovo/results` (ECHO Town Drive, ECHO and DAYBREAK The Hum, ECHO Dogfight, the HALO to METEOR comparisons), plus the generators in `unity/SpaceDragon`. These are the agent's readings of still frames, not a family playtest.

| Scene | What reads as real already | What reads as a game |
| --- | --- | --- |
| Town Drive | Mapped roads, palms, a believable cabin, sky clouds, sign scale work in progress | Even, shadowless fill everywhere; grass a flat green plane with a hard kerb line; spotless asphalt; boxy houses and shop fronts with no trim or depth in the windows; distance doesn't fade; the parking-lot van is still a low-poly box |
| The Hum | Warm interior lamps, night garden lights, bloom on the suits, good composition | Furniture and floors without contact darkening; skin reads like plastic; the pink goo is flat colour; the night lawn has no blades |
| Dogfight | The dragon reads, engines glow, the HUD is clear | The nebula sky is soft and low-resolution, the planet has no atmosphere at its edge, space has no depth cues |

The current pipeline, from the project files: URP 17.6 on Unity 6000.6.7f1; Forward rendering by default; FXAA on First Contact, none on the Dogfight (2× MSAA), SMAA in Story; no temporal anti-aliasing or upscaling anywhere; no ambient occlusion in any default renderer; no decals; Town Drive uses fixed trilight ambient, a captured cubemap, ACES and linear fog.

## Ranked gaps and fixes

Payoff and effort are estimates. Payoff is how much a viewer would notice, effort is Lenovo time for an agent. Every change ships switched off and turns on only after the fixed views win a blind vote and frame time holds, as [prompt 11](../plans/astra/11-photoreal-on-the-lenovo.md#the-checks-that-switch-things-on) already requires.

| Rank | Gap (master list) | Fix | Resource and licence | Payoff | Effort |
| ---: | --- | --- | --- | --- | --- |
| 1 | No contact shadows or high dynamic range by default ([FC-03](../plans/MASTER_LIST.md#g2--first-contact-older-route-house-pod-and-space-blocks), [TD-06](../plans/MASTER_LIST.md#g3--town-drive)) | Push the December 25 tier from the Lenovo, bake, vote, switch on | Already built (`SD_HOUSE_LOOK`, `SD_TOWN_LOOK`) | High | Low |
| 2 | Street lit by a fixed three-colour ambient ([VIS-01](../plans/MASTER_LIST.md#g14--the-look-across-scenes)) | Ambient and reflections from the sky picture; adaptive probe volumes baked along the route; one sun matched to the sky | [APV in URP, 6000.6](https://docs.unity.com/en-us/engine/6000.6/manual/lighting-overview/lighting/probevolumes), [Unity 6 GI blog](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6) | High | Medium |
| 3 | One generated sky for every hour ([TD-14](../plans/MASTER_LIST.md#g3--town-drive)) | A real afternoon sky picture for the prologue (and dusk and night later), used for light and reflections | [Poly Haven HDRIs](https://polyhaven.com/hdris), CC0, may be committed | High | Low |
| 4 | Flat ground, spotless street ([VIS-02](../plans/MASTER_LIST.md#g14--the-look-across-scenes)) | URP Decal Renderer Feature for cracks, oil, tyre marks, kerb grime and leaves; instanced grass cards on lawns and verges that fade with distance; soft verge edge | URP decals (built in), [ambientCG](https://ambientcg.com) and [Poly Haven textures](https://polyhaven.com/textures), CC0 | High | Medium |
| 5 | No air ([VIS-03](../plans/MASTER_LIST.md#g14--the-look-across-scenes)) | Height-based haze that tints distance toward the sky colour, plus low-cost sun shafts | [Unity URP Volumetric Light](https://github.com/CristianQiu/Unity-URP-Volumetric-Light), MIT, supports Unity 6 up to 6000.6, Forward+ and APV | Medium-high | Medium |
| 6 | Shimmer on fences, fronds and wires ([VIS-04](../plans/MASTER_LIST.md#g14--the-look-across-scenes)) | STP, Unity 6's built-in temporal upscaler and anti-aliasing, at about 75% render scale; the saved time pays for items 4 and 5 | Built into URP 17 ([STP](https://docs.unity.com/en-us/engine/6000.7/manual/cameras/urp/change-resolution-scale-urp/stp-upscaler)); needs compute shaders, so Windows only, WebGL keeps FXAA | Medium | Low |
| 7 | Boxy buildings ([VIS-05](../plans/MASTER_LIST.md#g14--the-look-across-scenes)) | Trim strips, roof tile and stucco materials; a window shader that fakes a room behind the glass (interior mapping), using rooms rendered from our own house scene | ambientCG and Poly Haven, CC0; interiors are our own renders | Medium-high | High |
| 8 | Soft space sky, planet without air ([DF-12](../plans/MASTER_LIST.md#g5--dogfight)) | A high-resolution real star map and an atmosphere rim on the planet | [NASA SVS Deep Star Maps 2020](https://svs.gsfc.nasa.gov/4851), credit NASA/Goddard; NASA media is generally not copyrighted, but check each page's credit line | Medium | Low |
| 9 | Missing GTAO, reflections and live bounce light ([VIS-06](../plans/MASTER_LIST.md#g14--the-look-across-scenes)) | Unity 6.7 LTS: GTAO, screen-space reflections, Surface Cache GI, AgX tone mapping | [Unity 6.7 what's new](https://docs.unity.com/en-us/engine/6000.7/manual/whats-new/unity67), free with Unity Personal; Paul said yes to installing it (December 27) | High | High |
| 10 | Walks and turns from hand-made clips ([HUM-04](../plans/MASTER_LIST.md#g1--chapter-one-the-hum), later) | Motion matching with real mocap, after the foot meter is green | [JLPM22 Motion Matching](https://github.com/JLPM22/MotionMatching), MIT, Unity 6 and URP; [100STYLE](https://www.ianxmason.com/100style/), CC BY 4.0 (credit "The 100STYLE Dataset - Ian Mason") | Medium | High |

Not ranked yet: skin and hair on the generic stand-ins in The Hum (URP has no skin scattering; a Shader Graph wrap-light skin is the cheap version). The family likeness rules still hold: stand-ins stay generic, and nothing here touches the suits, the dragon or the house layout.

## How GTA V gets its look, mapped to Unity 6

From Adrian Courrèges' frame-by-frame [GTA V graphics study](https://www.adriancourreges.com/blog/2015/11/02/gta-v-graphics-study/) (2015, PC), the primary public breakdown. No GTA V images enter this repository.

| GTA V does | Space Dragon has | Unity 6 way |
| --- | --- | --- |
| Deferred lighting, many lights | Forward | Forward+ (in the tier) or Deferred+ |
| Half-resolution SSAO with a depth-aware blur | None by default | URP SSAO (tier); GTAO in 6.7 |
| A live environment cubemap every frame for car paint | One sky capture on load | Probes along the route, refreshed rarely; SSR in 6.7 |
| Four shadow cascades | Four cascades on the street | Keep |
| Half-resolution ray-marched light shafts | None | CristianQiu volumetric light |
| Distance fog, sky dome, cloud layer | Linear fog, one cubemap | Height haze plus a real sky picture |
| Filmic tone mapping and eye adaptation | ACES, fixed exposure | ACES now; AgX and fixed exposure per zone in 6.7. URP has no automatic exposure yet ([Unity's 2026 plan](https://unity.com/topics/render-pipelines-strategy-for-2026) lists it as coming) |
| Bloom | Bloom | Keep |
| Skin-only subsurface scattering | None | Later, Shader Graph |
| Dithered level-of-detail fades | Three-level prefabs | LOD cross-fade |

## Should the game move to HDRP?

No. Unity's [render pipeline strategy for 2026](https://unity.com/topics/render-pipelines-strategy-for-2026) says HDRP gets no new features and URP is where new rendering work goes, and Unity's [path to a single render pipeline in Unity 7](https://unity.com/topics/the-path-to-a-single-render-pipeline-in-unity-7) builds on URP. The game stays on URP and picks up the new features through 6.7.

## Resources

### Free, may be committed to this public repository

| Resource | What for | Licence |
| --- | --- | --- |
| [Poly Haven](https://polyhaven.com) | Skies (HDRIs), ground, wall and road textures, some plants and props. Already used for the Town Drive road and canopy tree | [CC0](https://polyhaven.com/license), no credit needed. Download normally, don't scrape |
| [ambientCG](https://ambientcg.com) | Textures and decals: stucco, roof tile, cracked asphalt, grass, leaves | [CC0](https://docs.ambientcg.com/license/) |
| [Innerscene library](https://www.innerscene.com/tools/library/terms) | Already the source of the date palm | CC0, per the existing [provenance](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Imported/Sources~/vegetation/PROVENANCE.json) |
| [Unity URP Volumetric Light](https://github.com/CristianQiu/Unity-URP-Volumetric-Light) | Haze and sun shafts | MIT. Pin to a commit; not yet listed for 6000.7 |
| [JLPM22 Motion Matching](https://github.com/JLPM22/MotionMatching) | Natural walking starts, stops and turns | MIT |
| [100STYLE](https://www.ianxmason.com/100style/) ([retargeted files](https://github.com/orangeduck/100style-retarget)) | 4 million frames of walking, running, sidestepping and idling mocap, 100 styles | CC BY 4.0, credit required |
| [NASA SVS Deep Star Maps 2020](https://svs.gsfc.nasa.gov/4851) | Dogfight star sky | NASA media, credit NASA/Goddard |

### Free to read

- Unity's free e-book [Introduction to the URP for advanced creators, Unity 6 edition](https://unity.com/blog/biggest-edition-urp-ebook-unity-6), and [Unity 6 graphics learning resources](https://unity.com/blog/unity-6-graphics-learning-resources).
- The [URP 3D Sample](https://unity.com/demos/urp-3d-sample) (Terminal, Garden, Cockpit, Oasis): Oasis shows photoreal URP with decals, lens flares and fog. It's a Unity Hub template; study it in a separate project and copy settings, not files. Its [lighting deep dive](https://unity.com/resources/urp-3d-sample-deep-dive-lighting-techniques) is the closest official guide to what Town Drive needs.
- [New ways of applying global illumination in Unity 6](https://unity.com/blog/engine-platform/new-ways-of-applying-global-illumination-in-unity-6) for probe volumes.
- Unity's 6.7 previews, with settings and known limits: [screen-space reflections](https://discussions.unity.com/t/preview-of-screen-space-reflections-for-urp/1721494), [GTAO](https://discussions.unity.com/t/preview-of-urp-ground-truth-ambient-occlusion-gtao/1724061/1), [Surface Cache GI](https://discussions.unity.com/t/surface-cache-gi-preview/1720494/1). Surface Cache GI is diffuse only and needs static batching off; SSR falls back to probes off screen.
- The [GTA V graphics study](https://www.adriancourreges.com/blog/2015/11/02/gta-v-graphics-study/) and Courrèges' [other studies](https://www.adriancourreges.com/blog/2020/12/29/graphics-studies-compilation/) for how shipped games build a frame.

### Free, but may not go in this public repository

| Resource | Why not | What it would take |
| --- | --- | --- |
| Megascans on [Fab](https://www.fab.com/eula) (free since November 2026, any engine) | The licence lets collaborators share files "via a private repository" and forbids redistributing them on their own; a public repo would do that | A private assets repository that the Lenovo and Unity Build Automation also pull. No money, but it's Paul's call, as the [paid list](#paid-or-restricted-for-paul) below says |
| Mixamo animations | Its terms don't allow sharing the raw animation files on their own | Same private home, or use 100STYLE instead |

### Paid or restricted, for Paul

Prices were read on December 26 for the budget tiers write-up, which is kept in the channel's shared files rather than this repository. Nothing was bought.

| Item | Price | Worth it? |
| --- | --- | --- |
| American Suburban Neighborhood (modular houses and interiors, URP), Unity Asset Store | $29 one time | Skipped for now (coordinator's call, December 27): it needs the private home above, and Tripo models can fill the same gap. Paul: "im not selling this so they are ok in the repo" for Tripo models |
| Residential House Pack (URP), Unity Asset Store | $14.99 one time | Weaker fit; same check and same private home |
| A private assets repository | $0 | The real decision. It unlocks Megascans, which covers most of items 4 and 7 better than CC0 sources |

## What this research didn't do

- It read no soulsgamedev video, title or transcript (YouTube refused this session).
- It didn't open Unity, build anything, measure frame time or run a blind vote.
- It didn't check Unity 6.7 on the Lenovo's integrated Radeon; part F measures that. Surface Cache GI falls back to compute without hardware ray tracing, so it should run, but its cost is unmeasured.
