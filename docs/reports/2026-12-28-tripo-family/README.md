# The family's figures, made in Tripo

**December 28, 2026 · SD-176.** Paul: "Use my Tripo to do the characters". Five figures made in his Tripo Studio account from written descriptions, rigged, brought into the repo through the [relay](../../../tools/tripo/README.md#getting-files-out-of-tripo), and judged against today's figures in the [same turnaround views](../2026-12-28-character-turnarounds/README.md). Files: [`assets/game/characters/tripo-v1/`](../../../assets/game/characters/tripo-v1/PROVENANCE.json). **All off** ([`characters-unity.json`](../../../assets/game/characters/tripo-v1/characters-unity.json)); the family is protected, so nothing replaces anyone until Paul has seen them. Next: [Lenovo prompt 24](../../plans/astra/24-tripo-family-figures.md).

**Not a likeness.** No family photo was used. These are five people who fit the descriptions, the clothes of chapter one's night and the family's heights.

## Today beside Tripo

![Today's figures above, Tripo's below, front](compare-front.jpg)

![Today's figures above, Tripo's below, three-quarter](compare-three-quarter.jpg)

## All five views

![Tripo figures, five views](tripo-sheet.jpg)

Single views: [front](tripo-front.jpg) · [three-quarter](tripo-three-quarter.jpg) · [left](tripo-left.jpg) · [back](tripo-back.jpg) · [right](tripo-right.jpg)

## What it took

| Step | Result |
| --- | --- |
| First set ("photorealistic 3D game character of …") | Cartoon-like faces; Luke's model held two boys. [Front](first-try-front.jpg). Kept in Tripo, not in the repo |
| Second set ("a single …, one person only, realistic proportions like a real photographed person, … modern open-world video game, not a cartoon", negative "cartoon, Pixar style, stylized, two people …") | Realistic figures, one person each. [Wording](../../../tools/tripo/characters.json) |
| Rig | Biped, Mixamo bone names, 65 bones, all ten rigs succeeded |
| Relay | Three runs, 10 of 10 files arrived, 0 failed |
| Game files | [`tools/tripo/characters.py`](../../../tools/tripo/characters.py): faced forward (+Z in glTF and Unity), sized to Paul 1.81 m, Maria 1.71 m, Luke 1.24 m, the twins 0.95 m, glTF and FBX sharing one `textures/` folder |

Tripo work used: 10 models, 10 rigs, 10 exports (the plan's credits weren't readable from here).

## Measured

| | Paul | Maria | Luke | Luna | Lyla |
| --- | --- | --- | --- | --- | --- |
| Triangles | 59,472 | 58,852 | 59,614 | 58,380 | 57,296 |
| Today's body and head | 6,608 | 7,506 | 6,660 | 7,102 | (Luna's) |
| Bones | 65 | 65 | 65 | 65 | 65 |
| Face shapes (talk, blink) | 0 | 0 | 0 | 0 | 0 |
| Textures | 2K colour, normal, roughness and metal | | | | |
| Judge, 5 views ([scores](scores.json)) | 5 WINS | 5 WINS | 5 WINS | 3 WINS, 2 TIE | 3 TIE, 2 LOSES |

The judge ([`compare_characters.py`](../../../tools/tripo/compare_characters.py), the screenshot judge's lighting, shadow contact and texture on each figure's own column) scores pictures, not realism. Lyla's two side views lose on lighting (55.7 and 56.8 against 62.4 and 63.3): her pale yellow pajamas read darker in profile than today's.

## What they can't do yet

- **No face shapes.** Tripo's rig has no mouth shapes or blinks. Chapter one's people talk with 14 mouth shapes and blink, so these can't stand in there until faces are added (a face rig in Blender, or another tool).
- **Not in the Story format.** Chapter one reads its own people format built from Rocketbox, with Rocketbox bone names; these have Mixamo names. Unity's Humanoid import maps both, which is what prompt 24 uses.
- **Not seen moving.** No animation was played on them here. Prompt 24 checks idle and walk on the Lenovo.
- **No suits or helmets** on these bodies yet; `suit.py` grows suits on the Rocketbox bodies.

| Check | Result |
| --- | --- |
| Five figures, one person each, real heights | YES |
| Imported back in Blender 4.3 (glTF and FBX) | YES, 65 bones, textures found |
| Unity import, Humanoid avatar, animation | NOT TESTED (prompt 24) |
| Likeness, Paul's look review | NOT DONE |
