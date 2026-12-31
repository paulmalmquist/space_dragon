# Prompt 30: measure real-looking assets on the Lenovo

**Tracking:** SD-198 · written December 31, 2026 · the Lenovo, **Local** · start from `build/together` · run next; it needs no game build

**Paste:** `Read docs/plans/astra/30-real-assets-on-the-lenovo.md on build/together and do it.`

Paul, December 31: "I've paused all priorities until we can find legitimately real looking 3d assets that can work on my computer while we develop the game." He bought a town on the Unity Asset Store as the reference ("Suburban town something") and wants real, ready-made scanned people. This prompt measures three things on this machine's integrated Radeon, with the same camera tool, so they can be compared: the bought town, a small yard built from free photoscans, and a free scanned person. The reasons and the shortlist are in [the research note](../../research/2026-12-31-real-looking-assets.md).

All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. The code word is **LOOKBOOK**. One Unity Editor at a time: close each project before opening the next.

## Licences: what may be committed

| What | Where it lives | In the repo? |
| --- | --- | --- |
| The Asset Store town | A scratch Unity project **outside** the repo, `C:\SpaceDragonScratch\TownReference` | **Never.** Standard Asset Store EULA; the repo is public |
| Renderpeople's free person | `unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Imported/People/` (git-ignored) | **Never.** Their terms forbid making the files available to others (section 4.3(b)) |
| Poly Haven scans | `RealSlice/Imported/` (git-ignored, refetchable) | Not needed; the script refetches them |
| Stills (JPG, at most 1280 wide), JSON measurements, your notes | `lenovo/results` under `docs/reports/2026-12-31-lookbook/` | Yes |

Before you push, run `git status` and make sure nothing from the town, Renderpeople or `Imported/` is staged. No purchases, no new accounts, no Fab or Megascans (those need Paul).

## A. Fetch

1. Pull `build/together`. From the repo root: `python tools/real-slice/fetch.py`. It should report 143 files, about 132 MB, and write `RealSlice/Imported/provenance.json`.

## B. The bought town, in a scratch project

1. Open Unity Hub's or the Package Manager's **My Assets** list for Paul's signed-in account and find the town he bought on or before December 31 (Paul: "Suburban town something"). Likely candidates from a store search: *Suburban City* (Kumfu Studio), *Suburb Neighborhood House Pack (Modular)* (Finward Studios), *American Suburban Neighborhood – Modular Houses, Interiors* (Enviable Game Studios), *Suburban Houses Pack 1* (Roman Stasyshyn). If more than one town or none is there, stop part B, say which you see, and go on to C.
2. Record its exact name, publisher, version, download size, the render pipelines it says it supports, and its licence line from the store page.
3. Create `C:\SpaceDragonScratch\TownReference` from Unity Hub with **Unity 6000.6.7f1** and the **Universal 3D (URP)** template. Import the town from My Assets. If its materials are pink, run **Window > Rendering > Render Pipeline Converter** (Built-in to URP, materials). Note what you had to convert. If the pack is HDRP-only, say so, measure it in a URP project anyway after conversion if that works, and note what was lost.
4. Open its demo scene. Copy `unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Runtime/RealSliceBench.cs` from the repo into the scratch project's `Assets/Bench/` (one file, no assembly definition). Add an empty GameObject with **RealSliceBench**. Give it 5 or 6 empty child points along a street at eye height (about 1.7 m over the pavement), in order, and drag them into **Path**; add a **Look at** point on a house front. Make sure the scene has a camera tagged MainCamera.
5. Build a Windows player of only that scene to `C:\SpaceDragonScratch\TownBench\`. Run it with
   `TownBench.exe -assetBench -benchLabel town -benchOut C:\SpaceDragonScratch\results -benchSeconds 30 -benchPasses 1080,1080s,720`
   with the window in front and nothing else running. It quits by itself and writes `town.json` and nine stills.
6. In the Editor, write down what makes it look real, with numbers: texture sizes on a house and on the ground, triangles for one house and its LODs (select it, read the LOD Group and mesh stats), whether lighting is baked (lightmaps, light probes, reflection probes), which shaders its materials use, whether it uses decals, and how foliage is done (mesh, cards, terrain details). Note anything that looks fake too.

## C. The free photoscan yard

1. Close the scratch project. The slice's two assemblies compile only when the symbol `SD_REAL_SLICE` is defined, so an untested file can't break anyone else's build. Open `unity/SpaceDragon`, add `SD_REAL_SLICE` under **Project Settings > Player > Windows > Scripting Define Symbols**, and let it compile. **Don't commit that ProjectSettings change**; remove the symbol when you finish. Then run **Space Dragon > Real Slice > Generate test scene**. If the C# doesn't compile (it was written in the cloud and never compiled), fix it in `Assets/SpaceDragon/RealSlice/` only and list the fixes.
2. Look at the scene in the Scene view before measuring: the 20 props should stand on the ground at believable size (shrubs knee to chest height, the AC unit under 1 m, the car about car-sized). Fix positions or scales in `RealSliceProject.cs` if one is badly off, and regenerate.
3. Close the Editor, then build the bench player from the command line, outside the repo:
   `set SD_BENCH_OUT=C:\SpaceDragonScratch\SliceBench\RealSliceBench.exe` then
   `Unity.exe -batchmode -quit -projectPath unity\SpaceDragon -buildTarget Win64 -executeMethod SpaceDragon.RealSlice.Editor.RealSliceProject.GenerateAndBuild -logFile C:\SpaceDragonScratch\slice-build.log`
4. Run it like the town: `RealSliceBench.exe -assetBench -benchLabel slice -benchOut C:\SpaceDragonScratch\results -benchSeconds 30 -benchPasses 1080,1080s,720`.

## D. A free scanned person

1. Download one free rigged person in **Unity** format from `https://renderpeople.com/free-3d-people` (no registration). Unzip it into `unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Imported/People/<name>/` (git-ignored). If the download needs anything more than choosing the Unity format, stop this part and say what it asked for.
2. Open the project, let it import, set the model's Rig to **Humanoid** if it isn't, and regenerate the slice. The person stands on the front walk. Note its triangle count, texture sizes, and whether it has any blend shapes (list the names, or say none), and how the hair is made.
3. Rebuild the bench player as in C3 and run it with `-benchLabel slice-person`.
4. Take one close still in the Editor's Game view at 1920×1080 of the person's head and shoulders in the yard light, and one of the current Dad figure from The Hum at a similar distance, for a side by side.

## E. Report

Push to `lenovo/results` under `docs/reports/2026-12-31-lookbook/`, saving as you go:

- `town.json`, `slice.json`, `slice-person.json`, the bench stills as JPG (at most 1280 wide), and the two portrait stills.
- `README.md` with: the town's identity and licence line; one table with fps, median, p95, p99, worst and frames over 33 ms for every label and pass; the triangle and texture totals from each JSON; your notes from B6 and D2; and three lines answering **Does the town hold 60 fps at 1080p? Does the slice? What would it take to make Town Drive look like the town without dropping below 60 fps at 1080p?**
- Under "Tracking updates", anything that should change in the master list or the research note.

If the RealSlice C# needed fixes, push them on a branch from `build/together`, merge into `build/together` once `python3 tools/check_foundation.py` passes, and name the commit in the README. Nothing else in the game changes in this prompt.
