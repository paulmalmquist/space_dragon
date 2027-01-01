# SIDEWALK · private Windows review

Run the **original launcher in the staged local folder**, not from this repository. See [controls](Controls.txt) and the [receipt](../../docs/reports/SIDEWALK.md). Source only here. Keep the receipts with full paths, private inputs, media, caches and Windows assemblies outside all worktrees.

## Assemble

This is an opt-in Town Drive extension for the Lenovo's SKYLINE Windows Mono export at Unity 6000.6.7f1. It has no effect on a normal checkout's scenes, input or save system. The script expects that export's nine scenes, original assembly graph, generated kits and private VERANDA and GRADE streams. A clean Editor export from this sparse checkout is a different target.

Prepare a private directory outside Git with the following files.

| File | Local recipe |
| --- | --- |
| people/luke.bin and people/lyla.bin | [Character exporter](people/README.md) |
| motion/gaits.bin | [Captured movement](motion/README.md) |
| town/frontages.bin | [Six lots](town/README.md) |

Keep SKYLINE intact. With the player closed, from the root of the SIDEWALK branch, run `python -B tools/sidewalk/stage.py $private` with the absolute private directory. For compilation only, append `--check`. The script copies SKYLINE's Play directory once, rebuilds the single Town Drive runtime library with the bundled Roslyn compiler and writes only to the new copy. It resolves the scene bindings from PALMETTO a644fb24 and the van and shared-cast files from d6ac2b0d, alongside the VERANDA street and GRADE lawn source. Assertions guard the small staging-only integration points. The private compile/source.json records each input. Preserve a separate version of a completed review before restaging.

## Observe

With no other Unity running, use one graphical Windows player at a time in the private Play directory. Set `SD_TOWN_MAP=v001` and use `SpaceDragonStory.exe -townDrive -screen-fullscreen 0 -screen-width 1366 -screen-height 768 -sidewalk play`. Every mode uses CheckStore in memory. F opens a short-drive preview near the first bend. The initial walking authority is a separate pair controller and the van remains parked under its normal handbrake. Collision geometry, saved game data, route data and the stock pedestrian and vehicle simulations are unchanged. A player can move the review characters through scenery. There is no navigation or collision system for the pair.

For observation, replace play with the mode, append `-evidence ABSOLUTE_NEW_FOLDER -logFile ABSOLUTE_LOG` and close each run before starting the next. Use new private folders each time.

| Mode | Additional options | Contents |
| --- | --- | --- |
| views | -before for the first set | 15 stationary views, camera table, lot and obstacle lists |
| portraits | | Both children at 1.5 m, each with SKYLINE and SIDEWALK appearances |
| input | | Isolated Unity Input System keyboard events, assertions and screenshots |
| time | -before for the reference run | Real unscaled intervals over a minute, without image readback |
| steps | | Curb sequence, trace and one still per second |
| Luke, Lyla, Together, Drive | -film | 900 frames each at 30 Hz. Set SD_FFMPEG to the local FFmpeg executable. |

The matching test uses `python -B tools/sidewalk/check_review.py BEFORE AFTER TIMING_FOLDER ...`. Use `python -B tools/sidewalk/review.py MOVIE.mp4 ...` with NumPy and Pillow for paced local decoding and frame-change measurements. Inspect the three ten-second sample sheets per clip separately. One row covers one second. The private package script expects the folder names in the receipt and a review.txt from each decode. Before sharing any source change, check that no assets, images, videos, local logs or private location details are staged. No release authorization.
