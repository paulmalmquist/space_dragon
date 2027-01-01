# Today's family figures as turnaround sheets

**December 28, 2026 · SD-176 · for [the characters plan](../../plans/CHARACTERS_PLAN.md).** The game's five people as they stand on `build/together` (9b0229c), rendered outside Unity so they can be compared side by side and, later, against the new figures in the same views.

**How:** [`tools/story/turnaround.py`](../../../tools/story/turnaround.py), Blender 4.3 (`bpy`) in the cloud, Cycles CPU, 48 samples, orthographic camera at 0.95 m, the same scale for all five, rest pose. Left to right: Paul, Maria, Luke, Lyla, Luna. Each figure is turned in place; "left" means the figure's left side faces the camera.

**What these are not:** a Unity player view. The game's own shaders, light and suit glow differ. Nothing here is a likeness; every face is a Rocketbox stock face ([NOTICE](../../../unity/SpaceDragon/StoryData/NOTICE.md)). The screenshot judge was not run on these.

## Night clothes

![Night clothes, five views](clothes-sheet.jpg)

Single views: [front](clothes-front.jpg) · [three-quarter](clothes-three-quarter.jpg) · [left](clothes-left.jpg) · [back](clothes-back.jpg) · [right](clothes-right.jpg)

## Suits

![Suits, five views](suit-sheet.jpg)

Single views: [front](suit-front.jpg) · [three-quarter](suit-three-quarter.jpg) · [left](suit-left.jpg) · [back](suit-back.jpg) · [right](suit-right.jpg)

## What the sheets show

- **Lyla and Luna are the same figure:** same body, same face, same ponytail, 0.90 m tall. Only the pajamas and suit colour differ.
- **Stock faces and solid hair** on everyone. Up close the hair reads as one shell.
- **The suits already read well** as silhouettes from all five sides: Paul's dark plates with red light, Maria's purple, Luke's blue and gold, the twins' small suits. They sit on the stock bodies, so they will need re-growing on new bodies.
- **Heights** as built: Paul 1.81 m, Maria 1.71 m, Luke 1.24 m, the twins 0.90 m. To be checked against measured heights from the [shot list](../../plans/CHARACTER_PHOTO_SHOT_LIST.md).
- **Triangle counts** (from the files): bodies and heads 6,608 to 7,506; suits 37,041 to 68,824.

## Measured

| Check | Result |
| --- | --- |
| Figures read from `StoryData/*.sdm` and `*.suit` | 4 bodies, 5 suits; Lyla has no body of her own |
| Views rendered | 10 of 10 (5 views × 2 looks) |
| Screenshot judge | NOT RUN |
| Unity player | NOT TESTED |
