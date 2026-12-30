# The Hum · Free animation candidates

December 29, 2026 · SD-194 · Unity Asset Library and Unity Asset Store

## Best first tests

| Pack | What the CLI returned | Best use and limitation |
| --- | --- | --- |
| [Everyday Motion Pack Free](https://assetstore.unity.com/packages/3d/animations/everyday-motion-pack-free-115067) | 04_Interaction has four FBXs for seated talking and shaking hands. 03_Emotion has two clips of seated laughter. | Start with the seated conversations for Paul and Maria. Mask to shoulders, chest and neck, then reapply the existing seat, gaze and prop constraints. The shake provides a useful example of approaching a hand. It cannot hold an adult and a child together through a bank. |
| [Casual Character Collection 3](https://assetstore.unity.com/packages/slug/399046) | Character_Facial_Animations includes nine clips covering neutral, anger, sadness, smiling, surprise and blinking. | Use as timing references. The blink has upper and lower lid tracks with a midpoint at 0.167 s and a return at 0.333 s. Try the longer release on a sleepy close-up. The smile selects mouth objects, so copying curves directly would miss the family’s blend shapes. |
| [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) | Conversation_5277e518 includes HumanM@Talk01.fbx. | Try as a standing conversation layer while the family studies the pod. Check shoulder width and signs of sliding feet. |
| [MC Sample by MoCap Central](https://assetstore.unity.com/packages/slug/291284) | Emotions has ten FBXs including excitement with separate start, loop and stop, sadness and frustration. | Test short body reactions when the suits come alive. No facial blend shape track was established by the listing. |
| [Item Pack Survival](https://assetstore.unity.com/packages/slug/131598) | ItemHolding includes ten clips with relaxed, raised and two-handed grips. | Test the wrist approach to the remote. Match the grip to the prop dimensions and check the thumb on the button. |
| [RPG Animations Pack FREE](https://assetstore.unity.com/packages/slug/288783) | Dialogue_4.anim and Dialogue_4.controller. | Secondary gesture candidate. Do not replace the story controller. Check the clip bindings in isolation. |

## What was inspected

The CLI reported free pricing at the time of the search. Used unity assetlibrary search with --price free, then narrowed to --asset-class animation and inspected the file lists with unity assetlibrary show. Local copies of the four 04_Interaction FBX files and nine facial clips were checked outside the project. The FBXs have Bip001 hand and finger bones, while the family uses Bip01. Check rest pose, proportions and bone axes during retargeting. The facial clips bind to separate lid, brow and mouth objects. None of these third-party files were added to the game, published or committed.

The footage in this pass uses the existing Tripo figures, custom facial weights and solved hand contacts. The search did not establish a compatible free skin shader that preserves this project's packed masks and eye-relative portrait chart. Search results for mouth and grip also returned animals and weapon textures. Those results were excluded.

## How to repeat

    unity assetlibrary search --price free --asset-class animation --limit 15 talking
    unity assetlibrary search --price free --asset-class animation --limit 15 "blink eyes"
    unity assetlibrary search --price free --asset-class animation --limit 15 "hand grab"
    unity assetlibrary search --price free --asset-class animation --limit 15 "emotions face"

Record each result's assetId and versionId for inspection. A free listing alone does not establish retargeting quality, compatibility with this Unity player or permission to distribute raw files.
