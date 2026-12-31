# SD-200 · Family model review and archive

December 30, 2026 · art/people-first · [Owner direction](../../decisions/2026-12-30-people-first.md) · [HORIZON](horizon.md) at 69983c00

## What Paul reviewed

HORIZON was the newest local combined Windows player at intake. It was an incremental SKYLINE package with four revised managed assemblies. Fifteen of the 18 original recordings came from HORIZON. The full Hum and the close-ups used the matching Silk actors and story. The aerial tour showed SKYLINE’s unchanged town. A composite of the latest selected components still included old art. An earlier tested Tripo cast used the same underlying people. No more realistic complete five-person set was found in the checked sources.

* **People**. The source meshes were made from written descriptions. The fitted family exports preserve the shared heads and visible eyes. Height and clothing choices do not demonstrate likeness. The boarding views used helmets. The privately held alternate armors are separate fused assets, not complete replacements.
* **Dragon**. Both retired environments used the old v003 flight model. The packaged Dogfight exterior instead uses Oscar Creativo v001 and the mechanical v004 armor. Both sets of buffers match the selected imports. The reduced Story projection is separate. Keep the source and numbered Blender backup. The backup is the one that matches the armor receipt.
* **Town**. The source audit found 23 purchased house substitutions on 83 estimated neighborhood lots. The 1,194 separately mapped Afternoon footprints use 551 Florida placements, 133 Tripo models and 510 facade placements. No American Suburb house substitutions were found in that separate set. These are placement data and inferences from fit rules, not a visual quality score. Inspect the whole road, intersections, vegetation, parking, shops and destinations against the purchased quality reference.
* **The Hum**. The 64 substituted distant homes leave 4,038 generic house slots. There are separate home assemblies. The checkouts do not all have the packaged town data. Preserve the package by hash. The shared takeoff is retired. Its replacement is open.

## Deliverables and evidence

The private review directory is locally named `Space Dragon Asset Review` in Downloads. The four separate GPT-6.3 Ultra chats handled everyday people, suits, places and flight. None has authority to approve use. There is no game or video in this directory.

| Check | Result |
| --- | --- |
| File and mesh provenance | PASS for inspection. Five clothed and five suited static GLBs plus ten independent detail studies. The original fitted models and materials remain available. No raw photo reference, animation or credential is part of these exports. |
| Detail study | Local surface work adds fine hair geometry, fitted eyebrow and eyelash meshes, a corneal clearcoat and regional material values. Limited mesh relaxation softens crown ridges and jaw edges. Displacements are capped at 5 mm. Keep these high-density studies outside Unity. They are static, without the original rig, speech or live shading. |
| Format and delivery | PASS. The Khronos glTF validator reported zero errors and zero warnings for all 20. The SHA-256 of each embedded copy matched the downloadable model. Local reports include `Checks.json`, the source manifests and the clothing and suit review notes. |
| Offline browser | PASS. Edge loaded every person in both outfits from local files. Checked full body, face, hand, lighting, angle, wireframe, selection and narrow width. A separate browser profile tested the study / original switch, a pending test note and export. No approvals entered. |
| Quality verdict | HOLD. Hair still has clumped silhouettes. Eyes can stare and skin detail is soft. Hands, high seals and repeated suit panels need work. Luke’s perceived age, all likenesses, suit fit and Lyla’s color remain open. No visual or publication approval. |
| Environment retirement | Removed Launch, Orbit and Relay scenes or generators, the v003 Unity import, associated setup and launch routes, the parent Arena shortcut and obsolete scene entries. The six remaining scene entries are FrontDoor, FirstContact, TownDrive, LukePlayground, LukeArena and Dogfight. Shared runtime types and historical browser assets remain for compatibility. |
| Administrative checks | PASS for syntax and source lists. PowerShell parsing, Node syntax, JSON, `git diff --check` and the absence of the old scenes in the combined generator were checked. No gameplay edits. The archived executable still has the old scenes. The new solo selector and Hum replacement are deferred by the owner hold. |
| Original archive | 617 HORIZON and 583 SKYLINE inventory entries verified. Removed just the two withdrawn HORIZON movies and their two posters. Saved the original index, checksums and notes. Reverified the 613 retained entries with historical labels. No binary player edits. |
| Source recovery | Local refs under `refs/archive/2026-12-30-horizon/` pin 95 branch and detached revisions covering 38 worktrees. The private recovery set covers 12 worktrees with changes, including 14 staged, 101 unstaged paths and 88 unique untracked sources. The index records omissions. Generated outputs, proprietary art and private data were left in place. This is local recovery, not an independent off-device backup. |
| Space | Removed two identical duplicate MP4s after matching both streams. Cleared numbered scratch frames and matching raw audio where covered by 15 completed capture sets. Checked frame counts and sound duration before removing scratch data. With the two retired clips and posters the removed data totaled 12,825,743,664 bytes. The new review files consume some of that space. |
| Gameplay, Unity, capture | NOT TESTED by direction. No game launch, game build, timing, motion capture, clip generation, Unity EditMode or gameplay test. The archived eight-route reporting and old expectations will need review when development resumes. |

## Reproduce the inspection

Use local Python with NumPy, SciPy and Pillow. The untracked local review folder contains the original fitted GLBs under Everyday and Suits. The following commands prepare only offline asset studies. Supply a local node_modules with three and rolldown. Keep paid resources, source models, likeness data and personal paths out of Git.

```text
python -B tools/asset-review/groom.py "<review folder>" --eyes
python -B tools/asset-review/prepare.py "<review folder>" --modules "<node_modules>"
```

The local viewer supports comparing the source with a study at the same camera preset and exporting notes tied to the SHA-256. Review each appearance independently. The inventory files under Places and Flight list dependencies and blockers. The next action is human inspection of the five people in both forms.
