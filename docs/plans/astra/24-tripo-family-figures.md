# Prompt 24: the Tripo family figures, on the Lenovo

**Tracking:** SD-176, [characters plan](../CHARACTERS_PLAN.md) · written December 28, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/24-tripo-family-figures.md on build/together and do it.`

Paul, December 28: "Use my Tripo to do the characters". The cloud made Paul, Maria, Luke, Luna and Lyla in his Tripo Studio account from written descriptions, rigged them with Mixamo bone names, and brought them in as `assets/game/characters/tripo-v1/` ([receipt](../../reports/2026-12-28-tripo-family/README.md)). No family photo was used, so none is a likeness. The family is on the protected list: **nothing here replaces anyone in a scene.** This prompt only imports them, checks they move, and films them beside today's figures so Paul can see them.

## First, check where you are

If this isn't Windows with Unity 6000.6.7f1, say so in one line and stop. Run after prompt 23. Branch: `quality/tripo-family` from `origin/build/together`.

## What's there

- `assets/game/characters/tripo-v1/<name>.fbx` (for Unity), `<name>.gltf` + `.bin` (for the cloud tools), `textures/<name>_basecolor.jpg`, `_normal.jpg`, `_rm.jpg` (roughness in green, metal in blue, glTF style). About 60,000 triangles, 65 bones, real heights (Paul 1.81 m, Maria 1.71 m, Luke 1.24 m, the twins 0.95 m), facing +Z, feet at the origin.
- `characters-unity.json`: `"enabled": false`. Leave it false.
- **No face shapes.** Tripo's rig has no mouth shapes or blinks, so these figures can't talk or blink. Don't put them where chapter one's faces talk.

## A · Import

1. Copy the folder to `Assets/SpaceDragon/Characters/TripoV1/` (keep `textures/` beside the FBX files).
2. Each FBX: Rig → Animation Type **Humanoid**, Avatar from this model. If the automatic mapping misses a bone, map it by hand from the `mixamorig:` names and say which. Materials: URP Lit, base and normal from the textures; roughness from `_rm` green channel (make a smoothness map = 1 − green, alpha in a copy of the base map) or a flat 0.45 smoothness if that takes more than ten minutes.
3. Record for each: Avatar valid yes or no, any bone mapped by hand, the T-pose "Enforce T-Pose" result, and triangle count as Unity reports it.

## B · Do they move?

1. Make `Assets/SpaceDragon/Characters/TripoV1/Review.unity`: a grey floor, today's daylight, the five Tripo figures in a row 1 m apart, today's five (from the Story's people) in a second row behind, same order: Paul, Maria, Luke, Lyla, Luna.
2. Give each Tripo figure an Animator with any Humanoid idle and walk already in the project (the playground hero's clips, or a Mixamo-style clip already imported). Play idle, then walk in place.
3. Look for: hands and feet where they should be, no knee or elbow folding backwards, no skin tearing at shoulders, hips or the twins' short necks, hair moving with the head, feet on the floor. Note any figure that fails and how.

## C · Film and pictures

- Pictures from the front, three-quarter, side and back, at chest height, of both rows (the same views as the [cloud turnarounds](../../reports/2026-12-28-tripo-family/README.md)).
- A 20-second clip of all ten idling, then the Tripo row walking, with the [clip tool](../../../tools/clip/README.md).
- Frame time with all ten on screen, 1366 × 768, against the same scene with only today's five.

## Save as you go

Push to `lenovo/results` under `docs/reports/2026-12-28-tripo-family/`: the import notes, the pictures, the clip and frame times. Don't commit the scene to `build/together` unless every Unity test still passes; it's a review scene, not part of the game.

## Then stop

Tell the channel in under 100 words: which figures imported and moved cleanly, which didn't and why, and the frame time. Don't switch anything on and don't ask Paul to approve anything.
