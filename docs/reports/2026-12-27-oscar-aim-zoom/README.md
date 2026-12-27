# APERTURE · Oscar aim zoom

## IMPLEMENTED

Hold the usual mouse or controller zoom. The chase camera eases back along its sightline as the lens narrows to 40°. This gives Oscar more room at the bottom of the frame without shifting the centered sightline. Releasing zoom eases back into the speed-based chase lens. Reduced Motion keeps zoom and eases out the extra camera travel. Zoom yields to the repair selector and recovery views.

`EnableSmoothAimZoom` in [DogfightTuning.asset](../../../unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Generated/DogfightTuning.asset) is on. Switch it off to restore the previous chase lens and position. The change uses the original Oscar model, rig and flight path.

## VERIFIED outside Unity

The new projection and acceleration checks failed on `ef6819f`. The integration keeps the concurrent cloud receipts and BEACON's recording and build-note changes.

| Measure | Before | APERTURE |
| --- | ---: | ---: |
| Lowest projected ship center during either zoomed roll, measured up from the bottom | 1.0% | 18.5% |
| Peak lens acceleration on a press and release at 60 Hz | 8,425°/s² | 2,149°/s² |
| Peak lens acceleration on a press and release at 240 Hz | 34,870°/s² | 2,895°/s² |

All 377 managed Dogfight tests passed. The eight added cases also cover the centered sightline, uneven time steps, a quick re-press, Reduced Motion and rollback. The Dogfight reference compilation passed with zero warnings and errors. The WebGL and Windows assembly preflight and three production Three.js Dogfight checks passed on the topic branch.

## NOT TESTED

The managed projection measures Oscar's center. Unity still needs a current player capture to see the full silhouette and reticle near scenery, especially in a hard turn and when zoom crosses a roll or boost. Record the next matched take using the existing [Dogfight capture procedure](../../plans/astra/13-build-clip-on-the-lenovo.md). The shared flight path stays comparable across builds. There was no human REVIEWED result.
