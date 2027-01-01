# Prompt 33: test ActorCore's scanned people on the Lenovo

**Tracking:** SD-198 · written December 31, 2026 · the Lenovo, **Local** · start from `build/together` · stands alone; run it after prompt 30 if 30 hasn't run, or on its own

**Paste:** `Read docs/plans/astra/33-actorcore-people-on-the-lenovo.md on build/together and do it.`

Paul, December 31, asked about ActorCore's scanned people: "Yes, test them." This prompt checks whether they look like real people in Unity on this machine's integrated Radeon, whether their faces blink and talk, and whether six of them up close (the five family members plus the player) still run smoothly. It doesn't need Daz Studio or prompt 32. Background: [the research note](../../research/2026-12-31-real-looking-assets.md). All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. Code word **ACTORCORE**. (31 is taken by an unpushed patch; this one is 33 on purpose.)

## A. Paul's part, before you start

These need his account and his acceptance of Reallusion's terms, so they are his. If they're not done, stop and tell him which.

1. Sign up or sign in at ActorCore and redeem the **free characters** (`https://actorcore.reallusion.com/3d-character/free`). Redeeming the free six is free.
2. Download **two** of the free people: a man and a woman, of different ages if possible; if any free one is a child, take that one as one of the two. Also add the free **Stand Talk** motion if it's offered. In the download options set the target to **Unity** and tick **Facial Blend Shapes**. No Reallusion app is needed for this.
3. Put the downloaded zip files in `C:\SpaceDragonScratch\actorcore\` (outside the repo).

## B. Licences

ActorCore people are under Reallusion's content licence: allowed in a game once compiled into it, never shared as files. Keep them in `unity/SpaceDragon/Assets/SpaceDragon/RealSlice/Imported/People/` (git-ignored) or outside the repo. **Never commit or push them**, and don't commit Reallusion's Auto Setup scripts either (they're GPL-2.0; see C3). Stills, JSON and notes go to `lenovo/results` under `docs/reports/2026-12-31-actorcore/`. Run `git status` before every push.

## C. Set up

1. Pull `build/together`. Run `python tools/real-slice/fetch.py` (141 files, about 133 MB) if `RealSlice/Imported/` isn't there yet.
2. Open `unity/SpaceDragon`, add `SD_REAL_SLICE` under **Project Settings > Player > Windows > Scripting Define Symbols** and let it compile. **Don't commit that ProjectSettings change**; remove the symbol when you finish. If the RealSlice C# doesn't compile (it was written in the cloud), fix it in `Assets/SpaceDragon/RealSlice/` only and list the fixes.
3. Unzip each person into `RealSlice/Imported/People/actorcore-<name>/`. Set the model's Rig to **Humanoid**. Set materials by hand in URP: skin on URP Lit with its colour and normal maps and smoothness about 0.4; hair with alpha clipping, both faces drawn, and alpha to coverage on; eyes slightly glossy. Only if hand setup clearly fails, try Reallusion's free Auto Setup for Unity in a git-ignored folder, and say whether its URP shaders worked on Unity 6000.6.
4. For each person record: triangles with and without hair, number of meshes and materials, texture sizes, and the **full list of blend shape names**. Expect about 60, including Apple's ARKit set (`eyeBlinkLeft`, `jawOpen` and others).
5. If prompt 30 part D hasn't run, also download Renderpeople's free rigged person in Unity format (`https://renderpeople.com/free-3d-people`, no registration) into `RealSlice/Imported/People/renderpeople/`, same rules.

## D. Look, blink and talk

1. Run **Space Dragon > Real Slice > Generate test scene**. Every person in `Imported/People/` stands on the front walk, and each gets `RealSliceFaceTest`: a blink every 3.4 s, three seconds of talking and 1.6 s of rest, and a slow smile, using whatever shapes match those names. In Play mode, check the Console line `[FaceTest] … blink, … talk, … smile shapes` for each person and copy it into the report.
2. In the Game view at 1920×1080, take head-and-shoulders stills of each ActorCore person and the Renderpeople person in the yard light: eyes open, mid-blink, mouth open mid-talk, smiling. Then one with all of them in frame at about 3 m.
3. For the current family look, use the KINSHIP close-up of Dad at 0:04 (`lenovo/results`, `docs/reports/clips/2026-12-29-KINSHIP`). Put it beside the ActorCore man's still in one image.
4. Say plainly, from the stills: skin (waxy or real?), hair (strands or a helmet?), eyes (alive or flat?), and whether the blink and talk read as a person or a puppet.

## E. Measure

Close the Editor between builds. Each build goes outside the repo:

1. **Yard with people:** `set SD_BENCH_OUT=C:\SpaceDragonScratch\ActorBench\RealSliceBench.exe`, then
   `Unity.exe -batchmode -quit -projectPath unity\SpaceDragon -buildTarget Win64 -executeMethod SpaceDragon.RealSlice.Editor.RealSliceProject.GenerateAndBuild -logFile C:\SpaceDragonScratch\actor-build.log`
   and run `RealSliceBench.exe -assetBench -benchLabel slice-actorcore -benchOut C:\SpaceDragonScratch\results -benchSeconds 30 -benchPasses 1080,1080s,720` with the window in front and nothing else running.
2. **Six up close, full hair** (Paul: "only up close would we need the heavy detail"; this is the case that decides it): set `SD_SLICE_CLOSEUP=1` and `SD_SLICE_PERSON=actorcore-<man's name>`, rebuild the same way, and run with `-benchLabel close-six-actorcore`. Six copies stand 2 to 4 m from a slowly circling camera, blinking and talking.
3. Repeat step 2 with `SD_SLICE_PERSON=renderpeople` and `-benchLabel close-six-renderpeople`.
4. If `close-six-actorcore` drops below 60 fps at 1080p, say which pass held 60 (1080p with STP at 0.67 scale, or 720p) and how many triangles the hair is.

## F. Report

`docs/reports/2026-12-31-actorcore/README.md` on `lenovo/results`, saved as you go:

- Which two free people Paul downloaded, the download options used, and whether anything asked for a Reallusion app.
- The counts and blend shape lists from C4, the face-test Console lines from D1, the stills from D2 and D3 (JPG, at most 1280 wide), and your notes from D4.
- One table: fps, median, p95, p99, worst and frames over 33 ms for `slice-actorcore`, `close-six-actorcore` and `close-six-renderpeople`, every pass.
- Three yes-or-no lines: **Do the ActorCore people look more real than today's family and the Renderpeople scan? Do they blink and talk in Unity? Do six up close, with full hair, hold 60 fps at 1080p (or with STP)?**
- Under "Tracking updates": what should change in the research note or master list.

Remove `SD_REAL_SLICE` when done. If the RealSlice C# needed fixes, push them on a branch from `build/together` and merge into `build/together` once `python3 tools/check_foundation.py` passes. Nothing else in the game changes in this prompt.
