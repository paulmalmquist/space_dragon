# Wing symmetry check (SD-185)

Paul, December 28: "the left burner on the dragon is asymmetrical with the one on the right."

**Cause:** the Oscar rig is an exact mirror at rest (62 of 62 `.l`/`.r` bone pairs), but its Flight, Glide and Boost clips pose the two wings differently. The spacecraft dragon holds a fixed pose blended from those clips, and the burners (`WingPropulsion`) hang from the wingtip sockets, so the right one sat about 0.6 m (model scale, about 2.2 m in the game) off the mirror of the left, turned 12° to 52°.

**Fix:** `WingMirror` (in `Runtime/Dogfight`) copies the right wing chain's pose onto the left, mirrored, after each clip pose. `-wingMirror left` uses the left wing instead; `-wingMirror off` shows the clips as authored. The Dogfight snapshot reports `burnerMirrorGap` (metres, under 0.02 when they match) and `mirroredWingBones` (22).

```sh
git lfs pull --include="unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/dragon-oscar-v001.glb"
python3 tools/dragon_wing_symmetry/check.py          # exit 1 if a rest pair drifts or the fix stops holding
```

It runs inside `python3 -m unittest discover -s tests` too, and skips when the model is only an LFS pointer.
