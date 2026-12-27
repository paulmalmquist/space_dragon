# Five candidates, zero changes in play

**SD-151 · December 24, 2026 · [Prompt 8](../../plans/astra/8-asset-night-shift.md), cloud part only**

Both independent readers passed 10/10 and preferred all five candidates in both orders. The same readers preferred the realism of an ornate Victorian sofa and rejected it for the modern room. The [slot list](../../../assets/game/night-shift/slots.json) is off, with every active, previous and fallback version at zero. Cost for assets and generation was $0.

## Pictures

Matched Blender 4.3.2 Cycles renders. On the left, reconstructions from the existing game code. On the right, the actual reopened near-level exports. Fixed camera, surroundings and lighting per pair. The rooms are offline sets. No player capture, protected imagery or live screen content appears here.

| Before | After |
| --- | --- |
| ![Original sofa](views/sofa/before.jpg) | ![Linen sofa](views/sofa/after.jpg) |
| **Sofa** | Soft creases follow the seams. Four short feet replace the slab. |
| ![Original TV and console](views/tv/before.jpg) | ![TV and console candidate](views/tv/after.jpg) |
| **TV and console** | A reflective panel sits above two oak boards and hollow pots. |
| ![Original computer](views/desk/before.jpg) | ![Desk and computer candidate](views/desk/after.jpg) |
| **Desk and computer** | Individual drawer fronts, brass handles, rounded keys and a glazed mug. |
| ![Original shelves](views/shelves/before.jpg) | ![Bookcase candidate](views/shelves/after.jpg) |
| **Shelves and books** | Paneled doors, book covers and bands along unlettered spines. |
| ![Original stock traffic SUV](views/traffic/before.jpg) | ![Stock traffic SUV candidate](views/traffic/after.jpg) |
| **Traffic SUV** | The windshield meets the hood. Lamps sit in the fascia. |

### Measured geometry and provenance

Each link in the first column opens the license card with author, source, changes, SHA-256 inventory, texture sizes and measurements. Each adjacent folder contains three separate glTF models, buffers and shared images.

| Slot | Near | Middle | Far | Plain light |
| --- | ---: | ---: | ---: | --- |
| [home.sofa](../../../assets/game/night-shift/v1/sofa/license.json) | 10,736 | 5,178 | 2,078 | [Before](views/sofa/before-neutral.jpg) · [After](views/sofa/after-neutral.jpg) |
| [home.tv](../../../assets/game/night-shift/v1/tv/license.json) | 6,300 | 3,210 | 1,610 | [Before](views/tv/before-neutral.jpg) · [After](views/tv/after-neutral.jpg) |
| [home.desk](../../../assets/game/night-shift/v1/desk/license.json) | 15,636 | 7,350 | 2,962 | [Before](views/desk/before-neutral.jpg) · [After](views/desk/after-neutral.jpg) |
| [home.shelves](../../../assets/game/night-shift/v1/shelves/license.json) | 7,636 | 3,832 | 2,244 | [Before](views/shelves/before-neutral.jpg) · [After](views/shelves/after-neutral.jpg) |
| [traffic.suv](../../../assets/game/night-shift/v1/traffic/license.json) | 9,888 | 5,132 | 2,928 | [Before](views/traffic/before-neutral.jpg) · [After](views/traffic/after-neutral.jpg) |

The [original sofa trial](../2026-12-24-sofa-trial/README.md) informed the sculpt. The final seat uses the project's existing rough linen scan, two 1536 px baked maps and the full occupied height. Furniture uses the existing oak scan. The SUV uses shaped surfaces and PBR materials. Its comparison follows the near SUV equations in [traffic-visuals.ts](../../../src/game/drive/traffic-visuals.ts) because the original GLB was an LFS pointer here. Mirror tessellation, end caps and lens radii are approximations. The [material registry](../../../public/assets/drive/materials/PROVENANCE.json) also credits the plaster and asphalt used for the sets.

## Evidence

