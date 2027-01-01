# Private character exports

The local SIDEWALK player loads two SDC1 files in `StreamingAssets/TownDriveLocal`. Each contains a clothed rig, materials, two skinned mesh levels, facial morphs, sampled poses and sole calibration. The files, source scenes, converted assets and player media must remain on the Lenovo, outside Git. Do not run this export as a CI step.

## Sources

The inputs are the final Luke walk and the third Junior walk described in [the private fitting report on art/people-first](https://github.com/paulmalmquist/space_dragon/blob/4e44796a/docs/reports/2026-12-29-floorplan/portraits.md). The exporter checks both study hashes before opening them. The Daz texture library must still be installed locally. No photographs are used. `junior_swing.py` comes unchanged from `4e44796a:tools/asset-review/junior_swing.py`. We sample its damped ponytail motion at the original elastic. The export preserves the original scenes and excludes the studio, cameras, lights, courtyard, reference items and full-resolution groom.

The captured walk in the studies is CMU 08_03, adapted to the working proportions of the two child models. The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. See the fitting report for conversion and attribution. The separate `motion` folder handles the other movements and ground contact.

## Local reproduction

Use Blender 5.2.1 LTS, FFmpeg in PATH and Python with NumPy and SciPy. Supply a **fresh private directory** in `$out`. The exporter refuses to overwrite an existing stream. Run from the repo root.

```powershell
$walk = "$HOME/Downloads/Space Dragon Asset Review/Walk"
$blender = "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe"
$script = "tools/sidewalk/people/export_child.py"
& $blender -b --factory-startup --offline-mode --disable-autoexec --python-exit-code 1 -P $script -- "$walk/Luke/Luke.blend" "$out/luke.bin"
& $blender -b --factory-startup --offline-mode --disable-autoexec --python-exit-code 1 -P $script -- "$walk/Junior/Third walk/Junior.blend" "$out/lyla.bin"
python -B tools/sidewalk/people/check_child.py "$out/luke.bin" "$out/lyla.bin"
```

Use these verified outputs as the private `people` inputs for `stage.py`. The Unity loader builds a Humanoid Avatar in a calibrated T pose, then restores the original rest pose. The disabled Animator records the Avatar. Runtime skinning uses the captured transforms plus the interactive solver, preserving the measured ankle and toe behavior. One Unity unit is one metre. The root faces positive Z with Y up. Each gait cycle spans 62 sampled frames including two strides. The head, eyes and expressions follow independent clocks, which continue when stopped. The stream includes the original 54 tread vertices and toe weights of each near sneaker. The check reconstructs skinning, verifies that these weights and positions agree with the render mesh, then measures consecutive flat contacts on the original 186 walk samples. Interactive slide, quality and frame intervals require their own player run.

The loader tapers the low temple ribbons and blends the scalp edge before making mipmaps. Each child can look toward a nearby tree, flower bed or parked glass. The eyes begin turning 130 ms before the head. The bend of the hem and ponytail are limited approximations. There is no cloth simulation or strand collision solver. At a rendered height below the near threshold the second level simplifies the face, sleeves, shoes and groom and drops the separate lashes and blend shapes. The Unity LOD bias affects the switching distance. Likeness, outfits and release remain open for owner review.
