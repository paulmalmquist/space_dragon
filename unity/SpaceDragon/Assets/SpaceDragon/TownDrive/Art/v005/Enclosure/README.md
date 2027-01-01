# Filmed distant broadleaf layers — SD-088

These two 1024×512 RGBA cards contain only edited crown pixels from the owner's
`IMG_5754.MOV` at 14.5 seconds. The inspected 14.0-second alternative was rejected
for excessive motion blur. Crops, extraction hashes, masks, authored composite
placements, output hashes and the recipe hash are in `provenance.json`.

Regenerate locally from the supplied movie:

```powershell
python tools/art/prepare-town-drive-slice-foliage.py --video <local-IMG_5754.MOV>
python tools/art/prepare-town-drive-slice-foliage.py --verify
```

The recipe uses FFmpeg, Pillow and NumPy. No external generator or cloud upload
is involved. It writes full source frames and its preview only under ignored
`artifacts/unity-town-drive-slice-v005/foliage-source/`; those are not game assets.
SD-052 and the SD-088 owner instruction permit the small runtime derivatives.
The images contain no people, license plates, cars, house fronts, signs or cabin
pieces: the input crops stop above those regions. This is owner-supplied footage,
not a third-party CC0 source.

Use as distant background layers behind three-dimensional canopy and houses:

- Clamp UVs; retain mipmaps and the transparent gutter. Suggested alpha-cutoff is
  0.42. Use double-sided cutout rather than alpha blending or opaque rectangles.
- Prefer fog-aware unlit shading or restrained ambient lighting. Photographic
  pixels already contain light/shade; strong relighting can make them too dark.
- Do not cast planar card shadows. Hide lower edges behind actual planting or
  buildings, and hand-place/rotate each card in the relevant span data.
- These are intentionally edited/composited crown layers, not surveyed panoramas
  or close-range trees. The two layouts share source foliage. Source optical
  softness and some wet-glass artifacts remain; judge the actual game view.

No card placement, runtime material, scene change or performance claim is supplied
by the texture files themselves. The parent slice's receipt owns those checks.