**IMPLEMENTED** on `art/night-shift`, based on integration `d51f877` plus main `c18a665` at `9a6ab03`. The idea ledger merge retained 151 entries and main's next ID, SD-152. Work after that merge is confined to this receipt, the asset checklist, sources and exports, [offline tooling](../../../tools/night_shift/README.md), the [disconnected loader](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/NightShiftSlots.cs) and [EditMode cases](../../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/NightShiftSlotsTests.cs). No gameplay, scenes, existing bindings, story, source branches, scheduling or release changes.

**VERIFIED** in the Linux cloud workspace with Python 3.12, NumPy, Pillow and Blender 4.3.2. The [ballots](votes.json) bind the model label, exam source, briefs, cards and image digests. The two independent sessions saw anonymous pictures, then a second shuffled pass with left and right reversed. The four dated preference reconstructions cover the white van, textured rocks, near atmosphere and straight divider paint. Six controls cover blur, scale, missing support, repeated grooves, identical images and context. These are synthetic tests of the judge. The score measures agreement on those ten examples only.

| Command or challenge | Result |
| --- | --- |
| `python tools/night_shift/shift.py job all` | PASS · 5/5 candidate verdicts, all 15 exports reopened in Blender and independently checked from arrays. |
| `python tools/night_shift/shift.py job home.tv --make build` and the same command for `home.sofa` | PASS · each rebuilt the glTF, buffers, textures and four views byte for byte, then scored the qualified ballots. |
| `python tools/night_shift/test_shift.py -v` | PASS · 17 tests, each leaves the slot file and original model intact. |
| `python tools/night_shift/exam.py artifacts/night-shift/exam` | PASS · ten matched pairs, two independent builds gave the same files. |
| Local scan intake | PASS with a disposable local glTF in the trial cache format. No external model fetched. The generator refused a job. |
| Wrong style or upholstery | Both readers rejected the Victorian settee and the [reconstructed repeating ridges](../../../tools/night_shift/negatives.py). The first trial's exact failed mesh was unavailable. |
| 480,000 triangles, absent license, 120% scale, unreadable file | Each rejected on its own gate using disposable modified copies. |
| Holes, detached foot, missing buffer, protected target | Rejected. No fallback lookup for protected targets. Disabled or bad slots resolve to zero. |
| Scene too slow | Rejected **simulated** 25 ms after 23 ms and 33 ms at p95. Separate memory regression rejected. Hardware still pending. |
| Undo and off | A nonzero test list restored only the sofa, then globally disabled the TV while preserving its saved version. |
| Changed model, votes that flip, tie, changed image or asset | Held or kept the old version. No stale win reused. |

Three issues surfaced during finishing. Simplification tore the pillow corners, decimation separated the rear brake strips, and an orphaned sculpt changed mesh suffixes on a clean rebuild. The finisher now splits pillow corners before triangulation, retains the rear supports and releases unused sculpt data. The checks stayed in place.

No human playtest or art review took place. The work has no human **REVIEWED** status. **NOT TESTED** in Unity or on the Lenovo, including actual material appearance, full-room fit, driver bindings, signal interaction, asset fallback in a player, memory, frame times and unattended nights. The command-line reader adapter had a transport test only. Real judgments used independent agent sessions in this workspace. The support check uses bounding boxes and cannot establish surface contact everywhere. The stock SUV and shelves have many small parts. Batch by material and measure draw calls before enabling them. No approval for release.

The [base merge's Dogfight browser check](https://github.com/paulmalmquist/space_dragon/actions/runs/51674289137/job/159734000705) failed on checkpoint hint level before the asset changes. That issue is outside this art branch's scope.

## Undo

From the repository root, run `python tools/night_shift/shift.py undo home.sofa` to restore the previous sofa, or `python tools/night_shift/shift.py off` for all slots. Both are safe to repeat on the current zero list.

## Tracking updates

Keep SD-151 in progress. Record H02, H03 and the stock SUV as cloud candidates. After prompt 1 runs on the Lenovo, connect isolated renderers, collect the 17 matched player views and measured scene budgets, then watch the first night before enabling a schedule. The [handoff](../../../tools/night_shift/README.md#windows-handoff) keeps every scene unchanged until then. Leave story, order, inbox, roadmap, status and ledger ownership with their active writers.
